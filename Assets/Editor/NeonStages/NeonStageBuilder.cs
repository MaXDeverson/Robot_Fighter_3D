using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the neon levels ("_Prefabs/Neon Levels"). Every level takes the gameplay parts (colliders, doors, hatch) of the old
/// environment prefab and gets a new painted stage around them. The old prefabs are only read, never changed.
/// The pictures come from the studio (Assets/Editor/Studio): "Paint the arenas" renders them, "Rebuild all levels" puts them up.
/// </summary>
public static class NeonStageBuilder
{
    private const string Tex = "Assets/Art/Textures/Neon/Stages/";
    private const string Refl = "Assets/Art/Textures/Neon/Reflections/";
    private const string Lamps = "Assets/Editor/Studio/Lamps/";      // light of the lamps on the ground before every wall
    private const string Mat = "Assets/Art/Materials/Neon/";
    private const string Out = "Assets/_Prefabs/Neon Levels/";
    private const string OldEnv = "Assets/_Prefabs/Parts Enviroment/Env Lv_";
    private const string OldParking = "Assets/_Prefabs/Environments/levels enviroment/parking enviroment.prefab";

    private enum Theme { Town, Harbor, HarborNight, Roofs, Club, Metro }

    private struct Level
    {
        public string Source; public Theme Theme; public string Panels; public float EndX;
        public Level(string source, Theme theme, string panels, float endX) { Source = source; Theme = theme; Panels = panels; EndX = endX; }
    }

    // Walls of the themes; "Panels" of a level names them by number.
    private static string[] Walls(Theme t)
    {
        switch (t)
        {
            case Theme.Harbor: case Theme.HarborNight: return new[] { "harbor_cargo", "harbor_quay", "harbor_stack" };
            case Theme.Roofs: return new[] { "roof_hut", "roof_tank", "roof_garden" };
            case Theme.Club: return new[] { "club_fence", "club_wall", "club_gate" };
            case Theme.Metro: return new[] { "metro_train", "metro_wall" };
            default: return new[] { "town_market", "town_wall", "town_ramen", "town_street" };
        }
    }

    // Order = level index in Manager.environments. EndX: how far the wall has to reach (last area restrictor minus the view).
    private static readonly Level[] Levels =
    {
        new Level(OldEnv + "1.prefab", Theme.Town, "312431", -34),
        new Level(OldEnv + "2.prefab", Theme.Harbor, "3123213", -41),
        new Level(OldEnv + "3.prefab", Theme.Club, "3121321", -41),
        new Level(OldEnv + "4.prefab", Theme.Town, "4231432", -50),
        new Level(OldEnv + "5.prefab", Theme.Harbor, "2312132", -36),
        new Level(OldEnv + "6.prefab", Theme.Metro, "212112", -28),
        new Level(OldEnv + "7.prefab", Theme.Roofs, "312132", -29),
        new Level(OldEnv + "8.prefab", Theme.HarborNight, "1231321", -36),
        new Level(OldEnv + "5.prefab", Theme.Town, "1423142", -36),
        new Level(OldEnv + "6.prefab", Theme.Club, "231321", -28),
        new Level(OldEnv + "7.prefab", Theme.HarborNight, "213212", -29),
        new Level(OldEnv + "8.prefab", Theme.Roofs, "2132312", -36),
        new Level(OldParking, Theme.Harbor, "1321231", -50),
        new Level(OldParking, Theme.Metro, "121221", -32),
        new Level(OldParking, Theme.Town, "2413241", -42),
        new Level(OldParking, Theme.HarborNight, "3213123", -54),
        new Level(OldParking, Theme.Club, "1321312", -60),
        new Level(OldParking, Theme.Roofs, "1231321", -60),
        new Level(OldParking, Theme.Harbor, "2312313", -70),
        new Level(OldParking, Theme.Town, "3142314", -70),
    };

    public const float FloorY = -0.14f;
    private const float StartX = 24f;
    private const float PanelWidth = 10f, PanelHeight = 5f;          // = Studio.Arenas.Wide, High
    private const float WallZ = -7.4f, FarZ = -12f, FrontZ = 4.8f;
    private const float FarTile = 26f, EyeY = 1.65f, StudioEyeY = 1.79f;

