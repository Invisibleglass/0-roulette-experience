using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SlotsSaveData
{
    public double currency;
    public int streak;
    public int bestStreak;
    public int totalSpins;
    public int sevenLevel;
    public int betLevel;
    public int speedLevel;
    public bool diagonals;
    public bool autoSpin;
    public int[] fruitLevels; // BAR, BELL, CHERRY, LEMON, PLUM
    public bool finished;
    public bool hasSeenIntro;
}

public struct SlotsSpinResult
{
    public int[] cells;         // the 3x3 grid, row-major (index = row*3 + column); 0 = the lucky 7
    public bool[] winningCells; // cells that sit on a line which paid (for the highlight)
    public double multiplier;   // total across every paying line, x bet; 0 = no win
    public bool isJackpot;      // at least one active line is 7-7-7
}

// State and rules for the slot machine - the game after roulette. Three reels, a free bet each
// spin, winnings buy upgrades, and the goal is landing 7-7-7 several spins in a row: the full
// game needs 10 in a row, and while this is still a demo (isDemo) it stops at 5 with an
// "end of demo" screen. Same deliberate shape as roulette: a miss only resets the streak.
// Saves to its own file so roulette's SaveData stays untouched; GameManager.ResetProgress also
// resets this one so "Reset Save" really wipes everything.
public class SlotsManager : MonoBehaviour
{
    public const int SymbolCount = 6;
    public const int GridSize = 9; // 3 columns (reels) x 3 visible rows
    public static readonly string[] SymbolNames = { "7", "BAR", "BELL", "CHERRY", "LEMON", "PLUM" };

    public static SlotsManager Instance { get; private set; }
    static string SavePath => Application.persistentDataPath + "/slots_save.json";

    [Header("Win condition: consecutive 7-7-7 spins")]
    public int streakTarget = 10;
    [Tooltip("While true the game ends early at demoStreakTarget with an end-of-demo screen. Untick for the full game.")]
    public bool isDemo = true;
    public int demoStreakTarget = 5;

    // Every price ladder doubles at each step (the user's rule), so the demo's length comes from how
    // MANY steps there are rather than how steep each one is: 13 Lucky 7s upgrades, 9 Bet Size ones.
    // Simulated with a greedy bot (cheapest affordable upgrade first): first purchase after ~40s and
    // ~5 minutes to the demo's 5-in-a-row, or ~8 minutes if it also buys every fruit upgrade; real
    // players take longer. (A ladder with only ~8 steps finishes in about 2 minutes.)
    [Header("Lucky 7s upgrade: chance that EACH of the 9 visible cells is a 7. A 7-7-7 line is about this chance cubed.")]
    public float[] sevenChances = { 0.1667f, 0.22f, 0.28f, 0.34f, 0.40f, 0.47f, 0.54f, 0.61f, 0.68f, 0.75f, 0.82f, 0.88f, 0.93f, 0.97f };
    public double[] sevenUpgradeCosts = { 50, 100, 200, 400, 800, 1600, 3200, 6400, 12800, 25600, 51200, 102400, 204800 };

    [Header("Bet Size upgrade ($ per spin; payouts are multiples of it)")]
    public double[] betValues = { 5, 8, 12, 20, 35, 60, 100, 170, 300, 500 };
    public double[] betUpgradeCosts = { 80, 160, 320, 640, 1280, 2560, 5120, 10240, 20480 };

    [Header("Reel Speed upgrade (seconds for all three reels to stop)")]
    public float[] spinSeconds = { 1.6f, 1.3f, 1.0f, 0.8f, 0.6f, 0.45f };
    public double[] speedUpgradeCosts = { 70, 140, 280, 560, 1120 };

    [Header("Diagonals upgrade (one-time). The middle row always pays; this adds both diagonals.")]
    public double diagonalsUnlockCost = 2000;

