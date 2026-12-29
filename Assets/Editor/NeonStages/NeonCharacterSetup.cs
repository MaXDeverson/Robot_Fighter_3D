using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Repaints the fighters for the neon levels: every robot gets a palette (three tint zones of the shared mask), a glowing visor
/// and neon rim light from the "Neon/Character" shader. Also renders the portraits used by the HUD.
/// </summary>
public static partial class NeonCharacterSetup
{
    private const string Robot = "Assets/Art/Models/Characters/Robot Hero/Materials/";
    private const string Wasp = "Assets/Art/Models/Characters/RoboticWasp/Materials/";
    private const string Portraits = "Assets/Art/UI/Neon/Portraits/";

    private struct Palette
    {
        public string Name; public Color Armour, Joints, Accent, Glow; public float Power, JointPower;
        public Palette(string name, string armour, string joints, string accent, string glow, float power = 1.6f, float jointPower = 1.6f)
        { Name = name; Armour = Hex(armour); Joints = Hex(joints); Accent = Hex(accent); Glow = Hex(glow); Power = power; JointPower = jointPower; }
    }

    private static readonly Palette[] Palettes =
    {
        // players
        new Palette("Hero", "E4E0FA", "6A2BD9", "FF3DB4", "35F2FF", 1.12f, 1.6f),
        new Palette("Hero 2", "22C4DE", "23264A", "FF8A1F", "FFE14A", 1.3f, 1.5f),
        new Palette("Hero 4", "FF3F9E", "2B1B45", "FFD23C", "5CF6FF", 1.05f, 1.6f),
        new Palette("Hero 3", "3A3650", "8A3BF0", "B8F52A", "C8FF3A"),
        // enemies
        new Palette("Granade Enemy", "3B3A46", "FF7A14", "C9C6D6", "FF9A2A", 1.5f, 3.6f),
        new Palette("HP_Metalic", "2C2E38", "B4F01E", "FF4FB0", "D2FF3C", 1.5f, 2.5f),
        new Palette("Granade", "D8263C", "2A2430", "FFB02E", "FFC23C", 1.25f, 1.6f),
        new Palette("Purple Enemy", "7A2CF0", "1E1830", "B4F01E", "FF45D8", 1.3f, 1.6f),
        new Palette("HP_Enemy", "2A3340", "16B8C8", "FF7A14", "35F2FF"),
        new Palette("Boss Mat", "F0A01E", "26202E", "FF3DB4", "FF5AC8"),
    };

