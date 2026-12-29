using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Studio
{
    /// <summary>The cash machine that can be smashed in the levels: a detailed studio model, photographed from the front and from the side and glued on a light mesh.</summary>
    public static class Machine
    {
        private const float W = 0.92f, H = 1.62f, Back = -0.40f, Low = 0.38f, Shelf = 0.84f, Screen0 = 0.92f, Screen1 = 1.30f, Mid = 0.16f, Lean = 0.10f, Head = 0.27f; private const int Px = 1024, FrontPx = 582, SidePx = 442; // 632 pixels a metre
        private const string Prefab = "Assets/_Prefabs/Environments/ATM BREAK.prefab", Broken = "Assets/_Prefabs/Environments/ATM DESTROYED.prefab", Tex = "Assets/Art/Textures/Neon/Things/atm.png", MeshAt = "Assets/Art/Models/Environment/Neon Atm.asset", Mat = "Assets/Art/Materials/Neon/";
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static void Model(Kit k)
        {
            int body = k.Paint("363c80", "5a2c18", 0.32f, 0.3f, 0.24f, 0.30f, k.Put(Props.Pics + "tag_ko.png", 0.12f, 0.34f, 0.40f, 0, 0.35f)), edge = k.Paint("4a4f96", "5a2c18", 0.28f, 0.4f, 0.3f), dark = k.Plain("0d0d16", 0.22f), steel = k.Plain("a8acc0", 0.24f, 0.85f, 0.35f, 0.1f), black = k.Plain("050508", 0.5f);
            k.Block(0, 0, (Back + Low) * 0.5f, W, Shelf, Low - Back, body, 0.022f); k.Block(0, Shelf - 0.02f, (Back + Lean) * 0.5f, W, Screen1 - Shelf + 0.04f, Lean - Back, body, 0.02f); k.Block(0, Screen1, (Back + Head) * 0.5f, W, H - Screen1, Head - Back, body, 0.028f);
            foreach (int s in new[] { -1, 1 }) { k.Box(s * (W * 0.5f - 0.022f), 0.5f * (Shelf + Screen1), 0.12f, 0.044f, Screen1 - Shelf, 0.34f, edge, 0.012f); k.Neon(new[] { V(s * 0.405f, 0.10f, Low + 0.012f), V(s * 0.405f, Shelf - 0.05f, Low + 0.012f) }, "28e0ff", 7, 0.010f, 2.4f); }
            // sign
            k.Box(0, 1.462f, Head, 0.78f, 0.22f, 0.02f, dark, 0.012f); k.Letters("ATM", 0, 1.386f, Head + 0.022f, 0.152f, "ff3cc0", 8, 0.012f, 2.4f, false); k.Neon(new[] { V(-0.42f, 1.345f, Head + 0.006f), V(-0.42f, 1.585f, Head + 0.006f), V(0.42f, 1.585f, Head + 0.006f), V(0.42f, 1.345f, Head + 0.006f) }, "ff3cc0", 5, 0.006f, 2.2f, true);
            // screen
            Vector3 At(float x, float t, float up) => V(x, Mathf.Lerp(Screen0, Screen1, t), Mathf.Lerp(Mid, Lean, t) + up); float tilt = Mathf.Atan2(Mid - Lean, Screen1 - Screen0) * Mathf.Rad2Deg; k.Face(At(-0.42f, 0, 0), At(0.42f, 0, 0), At(0.42f, 1, 0), At(-0.42f, 1, 0), edge);
            var o = k.At; k.At = o * Matrix4x4.TRS(At(-0.09f, 0.52f, 0.004f), Quaternion.Euler(-tilt, 0, 0), Vector3.one);
            k.Box(0, 0, 0, 0.56f, 0.33f, 0.03f, dark, 0.012f); k.Box(0, 0, 0.016f, 0.50f, 0.27f, 0.004f, k.Shine("0a4a8c", 0.9f, false), 0.002f); int lit = k.Shine("8af0ff", 2.6f, false), warm = k.Shine("ffd24a", 2.6f, false); k.Box(0, 0.095f, 0.019f, 0.44f, 0.034f, 0.002f, lit, 0.001f); for (int i = 0; i < 3; i++) { k.Box(-0.12f, 0.035f - i * 0.055f, 0.019f, 0.20f, 0.022f, 0.002f, lit, 0.001f); k.Box(0.17f, 0.035f - i * 0.055f, 0.019f, 0.09f, 0.030f, 0.002f, i == 2 ? warm : lit, 0.001f); }
            k.Panel(V(0, 0, 0.03f), V(0.24f, 0, 0), V(0, 0.13f, 0), V(0, 0, 1), Kit.Lin("3ac8ff") * 0.9f);
            k.Box(0.40f, 0.06f, 0, 0.12f, 0.17f, 0.03f, dark, 0.008f); k.Box(0.40f, 0.09f, 0.018f, 0.085f, 0.014f, 0.004f, k.Shine("40ff9a", 4f, false), 0.002f); k.Box(0.40f, 0.03f, 0.018f, 0.07f, 0.04f, 0.004f, steel, 0.003f); k.Box(0.40f, -0.10f, 0.002f, 0.10f, 0.08f, 0.02f, steel, 0.006f); k.At = o;
            // keys on the shelf, notes below
            k.Face(V(-W * 0.5f, Shelf, Low), V(W * 0.5f, Shelf, Low), V(W * 0.5f, Screen0, Mid), V(-W * 0.5f, Screen0, Mid), edge); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { float t = 0.16f + r * 0.22f; k.Box(-0.20f + c * 0.075f, Mathf.Lerp(Shelf, Screen0, t) + 0.010f, Mathf.Lerp(Low, Mid, t), 0.058f, 0.022f, 0.034f, c == 3 ? k.Plain(r == 0 ? "30b060" : r == 1 ? "d8a020" : "c83030", 0.4f) : steel, 0.004f); }
            k.Box(0.05f, 0.735f, Low + 0.004f, 0.60f, 0.075f, 0.03f, steel, 0.010f); k.Box(0.05f, 0.735f, Low + 0.02f, 0.50f, 0.026f, 0.006f, black, 0.002f); k.Box(0.05f, 0.693f, Low + 0.012f, 0.50f, 0.008f, 0.01f, k.Shine("40ff9a", 5f, false), 0.002f); k.Card(0.02f, 0.752f, Low + 0.026f, 0.22f, 0.055f, k.Plain("5a9a68", 0.8f), 2);
            // door of the safe
            k.Box(0, 0.36f, Low, 0.70f, 0.52f, 0.02f, edge, 0.012f); k.Box(0, 0.36f, Low + 0.008f, 0.66f, 0.48f, 0.02f, body, 0.010f); k.Lathe(V(0.24f, 0.36f, Low + 0.02f), new[] { new Vector2(0, 0.001f), new Vector2(0.05f, 0), new Vector2(0.05f, 0.012f), new Vector2(0, 0.014f) }, steel); for (int i = 0; i < 5; i++) k.Box(-0.17f, 0.17f + i * 0.022f, Low + 0.022f, 0.24f, 0.008f, 0.006f, black, 0.001f);
            // sides: vents, a sticker
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 6; i++) k.Box(s * W * 0.5f, 0.98f + i * 0.035f, -0.18f, 0.008f, 0.014f, 0.26f, black, 0.001f); k.Box(s * W * 0.5f, 0.44f, -0.02f, 0.012f, 0.62f, 0.62f, edge, 0.01f); k.Box(s * W * 0.5f, 0.44f, -0.02f, 0.02f, 0.58f, 0.58f, body, 0.01f); k.Neon(new[] { V(s * (W * 0.5f + 0.012f), 1.46f, Back + 0.06f), V(s * (W * 0.5f + 0.012f), 1.46f, Head - 0.06f) }, "ff3cc0", 5, 0.008f, 2.2f); }
        }

        /// <summary>Paints the machine, builds its mesh and puts it into the prefab of the game.</summary>
        public static string Make(string samples)
        {
            var px = new Color32[Px * Px]; string log = ""; foreach (bool front in new[] { true, false })
            {
                var k = new Kit { Sky = new Sky { Top = Kit.Lin("6a60a0") * 0.55f, Side = Kit.Lin("5a4a8c") * 0.5f, Low = Kit.Lin("2a1c48") * 0.5f, Front = Kit.Lin("7a70b0") * 0.55f } }; Model(k); k.Floor(-3, 3, -2, 3, 0, k.Plain("201a34", 0.4f)); Quaternion q = Quaternion.Euler(0, front ? 0 : -90, 0); k.Sun(q * V(-0.45f, 0.75f, 0.85f), "fff0e8", 2.1f, 0.2f); k.Sun(q * V(0.9f, 0.3f, 0.3f), "c040ff", 0.8f, 0.3f);
                int w = front ? FrontPx : SidePx; float wide = front ? W : Head + 0.02f - Back + 0.10f; Film film = Film.Night; film.FogFrom = 1000; film.Bloom = 0.05f; film.Exposure = 1.45f; Vector3 target = front ? V(0, H * 0.5f, 0) : V(0, H * 0.5f, 0.5f * (Low + 0.01f + Back)); wide = front ? W : Low + 0.02f - Back + 0.0f;
                View view = Plate.Camera(target, front ? 0 : -90, 0, H, 2.5f, wide / H); using (var plate = Plate.Shoot(k, view, w, Px, int.Parse(samples))) { Texture2D made = plate.Develop(film); Color32[] c = made.GetPixels32(); Object.DestroyImmediate(made); for (int i = 0; i < c.Length; i++) c[i] = Color32.Lerp(new Color32(20, 18, 38, 255), new Color32(c[i].r, c[i].g, c[i].b, 255), c[i].a / 255f); for (int y = 0; y < Px; y++) System.Array.Copy(c, y * w, px, y * Px + (front ? 0 : FrontPx), w); log += plate.Report + "\n"; }
            }
            var t = new Texture2D(Px, Px, TextureFormat.RGB24, false); t.SetPixels32(px); Directory.CreateDirectory(Path.GetDirectoryName(Tex)); File.WriteAllBytes(Tex, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(Tex);
            var im = (TextureImporter)AssetImporter.GetAtPath(Tex); im.sRGBTexture = true; im.mipmapEnabled = true; im.wrapMode = TextureWrapMode.Clamp; im.maxTextureSize = 512; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = im.maxTextureSize, format = TextureImporterFormat.ASTC_6x6 }); im.SaveAndReimport();
            return log + Install();
        }

        private static Mesh Light()
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float fw = FrontPx / (float)Px, sw = SidePx / (float)Px, deep = Low + 0.02f - Back;
            Vector2 F(Vector3 v) => new Vector2((0.5f - v.x / W) * fw, v.y / H); Vector2 S(Vector3 v) => new Vector2(fw + Mathf.Clamp((v.z - Back + 0.005f) / deep, 0.01f, 0.99f) * sw, v.y / H);
            // seen from the side with the front to the right
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, System.Func<Vector3, Vector2> at) { int n = p.Count; foreach (Vector3 v in new[] { a, b, c, d }) { p.Add(v); uv.Add(at(v)); } tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
            float x = W * 0.5f; void Front(float y0, float z0, float y1, float z1) => Quad(V(x, y0, z0), V(x, y1, z1), V(-x, y1, z1), V(-x, y0, z0), F);
            Front(0, Low, Shelf, Low); Front(Shelf, Low, Screen0, Mid); Front(Screen0, Mid, Screen1, Lean); Front(Screen1, Head, H, Head); Vector2 dark = new Vector2(fw * 0.5f, 0.995f); Quad(V(x, H, Head), V(x, H, Back), V(-x, H, Back), V(-x, H, Head), v => dark); Quad(V(x, Screen1, Lean), V(x, Screen1, Head), V(-x, Screen1, Head), V(-x, Screen1, Lean), v => new Vector2(fw * 0.5f, 0.81f));
            foreach (float s in new[] { x, -x }) foreach (var b in new[] { (0f, Shelf, Low, Low), (Shelf, Screen0, Low, Mid), (Screen0, Screen1, Mid, Lean), (Screen1, H, Head, Head) }) { Vector3 a = V(s, b.Item1, Back), c = V(s, b.Item2, Back), d = V(s, b.Item2, b.Item4), e = V(s, b.Item1, b.Item3); if (s > 0) Quad(a, c, d, e, S); else Quad(e, d, c, a, S); }
            var m = new Mesh { name = "Neon Atm" }; m.SetVertices(p); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        public static string Install()
        {
            Mesh made = Light(), mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAt); if (mesh == null) AssetDatabase.CreateAsset(mesh = made, MeshAt); else { EditorUtility.CopySerialized(made, mesh); EditorUtility.SetDirty(mesh); }
            Material Load(string name, string shader) { var m = AssetDatabase.LoadAssetAtPath<Material>(Mat + name + ".mat"); if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), Mat + name + ".mat"); EditorUtility.SetDirty(m); return m; }
            Material mat = Load("Atm", "Neon/Backdrop"); mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex)); mat.renderQueue = 2000; Material scrap = Load("Atm Scrap", "Neon/Character"); scrap.SetColor("_BaseColor", new Color(0.20f, 0.21f, 0.42f));
            GameObject root = PrefabUtility.LoadPrefabContents(Prefab); int off = 0; foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) if (r.name != "Neon Atm") { r.enabled = false; off++; }
            Transform old = root.transform.Find("Neon Atm"); if (old != null) Object.DestroyImmediate(old.gameObject); var go = new GameObject("Neon Atm", typeof(MeshFilter), typeof(MeshRenderer)); go.layer = root.layer; go.transform.SetParent(root.transform, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; PrefabUtility.SaveAsPrefabAsset(root, Prefab); PrefabUtility.UnloadPrefabContents(root);
            root = PrefabUtility.LoadPrefabContents(Broken); int parts = 0; foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true)) { if (r.sharedMaterials.All(m => m == null || m.name == "Atm Scrap")) continue; r.sharedMaterials = r.sharedMaterials.Select(m => scrap).ToArray(); parts++; } PrefabUtility.SaveAsPrefabAsset(root, Broken); PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets(); return $"installed, {off} old renderers off, {parts} broken parts painted";
        }
    }
}
