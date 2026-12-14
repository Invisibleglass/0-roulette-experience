using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card on the table: its root (flipped by scaling X), background, and the two rank labels.
[System.Serializable]
public class HiLoCardView
{
    public RectTransform root;
    public Image face;
    public TextMeshProUGUI rankText;
    public TextMeshProUGUI cornerText;
}

// Hi-Lo as a bonus game that slides up from the bottom of the screen once Auto Spin is unlocked
// (roulette and the slot machine both use it). A card is shown, guess whether the next is higher
// or lower; each correct guess pays cash into the host game's balance. The cards are a plain fair
// draw - nothing here ever bends the odds. The only progression is that every 10 correct guesses
// in a row permanently raises the payout (GameManager.HiLoLevel, saved with the roulette save); a
// wrong guess just resets the run, with no penalty and no win condition. It's a short drawer, not
// a full-screen overlay: the game underneath keeps running on Auto Spin and has to stay visible,
// so the drawer also repeats the host game's streak for anyone watching it.
public class HiLoOverlayController : MonoBehaviour
{
    public GameObject panel;
    public Button closeButton;

    [Header("Cards")]
    public HiLoCardView currentCard;
    public HiLoCardView nextCard;

    [Header("Controls")]
    public Button higherButton;
    public Button lowerButton;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI payoutText;

    [Header("Status")]
    public TextMeshProUGUI rouletteStreakText;
    public TextMeshProUGUI lastSpinText;
    public TextMeshProUGUI runText;
    public Image[] runPips;

    const int RunGoal = 10;  // correct guesses in a row that raise the payout level
    const int MinRank = 1;   // Ace
    const int MaxRank = 13;  // King
    const float FlipHalfTime = 0.12f;
    const float PauseAfterReveal = 0.7f;

    static readonly string[] RankLabels = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
    static readonly Color FaceDownColor = new Color(0.15f, 0.25f, 0.5f);
    static readonly Color FaceUpColor = new Color(0.95f, 0.92f, 0.84f);
    static readonly Color RedSuit = new Color(0.75f, 0.12f, 0.12f);
    static readonly Color BlackSuit = new Color(0.1f, 0.1f, 0.1f);
    static readonly Color Gold = new Color(0.88f, 0.72f, 0.30f);
    static readonly Color PipOff = new Color(1f, 1f, 1f, 0.12f);

    const float SlideSeconds = 0.28f;

    int currentRank;
    int run;      // correct guesses in a row this visit - only drives the payout bonus
    bool busy;
    bool dealt;

    RectTransform panelRt;
    float shownY;
    float hiddenY;
    Coroutine slide;

    void Awake()
    {
        panelRt = (RectTransform)panel.transform;
        shownY = panelRt.anchoredPosition.y;
        hiddenY = shownY - (panelRt.sizeDelta.y + 30f); // fully below the bottom edge of the screen
        closeButton.onClick.AddListener(Close);
        higherButton.onClick.AddListener(() => OnGuess(true));
        lowerButton.onClick.AddListener(() => OnGuess(false));
    }

