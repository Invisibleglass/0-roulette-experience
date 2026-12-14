using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static RouletteSceneBuilder;

// Builds the slot machine scene (Assets/Scenes/Slots.unity) via Roulette -> Build Slots Scene.
// Like MainMenuSceneBuilder's older cousin this is its own scene, but it does NOT carry its own
// copy of the low-level UI helpers - it borrows RouletteSceneBuilder's (palette, CreateText/
// CreateButton, upgrade rows, pause menu, tutorial/credits overlays, AudioManager setup).
public static class SlotsSceneBuilder
{
    const string SlotsScenePath = "Assets/Scenes/Slots.unity";

    [MenuItem("Roulette/Build Slots Scene")]
    public static void BuildSlotsScene()
    {
        if (System.IO.File.Exists(SlotsScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Slots Scene Builder",
                $"{SlotsScenePath} already exists. Rebuild it from scratch? This discards any manual edits made to that scene.",
                "Rebuild", "Cancel");
            if (!overwrite) return;
        }

        if (!InitSharedAssets()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Felt;
        cam.orthographic = true;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var canvasRt = canvasGo.GetComponent<RectTransform>();

        // GameManager still lives here (not DontDestroyOnLoad, same as every scene) so the pause
        // menu's save/reset buttons and the shared tutorial/credits flags keep working.
        new GameObject("GameManager", typeof(GameManager));
        new GameObject("SlotsManager", typeof(SlotsManager));
        BuildAudioManager();

        var bg = CreateImage("Background", canvasRt, Felt);
        StretchFull(bg);

        // --- Top bar ---
        var topBar = CreateImage("TopBar", canvasRt, PanelBg);
        PinTop(topBar, 0, 90, 0);
        var title = CreateText(topBar.rectTransform, "Title", "0 roulette experience", 30, Cream, TextAlignmentOptions.MidlineLeft);
        PinLeft(title, 20, 500, 90);
        var balanceText = CreateText(topBar.rectTransform, "BalanceText", "$0", 26, Gold, TextAlignmentOptions.MidlineRight);
        PinRight(balanceText, 430, 220, 90);
        var streakText = CreateText(topBar.rectTransform, "StreakText", "7s in a row: 0 / 10", 22, Cream, TextAlignmentOptions.MidlineRight);
        PinRight(streakText, 190, 240, 90);
        var bestStreakText = CreateText(topBar.rectTransform, "BestStreakText", "Best: 0", 18, new Color(0.7f, 0.85f, 0.75f), TextAlignmentOptions.MidlineRight);
        PinRight(bestStreakText, 20, 160, 90);

        // --- Main area ---
        var mainArea = CreateUI("MainArea", canvasRt);
        mainArea.anchorMin = Vector2.zero;
        mainArea.anchorMax = Vector2.one;
        mainArea.offsetMin = Vector2.zero;
        mainArea.offsetMax = new Vector2(0, -90);

        var playPanel = CreateUI("PlayPanel", mainArea);
        playPanel.anchorMin = Vector2.zero;
        playPanel.anchorMax = Vector2.one;
        playPanel.offsetMin = new Vector2(20, 20);
        playPanel.offsetMax = new Vector2(-320, -20);

        var shopPanel = CreateUI("ShopPanel", mainArea);
        shopPanel.anchorMin = Vector2.zero;
        shopPanel.anchorMax = Vector2.one;
        shopPanel.offsetMin = new Vector2(1620, 20);
        shopPanel.offsetMax = new Vector2(-20, -20);

        // --- Play panel: everything is placed relative to the panel's center (y up is positive) ---
        var softText = new Color(0.75f, 0.85f, 0.8f);

        // The play panel is lopsided on screen (the shop column is on its right, and it starts at x=20),
        // so its center sits ~150px left of the screen's. Everything that belongs to the machine hangs
        // off this container, shifted right to land on the middle of the screen; the payout chart stays
        // on the left edge. Layout is also kept in the upper part of the panel (nothing important below
        // the "bet" text) so the sliding Hi-Lo drawer, which takes the bottom 250px, never covers it.
        var machine = CreateUI("Machine", playPanel);
        machine.anchorMin = Vector2.zero;
        machine.anchorMax = Vector2.one;
        machine.offsetMin = new Vector2(150f, 0f);
        machine.offsetMax = new Vector2(150f, 0f);

        var heading = CreateText(machine, "Heading", "SLOT MACHINE", 44, Gold, TextAlignmentOptions.Midline);
        PlaceCentered(heading.rectTransform, 0, 445, 800, 50);

        var hint = CreateText(machine, "Hint", "Land lucky 7-7-7 spin after spin - ten in a row wins!", 22, Cream, TextAlignmentOptions.Midline);
        PlaceCentered(hint.rectTransform, 0, 405, 1000, 30);

        const int pipCount = 10;
        var pips = new Image[pipCount];
        for (int i = 0; i < pipCount; i++)
        {
            var pip = CreateImage($"StreakPip_{i}", machine, new Color(1f, 1f, 1f, 0.12f));
            pip.sprite = bigCircleSprite;
            PlaceCentered(pip.rectTransform, -207 + i * 46, 360, 34, 34);
            pips[i] = pip;
        }
        var pipLabel = CreateText(machine, "PipLabel", "7-7-7 streak", 16, softText, TextAlignmentOptions.Midline);
        PlaceCentered(pipLabel.rectTransform, 0, 326, 600, 24);

        // Machine body behind the 3x3 grid of symbol windows.
        const float gridCenterY = 135f;
        const float colStep = 250f; // distance between reel columns
        const float rowStep = 104f; // distance between rows
        var frame = CreateImage("MachineFrame", machine, GoldDark);
        frame.sprite = roundedRectSprite;
        frame.type = Image.Type.Sliced;
        PlaceCentered(frame.rectTransform, 0, gridCenterY, 790, 340);
        var frameInner = CreateImage("MachineInner", frame.rectTransform, new Color(0.12f, 0.08f, 0.04f));
        frameInner.sprite = roundedRectSprite;
        frameInner.type = Image.Type.Sliced;
        PlaceCentered(frameInner.rectTransform, 0, 0, 766, 316);

        // Three reels. Each is a window that clips (RectMask2D) a strip of five symbol cells - a
        // buffer above, the three visible rows, a buffer below - which SlotsGameController scrolls
        // down through the window like a real roller. rowStep must match RowStep in that script.
        var columns = new SlotReelColumn[3];
        for (int col = 0; col < 3; col++)
            columns[col] = BuildReel(machine, $"Reel_{col}", (col - 1) * colStep, gridCenterY, rowStep);

        // Small gold ticks either side of the middle row mark the line that always pays.
        foreach (float side in new[] { -1f, 1f })
        {
            var tick = CreateImage(side < 0 ? "MiddleLineTickLeft" : "MiddleLineTickRight", machine, Gold);
            PlaceCentered(tick.rectTransform, side * 412f, gridCenterY, 28, 8);
            tick.raycastTarget = false;
        }

        // Diagonal markers drawn over the grid, only shown once the Diagonals upgrade is bought.
        float dx = 2 * colStep, dy = 2 * rowStep;
        float diagLength = Mathf.Sqrt(dx * dx + dy * dy);
        float diagAngle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        var diagonalLines = new GameObject[2];
        for (int i = 0; i < 2; i++)
        {
            var line = CreateImage(i == 0 ? "DiagonalDownMarker" : "DiagonalUpMarker", machine, new Color(Gold.r, Gold.g, Gold.b, 0.7f));
            PlaceCentered(line.rectTransform, 0, gridCenterY, diagLength, 6);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? -diagAngle : diagAngle);
            line.raycastTarget = false;
            line.gameObject.SetActive(false);
            diagonalLines[i] = line.gameObject;
        }

        var spinRt = CreateButton(machine, "SpinButton", "SPIN", Gold, out Button spinBtn, out Image spinImg, 44);
        PlaceCentered(spinRt.rect0, 0, -100, 380, 100);
        spinRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        spinImg.sprite = roundedRectSprite;
        spinImg.type = Image.Type.Sliced;

        // Flank SPIN with the two buttons Auto Spin unlocks (hidden until it's bought).
        var secondary = new Color(0.18f, 0.35f, 0.28f);
        var autoRt = CreateButton(machine, "AutoSpinButton", "Auto: OFF", secondary, out Button autoSpinBtn, out Image autoImg, 24);
        PlaceCentered(autoRt.rect0, -300, -100, 200, 100);
        autoImg.sprite = roundedRectSprite;
        autoImg.type = Image.Type.Sliced;

        var hiLoRt = CreateButton(machine, "HiLoButton", "Hi-Lo", secondary, out Button hiLoBtn, out Image hiLoImg, 26);
        PlaceCentered(hiLoRt.rect0, 300, -100, 200, 100);
        hiLoImg.sprite = roundedRectSprite;
        hiLoImg.type = Image.Type.Sliced;

        var resultText = CreateText(machine, "ResultText", "Press SPIN", 28, Cream, TextAlignmentOptions.Midline);
        PlaceCentered(resultText.rectTransform, 0, -185, 1200, 44);

        var betInfoText = CreateText(machine, "BetInfoText", "", 18, softText, TextAlignmentOptions.Midline);
        PlaceCentered(betInfoText.rectTransform, 0, -225, 1300, 28);

        BuildPayoutChart(playPanel, gridCenterY, out TextMeshProUGUI[] lineValueTexts, out TextMeshProUGUI[] pairValueTexts);

        // --- Shop: a scrolling list (there are too many rows to fit on screen) ---
        var shopContent = BuildScrollingShopList(shopPanel);

        var sevenRow = BuildUpgradeRow(shopContent, "SevenUpgradeRow", "Lucky 7s / cell", RedCell);
        var betRow = BuildUpgradeRow(shopContent, "BetUpgradeRow", "Bet Size", Gold);
        var autoSpinRow = BuildUpgradeRow(shopContent, "AutoSpinUpgradeRow", "Auto Spin + Hi-Lo", new Color(0.35f, 0.7f, 0.55f));
        var speedRow = BuildUpgradeRow(shopContent, "SpeedUpgradeRow", "Reel Speed", new Color(0.25f, 0.55f, 0.85f));
        var diagonalsRow = BuildUpgradeRow(shopContent, "DiagonalsUpgradeRow", "Diagonals", new Color(0.55f, 0.85f, 0.7f));

        // One payout upgrade per fruit, each with its own price, colored to match its symbol.
        var fruitRows = new UpgradeRowUI[SlotsManager.SymbolCount - 1];
        for (int i = 0; i < fruitRows.Length; i++)
        {
            int symbol = i + 1;
            string fruit = SlotsManager.SymbolNames[symbol];
            fruitRows[i] = BuildUpgradeRow(shopContent, $"Fruit_{fruit}_UpgradeRow", $"{fruit} Payout", SymbolInk[symbol]);
        }

        // Hi-Lo bonus game, drawn over the machine (everything below the top bar). Built before the
        // finish screen/credits/tutorial/pause menu so those all sit above it.
        var hiLoOverlay = BuildHiLoOverlay(canvasRt);

        // --- End of demo / win screen ---
        var finishPanel = CreateImage("FinishPanel", canvasRt, new Color(0, 0, 0, 0.85f));
        StretchFull(finishPanel);
        finishPanel.gameObject.SetActive(false);

        var finishTitle = CreateText(finishPanel.rectTransform, "FinishTitle", "END OF DEMO", 64, Gold, TextAlignmentOptions.Midline);
        finishTitle.rectTransform.anchorMin = finishTitle.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);
        finishTitle.rectTransform.sizeDelta = new Vector2(1100, 100);
        finishTitle.rectTransform.anchoredPosition = Vector2.zero;

