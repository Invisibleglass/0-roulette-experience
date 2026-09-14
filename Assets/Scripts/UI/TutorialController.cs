using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Multi-page "How to Play" overlay. Shared between the Main Menu (auto-opens once on a
// player's very first launch) and the pause menu's "How to Play" button (manual reopen anytime).
// Purely informational - no dependency on gameplay objects, so the same script and page content
// work in either scene.
public class TutorialController : MonoBehaviour
{
    public GameObject panel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;
    public TextMeshProUGUI pageIndicatorText;
    public Button nextButton;
    public Button backButton;
    public Button closeButton;
    public TextMeshProUGUI nextButtonLabel;

    // Only the Main Menu's auto-opened instance sets this - reopening manually from the pause
    // menu shouldn't change whether it pops up again on next launch.
    public bool autoShowOnStart;

    static readonly TutorialPage[] Pages =
    {
        new TutorialPage
        {
            title = "Welcome",
            body = "The goal is simple: land on 0 ten times in a row to win.\n\nMissing just resets your streak back to 0 - there's no penalty, so keep spinning."
        },
        new TutorialPage
        {
            title = "Spinning",
            body = "Press SPIN to roll the ball. Every spin resolves whatever bets you've placed, then checks whether you landed on 0.\n\nYour last 10 results are shown above the Spin button."
        },
        new TutorialPage
        {
            title = "Betting - Standard Table",
            body = "Drag a chip from the tray onto the board to bet on a number, color, dozen, and more.\n\nThese chips are free to place - a win pays out, a miss costs you nothing, and your bets stay in place for the next spin. Use Reset Bets to clear them."
        },
        new TutorialPage
        {
            title = "Bet Types & Payouts",
            body = "Straight number: 35 to 1\nDozens / Columns: 2 to 1\nRed, Black, Odd, Even, 1-18, 19-36: 1 to 1\n\nHigher payout means a lower chance of winning that spin."
        },
        new TutorialPage
        {
            title = "Upgrades",
            body = "Spend your winnings in the shop to raise your odds of landing 0, boost your win multiplier, unlock extra chips, speed up the ball, and raise each chip's token value."
        },
        new TutorialPage
        {
            title = "The High Risk Table",
            body = "Earn $1000 total to unlock a second table below the standard one.\n\nHere you actually stake real money - type any amount into the chip's stake box, then drag it onto a bet. Win and you get your stake back plus double the payout you'd get on the standard table; lose and it's gone."
        }
    };

    int index;

    void Awake()
    {
        nextButton.onClick.AddListener(Next);
        backButton.onClick.AddListener(Back);
        closeButton.onClick.AddListener(Close);
    }

    void Start()
    {
        if (autoShowOnStart && (GameManager.Instance == null || !GameManager.Instance.HasSeenTutorial))
            Open();
        else
            panel.SetActive(false);
    }

    public void Open()
    {
        index = 0;
        panel.SetActive(true);
        Refresh();
    }

    void Next()
    {
        if (index >= Pages.Length - 1)
        {
            Close();
            return;
        }
        index++;
        Refresh();
    }

    void Back()
    {
        if (index <= 0) return;
        index--;
        Refresh();
    }

    void Close()
    {
        panel.SetActive(false);
        GameManager.Instance?.MarkTutorialSeen();
    }

    void Refresh()
    {
        var page = Pages[index];
        if (titleText != null) titleText.text = page.title;
        if (bodyText != null) bodyText.text = page.body;
        if (pageIndicatorText != null) pageIndicatorText.text = $"{index + 1} / {Pages.Length}";
        backButton.interactable = index > 0;
        if (nextButtonLabel != null) nextButtonLabel.text = index >= Pages.Length - 1 ? "Got it!" : "Next";
    }
}

[System.Serializable]
public class TutorialPage
{
    public string title;
    public string body;
}
