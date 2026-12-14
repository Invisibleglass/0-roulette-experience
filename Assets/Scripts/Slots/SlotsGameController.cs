using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One visible symbol window on the machine: its background, the symbol label, and a hidden
// outline that lights up when the cell is part of a paying line.
[System.Serializable]
public class SlotReelView
{
    public Image background;
    public TextMeshProUGUI symbolText;
    public GameObject highlight;
}

// One physical reel: a masked window showing three rows, with five symbol cells stacked inside it
// (one buffer above, the three visible rows, one buffer below) that scroll down through the window.
[System.Serializable]
public class SlotReelColumn
{
    public SlotReelView[] cells; // 5, top to bottom; indexes 1..3 are the visible rows
}

// Runs a slot spin: SPIN pressed -> the three reels scroll like real rollers and brake to a stop
// one by one -> the result is committed to SlotsManager -> paying lines light up. Also owns the
// HUD, the four-row upgrade shop, and the end-of-demo screen shown once the streak of 7-7-7s hits
// SlotsManager.EndStreak.
public class SlotsGameController : MonoBehaviour
{
    const int Columns = 3;
    const int Rows = 3;
    const int StripSize = 5;          // buffer + 3 visible rows + buffer
    const float RowStep = 104f;       // pixel distance between rows; must match SlotsSceneBuilder

    [Header("Reels: 3 columns, each a masked strip of 5 cells")]
    public SlotReelColumn[] columns;
    public GameObject[] diagonalLines; // markers drawn over the grid, shown once diagonals are bought
    public Button spinButton;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI betInfoText;

    [Header("Payout chart on the left; index = symbol, 0 = the 7 (its \"pair\" column is two 7s)")]
    public TextMeshProUGUI[] lineValueTexts;
    public TextMeshProUGUI[] pairValueTexts;

    [Header("Auto Spin + Hi-Lo (only shown once Auto Spin is bought)")]
    public Button autoSpinButton;
    public TextMeshProUGUI autoSpinLabel;
    public Button hiLoButton;
    public HiLoOverlayController hiLoOverlay;

    [Header("HUD")]
    public TextMeshProUGUI balanceText;
    public TextMeshProUGUI streakText;
    public TextMeshProUGUI bestStreakText;
    public Image[] streakPips;

    [Header("Upgrades")]
    public UpgradeRowUI sevenRow;
    public UpgradeRowUI betRow;
    public UpgradeRowUI speedRow;
    public UpgradeRowUI autoSpinRow;
    public UpgradeRowUI diagonalsRow;
    public UpgradeRowUI[] fruitRows; // BAR, BELL, CHERRY, LEMON, PLUM

    [Header("End of demo / win screen")]
    public GameObject finishPanel;
    public TextMeshProUGUI finishTitle;
    public TextMeshProUGUI finishBody;
    public Button finishCreditsButton;
    public Button finishMenuButton;
    public CreditsController credits;

    static readonly Color[] SymbolColors =
    {
        new Color(0.80f, 0.10f, 0.10f), // 7
        new Color(0.12f, 0.12f, 0.12f), // BAR
        new Color(0.80f, 0.60f, 0.10f), // BELL
        new Color(0.85f, 0.20f, 0.35f), // CHERRY
        new Color(0.75f, 0.70f, 0.10f), // LEMON
        new Color(0.45f, 0.20f, 0.55f), // PLUM
    };
    static readonly Color CellFace = new Color(0.95f, 0.92f, 0.84f);
    static readonly Color Gold = new Color(0.88f, 0.72f, 0.30f);
    static readonly Color PipOff = new Color(1f, 1f, 1f, 0.12f);

    // Columns stop at these fractions of the spin time, left to right.
    static readonly float[] StopFractions = { 0.5f, 0.75f, 1f };
    const float PauseAfterResult = 0.6f;
    const float RowsPerSecond = 11f;   // rough scroll speed, sets how many rows a reel travels
    const int MinRowsScrolled = 6;     // at least 3 landing symbols + a few to scroll past

