using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Interactive first-run tutorial. A coach box walks through short steps; some just need a click on
// Next, others make the player actually do the thing (drag a chip onto the board, press SPIN) and
// only continue once they have. Each interactive region (board, SPIN button, shop) has its own
// CanvasGroup; a step turns off `blocksRaycasts` on every region it doesn't need, so the only
// thing the player can click is the thing being taught.
//
// Used by both the roulette and Slots scenes (`set` picks the steps). It replaces the old
// auto-opening text tutorial for first-time players; the text pages (TutorialController) are
// still there behind the Main Menu's How to Play button. The pause menu's How to Play button
// replays this one.
public class GuidedTutorialController : MonoBehaviour
{
    public TutorialSet set;
    public bool autoStart = true;

    [Header("Coach box")]
    public GameObject panel;
    public TextMeshProUGUI stepText;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;
    public Button nextButton;
    public TextMeshProUGUI nextButtonLabel;
    public Button skipButton;

    [Header("Glowing outlines (all start hidden)")]
    public GameObject chipHighlight;
    public GameObject boardHighlight;
    public GameObject spinHighlight;
    public GameObject shopHighlight;

    [Header("Interactive regions that get locked during forced steps")]
    public CanvasGroup boardGroup;
    public CanvasGroup spinGroup;
    public CanvasGroup shopGroup;

    [Header("Roulette only: used to notice that a chip was placed")]
    public BettingBoard board;

    enum Task { Next, PlaceChip, Spin }

    struct Step
    {
        public string title, body;
        public Task task;
        public GameObject highlight;
        public bool allowBoard, allowSpin;
        public string nextLabel;
    }

    const float PauseAfterTask = 1.2f; // let the player see the result of what they just did

    List<Step> steps;
    int index = -1;
    bool running;
    int spinsAtStepStart;
    float taskDoneTimer = -1f;
    GameObject activeHighlight;

    void Awake()
    {
        nextButton.onClick.AddListener(OnNext);
        skipButton.onClick.AddListener(Finish);
    }

    void Start()
    {
        SetLocks(true, true, true);
        HideAllHighlights();
        panel.SetActive(false);
        if (autoStart && !AlreadySeen()) Begin();
    }

    public void Begin()
    {
        steps = BuildSteps();
        running = true;
        panel.SetActive(true);
        GoToStep(0);
    }

    void OnNext()
    {
        if (!running) return;
        if (index >= steps.Count - 1) Finish();
        else GoToStep(index + 1);
    }

    void GoToStep(int i)
    {
        index = i;
        var step = steps[i];
        taskDoneTimer = -1f;
        spinsAtStepStart = TotalSpins();

        stepText.text = $"Step {i + 1} of {steps.Count}";
        titleText.text = step.title;
        bodyText.text = step.body;

        bool forced = step.task != Task.Next;
        nextButton.gameObject.SetActive(!forced);
        nextButtonLabel.text = step.nextLabel ?? "Next";

        SetLocks(step.allowBoard, step.allowSpin, false);
        HideAllHighlights();
        activeHighlight = step.highlight;
        if (activeHighlight != null) activeHighlight.SetActive(true);
    }

    void Update()
    {
        if (!running) return;

        // Pulse the outline so it's easy to spot.
        if (activeHighlight != null)
        {
            var img = activeHighlight.GetComponent<Image>();
            if (img != null)
            {
                var c = img.color;
                c.a = 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime * 1.6f, 1f);
                img.color = c;
            }
        }

        var step = steps[index];
        if (step.task == Task.Next) return;

        if (taskDoneTimer >= 0f)
        {
            taskDoneTimer -= Time.unscaledDeltaTime;
            if (taskDoneTimer < 0f) OnNext();
            return;
        }

