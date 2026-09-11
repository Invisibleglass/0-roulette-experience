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
}

public class UpgradeShop : MonoBehaviour
{
    public UpgradeRowUI zeroOddsRow;
    public UpgradeRowUI multiplierRow;
    public UpgradeRowUI chipCountRow;

    // One row per chip slot (index-aligned with BettingBoard.Chips / BetChip.chipIndex).
    // Row 0 (the free base chip) is always visible; the rest stay hidden until that
    // chip has been unlocked via the Extra Chips upgrade.
    public UpgradeRowUI[] chipTokenRows;

    void Awake()
    {
        zeroOddsRow.buyButton.onClick.AddListener(OnBuyZeroOdds);
        multiplierRow.buyButton.onClick.AddListener(OnBuyMultiplier);
        chipCountRow.buyButton.onClick.AddListener(OnBuyChipCount);

        for (int i = 0; i < chipTokenRows.Length; i++)
        {
            int chipIndex = i; // capture for the closure
            chipTokenRows[i].buyButton.onClick.AddListener(() => GameManager.Instance.TryBuyChipTokenUpgrade(chipIndex));
        }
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

    void OnBuyZeroOdds() => GameManager.Instance.TryBuyZeroOddsUpgrade();
    void OnBuyMultiplier() => GameManager.Instance.TryBuyMultiplierUpgrade();
    void OnBuyChipCount() => GameManager.Instance.TryBuyChipCountUpgrade();

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        SetRow(zeroOddsRow, "Zero Odds", $"{gm.CurrentZeroProbability * 100f:0.0}%",
            gm.ZeroOddsLevel < gm.zeroOddsUpgradeCosts.Length,
            gm.ZeroOddsLevel < gm.zeroOddsUpgradeCosts.Length ? gm.zeroOddsUpgradeCosts[gm.ZeroOddsLevel] : (double?)null,
            gm.Currency);

        SetRow(multiplierRow, "Win Multiplier", $"x{gm.CurrentMultiplier:0.00}",
            gm.MultiplierLevel < gm.multiplierUpgradeCosts.Length,
            gm.MultiplierLevel < gm.multiplierUpgradeCosts.Length ? gm.multiplierUpgradeCosts[gm.MultiplierLevel] : (double?)null,
            gm.Currency);

        SetRow(chipCountRow, "Extra Chips", $"{gm.CurrentChipCount} chip{(gm.CurrentChipCount == 1 ? "" : "s")}",
            gm.ChipCountLevel < gm.chipCountUpgradeCosts.Length,
            gm.ChipCountLevel < gm.chipCountUpgradeCosts.Length ? gm.chipCountUpgradeCosts[gm.ChipCountLevel] : (double?)null,
            gm.Currency);

        for (int i = 0; i < chipTokenRows.Length; i++)
        {
            var row = chipTokenRows[i];
            bool unlocked = i < gm.CurrentChipCount;
            if (row.rowObject != null) row.rowObject.SetActive(unlocked);
            if (!unlocked) continue;

            int level = gm.GetChipTokenLevel(i);
            bool hasNextLevel = level < gm.tokenUpgradeCosts.Length;
            SetRow(row, $"Token #{i + 1} Value", $"${gm.GetChipTokenValue(i):N0}",
                hasNextLevel, hasNextLevel ? gm.tokenUpgradeCosts[level] : (double?)null, gm.Currency);
        }
    }

    void SetRow(UpgradeRowUI row, string title, string value, bool hasNextLevel, double? cost, double currency)
    {
        if (row.titleText != null) row.titleText.text = title;
        if (row.valueText != null) row.valueText.text = value;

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
