using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the neon levels ("_Prefabs/Neon Levels"). Every level takes the gameplay parts (colliders, doors, hatch) of the old
/// environment prefab and gets a new painted stage around them. The old prefabs are only read, never changed.
/// </summary>
public static class NeonStageBuilder
{
    private const string Tex = "Assets/Art/Textures/Neon/Stages/";
    private const string Refl = "Assets/Art/Textures/Neon/Reflections/";
    private const string Mat = "Assets/Art/Materials/Neon/";
    private const string Out = "Assets/_Prefabs/Neon Levels/";
    private const string OldEnv = "Assets/_Prefabs/Parts Enviroment/Env Lv_";
    private const string OldParking = "Assets/_Prefabs/Environments/levels enviroment/parking enviroment.prefab";

    private enum Theme { Alley, AlleyDusk, Bay, BayNight, Metro, MetroMagenta }

    private struct Level
    {
        public string Source; public Theme Theme; public string Panels; public float EndX;
        public Level(string source, Theme theme, string panels, float endX) { Source = source; Theme = theme; Panels = panels; EndX = endX; }
    }

    // Order = level index in Manager.environments. EndX: how far the wall has to reach (last area restrictor minus the view).
    private static readonly Level[] Levels =
    {
        new Level(OldEnv + "1.prefab", Theme.Alley, "2134", -34),
        new Level(OldEnv + "2.prefab", Theme.Bay, "1231", -41),
        new Level(OldEnv + "3.prefab", Theme.Metro, "12", -41),
        new Level(OldEnv + "4.prefab", Theme.Alley, "3214", -50),
        new Level(OldEnv + "5.prefab", Theme.Bay, "2113", -36),
        new Level(OldEnv + "6.prefab", Theme.MetroMagenta, "21", -28),
        new Level(OldEnv + "7.prefab", Theme.AlleyDusk, "1423", -29),
        new Level(OldEnv + "8.prefab", Theme.BayNight, "1213", -36),
        new Level(OldEnv + "5.prefab", Theme.Alley, "4132", -36),
        new Level(OldEnv + "6.prefab", Theme.Metro, "12", -28),
        new Level(OldEnv + "7.prefab", Theme.BayNight, "2131", -29),
        new Level(OldEnv + "8.prefab", Theme.AlleyDusk, "3124", -36),
        new Level(OldParking, Theme.Bay, "1213", -50),
        new Level(OldParking, Theme.MetroMagenta, "12", -32),
        new Level(OldParking, Theme.Alley, "1324", -42),
        new Level(OldParking, Theme.BayNight, "1123", -54),
        new Level(OldParking, Theme.Metro, "21", -60),
        new Level(OldParking, Theme.AlleyDusk, "2413", -60),
        new Level(OldParking, Theme.Bay, "2131", -70),
        new Level(OldParking, Theme.Alley, "4213", -70),
    };

    public const float FloorY = -0.14f;
    private const float StartX = 24f;
    private const float PanelWidth = 12f, PanelHeight = 6f;
    private const float WallZ = -7.4f, PropZ = -6.75f, FarZ = -12f, FrontZ = 3.4f;
    private const float FarTile = 26f;

    private static Mesh _quad;
    private static readonly Dictionary<string, Color[]> Small = new Dictionary<string, Color[]>();
    private const int SmallW = 512, SmallH = 256;

    [MenuItem("Tools/Neon Stages/Rebuild all levels")]
    public static void RebuildAll()
    {
        Small.Clear();
        ImportTextures();
        for (int i = 0; i < Levels.Length; i++) Build(i);
        AssetDatabase.SaveAssets();
    }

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
            root.name = Path.GetFileNameWithoutExtension(PrefabPath(i));

