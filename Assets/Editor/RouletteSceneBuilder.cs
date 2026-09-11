using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RouletteSceneBuilder
{
    const string ScenePath = "Assets/Scenes/RouletteMain.unity";

    static TMP_FontAsset defaultFont;
    static Sprite roundSprite;
    static readonly Color Felt = new Color(0.043f, 0.235f, 0.153f);
    static readonly Color PanelBg = new Color(0.075f, 0.227f, 0.169f);
    static readonly Color Gold = new Color(0.88f, 0.72f, 0.30f);
    static readonly Color Cream = new Color(0.95f, 0.92f, 0.84f);
    static readonly Color RedCell = new Color(0.69f, 0.17f, 0.15f);
    static readonly Color BlackCell = new Color(0.10f, 0.10f, 0.10f);
    static readonly Color GreenCell = new Color(0.05f, 0.48f, 0.27f);
    static readonly Color OutsideCell = new Color(0.16f, 0.16f, 0.16f);

    [MenuItem("Roulette/Build Main Scene")]
    public static void BuildScene()
    {
        if (System.IO.File.Exists(ScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Roulette Scene Builder",
                $"{ScenePath} already exists. Rebuild it from scratch? This discards any manual edits made to that scene.",
                "Rebuild", "Cancel");
            if (!overwrite) return;
        }

        defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            EditorUtility.DisplayDialog(
                "Roulette Scene Builder",
                "TextMeshPro's essential resources aren't imported into this project yet.\n\n" +
                "Go to Window > TextMeshPro > Import TMP Essential Resources, click Import, then run this again.",
                "OK");
            return;
        }
        roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Camera (this scene is UI-only, but Unity expects one to exist) ---
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Felt;
        cam.orthographic = true;

        // --- EventSystem (new Input System UI module, since this project's
        // Active Input Handling is set to "Input System Package (New)") ---
        var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // --- Canvas ---
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();

        // --- Manager objects ---
        var gmGo = new GameObject("GameManager", typeof(GameManager));
        var gm = gmGo.GetComponent<GameManager>();

        // --- Background ---
        var bg = CreateImage("Background", canvasRt, Felt);
        StretchFull(bg);

        // --- Top bar ---
        var topBar = CreateImage("TopBar", canvasRt, PanelBg);
        PinTop(topBar, 0, 90, 0);
        var title = CreateText(topBar.rectTransform, "Title", "Roulette: Chase the Zero", 30, Cream, TextAlignmentOptions.MidlineLeft);
        PinLeft(title, 20, 500, 90);

        var balanceText = CreateText(topBar.rectTransform, "BalanceText", "$0", 26, Gold, TextAlignmentOptions.MidlineRight);
        PinRight(balanceText, 380, 220, 90);
        var streakText = CreateText(topBar.rectTransform, "StreakText", "Streak: 0 / 10", 22, Cream, TextAlignmentOptions.MidlineRight);
        PinRight(streakText, 190, 190, 90);
        var bestStreakText = CreateText(topBar.rectTransform, "BestStreakText", "Best: 0", 18, new Color(0.7f, 0.85f, 0.75f), TextAlignmentOptions.MidlineRight);
        PinRight(bestStreakText, 20, 170, 90);

        var resetBtnRt = CreateButton(topBar.rectTransform, "ResetButton", "Reset Save", new Color(0.35f, 0.12f, 0.12f), out Button resetBtn, out _, 16);
        PinRight(resetBtnRt.rect0, 1620, 150, 90, 40);

        // --- Main area (below top bar) ---
        var mainArea = CreateUI("MainArea", canvasRt);
        mainArea.anchorMin = new Vector2(0, 0);
        mainArea.anchorMax = new Vector2(1, 1);
        mainArea.offsetMin = new Vector2(0, 0);
        mainArea.offsetMax = new Vector2(0, -90);

        // --- Left panel (wheel shrunk to make room for a wider shop column) ---
        var leftPanel = CreateUI("LeftPanel", mainArea);
        leftPanel.anchorMin = new Vector2(0, 0);
        leftPanel.anchorMax = new Vector2(0, 1);
        leftPanel.pivot = new Vector2(0, 0.5f);
        leftPanel.sizeDelta = new Vector2(540, 0);
        leftPanel.anchoredPosition = new Vector2(20, 0);

        // --- Board panel (middle column, unchanged) ---
        var boardPanel = CreateUI("BoardPanel", mainArea);
        boardPanel.anchorMin = new Vector2(0, 0);
        boardPanel.anchorMax = new Vector2(1, 1);
        boardPanel.offsetMin = new Vector2(580, 20);
        boardPanel.offsetMax = new Vector2(-320, -20);

        // --- Shop panel (right column, widened at the wheel column's expense) ---
        var shopPanel = CreateUI("ShopPanel", mainArea);
        shopPanel.anchorMin = new Vector2(0, 0);
        shopPanel.anchorMax = new Vector2(1, 1);
        shopPanel.offsetMin = new Vector2(1620, 20);
        shopPanel.offsetMax = new Vector2(-20, -20);

        BuildLeftPanel(leftPanel, gm, out WheelSpinner wheelSpinner, out TextMeshProUGUI resultText, out Button spinButton,
            out HistorySlotUI[] historySlots);

        BuildShopPanel(shopPanel, out UpgradeRowUI zeroRow, out UpgradeRowUI multRow, out UpgradeRowUI chipCountRow, out UpgradeRowUI[] chipTokenRows);

        BuildBettingBoard(boardPanel, canvasRt, out BettingBoard board, out GameObject[] additionalChips);

        // --- Wire SpinController ---
        var spinCtrlGo = new GameObject("SpinController", typeof(SpinController));
        var spinCtrl = spinCtrlGo.GetComponent<SpinController>();
        spinCtrl.wheelSpinner = wheelSpinner;
        spinCtrl.bettingBoard = board;
        spinCtrl.spinButton = spinButton;
        spinCtrl.resultText = resultText;

        // --- Wire HUD ---
        var hudGo = new GameObject("HUD", typeof(HUDController));
        var hud = hudGo.GetComponent<HUDController>();
        hud.balanceText = balanceText;
        hud.streakText = streakText;
        hud.bestStreakText = bestStreakText;
        hud.zeroOddsText = zeroRow.valueText;
        hud.multiplierText = multRow.valueText;

        // --- Wire Upgrade shop ---
        var shopGo = new GameObject("UpgradeShop", typeof(UpgradeShop));
        var shop = shopGo.GetComponent<UpgradeShop>();
        shop.zeroOddsRow = zeroRow;
        shop.multiplierRow = multRow;
        shop.chipCountRow = chipCountRow;
        shop.chipTokenRows = chipTokenRows;

        // --- Wire chip unlock controller ---
        var chipUnlockGo = new GameObject("ChipUnlockController", typeof(ChipUnlockController));
        var chipUnlock = chipUnlockGo.GetComponent<ChipUnlockController>();
        chipUnlock.additionalChips = additionalChips;

        // --- Wire history controller ---
        var historyGo = new GameObject("HistoryController", typeof(HistoryController));
        var historyCtrl = historyGo.GetComponent<HistoryController>();
        historyCtrl.slots = historySlots;

        // --- Reset button wiring (edit-time; safe since Button click is a UnityEvent) ---
        UnityEditor.Events.UnityEventTools.AddPersistentListener(resetBtn.onClick, gm.ResetProgress);

        // --- Ending screen ---
        BuildEndingScreen(canvasRt, gm);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorUtility.DisplayDialog("Roulette Scene Builder", "Scene built successfully. Press Play to test.", "OK");
    }

    static void BuildLeftPanel(RectTransform leftPanel, GameManager gm, out WheelSpinner wheelSpinner,
        out TextMeshProUGUI resultText, out Button spinButton, out HistorySlotUI[] historySlots)
    {
        float y = 0;

        // Wheel container (centered square)
        var wheelContainer = CreateUI("WheelContainer", leftPanel);
        wheelContainer.anchorMin = new Vector2(0.5f, 1);
        wheelContainer.anchorMax = new Vector2(0.5f, 1);
        wheelContainer.pivot = new Vector2(0.5f, 1);
        wheelContainer.offsetMin = new Vector2(-210, -(y + 420));
        wheelContainer.offsetMax = new Vector2(210, -y);
        wheelSpinner = BuildWheelVisual(wheelContainer);
        y += 420 + 16;

        resultText = CreateText(leftPanel, "ResultText", "Place your bet and spin.", 20, Cream, TextAlignmentOptions.Midline);
        PinTopStretch(resultText.rectTransform, y, 44, 10);
        y += 44 + 10;

        var historyLabel = CreateText(leftPanel, "HistoryLabel", "Last 10 Spins", 15, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.MidlineLeft);
        PinTopStretch(historyLabel.rectTransform, y, 20, 10);
        y += 20 + 6;

        const int historyCount = 10;
        float histSlotSize = 36;
        float histGap = 4;
        historySlots = new HistorySlotUI[historyCount];
        for (int i = 0; i < historyCount; i++)
        {
            float slotX = 10 + i * (histSlotSize + histGap);
            var slotImg = CreateImage($"HistorySlot_{i}", leftPanel, new Color(1, 1, 1, 0.06f));
            slotImg.sprite = roundSprite;
            SetRectTop(slotImg.rectTransform, slotX, y, histSlotSize, histSlotSize);

            var slotText = CreateText(slotImg.rectTransform, "Num", "", 12, Cream, TextAlignmentOptions.Midline);
            StretchFull(slotText.rectTransform);
            slotText.raycastTarget = false;

            historySlots[i] = new HistorySlotUI { background = slotImg, numberText = slotText };
        }
        y += histSlotSize + 16;

        var spinRt = CreateButton(leftPanel, "SpinButton", "SPIN", Gold, out spinButton, out var spinImg, 26);
        PinTopStretchCentered(spinRt.rect0, y, 60, 220);
        spinRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        y += 60 + 20;
    }

    static void BuildShopPanel(RectTransform shopPanel, out UpgradeRowUI zeroRow,
        out UpgradeRowUI multRow, out UpgradeRowUI chipCountRow, out UpgradeRowUI[] chipTokenRows)
    {
        var shopTitle = CreateText(shopPanel, "ShopTitle", "Upgrades", 22, Gold, TextAlignmentOptions.MidlineLeft);
        PinTopStretch(shopTitle.rectTransform, 0, 30, 0);

        // Scrolling upgrades list: Viewport (clips) + Content (auto-stacks rows via
        // VerticalLayoutGroup, grows via ContentSizeFitter) driven by a ScrollRect.
        // Fills the rest of the panel below the title.
        var scrollGo = new GameObject("ShopScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        var scrollRt = (RectTransform)scrollGo.transform;
        scrollRt.SetParent(shopPanel, false);
        scrollRt.anchorMin = new Vector2(0, 0);
        scrollRt.anchorMax = new Vector2(1, 1);
        scrollRt.offsetMin = Vector2.zero;
        scrollRt.offsetMax = new Vector2(0, -38);
        scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.15f);

        var scrollRect = scrollGo.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 30f;

        var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        var viewportRt = (RectTransform)viewportGo.transform;
        viewportRt.SetParent(scrollRt, false);
        StretchFull(viewportRt);

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRt = (RectTransform)contentGo.transform;
        contentRt.SetParent(viewportRt, false);
        contentRt.anchorMin = new Vector2(0, 1);
        contentRt.anchorMax = new Vector2(1, 1);
        contentRt.pivot = new Vector2(0.5f, 1);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = Vector2.zero;

        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.childControlWidth = true;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 8;
        vlg.padding = new RectOffset(4, 4, 4, 4);

        var csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        scrollRect.viewport = viewportRt;
        scrollRect.content = contentRt;

        zeroRow = BuildUpgradeRow(contentRt, "ZeroOddsUpgradeRow", "Zero Odds");
        multRow = BuildUpgradeRow(contentRt, "MultiplierUpgradeRow", "Win Multiplier");
        chipCountRow = BuildUpgradeRow(contentRt, "ChipCountUpgradeRow", "Extra Chips");

        chipTokenRows = new UpgradeRowUI[GameManager.MaxChipSlots];
        for (int i = 0; i < GameManager.MaxChipSlots; i++)
            chipTokenRows[i] = BuildUpgradeRow(contentRt, $"ChipTokenUpgradeRow_{i}", $"Token #{i + 1} Value");
    }

    // Two-line layout (title+value on top, cost+buy below) since the shop column is narrower than the board.
    // Labels use TMP auto-sizing so they render as large as will fit without wrapping/overflowing.
    static UpgradeRowUI BuildUpgradeRow(RectTransform parent, string name, string title)
    {
        float h = 78;
        var row = CreateImage(name, parent, new Color(1, 1, 1, 0.04f));
        var rowLayout = row.gameObject.AddComponent<LayoutElement>();
        rowLayout.preferredHeight = h;
        rowLayout.minHeight = h;

        var titleText = CreateText(row.rectTransform, "Title", title, 17, Cream, TextAlignmentOptions.MidlineLeft);
        SetRect(titleText.rectTransform, 6, 2, 150, 32);
        SetAutoSize(titleText, 11, 18);

        var valueText = CreateText(row.rectTransform, "Value", "-", 17, Gold, TextAlignmentOptions.MidlineRight);
        SetRect(valueText.rectTransform, 160, 2, 106, 32);
        SetAutoSize(valueText, 11, 18);

        var costText = CreateText(row.rectTransform, "Cost", "-", 15, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.MidlineLeft);
        SetRect(costText.rectTransform, 6, 40, 130, 30);
        SetAutoSize(costText, 10, 16);

        var buyRt = CreateButton(row.rectTransform, "BuyButton", "Buy", new Color(0.2f, 0.45f, 0.3f), out Button buyBtn, out _, 16);
        SetRect(buyRt.rect0, 144, 38, 122, 36);

        return new UpgradeRowUI { rowObject = row.gameObject, titleText = titleText, valueText = valueText, costText = costText, buyButton = buyBtn };
    }

    static void SetAutoSize(TextMeshProUGUI text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    static WheelSpinner BuildWheelVisual(RectTransform container)
    {
        var dial = CreateUI("WheelDial", container);
        StretchFull(dial);

        int count = RouletteData.WheelOrder.Length;
        float segAngle = 360f / count;
        float radius = 175f;

        for (int i = 0; i < count; i++)
        {
            int number = RouletteData.WheelOrder[i];
            float angleRad = i * segAngle * Mathf.Deg2Rad;
            float x = radius * Mathf.Sin(angleRad);
            float yPos = radius * Mathf.Cos(angleRad);

            Color c = RouletteData.GetColor(number) switch
            {
                RouletteData.PocketColor.Red => RedCell,
                RouletteData.PocketColor.Black => BlackCell,
                _ => GreenCell
            };

            var peg = CreateImage($"Peg_{number}", dial, c);
            peg.rectTransform.anchorMin = peg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            peg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            peg.rectTransform.sizeDelta = new Vector2(30, 30);
            peg.rectTransform.anchoredPosition = new Vector2(x, yPos);

            var numText = CreateText(peg.rectTransform, "Num", number.ToString(), 11, Color.white, TextAlignmentOptions.Midline);
            StretchFull(numText.rectTransform);
        }

        var hub = CreateImage("Hub", container, Gold);
        hub.rectTransform.anchorMin = hub.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hub.rectTransform.sizeDelta = new Vector2(39, 39);
        hub.rectTransform.anchoredPosition = Vector2.zero;

        var pointer = CreateImage("Pointer", container, Gold);
        pointer.rectTransform.anchorMin = pointer.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        pointer.rectTransform.sizeDelta = new Vector2(18, 18);
        pointer.rectTransform.anchoredPosition = new Vector2(0, 12);
        pointer.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        var spinnerGo = new GameObject("WheelSpinner", typeof(WheelSpinner));
        var spinner = spinnerGo.GetComponent<WheelSpinner>();
        spinner.dial = dial;
        return spinner;
    }

    static void BuildBettingBoard(RectTransform boardPanel, RectTransform canvasRt, out BettingBoard board, out GameObject[] additionalChips)
    {
        var boardGo = new GameObject("BettingBoard", typeof(BettingBoard));
        board = boardGo.GetComponent<BettingBoard>();

        var title = CreateText(boardPanel, "BoardTitle", "Betting Board", 22, Gold, TextAlignmentOptions.MidlineLeft);
        PinTopStretch(title.rectTransform, 0, 30, 0);

        float top = 36;
        float zeroWidth = 64;
        float gap = 6;
        int gridCols = 13;
        float gridWidth = 980 - zeroWidth - gap;
        float cellW = (gridWidth - (gridCols - 1) * 3) / gridCols;
        float cellH = 53;
        float gridHeight = cellH * 3;

        // Zero cell
        var zeroRt = CreateButton(boardPanel, "Cell_0", "0", GreenCell, out Button zeroBtn, out Image zeroImg, 18);
        SetRectTop(zeroRt.rect0, 0, top, zeroWidth, gridHeight);
        var zeroCell = zeroRt.rect0.gameObject.AddComponent<BetCell>();
        zeroCell.betType = BetType.Straight;
        zeroCell.number = 0;
        zeroCell.background = zeroImg;
        board.RegisterCell(zeroCell);

        // 13x3 grid: number columns 0-11, column-bet column 12
        var gridGo = new GameObject("NumbersGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        var gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.SetParent(boardPanel, false);
        SetRectTop(gridRt, zeroWidth + gap, top, gridWidth, gridHeight);
        var gridLayout = gridGo.GetComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(cellW, cellH);
        gridLayout.spacing = new Vector2(3, 3);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = gridCols;
        gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < gridCols; col++)
            {
                if (col < 12)
                {
                    int number = row == 0 ? 3 * col + 3 : row == 1 ? 3 * col + 2 : 3 * col + 1;
                    Color c = RouletteData.GetColor(number) == RouletteData.PocketColor.Red ? RedCell : BlackCell;
                    var cellRt = CreateButton(gridRt, $"Cell_{number}", number.ToString(), c, out Button btn, out Image img, 15);
                    var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
                    cell.betType = BetType.Straight;
                    cell.number = number;
                    cell.background = img;
                    board.RegisterCell(cell);
                }
                else
                {
                    BetType colType = row == 0 ? BetType.Col3 : row == 1 ? BetType.Col2 : BetType.Col1;
                    var cellRt = CreateButton(gridRt, "Cell_Col2to1", "2 to 1", OutsideCell, out Button btn, out Image img, 12);
                    var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
                    cell.betType = colType;
                    cell.background = img;
                    board.RegisterCell(cell);
                }
            }
        }

        // Dozens row (aligned under the 12 number columns)
        float dozensY = top + gridHeight + 8;
        float outsideWidth = 12 * cellW + 11 * 3;
        float dozenW = (outsideWidth - 2 * 5) / 3;
        string[] dozenLabels = { "1st 12", "2nd 12", "3rd 12" };
        BetType[] dozenTypes = { BetType.Dozen1, BetType.Dozen2, BetType.Dozen3 };
        for (int i = 0; i < 3; i++)
        {
            var cellRt = CreateButton(boardPanel, $"Cell_{dozenLabels[i]}", dozenLabels[i], OutsideCell, out Button btn, out Image img, 15);
            SetRectTop(cellRt.rect0, zeroWidth + gap + i * (dozenW + 5), dozensY, dozenW, 47);
            var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
            cell.betType = dozenTypes[i];
            cell.background = img;
            board.RegisterCell(cell);
        }

        // Outside bets row
        float outsideY = dozensY + 47 + 8;
        float outW = (outsideWidth - 5 * 5) / 6;
        string[] outLabels = { "1-18", "EVEN", "RED", "BLACK", "ODD", "19-36" };
        BetType[] outTypes = { BetType.Low, BetType.Even, BetType.Red, BetType.Black, BetType.Odd, BetType.High };
        for (int i = 0; i < 6; i++)
        {
            Color c = outTypes[i] == BetType.Red ? RedCell : outTypes[i] == BetType.Black ? BlackCell : OutsideCell;
            var cellRt = CreateButton(boardPanel, $"Cell_{outLabels[i]}", outLabels[i], c, out Button btn, out Image img, 14);
            SetRectTop(cellRt.rect0, zeroWidth + gap + i * (outW + 5), outsideY, outW, 47);
            var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
            cell.betType = outTypes[i];
            cell.background = img;
            board.RegisterCell(cell);
        }

        // Chip tray: one free base chip plus slots for every purchasable extra chip,
        // revealed as they're bought. GameManager.MaxChipSlots is the single source of
        // truth for this count (also sizes chipCountUpgradeCosts and the shop's per-chip rows).
        int totalSlots = GameManager.MaxChipSlots;
        float trayY = outsideY + 47 + 24;
        var trayLabel = CreateText(boardPanel, "ChipTrayLabel", "Drag chips onto bets", 15, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.MidlineLeft);
        SetRectTop(trayLabel.rectTransform, zeroWidth + gap, trayY, 320, 20);

        float slotSize = 64;
        float slotGap = 12;
        var additionalChipsList = new System.Collections.Generic.List<GameObject>();

        for (int i = 0; i < totalSlots; i++)
        {
            float slotX = zeroWidth + gap + i * (slotSize + slotGap);
            var traySlot = CreateImage($"ChipTraySlot_{i}", boardPanel, new Color(1, 1, 1, 0.06f));
            traySlot.sprite = roundSprite;
            SetRectTop(traySlot.rectTransform, slotX, trayY + 24, slotSize, slotSize);

            var chipImg = CreateImage($"BetChip_{i}", traySlot.rectTransform, Gold);
            chipImg.sprite = roundSprite;
            var chipRt = chipImg.rectTransform;
            chipRt.anchorMin = chipRt.anchorMax = chipRt.pivot = new Vector2(0.5f, 0.5f);
            chipRt.sizeDelta = new Vector2(55, 55);
            chipRt.anchoredPosition = Vector2.zero;

            var chipValueText = CreateText(chipRt, "Value", "$1", 16, new Color(0.15f, 0.1f, 0.02f), TextAlignmentOptions.Midline);
            StretchFull(chipValueText.rectTransform);
            chipValueText.raycastTarget = false;

            var chip = chipImg.gameObject.AddComponent<BetChip>();
            chip.chipIndex = i;
            chip.homeSlot = traySlot.rectTransform;
            chip.dragLayer = canvasRt;
            chip.valueText = chipValueText;
            board.RegisterChip(chip);

            if (i == 0)
            {
                // Base chip is always available.
            }
            else
            {
                chipImg.gameObject.SetActive(false);
                additionalChipsList.Add(chipImg.gameObject);
            }
        }

        additionalChips = additionalChipsList.ToArray();
    }

    static void BuildEndingScreen(RectTransform canvasRt, GameManager gm)
    {
        var panel = CreateImage("EndingScreen", canvasRt, new Color(0, 0, 0, 0.85f));
        StretchFull(panel);
        panel.gameObject.SetActive(false);

        var winTitle = CreateText(panel.rectTransform, "WinTitle", "YOU WIN", 64, Gold, TextAlignmentOptions.Midline);
        winTitle.rectTransform.anchorMin = new Vector2(0.5f, 0.6f);
        winTitle.rectTransform.anchorMax = new Vector2(0.5f, 0.6f);
        winTitle.rectTransform.sizeDelta = new Vector2(900, 100);
        winTitle.rectTransform.anchoredPosition = Vector2.zero;

        var statsText = CreateText(panel.rectTransform, "StatsText", "", 26, Cream, TextAlignmentOptions.Midline);
        statsText.rectTransform.anchorMin = new Vector2(0.5f, 0.4f);
        statsText.rectTransform.anchorMax = new Vector2(0.5f, 0.4f);
        statsText.rectTransform.sizeDelta = new Vector2(900, 220);
        statsText.rectTransform.anchoredPosition = Vector2.zero;

        var endCtrlGo = new GameObject("EndingScreenController", typeof(EndingScreenController));
        var endCtrl = endCtrlGo.GetComponent<EndingScreenController>();
        endCtrl.panel = panel.gameObject;
        endCtrl.statsText = statsText;
    }

    static void AddSceneToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == path) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
        {
            new EditorBuildSettingsScene(path, true)
        };
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ---------- Low-level UI helpers ----------

    static RectTransform CreateUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Image CreateImage(string name, Transform parent, Color color)
    {
        var rt = CreateUI(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var rt = CreateUI(name, parent);
        var txt = rt.gameObject.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.font = defaultFont;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.alignment = alignment;
        txt.enableWordWrapping = false;
        txt.overflowMode = TextOverflowModes.Overflow;
        return txt;
    }

    // returns a tiny wrapper so callers can access the RectTransform/label without an out-param pile
    struct ButtonRect { public RectTransform rect0; public TextMeshProUGUI label; }

    static ButtonRect CreateButton(Transform parent, string name, string label, Color bgColor, out Button button, out Image bg, int fontSize)
    {
        var rt = CreateUI(name, parent);
        bg = rt.gameObject.AddComponent<Image>();
        bg.color = bgColor;
        button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var colors = button.colors;
        colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
        colors.disabledColor = new Color(bgColor.r, bgColor.g, bgColor.b, 0.35f);
        button.colors = colors;

        var labelText = CreateText(rt, "Label", label, fontSize, Cream, TextAlignmentOptions.Midline);
        StretchFull(labelText.rectTransform);

        return new ButtonRect { rect0 = rt, label = labelText };
    }

    static void StretchFull(Graphic g) => StretchFull(g.rectTransform);
    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void PinTop(Graphic g, float unusedTop, float height, float unusedOffset) => PinTop(g.rectTransform, height);
    static void PinTop(RectTransform rt, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(0, -height);
        rt.offsetMax = new Vector2(0, 0);
    }

    static void PinTopStretch(RectTransform rt, float y, float height, float padLeftRight)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(padLeftRight, -(y + height));
        rt.offsetMax = new Vector2(-padLeftRight, -y);
    }

    static void PinTopStretchCentered(RectTransform rt, float y, float height, float width)
    {
        rt.anchorMin = new Vector2(0.5f, 1);
        rt.anchorMax = new Vector2(0.5f, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(-width / 2f, -(y + height));
        rt.offsetMax = new Vector2(width / 2f, -y);
    }

    static void PinLeft(Graphic g, float x, float width, float parentHeight)
    {
        var rt = g.rectTransform;
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(width, 0);
        rt.anchoredPosition = new Vector2(x, 0);
    }

    static void PinRight(Graphic g, float x, float width, float parentHeight, float height = 0)
    {
        PinRight(g.rectTransform, x, width, parentHeight, height);
    }

    static void PinRight(RectTransform rt, float x, float width, float parentHeight, float height = 0)
    {
        rt.anchorMin = new Vector2(1, 0.5f);
        rt.anchorMax = new Vector2(1, 0.5f);
        rt.pivot = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(width, height > 0 ? height : parentHeight);
        rt.anchoredPosition = new Vector2(-x, 0);
    }

    static void SetRect(RectTransform rt, float x, float yFromTop, float width, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -yFromTop);
    }

    static void SetRectTop(RectTransform rt, float x, float yFromTop, float width, float height)
    {
        SetRect(rt, x, yFromTop, width, height);
    }
}