    [Header("Auto Spin unlock (one-time, early). Also unlocks the Hi-Lo bonus game to play while it spins.")]
    public double autoSpinUnlockCost = 400;
    public float autoSpinDelay = 0.5f; // pause between automatic spins
    [Tooltip("Hi-Lo pays this fraction of the current Bet Size per correct guess, times (1 + Hi-Lo level).")]
    public double hiLoBetFraction = 0.5;

    [Header("Payouts per paying line (x bet). Index = symbol: 7, BAR, BELL, CHERRY, LEMON, PLUM; 7-7-7 is index 0.")]
    public double[] tripleMultipliers = { 50, 25, 15, 10, 7, 5 }; // every symbol pays a different amount
    public double twoSevensMultiplier = 4;
    public double pairMultiplier = 1; // the line's first two cells match (not 7s)

    // Each fruit (BAR..PLUM, symbols 1-5) has its own payout upgrade. A level adds fruitLevelBonus
    // x that fruit's base payout to both its triple and its matching-pair payout, and each level
    // costs double the last, starting from that fruit's own price (the bigger the fruit, the pricier).
    [Header("Per-fruit payout upgrades (index 0 = BAR ... 4 = PLUM)")]
    public double[] fruitUpgradeBaseCosts = { 150, 100, 70, 45, 30 };
    public int fruitMaxLevel = 5;
    public double fruitLevelBonus = 1.0;

