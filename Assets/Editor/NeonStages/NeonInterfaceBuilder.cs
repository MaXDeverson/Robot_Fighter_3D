using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dresses the interface of the scenes in the cyberpunk style (graphite plates, one yellow accent, cold blue for details, red for damage only): replaces the sprites, lays the fight HUD out anew and adds its new parts.
/// Can be run again: what it has added is named "Neon …" and is reused. Buttons keep their components and events.
/// </summary>
public static partial class NeonInterfaceBuilder
{
    private const string Scenes = "Assets/_Scenes/";
    private static readonly Vector2 TopLeft = new Vector2(0, 1), Mid = new Vector2(0.5f, 0.5f);

    // the palette; the sprites are painted with the same colours in Tools/UiArt/art.js
    private static readonly Color Ink = Hex("0A0D12"), Dark = Hex("10141A"), White = Hex("EDF1F5"), Trace = Hex("66778A"), Sun = Hex("F2CB2E"), Red = Hex("E0474C");
    // plates of a light colour: words on them are dark
    private static readonly HashSet<string> LightPlates = new HashSet<string> { "button_main", "button_buy", "header", "hud_tag" };

    // pictures of the levels in the menu, in the order of NeonStageBuilder
    private static readonly string[] LevelPictures =
    {
        "town", "harbor", "club", "town", "harbor", "metro", "roofs", "harbornight", "town", "club",
        "harbornight", "roofs", "harbor", "metro", "town", "harbornight", "club", "roofs", "harbor", "town",
    };

    // whole pictures: the old sprite and the new one
    private static readonly Dictionary<string, string> Pictures = new Dictionary<string, string>
    {
        { "play", "mb_play" }, { "buy", "mb_buy" }, { "next", "mb_next" }, { "resume", "mb_resume" }, { "restart", "mb_restart" }, { "home", "mb_home" },
        { "rate us", "mb_rate" }, { "more game", "mb_more" }, { "remove ads", "mb_noads" }, { "setting1", "mb_settings" }, { "exit", "mb_exit" },
        { "add", "tag_ads" }, { "level failed", "title_failed" }, { "level complete", "title_complete" },
        { "Buy no ads", "shop_noads" }, { "Buy all", "shop_chars" }, { "Buy levels", "shop_levels" }, { "Buy Every", "shop_all" },
        { "Locked Level", "level_locked" },
    };

    // stretched plates: the old sprite and the new one
    private static readonly Dictionary<string, string> Plates = new Dictionary<string, string>
    {
        { "panel bg", "panel" }, { "textet bar", "header" }, { "price bar", "hud_panel" }, { "price box", "hud_panel" }, { "specs pannel", "card" },
        { "empty button", "button_main" }, { "unfill", "slider_bg" }, { "fill", "slider_fill" }, { "fill bar", "slider_fill" },
    };

