using TMPro;
using UnityEngine;

// Dims and disables interaction on the High Risk Table until it's purchased in the Upgrades
// shop. The board sits permanently stacked below the standard table (no tab switching), so
// this is what stops the player from placing real-money bets before unlocking it.
public class HighRiskLockController : MonoBehaviour
{
    public CanvasGroup boardGroup;
    public TextMeshProUGUI titleText;

    const float LockedAlpha = 0.45f;

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += Refresh;
        Refresh();
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= Refresh;
            GameManager.Instance.OnStateChanged += Refresh;
        }
        Refresh();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= Refresh;
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        bool unlocked = gm != null && gm.HighRiskUnlocked;

        if (boardGroup != null)
        {
            boardGroup.alpha = unlocked ? 1f : LockedAlpha;
            boardGroup.interactable = unlocked;
            boardGroup.blocksRaycasts = unlocked;
        }

        if (titleText != null)
            titleText.text = unlocked ? "High Risk Table" : "High Risk Table (Locked - unlock in Upgrades)";
    }
}
