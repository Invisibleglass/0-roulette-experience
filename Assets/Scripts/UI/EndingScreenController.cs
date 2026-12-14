using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingScreenController : MonoBehaviour
{
    public GameObject panel;
    public TextMeshProUGUI statsText;
    public CreditsController credits;
    public Button nextGameButton;
    public Button mainMenuButton;

    void Awake()
    {
        if (nextGameButton != null) nextGameButton.onClick.AddListener(() => LoadScene("Slots"));
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => LoadScene("MainMenu"));
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon += HandleWon;
            if (GameManager.Instance.HasWon) ShowWinScreen(GameManager.Instance.CurrentStreak, isNewWin: false);
        }
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWon -= HandleWon;
            GameManager.Instance.OnGameWon += HandleWon;
            // GameManager may not have existed yet during OnEnable, depending on init order.
            if (GameManager.Instance.HasWon && panel != null && !panel.activeSelf)
                ShowWinScreen(GameManager.Instance.CurrentStreak, isNewWin: false);
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameWon -= HandleWon;
    }

    void HandleWon(int finalStreak) => ShowWinScreen(finalStreak, isNewWin: true);

    static void LoadScene(string sceneName)
    {
        if (GameManager.Instance != null) GameManager.Instance.SaveState();
        SceneManager.LoadScene(sceneName);
    }

    // isNewWin is false when this scene just loaded with the game already beaten - the screen
    // still shows, but the 20-second fanfare shouldn't replay on every reload.
    void ShowWinScreen(int finalStreak, bool isNewWin)
    {
        var gm = GameManager.Instance;
        if (statsText != null)
        {
            statsText.text = $"You hit {finalStreak} zeros in a row!\n\n" +
                              $"Total spins: {gm.TotalSpins}\n" +
                              $"Final balance: ${gm.Currency:N0}";
        }
        if (panel != null) panel.SetActive(true);
        if (isNewWin) AudioManager.Instance?.PlayVictory();

        // Auto-plays once, the very first time the game is ever beaten. HasSeenCredits keeps
        // it from reopening on later reloads.
        if (gm != null && !gm.HasSeenCredits)
        {
            gm.MarkCreditsSeen();
            credits?.Open();
        }
    }
}
