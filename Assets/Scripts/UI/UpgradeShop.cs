using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class UpgradeRowUI
{
    public GameObject rowObject;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI valueText;
    public Button buyButton;
    public TextMeshProUGUI costText;
    public Image progressFill;
}

public class UpgradeShop : MonoBehaviour
{
    public UpgradeRowUI zeroOddsRow;
    public UpgradeRowUI multiplierRow;
    public UpgradeRowUI chipCountRow;
    public UpgradeRowUI spinSpeedRow;
    public UpgradeRowUI highRiskRow;
    public UpgradeRowUI autoSpinRow;

    // One row per chip slot (index-aligned with BettingBoard.Chips / BetChip.chipIndex).
    // Row 0 (the free base chip) is always visible; the rest stay hidden until that
    // chip has been unlocked via the Extra Chips upgrade.
    public UpgradeRowUI[] chipTokenRows;

    void Awake()
    {
        zeroOddsRow.buyButton.onClick.AddListener(OnBuyZeroOdds);
        multiplierRow.buyButton.onClick.AddListener(OnBuyMultiplier);
        chipCountRow.buyButton.onClick.AddListener(OnBuyChipCount);
        spinSpeedRow.buyButton.onClick.AddListener(OnBuySpinSpeed);
        highRiskRow.buyButton.onClick.AddListener(OnBuyHighRisk);
        autoSpinRow.buyButton.onClick.AddListener(OnBuyAutoSpin);

        for (int i = 0; i < chipTokenRows.Length; i++)
        {
            int chipIndex = i; // capture for the closure
            chipTokenRows[i].buyButton.onClick.AddListener(() => BuyAndPlayClick(() => GameManager.Instance.TryBuyChipTokenUpgrade(chipIndex)));
        }
    }

