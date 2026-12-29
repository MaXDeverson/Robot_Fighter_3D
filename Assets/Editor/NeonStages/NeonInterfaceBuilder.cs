using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dresses the interface of the scenes in the neon style: replaces the sprites, lays the fight HUD out anew and adds its new parts.
/// Can be run again: what it has added is named "Neon …" and is reused. Buttons keep their components and events.
/// </summary>
public static class NeonInterfaceBuilder
{
    private const string Scenes = "Assets/_Scenes/";
    private static readonly Vector2 TopLeft = new Vector2(0, 1), Mid = new Vector2(0.5f, 0.5f);

    // pictures of the levels in the menu, in the order of NeonStageBuilder
    private static readonly string[] LevelPictures =
    {
        "alley", "bay", "metro", "alley", "bay", "metro2", "dusk", "baynight", "alley", "metro",
        "baynight", "dusk", "bay", "metro2", "alley", "baynight", "metro", "dusk", "bay", "alley",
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
        Gameplay(); Menu(); Splash();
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
        Picture(frame, "hud_portrait");
        Place(frame.rectTransform, TopLeft, TopLeft, new Vector2(-20, 20), new Vector2(214, 214));
        frame.transform.SetAsFirstSibling();
        Place(old.playerPortrait.rectTransform, TopLeft, TopLeft, new Vector2(-5, 5), new Vector2(184, 184));
        old.playerPortrait.preserveAspect = true;

        Image tag = Child<Image>(bar, "Neon Tag");
        Plate(tag, "hud_tag", 44);
        Place(tag.rectTransform, TopLeft, TopLeft, new Vector2(-22, -146), new Vector2(112, 46));
        Label(tag.transform, "Neon Label", font, "1P", 36, Color.white, TextAnchor.MiddleCenter);

        Style(old.nameField, 42, Color.white, TextAnchor.MiddleLeft);
        Place(old.nameField.rectTransform, TopLeft, TopLeft, new Vector2(218, 16), new Vector2(330, 48));
        var cash = bar.Find("Text_PlayerCash").GetComponent<Text>();
        Style(cash, 42, new Color(1f, 0.86f, 0.3f), TextAnchor.MiddleRight);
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
        Text health = Label(slider.transform, "Neon Health", font, "100 / 100", 38, Color.white, TextAnchor.MiddleCenter);

        // progress of the level
        Image panel = Child<Image>(bar, "Neon Progress");
        Plate(panel, "hud_panel", 88);
        Place(panel.rectTransform, TopLeft, TopLeft, new Vector2(178, -96), new Vector2(424, 88));
        Text percent = Label(panel.transform, "Neon Percent", font, "0%", 48, Color.white, TextAnchor.MiddleLeft);
        Stretch(percent.rectTransform, 58, 0, 200, 0);
        var waves = new Image[4];
        for (int i = 0; i < waves.Length; i++)
        {
            waves[i] = Child<Image>(panel.transform, "Neon Wave " + (i + 1));
            Picture(waves[i], "hud_pip_off");
            Place(waves[i].rectTransform, new Vector2(0, 0.5f), Mid, new Vector2(196 + i * 52, 0), new Vector2(60, 60));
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
            fill.color = name == "Lag" ? Color.white : new Color(1f, 0.85f, 0.12f);
        }
        Text title = Label(bar, "Name", font, "ENEMY", 24, Color.white, TextAnchor.LowerCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 1), new Vector2(260, 30));
        bar.gameObject.SetActive(false);

        var bars = root.GetComponent<EnemyHealthBars>();
        if (bars == null) bars = root.gameObject.AddComponent<EnemyHealthBars>();
        var so = new SerializedObject(bars);
        so.FindProperty("_template").objectReferenceValue = bar;
        so.FindProperty("_heightOverHead").floatValue = 0f;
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

