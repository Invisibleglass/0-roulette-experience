using TMPro;
using UnityEngine;

public class HUDController : MonoBehaviour
{
    public TextMeshProUGUI balanceText;
    public TextMeshProUGUI streakText;
    public TextMeshProUGUI bestStreakText;
    public TextMeshProUGUI zeroOddsText;
    public TextMeshProUGUI multiplierText;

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
        // In case this HUD enabled before GameManager.Awake ran.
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

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (balanceText != null) balanceText.text = $"${gm.Currency:N0}";
        if (streakText != null) streakText.text = $"Streak: {gm.CurrentStreak} / {gm.streakTarget}";
        if (bestStreakText != null) bestStreakText.text = $"Best: {gm.BestStreak}";
        if (zeroOddsText != null) zeroOddsText.text = $"Zero odds: {gm.CurrentZeroProbability * 100f:0.0}%";
        if (multiplierText != null) multiplierText.text = $"Multiplier: x{gm.CurrentMultiplier:0.00}";
    }
}
