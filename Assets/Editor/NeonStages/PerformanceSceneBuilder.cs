using System.Linq;
using Game.AdaptivePerformance;
using Game.AdaptivePerformance.TestScene;
using Game.Cheating.UI;
using Game.GamepadSupport;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

/// <summary>
/// Builds the scene the adaptive performance calibration measures: the heaviest kind of level (a rainy one with a wet
/// street), the player and the largest wave of enemies, a camera that runs along it, the loading screen of the players and
/// the test panel of the admins. Builds the scene anew every time.
/// </summary>
public static partial class NeonInterfaceBuilder
{
    private const string PerformanceScene = Scenes + "AdaptivePerformanceTest.unity";
    private const string PerformanceConfig = "Assets/Modules/AdaptivePerformance/Configs/AdaptivePerformanceConfig.asset";
    private const string PerformanceLevel = "Assets/_Prefabs/Neon Levels/Level 08 HarborNight.prefab";
    private const string Prefabs = "Assets/_Prefabs/";

    // the player and the five enemies of the largest wave, from the left of the screen to the right
    private static readonly (string Prefab, float X, float Z)[] PerformanceFighters =
    {
        ("Enemies/Sumo", 4.2f, -1.9f), ("Enemies/Wrestler", 2.6f, -0.6f), ("Players/newaz_sharif (1)", 0.8f, -1.5f),
        ("Enemies/Purple", -0.9f, -0.5f), ("Enemies/Wasp Robot ban", -2.6f, -1.9f), ("Enemies/Enemy Robot", -4.2f, -0.9f),
    };

