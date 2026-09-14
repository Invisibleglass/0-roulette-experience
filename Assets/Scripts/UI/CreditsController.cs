using UnityEngine;
using UnityEngine.UI;

// Simple "Credits" overlay - a title, a block of credit/attribution text, and a Close button.
// No paging needed (unlike TutorialController) since the content is short. Reachable anytime
// via the Main Menu's Credits button; also auto-opened once after the very first win by
// EndingScreenController, which owns that decision since it already handles GameManager.OnGameWon.
public class CreditsController : MonoBehaviour
{
    public GameObject panel;
    public Button closeButton;

    void Awake()
    {
        closeButton.onClick.AddListener(Close);
    }

    public void Open() => panel.SetActive(true);
    void Close() => panel.SetActive(false);
}