    void OnEnable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged += Refresh;
        if (SlotsManager.Instance != null) SlotsManager.Instance.OnStateChanged += Refresh;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= Refresh;
            GameManager.Instance.OnStateChanged += Refresh;
        }
        if (SlotsManager.Instance != null)
        {
            SlotsManager.Instance.OnStateChanged -= Refresh;
            SlotsManager.Instance.OnStateChanged += Refresh;
        }
        panelRt.anchoredPosition = new Vector2(panelRt.anchoredPosition.x, hiddenY);
        panel.SetActive(false);
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= Refresh;
        if (SlotsManager.Instance != null) SlotsManager.Instance.OnStateChanged -= Refresh;
    }

    public void Open()
    {
        panel.SetActive(true);
        StartSlide(shownY, hideWhenDone: false);
        if (!dealt)
        {
            dealt = true;
            currentRank = Random.Range(MinRank, MaxRank + 1);
            ShowFaceUp(currentCard, currentRank);
            ShowFaceDown(nextCard);
            resultText.text = "Higher or lower?";
        }
        Refresh();
    }

    void Close()
    {
        if (busy) return; // let a round in flight finish so its payout and animation aren't cut off
        StartSlide(hiddenY, hideWhenDone: true);
    }

    // Eases the drawer toward `targetY` from wherever it currently is (so opening mid-close, or the
    // reverse, just reverses smoothly instead of jumping).
    void StartSlide(float targetY, bool hideWhenDone)
    {
        if (slide != null) StopCoroutine(slide);
        slide = StartCoroutine(SlideTo(targetY, hideWhenDone));
    }

    IEnumerator SlideTo(float targetY, bool hideWhenDone)
    {
        float startY = panelRt.anchoredPosition.y;
        for (float t = 0f; t < SlideSeconds; t += Time.unscaledDeltaTime)
        {
            float eased = 1f - Mathf.Pow(1f - t / SlideSeconds, 3f); // ease-out cubic
            panelRt.anchoredPosition = new Vector2(panelRt.anchoredPosition.x, Mathf.Lerp(startY, targetY, eased));
            yield return null;
        }
        panelRt.anchoredPosition = new Vector2(panelRt.anchoredPosition.x, targetY);
        if (hideWhenDone) panel.SetActive(false);
        slide = null;
    }

    void OnGuess(bool higher)
    {
        if (busy) return;
        StartCoroutine(PlayRound(higher));
    }

    IEnumerator PlayRound(bool higher)
    {
        busy = true;
        higherButton.interactable = false;
        lowerButton.interactable = false;
        AudioManager.Instance?.PlayUiClick();

        int next = Random.Range(MinRank, MaxRank + 1);
        yield return Flip(nextCard, () => ShowFaceUp(nextCard, next));
        AudioManager.Instance?.PlayChipPlace();

        var gm = GameManager.Instance;
        if (next == currentRank)
        {
            resultText.text = $"{RankLabels[next]} - same card, it's a push. Guess again.";
        }
        else if ((next > currentRank) == higher)
        {
            double payout = gm == null ? 0 : CurrentPayout(gm);
            if (InSlots) SlotsManager.Instance.AwardBonus(payout);
            else gm?.AwardBonus(payout);
            run++;
            resultText.text = $"{RankLabels[next]} - correct! +${payout:N0}";
            AudioManager.Instance?.PlayWin();

            if (run >= RunGoal)
            {
                // 10 in a row: the payout goes up for good, and the run starts over for the next one.
                run = 0;
                gm?.RaiseHiLoLevel();
                resultText.text = $"{RankLabels[next]} - correct! +${payout:N0}   10 IN A ROW! Payout level up!";
            }
        }
        else
        {
            run = 0;
            resultText.text = $"{RankLabels[next]} - wrong. Run reset.";
        }
        Refresh();

        yield return new WaitForSeconds(PauseAfterReveal);

        currentRank = next;
        ShowFaceUp(currentCard, currentRank);
        ShowFaceDown(nextCard);
        higherButton.interactable = true;
        lowerButton.interactable = true;
        busy = false;
    }

    // The overlay sits on top of whichever game is running; the slot machine scene has a
    // SlotsManager and the roulette scene doesn't.
    static bool InSlots => SlotsManager.Instance != null;

    // Level (times a 10-in-a-row has been hit, shared across games) scales the payout. On roulette
    // that's a base amount x the Win Multiplier upgrade; on the slots it's a fraction of the current
    // Bet Size so it keeps pace with that game's economy instead of dwarfing or vanishing against it.
    static double CurrentPayout(GameManager gm) => InSlots
        ? SlotsManager.Instance.CurrentBet * SlotsManager.Instance.hiLoBetFraction * (1 + gm.HiLoLevel)
        : gm.hiLoBasePayout * (1 + gm.HiLoLevel) * gm.CurrentMultiplier;

    IEnumerator Flip(HiLoCardView card, System.Action swap)
    {
        for (float t = 0f; t < FlipHalfTime; t += Time.deltaTime)
        {
            card.root.localScale = new Vector3(1f - t / FlipHalfTime, 1f, 1f);
            yield return null;
        }
        card.root.localScale = new Vector3(0f, 1f, 1f);
        swap();
        for (float t = 0f; t < FlipHalfTime; t += Time.deltaTime)
        {
            card.root.localScale = new Vector3(t / FlipHalfTime, 1f, 1f);
            yield return null;
        }
        card.root.localScale = Vector3.one;
    }

    void ShowFaceUp(HiLoCardView card, int rank)
    {
        // No suits - a random red/black ink color just keeps consecutive cards from looking identical.
        Color ink = Random.value < 0.5f ? RedSuit : BlackSuit;
        card.face.color = FaceUpColor;
        card.rankText.text = RankLabels[rank];
        card.rankText.color = ink;
        card.cornerText.text = RankLabels[rank];
        card.cornerText.color = ink;
    }

    void ShowFaceDown(HiLoCardView card)
    {
        card.face.color = FaceDownColor;
        card.rankText.text = "?";
        card.rankText.color = Gold;
        card.cornerText.text = "";
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        // Mirror the host game's own streak (the overlay hides everything but the top bar, and the
        // game keeps running underneath on Auto Spin).
        if (InSlots)
        {
            var slots = SlotsManager.Instance;
            rouletteStreakText.text = $"7-7-7 streak: {slots.Streak} / {slots.streakTarget}";
            lastSpinText.text = $"Balance: ${slots.Currency:N0}";
        }
        else
        {
            rouletteStreakText.text = $"Roulette streak: {gm.CurrentStreak} / {gm.streakTarget}";
            lastSpinText.text = gm.RecentResults.Count > 0 ? $"Last spin: {gm.RecentResults[0]}" : "Last spin: -";
        }

        runText.text = $"Run: {run} / {RunGoal}      Payout level: {gm.HiLoLevel}";
        payoutText.text = $"Each correct guess pays ${CurrentPayout(gm):N0}. Fair cards, no tricks - hit {RunGoal} correct in a row to raise the payout for good.";
        for (int i = 0; i < runPips.Length; i++)
            runPips[i].color = i < run ? Gold : PipOff;
    }
}