    [MenuItem("Tools/Neon Stages/Rebuild interface")]
    public static void RebuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        NeonUiSprites.ImportAll();
        Gameplay(); Menu(); Splash(); PerformanceTest();
    }

    // ------------------------------------------------------------------------------------------------ fight

    public static void Gameplay()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity");
        Transform canvas = All<UIJoystick>(scene).First().GetComponentInParent<Canvas>(true).rootCanvas.transform;

        PlayerPanel(canvas.Find("HUD/PlayerHealthBar"));
        canvas.Find("HUD/EnemyHealthBar").gameObject.SetActive(false); // the bars are over the enemies now
        Transform hud = canvas.Find("HUD");
        EnemyBars(hud);
        Combo(hud);
        var pointer = hud.Find("HandPointer").GetComponent<Image>();
        Picture(pointer, "warn_arrow");
        Place(pointer.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 90), new Vector2(230, 115));

        Transform pause = canvas.Find("PauseBtn");
        Picture(pause.GetComponent<Image>(), "btn_pause");
        pause.localScale = Vector3.one;
        Place((RectTransform)pause, Vector2.one, Vector2.one, new Vector2(-22, -18), new Vector2(124, 124));
        pause.Find("Image").gameObject.SetActive(false);

        Transform touch = canvas.Find("TouchScreenControls");
        Picture(touch.Find("VirtualJoystick").GetComponent<Image>(), "joystick");
        Picture(touch.Find("VirtualJoystick/Handle").GetComponent<Image>(), "joystick_handle");
        ((RectTransform)touch.Find("VirtualJoystick/Handle")).sizeDelta = new Vector2(168, 168);
        FightButton(touch, "ButtonPunch", "btn_punch", -240, 215, 300);
        FightButton(touch, "ButtonKick", "btn_kick", -492, 148, 196);
        FightButton(touch, "ButtonJump", "btn_jump", -462, 362, 196);
        FightButton(touch, "ButtonDefend", "btn_defend", -242, 462, 188);
        Ultimate(touch);
        WeaponPlate(hud);

        foreach (Transform screen in canvas)
            if (screen.name != "HUD" && screen.name != "PauseBtn" && screen.name != "TouchScreenControls") Dress(screen, 1.1f);

        Panels(canvas);
        Persist(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void PlayerPanel(Transform bar)
    {
        var old = bar.GetComponent<UIHUDHealthBar>();
        Font font = old.nameField.font;

        var frame = bar.Find("Player Icon Frame").GetComponent<Image>();
        Place(frame.rectTransform, TopLeft, TopLeft, new Vector2(-20, 20), new Vector2(214, 214));
        frame.transform.SetAsFirstSibling();
        Portrait(frame, old.playerPortrait, "hud_portrait_back", "hud_portrait");

        Image tag = Child<Image>(bar, "Neon Tag");
        Plate(tag, "hud_tag", 44);
        Place(tag.rectTransform, TopLeft, TopLeft, new Vector2(-22, -146), new Vector2(112, 46));
        Label(tag.transform, "Neon Label", font, "1P", 36, Dark, TextAnchor.MiddleCenter);

        Style(old.nameField, 42, White, TextAnchor.MiddleLeft);
        Place(old.nameField.rectTransform, TopLeft, TopLeft, new Vector2(218, 16), new Vector2(330, 48));
        var cash = bar.Find("Text_PlayerCash").GetComponent<Text>();
        Style(cash, 42, Sun, TextAnchor.MiddleRight);
        Place(cash.rectTransform, TopLeft, TopLeft, new Vector2(520, 16), new Vector2(264, 48));

        // health
        Slider slider = old.HpSlider;
        if (PrefabUtility.IsPartOfPrefabInstance(slider)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(slider.gameObject), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(slider.gameObject);
        slider.transform.localScale = Vector3.one;
        slider.interactable = false;
        Place((RectTransform)slider.transform, TopLeft, TopLeft, new Vector2(196, -36), new Vector2(604, 56));
        var back = slider.transform.Find("Background").GetComponent<Image>();
        Picture(back, "hud_bar_bg");
        back.preserveAspect = false;
        Stretch(back.rectTransform, 0, 0, 0, 0);
        var area = (RectTransform)slider.transform.Find("Fill Area");
        Stretch(area, 10, 9, 10, 9);
        var trail = Child<Image>(area, "Neon Trail");
        trail.transform.SetAsFirstSibling();
        Plate(trail, "hud_bar_lag", 38);
        Stretch(trail.rectTransform, 0, 0, 0, 0);
        var fill = slider.fillRect.GetComponent<Image>();
        Plate(fill, "hud_bar_fill", 38);
        slider.fillRect.offsetMin = slider.fillRect.offsetMax = Vector2.zero;
        var ticks = Child<Image>(slider.transform, "Neon Ticks");
        Picture(ticks, "hud_bar_ticks");
        ticks.preserveAspect = false;
        Stretch(ticks.rectTransform, 10, 9, 10, 9);
        Text health = Label(slider.transform, "Neon Health", font, "100 / 100", 38, White, TextAnchor.MiddleCenter);

        // progress of the level
        Image panel = Child<Image>(bar, "Neon Progress");
        Plate(panel, "hud_strip", 84);
        Place(panel.rectTransform, TopLeft, TopLeft, new Vector2(200, -100), new Vector2(402, 84));
        Text percent = Label(panel.transform, "Neon Percent", font, "0%", 48, White, TextAnchor.MiddleLeft);
        Stretch(percent.rectTransform, 24, 0, 200, 0);
        var waves = new Image[4];
        for (int i = 0; i < waves.Length; i++)
        {
            waves[i] = Child<Image>(panel.transform, "Neon Wave " + (i + 1));
            Picture(waves[i], "hud_pip_off");
            Place(waves[i].rectTransform, new Vector2(0, 0.5f), Mid, new Vector2(172 + i * 54, 0), new Vector2(56, 56));
        }

        var hud = bar.GetComponent<PlayerHud>();
        if (hud == null) hud = bar.gameObject.AddComponent<PlayerHud>();
        var so = new SerializedObject(hud);
        so.FindProperty("_health").objectReferenceValue = slider;
        so.FindProperty("_trail").objectReferenceValue = trail.rectTransform;
        so.FindProperty("_healthText").objectReferenceValue = health;
        so.FindProperty("_progressText").objectReferenceValue = percent;
        so.FindProperty("_waveDone").objectReferenceValue = NeonUiSprites.Get("hud_pip_on");
        so.FindProperty("_waveAhead").objectReferenceValue = NeonUiSprites.Get("hud_pip_off");
        Fill(so.FindProperty("_waves"), waves);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnemyBars(Transform hud)
    {
        Font font = hud.GetComponentInChildren<UIHUDHealthBar>(true).nameField.font;
        var root = Child<RectTransform>(hud, "Neon Enemy Bars");
        Stretch(root, 0, 0, 0, 0);
        root.SetAsFirstSibling();
        var bar = Child<RectTransform>(root, "Bar");
        Place(bar, Mid, new Vector2(0.5f, 0), Vector2.zero, new Vector2(168, 26));
        var back = Child<Image>(bar, "Back");
        Picture(back, "enemy_bar_bg"); back.preserveAspect = false;
        Stretch(back.rectTransform, 0, 0, 0, 0);
        foreach (string name in new[] { "Lag", "Fill" })
        {
            var fill = Child<Image>(bar, name);
            Plate(fill, "enemy_bar_fill", 18);
            Place(fill.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(158, 18));
            fill.color = name == "Lag" ? White : Red;
        }
        Text title = Label(bar, "Name", font, "ENEMY", 24, White, TextAnchor.LowerCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 1), new Vector2(260, 30));
        bar.gameObject.SetActive(false);

        var bars = root.GetComponent<EnemyHealthBars>();
        if (bars == null) bars = root.gameObject.AddComponent<EnemyHealthBars>();
        var so = new SerializedObject(bars);
        so.FindProperty("_template").objectReferenceValue = bar;
        so.FindProperty("_heightOverHead").floatValue = 0f;
        so.FindProperty("_high").colorValue = Red;
        so.FindProperty("_low").colorValue = Hex("FF7A3D");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Combo(Transform hud)
    {
        var root = Child<RectTransform>(hud, "Neon Combo");
        Place(root, Vector2.one, Vector2.one, new Vector2(-44, -176), new Vector2(560, 210));
        var group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        var content = Child<RectTransform>(root, "Content");
        Stretch(content, 0, 0, 0, 0);
        content.pivot = new Vector2(0.7f, 0.5f);
        var hits = Child<Image>(content, "Hits");
        Picture(hits, "combo_hits");
        Place(hits.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 6), new Vector2(225, 130));
        var digits = Child<RectTransform>(content, "Digits");
        Place(digits, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-172, 0), new Vector2(0, 0));
        var images = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            images[i] = Child<Image>(digits, "Digit " + i);
            Picture(images[i], "combo_0");
            Place(images[i].rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-i * 104, 0), new Vector2(155, 200));
        }

        var combo = root.GetComponent<ComboCounter>();
        if (combo == null) combo = root.gameObject.AddComponent<ComboCounter>();
        var so = new SerializedObject(combo);
        so.FindProperty("_content").objectReferenceValue = content;
        so.FindProperty("_group").objectReferenceValue = group;
        so.FindProperty("_digitWidth").floatValue = 104;
        Fill(so.FindProperty("_digits"), images);
        Fill(so.FindProperty("_digitSprites"), Enumerable.Range(0, 10).Select(n => NeonUiSprites.Get("combo_" + n)).ToArray());
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void FightButton(Transform touch, string name, string sprite, float x, float y, float size)
    {
        var image = touch.Find(name).GetComponent<Image>();
        Picture(image, sprite);
        Place(image.rectTransform, new Vector2(1, 0), Mid, new Vector2(x, y), new Vector2(size, size));
    }

    [MenuItem("Tools/Neon Stages/Add the ultimate button")]
    public static void AddUltimateButton()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity");
        Ultimate(All<UIJoystick>(scene).First().transform.parent);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>The button of the ultimate, a copy of the defend button with a cooldown over it.</summary>
    private static void Ultimate(Transform touch)
    {
        const string sprite = "btn_ult_hurricane"; // the fighter's own picture replaces it in the fight
        Transform button = touch.Find("ButtonUltimate");
        if (button == null)
        {
            Transform defend = touch.Find("ButtonDefend");
            button = Object.Instantiate(defend.gameObject, touch, false).transform;
            button.name = "ButtonUltimate";
            button.SetSiblingIndex(defend.GetSiblingIndex() + 1);
        }
        FightButton(touch, button.name, sprite, -92, 402, 172);

        var input = button.GetComponent<UIButton>();
        input.actionDown = input.actionUp = PlayerUltimate.InputAction;
        var click = new SerializedObject(button.GetComponent<MyButtonEvent>());
        click.FindProperty("_action").stringValue = PlayerUltimate.InputAction;
        click.ApplyModifiedPropertiesWithoutUndo();

        var badge = button.GetComponentInChildren<Game.GamepadSupport.GamepadPromptBadge>(true);
        if (badge != null)
        {
            var reference = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/GameControls.inputactions")
                .OfType<UnityEngine.InputSystem.InputActionReference>().First(r => r.action.name == PlayerUltimate.InputAction && (r.hideFlags & HideFlags.HideInHierarchy) == 0);
            var prompt = new SerializedObject(badge);
            prompt.FindProperty("_action").objectReferenceValue = reference;
            prompt.ApplyModifiedPropertiesWithoutUndo();
        }

        Image shade = Child<Image>(button, "Neon Cooldown");
        Picture(shade, sprite);
        shade.color = new Color(0f, 0f, 0f, 0.72f);
        shade.type = Image.Type.Filled;
        shade.fillMethod = Image.FillMethod.Radial360;
        shade.fillOrigin = (int)Image.Origin360.Top;
        shade.fillClockwise = false;
        shade.fillAmount = 0f;
        Stretch(shade.rectTransform, 0, 0, 0, 0);
        Font font = touch.root.GetComponentInChildren<UIHUDHealthBar>(true).nameField.font;
        Text seconds = Label(button, "Neon Seconds", font, "", 64, White, TextAnchor.MiddleCenter);
        shade.transform.SetSiblingIndex(0);
        seconds.transform.SetSiblingIndex(1);

        var look = button.GetComponent<UltimateButton>();
        if (look == null) look = button.gameObject.AddComponent<UltimateButton>();
        var so = new SerializedObject(look);
        so.FindProperty("_picture").objectReferenceValue = button.GetComponent<Image>();
        so.FindProperty("_shade").objectReferenceValue = shade;
        so.FindProperty("_seconds").objectReferenceValue = seconds;
        so.FindProperty("_pop").objectReferenceValue = seconds.rectTransform;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(touch.gameObject.scene);
    }

    private static void Panels(Transform canvas)
    {
        // OBJECTIVE, CHOOSE WEAPON, GAME PAUSED: the title sits on the upper edge of the panel
        Title(canvas.Find("LevelObjective/Bg/Panel/Image"), 460, 0);
        Place((RectTransform)canvas.Find("LevelObjective/Bg/Panel/OK"), new Vector2(0.5f, 0), Mid, new Vector2(0, 92), new Vector2(280, 96));
        Transform weapons = canvas.Find("Level Weapon Choise/Bg/Panel");
        Title(weapons.Find("Header"), 560, 0);
        weapons.Find("Header").GetComponentInChildren<Text>(true).text = "CHOOSE WEAPON";
        foreach (Transform choice in weapons)
        {
            if (!choice.name.StartsWith("Choice")) continue;
            Plate(choice.GetComponent<Image>(), "card", 240);
            choice.Find("Image Back").GetComponent<Image>().enabled = false;
            var weapon = choice.Find("Text").GetComponent<Text>();
            weapon.color = White;
            weapon.rectTransform.anchoredPosition = new Vector2(0, -106);
        }
        Plate(weapons.Find("OK").GetComponent<Image>(), "button_alt", 90);

        Vector2 wide = new Vector2(402, 150);
        Transform paused = canvas.Find("LevelPauseScrn/Bg/Panel");
        var plate = Child<Image>(paused, "Neon Header");
        Plate(plate, "header", 96);
        Place(plate.rectTransform, new Vector2(0.5f, 1), Mid, Vector2.zero, new Vector2(460, 96));
        plate.transform.SetAsFirstSibling();
        var title = paused.Find("Image").GetComponent<Text>();
        Place(title.rectTransform, new Vector2(0.5f, 1), Mid, new Vector2(0, -2), new Vector2(320, 66));
        Flat(title, Dark);
        Place((RectTransform)paused.Find("Resume"), Mid, Mid, new Vector2(0, 142), wide);
        Place((RectTransform)paused.Find("Restart"), Mid, Mid, new Vector2(0, -10), wide);
        Place((RectTransform)paused.Find("Home"), Mid, Mid, new Vector2(0, -162), wide);

        Transform failed = canvas.Find("LevelFailScrn/Bg/Panel");
        Place((RectTransform)failed, Mid, Mid, new Vector2(0, -12), new Vector2(1093, 565));
        Place((RectTransform)failed.Find("Image"), new Vector2(0.5f, 1), Mid, new Vector2(0, -160), new Vector2(765, 170));
        Picture(failed.Find("Restart").GetComponent<Image>(), "mb_retry");
        Place((RectTransform)failed.Find("Restart"), Mid, Mid, new Vector2(216, -130), wide);
        Place((RectTransform)failed.Find("Levels"), Mid, Mid, new Vector2(216, -130), wide);
        Place((RectTransform)failed.Find("Home"), Mid, Mid, new Vector2(-216, -130), wide);

        Transform complete = canvas.Find("LevelCompleteScrn/Bg/Panel");
        Place((RectTransform)complete.Find("Image"), new Vector2(0.5f, 1), Mid, new Vector2(0, -120), new Vector2(935, 170));
        Place((RectTransform)complete.Find("Next"), Mid, Mid, new Vector2(216, -164), wide);
        Place((RectTransform)complete.Find("Home"), Mid, Mid, new Vector2(-216, -164), wide);
        var score = complete.Find("Score").GetComponent<Text>();
        score.color = Sun;
        score.alignment = TextAnchor.MiddleLeft;
        Place(score.rectTransform, Mid, new Vector2(0, 0.5f), new Vector2(-396, 0), new Vector2(520, 74));
        var twice = complete.Find("2x Money").GetComponent<Image>();
        Plate(twice, "button_buy", 100);
        Place(twice.rectTransform, Mid, Mid, new Vector2(290, 0), new Vector2(236, 100));
        Place((RectTransform)twice.transform.Find("2X"), Mid, Mid, new Vector2(-44, 0), new Vector2(120, 80));
        var ad = (RectTransform)twice.transform.Find("Ad");
        ad.localScale = Vector3.one;
        Place(ad, Mid, Mid, new Vector2(54, 0), new Vector2(96, 58));

        Transform dialog = canvas.Find("Dialog Window/Panel");
        Place((RectTransform)dialog, Mid, Mid, new Vector2(0, -30), new Vector2(546, 341));
        Place((RectTransform)dialog.Find("OK"), new Vector2(0.5f, 0), Mid, new Vector2(0, 62), new Vector2(180, 64));
        Backdrop(canvas.Find("Loading/Bg"), "key_loading");
        Finish(canvas);
    }

    private static void Title(Transform header, float width, float y)
    {
        header.localScale = Vector3.one;
        Plate(header.GetComponent<Image>(), "header", 96);
        Place((RectTransform)header, new Vector2(0.5f, 1), Mid, new Vector2(0, y), new Vector2(width, 96));
        Stretch(header.GetComponentInChildren<Text>(true).rectTransform, 70, 14, 70, 14);
    }

    /// <summary>Common to all screens: dark words on light plates, no coloured halos, no gloss running over the buttons.</summary>
    private static void Finish(Transform canvas)
    {
        foreach (Text text in canvas.GetComponentsInChildren<Text>(true))
        {
            text.fontStyle = FontStyle.Normal; // the font has one weight, a thickened one looks smeared
            var plate = text.transform.parent.GetComponent<Image>();
            if (plate != null && plate.enabled && plate.sprite != null && LightPlates.Contains(plate.sprite.name)) Flat(text, Dark);
            foreach (Shadow shadow in text.GetComponents<Shadow>()) shadow.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.85f);
        }
        foreach (_2dxFX_Shiny_Reflect gloss in canvas.GetComponentsInChildren<_2dxFX_Shiny_Reflect>(true))
        {
            gloss.enabled = false;
            gloss.GetComponent<Image>().material = null;
        }
    }

    private static void Flat(Text text, Color color)
    {
        text.color = color;
        foreach (Shadow shadow in text.GetComponents<Shadow>()) shadow.enabled = false;
    }

    // ------------------------------------------------------------------------------------------------ menu

    public static void Menu()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Menu.unity");
        Transform canvas = All<EnableRespectivePanel>(scene).First().transform;
        Fit(canvas);
        foreach (Transform screen in canvas) Dress(screen, 1.7f);

        Backdrop(canvas.Find("MainMenu"), "key_loading", 56); // the name of the game goes under the plate with the coins
        Backdrop(canvas.Find("LoadingPanel"), "key_loading");
        Backdrop(canvas.Find("MissionsPanel"), "bg_map");
        Backdrop(canvas.Find("SelectionPanel"), "bg_garage");

        Coins(canvas.Find("Coins"));
        Font font = canvas.Find("Coins/CoinsText").GetComponent<Text>().font;
        MainScreen(canvas.Find("MainMenu"));
        Garage(canvas.Find("SelectionPanel"), font);
        Heading(canvas.Find("MissionsPanel"), font, "SELECT LEVEL");
        Levels(canvas.Find("MissionsPanel/Scroll View"), font);
        Heading(canvas.Find("InAppOffer"), font, "SHOP");
        Shop(canvas.Find("InAppOffer/Panel"));
        Settings(canvas.Find("MainMenu/Settings"), font);
        Finish(canvas);
        Persist(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>1280 x 720 always fits: long phones get more width, tablets more height.</summary>
    private static void Fit(Transform canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    private static void Heading(Transform screen, Font font, string words)
    {
        Text title = Label(screen, "Neon Title", font, words, 50, White, TextAnchor.MiddleLeft);
        Place(title.rectTransform, TopLeft, TopLeft, new Vector2(162, -20), new Vector2(500, 70));
        title.transform.SetSiblingIndex(screen.Find("header (1)").GetSiblingIndex() + 1);
    }

    private static void Coins(Transform coins)
    {
        Plate(coins.GetComponent<Image>(), "hud_panel", 70);
        Place((RectTransform)coins, Vector2.one, Vector2.one, new Vector2(-20, -20), new Vector2(240, 70));
        Cash(coins.Find("Back"), 18);
        var number = coins.Find("CoinsText").GetComponent<Text>();
        number.color = White;
        number.alignment = TextAnchor.MiddleRight;
        Stretch(number.rectTransform, 86, 10, 24, 8);
    }

    /// <summary>The banknote of the plates with money.</summary>
    private static void Cash(Transform back, float left)
    {
        back.GetComponent<Image>().enabled = false;
        back.localScale = Vector3.one;
        Place((RectTransform)back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(left, 0), new Vector2(58, 58));
        var note = back.Find("Image (1)").GetComponent<Image>();
        Picture(note, "icon_cash");
        Stretch(note.rectTransform, 0, 0, 0, 0);
    }

    private static void MainScreen(Transform menu)
    {
        var footer = Child<Image>(menu, "Neon Footer");
        Picture(footer, "header_bar");
        footer.preserveAspect = false;
        footer.transform.SetSiblingIndex(menu.Find("header").GetSiblingIndex());
        footer.rectTransform.anchorMin = Vector2.zero;
        footer.rectTransform.anchorMax = new Vector2(1, 0);
        footer.rectTransform.pivot = Mid;
        footer.rectTransform.sizeDelta = new Vector2(0, 180);
        footer.rectTransform.anchoredPosition = new Vector2(0, 90);
        footer.rectTransform.localScale = new Vector3(1, -1, 1);

        // the one that disappears after the purchase is the last, so that it leaves no gap
        string[] row = { "OptionBtn", "RateBtn", "MoreBtn", "Remove Ads" };
        for (int i = 0; i < row.Length; i++) Place((RectTransform)menu.Find(row[i]), Vector2.zero, Vector2.zero, new Vector2(18 + i * 222, 17), new Vector2(218, 81.3f));
        Place((RectTransform)menu.Find("Play"), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 12), new Vector2(330, 123));
        ShopButton(menu);
    }

    /// <summary>Opens the shop; stands in the top left corner, to the right of Exit.</summary>
    public static void ShopButton(Transform menu)
    {
        var picture = Child<Image>(menu, "ShopBtn");
        Picture(picture, "mb_shop");
        picture.raycastTarget = true;
        Place(picture.rectTransform, TopLeft, TopLeft, new Vector2(150, -11), new Vector2(238, 88.8f));
        picture.transform.SetSiblingIndex(menu.Find("Exit").GetSiblingIndex() + 1);
        if (picture.GetComponent<Button>() != null) return;
        var button = picture.gameObject.AddComponent<Button>();
        button.targetGraphic = picture;
        UnityEventTools.AddPersistentListener(button.onClick, menu.GetComponent<Main_Menu>().Shop);
    }

    /// <summary>Only the portraits of the player: in the selection of the fighters and beside the health. Leaves the rest of both scenes as it is.</summary>
    [MenuItem("Tools/Neon Stages/Rebuild portraits")]
    public static void Portraits()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string part in new[] { "hud_portrait", "hud_portrait_back", "Menu/face_back", "Menu/face_frame", "Portraits/player_kai", "Portraits/Vampire Hunter 1", "Portraits/NAWAZ_GANJA" })
            NeonUiSprites.ImportSprite(NeonUiSprites.Dir + part + ".png", Vector4.zero, 512);
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Menu.unity");
        Transform list = All<Garrage>(scene).First().transform.Find("panle");
        Face(list.Find("CHAR1"), "player_kai");
        Face(list.Find("CHAR1 (1)"), "Vampire Hunter 1");
        Face(list.Find("CHAR1 (3)"), "NAWAZ_GANJA");
        Face(list.Find("CHAR1 (4)"), "khowaja_sahib"); // Jin, not offered now
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        scene = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity");
        UIHUDHealthBar bar = All<UIHUDHealthBar>(scene).First(b => b.isPlayer);
        bar.playerPortrait.sprite = Hero("player_kai"); // the fighter of the player replaces it in the fight
        Portrait(bar.transform.Find("Player Icon Frame").GetComponent<Image>(), bar.playerPortrait, "hud_portrait_back", "hud_portrait");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>The icon of a fighter, the same one in the menu and in the fight; named after the prefab.</summary>
    private static Sprite Hero(string prefab) => AssetDatabase.LoadAssetAtPath<Sprite>(NeonUiSprites.Dir + "Portraits/" + prefab + ".png");

    /// <summary>A button of the selection: the framed icon of a fighter, the frame of the selected one stays over it.</summary>
    private static void Face(Transform button, string prefab)
    {
        var icon = Child<Image>(Child<Image>(button, "Neon Portrait").transform, "Neon Icon");
        icon.sprite = Hero(prefab);
        Portrait(button.GetComponent<Image>(), icon, "face_back", "face_frame");
        button.GetComponent<Button>().targetGraphic = icon; // the picture answers to the touch, not the plate behind it
    }

    /// <summary>
    /// A portrait of separate parts: the plate, the icon over it and the frame over both. The icon is cut to the shape of the plate,
    /// so any picture fits: change only the sprite of the icon, or move and scale the icon in its frame.
    /// </summary>
    private static void Portrait(Image plate, Image icon, string back, string frame)
    {
        Picture(plate, back);
        var window = Child<Image>(plate.transform, "Neon Portrait");
        Picture(window, back);
        Stretch(window.rectTransform, 0, 0, 0, 0);
        window.transform.SetSiblingIndex(0);
        var mask = window.GetComponent<Mask>();
        if (mask == null) mask = window.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        icon.transform.SetParent(window.transform, false);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Stretch(icon.rectTransform, 0, 0, 0, 0);

        var border = Child<Image>(plate.transform, "Neon Frame");
        Picture(border, frame);
        Stretch(border.rectTransform, 0, 0, 0, 0);
        border.transform.SetSiblingIndex(1);
    }

    private static void Garage(Transform garage, Font font)
    {
        Heading(garage, font, "SELECT FIGHTER");
        Transform list = garage.Find("panle");
        list.Find("Image").GetComponent<Image>().enabled = false;
        list.Find("Text").GetComponent<Text>().enabled = false;
        // one under another. The number of the button is the number of the fighter in Garrage, in PlayerSpawnPoint and in the saved
        // purchases, so the others keep their numbers: 2 is empty (the fighter was removed), 4 is Jin, who is not offered
        const float face = 172, step = 184;
        (string button, string fighter)[] offered = { ("CHAR1", "player_kai"), ("CHAR1 (1)", "Vampire Hunter 1"), ("CHAR1 (3)", "NAWAZ_GANJA") };
        Place((RectTransform)list, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -46), new Vector2(face + 24, step * offered.Length + 12));
        foreach (Transform button in list) if (button.name.StartsWith("CHAR1")) button.gameObject.SetActive(offered.Any(o => o.button == button.name));
        for (int i = 0; i < offered.Length; i++)
        {
            Transform button = list.Find(offered[i].button);
            Face(button, offered[i].fighter);
            Place((RectTransform)button, Mid, Mid, new Vector2(0, ((offered.Length - 1) / 2f - i) * step), new Vector2(face, face));
            Transform frame = button.Cast<Transform>().First(c => c.name.StartsWith("active"));
            Picture(frame.GetComponent<Image>(), "frame_select");
            Place((RectTransform)frame, Mid, Mid, Vector2.zero, new Vector2(184, 184));
        }

        foreach (Transform specs in garage)
        {
            if (!specs.name.StartsWith("SpecsPanel")) continue;
            Plate(specs.GetComponent<Image>(), "card", 220);
            Place((RectTransform)specs, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, -10), new Vector2(252, 332));
        }

        Vector2 size = new Vector2(278, 103.7f);
        foreach (string name in new[] { "Play", "Unlock" }) Place((RectTransform)garage.Find(name), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 16), size);
        var price = garage.Find("Unlock/Image (1)");
        price.localScale = Vector3.one;
        Plate(price.GetComponent<Image>(), "hud_panel", 70);
        Place((RectTransform)price, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(214, 70));
        Cash(price.Find("Back"), 18);
        var cost = price.Find("PriceText").GetComponent<Text>();
        cost.transform.localScale = Vector3.one;
        cost.color = White;
        cost.alignment = TextAnchor.MiddleRight;
        Stretch(cost.rectTransform, 86, 10, 24, 8);

        Place((RectTransform)garage.Find("cashDialog/Panel"), Mid, Mid, new Vector2(0, -30), new Vector2(546, 341));
        Place((RectTransform)garage.Find("cashDialog/Panel/OK"), new Vector2(0.5f, 0), Mid, new Vector2(0, 62), new Vector2(180, 64));
    }

    private static void Shop(Transform shop)
    {
        shop.GetComponent<Image>().enabled = false; // the cards are enough
        ((RectTransform)shop).anchoredPosition = new Vector2(0, -52);
        string[] cards = { "Start Purchase Ad", "Start Purchase Char", "Start Purchase Lev", "Start Purchase All" };
        for (int i = 0; i < cards.Length; i++)
        {
            Transform card = shop.Find(cards[i]);
            Place((RectTransform)card, Mid, Mid, new Vector2(-459 + i * 306, 0), new Vector2(296, 410));
            var plate = card.Find("Image").GetComponent<Image>();
            plate.transform.localScale = Vector3.one;
            Plate(plate, "button_buy", 62);
            Place(plate.rectTransform, Mid, Mid, new Vector2(0, -148), new Vector2(240, 62));
            var price = card.Find("Text").GetComponent<Text>();
            Place(price.rectTransform, Mid, Mid, new Vector2(0, -148), new Vector2(200, 46));
            Flat(price, Dark);
        }
    }

    private static void Settings(Transform settings, Font font)
    {
        foreach (Text title in settings.GetComponentsInChildren<Text>(true))
        {
            if (title.text == "SETTINGS") title.color = White;
            else if (title.text == "DEVICE ID") title.color = Sun;
            else if (title.text == "+" || title.text == "-") // keys of the volume
            {
                title.font = font;
                title.color = White;
                Plate(title.transform.parent.GetComponent<Image>(), "box", 64);
                title.transform.localScale = Vector3.one;
                Stretch(title.rectTransform, 4, 4, 4, 4);
                title.alignment = TextAnchor.MiddleCenter;
                var key = (RectTransform)title.transform.parent;
                key.anchoredPosition = new Vector2(key.anchoredPosition.x, 0);
            }
        }
        var box = settings.Find("IsAdminToggle/Background").GetComponent<Image>();
        Plate(box, "box", 64);
        box.transform.Find("Checkmark").GetComponent<Image>().color = Sun;
        QualityRow(settings, font);
    }

    private static void Levels(Transform view, Font font)
    {
        const float step = 236, edge = 150;
        var frame = (RectTransform)view;
        frame.anchorMin = new Vector2(0, 0.5f);
        frame.anchorMax = new Vector2(1, 0.5f);
        frame.sizeDelta = new Vector2(0, 486);
        frame.anchoredPosition = new Vector2(0, -50);
        var content = (RectTransform)view.Find("Viewport/Content");
        float width = edge * 2 + step * (LevelPictures.Length - 1);
        Place(content, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(width, 440));

        var route = Child<RectTransform>(content, "Neon Route");
        Place(route, Mid, Mid, Vector2.zero, Vector2.zero);
        route.SetAsFirstSibling();
        Vector2 before = Vector2.zero;
        for (int i = 0; i < LevelPictures.Length; i++)
        {
            var level = (RectTransform)content.Find("Level (" + (i + 1) + ")");
            Vector2 here = new Vector2(edge + i * step - width / 2, i % 2 == 0 ? 104 : -104);
            Picture(level.GetComponent<Image>(), "level_" + LevelPictures[i]);
            Place(level, Mid, Mid, here, new Vector2(200, 222));
            var locked = (RectTransform)level.Find("Lock");
            locked.localScale = Vector3.one;
            Stretch(locked, 0, 0, 0, 0);
            Text number = Label(level, "Neon Number", font, (i + 1).ToString("00"), 38, White, TextAnchor.MiddleCenter);
            Place(number.rectTransform, new Vector2(0.5f, 0), Mid, new Vector2(0, 33), new Vector2(120, 44));

            if (i > 0) // the cards hide the ends of the line
            {
                Vector2 way = here - before;
                var line = Child<Image>(route, "Line " + i);
                line.sprite = null;
                line.color = Trace;
                Place(line.rectTransform, Mid, Mid, (here + before) / 2, new Vector2(way.magnitude, 5));
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            }
            before = here;
        }
    }

    /// <summary>Only the picture of the loading screen in the fight scene.</summary>
    public static void FightLoading()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "GamePlay.unity");
        Backdrop(All<UIJoystick>(scene).First().GetComponentInParent<Canvas>(true).rootCanvas.transform.Find("Loading/Bg"), "key_loading");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Splash()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Splash.unity");
        Transform panel = All<Canvas>(scene).Select(c => c.transform.Find("LoadingPanel")).First(t => t != null);
        Fit(panel.GetComponentInParent<Canvas>(true).transform);
        Dress(panel, 1.7f);
        Backdrop(panel, "key_loading");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------------------------------------ sprites

    /// <summary>Replaces the old sprites under the screen by their names.</summary>
    private static void Dress(Transform screen, float density)
    {
        foreach (Image image in screen.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null) continue;
            string old = image.sprite.name;
            RectTransform rect = image.rectTransform;

            if (Pictures.TryGetValue(old, out string picture)) Picture(image, picture);
            else if (old.StartsWith("544246")) Backdrop(image.transform, "bg_screen");
            else if (old == "map") Backdrop(image.transform, "bg_map");
            else if (old == "bar") // the strip under the upper buttons and, in the settings, the empty volume bar
            {
                if (image.name.StartsWith("header")) { Picture(image, "header_bar"); image.preserveAspect = false; }
                else Plate(image, "slider_bg", rect.rect.height);
            }
            else if (old == "UISprite" && image.color.a > 0.9f && image.color.b < 0.1f) Plate(image, "button_alt", rect.rect.height); // orange stubs
            else if (old == "Dark_Background") image.color = new Color(Ink.r, Ink.g, Ink.b, 0.25f);
            else if (old == "Checkmark") image.color = Sun;
            else if (Plates.TryGetValue(old, out string plate))
            {
                bool filled = image.type == Image.Type.Filled;
                float height = rect.sizeDelta.y > 1 ? rect.sizeDelta.y : rect.rect.height;
                if (old == "panel bg") { Plate(image, plate, 0); image.pixelsPerUnitMultiplier = density; }
                else if (old == "specs pannel") { Plate(image, plate, 0); image.pixelsPerUnitMultiplier = density; }
                else if (old == "textet bar" && image.transform.parent.name.StartsWith("Start Purchase")) Plate(image, "button_buy", height);
                else Plate(image, plate, height < 1 ? 14 : height);
                if (filled) image.type = Image.Type.Filled;
            }
        }
    }

    private static void Picture(Image image, string sprite)
    {
        image.sprite = NeonUiSprites.Get(sprite);
        if (image.sprite == null) Debug.LogError("No sprite " + sprite);
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;
        Clean(image);
    }

    /// <summary>A stretched plate; its corners are scaled as if the sprite was drawn with the given height.</summary>
    private static void Plate(Image image, string sprite, float height)
    {
        image.sprite = NeonUiSprites.Get(sprite);
        if (image.sprite == null) { Debug.LogError("No sprite " + sprite); return; }
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.pixelsPerUnitMultiplier = height > 0 ? image.sprite.rect.height / height : 1f;
        image.color = Color.white;
        Clean(image);
    }

    /// <summary>Added pictures do not catch touches meant for the controls.</summary>
    private static void Clean(Image image)
    {
        if (image.GetComponent<Selectable>() == null && image.name.StartsWith("Neon")) image.raycastTarget = false;
    }

    /// <summary>
    /// A picture behind the whole screen: cropped, not squeezed, on screens of other proportions. The name of the game stands in the
    /// top right corner of the key art, so that picture is cropped from the bottom and mostly from the left.
    /// </summary>
    /// <param name="top">height left free above the picture, for the plates in the upper corners</param>
    private static void Backdrop(Transform screen, string sprite, float top = 0)
    {
        var old = screen.GetComponent<Image>();
        old.sprite = null;
        old.color = Ink;
        Transform parent = screen;
        if (top > 0)
        {
            var frame = Child<RectTransform>(screen, "Neon Frame");
            Stretch(frame, 0, 0, 0, top);
            frame.SetAsFirstSibling();
            parent = frame;
        }
        var image = Child<Image>(parent, "Neon Backdrop");
        Picture(image, sprite);
        image.preserveAspect = false;
        image.transform.SetAsFirstSibling();
        Place(image.rectTransform, Mid, sprite == "key_loading" ? new Vector2(0.75f, 1) : Mid, Vector2.zero, new Vector2(2048, 1024));
        var fitter = image.GetComponent<AspectRatioFitter>();
        if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }

    // ------------------------------------------------------------------------------------------------ parts

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;

    private static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            t = go.transform;
            t.SetParent(parent, false);
        }
        var c = t.GetComponent<T>();
        if (c == null) c = t.gameObject.AddComponent<T>();
        if (c is Graphic graphic) graphic.raycastTarget = false;
        return c;
    }

    private static Text Label(Transform parent, string name, Font font, string text, int size, Color color, TextAnchor anchor)
    {
        var label = Child<Text>(parent, name);
        label.font = font;
        label.text = text;
        Style(label, size, color, anchor);
        Stretch(label.rectTransform, 0, 0, 0, 0);
        var outline = label.GetComponent<Outline>();
        if (outline == null) outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.85f);
        outline.effectDistance = new Vector2(2, -2);
        return label;
    }

    private static void Style(Text text, int size, Color color, TextAnchor anchor)
    {
        text.transform.localScale = Vector3.one;
        text.resizeTextForBestFit = false;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0); // parts of the old menu were turned a little in depth
        rect.localRotation = Quaternion.identity;
    }

    private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Fill(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    /// <summary>Parts that belong to nested prefabs keep a change only when it is recorded as an override.</summary>
    private static void Persist(Transform canvas)
    {
        foreach (Component part in canvas.GetComponentsInChildren<Component>(true))
            if (part != null && PrefabUtility.IsPartOfPrefabInstance(part)) PrefabUtility.RecordPrefabInstancePropertyModifications(part);
    }

    private static IEnumerable<T> All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));
}