        bool done = step.task == Task.PlaceChip ? ChipPlaced() : TotalSpins() > spinsAtStepStart;
        if (done) taskDoneTimer = PauseAfterTask;
    }

    bool ChipPlaced()
    {
        if (board == null) return true;
        foreach (var chip in board.Chips)
            if (chip != null && chip.gameObject.activeInHierarchy && chip.IsPlaced) return true;
        return false;
    }

    int TotalSpins()
    {
        if (set == TutorialSet.Slots) return SlotsManager.Instance != null ? SlotsManager.Instance.TotalSpins : 0;
        return GameManager.Instance != null ? GameManager.Instance.TotalSpins : 0;
    }

    bool AlreadySeen()
    {
        if (set == TutorialSet.Slots) return SlotsManager.Instance != null && SlotsManager.Instance.HasSeenIntro;
        return GameManager.Instance != null && GameManager.Instance.HasSeenTutorial;
    }

    // Reached by finishing the last step or by Skip; either way the player has now been offered it.
    void Finish()
    {
        running = false;
        panel.SetActive(false);
        HideAllHighlights();
        SetLocks(true, true, true);

        if (set == TutorialSet.Slots) SlotsManager.Instance?.MarkIntroSeen();
        else GameManager.Instance?.MarkTutorialSeen();
    }

    void SetLocks(bool board, bool spin, bool shop)
    {
        if (boardGroup != null) boardGroup.blocksRaycasts = board;
        if (spinGroup != null) spinGroup.blocksRaycasts = spin;
        if (shopGroup != null) shopGroup.blocksRaycasts = shop;
    }

    void HideAllHighlights()
    {
        foreach (var h in new[] { chipHighlight, boardHighlight, spinHighlight, shopHighlight })
            if (h != null) h.SetActive(false);
        activeHighlight = null;
    }

    List<Step> BuildSteps()
    {
        if (set == TutorialSet.Slots)
        {
            return new List<Step>
            {
                new Step
                {
                    title = "Welcome to the slot machine!",
                    body = "Your goal is to land lucky 7-7-7 on the reels, spin after spin - ten in a row wins the game.\n\nAny other result just resets that streak. There's no penalty, so you can't lose anything here.",
                },
                new Step
                {
                    title = "Pull the lever",
                    body = "Press the glowing SPIN button. The three reels stop one at a time, left to right.\n\nSpins are free - you're never spending money to play.",
                    task = Task.Spin, highlight = spinHighlight, allowSpin = true,
                },
                new Step
                {
                    title = "Lines & payouts",
                    body = "You can see three symbols on every reel, but only the MIDDLE row pays at first.\n\nA line pays your bet times its combo: 7-7-7 the most, then three of a kind, two 7s, or a matching pair. The payout chart on the left shows every amount.",
                },
                new Step
                {
                    title = "Upgrades",
                    body = "Scroll the shop on the right. Lucky 7s raises the chance of a 7 in every cell - the key to a 7-7-7 streak. Diagonals adds two more paying lines. Each fruit has its own payout upgrade, and Auto Spin spins for you and unlocks Hi-Lo to play meanwhile.",
                    highlight = shopHighlight,
                },
                new Step
                {
                    title = "Good luck!",
                    body = "Buy Lucky 7s, keep spinning, and chain those 7-7-7s. You can open the menu any time with Escape.",
                    nextLabel = "Start Playing",
                },
            };
        }

        return new List<Step>
        {
            new Step
            {
                title = "Welcome!",
                body = "Your goal is to land the ball on 0, ten times in a row.\n\nMissing never costs you anything - it only resets your streak, so you can't lose here. Let's place a bet and spin.",
            },
            new Step
            {
                title = "Place a bet",
                body = "Drag the glowing chip from the tray onto any number on the board.\n\nChips are free to place, and your bets stay put between spins.",
                task = Task.PlaceChip, highlight = chipHighlight, allowBoard = true,
            },
            new Step
            {
                title = "How bets pay",
                body = "A bet on a single number pays 35 to 1 if the ball lands on it. Bigger groups - colors, odd/even, dozens - pay less, but win more often.",
                highlight = boardHighlight,
            },
            new Step
            {
                title = "Spin the wheel",
                body = "Press the glowing SPIN button. The ball rolls, and every bet on the board is settled when it lands.",
                task = Task.Spin, highlight = spinHighlight, allowSpin = true,
            },
            new Step
            {
                title = "The result",
                body = "Winnings go to your balance in the top bar. Each time the ball lands on 0 your streak goes up by one; any other number resets it to 0.",
            },
            new Step
            {
                title = "Upgrades",
                body = "Spend your winnings in the shop on the right: better odds of landing 0, bigger payouts, more chips, a faster ball. Raising the odds of 0 is how you actually reach ten in a row.",
                highlight = shopHighlight,
            },
            new Step
            {
                title = "You're ready!",
                body = "Keep spinning, buy upgrades, and chase that 10-zero streak. More unlocks - the High Risk Table, Auto Spin - appear as you earn. Press Escape any time for the menu.",
                nextLabel = "Start Playing",
            },
        };
    }
}