    private static Mesh _quad;
    private static readonly Dictionary<string, Color[]> Small = new Dictionary<string, Color[]>();
    private const int SmallW = 512, SmallH = 256;

    [MenuItem("Tools/Neon Stages/Paint the arenas (takes some minutes)")]
    public static void Paint()
    {
        string[] sets = Studio.Arenas.All.Keys.ToArray();
        try { for (int i = 0; i < sets.Length; i++) { EditorUtility.DisplayProgressBar("Arenas", sets[i], i / (float)sets.Length); Studio.Arenas.Render(sets[i], Tex, "0", "64"); } }
        finally { EditorUtility.ClearProgressBar(); }
        Directory.CreateDirectory(Lamps);
        Studio.Arenas.Light("all", Lamps, "96"); Studio.Skies.Render("all", Tex, "2048"); Studio.Grounds.Render("all", Tex, "1024");
        AssetDatabase.Refresh();
        ImportTextures();
    }

    [MenuItem("Tools/Neon Stages/Rebuild all levels")]
    public static void RebuildAll()
    {
        ImportTextures();
        Rebuild(0, Levels.Length - 1);
    }

    public static void Rebuild(int from, int to)
    {
        Small.Clear();
        for (int i = from; i <= to; i++) Build(i);
        AssetDatabase.SaveAssets();
    }
    public static void Rebuild(string from, string to) => Rebuild(int.Parse(from), int.Parse(to));

    [MenuItem("Tools/Neon Stages/Assign levels to the open GamePlay scene")]
    public static void AssignToScene()
    {
        Manager manager = UnityEngine.Object.FindFirstObjectByType<Manager>(FindObjectsInactive.Include);
        if (manager == null) { Debug.LogError("Open the GamePlay scene first."); return; }
        Undo.RecordObject(manager, "Neon levels");
        Material sky = SkyMaterial();
        for (int i = 0; i < Levels.Length; i++)
        {
            manager.environments[i] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(i));
            manager.skyboxArr[i] = sky;
        }
        EditorUtility.SetDirty(manager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
    }

    public static string PrefabPath(int i) => $"{Out}Level {i + 1:00} {Levels[i].Theme}.prefab";

