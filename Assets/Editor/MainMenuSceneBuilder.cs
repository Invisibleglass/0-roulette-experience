using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the title screen shown before RouletteMain. Kept separate from RouletteSceneBuilder
// since it's a different scene with its own, much smaller, layout - duplicates a handful of the
// same low-level UI helpers rather than sharing them across files. The generated sprite helpers
// write to the same Assets/GeneratedSprites paths RouletteSceneBuilder uses, so whichever
// builder runs first creates them and the other just reuses (and can regenerate) the same files.
public static class MainMenuSceneBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";

    static TMP_FontAsset defaultFont;
    static Sprite bigCircleSprite;
    static Sprite roundedRectSprite;
    static readonly Color Felt = new Color(0.043f, 0.235f, 0.153f);
    static readonly Color PanelBg = new Color(0.075f, 0.227f, 0.169f);
    static readonly Color Gold = new Color(0.88f, 0.72f, 0.30f);
    static readonly Color Cream = new Color(0.95f, 0.92f, 0.84f);

    [MenuItem("Roulette/Build Main Menu Scene")]
    public static void BuildScene()
    {
        if (System.IO.File.Exists(ScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Main Menu Scene Builder",
                $"{ScenePath} already exists. Rebuild it from scratch? This discards any manual edits made to that scene.",
                "Rebuild", "Cancel");
            if (!overwrite) return;
        }

        defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            EditorUtility.DisplayDialog(
                "Main Menu Scene Builder",
                "TextMeshPro's essential resources aren't imported into this project yet.\n\n" +
                "Go to Window > TextMeshPro > Import TMP Essential Resources, click Import, then run this again.",
                "OK");
            return;
        }
        bigCircleSprite = CreateCircleSprite(256);
        roundedRectSprite = CreateRoundedRectSprite(64, 8);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Felt;
        cam.orthographic = true;

        var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();

        // GameManager isn't DontDestroyOnLoad - each scene builds its own, loading the same
        // save file from disk. Needed here so the tutorial overlay can check/persist whether
        // the player has already seen it.
        var gmGo = new GameObject("GameManager", typeof(GameManager));
        BuildAudioManager();

        var bg = CreateImage("Background", canvasRt, Felt);
        StretchFull(bg);

        var title = CreateText(canvasRt, "Title", "0 roulette experience", 48, Gold, TextAlignmentOptions.Midline);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
        title.rectTransform.sizeDelta = new Vector2(1200, 100);
        title.rectTransform.anchoredPosition = Vector2.zero;

        var subtitle = CreateText(canvasRt, "Subtitle", "Land zero ten times in a row to win.", 20, Cream, TextAlignmentOptions.Midline);
        subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
        subtitle.rectTransform.sizeDelta = new Vector2(900, 50);
        subtitle.rectTransform.anchoredPosition = Vector2.zero;

        var playRt = CreateButton(canvasRt, "PlayButton", "Play", Gold, out Button playBtn, out Image playImg, 26);
        playRt.rect0.anchorMin = playRt.rect0.anchorMax = new Vector2(0.5f, 0.44f);
        playRt.rect0.sizeDelta = new Vector2(240, 64);
        playRt.rect0.anchoredPosition = Vector2.zero;
        playRt.label.color = new Color(0.15f, 0.1f, 0.02f);
        playImg.sprite = roundedRectSprite;
        playImg.type = Image.Type.Sliced;

        var settingsMainRt = CreateButton(canvasRt, "SettingsButton", "Settings", new Color(0.18f, 0.35f, 0.28f), out Button settingsBtn, out Image settingsMainImg, 20);
        settingsMainRt.rect0.anchorMin = settingsMainRt.rect0.anchorMax = new Vector2(0.5f, 0.36f);
        settingsMainRt.rect0.sizeDelta = new Vector2(200, 52);
        settingsMainRt.rect0.anchoredPosition = Vector2.zero;
        settingsMainImg.sprite = roundedRectSprite;
        settingsMainImg.type = Image.Type.Sliced;

        var howToPlayRt = CreateButton(canvasRt, "HowToPlayButton", "How to Play", new Color(0.18f, 0.35f, 0.28f), out Button howToPlayBtn, out Image howToPlayImg, 20);
        howToPlayRt.rect0.anchorMin = howToPlayRt.rect0.anchorMax = new Vector2(0.5f, 0.28f);
        howToPlayRt.rect0.sizeDelta = new Vector2(200, 52);
        howToPlayRt.rect0.anchoredPosition = Vector2.zero;
        howToPlayImg.sprite = roundedRectSprite;
        howToPlayImg.type = Image.Type.Sliced;

        var creditsMainRt = CreateButton(canvasRt, "CreditsButton", "Credits", new Color(0.18f, 0.35f, 0.28f), out Button creditsBtn, out Image creditsMainImg, 20);
        creditsMainRt.rect0.anchorMin = creditsMainRt.rect0.anchorMax = new Vector2(0.5f, 0.20f);
        creditsMainRt.rect0.sizeDelta = new Vector2(200, 52);
        creditsMainRt.rect0.anchoredPosition = Vector2.zero;
        creditsMainImg.sprite = roundedRectSprite;
        creditsMainImg.type = Image.Type.Sliced;

        var quitRt = CreateButton(canvasRt, "QuitButton", "Quit", PanelBg, out Button quitBtn, out Image quitImg, 20);
        quitRt.rect0.anchorMin = quitRt.rect0.anchorMax = new Vector2(0.5f, 0.12f);
        quitRt.rect0.sizeDelta = new Vector2(180, 50);
        quitRt.rect0.anchoredPosition = Vector2.zero;
        quitImg.sprite = roundedRectSprite;
        quitImg.type = Image.Type.Sliced;

        // --- Settings panel overlay ---
        var settingsPanel = CreateImage("SettingsPanel", canvasRt, new Color(0, 0, 0, 0.75f));
        StretchFull(settingsPanel);
        settingsPanel.gameObject.SetActive(false);

        var settingsBox = CreateImage("SettingsBox", settingsPanel.rectTransform, PanelBg);
        settingsBox.sprite = roundedRectSprite;
        settingsBox.type = Image.Type.Sliced;
        settingsBox.rectTransform.anchorMin = settingsBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        settingsBox.rectTransform.sizeDelta = new Vector2(420, 300);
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

        var settingsBackRt = CreateButton(settingsBox.rectTransform, "SettingsBackButton", "Back", new Color(0.18f, 0.35f, 0.28f), out Button settingsBackBtn, out Image settingsBackImg, 18);
        PinTopStretchCentered(settingsBackRt.rect0, 222, 50, 280);
        settingsBackImg.sprite = roundedRectSprite;
        settingsBackImg.type = Image.Type.Sliced;

        var audioSettingsGo = new GameObject("AudioSettingsController", typeof(AudioSettingsController));
        var audioSettings = audioSettingsGo.GetComponent<AudioSettingsController>();
        audioSettings.masterSlider = masterSlider;
        audioSettings.musicSlider = musicSlider;
        audioSettings.sfxSlider = sfxSlider;

        // --- How to Play text pages - opened by the button above. (First-time players get the
        // interactive guided tutorial inside the games instead, so this no longer auto-opens.) ---
        var tutorial = BuildTutorialOverlay(canvasRt, autoShowOnStart: false);

        // --- Credits overlay - reachable anytime via the Credits button above. (It also
        // auto-opens once after the first ever win, but that's wired from RouletteMain's own
        // copy of this overlay, not this one.) ---
        var credits = BuildCreditsOverlay(canvasRt);

        var menuGo = new GameObject("MainMenuController", typeof(MainMenuController));
        var menuCtrl = menuGo.GetComponent<MainMenuController>();
        menuCtrl.playButton = playBtn;
        menuCtrl.quitButton = quitBtn;
        menuCtrl.settingsButton = settingsBtn;
        menuCtrl.settingsBackButton = settingsBackBtn;
        menuCtrl.settingsPanel = settingsPanel.gameObject;
        menuCtrl.howToPlayButton = howToPlayBtn;
        menuCtrl.tutorial = tutorial;
        menuCtrl.creditsButton = creditsBtn;
        menuCtrl.credits = credits;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath, insertFirst: true);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorUtility.DisplayDialog("Main Menu Scene Builder", "Scene built successfully.", "OK");
    }

    // AudioManager is DontDestroyOnLoad at runtime, so only whichever scene loads first actually
    // keeps its instance alive - this one just needs to exist here too so audio works if this
    // scene (the boot scene) is the one that loads first, which it always is in a real build.
    // Clip paths are shared with RouletteSceneBuilder's copy of this same function.
    static void BuildAudioManager()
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

    // "How to Play" - a multi-page modal overlay. Content pages live in TutorialController;
    // this just builds the chrome (box, title, body, page indicator, Back/Next/X) and wires it up.
    // Matches RouletteSceneBuilder's copy of the same overlay so it looks identical in both scenes.
    // "Credits" - a single-view overlay (title, wrapped attribution text, Close). Matches
    // RouletteSceneBuilder's copy of the same overlay content, which is the one that also
    // auto-opens after the first ever win. This one is manual-open only, via the Credits button.
    static CreditsController BuildCreditsOverlay(RectTransform canvasRt)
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

    static TutorialController BuildTutorialOverlay(RectTransform canvasRt, bool autoShowOnStart)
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

        panel.gameObject.SetActive(false);
        return tutorial;
    }

    static void AddSceneToBuildSettings(string path, bool insertFirst)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == path) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
        var newScene = new EditorBuildSettingsScene(path, true);
        if (insertFirst) list.Insert(0, newScene); else list.Add(newScene);
        EditorBuildSettings.scenes = list.ToArray();
    }

    static Sprite CreateCircleSprite(int resolution)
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

    static Sprite CreateRoundedRectSprite(int resolution, int cornerRadius)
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
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Overflow;
        return txt;
    }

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

    static Slider CreateSlider(Transform parent, string name, Color fillColor)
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

    static void PinTopStretchCentered(RectTransform rt, float y, float height, float width)
    {
        rt.anchorMin = new Vector2(0.5f, 1);
        rt.anchorMax = new Vector2(0.5f, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(-width / 2f, -(y + height));
        rt.offsetMax = new Vector2(width / 2f, -y);
    }

    static void SetRect(RectTransform rt, float x, float yFromTop, float width, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -yFromTop);
    }

    static void StretchFull(Graphic g) => StretchFull(g.rectTransform);
    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