        var finishBody = CreateText(finishPanel.rectTransform, "FinishBody", "", 26, Cream, TextAlignmentOptions.Midline);
        finishBody.textWrappingMode = TextWrappingModes.Normal;
        finishBody.rectTransform.anchorMin = finishBody.rectTransform.anchorMax = new Vector2(0.5f, 0.46f);
        finishBody.rectTransform.sizeDelta = new Vector2(1000, 280);
        finishBody.rectTransform.anchoredPosition = Vector2.zero;

        var creditsBtnRt = CreateButton(finishPanel.rectTransform, "FinishCreditsButton", "Credits", new Color(0.18f, 0.35f, 0.28f), out Button finishCreditsBtn, out Image finishCreditsImg, 22);
        creditsBtnRt.rect0.anchorMin = creditsBtnRt.rect0.anchorMax = new Vector2(0.5f, 0.22f);
        creditsBtnRt.rect0.sizeDelta = new Vector2(260, 60);
        creditsBtnRt.rect0.anchoredPosition = Vector2.zero;
        finishCreditsImg.sprite = roundedRectSprite;
        finishCreditsImg.type = Image.Type.Sliced;

        var menuBtnRt = CreateButton(finishPanel.rectTransform, "FinishMenuButton", "Main Menu", Gold, out Button finishMenuBtn, out Image finishMenuImg, 22);
        menuBtnRt.rect0.anchorMin = menuBtnRt.rect0.anchorMax = new Vector2(0.5f, 0.13f);
        menuBtnRt.rect0.sizeDelta = new Vector2(260, 60);
        menuBtnRt.rect0.anchoredPosition = Vector2.zero;
        menuBtnRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        finishMenuImg.sprite = roundedRectSprite;
        finishMenuImg.type = Image.Type.Sliced;