    public static void Build(int i)
    {
        Level level = Levels[i];
        GameObject root = PrefabUtility.LoadPrefabContents(level.Source);
        try
        {
            Transform t = root.transform;
            foreach (Transform child in t.GetComponentsInChildren<Transform>(true))
                if (child != null && child != t && PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            KeepGameplayParts(t, level.Source == OldParking);
            string path = PrefabPath(i), old = Directory.GetFiles(Out, $"Level {i + 1:00} *.prefab").FirstOrDefault(); // another theme: the prefab keeps its identity
            if (old != null && Path.GetFileName(old) != Path.GetFileName(path)) AssetDatabase.MoveAsset(Out + Path.GetFileName(old), path);
            root.name = Path.GetFileNameWithoutExtension(path);

            bool deep = i == 2;          // the third level can be walked far to the back
            bool twoFloors = i == 3;     // the fourth one drops through a hatch into the station below
            Transform stage = Group(t, "Stage");
            StageLook look = root.AddComponent<StageLook>();
            ApplyMood(level.Theme, look, t);
            look.Rain = level.Theme == Theme.HarborNight || i == 8 || i == 19; // open sky at night
            BuildStage(stage, i, level, 0f, StartX, level.EndX, deep ? -13.6f : WallZ, twoFloors ? new Vector2(-30f, -37.9f) : (Vector2?)null, "");
            if (twoFloors)
            {
                Transform lower = Group(t, "Stage lower");
                BuildStage(lower, i, new Level(level.Source, Theme.Metro, "12", -74), -8.86f, -26f, -74f, WallZ, null, " lower");
            }
            DressDoors(t, level.Theme);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Hangs the painted gate on the moving part of the doors at both ends of the levels that are already built.</summary>
    public static void RedressDoors()
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath(i));
            try { if (DressDoors(root.transform, Levels[i].Theme) > 0) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(i)); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    private static int DressDoors(Transform root, Theme theme)
    {
        const string name = "Neon Gate";
        foreach (Transform old in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray()) UnityEngine.Object.DestroyImmediate(old.gameObject);
        int count = 0;
        foreach (MeshRenderer leaf in root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Cube" && r.transform.parent.name == "DOOR").ToArray())
        {
            Bounds b = leaf.bounds;
            if (b.size.x > 1f) continue; // the hatch in the floor
            bool finish = leaf.GetComponentInParent<Openable>(true) != null; // seen from the right, the entrance from the left
            GameObject q = Quad(root, name, new Vector3(finish ? b.max.x + 0.03f : b.min.x - 0.03f, b.center.y, b.center.z), new Vector2(b.size.z, b.size.y), Backdrop("gate", theme.ToString(), WallTint(theme), false));
            q.transform.rotation = Quaternion.Euler(0, finish ? -90 : 90, 0);
            q.transform.SetParent(leaf.transform, true);
            count++;
        }
        return count;
    }

    // ---------------------------------------------------------------- gameplay parts

    private static void KeepGameplayParts(Transform root, bool parking)
    {
        // the parking prefab is placed with an offset; keep world positions and move the root to zero
        foreach (Transform child in root.Cast<Transform>().ToArray())
        {
            string n = child.name;
            bool keep = child.GetComponent<Openable>() != null || n.StartsWith("LevelColliders") || n == "DOOR" || n == "City Gameplay Road" || n == "Location_2";
            if (!keep) { UnityEngine.Object.DestroyImmediate(child.gameObject); continue; }
            if (n == "City Gameplay Road") Remove(child, c => c.GetComponent<Collider>() == null);
            if (n == "Location_2") Remove(child, c => !c.name.StartsWith("LevelColliders"));
        }
        LightMode mode = root.GetComponent<LightMode>();
        if (mode != null) UnityEngine.Object.DestroyImmediate(mode);

        Material frame = Lit("Door Frame", new Color(0.10f, 0.08f, 0.17f)), panel = Lit("Door Panel", new Color(0.17f, 0.14f, 0.28f));
        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++) mats[k] = mats[k] != null && mats[k].name == "Black" ? frame : panel;
            r.sharedMaterials = mats;
        }
        foreach (ParticleSystem p in root.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
    }

    private static void Remove(Transform parent, Func<Transform, bool> which)
    {
        foreach (Transform c in parent.Cast<Transform>().Where(which).ToArray()) UnityEngine.Object.DestroyImmediate(c.gameObject);
    }

    // ---------------------------------------------------------------- stage

    private static bool Open(Theme t) => t != Theme.Club && t != Theme.Metro; // the sky can be seen

    private static void BuildStage(Transform stage, int index, Level level, float baseY, float startX, float endX, float wallZ, Vector2? gap, string suffix)
    {
        Theme theme = level.Theme;
        const float w = PanelWidth, h = PanelHeight;
        float y0 = baseY + FloorY;
        int count = Mathf.CeilToInt((startX - endX) / w);
        string[] pictures = Walls(theme);
        Color tint = WallTint(theme);

        Transform walls = Group(stage, "Walls");
        var strip = new List<(string tex, float x0, float x1, float y0, float y1, Color tint)>();
        if (Open(theme)) foreach (Far f in FarLayers(theme)) for (float x = startX; x > endX; x -= FarTile * f.Scale) strip.Add((f.Picture, x, x - FarTile * f.Scale, f.Bottom - FloorY, f.Bottom - FloorY + f.Height * f.Scale, f.Tint));
        var panels = new List<(string tex, float x)>();
        for (int k = 0; k < count; k++)
        {
            string tex = pictures[level.Panels[k % level.Panels.Length] - '1'];
            float x = startX - (k + 0.5f) * w;
            Quad(walls, tex, new Vector3(x, y0 + h * 0.5f, wallZ), new Vector2(w, h), Backdrop(tex, theme.ToString(), tint, Open(theme)));
            strip.Add((tex, x + w * 0.5f, x - w * 0.5f, 0f, h, tint));
            panels.Add((tex, x));
        }

        // ground
        string name = $"{index + 1:00}{suffix}";
        Material ground = Floor($"Floor {name}", theme, BakeStrip($"strip {name}", strip, startX, endX, h), BakeLamps($"lamps {name}", panels, startX, endX, wallZ, tint), new Vector4(startX, endX, y0, y0 + h), wallZ);
        Transform floor = Group(stage, "Ground");
        if (gap.HasValue) { Ground(floor, ground, startX, gap.Value.x, wallZ, y0); Ground(floor, ground, gap.Value.y, endX, wallZ, y0); }
        else Ground(floor, ground, startX, endX, wallZ, y0);

        if (Open(theme)) BuildFar(stage, theme, wallZ);
        if (theme == Theme.Club) for (float x = startX - 21f; x > endX + 6f; x -= 21f) Ring(floor, x, y0 + 0.012f, -1.5f);
    }

    /// <summary>Something far away. Bottom = world height of its lower edge at the resting camera.</summary>
    private struct Far { public string Name, Picture; public float Scale, Height, Bottom; public Color Tint; public bool Clear; }

    private static Far[] FarLayers(Theme t)
    {
        Color dim = t == Theme.HarborNight ? new Color(0.46f, 0.44f, 0.92f) : Color.white;
        // pictures of the studio were taken from the height of the camera: their horizon has to stay at its eye
        Far Land(string picture, float scale, float height) => new Far { Name = "Land", Picture = picture, Scale = scale, Height = height, Bottom = EyeY - StudioEyeY * scale, Tint = dim, Clear = true };
        Far Sky(string picture, float bottom) => new Far { Name = "Sky", Picture = picture, Scale = 1, Height = 6.5f, Bottom = bottom, Tint = Color.white };
        switch (t)
        {
            case Theme.Harbor: return new[] { Sky("sky_harbor", 1.25f), Land("far_harbor", 0.85f, 6.5f) };
            case Theme.HarborNight: return new[] { Sky("sky_night", 1.25f), Land("far_harbor", 0.85f, 6.5f) };
            case Theme.Roofs: return new[] { Sky("sky_old", 1.0f), Land("far_ciudad", 0.80f, 6.5f) };
            default: return new[] { Sky("sky_town", 1.0f), Land("far_town", 0.62f, 6.4f) };
        }
    }

    private static void BuildFar(Transform stage, Theme theme, float wallZ)
    {
        Transform layer = Group(stage, "Far city");
        layer.gameObject.AddComponent<BackdropParallax>().Setup(0.88f, 0.6f, EyeY);
        int k = 0;
        foreach (Far f in FarLayers(theme))
        {
            float wide = FarTile * f.Scale; int tiles = Mathf.CeilToInt(46f / wide);
            Quad(layer, f.Name, new Vector3(0, f.Bottom + f.Height * f.Scale * 0.5f, Mathf.Min(FarZ, wallZ - 2f) - 1f + 0.5f * k++), new Vector2(wide * tiles, f.Height * f.Scale), Backdrop(f.Picture, theme.ToString(), f.Tint, f.Clear, tiles));
        }
    }

    /// <summary>Chalk circle on the floor of the fight club.</summary>
    private static void Ring(Transform parent, float x, float y, float z)
    {
        Material m = Backdrop("floor_ring", "Club", new Color(0.92f, 0.86f, 0.95f), true);
        m.renderQueue = 1985; // on the ground, under everything else
        GameObject q = Quad(parent, "Ring", new Vector3(x, y, z), new Vector2(6.4f, 6.4f), m);
        q.transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    private static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        return go.transform;
    }

    private static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        if (_quad == null) _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, 180, 0); // faces the camera, picture is not mirrored
        go.transform.localScale = new Vector3(Mathf.Abs(size.x), size.y, 1);
        if (size.x < 0) { go.transform.rotation = Quaternion.identity; go.transform.localScale = new Vector3(-size.x, size.y, -1); }
        go.GetComponent<MeshFilter>().sharedMesh = _quad;
        Render(go.GetComponent<MeshRenderer>(), mat);
        return go;
    }

