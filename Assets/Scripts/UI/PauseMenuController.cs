using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escape opens/closes the pause panel; Escape again while Settings is open backs out to the
// pause panel instead of closing everything at once.
public class PauseMenuController : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public Button resumeButton;
    public Button settingsButton;
    public Button settingsBackButton;
    public Button mainMenuButton;
    public Button saveQuitButton;
    public Button resetSaveButton;
    public Button howToPlayButton;
    public TutorialController tutorial;
    public GuidedTutorialController guided; // when set, How to Play replays this instead of the text pages

    static PauseMenuController current;

    // True while the pause or settings overlay is up. The pause menu doesn't touch Time.timeScale,
    // so anything that runs on its own (roulette's Auto Spin) checks this to hold still.
    public static bool IsPaused =>
        current != null && (current.pausePanel.activeSelf || current.settingsPanel.activeSelf);

    void Awake()
    {
        current = this;
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(OpenSettings);
        settingsBackButton.onClick.AddListener(CloseSettings);
        mainMenuButton.onClick.AddListener(GoToMainMenu);
        saveQuitButton.onClick.AddListener(SaveAndQuit);
        resetSaveButton.onClick.AddListener(ResetSave);
        howToPlayButton.onClick.AddListener(OpenTutorial);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Toggle();
    }

    void Toggle()
    {
        if (settingsPanel.activeSelf)
        {
            CloseSettings();
            return;
        }
        pausePanel.SetActive(!pausePanel.activeSelf);
    }

    void Resume() => pausePanel.SetActive(false);

    void OpenSettings()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    void CloseSettings()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    void GoToMainMenu()
    {
        if (GameManager.Instance != null) GameManager.Instance.SaveState();
        SceneManager.LoadScene("MainMenu");
    }

    void SaveAndQuit()
    {
        if (GameManager.Instance != null) GameManager.Instance.SaveState();
        Application.Quit();
    }

    void ResetSave()
    {
        if (GameManager.Instance != null) GameManager.Instance.ResetProgress();
    }

    void OpenTutorial()
    {
        pausePanel.SetActive(false);
        if (guided != null) guided.Begin();
        else tutorial.Open();
    }
}
