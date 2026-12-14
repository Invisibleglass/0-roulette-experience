using System.Collections;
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

    // These three only appear once Auto Spin has been bought in the shop.
    public Button autoSpinButton;
    public TextMeshProUGUI autoSpinLabel;
    public Button hiLoButton;
    public HiLoOverlayController hiLoOverlay;

    bool autoOn;
    Coroutine autoRoutine;

    void Awake()
    {
        spinButton.onClick.AddListener(StartSpin);
        autoSpinButton.onClick.AddListener(ToggleAuto);
        hiLoButton.onClick.AddListener(() => hiLoOverlay.Open());
    }

    void OnEnable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged += RefreshAutoUi;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= RefreshAutoUi;
            GameManager.Instance.OnStateChanged += RefreshAutoUi;
            if (GameManager.Instance.HasWon) SetSpinEnabled(false);
        }
        RefreshAutoUi();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= RefreshAutoUi;
    }

    void RefreshAutoUi()
    {
        bool unlocked = GameManager.Instance != null && GameManager.Instance.AutoSpinUnlocked;
        autoSpinButton.gameObject.SetActive(unlocked);
        hiLoButton.gameObject.SetActive(unlocked);
        if (!unlocked && autoOn) SetAuto(false);
    }

    void ToggleAuto() => SetAuto(!autoOn);

    void SetAuto(bool on)
    {
        autoOn = on;
        if (autoSpinLabel != null) autoSpinLabel.text = on ? "Auto: ON" : "Auto: OFF";

        if (autoRoutine != null) StopCoroutine(autoRoutine);
        autoRoutine = on ? StartCoroutine(AutoLoop()) : null;
    }

    // Keeps spinning on its own. Waits out an in-progress spin and any open pause/settings menu,
    // and stops by itself once the game is won (SpinController locks spinning at that point).
    IEnumerator AutoLoop()
    {
        while (autoOn)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.HasWon) break;

            yield return new WaitUntil(() => !wheelSpinner.IsSpinning && !PauseMenuController.IsPaused);
            yield return new WaitForSeconds(gm.autoSpinDelay);

            if (!autoOn || gm.HasWon) break;
            if (wheelSpinner.IsSpinning || PauseMenuController.IsPaused) continue;

            StartSpin();
            yield return null;
        }
        autoRoutine = null;
        autoOn = false;
        if (autoSpinLabel != null) autoSpinLabel.text = "Auto: OFF";
    }

    void StartSpin()
    {
        if (wheelSpinner.IsSpinning) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.HasWon) return;

        SetSpinEnabled(false);
        bettingBoard.ClearHighlights();
        highRiskBoard?.ClearHighlights();
        if (resultText != null) resultText.text = "Spinning...";
        AudioManager.Instance?.PlaySpin(gm.CurrentSpinDuration);

        int result = RouletteEngine.ResolveSpin(gm.CurrentZeroProbability);

        wheelSpinner.SpinTo(result, gm.CurrentSpinDuration, () => OnSpinComplete(result));
    }

    void OnSpinComplete(int result)
    {
        AudioManager.Instance?.StopSpin();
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