    private static void Ground(Transform parent, Material mat, float x0, float x1, float wallZ, float y)
    {
        GameObject go = Quad(parent, "Ground", Vector3.zero, Vector2.one, mat);
        const float front = FrontZ;
        go.transform.rotation = Quaternion.Euler(90, 0, 0);
        go.transform.position = new Vector3((x0 + x1) * 0.5f, y, (front + wallZ) * 0.5f);
        go.transform.localScale = new Vector3(Mathf.Abs(x0 - x1), front - wallZ, 1);
    }

    private static void Render(MeshRenderer r, Material mat)
    {
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    // ---------------------------------------------------------------- moods

    private static Color WallTint(Theme t) => t == Theme.HarborNight ? new Color(0.60f, 0.62f, 1.06f) : Color.white;

    // right = black: no pink rim on the fighters (they looked as if they glowed)
    private static void ApplyMood(Theme theme, StageLook look, Transform root)
    {
        Color key, sky, mid, low, left, right; float power;
        switch (theme)
        {
            case Theme.Harbor: // sun at the horizon, purple dusk
                key = new Color(1f, 0.84f, 0.76f); power = 1.14f;
                sky = new Color(0.38f, 0.27f, 0.46f); mid = new Color(0.34f, 0.21f, 0.36f); low = new Color(0.22f, 0.11f, 0.24f);
                left = new Color(1.25f, 0.66f, 0.34f); right = new Color(0.62f, 0.42f, 1.15f); break;
            case Theme.HarborNight:
                key = new Color(0.86f, 0.90f, 1f); power = 1.02f;
                sky = new Color(0.24f, 0.26f, 0.50f); mid = new Color(0.20f, 0.18f, 0.40f); low = new Color(0.16f, 0.09f, 0.26f);
                left = new Color(1.15f, 0.70f, 0.38f); right = new Color(0.32f, 0.62f, 1.25f); break;
            case Theme.Roofs:
                key = new Color(1f, 0.84f, 0.68f); power = 1.18f;
                sky = new Color(0.42f, 0.27f, 0.38f); mid = new Color(0.38f, 0.22f, 0.30f); low = new Color(0.26f, 0.12f, 0.18f);
                left = new Color(1.35f, 0.74f, 0.34f); right = Color.black; break;
            case Theme.Club: // hanging lamps above, purple tubes behind
                key = new Color(1f, 0.90f, 0.82f); power = 1.10f;
                sky = new Color(0.30f, 0.21f, 0.42f); mid = new Color(0.27f, 0.16f, 0.40f); low = new Color(0.20f, 0.08f, 0.28f);
                left = new Color(0.72f, 0.30f, 1.35f); right = Color.black; break;
            case Theme.Metro:
                key = new Color(0.84f, 0.95f, 1f); power = 1.08f;
                sky = new Color(0.24f, 0.34f, 0.44f); mid = new Color(0.20f, 0.23f, 0.38f); low = new Color(0.18f, 0.10f, 0.26f);
                left = new Color(0.24f, 1.0f, 1.15f); right = Color.black; break;
            default:
                key = new Color(0.98f, 0.90f, 0.98f); power = 1.10f;
                sky = new Color(0.31f, 0.24f, 0.46f); mid = new Color(0.27f, 0.18f, 0.37f); low = new Color(0.19f, 0.09f, 0.25f);
                left = new Color(0.28f, 0.80f, 1.20f); right = Color.black; break;
        }
        look.Setup(sky, mid, low, left, right);
        var go = new GameObject("Key Light", typeof(Light));
        go.transform.SetParent(root, false);
        go.transform.rotation = Quaternion.Euler(50, 215, 0); // from the upper left, in front of the fighters
        Light light = go.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = key;
        light.intensity = power;
        light.shadows = LightShadows.None;
    }

    // ---------------------------------------------------------------- materials

    private static Material Load(string name, string shader)
    {
        string path = Mat + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader s = Shader.Find(shader);
        if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != s) m.shader = s;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material Backdrop(string tex, string mood, Color tint, bool transparent, float tileX = 1)
    {
        Material m = Load($"{tex} {mood}", "Neon/Backdrop");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + tex + ".png"));
        m.SetTextureScale("_BaseMap", new Vector2(tileX, 1));
        m.SetTextureOffset("_BaseMap", new Vector2(tileX > 1 ? 0.5f : 0, 0));
        tint.a = 1;
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_DstBlend", transparent ? 10 : 0);
        m.SetFloat("_ZWrite", transparent ? 0 : 1);
        m.renderQueue = transparent ? 2900 : 2010; // painted cut-outs go below blob shadows and effects
        m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
        return m;
    }

    private static Material Floor(string name, Theme theme, string strip, string lamps, Vector4 rect, float wallZ)
    {
        string kind; Color paint; Vector4 line = new Vector4(1.6f, 0.06f, 5.2f, 0.55f); Color mark = Color.clear; Vector2 reflect;
        switch (theme)
        {
            case Theme.Harbor: kind = "concrete"; paint = new Color(0.25f, 0.18f, 0.27f); reflect = new Vector2(0.66f, 0.95f); mark = new Color(1f, 0.66f, 0.12f, 0.9f); line = new Vector4(1.9f, 0.07f, 9f, 0.72f); break;
            case Theme.HarborNight: kind = "concrete"; paint = new Color(0.20f, 0.19f, 0.35f); reflect = new Vector2(1.0f, 1.3f); mark = new Color(1f, 0.66f, 0.12f, 0.9f); line = new Vector4(1.9f, 0.07f, 9f, 0.72f); break;
            case Theme.Roofs: kind = "roof"; paint = new Color(0.42f, 0.27f, 0.28f); reflect = new Vector2(0.80f, 1.2f); break;
            case Theme.Club: kind = "concrete"; paint = new Color(0.24f, 0.18f, 0.32f); reflect = new Vector2(1.0f, 1.25f); break;
            case Theme.Metro: kind = "station"; paint = new Color(0.34f, 0.35f, 0.46f); reflect = new Vector2(0.62f, 0.85f); break;
            default: kind = "street"; paint = new Color(0.30f, 0.25f, 0.40f); reflect = new Vector2(1.0f, 1.25f); mark = new Color(0.95f, 0.92f, 1f, 0.9f); break;
        }
        Material m = Load(name, "Neon/Wet Floor");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "floor_" + kind + ".png"));
        m.SetTexture("_WetMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "floor_" + kind + "_n.png"));
        m.SetTexture("_ReflectionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(strip));
        m.SetTexture("_LightMap", AssetDatabase.LoadAssetAtPath<Texture2D>(lamps));
        m.SetVector("_StripRect", rect);
        m.SetVector("_LightRect", new Vector4(rect.x, rect.y, wallZ, wallZ + LampDeep));
        m.SetFloat("_WallZ", wallZ);
        m.SetFloat("_Tile", 6.4f);
        m.SetColor("_BaseColor", paint);
        m.SetVector("_Reflect", new Vector4(reflect.x, reflect.y, 1.55f));
        m.SetFloat("_Bump", 0.12f);
        m.SetFloat("_Spill", 1.0f);
        m.SetColor("_LineColor", mark);
        m.SetVector("_LineZ", line);
        m.SetColor("_EdgeColor", theme == Theme.Metro ? new Color(1f, 0.72f, 0.16f, 1f) : Color.clear);
        m.SetVector("_EdgeZ", new Vector4(wallZ + 0.42f, 0.26f, 0, 0));
        return m;
    }

    private static Material Lit(string name, Color color)
    {
        Material m = Load(name, "Neon/Character");
        m.SetColor("_BaseColor", color);
        m.SetFloat("_SpecStrength", 0.25f);
        m.SetFloat("_RimMin", 1.5f); // big flat faces: no rim
        m.SetFloat("_RimMax", 2f);
        return m;
    }

    private static Material SkyMaterial()
    {
        // never seen in a normal level, only fills the screen behind the backdrops
        Material m = Load("Skybox Neon", "Skybox/Procedural");
        m.SetFloat("_SunDisk", 0);
        m.SetFloat("_Exposure", 0.12f);
        m.SetColor("_SkyTint", new Color(0.45f, 0.2f, 0.7f));
        m.SetColor("_GroundColor", new Color(0.12f, 0.06f, 0.2f));
        return m;
    }

    // ---------------------------------------------------------------- reflection strip

    private static Color[] SmallCopy(string tex)
    {
        if (Small.TryGetValue(tex, out Color[] px)) return px;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(Tex + tex + ".png"));
        Color32[] src = t.GetPixels32();
        int sw = t.width, sh = t.height, fx = Mathf.Max(1, sw / SmallW), fy = Mathf.Max(1, sh / SmallH);
        px = new Color[SmallW * SmallH];
        for (int y = 0; y < SmallH; y++)
            for (int x = 0; x < SmallW; x++)
            {
                float r = 0, g = 0, b = 0, a = 0; int n = 0, x0 = x * sw / SmallW, yy = y * sh / SmallH;
                for (int j = 0; j < fy; j++)
                    for (int i = 0; i < fx; i++)
                    {
                        Color32 c = src[Mathf.Min(sh - 1, yy + j) * sw + Mathf.Min(sw - 1, x0 + i)];
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; n++;
                    }
                px[y * SmallW + x] = a > 0 ? new Color(r / a / 255f, g / a / 255f, b / a / 255f, a / n / 255f) : Color.clear;
            }
        UnityEngine.Object.DestroyImmediate(t);
        return Small[tex] = px;
    }

    /// <summary>Picture of everything behind the street for its reflection. Upper half: clear, for puddles; lower half: smeared by rough ground, bright lights drawn into long streaks.</summary>
    private static string BakeStrip(string name, List<(string tex, float x0, float x1, float y0, float y1, Color tint)> layers, float startX, float endX, float height)
    {
        const int w = 2048, h = 128;
        var px = new Color[w * h];
        foreach (var l in layers)
        {
            Color[] src = SmallCopy(l.tex);
            for (int x = 0; x < w; x++)
            {
                float wx = Mathf.Lerp(startX, endX, (x + 0.5f) / w), u = (wx - l.x0) / (l.x1 - l.x0);
                if (u < 0 || u >= 1) continue;
                int sx = (int)(u * SmallW);
                for (int y = 0; y < h; y++)
                {
                    float v = ((y + 0.5f) / h * height - l.y0) / (l.y1 - l.y0);
                    if (v < 0 || v >= 1) continue;
                    Color c = src[(int)(v * SmallH) * SmallW + sx];
                    c.r *= l.tint.r; c.g *= l.tint.g; c.b *= l.tint.b;
                    int i = y * w + x;
                    px[i] = new Color(Mathf.Lerp(px[i].r, c.r, c.a), Mathf.Lerp(px[i].g, c.g, c.a), Mathf.Lerp(px[i].b, c.b, c.a), 1);
                }
            }
        }
        for (int i = 0; i < px.Length; i++) { float top = px[i].maxColorComponent, more = 1f + 1.6f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 1f, top)); px[i] *= more * (0.55f + 0.45f * top); } // lights are far brighter than a picture can show
        Color[] clear = Smear(px, w, h, 1, 2.2f), streaks = Smear(px, w, h, 2, 15f);
        var all = new Color[w * h * 2]; for (int i = 0; i < w * h; i++) { all[i] = streaks[i] * 0.5f; all[w * h + i] = clear[i] * 0.5f; }
        return Write(name, all, w, h * 2);
    }

    private static Color[] Smear(Color[] px, int w, int h, int side, float up)
    {
        var a = new Color[px.Length]; var b = new Color[px.Length]; int far = Mathf.CeilToInt(up * 2.6f); var k = new float[far * 2 + 1]; for (int i = -far; i <= far; i++) k[i + far] = Mathf.Exp(-0.5f * i * i / (up * up));
        System.Threading.Tasks.Parallel.For(0, w, x => { for (int y = 0; y < h; y++) { Color s = Color.clear; float n = 0; for (int i = -far; i <= far; i++) { int q = y + i; if (q < 0 || q >= h) continue; s += px[q * w + x] * k[i + far]; n += k[i + far]; } a[y * w + x] = s / n; } });
        System.Threading.Tasks.Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { Color s = Color.clear; int n = 0; for (int i = -side; i <= side; i++) { int q = x + i; if (q < 0 || q >= w) continue; s += a[y * w + q]; n++; } b[y * w + x] = s / n; } });
        return b;
    }

    private const float LampDeep = 12.2f, LampWide = 20f;

    /// <summary>Light of all lamps on the ground of a level; every wall also lights the ground before its neighbours.</summary>
    private static string BakeLamps(string name, List<(string tex, float x)> panels, float startX, float endX, float wallZ, Color tint)
    {
        const int w = 1024, h = 128;
        var sum = new Color[w * h]; var read = new Dictionary<string, (Color32[] px, int w, int h)>();
        foreach (var p in panels)
        {
            if (!read.TryGetValue(p.tex, out var src)) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(Lamps + p.tex + ".png")); read[p.tex] = src = (t.GetPixels32(), t.width, t.height); UnityEngine.Object.DestroyImmediate(t); }
            for (int x = 0; x < w; x++)
            {
                float wx = Mathf.Lerp(startX, endX, (x + 0.5f) / w), u = (p.x + LampWide * 0.5f - wx) / LampWide; if (u < 0 || u >= 1) continue; float edge = Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 6f);
                for (int y = 0; y < h; y++) { Color32 c = src.px[(int)((1 - (y + 0.5f) / h) * src.h) * src.w + (int)(u * src.w)]; sum[y * w + x] += new Color(Mathf.Pow(c.r / 127.5f, 2.2f), Mathf.Pow(c.g / 127.5f, 2.2f), Mathf.Pow(c.b / 127.5f, 2.2f)) * edge; }
            }
        }
        for (int i = 0; i < sum.Length; i++) { Color c = sum[i]; sum[i] = new Color(Mathf.Pow(c.r * tint.r, 1 / 2.2f) * 0.5f, Mathf.Pow(c.g * tint.g, 1 / 2.2f) * 0.5f, Mathf.Pow(c.b * tint.b, 1 / 2.2f) * 0.5f, 1); }
        return Write(name, sum, w, h);
    }

    private static string Write(string name, Color[] px, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.SetPixels(px);
        string path = Refl + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        Import(path, false, true, TextureWrapMode.Clamp, false, 2048, 1, TextureImporterFormat.ASTC_8x8);
        return path;
    }

    // ---------------------------------------------------------------- import settings

    public static void ImportTextures()
    {
        foreach (string file in Directory.GetFiles(Tex, "*.png"))
        {
            string n = Path.GetFileNameWithoutExtension(file), path = Tex + n + ".png";
            bool wall = System.Enum.GetValues(typeof(Theme)).Cast<Theme>().Any(t => Walls(t).Contains(n) && Open(t)), floor = n.StartsWith("floor_"), normal = n.EndsWith("_n"), far = n.StartsWith("far_"), sky = n.StartsWith("sky_"), ring = n == "floor_ring";
            bool known = wall || floor || far || sky || n == "gate" || Walls(Theme.Club).Contains(n) || Walls(Theme.Metro).Contains(n);
            if (!known) continue; // pictures of the former levels
            Import(path, wall || far || ring, !normal, (floor && !ring) || far || sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, true, floor ? 1024 : 2048, floor ? 4 : 1, far || (floor && !normal) ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8); // the ground and the skyline lose their fine detail in 8x8
        }
    }

    public static void Import(string path, bool alpha, bool srgb, TextureWrapMode wrap, bool mips, int size, int aniso, TextureImporterFormat phone = TextureImporterFormat.ASTC_6x6)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) return;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = srgb;
        ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.alphaIsTransparency = alpha;
        ti.mipmapEnabled = mips;
        ti.wrapMode = wrap;
        ti.anisoLevel = aniso;
        ti.maxTextureSize = size;
        ti.wrapModeV = wrap == TextureWrapMode.Repeat && Path.GetFileName(path).StartsWith("floor_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        ti.npotScale = mips ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None; // Unity leaves a picture with mipmaps uncompressed when its sides are not powers of two
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = size, format = phone });
        ti.SaveAndReimport();
    }
}
