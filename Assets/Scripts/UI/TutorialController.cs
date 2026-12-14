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

    // Only auto-opened instances set this (the Main Menu's, and Hi-Lo's own) - reopening manually
    // from a pause menu shouldn't change whether it pops up again next time.
    public bool autoShowOnStart;

    // Which game's pages to show, and which game's "already seen" flag auto-open is gated on.
    public TutorialSet set;

    TutorialPage[] Pages => set == TutorialSet.Slots ? SlotsPages : RoulettePages;

    static readonly TutorialPage[] SlotsPages =
    {
        new TutorialPage
        {
            title = "The Slot Machine",
            body = "Press SPIN and the three reels stop one by one. Your goal: land lucky 7-7-7 several spins in a row.\n\nAny other result just resets the 7-7-7 streak to 0 - there's no other penalty, so keep spinning."
        },
        new TutorialPage
        {
            title = "Payouts",
            body = "Each paying line pays your Bet Size times:\n\n7-7-7: x50\nTriple BAR / BELL / CHERRY / LEMON / PLUM: x25 / x15 / x10 / x7 / x5 (starting amounts - each fruit has its own payout upgrade)\nTwo 7s: x4\nFirst two cells match: x1\n\nYou see three rows, but only the middle row pays until you buy Diagonals - then both diagonals pay too, and a 7-7-7 on any of them counts toward your streak. The payout chart on the left always shows the current amounts."
        },
        new TutorialPage
        {
            title = "Upgrades",
            body = "Lucky 7s raises the chance of a 7 in every one of the nine cells. It starts low, so a streak of 7-7-7s only becomes realistic once it is high.\n\nDiagonals adds two more paying lines, each fruit has its own payout upgrade, Bet Size raises every payout, and Reel Speed makes each spin faster. Auto Spin spins for you and unlocks Hi-Lo, a card game to play while the reels run."
        }
    };

    static readonly TutorialPage[] RoulettePages =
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
        },
        new TutorialPage
        {
            title = "Auto Spin & Hi-Lo",
            body = "Buy Auto Spin in the shop and the wheel will keep spinning on its own - toggle it with the Auto button next to SPIN.\n\nIt also unlocks Hi-Lo: a card game you can play on top of the roulette screen while the wheel spins. Guess if the next card is higher or lower - correct guesses pay cash. The cards are always a fair draw, and every time you get 10 correct in a row the payout goes up for good."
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
        if (autoShowOnStart && !AlreadySeen())
            Open();
        else
            panel.SetActive(false);
    }

    bool AlreadySeen()
    {
        if (set == TutorialSet.Slots)
            return SlotsManager.Instance != null && SlotsManager.Instance.HasSeenIntro;
        return GameManager.Instance != null && GameManager.Instance.HasSeenTutorial;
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
        if (set == TutorialSet.Slots) SlotsManager.Instance?.MarkIntroSeen();
        else GameManager.Instance?.MarkTutorialSeen();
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

public enum TutorialSet { Roulette, Slots }

[System.Serializable]
public class TutorialPage
{
    public string title;
    public string body;
}
