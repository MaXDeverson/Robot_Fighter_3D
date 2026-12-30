using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Studio
{
    /// <summary>The burning barrel that can be smashed in the levels: same shape and same paint as the barrels in the backdrops (Props.Barrel), lit by the game. Its broken parts keep their old mesh and get the same paint.</summary>
    public static class Drum
    {
        private const float Size = 1.247f, Wall = 0.287f, Coals = 0.72f; private const int Px = 512, Wide = 1024, Sides = 26; // Size: the barrel of the game is 1.10 high, the painted one 0.88
        private const string Prefab = "Assets/_Prefabs/BeatEmUp/Props/DrumBarrel.prefab", Broken = "Assets/_Prefabs/BeatEmUp/Props/DrumBarrelDestroyed.prefab", OldTex = "Assets/Art/Textures/BeatEmUp/DrumBarrel_D.png";
        private const string Tex = "Assets/Art/Textures/Neon/Things/drum.png", ScrapTex = "Assets/Art/Textures/Neon/Things/drum_scrap.png", MeshAt = "Assets/Art/Models/Environment/Neon Drum.asset", Mat = "Assets/Art/Materials/Neon/", SpotTex = "Assets/Art/Textures/Neon/Things/drum_shadow.png", Quad = "Assets/Art/Models/BeatEmUp/Player/Quad.FBX";
        // radius, height from below to above: the outside of Props.Barrel with an open top
        private static readonly Vector2[] Outside = { new Vector2(0.300f, 0f), new Vector2(0.300f, 0.012f), new Vector2(0.292f, 0.028f), new Vector2(0.287f, 0.034f), new Vector2(0.287f, 0.285f), new Vector2(0.299f, 0.297f), new Vector2(0.299f, 0.306f), new Vector2(0.287f, 0.318f), new Vector2(0.287f, 0.565f), new Vector2(0.299f, 0.577f), new Vector2(0.299f, 0.586f), new Vector2(0.287f, 0.598f), new Vector2(0.287f, 0.850f), new Vector2(0.300f, 0.866f), new Vector2(0.298f, 0.880f), new Vector2(0.284f, 0.882f) };
        private static readonly Vector2[] Inside = { new Vector2(0.284f, 0.882f), new Vector2(0.274f, 0.872f), new Vector2(0.274f, Coals) };
        private const float SideLow = 0.45f, Low = 0.25f, High = 0.882f;   // the texture: the side above SideLow, coals and the inside below Low

        // ------------------------------------------------------------------------------------------------ paint

        /// <summary>Colour of the outside; turn = 0..1 around the barrel from the front (turned a little, the bluer side is seen), y = height in the metres of the studio.</summary>
        private static Color Side(in Surface paint, float turn, float y)
        {
            const float round = 2 * Mathf.PI * Wall; float g = Mathf.Repeat(turn - 0.11f, 1) * round; float3 c = Trace.Flat(paint, new float2(g, y)); const float seam = 0.045f; if (g < seam) c = math.lerp(Trace.Flat(paint, new float2(g + round, y)), c, math.smoothstep(0, seam, g));
            float edge = 1; foreach (float rib in new[] { 0.3015f, 0.5815f, 0.873f }) { float d = Mathf.Abs(y - rib); edge *= 1 + 0.22f * (1 - math.smoothstep(0.002f, 0.007f, d)); edge *= 1 - 0.34f * Bell(d, 0.018f, 0.012f); } edge *= Mathf.Lerp(0.55f, 1, Mathf.Clamp01(y / 0.06f));
            return Show(c * edge);
        }
        private static float Bell(float d, float at, float wide) { float t = (d - at) / wide; return Mathf.Exp(-t * t * 2); }
        // the lamps of the levels are strong
        private static Color Show(float3 c) { c *= 0.30f; float grey = math.dot(c, new float3(0.3f, 0.59f, 0.11f)); c = math.max(0, math.lerp(grey, c, 1.12f)); return new Color(Mathf.Pow(math.saturate(c.x), 1 / 2.2f), Mathf.Pow(math.saturate(c.y), 1 / 2.2f), Mathf.Pow(math.saturate(c.z), 1 / 2.2f)); }
        private static Surface Paint() { var k = new Kit(); return k.Surfs[k.Paint("2a5ab4", "6a2220", 0.36f, 0.25f, 0.66f, 0.3f)]; }

        private static Texture2D Read(string file) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(file)); return t; }
        private static void Write(string file, Color[] c, int wide, int size)
        {
            var t = new Texture2D(wide, Px, TextureFormat.RGB24, false); t.SetPixels(c); Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(file);
            var im = (TextureImporter)AssetImporter.GetAtPath(file); im.sRGBTexture = true; im.mipmapEnabled = true; im.wrapModeU = TextureWrapMode.Repeat; im.wrapModeV = TextureWrapMode.Clamp; im.maxTextureSize = size; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = im.maxTextureSize, format = TextureImporterFormat.ASTC_6x6 }); im.SaveAndReimport();
        }

        private static void PaintWhole()
        {
            Surface paint = Paint(); Texture2D old = Read(OldTex); var px = new Color[Wide * Px];
            for (int y = 0; y < Px; y++) for (int x = 0; x < Wide; x++)
            {
                float u = (x + 0.5f) / Wide, v = (y + 0.5f) / Px; Color c; if (v > SideLow - 0.02f) c = Side(paint, u, (v - SideLow) / (1 - SideLow) * High);
                else if (u < Low) c = old.GetPixelBilinear(Mathf.Lerp(0.755f, 0.99f, u / Low), Mathf.Lerp(0.765f, 0.99f, Mathf.Clamp01(v / Low)));
                else { c = Side(paint, u, 0.4f + v * 0.3f); float dim = Mathf.Lerp(0.30f, 0.62f, Mathf.Clamp01(v / Low)); c = Color.Lerp(c, new Color(0.45f, 0.22f, 0.12f), 0.75f) * dim; }
                c.a = 1; px[y * Wide + x] = c;
            }
            Object.DestroyImmediate(old); Write(Tex, px, Wide, 1024);
        }

        /// <summary>The broken parts use the picture of the old barrel: three bands of the wall, below v = 0.54, and the ribs, above 0.72. Inside, bottom and coals stay as they were.</summary>
        private static void PaintScrap()
        {
            Surface paint = Paint(); Texture2D old = Read(OldTex); var px = new Color[Px * Px];
            for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++)
            {
                float u = (x + 0.5f) / Px, v = (y + 0.5f) / Px, h = -1, turn = 0;
                if (v < 0.541f) { turn = (u - 0.02f) / 0.95f; h = v < 0.1925f ? 0.06f + (0.179f - v) / 0.150f * 0.29f : v < 0.3755f ? 0.40f + (0.362f - v) / 0.156f * 0.31f : 0.76f + (0.538f - v) / 0.149f * 0.28f; }
                else if (v > 0.717f && u < 0.742f) { turn = (u - 0.02f) / 0.71f; h = v < 0.845f ? 0.375f + (0.813f - v) * 0.6f : v < 0.922f ? 0.735f + (0.885f - v) * 0.6f : 1.07f + (0.956f - v); }
                Color c = old.GetPixel(x, y); c = new Color(c.r * c.a, c.g * c.a, c.b * c.a); if (h >= 0) c = Side(paint, -turn - 194f / 360f, h / Size); c.a = 1; px[y * Px + x] = c;
            }
            Object.DestroyImmediate(old); Write(ScrapTex, px, Px, 512);
        }

        // ------------------------------------------------------------------------------------------------ shape

        private static Mesh Body()
        {
            var p = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            void Turn(Vector2[] prof, System.Func<float, float, Vector2> at)
            {
                int m = prof.Length; Vector2 Out(Vector2 t) => new Vector2(t.y, -t.x).normalized; for (int i = 0; i + 1 < m; i++)
                {
                    Vector2 flat = Out(prof[i + 1] - prof[i]), a = Out(prof[i + 1] - prof[Mathf.Max(i - 1, 0)]), b = Out(prof[Mathf.Min(i + 2, m - 1)] - prof[i]); if (Vector2.Dot(a, flat) < 0.8f) a = flat; if (Vector2.Dot(b, flat) < 0.8f) b = flat; int first = p.Count;
                    for (int k = 0; k <= Sides; k++) { float t = k / (float)Sides, g = t * 2 * Mathf.PI; foreach (bool up in new[] { false, true }) { Vector2 q = prof[up ? i + 1 : i], n = up ? b : a; var way = new Vector3(-Mathf.Sin(g), 0, Mathf.Cos(g)); p.Add((way * q.x + Vector3.up * q.y) * Size); nr.Add(way * n.x + Vector3.up * n.y); uv.Add(at(t, q.y)); } }
                    for (int k = 0; k < Sides; k++) { int c = first + k * 2; tri.AddRange(new[] { c, c + 2, c + 3, c, c + 3, c + 1 }); }
                }
            }
            Turn(Outside, (t, y) => new Vector2(t, SideLow + y / High * (1 - SideLow))); Turn(Inside, (t, y) => new Vector2(Mathf.Lerp(Low + 0.02f, 0.98f, t), Mathf.Lerp(0.01f, Low - 0.02f, (y - Coals) / (High - Coals))));
            int mid = p.Count; p.Add(Vector3.up * Coals * Size); nr.Add(Vector3.up); uv.Add(Vector2.one * Low * 0.5f); for (int k = 0; k <= Sides; k++) { float g = k * 2 * Mathf.PI / Sides; var way = new Vector3(-Mathf.Sin(g), 0, Mathf.Cos(g)); p.Add((way * 0.274f + Vector3.up * Coals) * Size); nr.Add(Vector3.up); uv.Add(new Vector2(0.5f + way.x * 0.47f, 0.5f + way.z * 0.47f) * Low); if (k < Sides) tri.AddRange(new[] { mid, mid + 2 + k, mid + 1 + k }); }
            // front faces look along their normals
            for (int i = 0; i < tri.Count; i += 3) { Vector3 a = p[tri[i]], n = Vector3.Cross(p[tri[i + 1]] - a, p[tri[i + 2]] - a); if (Vector3.Dot(n, nr[tri[i]] + nr[tri[i + 1]] + nr[tri[i + 2]]) < 0) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]); }
            var made = new Mesh { name = "Neon Drum" }; made.SetVertices(p); made.SetNormals(nr); made.SetUVs(0, uv); made.SetTriangles(tri, 0); made.RecalculateTangents(); made.RecalculateBounds(); return made;
        }

        private static Material Load(string name, string tex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mat + name + ".mat"); if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Neon/Character")), Mat + name + ".mat"); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); m.SetFloat("_SpecStrength", 0.30f); m.SetFloat("_RampSmooth", 0.42f); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>The game has no shadow maps: a dark spot under the barrel and its image in the wet street show that it stands on the ground.</summary>
        public static string Ground()
        {
            const int px = 128; const float wide = 1.5f; var t = new Texture2D(px, px, TextureFormat.RGBA32, false); // wide: metres of the spot, the foot of the barrel covers half of it
            for (int y = 0; y < px; y++) for (int x = 0; x < px; x++) { float r = new Vector2(x + 0.5f - px / 2f, y + 0.5f - px / 2f).magnitude / (px / 2f); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(1 - Mathf.Clamp01((r - 0.46f) / 0.52f), 2.4f))); }
            File.WriteAllBytes(SpotTex, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(SpotTex);
            var im = (TextureImporter)AssetImporter.GetAtPath(SpotTex); im.alphaIsTransparency = true; im.wrapMode = TextureWrapMode.Clamp; im.maxTextureSize = px; im.SaveAndReimport();

            Material spot = Get("Drum Shadow", "Legacy Shaders/Particles/Alpha Blended"), mirror = Get("Drum Mirror", "Neon/Street Mirror");
            spot.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpotTex)); spot.SetColor("_TintColor", new Color(0, 0, 0, 0.42f)); mirror.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex)); EditorUtility.SetDirty(spot); EditorUtility.SetDirty(mirror);

            GameObject root = PrefabUtility.LoadPrefabContents(Prefab);
            Transform s = Child(root, "Contact Shadow", AssetDatabase.LoadAllAssetsAtPath(Quad).OfType<Mesh>().First(), spot); s.localPosition = Vector3.up * 0.02f; s.localScale = Vector3.one * wide;
            Child(root, "Street Mirror", AssetDatabase.LoadAssetAtPath<Mesh>(MeshAt), mirror);
            PrefabUtility.SaveAsPrefabAsset(root, Prefab); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets(); return "shadow and mirror image are in the prefab";
        }

        private static Material Get(string name, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mat + name + ".mat"); if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), Mat + name + ".mat"); return m;
        }

        private static Transform Child(GameObject root, string name, Mesh mesh, Material m)
        {
            Transform t = root.transform.Find(name); if (t == null) { t = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(root.transform, false); }
            t.gameObject.layer = root.layer; t.GetComponent<MeshFilter>().sharedMesh = mesh; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return t;
        }

        /// <summary>Paints the barrel and its parts, builds the mesh and puts everything into the prefabs of the game.</summary>
        public static string Make()
        {
            PaintWhole(); PaintScrap(); Mesh made = Body(), mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAt); if (mesh == null) AssetDatabase.CreateAsset(mesh = made, MeshAt); else { EditorUtility.CopySerialized(made, mesh); EditorUtility.SetDirty(mesh); }
            Material whole = Load("Drum", Tex), scrap = Load("Drum Scrap", ScrapTex);
            GameObject root = PrefabUtility.LoadPrefabContents(Prefab); root.GetComponent<MeshFilter>().sharedMesh = mesh; root.GetComponent<MeshRenderer>().sharedMaterial = whole; PrefabUtility.SaveAsPrefabAsset(root, Prefab); PrefabUtility.UnloadPrefabContents(root);
            root = PrefabUtility.LoadPrefabContents(Broken); int parts = 0; foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(m => scrap).ToArray(); parts++; } PrefabUtility.SaveAsPrefabAsset(root, Broken); PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets(); Ground(); return $"mesh {mesh.vertexCount} vertices, {mesh.triangles.Length / 3} triangles, {parts} broken parts painted";
        }
    }
}
