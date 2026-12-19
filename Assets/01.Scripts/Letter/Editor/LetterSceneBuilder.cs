using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static LetterUiFactory;

/// <summary>
/// 타이틀(Main)과 플레이(Play) 씬, 편지 프리팹을 코드로 만든다.
/// 다시 실행하면 UI와 프리팹을 새로 만들므로 손으로 고친 배치는 사라진다.
/// </summary>
public static class LetterSceneBuilder
{
    private const string TITLE_SCENE_PATH = "Assets/00.Scenes/Main.unity";
    private const string PLAY_SCENE_PATH = "Assets/00.Scenes/Play.unity";
    private const string PREFAB_FOLDER = "Assets/02.Prefabs/Letter";
    private const string AUDIO_PREFAB_PATH = "Assets/02.Prefabs/Manager/AudioManager.prefab";
    private const string BACKGROUND_PATH = "Assets/04.Art/Textures/PostOfficeLoop.png";
    private const float LOBBY_ZOOM = 1.5f;
    private const string FONT_PATH = "Assets/09.Fonts/PyeojinGothic-Bold SDF.asset";

    // 화면 아래에서 책상 윗선까지의 높이. 주인공은 책상 뒤에 선다.
    private const float DESK_TOP = 224f;

    private static readonly Vector2 _buttonSize = new(340f, 84f);
    private static readonly Color _barBack = new(0.03f, 0.03f, 0.06f, 0.9f);
    private static readonly Color _barNormal = new(0.49f, 0.78f, 0.66f);
    private static readonly Color _barPreview = new(0.95f, 0.36f, 0.33f);

    [MenuItem("Tools/Letter/Build Scenes")]
    public static void BuildScenes()
    {
        LetterAssetSync.Sync();
        LoadAssets();

        if (!AssetDatabase.IsValidFolder(PREFAB_FOLDER)) AssetDatabase.CreateFolder("Assets/02.Prefabs", "Letter");
        SavePrefab(new GameObject("GameInputManager", typeof(GameInputManager)));
        BuildTransitionPrefab();
        BuildWordPrefab();
        BuildCharacterPrefab();

        // 씬끼리 서로 가리키므로 Play 파일을 먼저 만들어 둔다.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PLAY_SCENE_PATH) == null)
            EditorSceneManager.SaveScene(
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), PLAY_SCENE_PATH);