    // Buy buttons are already disabled when unaffordable, so this should basically always
    // succeed, but only chime on an actual purchase rather than unconditionally on click.
    static void BuyAndPlayClick(System.Func<bool> tryBuy)
    {
        if (tryBuy()) AudioManager.Instance?.PlayUiClick();
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged += Refresh;
            Refresh();
        }
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= Refresh;
            GameManager.Instance.OnStateChanged += Refresh;
            Refresh();
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= Refresh;
    }

    void OnBuyZeroOdds() => BuyAndPlayClick(GameManager.Instance.TryBuyZeroOddsUpgrade);
    void OnBuyMultiplier() => BuyAndPlayClick(GameManager.Instance.TryBuyMultiplierUpgrade);
    void OnBuyChipCount() => BuyAndPlayClick(GameManager.Instance.TryBuyChipCountUpgrade);
    void OnBuySpinSpeed() => BuyAndPlayClick(GameManager.Instance.TryBuySpinSpeedUpgrade);
    void OnBuyHighRisk() => BuyAndPlayClick(GameManager.Instance.TryBuyHighRiskUnlock);
    void OnBuyAutoSpin() => BuyAndPlayClick(GameManager.Instance.TryBuyAutoSpinUnlock);

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        SetRow(zeroOddsRow, "Zero Odds", $"{gm.CurrentZeroProbability * 100f:0.0}%",
            gm.ZeroOddsLevel < gm.zeroOddsUpgradeCosts.Length,
            gm.ZeroOddsLevel < gm.zeroOddsUpgradeCosts.Length ? gm.zeroOddsUpgradeCosts[gm.ZeroOddsLevel] : (double?)null,
            gm.Currency, gm.ZeroOddsLevel, gm.zeroOddsUpgradeCosts.Length);

        SetRow(multiplierRow, "Win Multiplier", $"x{gm.CurrentMultiplier:0.00}",
            gm.MultiplierLevel < gm.multiplierUpgradeCosts.Length,
            gm.MultiplierLevel < gm.multiplierUpgradeCosts.Length ? gm.multiplierUpgradeCosts[gm.MultiplierLevel] : (double?)null,
            gm.Currency, gm.MultiplierLevel, gm.multiplierUpgradeCosts.Length);

        SetRow(chipCountRow, "Extra Chips", $"{gm.CurrentChipCount} chip{(gm.CurrentChipCount == 1 ? "" : "s")}",
            gm.ChipCountLevel < gm.chipCountUpgradeCosts.Length,
            gm.ChipCountLevel < gm.chipCountUpgradeCosts.Length ? gm.chipCountUpgradeCosts[gm.ChipCountLevel] : (double?)null,
            gm.Currency, gm.ChipCountLevel, gm.chipCountUpgradeCosts.Length);

        SetRow(spinSpeedRow, "Ball Speed", $"{gm.CurrentSpinDuration:0.00}s",
            gm.SpinSpeedLevel < gm.spinSpeedUpgradeCosts.Length,
            gm.SpinSpeedLevel < gm.spinSpeedUpgradeCosts.Length ? gm.spinSpeedUpgradeCosts[gm.SpinSpeedLevel] : (double?)null,
            gm.Currency, gm.SpinSpeedLevel, gm.spinSpeedUpgradeCosts.Length);

        RefreshHighRiskRow(gm);
        RefreshAutoSpinRow(gm);

        for (int i = 0; i < chipTokenRows.Length; i++)
        {
            var row = chipTokenRows[i];
            bool unlocked = i < gm.CurrentChipCount;
            if (row.rowObject != null) row.rowObject.SetActive(unlocked);
            if (!unlocked) continue;

            int level = gm.GetChipTokenLevel(i);
            bool hasNextLevel = level < gm.tokenUpgradeCosts.Length;
            SetRow(row, $"Token #{i + 1} Value", $"${gm.GetChipTokenValue(i):N0}",
                hasNextLevel, hasNextLevel ? gm.tokenUpgradeCosts[level] : (double?)null, gm.Currency,
                level, gm.tokenUpgradeCosts.Length);
        }
    }

    // One-time purchase: unlocks the Auto toggle and the Hi-Lo bonus game button next to SPIN.
    void RefreshAutoSpinRow(GameManager gm)
    {
        var row = autoSpinRow;
        row.titleText.text = "Auto Spin";
        row.progressFill.fillAmount = gm.AutoSpinUnlocked ? 1f : 0f;

        if (gm.AutoSpinUnlocked)
        {
            row.valueText.text = "Unlocked";
            row.costText.text = "OWNED";
            row.buyButton.interactable = false;
            return;
        }

        row.valueText.text = "+ Hi-Lo";
        row.costText.text = $"${gm.autoSpinUnlockCost:N0}";
        row.buyButton.interactable = gm.Currency >= gm.autoSpinUnlockCost;
    }

    // Not a leveled upgrade like the others (just a one-time unlock gated on lifetime earnings),
    // so it gets its own refresh logic instead of squeezing into SetRow's level/cost shape.
    void RefreshHighRiskRow(GameManager gm)
    {
        var row = highRiskRow;
        if (row.titleText != null) row.titleText.text = "High Risk Table";

        if (gm.HighRiskUnlocked)
        {
            if (row.valueText != null) row.valueText.text = "Unlocked";
            if (row.progressFill != null) row.progressFill.fillAmount = 1f;
            if (row.costText != null) row.costText.text = "OWNED";
            row.buyButton.interactable = false;
            return;
        }

        double progress = gm.highRiskUnlockEarningsThreshold > 0
            ? gm.TotalCurrencyEarned / gm.highRiskUnlockEarningsThreshold : 1;
        if (row.progressFill != null) row.progressFill.fillAmount = Mathf.Clamp01((float)progress);

        if (!gm.HighRiskUnlockAvailable)
        {
            if (row.valueText != null) row.valueText.text = "Locked";
            if (row.costText != null) row.costText.text = $"Earn ${gm.highRiskUnlockEarningsThreshold:N0} total";
            row.buyButton.interactable = false;
            return;
        }

        if (row.valueText != null) row.valueText.text = "Ready!";
        if (row.costText != null) row.costText.text = $"${gm.highRiskUnlockCost:N0}";
        row.buyButton.interactable = gm.Currency >= gm.highRiskUnlockCost;
    }

    void SetRow(UpgradeRowUI row, string title, string value, bool hasNextLevel, double? cost, double currency, int level, int maxLevel)
    {
        if (row.titleText != null) row.titleText.text = title;
        if (row.valueText != null) row.valueText.text = value;
        if (row.progressFill != null) row.progressFill.fillAmount = maxLevel > 0 ? (float)level / maxLevel : 1f;

        if (!hasNextLevel)
        {
            if (row.costText != null) row.costText.text = "MAX";
            row.buyButton.interactable = false;
            return;
        }

        if (row.costText != null) row.costText.text = $"${cost:N0}";
        row.buyButton.interactable = currency >= cost.Value;
    }
}
