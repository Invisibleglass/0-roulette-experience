using System.IO;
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

    internal static TMP_FontAsset defaultFont;
    internal static Sprite roundSprite;
    internal static Sprite bigCircleSprite;
    internal static Sprite frameSprite;
    internal static Sprite roundedRectSprite;
    internal static readonly Color Felt = new Color(0.043f, 0.235f, 0.153f);
    internal static readonly Color PanelBg = new Color(0.075f, 0.227f, 0.169f);
    internal static readonly Color Gold = new Color(0.88f, 0.72f, 0.30f);
    internal static readonly Color Cream = new Color(0.95f, 0.92f, 0.84f);
    internal static readonly Color RedCell = new Color(0.69f, 0.17f, 0.15f);
    internal static readonly Color BlackCell = new Color(0.10f, 0.10f, 0.10f);
    internal static readonly Color GreenCell = new Color(0.05f, 0.48f, 0.27f);
    internal static readonly Color OutsideCell = new Color(0.16f, 0.16f, 0.16f);
    internal static readonly Color Wood = new Color(0.42f, 0.27f, 0.14f);
    internal static readonly Color GoldDark = new Color(0.58f, 0.46f, 0.16f);
    internal static readonly Color Silver = new Color(0.75f, 0.75f, 0.78f);

    // Font + generated-sprite setup shared with SlotsSceneBuilder, which reuses this file's UI
    // helpers instead of carrying a third copy of them. Returns false (after telling the user)
    // if TextMeshPro's essential resources haven't been imported yet.
    internal static bool InitSharedAssets()
    {
        defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            EditorUtility.DisplayDialog(
                "Roulette Scene Builder",
                "TextMeshPro's essential resources aren't imported into this project yet.\n\n" +
                "Go to Window > TextMeshPro > Import TMP Essential Resources, click Import, then run this again.",
                "OK");
            return false;
        }
        roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        bigCircleSprite = CreateCircleSprite(256);
        frameSprite = CreateFrameSprite(64, 8, 8);
        roundedRectSprite = CreateRoundedRectSprite(64, 8);
        return true;
    }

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

        if (!InitSharedAssets()) return;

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
        BuildAudioManager();

        // --- Background ---
        var bg = CreateImage("Background", canvasRt, Felt);
        StretchFull(bg);

        // --- Top bar ---
        var topBar = CreateImage("TopBar", canvasRt, PanelBg);
        PinTop(topBar, 0, 90, 0);
        var title = CreateText(topBar.rectTransform, "Title", "0 roulette experience", 30, Cream, TextAlignmentOptions.MidlineLeft);
        PinLeft(title, 20, 500, 90);

        var balanceText = CreateText(topBar.rectTransform, "BalanceText", "$0", 26, Gold, TextAlignmentOptions.MidlineRight);
        PinRight(balanceText, 380, 220, 90);
        var streakText = CreateText(topBar.rectTransform, "StreakText", "Streak: 0 / 10", 22, Cream, TextAlignmentOptions.MidlineRight);
        PinRight(streakText, 190, 190, 90);
        var bestStreakText = CreateText(topBar.rectTransform, "BestStreakText", "Best: 0", 18, new Color(0.7f, 0.85f, 0.75f), TextAlignmentOptions.MidlineRight);
        PinRight(bestStreakText, 20, 170, 90);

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
            out HistorySlotUI[] historySlots, out Button autoSpinButton, out TextMeshProUGUI autoSpinLabel, out Button hiLoButton);

        BuildShopPanel(shopPanel, out UpgradeRowUI zeroRow, out UpgradeRowUI multRow, out UpgradeRowUI chipCountRow,
            out UpgradeRowUI spinSpeedRow, out UpgradeRowUI highRiskRow, out UpgradeRowUI autoSpinRow, out UpgradeRowUI[] chipTokenRows);

        // --- Board panel: the standard board on top, the High Risk Table stacked directly
        // below it (previously these overlapped behind a tab switcher - now both are always
        // visible and both always resolve bets on Spin, so there's no visibility state to track).
        const float BoardBlockHeight = 430f;
        const float BoardGap = 18f;
        const float BoardStackTopNudge = -16f; // shifts the whole stacked pair up so the bottom chip clears the panel's bottom edge

        var standardRoot = CreateUI("StandardBoardRoot", boardPanel);
        PinTopStretch(standardRoot, BoardStackTopNudge, BoardBlockHeight, 0);

        var highRiskRoot = CreateUI("HighRiskBoardRoot", boardPanel);
        PinTopStretch(highRiskRoot, BoardStackTopNudge + BoardBlockHeight + BoardGap, BoardBlockHeight, 0);
        var highRiskGroup = highRiskRoot.gameObject.AddComponent<CanvasGroup>();

        BuildBettingBoard(standardRoot, canvasRt, out BettingBoard board, out GameObject[] additionalChips);
        BuildHighRiskBoard(highRiskRoot, canvasRt, out BettingBoard highRiskBoard, out HighRiskChip highRiskChip,
            out TMP_InputField stakeInput, out TextMeshProUGUI highRiskTitleText);

        // Dims and blocks interaction on the High Risk Table until it's purchased in the shop.
        var lockCtrlGo = new GameObject("HighRiskLockController", typeof(HighRiskLockController));
        var lockCtrl = lockCtrlGo.GetComponent<HighRiskLockController>();
        lockCtrl.boardGroup = highRiskGroup;
        lockCtrl.titleText = highRiskTitleText;

        // --- Wire SpinController ---
        var spinCtrlGo = new GameObject("SpinController", typeof(SpinController));
        var spinCtrl = spinCtrlGo.GetComponent<SpinController>();
        spinCtrl.wheelSpinner = wheelSpinner;
        spinCtrl.bettingBoard = board;
        spinCtrl.highRiskBoard = highRiskBoard;
        spinCtrl.spinButton = spinButton;
        spinCtrl.resultText = resultText;
        spinCtrl.autoSpinButton = autoSpinButton;
        spinCtrl.autoSpinLabel = autoSpinLabel;
        spinCtrl.hiLoButton = hiLoButton;
        // Built here (after the roulette screen, before the win screen/credits/pause menu) so it sits
        // above the board but below those. It covers everything under the top bar and nothing else.
        spinCtrl.hiLoOverlay = BuildHiLoOverlay(canvasRt);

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
        shop.spinSpeedRow = spinSpeedRow;
        shop.highRiskRow = highRiskRow;
        shop.autoSpinRow = autoSpinRow;
        shop.chipTokenRows = chipTokenRows;

        // --- Wire chip unlock controller ---
        var chipUnlockGo = new GameObject("ChipUnlockController", typeof(ChipUnlockController));
        var chipUnlock = chipUnlockGo.GetComponent<ChipUnlockController>();
        chipUnlock.additionalChips = additionalChips;

        // --- Wire history controller ---
        var historyGo = new GameObject("HistoryController", typeof(HistoryController));
        var historyCtrl = historyGo.GetComponent<HistoryController>();
        historyCtrl.slots = historySlots;

        // --- Credits overlay (auto-opens once on the first ever win) ---
        var credits = BuildCreditsOverlay(canvasRt);

        // --- Ending screen ---
        BuildEndingScreen(canvasRt, gm, credits);
        // Built before the win screen so it could be wired in, which left it drawing underneath
        // that screen's dark overlay - move it on top so the first-win credits are actually visible.
        credits.panel.transform.SetAsLastSibling();

        // --- Text "How to Play" pages (opened from the Main Menu; this copy is never auto-shown) ---
        var tutorial = BuildTutorialOverlay(canvasRt, autoShowOnStart: false);

        // --- Interactive first-run tutorial: runs automatically the first time roulette is
        // entered, and is replayed from the pause menu's How to Play. Outlines are children of the
        // things they point at; the three region groups let it lock everything but the current task. ---
        var guided = BuildGuidedTutorial(canvasRt, TutorialSet.Roulette);
        guided.board = board;
        guided.chipHighlight = AddTutorialHighlight((RectTransform)board.Chips[0].transform);
        guided.boardHighlight = AddTutorialHighlight(standardRoot);
        guided.spinHighlight = AddTutorialHighlight(spinButton.GetComponent<RectTransform>());
        guided.shopHighlight = AddTutorialHighlight(shopPanel);
        guided.boardGroup = AddRegionGroup(boardPanel.gameObject);
        guided.spinGroup = AddRegionGroup(spinButton.gameObject);
        guided.shopGroup = AddRegionGroup(shopPanel.gameObject);

        // --- Pause menu (Escape) ---
        BuildPauseMenu(canvasRt, tutorial, guided);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath, false);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorUtility.DisplayDialog("Roulette Scene Builder", "Scene built successfully. Press Play to test.", "OK");
    }

    // AudioManager is DontDestroyOnLoad at runtime, so only the first scene's instance actually
    // survives - this one just needs to exist here too so audio works if this scene loads first
    // (e.g. entering Play mode directly on it). Clip paths are shared with MainMenuSceneBuilder's
    // copy of this same function.
    internal static void BuildAudioManager()
    {
        var audioGo = new GameObject("AudioManager", typeof(AudioManager));
        var audio = audioGo.GetComponent<AudioManager>();
        audio.musicSource = audioGo.AddComponent<AudioSource>();
        audio.sfxSource = audioGo.AddComponent<AudioSource>();
        audio.spinSource = audioGo.AddComponent<AudioSource>();
        audio.spinSource.playOnAwake = false;
        audio.musicSource.playOnAwake = false;
        audio.sfxSource.playOnAwake = false;

        audio.backgroundMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/background_lounge.mp3");
        audio.chipPickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/chip_pickup.ogg");
        audio.chipPlaceClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/chip_place.ogg");
        audio.uiClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/ui_click.ogg");
        audio.spinClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/wheel_spin.mp3");
        audio.winClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/win_chime.mp3");
        audio.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/victory_fanfare.mp3");
    }

    internal static void BuildLeftPanel(RectTransform leftPanel, GameManager gm, out WheelSpinner wheelSpinner,
        out TextMeshProUGUI resultText, out Button spinButton, out HistorySlotUI[] historySlots,
        out Button autoSpinButton, out TextMeshProUGUI autoSpinLabel, out Button hiLoButton)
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

        // Sized and centered to span the same 420px width as the wheel above it (wheelContainer
        // is centered in this 540-wide panel with a 210px half-width), instead of a narrower
        // strip hugging the left edge.
        const int historyCount = 10;
        const float historyWidth = 420f;
        float histGap = 4;
        float histSlotSize = (historyWidth - (historyCount - 1) * histGap) / historyCount;
        float historyStartX = (540f - historyWidth) / 2f;
        historySlots = new HistorySlotUI[historyCount];
        for (int i = 0; i < historyCount; i++)
        {
            float slotX = historyStartX + i * (histSlotSize + histGap);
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
        PinTopStretchCentered(spinRt.rect0, y, 60, 200);
        spinRt.label.color = new Color(0.15f, 0.1f, 0.02f);

        // Flank SPIN with the two buttons that Auto Spin unlocks (hidden until it's bought).
        var secondary = new Color(0.18f, 0.35f, 0.28f);
        var autoRt = CreateButton(leftPanel, "AutoSpinButton", "Auto: OFF", secondary, out autoSpinButton, out var autoImg, 18);
        SetRect(autoRt.rect0, 20, y, 140, 60);
        autoImg.sprite = roundedRectSprite;
        autoImg.type = Image.Type.Sliced;
        autoSpinLabel = autoRt.label;

        var hiLoRt = CreateButton(leftPanel, "HiLoButton", "Hi-Lo", secondary, out hiLoButton, out var hiLoImg, 20);
        SetRect(hiLoRt.rect0, 380, y, 140, 60);
        hiLoImg.sprite = roundedRectSprite;
        hiLoImg.type = Image.Type.Sliced;
        y += 60 + 20;
    }

    // The "Upgrades" title plus a scrolling list under it: Viewport (clips) + Content (auto-stacks rows
    // via VerticalLayoutGroup, grows via ContentSizeFitter) driven by a ScrollRect, filling the rest of
    // the panel. Returns the Content transform that upgrade rows get parented to. Shared by the roulette
    // and slots shops.
    internal static RectTransform BuildScrollingShopList(RectTransform shopPanel)
    {
        var shopTitle = CreateText(shopPanel, "ShopTitle", "Upgrades", 22, Gold, TextAlignmentOptions.MidlineLeft);
        PinTopStretch(shopTitle.rectTransform, 0, 30, 0);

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
        return contentRt;
    }

    internal static void BuildShopPanel(RectTransform shopPanel, out UpgradeRowUI zeroRow,
        out UpgradeRowUI multRow, out UpgradeRowUI chipCountRow, out UpgradeRowUI spinSpeedRow,
        out UpgradeRowUI highRiskRow, out UpgradeRowUI autoSpinRow, out UpgradeRowUI[] chipTokenRows)
    {
        var contentRt = BuildScrollingShopList(shopPanel);

        zeroRow = BuildUpgradeRow(contentRt, "ZeroOddsUpgradeRow", "Zero Odds", GreenCell);
        multRow = BuildUpgradeRow(contentRt, "MultiplierUpgradeRow", "Win Multiplier", Gold);
        chipCountRow = BuildUpgradeRow(contentRt, "ChipCountUpgradeRow", "Extra Chips", Silver);
        spinSpeedRow = BuildUpgradeRow(contentRt, "SpinSpeedUpgradeRow", "Ball Speed", new Color(0.25f, 0.55f, 0.85f));
        highRiskRow = BuildUpgradeRow(contentRt, "HighRiskUpgradeRow", "High Risk Table", new Color(0.55f, 0.08f, 0.08f));
        autoSpinRow = BuildUpgradeRow(contentRt, "AutoSpinUpgradeRow", "Auto Spin", new Color(0.35f, 0.7f, 0.55f));

        chipTokenRows = new UpgradeRowUI[GameManager.MaxChipSlots];
        for (int i = 0; i < GameManager.MaxChipSlots; i++)
            chipTokenRows[i] = BuildUpgradeRow(contentRt, $"ChipTokenUpgradeRow_{i}", $"Token #{i + 1} Value", Silver);
    }

    // Two-line layout (title+value on top, cost+buy below) since the shop column is narrower than the board,
    // plus a thin progress bar between them showing how far into this upgrade's levels the player is.
    // Labels use TMP auto-sizing so they render as large as will fit without wrapping/overflowing.
    internal static UpgradeRowUI BuildUpgradeRow(RectTransform parent, string name, string title, Color accentColor)
    {
        float h = 92;
        var row = CreateImage(name, parent, new Color(1, 1, 1, 0.04f));
        row.sprite = roundedRectSprite;
        row.type = Image.Type.Sliced;
        var rowLayout = row.gameObject.AddComponent<LayoutElement>();
        rowLayout.preferredHeight = h;
        rowLayout.minHeight = h;

        // Colored identity strip so each upgrade type reads at a glance while scrolling.
        var accent = CreateImage("Accent", row.rectTransform, accentColor);
        accent.raycastTarget = false;
        accent.rectTransform.anchorMin = new Vector2(0, 0);
        accent.rectTransform.anchorMax = new Vector2(0, 1);
        accent.rectTransform.pivot = new Vector2(0, 0.5f);
        accent.rectTransform.sizeDelta = new Vector2(5, 0);
        accent.rectTransform.anchoredPosition = Vector2.zero;

        var titleText = CreateText(row.rectTransform, "Title", title, 17, Cream, TextAlignmentOptions.MidlineLeft);
        SetRect(titleText.rectTransform, 12, 2, 144, 32);
        SetAutoSize(titleText, 11, 18);

        var valueText = CreateText(row.rectTransform, "Value", "-", 17, Gold, TextAlignmentOptions.MidlineRight);
        SetRect(valueText.rectTransform, 160, 2, 106, 32);
        SetAutoSize(valueText, 11, 18);

        var progressTrack = CreateImage("ProgressTrack", row.rectTransform, new Color(0, 0, 0, 0.3f));
        SetRect(progressTrack.rectTransform, 12, 36, 248, 8);

        var progressFill = CreateImage("ProgressFill", progressTrack.rectTransform, accentColor);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressFill.fillAmount = 0f;
        progressFill.raycastTarget = false;
        StretchFull(progressFill.rectTransform);

        var costText = CreateText(row.rectTransform, "Cost", "-", 15, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.MidlineLeft);
        SetRect(costText.rectTransform, 12, 48, 130, 28);
        SetAutoSize(costText, 10, 16);

        var buyRt = CreateButton(row.rectTransform, "BuyButton", "Buy", Gold, out Button buyBtn, out Image buyImg, 16);
        SetRect(buyRt.rect0, 144, 48, 122, 36);
        buyRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        buyImg.sprite = roundedRectSprite;
        buyImg.type = Image.Type.Sliced;

        return new UpgradeRowUI { rowObject = row.gameObject, titleText = titleText, valueText = valueText, costText = costText, buyButton = buyBtn, progressFill = progressFill };
    }

    internal static void SetAutoSize(TextMeshProUGUI text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    internal static WheelSpinner BuildWheelVisual(RectTransform container)
    {
        const float pocketRadius = 175f;
        const float ballOuterRadius = 200f;
        const float pegHeight = 48f;

        // Wood dome fill for the area the pockets don't reach, spread out to the inner edge of
        // the number tiles instead of leaving it to whatever sits behind the wheel.
        const float domeRadius = pocketRadius - pegHeight * 0.5f + 2f;
        var domeBase = CreateImage("DomeBase", container, Wood);
        domeBase.sprite = bigCircleSprite;
        domeBase.rectTransform.anchorMin = domeBase.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        domeBase.rectTransform.sizeDelta = new Vector2(domeRadius * 2, domeRadius * 2);
        domeBase.rectTransform.anchoredPosition = Vector2.zero;

        var dial = CreateUI("WheelDial", container);
        StretchFull(dial);

        int count = RouletteData.WheelOrder.Length;
        float segAngle = 360f / count;
        float pegWidth = 2f * pocketRadius * Mathf.Tan(segAngle * 0.5f * Mathf.Deg2Rad) - 4f; // leaves room for the thicker divider

        for (int i = 0; i < count; i++)
        {
            int number = RouletteData.WheelOrder[i];
            float angleDeg = i * segAngle;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            float x = pocketRadius * Mathf.Sin(angleRad);
            float yPos = pocketRadius * Mathf.Cos(angleRad);

            Color c = RouletteData.GetColor(number) switch
            {
                RouletteData.PocketColor.Red => RedCell,
                RouletteData.PocketColor.Black => BlackCell,
                _ => GreenCell
            };

            // Narrow and rotated to point at the hub, wide enough to nearly touch its neighbors so
            // the pockets tile into a solid wedge ring like a real wheel.
            var peg = CreateImage($"Peg_{number}", dial, c);
            peg.rectTransform.anchorMin = peg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            peg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            peg.rectTransform.sizeDelta = new Vector2(pegWidth, pegHeight);
            peg.rectTransform.anchoredPosition = new Vector2(x, yPos);
            peg.rectTransform.localRotation = Quaternion.Euler(0, 0, -angleDeg);

            var numText = CreateText(peg.rectTransform, "Num", number.ToString(), 11, Color.white, TextAlignmentOptions.Midline);
            StretchFull(numText.rectTransform);
        }

        // Frets are built in their own pass, after every peg, so they're always the last (topmost)
        // siblings in the dial rather than getting covered by whichever peg comes after them.
        for (int i = 0; i < count; i++)
        {
            float boundaryAngle = i * segAngle - segAngle * 0.5f;
            float boundaryRad = boundaryAngle * Mathf.Deg2Rad;
            var divider = CreateImage($"Divider_{i}", dial, Silver);
            divider.rectTransform.anchorMin = divider.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            divider.rectTransform.sizeDelta = new Vector2(5f, pegHeight + 2f);
            divider.rectTransform.anchoredPosition = new Vector2(
                pocketRadius * Mathf.Sin(boundaryRad), pocketRadius * Mathf.Cos(boundaryRad));
            divider.rectTransform.localRotation = Quaternion.Euler(0, 0, -boundaryAngle);
        }

        // Ball: a sibling of the dial (not a child), so it orbits independently of the dial's rotation.
        var ball = CreateImage("Ball", container, Cream);
        ball.sprite = roundSprite;
        ball.rectTransform.anchorMin = ball.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ball.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ball.rectTransform.sizeDelta = new Vector2(16, 16);
        ball.rectTransform.anchoredPosition = new Vector2(0, ballOuterRadius);

        // Gold square hub with diagonal corner-to-center ridge lines, suggesting a faceted 3D
        // cone/pyramid like a real wheel's spindle housing.
        const float hubSize = 42f;
        var hub = CreateImage("Hub", container, Gold);
        hub.rectTransform.anchorMin = hub.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hub.rectTransform.sizeDelta = new Vector2(hubSize, hubSize);
        hub.rectTransform.anchoredPosition = Vector2.zero;

        // Plain flat-colored rectangles with no sprite, so the diagonals render with crisp
        // square-cut ends rather than a rounded or antialiased-looking edge.
        float hubDiagonal = hubSize * 1.42f;
        var hubDiag1 = CreateImage("HubDiag1", container, GoldDark);
        hubDiag1.rectTransform.anchorMin = hubDiag1.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hubDiag1.rectTransform.sizeDelta = new Vector2(4f, hubDiagonal);
        hubDiag1.rectTransform.anchoredPosition = Vector2.zero;
        hubDiag1.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        var hubDiag2 = CreateImage("HubDiag2", container, GoldDark);
        hubDiag2.rectTransform.anchorMin = hubDiag2.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hubDiag2.rectTransform.sizeDelta = new Vector2(4f, hubDiagonal);
        hubDiag2.rectTransform.anchoredPosition = Vector2.zero;
        hubDiag2.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);

        var pointer = CreateImage("Pointer", container, Gold);
        pointer.rectTransform.anchorMin = pointer.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        pointer.rectTransform.sizeDelta = new Vector2(18, 18);
        pointer.rectTransform.anchoredPosition = new Vector2(0, 12);
        pointer.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        var spinnerGo = new GameObject("WheelSpinner", typeof(WheelSpinner));
        var spinner = spinnerGo.GetComponent<WheelSpinner>();
        spinner.dial = dial;
        spinner.ball = ball.rectTransform;
        spinner.pocketRadius = pocketRadius;
        spinner.ballOuterRadius = ballOuterRadius;
        return spinner;
    }

    // Builds the shared board layout (zero + 13x3 number/column grid + dozens + outside bets +
    // felt backing) into any container. Used for both the free standard board and the High Risk
    // Table, which differ only in their chip tray (built separately by each caller).
    internal static void BuildBoardCells(RectTransform container, string heading, out BettingBoard board,
        out float trayY, out float zeroWidth, out float gap, out float outsideWidth, out TextMeshProUGUI titleText)
    {
        var boardGo = new GameObject("BettingBoard", typeof(BettingBoard));
        board = boardGo.GetComponent<BettingBoard>();

        var title = CreateText(container, "BoardTitle", heading, 22, Gold, TextAlignmentOptions.MidlineLeft);
        PinTopStretch(title.rectTransform, 0, 30, 0);
        titleText = title;

        float top = 36;
        zeroWidth = 64;
        gap = 6;
        int gridCols = 13;
        float gridWidth = 980 - zeroWidth - gap;
        float cellW = (gridWidth - (gridCols - 1) * 3) / gridCols;
        float cellH = 53;
        float gridHeight = cellH * 3;

        // Zero cell
        var zeroRt = CreateButton(container, "Cell_0", "0", GreenCell, out Button zeroBtn, out Image zeroImg, 18);
        SetRectTop(zeroRt.rect0, 0, top, zeroWidth, gridHeight);
        var zeroCell = zeroRt.rect0.gameObject.AddComponent<BetCell>();
        zeroCell.betType = BetType.Straight;
        zeroCell.number = 0;
        zeroCell.background = zeroImg;
        zeroCell.highlightOverlay = AddHighlightOverlay(zeroImg, zeroRt.rect0);
        board.RegisterCell(zeroCell);

        // 13x3 grid: number columns 0-11, column-bet column 12
        var gridGo = new GameObject("NumbersGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        var gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.SetParent(container, false);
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
                    cell.highlightOverlay = AddHighlightOverlay(img, cellRt.rect0);
                    board.RegisterCell(cell);
                }
                else
                {
                    BetType colType = row == 0 ? BetType.Col3 : row == 1 ? BetType.Col2 : BetType.Col1;
                    var cellRt = CreateButton(gridRt, "Cell_Col2to1", "2 to 1", OutsideCell, out Button btn, out Image img, 12);
                    var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
                    cell.betType = colType;
                    cell.background = img;
                    cell.highlightOverlay = AddHighlightOverlay(img, cellRt.rect0);
                    board.RegisterCell(cell);
                }
            }
        }

        // Dozens row (aligned under the 12 number columns)
        float dozensY = top + gridHeight + 8;
        outsideWidth = 12 * cellW + 11 * 3;
        float dozenW = (outsideWidth - 2 * 5) / 3;
        string[] dozenLabels = { "1st 12", "2nd 12", "3rd 12" };
        BetType[] dozenTypes = { BetType.Dozen1, BetType.Dozen2, BetType.Dozen3 };
        for (int i = 0; i < 3; i++)
        {
            var cellRt = CreateButton(container, $"Cell_{dozenLabels[i]}", dozenLabels[i], OutsideCell, out Button btn, out Image img, 15);
            SetRectTop(cellRt.rect0, zeroWidth + gap + i * (dozenW + 5), dozensY, dozenW, 47);
            var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
            cell.betType = dozenTypes[i];
            cell.background = img;
            cell.highlightOverlay = AddHighlightOverlay(img, cellRt.rect0);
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
            var cellRt = CreateButton(container, $"Cell_{outLabels[i]}", outLabels[i], c, out Button btn, out Image img, 14);
            SetRectTop(cellRt.rect0, zeroWidth + gap + i * (outW + 5), outsideY, outW, 47);
            var cell = cellRt.rect0.gameObject.AddComponent<BetCell>();
            cell.betType = outTypes[i];
            cell.background = img;
            cell.highlightOverlay = AddHighlightOverlay(img, cellRt.rect0);
            board.RegisterCell(cell);
        }

        // Felt backing behind the cells, so gaps between them read as gold pinstripes instead of
        // showing the plain panel behind. Two pieces, each hugging its own row group's actual
        // width, rather than one rectangle sized to the widest row - the number grid (13 columns,
        // including "2 to 1") is wider than the dozens/outside rows (12 columns), so a single
        // rectangle left bare gold showing past the narrower rows' edges.
        var topBacking = CreateImage("BoardFeltTop", container, Gold);
        topBacking.sprite = roundedRectSprite;
        topBacking.type = Image.Type.Sliced;
        SetRectTop(topBacking.rectTransform, -8f, top - 8f, zeroWidth + gap + gridWidth + 16f, gridHeight + 16f);
        topBacking.rectTransform.SetSiblingIndex(1);

        var bottomBacking = CreateImage("BoardFeltBottom", container, Gold);
        bottomBacking.sprite = roundedRectSprite;
        bottomBacking.type = Image.Type.Sliced;
        SetRectTop(bottomBacking.rectTransform, zeroWidth + gap - 8f, dozensY - 8f, outsideWidth + 16f, (outsideY + 47f) - dozensY + 16f);
        bottomBacking.rectTransform.SetSiblingIndex(2);

        trayY = outsideY + 47 + 24;
    }

    // Chip tray: one free base chip plus slots for every purchasable extra chip, revealed as
    // they're bought. GameManager.MaxChipSlots is the single source of truth for this count
    // (also sizes chipCountUpgradeCosts and the shop's per-chip rows).
    internal static void BuildBettingBoard(RectTransform container, RectTransform canvasRt, out BettingBoard board, out GameObject[] additionalChips)
    {
        BuildBoardCells(container, "Betting Board", out board, out float trayY, out float zeroWidth, out float gap, out float outsideWidth, out _);

        int totalSlots = GameManager.MaxChipSlots;
        var trayLabel = CreateText(container, "ChipTrayLabel", "Drag chips onto bets", 15, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.MidlineLeft);
        SetRectTop(trayLabel.rectTransform, zeroWidth + gap, trayY, 320, 20);

        var resetRt = CreateButton(container, "ResetChipsButton", "Reset Bets", new Color(0.5f, 0.18f, 0.16f), out Button resetButton, out _, 14);
        SetRectTop(resetRt.rect0, zeroWidth + gap + outsideWidth - 140, trayY - 4, 140, 28);
        board.resetButton = resetButton;

        float slotSize = 64;
        float slotGap = 12;
        var additionalChipsList = new System.Collections.Generic.List<GameObject>();

        for (int i = 0; i < totalSlots; i++)
        {
            float slotX = zeroWidth + gap + i * (slotSize + slotGap);
            var traySlot = CreateImage($"ChipTraySlot_{i}", container, new Color(1, 1, 1, 0.06f));
            traySlot.sprite = bigCircleSprite;
            SetRectTop(traySlot.rectTransform, slotX, trayY + 24, slotSize, slotSize);

            var chipImg = BuildPokerChip(traySlot.rectTransform, 55f, out Image chipInner, out TextMeshProUGUI chipValueText);

            var chip = chipImg.gameObject.AddComponent<BetChip>();
            chip.chipIndex = i;
            chip.homeSlot = traySlot.rectTransform;
            chip.dragLayer = canvasRt;
            chip.valueText = chipValueText;
            chip.baseRing = chipImg;
            chip.innerDisc = chipInner;
            chip.board = board;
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

    // The High Risk Table: same board layout, but a single chip whose stake is a player-typed
    // dollar amount instead of a fixed free token, and which actually deducts/refunds/pays out
    // real currency (see HighRiskChip).
    internal static void BuildHighRiskBoard(RectTransform container, RectTransform canvasRt, out BettingBoard board, out HighRiskChip chip, out TMP_InputField amountInput, out TextMeshProUGUI titleText)
    {
        BuildBoardCells(container, "High Risk Table", out board, out float trayY, out float zeroWidth, out float gap, out float outsideWidth, out titleText);

        var trayLabel = CreateText(container, "StakeLabel", "Set your stake, then drag the chip onto a bet", 14, new Color(0.9f, 0.75f, 0.75f), TextAlignmentOptions.MidlineLeft);
        SetRectTop(trayLabel.rectTransform, zeroWidth + gap, trayY, 420, 20);

        var resetRt = CreateButton(container, "ResetHighRiskButton", "Reset Bets", new Color(0.5f, 0.18f, 0.16f), out Button resetButton, out _, 14);
        SetRectTop(resetRt.rect0, zeroWidth + gap + outsideWidth - 140, trayY - 4, 140, 28);
        board.resetButton = resetButton;

        float slotSize = 64;
        var traySlot = CreateImage("HighRiskChipSlot", container, new Color(1, 1, 1, 0.06f));
        traySlot.sprite = bigCircleSprite;
        SetRectTop(traySlot.rectTransform, zeroWidth + gap, trayY + 24, slotSize, slotSize);

        var chipImg = BuildPokerChip(traySlot.rectTransform, 55f, out Image chipInner, out TextMeshProUGUI chipValueText);
        chipImg.color = new Color(0.55f, 0.08f, 0.08f);
        chipInner.color = new Color(0.08f, 0.08f, 0.08f);

        chip = chipImg.gameObject.AddComponent<HighRiskChip>();
        chip.homeSlot = traySlot.rectTransform;
        chip.dragLayer = canvasRt;
        chip.valueText = chipValueText;
        chip.baseRing = chipImg;
        chip.innerDisc = chipInner;
        chip.board = board;
        board.RegisterChip(chip);

        var dollarLabel = CreateText(container, "StakeDollar", "$", 20, Gold, TextAlignmentOptions.MidlineRight);
        SetRectTop(dollarLabel.rectTransform, zeroWidth + gap + slotSize + 16, trayY + 34, 16, 32);

        amountInput = CreateInputField(container, "StakeInput", new Color(0, 0, 0, 0.35f));
        SetRectTop(amountInput.GetComponent<RectTransform>(), zeroWidth + gap + slotSize + 36, trayY + 24, 140, 40);
        amountInput.text = "10";
        chip.amountInput = amountInput;
    }

    // Hi-Lo bonus game: a compact drawer that slides up from the bottom of the screen (opened by the
    // Hi-Lo button that Auto Spin unlocks, in both roulette and the slot machine). It's only 250px
    // tall and 1200px wide, centered, so the game underneath stays visible and running above it -
    // the wheel/reels, the result text, and the top bar with the game's own streak. Layout is
    // relative to the drawer's center (y up is positive). HiLoOverlayController animates the slide.
    internal const float HiLoDrawerHeight = 250f;

    internal static HiLoOverlayController BuildHiLoOverlay(RectTransform canvasRt)
    {
        var softText = new Color(0.75f, 0.85f, 0.8f);

        var panel = CreateImage("HiLoPanel", canvasRt, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.98f));
        panel.sprite = roundedRectSprite;
        panel.type = Image.Type.Sliced;
        var p = panel.rectTransform;
        p.anchorMin = p.anchorMax = new Vector2(0.5f, 0f); // bottom-center of the screen
        p.pivot = new Vector2(0.5f, 0f);
        p.sizeDelta = new Vector2(1200, HiLoDrawerHeight);
        p.anchoredPosition = Vector2.zero; // the "open" position; the controller slides it off-screen to hide

        var outline = CreateImage("Outline", p, Gold);
        outline.sprite = frameSprite;
        outline.type = Image.Type.Sliced;
        outline.raycastTarget = false;
        StretchFull(outline.rectTransform);

        var heading = CreateText(p, "Heading", "HI-LO", 30, Gold, TextAlignmentOptions.MidlineLeft);
        PlaceCentered(heading.rectTransform, -500, 92, 180, 40);

        // The host game's own streak, repeated here for the same reason as the top bar: Auto Spin is
        // still running behind this and the player shouldn't have to look away to follow it.
        var hostStreak = CreateText(p, "HostStreakText", "Roulette streak: 0 / 10", 22, Gold, TextAlignmentOptions.Midline);
        PlaceCentered(hostStreak.rectTransform, -150, 92, 400, 34);
        var hostExtra = CreateText(p, "HostExtraText", "Last spin: -", 20, Cream, TextAlignmentOptions.Midline);
        PlaceCentered(hostExtra.rectTransform, 230, 92, 320, 34);

        var closeRt = CreateButton(p, "HiLoCloseButton", "Close", new Color(0.18f, 0.35f, 0.28f), out Button closeBtn, out Image closeImg, 18);
        PlaceCentered(closeRt.rect0, 505, 92, 150, 44);
        closeImg.sprite = roundedRectSprite;
        closeImg.type = Image.Type.Sliced;

        var currentCard = BuildCard(p, "CurrentCard", -465, -8, 96, 134);
        var nextCard = BuildCard(p, "NextCard", -345, -8, 96, 134);
        var currentCaption = CreateText(p, "CurrentCaption", "CURRENT", 12, softText, TextAlignmentOptions.Midline);
        PlaceCentered(currentCaption.rectTransform, -465, -86, 110, 18);
        var nextCaption = CreateText(p, "NextCaption", "NEXT", 12, softText, TextAlignmentOptions.Midline);
        PlaceCentered(nextCaption.rectTransform, -345, -86, 110, 18);

        var higherRt = CreateButton(p, "HigherButton", "HIGHER", GreenCell, out Button higherBtn, out Image higherImg, 24);
        PlaceCentered(higherRt.rect0, -165, 22, 190, 52);
        higherImg.sprite = roundedRectSprite;
        higherImg.type = Image.Type.Sliced;

        var lowerRt = CreateButton(p, "LowerButton", "LOWER", RedCell, out Button lowerBtn, out Image lowerImg, 24);
        PlaceCentered(lowerRt.rect0, -165, -42, 190, 52);
        lowerImg.sprite = roundedRectSprite;
        lowerImg.type = Image.Type.Sliced;

        var resultText = CreateText(p, "ResultText", "Higher or lower?", 22, Cream, TextAlignmentOptions.Midline);
        PlaceCentered(resultText.rectTransform, 250, 30, 640, 40);

        var runText = CreateText(p, "RunText", "Run: 0", 18, softText, TextAlignmentOptions.Midline);
        PlaceCentered(runText.rectTransform, 250, -4, 640, 26);

        const int pipCount = 10;
        var pips = new Image[pipCount];
        for (int i = 0; i < pipCount; i++)
        {
            var pip = CreateImage($"RunPip_{i}", p, new Color(1f, 1f, 1f, 0.12f));
            pip.sprite = bigCircleSprite;
            PlaceCentered(pip.rectTransform, 250 + (i - 4.5f) * 30f, -38, 22, 22);
            pips[i] = pip;
        }

        var payoutText = CreateText(p, "PayoutText", "", 14, softText, TextAlignmentOptions.Midline);
        payoutText.textWrappingMode = TextWrappingModes.Normal;
        PlaceCentered(payoutText.rectTransform, 250, -84, 640, 40);

        var controllerGo = new GameObject("HiLoOverlayController", typeof(HiLoOverlayController));
        var controller = controllerGo.GetComponent<HiLoOverlayController>();
        controller.panel = panel.gameObject;
        controller.closeButton = closeBtn;
        controller.currentCard = currentCard;
        controller.nextCard = nextCard;
        controller.higherButton = higherBtn;
        controller.lowerButton = lowerBtn;
        controller.resultText = resultText;
        controller.payoutText = payoutText;
        controller.rouletteStreakText = hostStreak;
        controller.lastSpinText = hostExtra;
        controller.runText = runText;
        controller.runPips = pips;

        panel.gameObject.SetActive(false);
        return controller;
    }

    // A playing card: a cream rounded rect with a big centered rank and a small corner rank. Sized
    // by the caller (the Hi-Lo drawer uses small cards); text scales with the card height.
    // Flipped face-down/face-up at runtime by HiLoOverlayController, which recolors it.
    internal static HiLoCardView BuildCard(RectTransform parent, string name, float x, float y, float width = 260, float height = 360)
    {
        float scale = height / 360f;

        var card = CreateImage(name, parent, new Color(0.95f, 0.92f, 0.84f));
        card.sprite = roundedRectSprite;
        card.type = Image.Type.Sliced;
        PlaceCentered(card.rectTransform, x, y, width, height);

        var rank = CreateText(card.rectTransform, "Rank", "?", 170 * scale, Color.black, TextAlignmentOptions.Midline);
        StretchFull(rank.rectTransform);
        rank.raycastTarget = false;

        var corner = CreateText(card.rectTransform, "Corner", "", 40 * scale, Color.black, TextAlignmentOptions.TopLeft);
        SetRect(corner.rectTransform, 16 * scale, 8 * scale, 100 * scale, 50 * scale);
        corner.raycastTarget = false;

        return new HiLoCardView { root = card.rectTransform, face = card, rankText = rank, cornerText = corner };
    }

    internal static void PlaceCentered(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, y);
    }

    internal static void BuildEndingScreen(RectTransform canvasRt, GameManager gm, CreditsController credits)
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

        var nextRt = CreateButton(panel.rectTransform, "NextGameButton", "Play Next Game", Gold, out Button nextBtn, out Image nextImg, 26);
        nextRt.rect0.anchorMin = nextRt.rect0.anchorMax = new Vector2(0.5f, 0.2f);
        nextRt.rect0.sizeDelta = new Vector2(340, 66);
        nextRt.rect0.anchoredPosition = Vector2.zero;
        nextRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        nextImg.sprite = roundedRectSprite;
        nextImg.type = Image.Type.Sliced;

        var menuRt = CreateButton(panel.rectTransform, "EndingMainMenuButton", "Main Menu", new Color(0.18f, 0.35f, 0.28f), out Button menuBtn, out Image menuImg, 20);
        menuRt.rect0.anchorMin = menuRt.rect0.anchorMax = new Vector2(0.5f, 0.11f);
        menuRt.rect0.sizeDelta = new Vector2(220, 52);
        menuRt.rect0.anchoredPosition = Vector2.zero;
        menuImg.sprite = roundedRectSprite;
        menuImg.type = Image.Type.Sliced;

        var endCtrlGo = new GameObject("EndingScreenController", typeof(EndingScreenController));
        var endCtrl = endCtrlGo.GetComponent<EndingScreenController>();
        endCtrl.panel = panel.gameObject;
        endCtrl.statsText = statsText;
        endCtrl.credits = credits;
        endCtrl.nextGameButton = nextBtn;
        endCtrl.mainMenuButton = menuBtn;
    }

    // "Credits" - a single-view overlay (title, wrapped attribution text, Close). Auto-opened
    // once by EndingScreenController on the first ever win; also reachable anytime via the
    // Main Menu's Credits button. Content matches Assets/Audio/Attribution.txt - keep both in
    // sync if audio sources change, since the Kevin MacLeod music track's CC-BY license
    // requires this credit to be player-visible somewhere.
    internal static CreditsController BuildCreditsOverlay(RectTransform canvasRt)
    {
        var panel = CreateImage("CreditsPanel", canvasRt, new Color(0, 0, 0, 0.75f));
        StretchFull(panel);
        panel.gameObject.SetActive(false);

        var box = CreateImage("CreditsBox", panel.rectTransform, PanelBg);
        box.sprite = roundedRectSprite;
        box.type = Image.Type.Sliced;
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        box.rectTransform.sizeDelta = new Vector2(640, 460);
        box.rectTransform.anchoredPosition = Vector2.zero;

        var titleText = CreateText(box.rectTransform, "CreditsTitle", "Credits", 26, Gold, TextAlignmentOptions.Midline);
        PinTopStretchCentered(titleText.rectTransform, 20, 36, 520);

        var bodyText = CreateText(box.rectTransform, "CreditsBody", "", 16, Cream, TextAlignmentOptions.TopLeft);
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        bodyText.text =
            "0 Roulette Experience - Beta\n\n" +
            "Music:\n" +
            "\"Airport Lounge\" by Kevin MacLeod (incompetech.com)\n" +
            "Licensed under Creative Commons: By Attribution 4.0\n" +
            "creativecommons.org/licenses/by/4.0\n\n" +
            "Sound Effects (CC0):\n" +
            "Kenney (kenney.nl)\n" +
            "Joao_Janz, SoundDesignForYou, Licorne_En_Fer (freesound.org)\n\n" +
            "Thanks for playing!";
        SetRect(bodyText.rectTransform, 30, 70, 580, 300);

        var closeRt = CreateButton(box.rectTransform, "CreditsCloseButton", "Close", new Color(0.18f, 0.35f, 0.28f), out Button closeBtn, out Image closeImg, 18);
        SetRect(closeRt.rect0, 240, 396, 160, 46);
        closeImg.sprite = roundedRectSprite;
        closeImg.type = Image.Type.Sliced;

        var creditsGo = new GameObject("CreditsController", typeof(CreditsController));
        var credits = creditsGo.GetComponent<CreditsController>();
        credits.panel = panel.gameObject;
        credits.closeButton = closeBtn;

        return credits;
    }

    // "How to Play" - a multi-page modal overlay. Content pages live in TutorialController;
    // this just builds the chrome (box, title, body, page indicator, Back/Next/X) and wires it up.
    // autoShowOnStart lets the caller decide whether this instance should pop itself open on
    // first-ever launch (the Main Menu's copy) or stay hidden until a menu button opens it
    // (the pause menu's copy).
    internal static TutorialController BuildTutorialOverlay(RectTransform canvasRt, bool autoShowOnStart, TutorialSet set = TutorialSet.Roulette)
    {
        var panel = CreateImage("TutorialPanel", canvasRt, new Color(0, 0, 0, 0.75f));
        StretchFull(panel);

        var box = CreateImage("TutorialBox", panel.rectTransform, PanelBg);
        box.sprite = roundedRectSprite;
        box.type = Image.Type.Sliced;
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        box.rectTransform.sizeDelta = new Vector2(640, 440);
        box.rectTransform.anchoredPosition = Vector2.zero;

        var titleText = CreateText(box.rectTransform, "TutorialTitle", "", 26, Gold, TextAlignmentOptions.Midline);
        PinTopStretchCentered(titleText.rectTransform, 20, 36, 520);

        var pageIndicator = CreateText(box.rectTransform, "PageIndicator", "", 14, new Color(0.75f, 0.85f, 0.8f), TextAlignmentOptions.TopRight);
        SetRect(pageIndicator.rectTransform, 550, 22, 60, 20);

        var bodyText = CreateText(box.rectTransform, "TutorialBody", "", 18, Cream, TextAlignmentOptions.TopLeft);
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        SetRect(bodyText.rectTransform, 30, 70, 580, 260);

        var closeRt = CreateButton(box.rectTransform, "TutorialCloseButton", "X", new Color(0.35f, 0.12f, 0.12f), out Button closeBtn, out Image closeImg, 16);
        SetRect(closeRt.rect0, 596, 16, 32, 32);
        closeImg.sprite = roundedRectSprite;
        closeImg.type = Image.Type.Sliced;

        var backRt = CreateButton(box.rectTransform, "TutorialBackButton", "Back", new Color(0.18f, 0.35f, 0.28f), out Button backBtn, out Image backImg, 16);
        SetRect(backRt.rect0, 30, 356, 130, 46);
        backImg.sprite = roundedRectSprite;
        backImg.type = Image.Type.Sliced;

        var nextRt = CreateButton(box.rectTransform, "TutorialNextButton", "Next", Gold, out Button nextBtn, out Image nextImg, 16);
        SetRect(nextRt.rect0, 480, 356, 130, 46);
        nextRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        nextImg.sprite = roundedRectSprite;
        nextImg.type = Image.Type.Sliced;

        var tutorialGo = new GameObject("TutorialController", typeof(TutorialController));
        var tutorial = tutorialGo.GetComponent<TutorialController>();
        tutorial.panel = panel.gameObject;
        tutorial.titleText = titleText;
        tutorial.bodyText = bodyText;
        tutorial.pageIndicatorText = pageIndicator;
        tutorial.nextButton = nextBtn;
        tutorial.backButton = backBtn;
        tutorial.closeButton = closeBtn;
        tutorial.nextButtonLabel = nextRt.label;
        tutorial.autoShowOnStart = autoShowOnStart;
        tutorial.set = set;

        panel.gameObject.SetActive(false);
        return tutorial;
    }

    // The interactive first-run tutorial's coach box, bottom-left of the screen (the area under the
    // SPIN button in roulette, empty in Slots) so it never covers the thing it's pointing at. The
    // caller wires the outlines/regions it needs via AddTutorialHighlight / AddRegionGroup.
    internal static GuidedTutorialController BuildGuidedTutorial(RectTransform canvasRt, TutorialSet set)
    {
        var softText = new Color(0.75f, 0.85f, 0.8f);

        var box = CreateImage("GuidedTutorialPanel", canvasRt, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.97f));
        box.sprite = roundedRectSprite;
        box.type = Image.Type.Sliced;
        var rt = box.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.sizeDelta = new Vector2(520, 300);
        rt.anchoredPosition = new Vector2(20, 20);

        var outline = CreateImage("Outline", rt, Gold);
        outline.sprite = frameSprite;
        outline.type = Image.Type.Sliced;
        outline.raycastTarget = false;
        StretchFull(outline.rectTransform);

        var stepText = CreateText(rt, "StepText", "", 14, softText, TextAlignmentOptions.MidlineLeft);
        SetRect(stepText.rectTransform, 18, 12, 300, 20);

        var titleText = CreateText(rt, "TitleText", "", 24, Gold, TextAlignmentOptions.MidlineLeft);
        SetRect(titleText.rectTransform, 18, 34, 484, 34);

        var bodyText = CreateText(rt, "BodyText", "", 17, Cream, TextAlignmentOptions.TopLeft);
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        SetRect(bodyText.rectTransform, 18, 74, 484, 158);

        var skipRt = CreateButton(rt, "SkipButton", "Skip tutorial", new Color(0.3f, 0.12f, 0.12f), out Button skipBtn, out Image skipImg, 16);
        SetRect(skipRt.rect0, 18, 242, 150, 44);
        skipImg.sprite = roundedRectSprite;
        skipImg.type = Image.Type.Sliced;

        var nextRt = CreateButton(rt, "NextButton", "Next", Gold, out Button nextBtn, out Image nextImg, 18);
        SetRect(nextRt.rect0, 352, 242, 150, 44);
        nextRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        nextImg.sprite = roundedRectSprite;
        nextImg.type = Image.Type.Sliced;

        var go = new GameObject("GuidedTutorialController", typeof(GuidedTutorialController));
        var guided = go.GetComponent<GuidedTutorialController>();
        guided.set = set;
        guided.panel = box.gameObject;
        guided.stepText = stepText;
        guided.titleText = titleText;
        guided.bodyText = bodyText;
        guided.nextButton = nextBtn;
        guided.nextButtonLabel = nextRt.label;
        guided.skipButton = skipBtn;

        box.gameObject.SetActive(false);
        return guided;
    }

    // A hidden white outline stretched over `target`; the guided tutorial turns it on and pulses it.
    internal static GameObject AddTutorialHighlight(RectTransform target)
    {
        var outline = CreateImage("TutorialHighlight", target, Color.white);
        outline.sprite = frameSprite;
        outline.type = Image.Type.Sliced;
        outline.raycastTarget = false;
        StretchFull(outline.rectTransform);
        outline.gameObject.SetActive(false);
        return outline.gameObject;
    }

    // Lets the guided tutorial block clicks on one region (board, SPIN button, shop) at a time.
    internal static CanvasGroup AddRegionGroup(GameObject region) => region.AddComponent<CanvasGroup>();

    // Escape opens this; it's a plain UI overlay (no Time.timeScale changes) that just blocks
    // raycasts to whatever's underneath, same approach as the ending screen.
    internal static void BuildPauseMenu(RectTransform canvasRt, TutorialController tutorial, GuidedTutorialController guided = null)
    {
        Color secondaryBtn = new Color(0.18f, 0.35f, 0.28f);
        Color dangerBtn = new Color(0.35f, 0.12f, 0.12f);

        // --- Pause panel ---
        var pausePanel = CreateImage("PausePanel", canvasRt, new Color(0, 0, 0, 0.75f));
        StretchFull(pausePanel);
        pausePanel.gameObject.SetActive(false);

        var pauseBox = CreateImage("PauseBox", pausePanel.rectTransform, PanelBg);
        pauseBox.sprite = roundedRectSprite;
        pauseBox.type = Image.Type.Sliced;
        pauseBox.rectTransform.anchorMin = pauseBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        pauseBox.rectTransform.sizeDelta = new Vector2(420, 420);
        pauseBox.rectTransform.anchoredPosition = Vector2.zero;

        var pauseTitle = CreateText(pauseBox.rectTransform, "PauseTitle", "Paused", 28, Gold, TextAlignmentOptions.Midline);
        PinTopStretchCentered(pauseTitle.rectTransform, 20, 44, 380);

        var resumeRt = CreateButton(pauseBox.rectTransform, "ResumeButton", "Resume", Gold, out Button resumeBtn, out Image resumeImg, 18);
        PinTopStretchCentered(resumeRt.rect0, 84, 50, 280);
        resumeRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        resumeImg.sprite = roundedRectSprite;
        resumeImg.type = Image.Type.Sliced;

        var settingsRt = CreateButton(pauseBox.rectTransform, "SettingsButton", "Settings", secondaryBtn, out Button settingsBtn, out Image settingsImg, 18);
        PinTopStretchCentered(settingsRt.rect0, 148, 50, 280);
        settingsImg.sprite = roundedRectSprite;
        settingsImg.type = Image.Type.Sliced;

        var howToPlayRt = CreateButton(pauseBox.rectTransform, "HowToPlayButton", "How to Play", secondaryBtn, out Button howToPlayBtn, out Image howToPlayImg, 18);
        PinTopStretchCentered(howToPlayRt.rect0, 212, 50, 280);
        howToPlayImg.sprite = roundedRectSprite;
        howToPlayImg.type = Image.Type.Sliced;

        var mainMenuRt = CreateButton(pauseBox.rectTransform, "MainMenuButton", "Main Menu", secondaryBtn, out Button mainMenuBtn, out Image mainMenuImg, 18);
        PinTopStretchCentered(mainMenuRt.rect0, 276, 50, 280);
        mainMenuImg.sprite = roundedRectSprite;
        mainMenuImg.type = Image.Type.Sliced;

        var saveQuitRt = CreateButton(pauseBox.rectTransform, "SaveQuitButton", "Save & Quit", dangerBtn, out Button saveQuitBtn, out Image saveQuitImg, 18);
        PinTopStretchCentered(saveQuitRt.rect0, 340, 50, 280);
        saveQuitImg.sprite = roundedRectSprite;
        saveQuitImg.type = Image.Type.Sliced;

        // --- Settings panel (its own overlay, opened from the pause panel) ---
        var settingsPanel = CreateImage("SettingsPanel", canvasRt, new Color(0, 0, 0, 0.75f));
        StretchFull(settingsPanel);
        settingsPanel.gameObject.SetActive(false);

        var settingsBox = CreateImage("SettingsBox", settingsPanel.rectTransform, PanelBg);
        settingsBox.sprite = roundedRectSprite;
        settingsBox.type = Image.Type.Sliced;
        settingsBox.rectTransform.anchorMin = settingsBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        settingsBox.rectTransform.sizeDelta = new Vector2(420, 360);
        settingsBox.rectTransform.anchoredPosition = Vector2.zero;

        var settingsTitle = CreateText(settingsBox.rectTransform, "SettingsTitle", "Settings", 28, Gold, TextAlignmentOptions.Midline);
        PinTopStretchCentered(settingsTitle.rectTransform, 16, 40, 380);

        var masterLabel = CreateText(settingsBox.rectTransform, "MasterLabel", "Master Volume", 14, Cream, TextAlignmentOptions.MidlineLeft);
        PinTopStretchCentered(masterLabel.rectTransform, 64, 18, 280);
        var masterSlider = CreateSlider(settingsBox.rectTransform, "MasterSlider", Gold);
        PinTopStretchCentered(masterSlider.GetComponent<RectTransform>(), 84, 22, 280);

        var musicLabel = CreateText(settingsBox.rectTransform, "MusicLabel", "Music Volume", 14, Cream, TextAlignmentOptions.MidlineLeft);
        PinTopStretchCentered(musicLabel.rectTransform, 114, 18, 280);
        var musicSlider = CreateSlider(settingsBox.rectTransform, "MusicSlider", Gold);
        PinTopStretchCentered(musicSlider.GetComponent<RectTransform>(), 134, 22, 280);

        var sfxLabel = CreateText(settingsBox.rectTransform, "SfxLabel", "SFX Volume", 14, Cream, TextAlignmentOptions.MidlineLeft);
        PinTopStretchCentered(sfxLabel.rectTransform, 164, 18, 280);
        var sfxSlider = CreateSlider(settingsBox.rectTransform, "SfxSlider", Gold);
        PinTopStretchCentered(sfxSlider.GetComponent<RectTransform>(), 184, 22, 280);

        var resetSaveRt = CreateButton(settingsBox.rectTransform, "ResetSaveButton", "Reset Save", dangerBtn, out Button resetSaveBtn, out Image resetSaveImg, 18);
        PinTopStretchCentered(resetSaveRt.rect0, 222, 50, 280);
        resetSaveImg.sprite = roundedRectSprite;
        resetSaveImg.type = Image.Type.Sliced;

        var settingsBackRt = CreateButton(settingsBox.rectTransform, "SettingsBackButton", "Back", secondaryBtn, out Button settingsBackBtn, out Image settingsBackImg, 18);
        PinTopStretchCentered(settingsBackRt.rect0, 286, 50, 280);
        settingsBackImg.sprite = roundedRectSprite;
        settingsBackImg.type = Image.Type.Sliced;

        var audioSettingsGo = new GameObject("AudioSettingsController", typeof(AudioSettingsController));
        var audioSettings = audioSettingsGo.GetComponent<AudioSettingsController>();
        audioSettings.masterSlider = masterSlider;
        audioSettings.musicSlider = musicSlider;
        audioSettings.sfxSlider = sfxSlider;

        // --- Wire controller ---
        var pauseGo = new GameObject("PauseMenuController", typeof(PauseMenuController));
        var pauseCtrl = pauseGo.GetComponent<PauseMenuController>();
        pauseCtrl.pausePanel = pausePanel.gameObject;
        pauseCtrl.settingsPanel = settingsPanel.gameObject;
        pauseCtrl.resumeButton = resumeBtn;
        pauseCtrl.settingsButton = settingsBtn;
        pauseCtrl.settingsBackButton = settingsBackBtn;
        pauseCtrl.mainMenuButton = mainMenuBtn;
        pauseCtrl.saveQuitButton = saveQuitBtn;
        pauseCtrl.resetSaveButton = resetSaveBtn;
        pauseCtrl.howToPlayButton = howToPlayBtn;
        pauseCtrl.tutorial = tutorial;
        pauseCtrl.guided = guided;
    }

    internal static void AddSceneToBuildSettings(string path, bool insertFirst)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == path) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
        var newScene = new EditorBuildSettingsScene(path, true);
        if (insertFirst) list.Insert(0, newScene); else list.Add(newScene);
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ---------- Low-level UI helpers ----------

    internal static RectTransform CreateUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // Unity's built-in "UI/Skin/Knob.psd" is a small editor texture - fine for chip-sized
    // circles, but it visibly blurs when stretched out to something as big as the wheel's
    // center dome. This bakes a properly anti-aliased circle at a resolution that stays crisp
    // at that size. It has to be written to disk as a real asset (not just a runtime Sprite/
    // Texture2D) - an in-memory-only sprite has no guid, so its reference goes null again the
    // next time the scene is saved and reloaded, and the Image falls back to a plain rectangle.
    internal static Sprite CreateCircleSprite(int resolution)
    {
        const string dir = "Assets/GeneratedSprites";
        const string path = dir + "/WheelDomeCircle.png";

        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");

        var tex = new Texture2D(resolution, resolution, TextureFormat.ARGB32, false);
        float radius = resolution / 2f;
        var center = new Vector2(radius, radius);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(radius - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // A hollow rounded-rect (opaque border, transparent middle), 9-sliced so the border and
    // corner radius both stay a fixed size while stretching to fit any cell size. Used as a
    // win-highlight outline that sits on top of a bet cell without covering up its own
    // red/black/green color - rounded to match the cells' own rounded corners.
    internal static Sprite CreateFrameSprite(int resolution, int borderPx, int cornerRadius)
    {
        const string dir = "Assets/GeneratedSprites";
        const string path = dir + "/CellFrame.png";

        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");

        var tex = new Texture2D(resolution, resolution, TextureFormat.ARGB32, false);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                bool onBorder = x < borderPx || y < borderPx || x >= resolution - borderPx || y >= resolution - borderPx;

                float shapeAlpha = 1f;
                bool inCornerZone = (x < cornerRadius || x >= resolution - cornerRadius) && (y < cornerRadius || y >= resolution - cornerRadius);
                if (inCornerZone)
                {
                    float cx = x < cornerRadius ? cornerRadius : resolution - cornerRadius - 1;
                    float cy = y < cornerRadius ? cornerRadius : resolution - cornerRadius - 1;
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx + 0.5f, cy + 0.5f));
                    shapeAlpha = Mathf.Clamp01(cornerRadius - dist + 0.5f);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, onBorder ? shapeAlpha : 0f));
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        float sliceBorder = Mathf.Max(borderPx, cornerRadius);
        importer.spriteBorder = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // A solid rounded-rect (filled, not hollow), 9-sliced so the corner radius stays a fixed
    // pixel size while everything else stretches to fit any cell size. Used as the bet cells'
    // own background so they read a little less like flat plastic buttons.
    internal static Sprite CreateRoundedRectSprite(int resolution, int cornerRadius)
    {
        const string dir = "Assets/GeneratedSprites";
        const string path = dir + "/RoundedRect.png";

        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");

        var tex = new Texture2D(resolution, resolution, TextureFormat.ARGB32, false);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float cx = x < cornerRadius ? cornerRadius : x >= resolution - cornerRadius ? resolution - cornerRadius - 1 : x;
                float cy = y < cornerRadius ? cornerRadius : y >= resolution - cornerRadius ? resolution - cornerRadius - 1 : y;
                bool inCornerZone = (x < cornerRadius || x >= resolution - cornerRadius) && (y < cornerRadius || y >= resolution - cornerRadius);
                float alpha = 1f;
                if (inCornerZone)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx + 0.5f, cy + 0.5f));
                    alpha = Mathf.Clamp01(cornerRadius - dist + 0.5f);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    internal static Image CreateImage(string name, Transform parent, Color color)
    {
        var rt = CreateUI(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    internal static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var rt = CreateUI(name, parent);
        var txt = rt.gameObject.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.font = defaultFont;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.alignment = alignment;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Overflow;
        return txt;
    }

    // Classic poker-chip look: colored rim with cream edge marks, a cream ring, then a colored
    // center disc with the value - instead of one flat-colored circle. baseRing and innerDisc
    // both start Gold; BetChip recolors both together to the chip's own token-value tier.
    internal static Image BuildPokerChip(Transform parent, float diameter, out Image innerDisc, out TextMeshProUGUI valueText)
    {
        var baseRing = CreateImage("ChipBase", parent, Gold);
        baseRing.sprite = bigCircleSprite;
        var baseRt = baseRing.rectTransform;
        baseRt.anchorMin = baseRt.anchorMax = baseRt.pivot = new Vector2(0.5f, 0.5f);
        baseRt.sizeDelta = new Vector2(diameter, diameter);
        baseRt.anchoredPosition = Vector2.zero;

        const int dashCount = 8;
        float dashRadius = diameter * 0.4f;
        for (int i = 0; i < dashCount; i++)
        {
            float angleRad = i * (360f / dashCount) * Mathf.Deg2Rad;
            var dash = CreateImage($"EdgeDash_{i}", baseRt, BlackCell);
            var dashRt = dash.rectTransform;
            dashRt.anchorMin = dashRt.anchorMax = dashRt.pivot = new Vector2(0.5f, 0.5f);
            dashRt.sizeDelta = new Vector2(diameter * 0.07f, diameter * 0.18f);
            dashRt.anchoredPosition = new Vector2(dashRadius * Mathf.Sin(angleRad), dashRadius * Mathf.Cos(angleRad));
            dashRt.localRotation = Quaternion.Euler(0, 0, -i * (360f / dashCount));
        }

        var midRing = CreateImage("ChipMidRing", baseRt, Cream);
        midRing.sprite = bigCircleSprite;
        var midRt = midRing.rectTransform;
        midRt.anchorMin = midRt.anchorMax = midRt.pivot = new Vector2(0.5f, 0.5f);
        midRt.sizeDelta = new Vector2(diameter * 0.76f, diameter * 0.76f);
        midRt.anchoredPosition = Vector2.zero;

        innerDisc = CreateImage("ChipInner", baseRt, Gold);
        innerDisc.sprite = bigCircleSprite;
        var innerRt = innerDisc.rectTransform;
        innerRt.anchorMin = innerRt.anchorMax = innerRt.pivot = new Vector2(0.5f, 0.5f);
        innerRt.sizeDelta = new Vector2(diameter * 0.62f, diameter * 0.62f);
        innerRt.anchoredPosition = Vector2.zero;

        valueText = CreateText(innerDisc.rectTransform, "Value", "$1", diameter * 0.24f, new Color(0.15f, 0.1f, 0.02f), TextAlignmentOptions.Midline);
        StretchFull(valueText.rectTransform);
        valueText.raycastTarget = false;

        return baseRing;
    }

    // White outline overlay for marking a winning bet cell without covering up its own color -
    // starts hidden; BettingBoard just toggles it on/off instead of swapping the cell's fill.
    // Gold was the original choice but blended in with the board's gold felt backing/trim.
    internal static Image AddHighlightOverlay(Image background, RectTransform cellRt)
    {
        background.sprite = roundedRectSprite;
        background.type = Image.Type.Sliced;

        var overlay = CreateImage("WinHighlight", cellRt, Color.white);
        overlay.sprite = frameSprite;
        overlay.type = Image.Type.Sliced;
        overlay.raycastTarget = false;
        StretchFull(overlay.rectTransform);
        overlay.gameObject.SetActive(false);
        return overlay;
    }

    // returns a tiny wrapper so callers can access the RectTransform/label without an out-param pile
    internal struct ButtonRect { public RectTransform rect0; public TextMeshProUGUI label; }

    internal static ButtonRect CreateButton(Transform parent, string name, string label, Color bgColor, out Button button, out Image bg, int fontSize)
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

    // Hand-built Background / Fill Area+Fill / Handle Slide Area+Handle hierarchy - the same
    // shape Unity's own "UI > Slider" menu item creates, just assembled in code.
    internal static Slider CreateSlider(Transform parent, string name, Color fillColor)
    {
        var sliderRt = CreateUI(name, parent);
        var slider = sliderRt.gameObject.AddComponent<Slider>();

        var bg = CreateImage("Background", sliderRt, new Color(0, 0, 0, 0.35f));
        bg.sprite = roundedRectSprite;
        bg.type = Image.Type.Sliced;
        StretchFull(bg.rectTransform);

        var fillAreaRt = CreateUI("Fill Area", sliderRt);
        StretchFull(fillAreaRt);

        var fill = CreateImage("Fill", fillAreaRt, fillColor);
        fill.sprite = roundedRectSprite;
        fill.type = Image.Type.Sliced;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.sizeDelta = Vector2.zero;
        fill.rectTransform.anchoredPosition = Vector2.zero;

        var handleAreaRt = CreateUI("Handle Slide Area", sliderRt);
        StretchFull(handleAreaRt);

        var handle = CreateImage("Handle", handleAreaRt, Cream);
        handle.sprite = bigCircleSprite;
        handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        handle.rectTransform.sizeDelta = new Vector2(20, 20);

        slider.targetGraphic = handle;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        return slider;
    }

    // A minimal single-line numeric TMP_InputField - Background image, Text Area (clips text)
    // holding a Placeholder and the live Text, same shape Unity's own "UI > Input Field - TextMeshPro"
    // menu item creates.
    internal static TMP_InputField CreateInputField(Transform parent, string name, Color bgColor)
    {
        var rt = CreateUI(name, parent);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = bgColor;
        bg.sprite = roundedRectSprite;
        bg.type = Image.Type.Sliced;

        var inputField = rt.gameObject.AddComponent<TMP_InputField>();
        inputField.targetGraphic = bg;

        var textAreaRt = CreateUI("Text Area", rt);
        StretchFull(textAreaRt);
        textAreaRt.gameObject.AddComponent<RectMask2D>();

        var placeholder = CreateText(textAreaRt, "Placeholder", "Amount", 16, new Color(1, 1, 1, 0.35f), TextAlignmentOptions.MidlineLeft);
        placeholder.fontStyle = FontStyles.Italic;
        StretchFull(placeholder.rectTransform);

        var text = CreateText(textAreaRt, "Text", "", 16, Cream, TextAlignmentOptions.MidlineLeft);
        StretchFull(text.rectTransform);

        inputField.textViewport = textAreaRt;
        inputField.textComponent = text;
        inputField.placeholder = placeholder;
        inputField.contentType = TMP_InputField.ContentType.IntegerNumber;
        inputField.characterLimit = 7;

        return inputField;
    }

    internal static void StretchFull(Graphic g) => StretchFull(g.rectTransform);
    internal static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    internal static void PinTop(Graphic g, float unusedTop, float height, float unusedOffset) => PinTop(g.rectTransform, height);
    internal static void PinTop(RectTransform rt, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(0, -height);
        rt.offsetMax = new Vector2(0, 0);
    }

    internal static void PinTopStretch(RectTransform rt, float y, float height, float padLeftRight)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(padLeftRight, -(y + height));
        rt.offsetMax = new Vector2(-padLeftRight, -y);
    }

    internal static void PinTopStretchCentered(RectTransform rt, float y, float height, float width)
    {
        rt.anchorMin = new Vector2(0.5f, 1);
        rt.anchorMax = new Vector2(0.5f, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(-width / 2f, -(y + height));
        rt.offsetMax = new Vector2(width / 2f, -y);
    }

    internal static void PinLeft(Graphic g, float x, float width, float parentHeight)
    {
        var rt = g.rectTransform;
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(width, 0);
        rt.anchoredPosition = new Vector2(x, 0);
    }

    internal static void PinRight(Graphic g, float x, float width, float parentHeight, float height = 0)
    {
        PinRight(g.rectTransform, x, width, parentHeight, height);
    }

    internal static void PinRight(RectTransform rt, float x, float width, float parentHeight, float height = 0)
    {
        rt.anchorMin = new Vector2(1, 0.5f);
        rt.anchorMax = new Vector2(1, 0.5f);
        rt.pivot = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(width, height > 0 ? height : parentHeight);
        rt.anchoredPosition = new Vector2(-x, 0);
    }

    internal static void SetRect(RectTransform rt, float x, float yFromTop, float width, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -yFromTop);
    }

    internal static void SetRectTop(RectTransform rt, float x, float yFromTop, float width, float height)
    {
        SetRect(rt, x, yFromTop, width, height);
    }
}
