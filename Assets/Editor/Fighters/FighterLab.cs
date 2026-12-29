using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pictures for looking at the fighters while they are being built: sheets of several views, and orthographic views with a
/// ruler (metres) for reading coordinates off the body.
/// </summary>
public static class FighterLab
{
    public struct View
    {
        public Vector3 Target, From; public float Size; public bool Ortho; public Rect Ruler;
        /// <summary>Perspective view: Size is the visible height at the target.</summary>
        public static View Persp(Vector3 target, float yaw, float pitch, float size) => new View { Target = target, From = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward, Size = size };
        public static View Flat(Vector3 target, float yaw, float size) => new View { Target = target, From = Quaternion.Euler(0, yaw, 0) * Vector3.forward, Size = size, Ortho = true };
    }

    /// <summary>Renders the objects made by <paramref name="make"/> from every view into one row and writes a PNG.</summary>
    public static void Sheet(string file, int w, int h, Color back, IList<System.Func<GameObject>> make, IList<View> views, System.Action<Light, Light> lights = null)
    {
        var sheet = new Texture2D(w * views.Count, h * make.Count, TextureFormat.RGB24, false);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var camGo = new GameObject("cam"); SceneManagerMove(camGo, scene);
            Camera cam = camGo.AddComponent<Camera>();
            cam.scene = scene; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = back;
            Light key = NewLight(scene, Quaternion.Euler(42, 150, 0), 1.1f), fill = NewLight(scene, Quaternion.Euler(10, -120, 0), 0f);
            lights?.Invoke(key, fill);
            fill.enabled = fill.intensity > 0;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;
            for (int r = 0; r < make.Count; r++)
            {
                GameObject go = make[r]();
                if (go == null) continue;
                SceneManagerMove(go, scene);
                foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
                foreach (var q in go.GetComponentsInChildren<Renderer>()) Ambient(q);
                for (int i = 0; i < views.Count; i++)
                {
                    View v = views[i];
                    cam.orthographic = v.Ortho;
                    float dist = 20f;
                    if (v.Ortho) cam.orthographicSize = v.Size * 0.5f;
                    else { cam.fieldOfView = 20f; dist = v.Size * 0.5f / Mathf.Tan(10f * Mathf.Deg2Rad); }
                    cam.nearClipPlane = Mathf.Max(0.05f, dist - 4f); cam.farClipPlane = dist + 6f;
                    camGo.transform.position = v.Target + v.From * dist;
                    camGo.transform.rotation = Quaternion.LookRotation(-v.From, Vector3.up);
                    cam.Render();
                    RenderTexture.active = rt;
                    int ox = i * w, oy = (make.Count - 1 - r) * h;
                    sheet.ReadPixels(new Rect(0, 0, w, h), ox, oy);
                    if (v.Ortho) Ruler(sheet, ox, oy, w, h, v, camGo.transform.right);
                }
                Object.DestroyImmediate(go);
            }
            RenderTexture.active = null; cam.targetTexture = null; rt.Release();
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToPNG());
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); Object.DestroyImmediate(sheet); }
    }

    /// <summary>The usual soft light of the arenas (NeonStageBuilder) instead of that of the scene that is open.</summary>
    public static void Ambient(Renderer r)
    {
        var sh = new UnityEngine.Rendering.SphericalHarmonicsL2(); Color sky = new Color(0.30f, 0.23f, 0.46f), mid = new Color(0.25f, 0.17f, 0.36f), low = new Color(0.18f, 0.08f, 0.24f);
        sh.AddAmbientLight(mid); sh.AddDirectionalLight(Vector3.up, sky - mid, 1); sh.AddDirectionalLight(Vector3.down, low - mid, 1);        // the project works in gamma space
        var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); b.CopySHCoefficientArraysFrom(new[] { sh }); r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided; r.SetPropertyBlock(b);
    }

    private static void SceneManagerMove(GameObject go, UnityEngine.SceneManagement.Scene scene) => EditorSceneManager.MoveGameObjectToScene(go, scene);

    private static Light NewLight(UnityEngine.SceneManagement.Scene scene, Quaternion rot, float power)
    {
        var go = new GameObject("light"); SceneManagerMove(go, scene);
        Light l = go.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = power; go.transform.rotation = rot;
        return l;
    }

    // lines every 5 cm (or 1 cm in close views) with the coordinate of the axis that runs along the picture
    private static void Ruler(Texture2D t, int ox, int oy, int w, int h, View v, Vector3 right)
    {
        float ppm = h / v.Size; float step = v.Size < 0.7f ? 0.02f : 0.05f; int bold = v.Size < 0.7f ? 5 : 2;
        bool xAxis = Mathf.Abs(right.x) > 0.7f; float sign = xAxis ? Mathf.Sign(right.x) : Mathf.Sign(right.z);
        float mid = xAxis ? v.Target.x : v.Target.z;
        for (int k = -200; k <= 200; k++)
        {
            float c = k * step;
            int x = Mathf.RoundToInt(w * 0.5f + (c - mid) * sign * ppm), y = Mathf.RoundToInt(h * 0.5f + (c - v.Target.y) * ppm);
            bool b = k % bold == 0; float a = b ? 0.45f : 0.14f;
            if (x >= 0 && x < w) { for (int j = 0; j < h; j++) Mix(t, ox + x, oy + j, Color.yellow, a); if (b) Text(t, ox + x + 2, oy + 3, c.ToString("0.00"), Color.yellow); }
            if (y >= 0 && y < h) { for (int i = 0; i < w; i++) Mix(t, ox + i, oy + y, Color.cyan, a); if (b) Text(t, ox + 2, oy + y + 2, c.ToString("0.00"), Color.cyan); }
        }
    }

    private static void Mix(Texture2D t, int x, int y, Color c, float a) { t.SetPixel(x, y, Color.Lerp(t.GetPixel(x, y), c, a)); }

    private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
    {
        {'0',"111101101101111"},{'1',"010110010010111"},{'2',"111001111100111"},{'3',"111001111001111"},{'4',"101101111001001"},{'5',"111100111001111"},
        {'6',"111100111101111"},{'7',"111001010010010"},{'8',"111101111101111"},{'9',"111101111001111"},{'-',"000000111000000"},{'.',"000000000000010"},{',',"000000000000010"},
    };

    public static void Text(Texture2D t, int x, int y, string s, Color c, int k = 2)
    {
        foreach (char ch in s)
        {
            if (Glyphs.TryGetValue(ch, out string g))
                for (int r = 0; r < 5; r++) for (int q = 0; q < 3; q++) if (g[r * 3 + q] == '1')
                            for (int a = 0; a < k; a++) for (int b = 0; b < k; b++) { int px = x + q * k + a, py = y + (4 - r) * k + b; if (px < t.width && py < t.height) t.SetPixel(px, py, c); }
            x += 4 * k;
        }
    }

    /// <summary>Usual picture of a fighter: rest pose front and back, the fighting pose from three sides, the face from two sides.</summary>
    public static string Look(Fighter f, string file, string clip = "Assets/Art/Animations/BeatEmUp/Player/Char1@Idle.FBX", float at = 0.1f, int w = 470, int h = 760)
    {
        var b = f.Bake(); var anim = AssetDatabase.LoadAllAssetsAtPath(clip).OfType<AnimationClip>().First(a => !a.name.StartsWith("__")); float tall = 2.02f * f.Tall; Vector3 c = new Vector3(0, 0.97f * f.Tall, 0), n = new Vector3(0, f.Face.y, 0.02f); Color back = new Color(0.085f, 0.065f, 0.15f);
        System.Func<GameObject> rest = () => Object.Instantiate(b.Go), pose = () => { var g = Object.Instantiate(b.Go); Fighter.PoseAt(g, anim, at); return g; };
        var parts = new List<Texture2D>(); string tmp = file + ".part"; void Shot(System.Func<GameObject> m, int ww, params View[] v) { Sheet(tmp, ww, h, back, new[] { m }, v, Stage); var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(tmp)); parts.Add(t); }
        Shot(rest, w, View.Persp(c, 0, 4, tall), View.Persp(c, 180, 4, tall)); Shot(pose, w, View.Persp(c, 55, 4, tall), View.Persp(c, 0, 4, tall), View.Persp(c, -60, 4, tall)); Shot(rest, 560, View.Persp(n, 4, 2, 0.40f), View.Persp(n, 48, 2, 0.40f));
        var all = new Texture2D(parts.Sum(p => p.width), h, TextureFormat.RGB24, false); int x = 0; foreach (var p in parts) { all.SetPixels(x, 0, p.width, h, p.GetPixels()); x += p.width; Object.DestroyImmediate(p); }
        all.Apply(); File.WriteAllBytes(file, all.EncodeToPNG()); File.Delete(tmp); Object.DestroyImmediate(all); Object.DestroyImmediate(b.Go); return b.Report;
    }

    /// <summary>Several fighters on one sheet: fighting pose above, face below.</summary>
    public static string Cards(string file, IList<Fighter> f, float yaw = 32, string clip = "Assets/Art/Animations/BeatEmUp/Player/Char1@Idle.FBX", float at = 0.1f, bool faces = true, int w = 520, int h = 760)
    {
        var anim = AssetDatabase.LoadAllAssetsAtPath(clip).OfType<AnimationClip>().First(a => !a.name.StartsWith("__")); Color back = new Color(0.085f, 0.065f, 0.15f); string log = "", tmp = file + ".part"; int fh = faces ? 480 : 0; var all = new Texture2D(w * f.Count, h + fh, TextureFormat.RGB24, false);
        for (int i = 0; i < f.Count; i++)
        {
            Fighter.Baked b; try { b = f[i].Bake(); } catch (System.Exception e) { log += f[i].Name + " FAILED " + e.Message + "\n" + e.StackTrace.Substring(0, Mathf.Min(700, e.StackTrace.Length)) + "\n"; continue; } log += b.Report + "\n"; float tall = 2.02f * f[i].Tall;
            System.Func<GameObject> pose = () => { var g = Object.Instantiate(b.Go); Fighter.PoseAt(g, anim, at); return g; }; void Put(int hh, int y) { var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(tmp)); all.SetPixels(i * w, y, w, hh, t.GetPixels()); Object.DestroyImmediate(t); }
            Sheet(tmp, w, h, back, new[] { pose }, new[] { View.Persp(new Vector3(0, 0.95f * f[i].Tall, 0), yaw, 4, tall * 0.97f) }, Stage); Put(h, fh);
            if (faces) { System.Func<GameObject> rest = () => Object.Instantiate(b.Go); Sheet(tmp, w, fh, back, new[] { rest }, new[] { View.Persp(new Vector3(0, f[i].Face.y, 0.02f), 24, 3, 0.38f) }, Stage); Put(fh, 0); }
            Object.DestroyImmediate(b.Go);
        }
        all.Apply(); File.WriteAllBytes(file, all.EncodeToPNG()); File.Delete(tmp); Object.DestroyImmediate(all); return log;
    }

    /// <summary>Light of the arenas: warm key from the front, a little violet from below.</summary>
    public static void Stage(Light key, Light fill)
    {
        key.transform.rotation = Quaternion.Euler(38, 158, 0); key.intensity = 1.05f; key.color = new Color(1f, 0.95f, 0.90f);
    }

    /// <summary>A static object that shows a mesh with vertex colours or with materials.</summary>
    public static GameObject Show(Mesh mesh, params Material[] mats)
    {
        var go = new GameObject("show", typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = mats.Length == mesh.subMeshCount ? mats : Enumerable.Repeat(mats[0], mesh.subMeshCount).ToArray();
        return go;
    }

    public static Material VertexColor() => new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
}
