using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Studio
{
    /// <summary>A set in the studio: shapes, surfaces and lamps (space of the studio, see Tracer).</summary>
    public sealed class Kit
    {
        public readonly List<Tri> Tris = new List<Tri>(); public readonly List<Skin> Skins = new List<Skin>(); public readonly List<Surface> Surfs = new List<Surface>();
        public readonly List<Lamp> Lamps = new List<Lamp>(); public readonly List<Print> Prints = new List<Print>(); public readonly List<Pic> Pics = new List<Pic>(); public readonly List<Color32[]> Pixels = new List<Color32[]>();
        /// <summary>Every new shape and lamp goes through this.</summary>
        public Matrix4x4 At = Matrix4x4.identity;
        public Sky Sky = new Sky { Top = Lin("241a48") * 0.5f, Side = Lin("3a2358") * 0.5f, Low = Lin("120a1e") * 0.4f, Front = Lin("2a1c48") * 0.35f };
        private readonly Dictionary<string, int> _files = new Dictionary<string, int>(); private int _all; private System.Random _dice = new System.Random(7);

        public void Dice(int seed) => _dice = new System.Random(seed);
        public float Rnd(float a, float b) => a + (float)_dice.NextDouble() * (b - a);
        public static float3 Lin(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return Lin(c); }
        public static float3 Lin(Color c) => new float3(Mathf.Pow(c.r, 2.2f), Mathf.Pow(c.g, 2.2f), Mathf.Pow(c.b, 2.2f));
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ------------------------------------------------------------------------------------------------ surfaces

        public int Add(Surface s) { if (s.Scale == 0) s.Scale = 1; Surfs.Add(s); return Surfs.Count - 1; }
        private Surface New(Pattern k, string a, string b, float rough) => new Surface { Kind = k, A = Lin(a), B = Lin(b), Rough = rough, Spec = 1, Scale = 1, Tex = -1, TexN = -1, TexM = -1 };
        public int Plain(string hex, float rough = 0.6f, float metal = 0, float wear = 0.3f, float bump = 0.3f, float spec = 1) { var s = New(Pattern.Plain, hex, hex, rough); s.Metal = metal; s.Wear = wear; s.Bump = bump; s.Spec = spec; return Add(s); }
        public int Brick(string a, string b, float wear = 0.5f, float joint = 0.3f, params Print[] prints) { var s = New(Pattern.Brick, a, b, 0.82f); s.P = new float4(0.235f, 0.078f, joint, 0.35f); s.Wear = wear; s.Bump = 1; return Printed(s, prints); }
        /// <summary>cover: 0 = bare bricks, 1 = whole coat.</summary>
        public int Plaster(string coat, string a, string b, float cover = 0.8f, float wear = 0.6f, params Print[] prints) { var s = New(Pattern.Plaster, a, b, 0.85f); s.Glow = Lin(coat); s.P = new float4(0.235f, 0.078f, 0.3f, Mathf.Lerp(0.72f, 0.28f, cover)); s.Wear = wear; s.Bump = 1; return Printed(s, prints); }
        public int Concrete(string a, string b, float wear = 0.5f, float slabW = 0, float slabH = 1, params Print[] prints) { var s = New(Pattern.Concrete, a, b, 0.8f); s.P = new float4(slabW, slabH, 0, 0); s.Wear = wear; s.Bump = 1; return Printed(s, prints); }
        public int Paint(string a, string rust = "4a2413", float rough = 0.45f, float metal = 0.1f, float wear = 0.45f, float low = 0, params Print[] prints) { var s = New(Pattern.Paint, a, rust, rough); s.Metal = metal; s.Wear = wear; s.Bump = 1; s.P.w = low; return Printed(s, prints); }
        public int Planks(string a, string b, float wide = 0.12f, float len = 2f, bool upright = false, float wear = 0.6f, params Print[] prints) { var s = New(Pattern.Planks, a, b, 0.75f); s.P = new float4(wide, len, upright ? 1 : 0, 0); s.Wear = wear; s.Bump = 1; return Printed(s, prints); }
        public int Tiles(string a, string b, float w = 0.2f, float h = 0.1f, float rough = 0.25f, float wear = 0.4f, params Print[] prints) { var s = New(Pattern.Tiles, a, b, rough); s.P = new float4(w, h, 0, 0); s.Wear = wear; s.Bump = 1; return Printed(s, prints); }
        public int Windows(string wall, string pane, float w, float h, float lit, float glow, int seed) { var s = New(Pattern.Windows, wall, pane, 0.8f); s.P = new float4(w, h, lit, seed); s.Glow = glow; return Add(s); }
        public int Shelves(float row, float item, float glow) { var s = New(Pattern.Shelves, "ffffff", "ffffff", 0.7f); s.P = new float4(row, item, 0, 0); s.Glow = glow; return Add(s); }
        public int Asphalt(string a, float rough = 0.5f, float wet = 1) { var s = New(Pattern.Asphalt, a, a, rough); s.Wear = wet; s.Bump = 0.7f; return Add(s); }
        public int Cloth(string a, string b = null, float stripe = 0, float wear = 0.4f, params Print[] prints) { var s = New(Pattern.Cloth, a, b ?? a, 0.9f); s.P = new float4(stripe, 0, 0, 0); s.Wear = wear; s.Bump = 0.7f; s.Spec = 0.4f; return Printed(s, prints); }
        public int Roof(string a, string b, float w = 0.2f, float h = 0.16f) { var s = New(Pattern.Roof, a, b, 0.85f); s.P = new float4(w, h, 0, 0); s.Bump = 1; return Add(s); }
        /// <summary>A surface that shines by itself; lamp = its light is given by lamps of the set, round = darker towards the outline (paper lantern).</summary>
        public int Shine(string hex, float power, bool lamp = true, float round = 0) { var s = New(Pattern.Plain, "050505", "050505", 0.9f); s.Glow = Lin(hex) * power; s.Lamp = lamp ? 1 : 0; s.Wear = round; return Add(s); }
        /// <summary>A picture with holes where it is transparent.</summary>
        public int Picture(string file, string tint = "ffffff", float glow = 0, float rough = 0.7f, bool lamp = false) { var s = New(Pattern.Picture, tint, tint, rough); s.Tex = Load(file); s.Glow = Lin(tint) * glow; s.See = 2; s.Lamp = lamp ? 1 : 0; return Add(s); }
        private int Printed(Surface s, Print[] p) { if (p != null && p.Length > 0) { s.Print = Prints.Count; s.Prints = p.Length; Prints.AddRange(p); } return Add(s); }
        public Print Put(string file, float x, float y, float w, float h = 0, float wear = 0, float glow = 0) { int t = Load(file); if (h <= 0) h = w * Pics[t].H / Pics[t].W; return new Print { Tex = t, Rect = new float4(x - w * 0.5f, y - h * 0.5f, w, h), Wear = wear, Glow = glow }; }

        public int Load(string file, int max = 4096)
        {
            string key = file + "@" + max; if (_files.TryGetValue(key, out int id)) return id; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); if (!File.Exists(file)) throw new FileNotFoundException(file); t.LoadImage(File.ReadAllBytes(file)); id = Load(t, max); UnityEngine.Object.DestroyImmediate(t); return _files[key] = id;
        }

        /// <summary>Any texture of the project, scaled down if necessary.</summary>
        public int Load(Texture t, int max)
        {
            int w = t.width, h = t.height; while (w > max || h > max) { w /= 2; h /= 2; } Color32[] px;
            if (t is Texture2D r && r.isReadable && w == t.width) px = r.GetPixels32();
            else
            {
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); t.filterMode = FilterMode.Bilinear; Texture from = t; var chain = new List<RenderTexture>();
                for (int k = t.width / 2; k > w; k /= 2) { var s = RenderTexture.GetTemporary(k, Math.Max(1, t.height * k / t.width), 0, RenderTextureFormat.ARGB32); Graphics.Blit(from, s); chain.Add(s); from = s; }
                Graphics.Blit(from, rt); var old = RenderTexture.active; RenderTexture.active = rt; var c = new Texture2D(w, h, TextureFormat.RGBA32, false, true); c.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old; px = c.GetPixels32(); UnityEngine.Object.DestroyImmediate(c); RenderTexture.ReleaseTemporary(rt); chain.ForEach(RenderTexture.ReleaseTemporary);
            }
            Pics.Add(new Pic { At = _all, W = w, H = h }); Pixels.Add(px); _all += px.Length; return Pics.Count - 1;
        }

        // ------------------------------------------------------------------------------------------------ shapes

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ta, Vector2 tb, Vector2 tc, int s)
        {
            a = At.MultiplyPoint3x4(a); b = At.MultiplyPoint3x4(b); c = At.MultiplyPoint3x4(c); if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-16f) return;
            Tris.Add(new Tri { A = a, U = b - a, V = c - a }); Skins.Add(new Skin { Na = At.MultiplyVector(na).normalized, Nb = At.MultiplyVector(nb).normalized, Nc = At.MultiplyVector(nc).normalized, Ta = ta, Tb = tb, Tc = tc, Surf = s });
        }

        /// <summary>A flat face; texture coordinates in metres along the edges ab and ad, or 0..1 for pictures.</summary>
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int s, Rect? uv = null)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized; Rect r = uv ?? new Rect(0, 0, (b - a).magnitude, (d - a).magnitude); Vector2 ta = new Vector2(r.xMin, r.yMin), tb = new Vector2(r.xMax, r.yMin), tc = new Vector2(r.xMax, r.yMax), td = new Vector2(r.xMin, r.yMax);
            Tri(a, b, c, n, n, n, ta, tb, tc, s); Tri(a, c, d, n, n, n, ta, tc, td, s);
        }

        /// <summary>Upright rectangle that faces the viewer; its texture coordinates are its x and y, so prints lie where they are seen.</summary>
        public void Wall(float x0, float x1, float y0, float y1, float z, int s) => Face(V(x0, y0, z), V(x1, y0, z), V(x1, y1, z), V(x0, y1, z), s, Rect.MinMaxRect(x0, y0, x1, y1));
        public void Floor(float x0, float x1, float z0, float z1, float y, int s) => Face(V(x0, y, z1), V(x1, y, z1), V(x1, y, z0), V(x0, y, z0), s, Rect.MinMaxRect(x0, -z1, x1, -z0));
        /// <summary>A picture (0..1) in the plane of the viewer.</summary>
        public void Card(float x, float y, float z, float w, float h, int s, float turn = 0) { var o = At; At = o * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(0, 0, turn), Vector3.one); w *= 0.5f; h *= 0.5f; Face(V(-w, -h, 0), V(w, -h, 0), V(w, h, 0), V(-w, h, 0), s, new Rect(0, 0, 1, 1)); At = o; }

        /// <summary>Box with rounded edges. Texture coordinates in metres of the object, so a turned box keeps its pattern.</summary>
        public void Box(float x, float y, float z, float w, float h, float d, int s, float edge = 0.008f)
        {
            Vector3 c = V(x, y, z), e = V(w, h, d) * 0.5f; edge = Mathf.Min(edge, Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.9f); Vector3 P(int sx, int sy, int sz, int ax) => c + V(sx * (e.x - (ax == 0 ? 0 : edge)), sy * (e.y - (ax == 1 ? 0 : edge)), sz * (e.z - (ax == 2 ? 0 : edge)));
            Vector3 N(int sx, int sy, int sz, int ax) => ax == 0 ? V(sx, 0, 0) : ax == 1 ? V(0, sy, 0) : V(0, 0, sz); Vector2 T(Vector3 p, int ax) => ax == 0 ? new Vector2(p.z, p.y) : ax == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
            void Q(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int ax) { Tri(a, b, cc, na, nb, nc, T(a, ax), T(b, ax), T(cc, ax), s); Tri(a, cc, dd, na, nc, nd, T(a, ax), T(cc, ax), T(dd, ax), s); }
            foreach (int k in new[] { -1, 1 })
            {
                Q(P(k, -1, -1, 0), P(k, 1, -1, 0), P(k, 1, 1, 0), P(k, -1, 1, 0), V(k, 0, 0), V(k, 0, 0), V(k, 0, 0), V(k, 0, 0), 0); Q(P(-1, k, -1, 1), P(1, k, -1, 1), P(1, k, 1, 1), P(-1, k, 1, 1), V(0, k, 0), V(0, k, 0), V(0, k, 0), V(0, k, 0), 1); Q(P(-1, -1, k, 2), P(1, -1, k, 2), P(1, 1, k, 2), P(-1, 1, k, 2), V(0, 0, k), V(0, 0, k), V(0, 0, k), V(0, 0, k), 2);
                foreach (int m in new[] { -1, 1 })
                {
                    Q(P(-1, k, m, 1), P(1, k, m, 1), P(1, k, m, 2), P(-1, k, m, 2), N(0, k, m, 1), N(0, k, m, 1), N(0, k, m, 2), N(0, k, m, 2), 2); Q(P(k, -1, m, 0), P(k, 1, m, 0), P(k, 1, m, 2), P(k, -1, m, 2), N(k, 0, m, 0), N(k, 0, m, 0), N(k, 0, m, 2), N(k, 0, m, 2), 2); Q(P(k, m, -1, 0), P(k, m, 1, 0), P(k, m, 1, 1), P(k, m, -1, 1), N(k, m, 0, 0), N(k, m, 0, 0), N(k, m, 0, 1), N(k, m, 0, 1), 0);
                    foreach (int q in new[] { -1, 1 }) { Vector3 a = P(k, m, q, 0), b = P(k, m, q, 1), g = P(k, m, q, 2); Tri(a, b, g, N(k, m, q, 0), N(k, m, q, 1), N(k, m, q, 2), T(a, 2), T(b, 2), T(g, 2), s); }
                }
            }
        }
        /// <summary>Box given by its lower middle point.</summary>
        public void Block(float x, float y, float z, float w, float h, float d, int s, float edge = 0.008f) => Box(x, y + h * 0.5f, z, w, h, d, s, edge);

        public void Tube(IList<Vector3> path, float r, int s, int n = 10, bool caps = true, bool loop = false) => Tube(path, i => r, s, n, caps, loop);
        public void Tube(IList<Vector3> path, Func<int, float> r, int s, int n = 10, bool caps = true, bool loop = false)
        {
            int m = path.Count; Vector3 side = Vector3.zero; Vector3[] old = null, oldN = null; float along = 0; int last = loop ? m : m - 1;
            for (int i = 0; i <= last; i++)
            {
                Vector3 p = path[i % m], t = loop ? path[(i + 1) % m] - path[(i - 1 + m) % m] : path[Mathf.Min(i + 1, m - 1)] - path[Mathf.Max(i - 1, 0)]; t.Normalize(); if (i == 0) { side = Vector3.Cross(t, Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right).normalized; } else { side = (side - t * Vector3.Dot(side, t)).normalized; along += (p - path[i - 1]).magnitude; }
                Vector3 up = Vector3.Cross(t, side); float q = r(i % m); var ring = new Vector3[n + 1]; var norm = new Vector3[n + 1]; for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2 / n; norm[k] = side * Mathf.Cos(a) + up * Mathf.Sin(a); ring[k] = p + norm[k] * q; }
                if (old != null) { float v0 = along - (p - path[i - 1]).magnitude; for (int k = 0; k < n; k++) { float u0 = k * 2 * Mathf.PI * q / n, u1 = (k + 1) * 2 * Mathf.PI * q / n; Tri(old[k], old[k + 1], ring[k + 1], oldN[k], oldN[k + 1], norm[k + 1], new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, along), s); Tri(old[k], ring[k + 1], ring[k], oldN[k], norm[k + 1], norm[k], new Vector2(u0, v0), new Vector2(u1, along), new Vector2(u0, along), s); } }
                if (caps && !loop && (i == 0 || i == last)) for (int k = 0; k < n; k++) { Vector3 g = i == 0 ? -t : t; Tri(p, ring[k], ring[k + 1], g, g, g, Vector2.zero, norm[k] * q, norm[k + 1] * q, s); }
                old = ring; oldN = norm;
            }
        }
        public void Rod(Vector3 a, Vector3 b, float r, int s, int n = 12) => Tube(new[] { a, b }, r, s, n);
        /// <summary>Hanging cable.</summary>
        public void Cable(Vector3 a, Vector3 b, float sag, float r, int s) { var p = new Vector3[17]; for (int i = 0; i < 17; i++) { float t = i / 16f; p[i] = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); } Tube(p, r, s, 6, false); }

        /// <summary>Turned body: profile = radius, height from below to above.</summary>
        public void Lathe(Vector3 at, IList<Vector2> prof, int s, int n = 28)
        {
            int m = prof.Count; var nr = new Vector2[m]; for (int i = 0; i < m; i++) { Vector2 t = prof[Mathf.Min(i + 1, m - 1)] - prof[Mathf.Max(i - 1, 0)]; nr[i] = new Vector2(t.y, -t.x).normalized; } float v = 0;
            for (int i = 0; i + 1 < m; i++)
            {
                float len = (prof[i + 1] - prof[i]).magnitude; Vector2 flat = prof[i + 1] - prof[i]; flat = new Vector2(flat.y, -flat.x).normalized; Vector2 n0 = Vector2.Dot(nr[i], flat) > 0.8f ? nr[i] : flat, n1 = Vector2.Dot(nr[i + 1], flat) > 0.8f ? nr[i + 1] : flat;
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2 / n, b = (k + 1) * Mathf.PI * 2 / n; Vector3 P(float g, Vector2 q) => at + V(Mathf.Sin(g) * q.x, q.y, Mathf.Cos(g) * q.x); Vector3 M(float g, Vector2 q) => V(Mathf.Sin(g) * q.x, q.y, Mathf.Cos(g) * q.x); float rr = Mathf.Max(prof[i].x, prof[i + 1].x); Vector2 T(float g, float y) => new Vector2(g * rr, y);
                    Tri(P(a, prof[i]), P(b, prof[i]), P(b, prof[i + 1]), M(a, n0), M(b, n0), M(b, n1), T(a, v), T(b, v), T(b, v + len), s); Tri(P(a, prof[i]), P(b, prof[i + 1]), P(a, prof[i + 1]), M(a, n0), M(b, n1), M(a, n1), T(a, v), T(b, v + len), T(a, v + len), s);
                }
                v += len;
            }
        }
        public void Lathe(float x, float y, float z, int s, params float[] rh) { var p = new List<Vector2>(); for (int i = 0; i + 1 < rh.Length; i += 2) p.Add(new Vector2(rh[i], rh[i + 1])); Lathe(V(x, y, z), p, s); }

        /// <summary>A curved sheet: f(u, v) with u, v = 0..1; texture coordinates in metres (size) or 0..1.</summary>
        public void Sheet(Func<float, float, Vector3> f, int nu, int nv, int s, Vector2 size)
        {
            Vector3 N(float u, float v) { const float e = 0.004f; return Vector3.Cross((f(Mathf.Min(1, u + e), v) - f(Mathf.Max(0, u - e), v)) * 1000, (f(u, Mathf.Min(1, v + e)) - f(u, Mathf.Max(0, v - e))) * 1000).normalized; }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { float u0 = i / (float)nu, u1 = (i + 1f) / nu, v0 = j / (float)nv, v1 = (j + 1f) / nv; Vector3 a = f(u0, v0), b = f(u1, v0), c = f(u1, v1), d = f(u0, v1), na = N(u0, v0), nb = N(u1, v0), nc = N(u1, v1), nd = N(u0, v1); Vector2 T(float u, float v) => new Vector2(u * size.x, v * size.y); Tri(a, b, c, na, nb, nc, T(u0, v0), T(u1, v0), T(u1, v1), s); Tri(a, c, d, na, nc, nd, T(u0, v0), T(u1, v1), T(u0, v1), s); }
        }

        /// <summary>Lumpy ball: rubbish bags, bushes, stones.</summary>
        public void Blob(float x, float y, float z, float w, float h, float d, int s, float lump = 0.18f, float freq = 3f, int seed = 0, int n = 26)
        {
            Sheet((u, v) => { float a = -u * Mathf.PI * 2, b = (v - 0.5f) * Mathf.PI; Vector3 q = V(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a)); float k = 1 + (Brush.Fbm(q * freq + Vector3.one * (seed * 7.3f + 3), 4) - 0.5f) * 2 * lump + (Brush.Ridge(q * freq * 1.7f + Vector3.one * (seed * 3.1f), 2) - 0.6f) * lump * 0.6f; return V(x + q.x * w * 0.5f * k, y + q.y * h * 0.5f * k, z + q.z * d * 0.5f * k); }, n * 2, n, s, new Vector2((w + d) * 1.5f, h * 1.5f));
        }

        // ------------------------------------------------------------------------------------------------ lamps

        private float3 L(Vector3 p) => At.MultiplyPoint3x4(p); private float3 D(Vector3 p) => At.MultiplyVector(p); private static float Lum(float3 c) => math.dot(c, new float3(0.3f, 0.59f, 0.11f)) + 0.02f * math.cmax(c);
        /// <summary>Glass tube with light. boost: how much more light it sends out than a real one of that brightness.</summary>
        public void Neon(IList<Vector3> path, string hex, float power = 9, float r = 0.014f, float boost = 2.2f, bool loop = false)
        {
            Tube(path, r, Shine(hex, power), 8, true, loop); int n = loop ? path.Count : path.Count - 1; for (int i = 0; i < n; i++) Line(path[i], path[(i + 1) % path.Count], Lin(hex) * (power * 2 * r * boost), r);
        }
        public void Line(Vector3 a, Vector3 b, float3 power, float r) { float3 u = D(b - a); Lamps.Add(new Lamp { Kind = LampKind.Line, P = L(a), U = u, Power = power, Size = r, Weight = Lum(power) * math.length(u) }); }
        /// <summary>Light of a shining rectangle (window, screen, sign). u, v = half edges; it shines along n.</summary>
        public void Panel(Vector3 p, Vector3 u, Vector3 v, Vector3 n, float3 power) { float3 a = D(u), b = D(v); Lamps.Add(new Lamp { Kind = LampKind.Rect, P = L(p), U = a, V = b, N = math.normalize(D(n)), Power = power, Size = math.length(a) + math.length(b), Weight = Lum(power) * 4 * math.length(a) * math.length(b) }); }
        public void Spot(Vector3 p, Vector3 dir, float angle, string hex, float power, float size = 0.05f) { float3 w = Lin(hex) * power; Lamps.Add(new Lamp { Kind = LampKind.Spot, P = L(p), N = math.normalize(D(dir)), Power = w, Size = size, Cone = Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad), Weight = Lum(w) }); }
        /// <summary>from = where the light comes from.</summary>
        public void Sun(Vector3 from, string hex, float power, float soft = 0.06f) { float3 w = Lin(hex) * power; Lamps.Add(new Lamp { Kind = LampKind.Sun, N = math.normalize(D(from)), Power = w, Size = soft, Weight = Lum(w) }); }

        // ------------------------------------------------------------------------------------------------ models of the project

        /// <summary>How often the triangles of models are divided and rounded: for pictures from near by.</summary>
        public int Round = 0;
        private struct Knot { public Vector3 P, N, W; public Vector2 T; } // W: common normal of everything that meets in this point
        private static Knot Between(in Knot a, in Knot b)
        {
            Vector3 p = (a.P + b.P) * 0.5f, move = (a.W * Vector3.Dot(p - a.P, a.W) + b.W * Vector3.Dot(p - b.P, b.W)) * -0.375f; float most = Vector3.Distance(a.P, b.P) * 0.12f; if (Vector3.Dot(a.W, b.W) < 0.1f) move = Vector3.zero;
            return new Knot { P = p + Vector3.ClampMagnitude(move, most), N = (a.N + b.N).normalized, W = (a.W + b.W).normalized, T = (a.T + b.T) * 0.5f };
        }
        private void Rounded(in Knot a, in Knot b, in Knot c, int id, int level)
        {
            if (level == 0) { Tri(a.P, b.P, c.P, a.N, b.N, c.N, a.T, b.T, c.T, id); return; }
            Knot x = Between(a, b), y = Between(b, c), z = Between(c, a); level--; Rounded(a, x, z, id, level); Rounded(x, b, y, id, level); Rounded(z, y, c, id, level); Rounded(x, y, z, id, level);
        }

        /// <summary>A mesh of the project. The studio is mirrored against Unity, hence x is turned round.</summary>
        public void Model(Mesh mesh, Matrix4x4 place, Func<int, int> surf)
        {
            Matrix4x4 m = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * place;
            using (var all = MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                var d = all[0]; int n = d.vertexCount; using (var p = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp)) using (var q = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp)) using (var t = new Unity.Collections.NativeArray<Vector2>(n, Unity.Collections.Allocator.Temp))
                {
                    d.GetVertices(p); d.GetNormals(q); if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, t);
                    Knot[] knots = null; if (Round > 0)
                    {
                        knots = new Knot[n]; var sum = new Dictionary<Vector3Int, Vector3>(n); Vector3Int Key(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 20000), Mathf.RoundToInt(v.y * 20000), Mathf.RoundToInt(v.z * 20000));
                        for (int i = 0; i < n; i++) { knots[i] = new Knot { P = m.MultiplyPoint3x4(p[i]), N = m.MultiplyVector(q[i]).normalized, T = t[i] }; var key = Key(knots[i].P); sum.TryGetValue(key, out Vector3 v); sum[key] = v + knots[i].N; }
                        for (int i = 0; i < n; i++) { Vector3 v = sum[Key(knots[i].P)]; knots[i].W = v.magnitude > 0.3f ? v.normalized : Vector3.zero; }
                    }
                    for (int s = 0; s < d.subMeshCount; s++) { int id = surf(s);
 if (id < 0) continue; var sub = d.GetSubMesh(s); using (var ix = new Unity.Collections.NativeArray<int>(sub.indexCount, Unity.Collections.Allocator.Temp)) { d.GetIndices(ix, s); for (int i = 0; i + 2 < ix.Length; i += 3) { int a = ix[i], b = ix[i + 1], c = ix[i + 2]; if (knots != null) { Rounded(knots[a], knots[b], knots[c], id, Round); continue; } Tri(m.MultiplyPoint3x4(p[a]), m.MultiplyPoint3x4(p[b]), m.MultiplyPoint3x4(p[c]), m.MultiplyVector(q[a]), m.MultiplyVector(q[b]), m.MultiplyVector(q[c]), t[a], t[b], t[c], id); } } }
                }
            }
        }

        private readonly Dictionary<Material, int> _cast = new Dictionary<Material, int>();
        /// <summary>Surface for a material of the project (fighters with all their maps, everything else with its colour picture).</summary>
        public int Of(Material m, int size)
        {
            if (m == null) return Plain("555555"); if (_cast.TryGetValue(m, out int id)) return id; var s = New(Pattern.Fighter, "ffffff", "ffffff", 0.6f); s.Bump = 1; Texture b = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null; if (b == null && m.HasProperty("_MainTex")) b = m.GetTexture("_MainTex"); Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white; s.A = Lin(c); s.B = 0;
            if (b == null) { s.Kind = Pattern.Plain; return _cast[m] = Add(s); } string p = AssetDatabase.GetAssetPath(b); bool own = m.shader.name == "Neon/Fighter"; s.Tex = own ? Load(p, size) : Load(b, size);
            if (own) { string root = p.Substring(0, p.LastIndexOf('_')); int Map(string f, int most) => File.Exists(f) ? Load(f, most) : -1; s.TexN = Map(root + "_N.png", size); s.TexM = Map(root + "_M.png", Mathf.Min(1024, size)); s.B = 2.2f; } // a head made by hand has no normal map
            return _cast[m] = Add(s);
        }

        private readonly Dictionary<Material, int> _dim = new Dictionary<Material, int>();
        /// <summary>The same surface in dim light: people in the background.</summary>
        public int Dim(Material m, int size, float share) { if (_dim.TryGetValue(m, out int id)) return id; Surface s = Surfs[Of(m, size)]; s.A *= share; s.B = 0; return _dim[m] = Add(s); }

        /// <summary>Everything visible of an object, with its present pose.</summary>
        public void Actor(GameObject go, Matrix4x4 place, int size = 1024, Func<Renderer, int, int> surf = null)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue; Matrix4x4 w = place * go.transform.worldToLocalMatrix * r.transform.localToWorldMatrix; Material[] mats = r.sharedMaterials; int Which(int i) => surf != null ? surf(r, i) : Of(mats[Mathf.Min(i, mats.Length - 1)], size);
                if (r is SkinnedMeshRenderer s) { var mesh = new Mesh(); s.BakeMesh(mesh, true); Model(mesh, w, Which); UnityEngine.Object.DestroyImmediate(mesh); } else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null) Model(f.sharedMesh, w, Which);
            }
        }
    }
}