    [MenuItem("Tools/Neon Stages/Rebuild performance test scene")]
    public static void PerformanceTest()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // the camera with the rain and the event system are those of the fights
        Scene fight = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity", OpenSceneMode.Single);
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GetAssetPath(All<Manager>(fight).First().skyboxArr[7]));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        Transform camera = Object.Instantiate(All<CameraFollow>(fight).First().gameObject).transform;
        camera.name = "CAMERA";
        GameObject events = Object.Instantiate(All<EventSystem>(fight).First().gameObject);
        events.name = "EventSystem";
        SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
        SceneManager.MoveGameObjectToScene(events, scene);
        EditorSceneManager.CloseScene(fight, true);

        new GameObject("SceneContext").AddComponent<SceneContext>();
        RenderSettings.skybox = sky;
        RenderSettings.fog = false; // StageLook sets the rest

        foreach (System.Type part in new[] { typeof(CameraFollow), typeof(Animator), typeof(CamShake), typeof(CamSlowMotionDelay) })
            foreach (Component c in camera.GetComponentsInChildren(part, true)) Object.DestroyImmediate(c);
        camera.Find("RainEffect").gameObject.SetActive(true);

        var level = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PerformanceLevel));
        level.transform.SetAsLastSibling();

        Transform fighters = new GameObject("Fighters").transform;
        fighters.position = new Vector3(camera.position.x, 0, 0);
        foreach (var (prefab, x, z) in PerformanceFighters) Dummy(fighters, prefab, x, z);

        var drive = camera.gameObject.AddComponent<PerformanceStageCamera>();
        Set(drive, "_fighters", fighters);
        SetNumber(drive, "_fromX", camera.position.x);

        var service = new GameObject("AdaptivePerformance").AddComponent<AdaptivePerformanceService>();
        Set(service, "_config", AssetDatabase.LoadAssetAtPath<AdaptivePerformanceConfig>(PerformanceConfig));
        var bench = service.gameObject.AddComponent<AdaptivePerformanceTestBench>();

        Font words = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.FindAssets("Bebas-Regular t:Font").Select(AssetDatabase.GUIDToAssetPath).First());
        GameObject loading = PerformanceLoading(words, out Image bar, out Text percent, out Text log);
        GameObject panel = PerformancePanel(words, service, bench, out Button menu);

        var loader = new GameObject("AdaptivePerformanceMenuLoader").AddComponent<AdaptivePerformanceMenuLoader>();
        Set(loader, "_service", service);
        Set(loader, "_progressBar", bar);
        Set(loader, "_progressText", percent);
        Set(loader, "_logText", log);
        Set(loader, "_menuButton", menu);
        var admin = loader.gameObject.AddComponent<CheatingContentActivator>();
        SetAll(admin, "_shownInAdmin", panel);
        SetAll(admin, "_hiddenInAdmin", loading);
        panel.SetActive(false);

        EditorSceneManager.SaveScene(scene, PerformanceScene);
        if (EditorBuildSettings.scenes.All(s => s.path != PerformanceScene))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(PerformanceScene, true)).ToArray();
    }

    /// <summary>A fighter that only stands in its idle animation: the pictures, the bones and the cloth without the game.</summary>
    private static void Dummy(Transform parent, string prefab, float x, float z)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab"));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, 0, z);
        go.transform.localRotation = Quaternion.identity;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Untagged";

        // scripts first: some of them need the bodies
        foreach (MonoBehaviour script in go.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            if (script != null && !(script is ClothTails)) Object.DestroyImmediate(script);
        foreach (Joint joint in go.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(joint);
        foreach (Collider body in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(body);
        foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
        foreach (AudioSource sound in go.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(sound);

        foreach (Animator animator in go.GetComponentsInChildren<Animator>(true))
        {
            animator.applyRootMotion = false;
            animator.gameObject.AddComponent<EmptyUnitAnimator>(); // answers the events of the animations
        }
    }

    private static Transform PerformanceCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        Fit(go.transform);
        return go.transform;
    }

    private static GameObject PerformanceLoading(Font font, out Image bar, out Text percent, out Text log)
    {
        Transform canvas = PerformanceCanvas("LoadingUI", 10);
        var screen = Child<Image>(canvas, "Bg");
        Stretch(screen.rectTransform, 0, 0, 0, 0);
        Backdrop(screen.transform, "key_loading");

        Vector2 bottom = new Vector2(0.5f, 0);
        var back = Child<Image>(screen.transform, "Neon Progress");
        Plate(back, "slider_bg", 22);
        Place(back.rectTransform, bottom, bottom, new Vector2(0, 44), new Vector2(760, 22));
        bar = Child<Image>(back.transform, "Fill");
        Plate(bar, "slider_fill", 22);
        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        bar.fillAmount = 0;
        Stretch(bar.rectTransform, 0, 0, 0, 0);
        log = Label(screen.transform, "Neon Log", font, "", 34, White, TextAnchor.LowerLeft);
        Place(log.rectTransform, bottom, bottom, new Vector2(-60, 72), new Vector2(640, 44));
        percent = Label(screen.transform, "Neon Percent", font, "0%", 44, Sun, TextAnchor.LowerRight);
        Place(percent.rectTransform, bottom, bottom, new Vector2(300, 70), new Vector2(160, 52));
        return canvas.gameObject;
    }

    private static GameObject PerformancePanel(Font font, AdaptivePerformanceService service, AdaptivePerformanceTestBench bench, out Button menu)
    {
        Transform canvas = PerformanceCanvas("AdaptivePerformancePanel", 0);
        canvas.gameObject.AddComponent<GamepadNavigationScope>();
        var safe = Child<RectTransform>(canvas, "SafeArea");
        Stretch(safe, 0, 0, 0, 0);

        var plate = Child<Image>(safe, "Neon Readout");
        plate.color = new Color(Ink.r, Ink.g, Ink.b, 0.86f);
        Stretch(plate.rectTransform, 20, 104, 20, 20);
        Text title = Label(plate.transform, "Neon Title", font, "ADAPTIVE PERFORMANCE", 40, Sun, TextAnchor.UpperLeft);
        Stretch(title.rectTransform, 24, 0, 24, 14);

        // label, value or FPS, CPU, GPU, worst frame, note
        Font plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        float[] lefts = { 24, 170, 320, 490, 660, 830 };
        var columns = new Text[lefts.Length];
        for (int i = 0; i < columns.Length; i++)
        {
            columns[i] = Child<Text>(plate.transform, "Column " + i);
            columns[i].font = plain;
            columns[i].supportRichText = true;
            Style(columns[i], 22, White, TextAnchor.UpperLeft);
            Stretch(columns[i].rectTransform, lefts[i], 12, 12, 72);
        }

        var view = canvas.gameObject.AddComponent<AdaptivePerformanceTestPanel>();
        Set(view, "_service", service);
        Set(view, "_bench", bench);
        Set(view, "_safeArea", safe);
        SetAll(view, "_columns", columns);

        string[] fields = { "_runFromTopButton", "_runAgainButton", "_cpuLoadDownButton", "_cpuLoadUpButton", "_gpuLoadDownButton", "_gpuLoadUpButton" };
        string[] captions = { "FROM ULTRA", "RUN AGAIN", "CPU LOAD -", "CPU LOAD +", "GPU LOAD -", "GPU LOAD +" };
        for (int i = 0; i < fields.Length; i++) Set(view, fields[i], PanelButton(safe, font, captions[i], "button_alt", White, i));
        menu = PanelButton(safe, font, "MENU", "button_main", Dark, fields.Length);
        return canvas.gameObject;
    }

    private static Button PanelButton(Transform parent, Font font, string words, string plate, Color color, int place)
    {
        const float width = 170, gap = 8;
        var image = Child<Image>(parent, "Button " + words);
        Plate(image, plate, 64);
        image.raycastTarget = true;
        Place(image.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((place - 3) * (width + gap), 24), new Vector2(width, 64));
        Text label = Label(image.transform, "Text", font, words, 30, color, TextAnchor.MiddleCenter);
        if (color == Dark) Flat(label, Dark);
        return image.gameObject.AddComponent<Button>();
    }

    // ------------------------------------------------------------------------------------------------ settings

    /// <summary>Only the settings window of the menu.</summary>
    [MenuItem("Tools/Neon Stages/Rebuild settings window")]
    public static void MenuSettings()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Menu.unity");
        Transform canvas = All<EnableRespectivePanel>(scene).First().transform;
        Settings(canvas.Find("MainMenu/Settings"), canvas.Find("Coins/CoinsText").GetComponent<Text>().font);
        Persist(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>The quality of the graphics under the volumes: one key per quality level, and the test in the admin's group.</summary>
    private static void QualityRow(Transform settings, Font font)
    {
        var window = (RectTransform)settings.Cast<Transform>().First(t => t.name == "Panel" && t.Find("Privacy") != null);
        Place(window, Mid, Mid, new Vector2(0, -20), new Vector2(632.8f, 470));
        foreach (Transform row in window)
        {
            if (!row.gameObject.activeSelf) continue; // the old rows are switched off
            if (row.name == "SOUND") ((RectTransform)row).anchoredPosition = new Vector2(79, 74);
            if (row.name == "MUSIC") ((RectTransform)row).anchoredPosition = new Vector2(79, -8);
        }

        var quality = Child<RectTransform>(window, "Neon Quality");
        Place(quality, Mid, Mid, new Vector2(0, -90), new Vector2(580, 56));
        Text title = window.Cast<Transform>().First(t => t.name == "SOUND" && t.gameObject.activeSelf).Find("Sound Text").GetComponent<Text>();
        Text words = quality.Find("Title") != null ? quality.Find("Title").GetComponent<Text>() : Object.Instantiate(title, quality);
        words.name = "Title";
        words.text = "QUALITY";
        words.transform.localScale = title.transform.lossyScale / quality.lossyScale.x;
        Place(words.rectTransform, Mid, Mid, new Vector2(-214, 0), title.rectTransform.sizeDelta);

        string[] names = QualitySettings.names;
        const float left = -119, right = 276, gap = 10;
        float width = (right - left - gap * (names.Length - 1)) / names.Length;
        var keys = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            var plate = Child<Image>(quality, "Level " + i);
            Plate(plate, i == names.Length - 1 ? "button_main" : "button_alt", 56);
            plate.raycastTarget = true;
            Place(plate.rectTransform, Mid, new Vector2(0, 0.5f), new Vector2(left + i * (width + gap), 0), new Vector2(width, 56));
            Text label = Label(plate.transform, "Text", font, names[i].ToUpperInvariant(), 34, White, TextAnchor.MiddleCenter);
            Flat(label, i == names.Length - 1 ? Dark : White);
            keys[i] = plate.GetComponent<Button>();
            if (keys[i] == null) keys[i] = plate.gameObject.AddComponent<Button>();
        }

        Transform admin = settings.Find("Admin"), test = admin.Find("Performance Test");
        if (test == null)
        {
            test = Object.Instantiate(admin.Find("Ad Block"), admin);
            test.name = "Performance Test";
            test.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
            test.GetComponentInChildren<Text>(true).text = "Perf. Test";
        }
        // one row under the window
        string[] cheats = { "Button (Legacy)", "Button (Legacy) (1)", "Unlock Levels", "Ad Block", "Performance Test" };
        for (int i = 0; i < cheats.Length; i++) ((RectTransform)admin.Find(cheats[i])).anchoredPosition = new Vector2((i - 2) * 170, -4.2f);

        var view = settings.GetComponent<QualitySettingsUI>();
        if (view == null) view = settings.gameObject.AddComponent<QualitySettingsUI>();
        SetAll(view, "_levels", keys);
        Set(view, "_performanceTestButton", test.GetComponent<Button>());
        var so = new SerializedObject(view);
        KeyLook(so.FindProperty("_current"), "button_main", Dark);
        KeyLook(so.FindProperty("_other"), "button_alt", White);
        so.ApplyModifiedPropertiesWithoutUndo();

        Camera camera = All<Camera>(settings.gameObject.scene).First();
        if (camera.GetComponent<FullResolutionScene>() == null) camera.gameObject.AddComponent<FullResolutionScene>();
    }

    private static void KeyLook(SerializedProperty look, string sprite, Color words)
    {
        Sprite plate = NeonUiSprites.Get(sprite);
        look.FindPropertyRelative("Plate").objectReferenceValue = plate;
        look.FindPropertyRelative("PixelsPerUnit").floatValue = plate.rect.height / 56f;
        look.FindPropertyRelative("Words").colorValue = words;
    }

    private static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetNumber(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetAll(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        Fill(so.FindProperty(field), values);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