    // What each cell in each strip currently shows (symbol index), top to bottom.
    readonly int[][] strips = new int[Columns][];

    // Scroll state for one reel during a spin.
    class ReelRun
    {
        public int rows;       // whole rows this reel scrolls before stopping
        public float seconds;  // how long it spins
        public int[] feed;     // symbol that enters at the top after each row (1-based)
        public int applied;    // rows already shifted in
        public bool done;
    }

    bool busy;
    bool autoOn;
    Coroutine autoRoutine;

    SlotsManager Mgr => SlotsManager.Instance;

    void Awake()
    {
        spinButton.onClick.AddListener(OnSpin);
        autoSpinButton.onClick.AddListener(() => SetAuto(!autoOn));
        hiLoButton.onClick.AddListener(() => hiLoOverlay.Open());
        autoSpinRow.buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuyAutoSpin()));
        sevenRow.buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuySevenUpgrade()));
        betRow.buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuyBetUpgrade()));
        speedRow.buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuySpeedUpgrade()));
        diagonalsRow.buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuyDiagonals()));
        for (int i = 0; i < fruitRows.Length; i++)
        {
            int symbol = i + 1; // BAR..PLUM; captured for the closure
            fruitRows[i].buyButton.onClick.AddListener(() => BuyAndClick(() => Mgr.TryBuyFruitUpgrade(symbol)));
        }
        finishCreditsButton.onClick.AddListener(() => credits.Open());
        finishMenuButton.onClick.AddListener(() =>
        {
            GameManager.Instance?.SaveState();
            SceneManager.LoadScene("MainMenu");
        });
    }

    void OnEnable()
    {
        if (Mgr != null) Mgr.OnStateChanged += Refresh;
    }

    void Start()
    {
        if (Mgr == null) return;
        Mgr.OnStateChanged -= Refresh;
        Mgr.OnStateChanged += Refresh;

        // Resting pose: three 7s across the middle row (the target), distinct decorative symbols
        // above and below (so no row looks like a win it isn't).
        for (int col = 0; col < Columns; col++)
        {
            strips[col] = new int[StripSize];
            for (int s = 0; s < StripSize; s++)
                strips[col][s] = s == 2 ? 0 : 1 + ((s * 2 + col) % (SlotsManager.SymbolCount - 1));
            RefreshStrip(col);
            PositionStrip(col, 0f);
        }
        ClearHighlights();
        resultText.text = "Press SPIN";
        Refresh();

        if (Mgr.Finished) ShowFinish(isNewFinish: false);
    }

    void OnDisable()
    {
        if (Mgr != null) Mgr.OnStateChanged -= Refresh;
    }

    void OnSpin()
    {
        if (busy || Mgr == null || Mgr.Finished) return;
        StartCoroutine(SpinRoutine());
    }

    void SetAuto(bool on)
    {
        autoOn = on;
        autoSpinLabel.text = on ? "Auto: ON" : "Auto: OFF";
        if (autoRoutine != null) StopCoroutine(autoRoutine);
        autoRoutine = on ? StartCoroutine(AutoLoop()) : null;
    }

    // Keeps pulling the lever by itself. Waits out a spin in progress and any open pause/settings
    // menu, and stops once the game is finished. (Hi-Lo opened on top of the machine doesn't stop it -
    // that's the point of Hi-Lo being something to do while it spins.)
    IEnumerator AutoLoop()
    {
        while (autoOn)
        {
            if (Mgr == null || Mgr.Finished) break;

            yield return new WaitUntil(() => !busy && !PauseMenuController.IsPaused);
            yield return new WaitForSeconds(Mgr.autoSpinDelay);

            if (!autoOn || Mgr.Finished) break;
            if (busy || PauseMenuController.IsPaused) continue;

            OnSpin();
            yield return null;
        }
        autoRoutine = null;
        autoOn = false;
        autoSpinLabel.text = "Auto: OFF";
    }

    IEnumerator SpinRoutine()
    {
        busy = true;
        spinButton.interactable = false;
        ClearHighlights();

        var result = Mgr.Spin();
        float duration = Mgr.CurrentSpinSeconds;
        AudioManager.Instance?.PlaySpin(duration);
        resultText.text = "Spinning...";

        var runs = new ReelRun[Columns];
        for (int col = 0; col < Columns; col++)
            runs[col] = PlanReel(col, result, duration * StopFractions[col]);

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            for (int col = 0; col < Columns; col++)
                if (!runs[col].done) StepReel(col, runs[col], t);
            yield return null;
        }
        for (int col = 0; col < Columns; col++)
            if (!runs[col].done) StepReel(col, runs[col], float.MaxValue);
        AudioManager.Instance?.StopSpin();

        Mgr.Commit(result);
        for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
                columns[col].cells[row + 1].highlight.SetActive(result.winningCells[row * Columns + col]);

        double payout = Mgr.PayoutFor(result);
        if (result.isJackpot)
        {
            resultText.text = $"7  7  7   JACKPOT!  +${payout:N0}   ({Mgr.Streak} in a row)";
            AudioManager.Instance?.PlayWin();
        }
        else if (payout > 0)
        {
            resultText.text = $"+${payout:N0}";
            AudioManager.Instance?.PlayWin();
        }
        else
        {
            resultText.text = "No win.";
        }

        yield return new WaitForSeconds(PauseAfterResult);

        if (Mgr.Finished) ShowFinish(isNewFinish: true);
        else spinButton.interactable = true;
        busy = false;
    }

    // Works out everything a reel needs up front. Symbols enter at the top of the strip and move
    // down one slot per row scrolled, so the landing symbols must be fed in bottom-row first: the
    // last four rows scrolled in are [bottom, middle, top, a random buffer symbol].
    ReelRun PlanReel(int col, SlotsSpinResult result, float seconds)
    {
        int rows = Mathf.Max(MinRowsScrolled, Mathf.RoundToInt(seconds * RowsPerSecond));
        var feed = new int[rows + 1];
        for (int k = 1; k <= rows; k++)
            feed[k] = Random.Range(0, SlotsManager.SymbolCount);
        feed[rows - 3] = result.cells[2 * Columns + col]; // ends up in the bottom row
        feed[rows - 2] = result.cells[1 * Columns + col]; // middle row
        feed[rows - 1] = result.cells[0 * Columns + col]; // top row
        return new ReelRun { rows = rows, seconds = seconds, feed = feed };
    }

    // Moves one reel to where it should be `t` seconds into the spin: whole rows get shifted in as
    // the scroll passes them, and the fractional remainder slides the cells smoothly between slots.
    void StepReel(int col, ReelRun run, float t)
    {
        float u = Mathf.Clamp01(t / run.seconds);
        float pos = run.rows * ScrollProfile(u) + Bounce(u);

        int shifts = Mathf.Min(Mathf.FloorToInt(pos), run.rows);
        while (run.applied < shifts)
        {
            run.applied++;
            ShiftStrip(col, run.feed[run.applied]);
        }

        if (u >= 1f)
        {
            while (run.applied < run.rows)
            {
                run.applied++;
                ShiftStrip(col, run.feed[run.applied]);
            }
            PositionStrip(col, 0f);
            run.done = true;
            AudioManager.Instance?.PlayChipPlace();
            return;
        }
        PositionStrip(col, pos - run.applied);
    }

    // Full speed for the first 60% of the time, then a steady brake to a dead stop at u = 1.
    // g(u) = 1 at u = 1; the constant c makes the velocity continuous where braking starts.
    static float ScrollProfile(float u)
    {
        const float brakeStart = 0.6f;
        const float c = 2f / (1f + brakeStart);
        if (u <= brakeStart) return c * u;
        float d = u - brakeStart;
        return c * brakeStart + c * d - c * d * d / (2f * (1f - brakeStart));
    }

    // A small overshoot past the stop point that settles back, like a real reel catching on its stop.
    static float Bounce(float u) => u > 0.8f ? 0.12f * Mathf.Sin(Mathf.PI * (u - 0.8f) / 0.2f) : 0f;

    // Everything moves down one slot: the bottom symbol drops off, `entering` appears at the top.
    void ShiftStrip(int col, int entering)
    {
        var strip = strips[col];
        for (int s = StripSize - 1; s > 0; s--) strip[s] = strip[s - 1];
        strip[0] = entering;
        RefreshStrip(col);
    }

    void RefreshStrip(int col)
    {
        for (int s = 0; s < StripSize; s++)
            SetCell(columns[col].cells[s], strips[col][s]);
    }

    // offset is in rows: 0 = every symbol exactly on its slot, 1 = a full row further down.
    void PositionStrip(int col, float offset)
    {
        for (int s = 0; s < StripSize; s++)
        {
            var rt = (RectTransform)columns[col].cells[s].background.transform;
            rt.anchoredPosition = new Vector2(0f, (2 - s - offset) * RowStep);
        }
    }

    void ClearHighlights()
    {
        foreach (var column in columns)
            foreach (var cell in column.cells)
                cell.highlight.SetActive(false);
    }

    // Fills the payout chart from SlotsManager so it can't drift from the real payouts. A fruit
    // whose payout has been upgraded shows in gold. For the 7 the "pair" column is two 7s.
    void RefreshPayoutChart()
    {
        var m = Mgr;
        for (int symbol = 0; symbol < SlotsManager.SymbolCount; symbol++)
        {
            double line = symbol == 0 ? m.tripleMultipliers[0] : m.FruitTripleMultiplier(symbol);
            double pair = symbol == 0 ? m.twoSevensMultiplier : m.FruitPairMultiplier(symbol);
            bool upgraded = symbol > 0 && m.FruitLevel(symbol) > 0;

            lineValueTexts[symbol].text = $"x{line:0.##}";
            pairValueTexts[symbol].text = $"x{pair:0.##}";
            lineValueTexts[symbol].color = pairValueTexts[symbol].color = upgraded ? Gold : CellFace;
        }
    }

    static void SetCell(SlotReelView cell, int symbol)
    {
        cell.background.color = CellFace;
        cell.symbolText.text = SlotsManager.SymbolNames[symbol];
        cell.symbolText.color = SymbolColors[symbol];
    }

    void ShowFinish(bool isNewFinish)
    {
        spinButton.interactable = false;
        finishPanel.SetActive(true);

        if (Mgr.isDemo)
        {
            finishTitle.text = "END OF DEMO";
            finishBody.text =
                $"You hit 7-7-7 {Mgr.EndStreak} times in a row - halfway to the full goal of {Mgr.streakTarget}!\n\n" +
                "Thanks for playing the demo of 0 roulette experience.\n" +
                "What gambling game should we build next?\n" +
                "Tell us in the Steam comments!";
        }
        else
        {
            finishTitle.text = "YOU WIN";
            finishBody.text = $"You hit 7-7-7 {Mgr.EndStreak} times in a row!\n\nThanks for playing.";
        }

        if (isNewFinish) AudioManager.Instance?.PlayVictory();
    }

    static void BuyAndClick(System.Func<bool> tryBuy)
    {
        if (tryBuy()) AudioManager.Instance?.PlayUiClick();
    }

    void Refresh()
    {
        var m = Mgr;
        if (m == null) return;

        balanceText.text = $"${m.Currency:N0}";
        streakText.text = $"7s in a row: {m.Streak} / {m.streakTarget}";
        bestStreakText.text = $"Best: {m.BestStreak}";
        betInfoText.text = $"Bet: ${m.CurrentBet:N0} per spin    |    7 in each cell: {m.CurrentSevenChance * 100f:0}%    |    " +
                           (m.DiagonalsUnlocked ? "Paying lines: middle row + both diagonals" : "Paying line: middle row only");

        foreach (var line in diagonalLines) line.SetActive(m.DiagonalsUnlocked);
        RefreshPayoutChart();

        // Auto Spin and Hi-Lo appear together once Auto Spin is bought.
        autoSpinButton.gameObject.SetActive(m.AutoSpinUnlocked);
        hiLoButton.gameObject.SetActive(m.AutoSpinUnlocked);
        if (!m.AutoSpinUnlocked && autoOn) SetAuto(false);

        for (int i = 0; i < streakPips.Length; i++)
            streakPips[i].color = i < m.Streak ? Gold : PipOff;

        // Reset Save from the pause menu can un-finish the game while the end screen is open.
        if (!m.Finished && finishPanel.activeSelf)
        {
            finishPanel.SetActive(false);
            if (!busy) spinButton.interactable = true;
        }

        SetRow(sevenRow, "Lucky 7s / cell", $"{m.CurrentSevenChance * 100f:0}%",
            m.SevenLevel < m.sevenUpgradeCosts.Length,
            m.SevenLevel < m.sevenUpgradeCosts.Length ? m.sevenUpgradeCosts[m.SevenLevel] : 0,
            m.Currency, m.SevenLevel, m.sevenUpgradeCosts.Length);

        SetRow(betRow, "Bet Size", $"${m.CurrentBet:N0}",
            m.BetLevel < m.betUpgradeCosts.Length,
            m.BetLevel < m.betUpgradeCosts.Length ? m.betUpgradeCosts[m.BetLevel] : 0,
            m.Currency, m.BetLevel, m.betUpgradeCosts.Length);

        SetRow(speedRow, "Reel Speed", $"{m.CurrentSpinSeconds:0.00}s",
            m.SpeedLevel < m.speedUpgradeCosts.Length,
            m.SpeedLevel < m.speedUpgradeCosts.Length ? m.speedUpgradeCosts[m.SpeedLevel] : 0,
            m.Currency, m.SpeedLevel, m.speedUpgradeCosts.Length);

        // One-time purchases are a 0-or-1 "level": Off until bought, then MAX.
        SetRow(autoSpinRow, "Auto Spin + Hi-Lo", m.AutoSpinUnlocked ? "On" : "Off",
            !m.AutoSpinUnlocked, m.autoSpinUnlockCost, m.Currency, m.AutoSpinUnlocked ? 1 : 0, 1);

        SetRow(diagonalsRow, "Diagonals", m.DiagonalsUnlocked ? "On" : "Off",
            !m.DiagonalsUnlocked, m.diagonalsUnlockCost, m.Currency, m.DiagonalsUnlocked ? 1 : 0, 1);

        // One row per fruit, each with its own price; shows that fruit's current 3-in-a-line payout.
        for (int i = 0; i < fruitRows.Length; i++)
        {
            int symbol = i + 1;
            bool hasNext = !m.FruitMaxed(symbol);
            SetRow(fruitRows[i], $"{SlotsManager.SymbolNames[symbol]} Payout", $"x{m.FruitTripleMultiplier(symbol):0.##}",
                hasNext, hasNext ? m.FruitUpgradeCost(symbol) : 0, m.Currency, m.FruitLevel(symbol), m.fruitMaxLevel);
        }
    }

    static void SetRow(UpgradeRowUI row, string title, string value, bool hasNext, double cost, double currency, int level, int maxLevel)
    {
        row.titleText.text = title;
        row.valueText.text = value;
        row.progressFill.fillAmount = maxLevel > 0 ? (float)level / maxLevel : 1f;

        if (!hasNext)
        {
            row.costText.text = "MAX";
            row.buyButton.interactable = false;
            return;
        }
        row.costText.text = $"${cost:N0}";
        row.buyButton.interactable = currency >= cost;
    }
}
