using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpinController : MonoBehaviour
{
    public WheelSpinner wheelSpinner;
    public BettingBoard bettingBoard;
    public Button spinButton;
    public TextMeshProUGUI resultText;

    void Awake()
    {
        spinButton.onClick.AddListener(OnSpinClicked);
    }

    void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.HasWon)
            SetSpinEnabled(false);
    }

    void OnSpinClicked()
    {
        if (wheelSpinner.IsSpinning) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.HasWon) return;

        SetSpinEnabled(false);
        bettingBoard.ClearHighlights();
        if (resultText != null) resultText.text = "Spinning...";

        int result = RouletteEngine.ResolveSpin(gm.CurrentZeroProbability);

        wheelSpinner.SpinTo(result, () => OnSpinComplete(result));
    }

    void OnSpinComplete(int result)
    {
        var gm = GameManager.Instance;
        double totalWinnings = 0;
        int betsPlaced = 0;
        int betsWon = 0;

        foreach (var chip in bettingBoard.Chips)
        {
            if (chip == null || !chip.gameObject.activeInHierarchy || !chip.IsPlaced) continue;
            betsPlaced++;
            double winnings = RouletteEngine.ComputeWinnings(chip.PlacedSelection, result, gm.GetChipTokenValue(chip.chipIndex), gm.CurrentMultiplier);
            if (winnings > 0)
            {
                betsWon++;
                totalWinnings += winnings;
            }
        }

        bettingBoard.HighlightWinners(result);
        gm.RegisterSpinResult(result, totalWinnings);

        if (resultText != null)
        {
            string colorName = RouletteData.GetColor(result).ToString();
            string betMsg = betsPlaced == 0 ? "" :
                betsWon > 0 ? $"  {betsWon}/{betsPlaced} bets won, +${totalWinnings:N0}!" : "  All bets lost.";
            resultText.text = $"Landed on {result} ({colorName}).{betMsg}";
        }

        if (!gm.HasWon)
            SetSpinEnabled(true);
    }

    void SetSpinEnabled(bool enabled)
    {
        spinButton.interactable = enabled;
    }
}
