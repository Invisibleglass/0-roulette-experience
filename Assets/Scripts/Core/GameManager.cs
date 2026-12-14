using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    const int HistoryCapacity = 10;

    // 1 free base chip + this many purchasable extra chip slots. Must match the
    // editor scene builder's chip tray slot count and the length of chipCountUpgradeCosts + 1.
    public const int MaxChipSlots = 6;

    [Header("Streak")]
    public int streakTarget = 10;

    [Header("Per-chip token value upgrade ($ per level). Each chip levels up independently. Edit freely to rebalance.")]
    public double[] tokenValues = { 1, 2, 5, 10, 25, 50, 100, 250, 500, 1000 };
    public double[] tokenUpgradeCosts = { 50, 150, 400, 1000, 2500, 6000, 15000, 40000, 100000 };

    [Header("Chip color per token-value tier (index-aligned with tokenValues), like real poker chip denominations")]
    public Color[] chipTierColors =
    {
        new Color(0.92f, 0.92f, 0.90f), // $1 - white
        new Color(0.75f, 0.75f, 0.75f), // $2 - light gray
        new Color(0.75f, 0.15f, 0.15f), // $5 - red
        new Color(0.15f, 0.35f, 0.75f), // $10 - blue
        new Color(0.15f, 0.55f, 0.25f), // $25 - green
        new Color(0.85f, 0.45f, 0.10f), // $50 - orange
        new Color(0.12f, 0.12f, 0.12f), // $100 - black
        new Color(0.45f, 0.15f, 0.55f), // $250 - purple
        new Color(0.80f, 0.20f, 0.55f), // $500 - pink
        new Color(0.85f, 0.70f, 0.15f), // $1000 - gold
    };

    [Header("Zero-odds upgrade (probability of landing on 0 per level)")]
    // Top level is ~95% per spin, which makes a 10-in-a-row a ~60% shot per attempt (0.95^10) instead of
    // the old 40% cap's ~0.01%. Each step is still a noticeable jump, so every upgrade feels meaningful.
    public float[] zeroProbabilities = { 1f / 37f, 0.10f, 0.20f, 0.32f, 0.45f, 0.58f, 0.70f, 0.80f, 0.88f, 0.95f };
    public double[] zeroOddsUpgradeCosts = { 100, 300, 800, 2000, 5000, 12000, 30000, 70000, 150000 };

    [Header("Win multiplier upgrade (applied to all bet winnings)")]
    public double[] multipliers = { 1.0, 1.25, 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 7.5, 10.0 };
    public double[] multiplierUpgradeCosts = { 80, 250, 600, 1500, 4000, 9000, 20000, 50000, 120000 };

    [Header("Extra chips upgrade (additional simultaneous bets). Kept cheap for testing.")]
    public double[] chipCountUpgradeCosts = { 10, 30, 75, 150, 300 };

    [Header("Ball speed upgrade (seconds for the ball to settle into a pocket - lower is faster)")]
    public float[] spinDurations = { 3.0f, 2.6f, 2.2f, 1.9f, 1.6f, 1.35f, 1.1f, 0.9f, 0.75f };
    public double[] spinSpeedUpgradeCosts = { 60, 200, 500, 1200, 3000, 7000, 16000, 40000 };

    [Header("High Risk Table unlock - only purchasable once lifetime earnings reach the threshold")]
    public double highRiskUnlockCost = 500;
    public double highRiskUnlockEarningsThreshold = 1000;

    [Header("High Risk Table payout - multiplies winnings on top of the standard table's own payout odds and win multiplier")]
    public double highRiskPayoutMultiplier = 2.0;

    [Header("Auto Spin unlock (one-time purchase). Buying it also unlocks the Hi-Lo bonus game button.")]
    public double autoSpinUnlockCost = 2500;
    public float autoSpinDelay = 0.6f; // pause between automatic spins

    [Header("Hi-Lo bonus game (opened from roulette once Auto Spin is unlocked). Pays into the roulette balance.")]
    public double hiLoBasePayout = 25;  // per correct guess at payout level 0; each 10-in-a-row adds +1x of this, then the win multiplier applies

    public double Currency { get; private set; }
    public int CurrentStreak { get; private set; }
    public int BestStreak { get; private set; }
    public int TotalSpins { get; private set; }
    public bool HasWon { get; private set; }

    public int ZeroOddsLevel { get; private set; }
    public int MultiplierLevel { get; private set; }
    public int ChipCountLevel { get; private set; }
    public int SpinSpeedLevel { get; private set; }

    // Gross winnings ever earned (never reduced by spending), used purely to gate the High
    // Risk Table unlock - a player who's earned and then spent $1000 should still qualify.
    public double TotalCurrencyEarned { get; private set; }
    public bool HighRiskUnlocked { get; private set; }
    public bool AutoSpinUnlocked { get; private set; }
    public int HiLoLevel { get; private set; } // times the Hi-Lo bonus game has been cleared with 10 correct guesses in a row
    public bool HighRiskUnlockAvailable => !HighRiskUnlocked && TotalCurrencyEarned >= highRiskUnlockEarningsThreshold;

    public bool HasSeenTutorial { get; private set; }
    public bool HasSeenCredits { get; private set; }

    int[] chipTokenLevels = new int[MaxChipSlots];

    public float CurrentZeroProbability => zeroProbabilities[ZeroOddsLevel];
    public double CurrentMultiplier => multipliers[MultiplierLevel];
    public int CurrentChipCount => 1 + ChipCountLevel; // the free base chip plus any purchased ones
    public float CurrentSpinDuration => spinDurations[SpinSpeedLevel];

    public int GetChipTokenLevel(int chipIndex) => chipTokenLevels[chipIndex];
    public double GetChipTokenValue(int chipIndex) => tokenValues[Mathf.Clamp(chipTokenLevels[chipIndex], 0, tokenValues.Length - 1)];

    readonly List<int> recentResults = new List<int>();
    public IReadOnlyList<int> RecentResults => recentResults; // most recent first, capped at HistoryCapacity

    public event Action OnStateChanged;
    public event Action<int> OnGameWon;

    // Fired by ResetProgress so other games' managers (SlotsManager) can reset their own live state.
    public event Action OnProgressReset;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadState();
    }

    void OnApplicationQuit() => SaveState();
    void OnApplicationPause(bool paused) { if (paused) SaveState(); }

    public void RegisterSpinResult(int result, double winnings)
    {
        TotalSpins++;
        Currency += winnings;
        if (winnings > 0) TotalCurrencyEarned += winnings;

        if (result == 0)
            CurrentStreak++;
        else
            CurrentStreak = 0;

        if (CurrentStreak > BestStreak) BestStreak = CurrentStreak;

        recentResults.Insert(0, result);
        if (recentResults.Count > HistoryCapacity) recentResults.RemoveAt(recentResults.Count - 1);

        if (!HasWon && CurrentStreak >= streakTarget)
        {
            HasWon = true;
            OnGameWon?.Invoke(CurrentStreak);
        }

        SaveState();
        OnStateChanged?.Invoke();
    }

    public bool TryBuyChipTokenUpgrade(int chipIndex)
    {
        if (chipIndex < 0 || chipIndex >= MaxChipSlots) return false;
        int level = chipTokenLevels[chipIndex];
        if (level >= tokenUpgradeCosts.Length) return false;
        double cost = tokenUpgradeCosts[level];
        if (Currency < cost) return false;
        Currency -= cost;
        chipTokenLevels[chipIndex] = level + 1;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    public bool TryBuyZeroOddsUpgrade()
    {
        if (ZeroOddsLevel >= zeroOddsUpgradeCosts.Length) return false;
        double cost = zeroOddsUpgradeCosts[ZeroOddsLevel];
        if (Currency < cost) return false;
        Currency -= cost;
        ZeroOddsLevel++;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    public bool TryBuyMultiplierUpgrade()
    {
        if (MultiplierLevel >= multiplierUpgradeCosts.Length) return false;
        double cost = multiplierUpgradeCosts[MultiplierLevel];
        if (Currency < cost) return false;
        Currency -= cost;
        MultiplierLevel++;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    public bool TryBuyChipCountUpgrade()
    {
        if (ChipCountLevel >= chipCountUpgradeCosts.Length) return false;
        double cost = chipCountUpgradeCosts[ChipCountLevel];
        if (Currency < cost) return false;
        Currency -= cost;
        ChipCountLevel++;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    public bool TryBuySpinSpeedUpgrade()
    {
        if (SpinSpeedLevel >= spinSpeedUpgradeCosts.Length) return false;
        double cost = spinSpeedUpgradeCosts[SpinSpeedLevel];
        if (Currency < cost) return false;
        Currency -= cost;
        SpinSpeedLevel++;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    // Not tied to save-reset - re-seeing the tutorial isn't "progress" the player would want
    // to redo, so this stays true even after a Reset Save.
    public void MarkTutorialSeen()
    {
        if (HasSeenTutorial) return;
        HasSeenTutorial = true;
        SaveState();
    }

    // Same reasoning as MarkTutorialSeen - the credits auto-playing once after the first ever
    // win isn't "progress" either, so this also survives a Reset Save. Players can always
    // rewatch via the Main Menu's Credits button regardless.
    public void MarkCreditsSeen()
    {
        if (HasSeenCredits) return;
        HasSeenCredits = true;
        SaveState();
    }

    public bool TryBuyHighRiskUnlock()
    {
        if (!HighRiskUnlockAvailable) return false;
        if (Currency < highRiskUnlockCost) return false;
        Currency -= highRiskUnlockCost;
        HighRiskUnlocked = true;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    public bool TryBuyAutoSpinUnlock()
    {
        if (AutoSpinUnlocked) return false;
        if (Currency < autoSpinUnlockCost) return false;
        Currency -= autoSpinUnlockCost;
        AutoSpinUnlocked = true;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    // Money earned outside a roulette spin (the Hi-Lo bonus game). Unlike AddCurrency this counts
    // as lifetime earnings, so it also helps toward the High Risk Table's earnings threshold.
    public void AwardBonus(double amount)
    {
        if (amount <= 0) return;
        Currency += amount;
        TotalCurrencyEarned += amount;
        SaveState();
        OnStateChanged?.Invoke();
    }

    // The Hi-Lo bonus game's only progression: every 10 correct guesses in a row permanently
    // raises what it pays. (Its odds never change - the cards are a plain fair draw.)
    public void RaiseHiLoLevel()
    {
        HiLoLevel++;
        SaveState();
        OnStateChanged?.Invoke();
    }

    // Lets a chip take real money off the balance at bet-placement time (the High Risk Table
    // actually stakes currency, unlike the free tokens on the standard board).
    public bool TrySpendCurrency(double amount)
    {
        if (amount <= 0) return true;
        if (Currency < amount) return false;
        Currency -= amount;
        SaveState();
        OnStateChanged?.Invoke();
        return true;
    }

    // Refunds a stake (bet pulled back before spinning) or pays out a win. Does not count
    // towards TotalCurrencyEarned on its own - RegisterSpinResult is what tracks that, since
    // it already receives the high risk table's net payout as part of the spin's winnings.
    public void AddCurrency(double amount)
    {
        if (amount == 0) return;
        Currency += amount;
        SaveState();
        OnStateChanged?.Invoke();
    }

    public void ResetProgress()
    {
        Currency = 0;
        CurrentStreak = 0;
        BestStreak = 0;
        chipTokenLevels = new int[MaxChipSlots];
        ZeroOddsLevel = 0;
        MultiplierLevel = 0;
        ChipCountLevel = 0;
        SpinSpeedLevel = 0;
        HasWon = false;
        TotalSpins = 0;
        TotalCurrencyEarned = 0;
        HighRiskUnlocked = false;
        AutoSpinUnlocked = false;
        HiLoLevel = 0;
        recentResults.Clear();
        SaveSystem.DeleteSave();
        SlotsManager.ResetSaveFile();
        OnProgressReset?.Invoke();
        OnStateChanged?.Invoke();
    }

    void LoadState()
    {
        SaveData data = SaveSystem.Load();
        if (data == null) return;

        Currency = data.currency;
        CurrentStreak = data.currentStreak;
        BestStreak = data.bestStreak;
        ZeroOddsLevel = Mathf.Clamp(data.zeroOddsLevel, 0, zeroProbabilities.Length - 1);
        MultiplierLevel = Mathf.Clamp(data.multiplierLevel, 0, multipliers.Length - 1);
        ChipCountLevel = Mathf.Clamp(data.chipCountLevel, 0, chipCountUpgradeCosts.Length);
        SpinSpeedLevel = Mathf.Clamp(data.spinSpeedLevel, 0, spinDurations.Length - 1);
        HasWon = data.hasWon;
        TotalSpins = data.totalSpins;
        TotalCurrencyEarned = data.totalCurrencyEarned;
        HighRiskUnlocked = data.highRiskUnlocked;
        AutoSpinUnlocked = data.autoSpinUnlocked;
        HiLoLevel = Mathf.Max(0, data.hiLoLevel);
        HasSeenTutorial = data.hasSeenTutorial;
        HasSeenCredits = data.hasSeenCredits;
        recentResults.Clear();
        if (data.recentResults != null) recentResults.AddRange(data.recentResults);

        chipTokenLevels = new int[MaxChipSlots];
        if (data.chipTokenLevels != null)
        {
            for (int i = 0; i < MaxChipSlots && i < data.chipTokenLevels.Length; i++)
                chipTokenLevels[i] = Mathf.Clamp(data.chipTokenLevels[i], 0, tokenValues.Length - 1);
        }
    }

    public void SaveState()
    {
        SaveSystem.Save(new SaveData
        {
            currency = Currency,
            currentStreak = CurrentStreak,
            bestStreak = BestStreak,
            zeroOddsLevel = ZeroOddsLevel,
            multiplierLevel = MultiplierLevel,
            chipCountLevel = ChipCountLevel,
            spinSpeedLevel = SpinSpeedLevel,
            hasWon = HasWon,
            totalSpins = TotalSpins,
            totalCurrencyEarned = TotalCurrencyEarned,
            highRiskUnlocked = HighRiskUnlocked,
            autoSpinUnlocked = AutoSpinUnlocked,
            hiLoLevel = HiLoLevel,
            hasSeenTutorial = HasSeenTutorial,
            hasSeenCredits = HasSeenCredits,
            recentResults = new List<int>(recentResults),
            chipTokenLevels = (int[])chipTokenLevels.Clone()
        });
    }
}