        // Credits overlay goes on top of the finish screen so its Credits button is usable.
        var credits = BuildCreditsOverlay(canvasRt);
        credits.panel.transform.SetAsLastSibling();

        // --- Wire the game controller ---
        var controllerGo = new GameObject("SlotsGameController", typeof(SlotsGameController));
        var controller = controllerGo.GetComponent<SlotsGameController>();
        controller.columns = columns;
        controller.diagonalLines = diagonalLines;
        controller.spinButton = spinBtn;
        controller.resultText = resultText;
        controller.betInfoText = betInfoText;
        controller.lineValueTexts = lineValueTexts;
        controller.pairValueTexts = pairValueTexts;
        controller.autoSpinButton = autoSpinBtn;
        controller.autoSpinLabel = autoRt.label;
        controller.hiLoButton = hiLoBtn;
        controller.hiLoOverlay = hiLoOverlay;
        controller.balanceText = balanceText;
        controller.streakText = streakText;
        controller.bestStreakText = bestStreakText;
        controller.streakPips = pips;
        controller.sevenRow = sevenRow;
        controller.betRow = betRow;
        controller.speedRow = speedRow;
        controller.autoSpinRow = autoSpinRow;
        controller.diagonalsRow = diagonalsRow;
        controller.fruitRows = fruitRows;
        controller.finishPanel = finishPanel.gameObject;
        controller.finishTitle = finishTitle;
        controller.finishBody = finishBody;
        controller.finishCreditsButton = finishCreditsBtn;
        controller.finishMenuButton = finishMenuBtn;
        controller.credits = credits;

