using TMPro;
using UnityEngine;

public class EndingScreenController : MonoBehaviour
{
    public GameObject panel;
    public TextMeshProUGUI statsText;

    void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon += HandleWon;
            if (GameManager.Instance.HasWon) HandleWon(GameManager.Instance.CurrentStreak);
        }
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon -= HandleWon;
            GameManager.Instance.OnGameWon += HandleWon;
            if (GameManager.Instance.HasWon) HandleWon(GameManager.Instance.CurrentStreak);
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameWon -= HandleWon;
    }

    void HandleWon(int finalStreak)
    {
        var gm = GameManager.Instance;
        if (statsText != null)
        {
            statsText.text = $"You hit {finalStreak} zeros in a row!\n\n" +
                              $"Total spins: {gm.TotalSpins}\n" +
                              $"Final balance: ${gm.Currency:N0}";
        }
        if (panel != null) panel.SetActive(true);
    }
}