    private static void Panels(Transform canvas)
    {
        // OBJECTIVE, CHOOSE WEAPON, GAME PAUSED: the title sits on the upper edge of the panel
        Title(canvas.Find("LevelObjective/Bg/Panel/Image"), 560, 0);
        Transform weapons = canvas.Find("Level Weapon Choise/Bg/Panel");
        Title(weapons.Find("Header"), 640, 10);
        weapons.Find("Header").GetComponentInChildren<Text>(true).text = "CHOOSE WEAPON!";
        foreach (Transform choice in weapons)
        {
            if (!choice.name.StartsWith("Choice")) continue;
            Plate(choice.GetComponent<Image>(), "card", 200);
            choice.Find("Image Back").GetComponent<Image>().enabled = false;
            var weapon = choice.Find("Text").GetComponent<Text>();
            weapon.color = Color.white;
            weapon.rectTransform.anchoredPosition = new Vector2(0, -106);
        }
        Plate(weapons.Find("OK").GetComponent<Image>(), "button_alt", 90);

        Transform paused = canvas.Find("LevelPauseScrn/Bg/Panel");
        var plate = Child<Image>(paused, "Neon Header");
        Plate(plate, "header", 100);
        Place(plate.rectTransform, new Vector2(0.5f, 1), Mid, Vector2.zero, new Vector2(600, 100));
        plate.transform.SetAsFirstSibling();
        Place((RectTransform)paused.Find("Image"), new Vector2(0.5f, 1), Mid, new Vector2(0, -2), new Vector2(420, 74));

        Place((RectTransform)canvas.Find("LevelFailScrn/Bg/Panel/Image"), new Vector2(0.5f, 1), Mid, new Vector2(0, -20), new Vector2(810, 180));
        Place((RectTransform)canvas.Find("LevelCompleteScrn/Bg/Panel/Image"), new Vector2(0.5f, 1), Mid, new Vector2(0, -12), new Vector2(935, 170));
        Plate(canvas.Find("LevelCompleteScrn/Bg/Panel/2x Money").GetComponent<Image>(), "button_buy", 121);
        canvas.Find("LevelCompleteScrn/Bg/Panel/2x Money/2X").GetComponent<Text>().color = Color.white;
        canvas.Find("LevelCompleteScrn/Bg/Panel/Score").GetComponent<Text>().color = new Color(1f, 0.86f, 0.3f);
        paused.Find("Image").GetComponent<Text>().color = Color.white;
        Backdrop(canvas.Find("Loading/Bg"), "key_menu");
    }

    private static void Title(Transform header, float width, float y)
    {
        header.localScale = Vector3.one;
        Plate(header.GetComponent<Image>(), "header", 96);
        Place((RectTransform)header, new Vector2(0.5f, 1), Mid, new Vector2(0, y), new Vector2(width, 96));
        var text = header.GetComponentInChildren<Text>(true);
        text.color = Color.white;
        Stretch(text.rectTransform, 70, 14, 70, 12);
    }

    // ------------------------------------------------------------------------------------------------ menu

    public static void Menu()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Menu.unity");
        Transform canvas = All<EnableRespectivePanel>(scene).First().transform;
        foreach (Transform screen in canvas) Dress(screen, 1.7f);

        foreach (string name in new[] { "MainMenu", "LoadingPanel" }) Backdrop(canvas.Find(name), "key_menu");
        Backdrop(canvas.Find("MissionsPanel"), "bg_map");
        Backdrop(canvas.Find("SelectionPanel"), "bg_garage");

        // coins: the plate with a gold number
        var coins = canvas.Find("Coins/CoinsText").GetComponent<Text>();
        coins.color = new Color(1f, 0.86f, 0.3f);
        canvas.Find("Coins/Back").GetComponent<Image>().enabled = false;

        // garage
        Transform list = canvas.Find("SelectionPanel/panle");
        var faces = new Dictionary<string, string> { { "CHAR1", "face_1" }, { "CHAR1 (1)", "face_2" }, { "CHAR1 (2)", "face_3" }, { "CHAR1 (3)", "face_4" } };
        foreach (var face in faces)
        {
            Transform button = list.Find(face.Key);
            Picture(button.GetComponent<Image>(), face.Value);
            Transform frame = button.GetChild(0);
            Picture(frame.GetComponent<Image>(), "frame_select");
            Place((RectTransform)frame, Mid, Mid, Vector2.zero, new Vector2(158, 158));
        }
        Transform price = canvas.Find("SelectionPanel/Unlock/Image (1)");
        price.Find("Back").GetComponent<Image>().enabled = false;