        BuildTitleScene();
        BuildPlayScene();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TITLE_SCENE_PATH, true),
            new EditorBuildSettingsScene(PLAY_SCENE_PATH, true)
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[LetterSceneBuilder] 씬과 프리팹을 만들었습니다.");
    }

    /// <summary>배치 실행용. 성공하면 0, 실패하면 1로 끝난다.</summary>
    public static void BuildWindowsFromCommandLine()
    {
        LetterAssetSync.Sync();
        try
        {
            NightPostBuild.Build();
        }
        catch (InvalidOperationException exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
            return;
        }
        EditorApplication.Exit(0);
    }

    #region Scenes

    /// <summary>씬을 열면 앞서 불러온 에셋 참조가 풀릴 수 있어, 연 다음에 다시 불러온다.</summary>
    private static Scene OpenScene(string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        LoadAssets();
        return scene;
    }

    private static void LoadAssets()
    {
        Assets = LetterAssetSync.Load();
        TextFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
        if (TextFont == null) throw new InvalidOperationException($"글꼴이 없습니다: {FONT_PATH}");
    }

    private static GameObject LoadPrefab(string prefabName) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_FOLDER}/{prefabName}.prefab");

    private static void BuildTitleScene()
    {
        Scene scene = OpenScene(TITLE_SCENE_PATH);
        ClearGenerated(scene);
        SetCameraBlack();
        PlaceManagers();
        RectTransform root = CreateCanvas("TitleCanvas");

        // 플레이와 같은 배경을 확대한다. 제목 뒤에 어두운 벽이, 오른쪽에 벨이 온다.
        RectTransform background = CreateRect("Desk", root, Center, new Vector2(156f, 114f), ScreenSize);
        background.localScale = new Vector3(LOBBY_ZOOM, LOBBY_ZOOM, 1f);
        BuildBackground(background);

        RectTransform menu = CreateRect("Menu", root, Center, Vector2.zero, ScreenSize);
        TMP_Text title = CreateText("Title", menu, string.Empty, 120f, Cream, new Vector2(-450f, 200f), new Vector2(800f, 170f),
            TextAlignmentOptions.Left);
        Button start = CreateTextButton("StartButton", menu, "시작", 38f, new Vector2(-680f, -60f), _buttonSize);
        Button quit = CreateTextButton("QuitButton", menu, "끝내기", 38f, new Vector2(-680f, -170f), _buttonSize);

        var controller = root.parent.gameObject.AddComponent<LetterTitleController>();
        Connect(controller, ("_assets", Assets), ("_titleText", title), ("_startButton", start), ("_quitButton", quit),
            ("_background", background), ("_menu", menu.gameObject.AddComponent<CanvasGroup>()));
        ConnectScene(controller, "_playScene", PLAY_SCENE_PATH);
        LetterScenePreview.Apply(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildPlayScene()
    {
        Scene scene = OpenScene(PLAY_SCENE_PATH);
        ClearGenerated(scene);

        if (Camera.main == null)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.GetComponent<Camera>().orthographic = true;
        }
        SetCameraBlack();
        PlaceManagers();
        RectTransform root = CreateCanvas("PlayCanvas");

        BuildBackground(CreateRect("Desk", root, Center, Vector2.zero, ScreenSize));
        LetterCharacterView hero = BuildHero(root);

        // MagicPost.json의 friends와 같은 순서여야 한다.
        string[] ids = { "haru", "sora", "iseul" };
        string[] regions = { "솔섬 등대", "눈꽃역 밤열차", "설산" };
        Color[] colors = { new(0.72f, 0.64f, 0.86f), new(0.28f, 0.5f, 0.38f), new(0.93f, 0.6f, 0.32f) };
        var characters = new LetterCharacterView[ids.Length];
        for (int i = 0; i < ids.Length; i++)
            characters[i] = PlaceCharacter(root, ids[i], regions[i], colors[i], 340f - i * 340f);

        LetterPaperView paper = BuildPaper(root, out RectTransform paperRect, out CanvasGroup paperGroup);

        Image stampImage = CreateSprite("StampButton", root, "Stamp", new Color(0.62f, 0.2f, 0.2f), new Vector2(330f, -440f),
            new Vector2(128f, 160f), true);
        Button stamp = AddButton(stampImage, Color.white, new Color(1f, 0.92f, 0.75f), new Color(0.8f, 0.7f, 0.6f),
            new Color(0.7f, 0.7f, 0.7f));
        Button send = CreateTextButton("SendButton", root, "보내기", 30f, new Vector2(175f, -462f), new Vector2(160f, 72f));

        TMP_Text guide = CreateLabel("Guide", root, "단어를 누르면 가려진다. 다시 누르면 되돌린다.\n도장을 누르면 보낸다.", 22f,
            new Vector2(-175f, -462f), new Vector2(500f, 76f));
        TMP_Text progress = CreateLabel("Progress", root, string.Empty, 32f, new Vector2(-30f, 495f), new Vector2(200f, 56f));

        Image pen = CreateSprite("Pen", root, "Pen", new Color(0.1f, 0.1f, 0.12f), Vector2.zero, new Vector2(16f, 64f));
        pen.rectTransform.pivot = Vector2.zero;
        pen.gameObject.SetActive(false);

        LetterStoryPanelView week = BuildWeekPanel(root);
        LetterStoryPanelView result = BuildResultPanel(root);
        LetterStoryPanelView ending = BuildEndingPanel(root, out Button retry, out Button title);

        GameObject canvas = root.parent.gameObject;
        Connect(canvas.AddComponent<LetterPenView>(), ("_pen", pen.rectTransform), ("_paper", paperRect),
            ("_paperGroup", paperGroup));

        var controller = canvas.AddComponent<LetterPlayController>();
        Connect(controller, ("_assets", Assets), ("_paperView", paper), ("_heroView", hero), ("_weekPanel", week),
            ("_resultPanel", result), ("_endingPanel", ending), ("_progressText", progress),
            ("_guide", guide.transform.parent.gameObject), ("_stampButton", stamp), ("_sendButton", send), ("_retryButton", retry),
            ("_titleButton", title));
        ConnectArray(controller, "_friendViews", characters);
        BuildEntrance(controller);
        ConnectScene(controller, "_titleScene", TITLE_SCENE_PATH);
        LetterScenePreview.Apply(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>등장 순서. 동기 칸, 정신력, 나머지 조작 UI 순으로 나타난다.</summary>
    internal static void BuildEntrance(LetterPlayController controller)
    {
        Transform root = controller.transform.Find("Screen");
        string[] names = { "Character_haru", "Character_sora", "Character_iseul", "Hero/Sanity", "Progress", "SendButton", "StampButton" };
        var panels = new CanvasGroup[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Transform panel = root.Find(names[i]);
            if (panel == null) throw new InvalidOperationException($"등장할 UI를 찾지 못했습니다: {names[i]}");
            panels[i] = panel.gameObject.AddComponent<CanvasGroup>();
        }

        var entrance = controller.gameObject.AddComponent<LetterEntranceView>();
        Connect(entrance, ("_hero", root.Find("Hero/Portrait")));
        ConnectArray(entrance, "_panels", panels);
        Connect(controller, ("_entrance", entrance));
    }

    private static void ClearGenerated(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name is "TitleCanvas" or "PlayCanvas" or "EventSystem" or "AudioManager" or "GameInputManager"
                or "SceneTransitionManager")
                UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void SetCameraBlack()
    {
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = Color.black;
    }

    private static void PlaceManagers()
    {
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AUDIO_PREFAB_PATH));
        PrefabUtility.InstantiatePrefab(LoadPrefab("GameInputManager"));
        PrefabUtility.InstantiatePrefab(LoadPrefab("SceneTransitionManager"));
    }

    #endregion

    #region Play Parts

    private static LetterCharacterView BuildHero(RectTransform root)
    {
        RectTransform hero = CreateRect("Hero", root, Vector2.zero, Vector2.zero, new Vector2(500f, ScreenSize.y));
        hero.pivot = Vector2.zero;

        Image portrait = CreateImage("Portrait", hero, new Color(0.85f, 0.7f, 0.75f), new Vector2(0.5f, 0f),
            new Vector2(0f, DESK_TOP), new Vector2(432f, 580f));
        portrait.rectTransform.pivot = new Vector2(0.5f, 0f);

        Image back = CreateImage("Sanity", hero, Panel, new Vector2(0.5f, 0f), new Vector2(0f, 880f), new Vector2(420f, 100f));
        TMP_Text value = CreateText("Value", back.transform, string.Empty, 32f, Cream, new Vector2(0f, 20f),
            new Vector2(380f, 44f), TextAlignmentOptions.Left);
        LetterSanityBarView bar = BuildBar(back.transform, new Vector2(0f, -24f), new Vector2(380f, 26f), value);

        var view = hero.gameObject.AddComponent<LetterCharacterView>();
        Connect(view, ("_assets", Assets), ("_portrait", portrait), ("_bar", bar));
        SetString(view, "_characterId", "hero");
        return view;
    }

    internal static void BuildBackground(RectTransform desk)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BACKGROUND_PATH);
        if (texture == null) throw new InvalidOperationException($"Desk 배경 파일을 찾지 못했습니다. {BACKGROUND_PATH}");

        var image = desk.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        image.texture = texture;
        image.uvRect = LetterBackgroundView.FrameRect(0);
        desk.gameObject.AddComponent<LetterBackgroundView>();
    }

    private static LetterCharacterView PlaceCharacter(RectTransform root, string id, string region, Color color, float y)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("LetterCharacter"), root);
        instance.name = $"Character_{id}";
        ((RectTransform)instance.transform).anchoredPosition = new Vector2(690f, y);
        instance.transform.Find("Portrait").GetComponent<Image>().color = color;

        var view = instance.GetComponent<LetterCharacterView>();
        SetString(view, "_characterId", id);
        SetString(instance.transform.Find("Region").GetComponent<TMP_Text>(), "m_text", region);
        return view;
    }

    private static LetterPaperView BuildPaper(RectTransform root, out RectTransform paperRect, out CanvasGroup paperGroup)
    {
        RectTransform area = CreateRect("LetterArea", root, Center, new Vector2(-30f, 35f), new Vector2(840f, 660f));
        Image envelope = CreateSprite("Envelope", area, "Envelope", new Color(0.83f, 0.7f, 0.5f), Vector2.zero,
            new Vector2(400f, 260f));
        Image paper = CreateSprite("Paper", area, "LetterPaper", new Color(0.95f, 0.89f, 0.76f), Vector2.zero,
            new Vector2(840f, 660f));
        paperRect = paper.rectTransform;
        paperGroup = paper.gameObject.AddComponent<CanvasGroup>();

        TMP_Text from = CreateText("From", paperRect, string.Empty, 28f, InkSoft, new Vector2(0f, 250f), new Vector2(700f, 40f),
            TextAlignmentOptions.Left);
        TMP_Text to = CreateText("To", paperRect, string.Empty, 28f, InkSoft, new Vector2(0f, 210f), new Vector2(700f, 40f),
            TextAlignmentOptions.Left);

        RectTransform words = CreateRect("Words", paperRect, Center, new Vector2(0f, -20f), new Vector2(716f, 300f));
        Image mark = CreateSprite("StampMark", paperRect, "StampMark", new Color(0.7f, 0.2f, 0.2f, 0.7f), new Vector2(290f, 210f),
            new Vector2(180f, 180f));
        mark.gameObject.SetActive(false);

        var view = area.gameObject.AddComponent<LetterPaperView>();
        Connect(view, ("_fromText", from), ("_toText", to), ("_wordRoot", words), ("_wordPrefab", LoadPrefab("LetterWord").GetComponent<LetterWordView>()), ("_paperGroup", paperGroup), ("_paper", paperRect),
            ("_stampMark", mark.rectTransform), ("_envelope", envelope.rectTransform));
        return view;
    }

    private static LetterStoryPanelView BuildWeekPanel(RectTransform root)
    {
        Image back = CreateImage("WeekPanel", root, Panel, Center, new Vector2(-30f, 35f), new Vector2(640f, 240f), true);
        ApplyBorder(back, "Panel");
        TMP_Text title = CreateText("Title", back.transform, string.Empty, 96f, Cream, Vector2.zero, new Vector2(600f, 160f),
            TextAlignmentOptions.Center);
        return AddPanel(back, title, null, null, null);
    }

    private static LetterStoryPanelView BuildResultPanel(RectTransform root)
    {
        Image back = CreateImage("ResultPanel", root, new Color(0.05f, 0.06f, 0.1f, 0.92f), Center, new Vector2(-30f, 35f),
            new Vector2(840f, 340f), true);
        ApplyBorder(back, "Panel");
        TMP_Text body = CreateText("Body", back.transform, string.Empty, 34f, Cream, new Vector2(0f, 20f),
            new Vector2(720f, 240f), TextAlignmentOptions.Center);
        body.lineSpacing = 20f;
        TMP_Text hint = CreateText("Continue", back.transform, "누르면 계속", 24f, Amber, new Vector2(0f, -135f),
            new Vector2(720f, 40f), TextAlignmentOptions.Right);
        return AddPanel(back, null, body, hint.gameObject, null);
    }

    private static LetterStoryPanelView BuildEndingPanel(RectTransform root, out Button retry, out Button title)
    {
        Image back = CreateImage("EndingPanel", root, new Color(0.03f, 0.035f, 0.06f), Center, Vector2.zero,
            ScreenSize + Vector2.one * 8f, true);
        Image box = CreateImage("Box", back.transform, Clear, Center, new Vector2(0f, 10f), new Vector2(1360f, 900f));
        ApplyBorder(box, "Panel");
        Image portrait = CreateImage("Portrait", back.transform, Clear, Center, new Vector2(0f, 290f), new Vector2(260f, 260f));
        portrait.gameObject.SetActive(false);
        RectTransform texts = CreateRect("Texts", back.transform, Center, Vector2.zero, new Vector2(1280f, 400f));
        TMP_Text heading = CreateText("Title", texts, string.Empty, 72f, Cream, new Vector2(0f, 70f),
            new Vector2(1400f, 120f), TextAlignmentOptions.Center);
        TMP_Text body = CreateText("Body", texts, string.Empty, 38f, Cream, new Vector2(0f, -110f),
            new Vector2(1200f, 240f), TextAlignmentOptions.Center);
        body.lineSpacing = 30f;
        TMP_Text hint = CreateText("Continue", back.transform, "누르면 계속", 26f, Amber, new Vector2(0f, -330f),
            new Vector2(1200f, 50f), TextAlignmentOptions.Center);

        RectTransform buttons = CreateRect("Buttons", back.transform, Center, new Vector2(0f, -330f), new Vector2(800f, 100f));
        retry = CreateTextButton("RetryButton", buttons, "다시 하기", 38f, new Vector2(-200f, 0f), _buttonSize);
        title = CreateTextButton("TitleButton", buttons, "타이틀로", 38f, new Vector2(200f, 0f), _buttonSize);
        LetterStoryPanelView panel = AddPanel(back, heading, body, hint.gameObject, buttons.gameObject);
        Connect(panel, ("_portrait", portrait), ("_textRoot", texts));
        return panel;
    }

    private static LetterStoryPanelView AddPanel(Image back, TMP_Text title, TMP_Text body, GameObject hint, GameObject buttons)
    {
        back.gameObject.AddComponent<CanvasGroup>();
        var panel = back.gameObject.AddComponent<LetterStoryPanelView>();
        Connect(panel, ("_titleText", title), ("_bodyText", body), ("_continueHint", hint), ("_buttons", buttons));
        return panel;
    }

    private static LetterSanityBarView BuildBar(Transform parent, Vector2 position, Vector2 size, TMP_Text valueText)
    {
        Image back = CreateImage("Bar", parent, _barBack, Center, position, size);
        Image fill = CreateImage("Fill", back.transform, _barNormal, Center, Vector2.zero, Vector2.zero);
        Stretch(fill.rectTransform);
        Image preview = CreateImage("Preview", back.transform, _barPreview, Center, Vector2.zero, Vector2.zero);
        Stretch(preview.rectTransform);
        preview.gameObject.SetActive(false);

        var bar = back.gameObject.AddComponent<LetterSanityBarView>();
        Connect(bar, ("_fill", fill.rectTransform), ("_fillImage", fill), ("_preview", preview.rectTransform),
            ("_valueText", valueText));
        SetColor(bar, "_normalColor", _barNormal);
        SetColor(bar, "_tiredColor", Amber);
        return bar;
    }

    #endregion

    #region Prefabs

    private static void BuildTransitionPrefab()
    {
        var manager = new GameObject("SceneTransitionManager", typeof(SceneTransitionManager));
        var canvasObject = new GameObject("FadeCanvas", typeof(Canvas), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(manager.transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        Image fade = CreateImage("Fade", canvasObject.transform, Color.black, Center, Vector2.zero, Vector2.zero, true);
        Stretch(fade.rectTransform);
        var group = fade.gameObject.AddComponent<CanvasGroup>();
        var view = fade.gameObject.AddComponent<SceneTransitionFadeView>();
        Connect(view, ("_canvasGroup", group));
        Connect(manager.GetComponent<SceneTransitionManager>(), ("_fadeView", view));
        SavePrefab(manager);
    }

    private static void BuildWordPrefab()
    {
        RectTransform word = CreateRect("LetterWord", null, new Vector2(0f, 1f), Vector2.zero, new Vector2(160f, 100f));
        word.pivot = new Vector2(0f, 1f);

        TMP_Text role = CreateText("Role", word, "누가", 18f, InkSoft, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        StretchTop(role.rectTransform, -14f, 24f);

        Image hitArea = CreateImage("HitArea", word, Color.white, Center, Vector2.zero, Vector2.zero, true);
        StretchTop(hitArea.rectTransform, -57f, 58f);
        Button button = AddButton(hitArea, Clear, new Color(1f, 0.75f, 0.35f, 0.45f), new Color(1f, 0.65f, 0.3f, 0.7f), Clear);

        TMP_Text text = CreateText("Word", word, "단어", 42f, Ink, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        StretchTop(text.rectTransform, -57f, 58f);

        Image underline = CreateImage("Underline", word, InkSoft, Center, Vector2.zero, Vector2.zero);
        StretchTop(underline.rectTransform, -86f, 2f, 12f);
        Image mask = CreateImage("Mask", word, new Color(0.05f, 0.04f, 0.05f), Center, Vector2.zero, Vector2.zero);
        StretchTop(mask.rectTransform, -57f, 54f, 4f);
        mask.gameObject.SetActive(false);

        var view = word.gameObject.AddComponent<LetterWordView>();
        Connect(view, ("_button", button), ("_wordText", text), ("_roleText", role), ("_underline", underline.gameObject),
            ("_mask", mask.gameObject));
        SavePrefab(word.gameObject);
    }

    private static void BuildCharacterPrefab()
    {
        RectTransform root = CreateRect("LetterCharacter", null, Center, Vector2.zero, new Vector2(500f, 320f));
        Image back = root.gameObject.AddComponent<Image>();
        back.color = Panel;
        back.raycastTarget = false;

        Image highlight = CreateImage("Highlight", root, new Color(1f, 0.85f, 0.5f, 0f), Center, new Vector2(90f, 0f),
            new Vector2(316f, 316f));
        CreateImage("PortraitBack", root, new Color(0.11f, 0.11f, 0.17f), Center, new Vector2(90f, 0f), new Vector2(288f, 288f));
        Image portrait = CreateImage("Portrait", root, Color.white, Center, new Vector2(90f, 0f), new Vector2(260f, 260f));
        CreateSprite("Frame", root, "PortraitFrame", Clear, new Vector2(90f, 0f), new Vector2(300f, 300f));

        TMP_Text nameText = CreateText("Name", root, string.Empty, 40f, Cream, new Vector2(-156f, 70f), new Vector2(160f, 56f),
            TextAlignmentOptions.Left);
        CreateText("Region", root, string.Empty, 20f, Cream, new Vector2(-156f, 10f), new Vector2(160f, 60f),
            TextAlignmentOptions.TopLeft);

        var view = root.gameObject.AddComponent<LetterCharacterView>();
        Connect(view, ("_assets", Assets), ("_portrait", portrait), ("_nameText", nameText),
            ("_highlight", highlight));
        SavePrefab(root.gameObject);
    }

    private static void SavePrefab(GameObject source)
    {
        PrefabUtility.SaveAsPrefabAsset(source, $"{PREFAB_FOLDER}/{source.name}.prefab");
        UnityEngine.Object.DestroyImmediate(source);
    }

    #endregion
}