    [MenuItem("Tools/Neon Stages/Repaint characters")]
    public static void Repaint()
    {
        var albedo = Find<Texture2D>("AlbedoMaskTint"); var mask = Find<Texture2D>("Mask");
        var normal = Find<Texture2D>("Normal"); var glow = Find<Texture2D>("Emission");
        Shader shader = Shader.Find("Neon/Character");
        foreach (Palette p in Palettes)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Robot + p.Name + ".mat");
            if (m == null) { Debug.LogWarning("No material " + p.Name); continue; }
            m.shader = shader;
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_MaskMap", mask);
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_EmissionMap", glow);
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_TintR", p.Armour);
            m.SetColor("_TintG", p.Joints * (p.JointPower / p.Power));
            m.SetColor("_TintB", p.Accent);
            m.SetFloat("_TintPower", p.Power);
            m.SetColor("_TintGlass", Color.Lerp(p.Glow, Color.white, 0.1f));
            m.SetColor("_EmissionColor", p.Glow * 0.9f);
            Common(m);
        }
        // the wasps and the human fighters keep their painted textures, only light and tint change
        Painted(Wasp + "b2.mat", "8FF0FF"); Painted(Wasp + "f 2.mat", "8FF0FF"); Painted(Wasp + "Colours Texture.mat", "6A5AA8");
        Painted(Wasp + "ezgif.com-gif-maker.mat", "FFB060"); Painted(Wasp + "ezgif.com-gif-maker (1).mat", "FFB060");
        Painted("Assets/Art/Models/Characters/Players/khuwaja_sahib/Materials/Sumo_03.fbx.mat", "F0D0F0");
        Painted("Assets/Art/Models/Characters/Players/nawaz ganja/Materials/Sumo Up.mat", "F0D0F0");
        AddAccessories();
        AssetDatabase.SaveAssets();
    }

    private static void Painted(string path, string tint)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { Debug.LogWarning("No material " + path); return; }
        Texture map = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
        m.shader = Shader.Find("Neon/Character");
        m.SetTexture("_BaseMap", map);
        m.SetTexture("_MaskMap", null);
        m.SetTexture("_BumpMap", null);
        m.SetTexture("_EmissionMap", null);
        m.SetColor("_BaseColor", Hex(tint));
        m.SetColor("_EmissionColor", Color.black);
        Common(m);
    }

    private static void Common(Material m)
    {
        m.shaderKeywords = new string[0];
        m.renderQueue = -1;
        m.SetColor("_ShadowColor", Hex("5A4488"));
        m.SetFloat("_RampThreshold", 0.5f);
        m.SetFloat("_RampSmooth", 0.2f);
        m.SetFloat("_SpecStrength", 0.5f);
        m.SetFloat("_RimMin", 0.5f);
        m.SetFloat("_RimMax", 0.9f);
        EditorUtility.SetDirty(m);
    }

    public static T Find<T>(string name) where T : Object
    {
        string dir = "Assets/Art/Models/Characters/Robot Hero";
        foreach (string g in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name, new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<T>(p);
        }
        Debug.LogError("Missing " + name);
        return null;
    }

    private static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }

    // ---------------------------------------------------------------- pictures

    /// <summary>Renders a prefab standing in its idle pose on a transparent or coloured background.</summary>
    public static Texture2D Render(GameObject prefab, int w, int h, float yaw, bool head, Color back, float zoom = 1f, string pose = "idle", float poseTime = 0.3f)
    {
        var go = Object.Instantiate(prefab);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.transform.SetPositionAndRotation(new Vector3(0, -500, 0), Quaternion.identity);
        go.SetActive(true);
        foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) b.enabled = false;
        var anim = go.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.runtimeAnimatorController != null);
        if (anim != null)
        {
            AnimationClip idle = anim.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.ToLower().Contains(pose.ToLower()));
            if (idle != null) idle.SampleAnimation(anim.gameObject, idle.length * poseTime);
        }
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.name != "BlobShadow" && !(r is ParticleSystemRenderer)).ToArray();
        foreach (var s in rs.OfType<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
        Transform headBone = go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head" || t.name.EndsWith("Head"));
        Bounds box = rs[0].bounds;
        foreach (var r in rs) box.Encapsulate(r.bounds);
        Vector3 look = head && headBone != null ? headBone.position + Vector3.up * 0.12f : box.center;
        float size = (head ? 0.46f : Mathf.Max(box.extents.y, box.extents.x * 0.8f) * 1.08f) / zoom;

        var camGo = new GameObject("cam", typeof(Camera), typeof(Light)) { hideFlags = HideFlags.HideAndDontSave };
        Camera cam = camGo.GetComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = size;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = back;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
        Quaternion q = Quaternion.Euler(head ? 4 : 6, yaw, 0);
        camGo.transform.SetPositionAndRotation(look - q * Vector3.forward * 10f, q);
        Light sun = camGo.GetComponent<Light>();
        sun.enabled = false;
        var lightGo = new GameObject("sun", typeof(Light)) { hideFlags = HideFlags.HideAndDontSave };
        lightGo.transform.rotation = Quaternion.Euler(45, yaw + 35, 0);
        lightGo.GetComponent<Light>().type = LightType.Directional;
        lightGo.GetComponent<Light>().intensity = 1.15f;
        var others = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject != lightGo).ToArray();
        foreach (Light l in others) l.enabled = false;
        Vector4 a = Shader.GetGlobalVector("_StageRimLeft"), c2 = Shader.GetGlobalVector("_StageRimRight");
        Shader.SetGlobalVector("_StageRimLeft", Vector4.zero); Shader.SetGlobalVector("_StageRimRight", Vector4.zero);

        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture old = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = old;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        foreach (Light l in others) l.enabled = true;
        Shader.SetGlobalVector("_StageRimLeft", a); Shader.SetGlobalVector("_StageRimRight", c2);
        Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); Object.DestroyImmediate(go);
        return tex;
    }

    /// <summary>New HUD portraits of everybody who can appear on the health bar.</summary>
    [MenuItem("Tools/Neon Stages/Render portraits")]
    public static void RenderPortraits()
    {
        Directory.CreateDirectory(Portraits);
        string[] dirs = { "Assets/_Prefabs/Players", "Assets/_Prefabs/Enemies" };
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", dirs))
        {
            string prefab = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            HealthSystem health = go.GetComponent<HealthSystem>();
            if (health == null || health.HUDPortrait == null) continue;
            Texture2D t = Render(go, 256, 256, 218, true, Color.clear);
            string path = Portraits + go.name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            NeonUiSprites.ImportSprite(path, Vector4.zero, 256);
            GameObject root = PrefabUtility.LoadPrefabContents(prefab);
            root.GetComponent<HealthSystem>().HUDPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void Sheet(IList<string> prefabs, string file, bool head, float yaw)
    {
        const int w = 420, h = 520;
        var sheet = new Texture2D(w * prefabs.Count, h, TextureFormat.RGBA32, false);
        for (int i = 0; i < prefabs.Count; i++)
        {
            Texture2D t = Render(AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]), w, h, yaw, head, Hex("2A1C4C"));
            sheet.SetPixels(i * w, 0, w, h, t.GetPixels());
            Object.DestroyImmediate(t);
        }
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
    }
}