        // --- Overlays: text how-to-play (pause menu only), the interactive first-run tutorial
        // (auto-starts the first time the slots are entered), and the pause menu ---
        var tutorial = BuildTutorialOverlay(canvasRt, autoShowOnStart: false, TutorialSet.Slots);

        var guided = BuildGuidedTutorial(canvasRt, TutorialSet.Slots);
        guided.spinHighlight = AddTutorialHighlight(spinBtn.GetComponent<RectTransform>());
        guided.shopHighlight = AddTutorialHighlight(shopPanel);
        guided.spinGroup = AddRegionGroup(spinBtn.gameObject);
        guided.shopGroup = AddRegionGroup(shopPanel.gameObject);

        BuildPauseMenu(canvasRt, tutorial, guided);

        EditorSceneManager.SaveScene(scene, SlotsScenePath);
        AddSceneToBuildSettings(SlotsScenePath, false);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(SlotsScenePath);
        EditorUtility.DisplayDialog("Slots Scene Builder", "Scene built successfully.", "OK");
    }

    // Symbol colors for text on a dark background (the cells themselves use darker inks on cream).
    static readonly Color[] SymbolInk =
    {
        new Color(1.00f, 0.35f, 0.35f), // 7
        new Color(0.85f, 0.85f, 0.85f), // BAR
        new Color(0.95f, 0.75f, 0.25f), // BELL
        new Color(1.00f, 0.45f, 0.60f), // CHERRY
        new Color(0.95f, 0.90f, 0.30f), // LEMON
        new Color(0.75f, 0.50f, 0.90f), // PLUM
    };

    // A payout chart to the left of the machine: one row per symbol, with what a line of three pays
    // and what a pair pays (for the 7 the "pair" is two 7s). Only the labels are built here -
    // SlotsGameController fills the numbers in live, so upgraded fruits show their new payouts.
    static void BuildPayoutChart(RectTransform parent, float centerY, out TextMeshProUGUI[] lineTexts, out TextMeshProUGUI[] pairTexts)
    {
        var softText = new Color(0.75f, 0.85f, 0.8f);
        const float nameX = -100f, lineX = 5f, pairX = 107f;

        var panel = CreateImage("PayoutChart", parent, new Color(0f, 0f, 0f, 0.3f));
        panel.sprite = roundedRectSprite;
        panel.type = Image.Type.Sliced;
        PlaceCentered(panel.rectTransform, -610f, centerY, 340, 340);
        var p = panel.rectTransform;

        var title = CreateText(p, "ChartTitle", "PAYOUTS  (x your bet)", 20, Gold, TextAlignmentOptions.Midline);
        PlaceCentered(title.rectTransform, 0, 148, 320, 28);

        string[] headers = { "SYMBOL", "3 IN A LINE", "PAIR" };
        float[] headerX = { nameX, lineX, pairX };
        for (int i = 0; i < headers.Length; i++)
        {
            var header = CreateText(p, $"Header_{headers[i]}", headers[i], 13, softText, i == 0 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);
            PlaceCentered(header.rectTransform, headerX[i] + (i == 0 ? 8f : 0f), 116, i == 0 ? 110 : 100, 22);
        }

        var rule = CreateImage("HeaderRule", p, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
        PlaceCentered(rule.rectTransform, 0, 100, 320, 2);
        rule.raycastTarget = false;

        lineTexts = new TextMeshProUGUI[SlotsManager.SymbolCount];
        pairTexts = new TextMeshProUGUI[SlotsManager.SymbolCount];
        for (int symbol = 0; symbol < SlotsManager.SymbolCount; symbol++)
        {
            float y = 78f - symbol * 34f;
            if (symbol % 2 == 0)
            {
                var band = CreateImage($"RowBand_{symbol}", p, new Color(1f, 1f, 1f, 0.06f));
                PlaceCentered(band.rectTransform, 0, y, 324, 32);
                band.raycastTarget = false;
            }

            string label = symbol == 0 ? "7  7  7" : SlotsManager.SymbolNames[symbol];
            var name = CreateText(p, $"Name_{symbol}", label, 20, SymbolInk[symbol], TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            PlaceCentered(name.rectTransform, nameX + 8f, y, 110, 32);

            lineTexts[symbol] = CreateText(p, $"Line_{symbol}", "", 20, Cream, TextAlignmentOptions.Midline);
            PlaceCentered(lineTexts[symbol].rectTransform, lineX, y, 100, 32);

            pairTexts[symbol] = CreateText(p, $"Pair_{symbol}", "", 20, Cream, TextAlignmentOptions.Midline);
            PlaceCentered(pairTexts[symbol].rectTransform, pairX, y, 100, 32);
        }

        var note = CreateText(p, "ChartNote",
            "Pays on each paying line. The 7's pair is two 7s; a fruit's pair is its first two cells matching. Gold = upgraded.",
            12, softText, TextAlignmentOptions.TopLeft);
        note.textWrappingMode = TextWrappingModes.Normal;
        PlaceCentered(note.rectTransform, 0, -142, 316, 44);
    }

    // A reel window (220 wide, three rows tall, clipping anything outside it) holding five cells at
    // rest positions. Light shading across the top and bottom edges makes the strip read as a
    // curved roller turning away from the player, rather than flat cards sliding by.
    static SlotReelColumn BuildReel(RectTransform parent, string name, float x, float y, float rowStep)
    {
        var window = CreateUI(name, parent);
        PlaceCentered(window, x, y, 220, rowStep * 3 - 4); // 3 rows, trimmed so no neighbor peeks in
        window.gameObject.AddComponent<RectMask2D>();

        var cells = new SlotReelView[5];
        for (int s = 0; s < cells.Length; s++)
            cells[s] = BuildCell(window, $"Cell_{s}", 0f, (2 - s) * rowStep);

        foreach (float side in new[] { 1f, -1f })
        {
            var shade = CreateImage(side > 0 ? "ShadeTop" : "ShadeBottom", window, new Color(0f, 0f, 0f, 0.38f));
            PlaceCentered(shade.rectTransform, 0, side * (rowStep * 1.5f - 20f), 220, 40);
            shade.raycastTarget = false;
        }

        return new SlotReelColumn { cells = cells };
    }

    // One 220x96 cream window with a big auto-sized symbol label ("7", "BAR", "CHERRY", ...) and a
    // hidden white outline that lights up when the cell sits on a paying line.
    // SlotsGameController swaps the text/color as the column cycles and lands.
    static SlotReelView BuildCell(RectTransform parent, string name, float x, float y)
    {
        var cell = CreateImage(name, parent, new Color(0.95f, 0.92f, 0.84f));
        cell.sprite = roundedRectSprite;
        cell.type = Image.Type.Sliced;
        PlaceCentered(cell.rectTransform, x, y, 220, 96);

        var symbol = CreateText(cell.rectTransform, "Symbol", "7", 64, Color.black, TextAlignmentOptions.Midline);
        StretchFull(symbol.rectTransform);
        SetAutoSize(symbol, 24, 72);
        symbol.fontStyle = FontStyles.Bold;
        symbol.raycastTarget = false;

        var highlight = CreateImage("WinOutline", cell.rectTransform, Color.white);
        highlight.sprite = frameSprite;
        highlight.type = Image.Type.Sliced;
        highlight.raycastTarget = false;
        StretchFull(highlight.rectTransform);
        highlight.gameObject.SetActive(false);

        return new SlotReelView { background = cell, symbolText = symbol, highlight = highlight.gameObject };
    }
}