        Levels(canvas.Find("MissionsPanel/Scroll View/Viewport/Content"), coins.font);
        list.Find("Text").GetComponent<Text>().color = Color.white;
        foreach (Text title in canvas.Find("MainMenu/Settings").GetComponentsInChildren<Text>(true))
            if (title.text == "SETTINGS") title.color = Color.white;

        // the fighters of the garage wear what they wear in the fight
        foreach (GameObject fighter in canvas.GetComponentInChildren<Garrage>(true).characters) NeonCharacterSetup.CopyGear(fighter);
        foreach (Text cost in canvas.Find("InAppOffer/Panel").GetComponentsInChildren<Text>(true)) cost.color = Color.white;
        price.GetComponentInChildren<Text>(true).color = new Color(1f, 0.86f, 0.3f);
        Persist(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void Levels(Transform content, Font font)
    {
        var route = Child<RectTransform>(content, "Neon Route");
        Place(route, Mid, Mid, Vector2.zero, Vector2.zero);
        route.SetAsFirstSibling();
        Vector2 before = Vector2.zero;
        for (int i = 0; i < LevelPictures.Length; i++)
        {
            var level = (RectTransform)content.Find("Level (" + (i + 1) + ")");
            Picture(level.GetComponent<Image>(), "level_" + LevelPictures[i]);
            var locked = (RectTransform)level.Find("Lock");
            locked.localScale = Vector3.one;
            Stretch(locked, 0, 0, 0, 0);
            Text number = Label(level, "Neon Number", font, (i + 1).ToString(), 34, Color.white, TextAnchor.MiddleCenter);
            Place(number.rectTransform, new Vector2(0.5f, 0), Mid, new Vector2(0, 28), new Vector2(80, 40));

            Vector2 here = level.anchoredPosition + new Vector2(0, 11); // the middle of the round picture
            if (i > 0)
            {
                Vector2 way = here - before;
                var line = Child<Image>(route, "Line " + i);
                line.sprite = null;
                line.color = new Color(0.25f, 0.89f, 1f, 0.55f);
                line.raycastTarget = false;
                Place(line.rectTransform, Mid, Mid, (here + before) / 2, new Vector2(Mathf.Max(10, way.magnitude - 176), 5));
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            }
            before = here;
        }
    }

    public static void Splash()
    {
        Scene scene = EditorSceneManager.OpenScene(Scenes + "Splash.unity");
        Transform panel = All<Canvas>(scene).Select(c => c.transform.Find("LoadingPanel")).First(t => t != null);
        Dress(panel, 1.7f);
        Backdrop(panel, "key_menu");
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
            else if (old == "Dark_Background") image.color = new Color(0.04f, 0.01f, 0.1f, 0.25f);
            else if (old == "Checkmark") image.color = new Color(1f, 0.27f, 0.85f);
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

    /// <summary>A picture 2:1 behind the whole screen: cropped, not squeezed, on screens of other proportions.</summary>
    private static void Backdrop(Transform screen, string sprite)
    {
        var old = screen.GetComponent<Image>();
        old.sprite = null;
        old.color = new Color(0.03f, 0.015f, 0.08f, 1f);
        var image = Child<Image>(screen, "Neon Backdrop");
        Picture(image, sprite);
        image.preserveAspect = false;
        image.transform.SetAsFirstSibling();
        Place(image.rectTransform, Mid, Mid, Vector2.zero, new Vector2(2048, 1024));
        var fitter = image.GetComponent<AspectRatioFitter>();
        if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = 2f;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }

    // ------------------------------------------------------------------------------------------------ parts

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
        outline.effectColor = new Color(0.03f, 0.01f, 0.1f, 0.9f);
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
