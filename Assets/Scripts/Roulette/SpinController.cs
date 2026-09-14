using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpinController : MonoBehaviour
{
    public WheelSpinner wheelSpinner;
    public BettingBoard bettingBoard;
    public BettingBoard highRiskBoard;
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
        highRiskBoard?.ClearHighlights();
        if (resultText != null) resultText.text = "Spinning...";
        AudioManager.Instance?.PlaySpin();

        int result = RouletteEngine.ResolveSpin(gm.CurrentZeroProbability);

        wheelSpinner.SpinTo(result, gm.CurrentSpinDuration, () => OnSpinComplete(result));
    }

    void OnSpinComplete(int result)
    {
        var gm = GameManager.Instance;
        double totalWinnings = 0;
        int betsPlaced = 0;
        int betsWon = 0;

        ResolveBoard(bettingBoard, result, gm.CurrentMultiplier, ref totalWinnings, ref betsPlaced, ref betsWon);
        ResolveBoard(highRiskBoard, result, gm.CurrentMultiplier, ref totalWinnings, ref betsPlaced, ref betsWon);

        bettingBoard.HighlightWinners(result);
        highRiskBoard?.HighlightWinners(result);
        gm.RegisterSpinResult(result, totalWinnings);
        if (totalWinnings > 0) AudioManager.Instance?.PlayWin();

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

    // Resolves every placed chip on one board via its own polymorphic ResolveBet, so the free
    // standard-board chips and the real-money high risk chip each apply their own win/loss
    // rules while sharing this single spin result.
    static void ResolveBoard(BettingBoard board, int result, double multiplier, ref double totalWinnings, ref int betsPlaced, ref int betsWon)
    {
        if (board == null) return;
        foreach (var chip in board.Chips)
        {
            if (chip == null || !chip.gameObject.activeInHierarchy || !chip.IsPlaced) continue;
            betsPlaced++;
            double winnings = chip.ResolveBet(result, multiplier);
            if (winnings > 0)
            {
                betsWon++;
                totalWinnings += winnings;
            }
        }
    }
}
