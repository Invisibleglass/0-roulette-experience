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

    void Play() => SceneManager.LoadScene("RouletteMain");
    void Quit() => Application.Quit();
    void OpenSettings() => settingsPanel.SetActive(true);
    void CloseSettings() => settingsPanel.SetActive(false);
    void OpenTutorial() => tutorial.Open();
    void OpenCredits() => credits.Open();
}