    public double Currency { get; private set; }
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }
    public int TotalSpins { get; private set; }
    public int SevenLevel { get; private set; }
    public int BetLevel { get; private set; }
    public int SpeedLevel { get; private set; }
    public bool DiagonalsUnlocked { get; private set; }
    public bool AutoSpinUnlocked { get; private set; }
    public bool Finished { get; private set; }
    public bool HasSeenIntro { get; private set; }

    readonly int[] fruitLevels = new int[SymbolCount - 1]; // BAR..PLUM

    // symbol is 1..5 (BAR..PLUM); the 7 has no upgrade of its own.
    public int FruitLevel(int symbol) => fruitLevels[symbol - 1];
    public bool FruitMaxed(int symbol) => FruitLevel(symbol) >= fruitMaxLevel;
    public double FruitUpgradeCost(int symbol) => fruitUpgradeBaseCosts[symbol - 1] * Math.Pow(2, FruitLevel(symbol));
    public double FruitTripleMultiplier(int symbol) => tripleMultipliers[symbol] * (1 + fruitLevelBonus * FruitLevel(symbol));
    public double FruitPairMultiplier(int symbol) => pairMultiplier * (1 + fruitLevelBonus * FruitLevel(symbol));

    public int EndStreak => isDemo ? demoStreakTarget : streakTarget;
    public float CurrentSevenChance => sevenChances[SevenLevel];
    public double CurrentBet => betValues[BetLevel];
    public float CurrentSpinSeconds => spinSeconds[SpeedLevel];

    public event Action OnStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Load();
    }

    void OnEnable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnProgressReset += ResetState;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnProgressReset -= ResetState;
            GameManager.Instance.OnProgressReset += ResetState;
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnProgressReset -= ResetState;
    }

    void OnApplicationQuit() => Save();

    // Grid cell indexes are row-major (index = row * 3 + column); each line is three of them, read
    // left to right. The middle row always pays; the diagonals only once the upgrade is bought.
    static readonly int[] MiddleRow = { 3, 4, 5 };
    static readonly int[] DiagonalDown = { 0, 4, 8 };
    static readonly int[] DiagonalUp = { 6, 4, 2 };
    static readonly int[] TopRow = { 0, 1, 2 };
    static readonly int[] BottomRow = { 6, 7, 8 };

    int[][] ActiveLines => DiagonalsUnlocked
        ? new[] { MiddleRow, DiagonalDown, DiagonalUp }
        : new[] { MiddleRow };

    // Lines that never pay. Their cells are just decoration, so they must never *look* like a win.
    int[][] DecorativeLines => DiagonalsUnlocked
        ? new[] { TopRow, BottomRow }
        : new[] { TopRow, BottomRow, DiagonalDown, DiagonalUp };

    // Decides the whole 3x3 grid without changing any state, so the UI can run the spin animation
    // first and only then Commit (the balance/streak shouldn't move before the reels have stopped).
    // Lucky 7s applies to every cell. Winnings are summed over every active line, and the spin
    // counts as a jackpot (for the streak) if ANY active line is 7-7-7.
    public SlotsSpinResult Spin()
    {
        var cells = new int[GridSize];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = UnityEngine.Random.value < CurrentSevenChance ? 0 : UnityEngine.Random.Range(1, SymbolCount);

        var active = ActiveLines;
        HideFakeWins(cells, active);

        double total = 0;
        bool jackpot = false;
        var winning = new bool[GridSize];
        foreach (var line in active)
        {
            double m = LineMultiplier(cells, line);
            if (m > 0)
            {
                total += m;
                foreach (int idx in line) winning[idx] = true;
            }
            if (cells[line[0]] == 0 && cells[line[1]] == 0 && cells[line[2]] == 0) jackpot = true;
        }

        return new SlotsSpinResult { cells = cells, winningCells = winning, multiplier = total, isJackpot = jackpot };
    }

    // With three rows showing, a decorative row or an un-bought diagonal could randomly line up
    // three identical symbols - a 7-7-7 that pays nothing would feel like a bug. Re-roll decorative
    // cells (ones on no active line) until no decorative line is a visible triple.
    void HideFakeWins(int[] cells, int[][] active)
    {
        var onActiveLine = new bool[GridSize];
        foreach (var line in active)
            foreach (int idx in line) onActiveLine[idx] = true;

        for (int attempt = 0; attempt < 50; attempt++)
        {
            bool changed = false;
            foreach (var line in DecorativeLines)
            {
                if (cells[line[0]] != cells[line[1]] || cells[line[1]] != cells[line[2]]) continue;
                foreach (int idx in line)
                {
                    if (onActiveLine[idx]) continue;
                    cells[idx] = UnityEngine.Random.Range(0, SymbolCount);
                    changed = true;
                    break;
                }
            }
            if (!changed) return;
        }
    }

    double LineMultiplier(int[] cells, int[] line)
    {
        int a = cells[line[0]], b = cells[line[1]], c = cells[line[2]];
        if (a == b && b == c) return a == 0 ? tripleMultipliers[0] : FruitTripleMultiplier(a);

        int sevens = (a == 0 ? 1 : 0) + (b == 0 ? 1 : 0) + (c == 0 ? 1 : 0);
        if (sevens == 2) return twoSevensMultiplier;
        if (a == b) return FruitPairMultiplier(a); // a can't be a 7 here: two matching 7s returned above
        return 0;
    }

    public double PayoutFor(SlotsSpinResult result) => result.multiplier * CurrentBet;

    public void Commit(SlotsSpinResult result)
    {
        TotalSpins++;
        Currency += PayoutFor(result);

        if (result.isJackpot) Streak++; else Streak = 0;
        if (Streak > BestStreak) BestStreak = Streak;
        if (Streak >= EndStreak) Finished = true;

        Save();
        OnStateChanged?.Invoke();
    }

    public bool TryBuySevenUpgrade()
    {
        if (SevenLevel >= sevenUpgradeCosts.Length) return false;
        return Spend(sevenUpgradeCosts[SevenLevel], () => SevenLevel++);
    }

    public bool TryBuyBetUpgrade()
    {
        if (BetLevel >= betUpgradeCosts.Length) return false;
        return Spend(betUpgradeCosts[BetLevel], () => BetLevel++);
    }

    public bool TryBuySpeedUpgrade()
    {
        if (SpeedLevel >= speedUpgradeCosts.Length) return false;
        return Spend(speedUpgradeCosts[SpeedLevel], () => SpeedLevel++);
    }

    // symbol is 1..5 (BAR..PLUM). Raises what that one fruit pays; each level costs double the last.
    public bool TryBuyFruitUpgrade(int symbol)
    {
        if (symbol < 1 || symbol >= SymbolCount || FruitMaxed(symbol)) return false;
        return Spend(FruitUpgradeCost(symbol), () => fruitLevels[symbol - 1]++);
    }

    public bool TryBuyAutoSpin()
    {
        if (AutoSpinUnlocked) return false;
        return Spend(autoSpinUnlockCost, () => AutoSpinUnlocked = true);
    }

    // Money from the Hi-Lo bonus game played on top of the machine.
    public void AwardBonus(double amount)
    {
        if (amount <= 0) return;
        Currency += amount;
        Save();
        OnStateChanged?.Invoke();
    }

    // One-time: makes both diagonals pay (and count toward the 7-7-7 streak) as well as the middle row.
    public bool TryBuyDiagonals()
    {
        if (DiagonalsUnlocked) return false;
        return Spend(diagonalsUnlockCost, () => DiagonalsUnlocked = true);
    }

    bool Spend(double cost, Action levelUp)
    {
        if (Currency < cost) return false;
        Currency -= cost;
        levelUp();
        Save();
        OnStateChanged?.Invoke();
        return true;
    }

    // Like the other tutorial flags, "seen the intro" isn't progress, so it survives a reset.
    public void MarkIntroSeen()
    {
        if (HasSeenIntro) return;
        HasSeenIntro = true;
        Save();
    }

    void ResetState()
    {
        Currency = 0;
        Streak = 0;
        BestStreak = 0;
        TotalSpins = 0;
        SevenLevel = 0;
        BetLevel = 0;
        SpeedLevel = 0;
        DiagonalsUnlocked = false;
        AutoSpinUnlocked = false;
        Array.Clear(fruitLevels, 0, fruitLevels.Length);
        Finished = false;
        Save();
        OnStateChanged?.Invoke();
    }

    // Used by GameManager.ResetProgress, which can run in the roulette scene where no
    // SlotsManager exists - keeps the intro-seen flag, wipes everything else.
    public static void ResetSaveFile()
    {
        var existing = ReadFile();
        WriteFile(new SlotsSaveData { hasSeenIntro = existing != null && existing.hasSeenIntro });
    }

    void Load()
    {
        var data = ReadFile();
        if (data == null) return;

        Currency = data.currency;
        Streak = data.streak;
        BestStreak = data.bestStreak;
        TotalSpins = data.totalSpins;
        SevenLevel = Mathf.Clamp(data.sevenLevel, 0, sevenChances.Length - 1);
        BetLevel = Mathf.Clamp(data.betLevel, 0, betValues.Length - 1);
        SpeedLevel = Mathf.Clamp(data.speedLevel, 0, spinSeconds.Length - 1);
        DiagonalsUnlocked = data.diagonals;
        AutoSpinUnlocked = data.autoSpin;
        if (data.fruitLevels != null)
            for (int i = 0; i < fruitLevels.Length && i < data.fruitLevels.Length; i++)
                fruitLevels[i] = Mathf.Clamp(data.fruitLevels[i], 0, fruitMaxLevel);
        Finished = data.finished;
        HasSeenIntro = data.hasSeenIntro;
    }

    void Save()
    {
        WriteFile(new SlotsSaveData
        {
            currency = Currency,
            streak = Streak,
            bestStreak = BestStreak,
            totalSpins = TotalSpins,
            sevenLevel = SevenLevel,
            betLevel = BetLevel,
            speedLevel = SpeedLevel,
            diagonals = DiagonalsUnlocked,
            autoSpin = AutoSpinUnlocked,
            fruitLevels = (int[])fruitLevels.Clone(),
            finished = Finished,
            hasSeenIntro = HasSeenIntro
        });
    }

    static SlotsSaveData ReadFile()
    {
        if (!File.Exists(SavePath)) return null;
        try
        {
            return JsonUtility.FromJson<SlotsSaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Slots save load failed: {e.Message}");
            return null;
        }
    }

    static void WriteFile(SlotsSaveData data)
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Slots save failed: {e.Message}");
        }
    }
}
