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

    [Header("Zero-odds upgrade (probability of landing on 0 per level)")]
    public float[] zeroProbabilities = { 1f / 37f, 0.05f, 0.08f, 0.12f, 0.16f, 0.20f, 0.25f, 0.30f, 0.35f, 0.40f };
    public double[] zeroOddsUpgradeCosts = { 100, 300, 800, 2000, 5000, 12000, 30000, 70000, 150000 };

    [Header("Win multiplier upgrade (applied to all bet winnings)")]
    public double[] multipliers = { 1.0, 1.25, 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 7.5, 10.0 };
    public double[] multiplierUpgradeCosts = { 80, 250, 600, 1500, 4000, 9000, 20000, 50000, 120000 };

    [Header("Extra chips upgrade (additional simultaneous bets). Kept cheap for testing.")]
    public double[] chipCountUpgradeCosts = { 10, 30, 75, 150, 300 };

    public double Currency { get; private set; }
    public int CurrentStreak { get; private set; }
    public int BestStreak { get; private set; }
    public int TotalSpins { get; private set; }
    public bool HasWon { get; private set; }

    public int ZeroOddsLevel { get; private set; }
    public int MultiplierLevel { get; private set; }
    public int ChipCountLevel { get; private set; }

    int[] chipTokenLevels = new int[MaxChipSlots];

    public float CurrentZeroProbability => zeroProbabilities[ZeroOddsLevel];
    public double CurrentMultiplier => multipliers[MultiplierLevel];
    public int CurrentChipCount => 1 + ChipCountLevel; // the free base chip plus any purchased ones

    public int GetChipTokenLevel(int chipIndex) => chipTokenLevels[chipIndex];
    public double GetChipTokenValue(int chipIndex) => tokenValues[Mathf.Clamp(chipTokenLevels[chipIndex], 0, tokenValues.Length - 1)];

    readonly List<int> recentResults = new List<int>();
    public IReadOnlyList<int> RecentResults => recentResults; // most recent first, capped at HistoryCapacity

    public event Action OnStateChanged;
    public event Action<int> OnGameWon;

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

    public void ResetProgress()
    {
        Currency = 0;
        CurrentStreak = 0;
        BestStreak = 0;
        chipTokenLevels = new int[MaxChipSlots];
        ZeroOddsLevel = 0;
        MultiplierLevel = 0;
        ChipCountLevel = 0;
        HasWon = false;
        TotalSpins = 0;
        recentResults.Clear();
        SaveSystem.DeleteSave();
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
        HasWon = data.hasWon;
        TotalSpins = data.totalSpins;
        recentResults.Clear();
        if (data.recentResults != null) recentResults.AddRange(data.recentResults);

        chipTokenLevels = new int[MaxChipSlots];
        if (data.chipTokenLevels != null)
        {
            for (int i = 0; i < MaxChipSlots && i < data.chipTokenLevels.Length; i++)
                chipTokenLevels[i] = Mathf.Clamp(data.chipTokenLevels[i], 0, tokenValues.Length - 1);
        }
    }

    void SaveState()
    {
        SaveSystem.Save(new SaveData
        {
            currency = Currency,
            currentStreak = CurrentStreak,
            bestStreak = BestStreak,
            zeroOddsLevel = ZeroOddsLevel,
            multiplierLevel = MultiplierLevel,
            chipCountLevel = ChipCountLevel,
            hasWon = HasWon,
            totalSpins = TotalSpins,
            recentResults = new List<int>(recentResults),
            chipTokenLevels = (int[])chipTokenLevels.Clone()
        });
    }
}
