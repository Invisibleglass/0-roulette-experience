using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public Button playButton;
    public Button quitButton;
    public Button settingsButton;
    public Button settingsBackButton;
    public GameObject settingsPanel;
    public Button howToPlayButton;
    public TutorialController tutorial;
    public Button creditsButton;
    public CreditsController credits;

    void Awake()
    {
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(Quit);
        settingsButton.onClick.AddListener(OpenSettings);
        settingsBackButton.onClick.AddListener(CloseSettings);
        howToPlayButton.onClick.AddListener(OpenTutorial);
        creditsButton.onClick.AddListener(OpenCredits);
    }

    // Roulette is a "true ending" that locks further spins, so once it's beaten there's nothing
    // left to do there - Play picks up at the next game instead of dropping back on the win screen.
    void Play()
    {
        bool rouletteBeaten = GameManager.Instance != null && GameManager.Instance.HasWon;
        SceneManager.LoadScene(rouletteBeaten ? "Slots" : "RouletteMain");
    }
    void Quit() => Application.Quit();
    void OpenSettings() => settingsPanel.SetActive(true);
    void CloseSettings() => settingsPanel.SetActive(false);
    void OpenTutorial() => tutorial.Open();
    void OpenCredits() => credits.Open();
}