            bool deep = i == 2;          // the third level can be walked far to the back
            bool twoFloors = i == 3;     // the fourth one drops through a hatch into the station below
            Transform stage = Group(t, "Stage");
            StageLook look = root.AddComponent<StageLook>();
            ApplyMood(level.Theme, look, t);
            BuildStage(stage, i, level, 0f, StartX, level.EndX, deep ? 1.4f : 1f, deep ? -13.6f : WallZ, twoFloors ? new Vector2(-30f, -37.9f) : (Vector2?)null, "");
            if (twoFloors)
            {
                Transform lower = Group(t, "Stage lower");
                BuildStage(lower, i, new Level(level.Source, Theme.Metro, "12", -74), -8.86f, -26f, -74f, 1f, WallZ, null, " lower");
            }
            DressDoors(t, level.Theme);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(i));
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

    private static void BuildStage(Transform stage, int index, Level level, float baseY, float startX, float endX, float scale, float wallZ, Vector2? gap, string suffix)
    {
        Theme theme = level.Theme;
        float w = PanelWidth * scale, h = PanelHeight * scale, y0 = baseY + FloorY;
        int count = Mathf.CeilToInt((startX - endX) / w);
        bool bay = theme == Theme.Bay || theme == Theme.BayNight, metro = theme == Theme.Metro || theme == Theme.MetroMagenta;
        string prefix = bay ? "rail_" : metro ? "metro_" : "alley_";

        Transform walls = Group(stage, "Walls");
        var strip = new List<(string tex, float x0, float x1, float y0, float y1, Color tint)>();
        Color far = FarTint(theme), wall = WallTint(theme);
        string night = theme == Theme.Bay || theme == Theme.AlleyDusk ? "sunset" : "night";
        if (!metro)
        {
            for (float x = startX; x > endX; x -= FarTile)
            {
                strip.Add(("sky_" + night, x, x - FarTile, 1.2f, 7.7f, Color.white));
                strip.Add(("skyline_" + night, x, x - FarTile, bay ? 1.2f : 1.7f, bay ? 7.6f : 8.1f, Color.white));
                if (bay) strip.Add(("water", x, x - FarTile, -2f, 1.2f, far));
            }
        }
        for (int k = 0; k < count; k++)
        {
            string tex = prefix + level.Panels[k % level.Panels.Length];
            float x = startX - (k + 0.5f) * w;
            Quad(walls, tex, new Vector3(x, y0 + h * 0.5f, wallZ), new Vector2(w, h), Backdrop(tex, theme.ToString(), wall, tex == "alley_1" || bay));
            strip.Add((tex, x + w * 0.5f, x - w * 0.5f, 0f, h, wall));
        }

        // ground
        string strPath = BakeStrip($"strip {index + 1:00}{suffix}", strip, startX, endX, h);
        Material ground = Floor($"Floor {index + 1:00}{suffix}", theme, strPath, new Vector4(startX, endX, y0, y0 + h), wallZ);
        Transform floor = Group(stage, "Ground");
        if (gap.HasValue) { Ground(floor, ground, startX, gap.Value.x, wallZ, y0); Ground(floor, ground, gap.Value.y, endX, wallZ, y0); }
        else Ground(floor, ground, startX, endX, wallZ, y0);

        if (!metro) BuildFar(stage, theme, night, bay, y0, far, wallZ);
        BuildProps(stage, theme, metro, bay, startX, endX, y0, scale, wallZ, gap);
    }

    private static void BuildFar(Transform stage, Theme theme, string night, bool bay, float y0, Color far, float wallZ)
    {
        float horizon = y0 + (bay ? 1.3f : 1.8f);
        Transform layer = Group(stage, "Far city");
        layer.gameObject.AddComponent<BackdropParallax>().Setup(0.88f, 0.6f, 2.5f);
        Quad(layer, "Sky", new Vector3(0, horizon + 3.25f, FarZ - 1f), new Vector2(FarTile * 3, 6.5f), Backdrop("sky_" + night, "far", Color.white, false, 3));
        Quad(layer, "Skyline", new Vector3(0, horizon + 3.2f, FarZ - 0.5f), new Vector2(FarTile * 3, 6.4f), Backdrop("skyline_" + night, "far", Color.white, true, 3));
        if (!bay) return;
        Material water = Backdrop("water", theme.ToString(), far, false, 3);
        water.SetVector("_Wave", new Vector4(0.0016f, 26f, 1.6f, 0));
        Quad(layer, "Water", new Vector3(0, horizon - 1.75f, FarZ - 0.4f), new Vector2(FarTile * 3, 3.5f), water);
    }

    private static void BuildProps(Transform stage, Theme theme, bool metro, bool bay, float startX, float endX, float y0, float s, float wallZ, Vector2? gap)
    {
        Transform props = Group(stage, "Props");
        float z = wallZ + (WallZ - PropZ) * -1f;
        string mood = theme.ToString();
        if (metro)
        {
            int k = 0;
            for (float x = startX - 9f; x > endX; x -= 9.5f * s, k++)
            {
                Quad(props, "Column", new Vector3(x, y0 + 2.62f * s, z), new Vector2(1.31f, 5.24f) * s, Backdrop("metro_column", mood, WallTint(theme), true));
                float mid = x - 4.75f * s, top = y0 + 4.55f * s;
                if (k % 3 == 0) Quad(props, "Station sign", new Vector3(mid, top - 0.32f * s, z), new Vector2(3.4f, 0.85f) * s, Backdrop("sign_station", mood, Color.white, true));
                else if (k % 3 == 1) Quad(props, "Exit sign", new Vector3(mid, top - 0.3f * s, z), new Vector2(1.8f, 0.9f) * s, Backdrop("sign_exit", mood, Color.white, true));
                else Quad(props, "Tubes", new Vector3(mid, top - 0.1f * s, z), new Vector2(2.6f, 0.65f) * s, Backdrop("light_tubes", mood, Color.white, true));
            }
        }
        else if (!bay)
        {
            for (float x = startX - 12.4f; x > endX; x -= 24f)
                Quad(props, "Street lamp", new Vector3(x, y0 + 2.55f, z), new Vector2(2.6f, 5.2f), Backdrop("street_lamp", mood, WallTint(theme), true));
        }
        int n = 0;
        for (float x = startX - 6f; x > endX; x -= 13f, n++)
        {
            if (gap.HasValue && x < gap.Value.x + 1.5f && x > gap.Value.y - 1.5f) continue; // nothing hangs over the hatch
            GameObject q = Quad(props, "Foreground", new Vector3(x, y0 + 0.72f, FrontZ), new Vector2(n % 2 == 0 ? 2.6f : -2.6f, 0.65f), Backdrop("fore_console", mood, WallTint(theme) * 0.8f, true));
            q.GetComponent<MeshRenderer>().sortingOrder = 5;
        }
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
        float front = FrontZ + 1.4f;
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

    private static Color WallTint(Theme t)
    {
        switch (t)
        {
            case Theme.AlleyDusk: return new Color(1.28f, 1.02f, 0.98f);
            case Theme.BayNight: return new Color(0.66f, 0.62f, 1.12f);
            case Theme.MetroMagenta: return new Color(1.22f, 0.86f, 1.08f);
            default: return Color.white;
        }
    }

    private static Color FarTint(Theme t) => t == Theme.BayNight ? new Color(0.42f, 0.36f, 0.92f) : Color.white;

    private static void ApplyMood(Theme theme, StageLook look, Transform root)
    {
        Color key, sky, mid, low, left, right; float power;
        switch (theme)
        {
            case Theme.Bay:
            case Theme.AlleyDusk:
                key = new Color(1f, 0.80f, 0.66f); power = 1.15f;
                sky = new Color(0.40f, 0.24f, 0.36f); mid = new Color(0.34f, 0.20f, 0.32f); low = new Color(0.20f, 0.10f, 0.22f);
                left = new Color(1.25f, 0.62f, 0.30f); right = new Color(1.05f, 0.28f, 0.85f); break;
            case Theme.Metro:
            case Theme.MetroMagenta:
                key = new Color(0.80f, 0.94f, 1f); power = 1.05f;
                sky = new Color(0.20f, 0.32f, 0.42f); mid = new Color(0.18f, 0.20f, 0.36f); low = new Color(0.20f, 0.09f, 0.26f);
                left = new Color(0.20f, 1.0f, 1.15f); right = new Color(1.1f, 0.24f, 0.90f); break;
            default:
                key = new Color(0.92f, 0.86f, 1f); power = 1.08f;
                sky = new Color(0.30f, 0.23f, 0.46f); mid = new Color(0.25f, 0.17f, 0.36f); low = new Color(0.18f, 0.08f, 0.24f);
                left = new Color(0.25f, 0.85f, 1.15f); right = new Color(1.2f, 0.26f, 0.95f); break;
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

    private static Material Floor(string name, Theme theme, string strip, Vector4 rect, float wallZ)
    {
        bool bay = theme == Theme.Bay || theme == Theme.BayNight, metro = theme == Theme.Metro || theme == Theme.MetroMagenta;
        string kind = metro ? "tile" : "asphalt";
        Material m = Load(name, "Neon/Wet Floor");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "floor_" + kind + ".png"));
        m.SetTexture("_WetMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "floor_" + kind + "_n.png"));
        m.SetTexture("_ReflectionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(strip));
        m.SetVector("_StripRect", rect);
        m.SetFloat("_WallZ", wallZ);
        m.SetFloat("_Tile", metro ? 5.2f : 6.4f);
        m.SetColor("_BaseColor", bay ? new Color(0.42f, 0.32f, 0.36f) : metro ? new Color(0.34f, 0.36f, 0.46f) : new Color(0.38f, 0.31f, 0.48f));
        m.SetVector("_Reflect", new Vector4(0.30f, 0.95f));
        m.SetColor("_LineColor", bay ? new Color(0.95f, 0.85f, 0.85f, 0.8f) : Color.clear);
        m.SetVector("_LineZ", new Vector4(0.9f, 0.045f, 7f, 0.62f));
        m.SetColor("_EdgeColor", metro ? new Color(1f, 0.72f, 0.16f, 1f) : Color.clear);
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

    private static string BakeStrip(string name, List<(string tex, float x0, float x1, float y0, float y1, Color tint)> layers, float startX, float endX, float height)
    {
        const int w = 1024, h = 128;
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
        // rough water: smear upwards and downwards
        var blur = new Color[w * h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                Color s = Color.clear; int n = 0;
                for (int k = -5; k <= 5; k++) { int q = y + k; if (q < 0 || q >= h) continue; s += px[q * w + x]; n++; }
                blur[y * w + x] = s / n;
            }
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.SetPixels(blur);
        string path = Refl + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        Import(path, false, true, TextureWrapMode.Clamp, true, 1024, 1);
        return path;
    }

    // ---------------------------------------------------------------- import settings

    private static void ImportTextures()
    {
        foreach (string file in Directory.GetFiles(Tex, "*.png"))
        {
            string n = Path.GetFileNameWithoutExtension(file), path = Tex + n + ".png";
            bool floor = n.StartsWith("floor_"), normal = n.EndsWith("_n");
            bool alpha = n == "alley_1" || n.StartsWith("rail_") || n.StartsWith("skyline_") || n.StartsWith("sign_") || n == "metro_column" || n == "light_tubes" || n == "street_lamp" || n == "fore_console";
            bool repeat = floor || n.StartsWith("sky") || n == "water";
            Import(path, alpha, !normal, repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, true, floor ? 1024 : 2048, floor ? 4 : 1);
        }
    }

    public static void Import(string path, bool alpha, bool srgb, TextureWrapMode wrap, bool mips, int size, int aniso)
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
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_6x6 });
        ti.SaveAndReimport();
    }
}
