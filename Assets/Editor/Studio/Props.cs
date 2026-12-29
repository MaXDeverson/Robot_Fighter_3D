using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Studio
{
    /// <summary>Things that stand and hang in the arenas.</summary>
    public static class Props
    {
        public const string Pics = "Assets/Editor/Studio/Pictures/";
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Runs in a moved and turned place.</summary>
        public static void In(this Kit k, float x, float y, float z, float yaw, Action what, float size = 1) { var o = k.At; k.At = o * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one * size); try { what(); } finally { k.At = o; } }

        // ------------------------------------------------------------------------------------------------ walls

        /// <summary>Wall with openings; their sides go back by "deep".</summary>
        public static void Openings(this Kit k, float x0, float x1, float y0, float y1, float z, int s, float deep, params Rect[] holes)
        {
            var xs = new List<float> { x0, x1 }; var ys = new List<float> { y0, y1 }; foreach (Rect h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); ys.Add(h.yMin); ys.Add(h.yMax); } xs = xs.Where(v => v >= x0 && v <= x1).Distinct().OrderBy(v => v).ToList(); ys = ys.Where(v => v >= y0 && v <= y1).Distinct().OrderBy(v => v).ToList();
            for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < ys.Count; j++) { var c = new Vector2((xs[i] + xs[i + 1]) * 0.5f, (ys[j] + ys[j + 1]) * 0.5f); if (!holes.Any(h => h.Contains(c))) k.Wall(xs[i], xs[i + 1], ys[j], ys[j + 1], z, s); }
            foreach (Rect h in holes)
            {
                k.Face(V(h.xMin, h.yMin, z - deep), V(h.xMin, h.yMin, z), V(h.xMin, h.yMax, z), V(h.xMin, h.yMax, z - deep), s, Rect.MinMaxRect(z - deep, h.yMin, z, h.yMax)); k.Face(V(h.xMax, h.yMin, z), V(h.xMax, h.yMin, z - deep), V(h.xMax, h.yMax, z - deep), V(h.xMax, h.yMax, z), s, Rect.MinMaxRect(z - deep, h.yMin, z, h.yMax));
                k.Face(V(h.xMin, h.yMin, z), V(h.xMax, h.yMin, z), V(h.xMax, h.yMin, z - deep), V(h.xMin, h.yMin, z - deep), s, Rect.MinMaxRect(h.xMin, 0, h.xMax, deep)); k.Face(V(h.xMin, h.yMax, z - deep), V(h.xMax, h.yMax, z - deep), V(h.xMax, h.yMax, z), V(h.xMin, h.yMax, z), s, Rect.MinMaxRect(h.xMin, 0, h.xMax, deep));
            }
        }

        /// <summary>Window in an opening: frame, bars, sill, a room with light and a blind or curtains.</summary>
        public static void Window(this Kit k, Rect r, float z, int frame, string light, float power, int seed, int bars = 1)
        {
            float x = r.center.x, y = r.center.y, w = r.width, h = r.height, t = 0.05f; k.Box(x, r.yMin + t * 0.5f, z, w, t, 0.05f, frame); k.Box(x, r.yMax - t * 0.5f, z, w, t, 0.05f, frame); k.Box(r.xMin + t * 0.5f, y, z, t, h, 0.05f, frame); k.Box(r.xMax - t * 0.5f, y, z, t, h, 0.05f, frame); for (int i = 1; i <= bars; i++) k.Box(r.xMin + w * i / (bars + 1), y, z, 0.035f, h, 0.04f, frame); k.Box(x, y + h * 0.12f, z, w, 0.035f, 0.04f, frame);
            k.Box(x, r.yMin - 0.03f, z + 0.13f, w + 0.16f, 0.06f, 0.2f, frame, 0.012f); k.Dice(seed * 31 + 5);
            if (power <= 0) { k.Wall(r.xMin, r.xMax, r.yMin, r.yMax, z - 0.02f, k.Plain("0b0a14", 0.12f, 0, 0.1f, 0.02f, 1.6f)); return; }
            float back = z - 1.1f; int wall = k.Plain("c89a68", 0.9f, 0, 0.5f); k.Wall(r.xMin - 0.7f, r.xMax + 0.7f, r.yMin - 0.6f, r.yMax + 0.6f, back, wall); k.Floor(r.xMin - 0.7f, r.xMax + 0.7f, back, z - 0.05f, r.yMax + 0.35f, wall); int lamp = k.Shine(light, power * 6); k.Lathe(V(x + k.Rnd(-0.25f, 0.25f), r.yMax - 0.28f, z - 0.55f), new[] { new Vector2(0, 0), new Vector2(0.11f, 0.02f), new Vector2(0.13f, 0.1f), new Vector2(0.05f, 0.17f), new Vector2(0, 0.18f) }, lamp, 16);
            k.Line(V(x - 0.12f, r.yMax - 0.2f, z - 0.55f), V(x + 0.12f, r.yMax - 0.2f, z - 0.55f), Kit.Lin(light) * (power * 3.2f), 0.1f); k.Panel(V(x, y, z - 0.03f), V(w * 0.45f, 0, 0), V(0, h * 0.45f, 0), V(0, 0, 1), Kit.Lin(light) * (power * 0.32f));
            float kind = k.Rnd(0, 1); if (kind < 0.4f) { int slat = k.Plain("e0c8a0", 0.7f, 0, 0.2f, 0); int n = (int)(h * k.Rnd(0.35f, 0.8f) / 0.055f); for (int i = 0; i < n; i++) k.Box(x, r.yMax - 0.06f - i * 0.055f, z - 0.07f, w - 0.1f, 0.028f, 0.018f, slat, 0.002f); }
            else if (kind < 0.8f) { int c = k.Cloth(kind < 0.6f ? "b05a3a" : "7a4a8a"); foreach (int side in new[] { -1, 1 }) { float wd = w * k.Rnd(0.18f, 0.34f), edge = side < 0 ? r.xMin : r.xMax - wd; k.Sheet((u, v) => V(edge + u * wd, r.yMin + v * h, z - 0.1f + 0.022f * Mathf.Sin(u * 22 + side)), 24, 2, c, new Vector2(wd, h)); } }
            if (k.Rnd(0, 1) < 0.5f) k.Block(r.xMin + w * k.Rnd(0.2f, 0.8f), r.yMin, z - 0.6f, 0.3f, h * 0.42f, 0.2f, k.Plain("3a2418", 0.8f));
        }

        public static void Pipe(this Kit k, float x, float z, float y0, float y1, float r, int s, float step = 1.3f) { k.Rod(V(x, y0, z), V(x, y1, z), r, s, 16); for (float y = y0 + step * 0.6f; y < y1; y += step) { k.Rod(V(x, y - 0.035f, z), V(x, y + 0.035f, z), r * 1.22f, s, 16); k.Box(x, y, z - r * 1.2f, r * 3.4f, 0.04f, 0.03f, s, 0.004f); } }
        public static void PipeAcross(this Kit k, float x0, float x1, float y, float z, float r, int s, float step = 1.7f) { k.Rod(V(x0, y, z), V(x1, y, z), r, s, 16); for (float x = x0 + step * 0.4f; x < x1; x += step) k.Rod(V(x - 0.03f, y, z), V(x + 0.03f, y, z), r * 1.25f, s, 16); }

        /// <summary>Lamp with an enamel shade. arm = distance from the wall; 0 = it hangs on a cable of length "rope".</summary>
        public static void Shade(this Kit k, float x, float y, float z, string hex, float power, float arm = 0.35f, float rope = 0, float size = 1)
        {
            int metal = k.Paint("2a3038", "4a2413", 0.35f, 0.5f, 0.3f), inside = k.Plain("e8dcc8", 0.5f, 0, 0.1f, 0); float s = size; if (rope > 0) k.Rod(V(x, y + 0.2f * s, z), V(x, y + rope, z), 0.009f, metal, 6); else k.Tube(new[] { V(x, y + 0.10f, z - arm), V(x, y + 0.26f, z - arm + 0.04f), V(x, y + 0.36f, z - arm * 0.6f), V(x, y + 0.34f, z - arm * 0.2f), V(x, y + 0.2f, z) }, 0.014f, metal, 8);
            k.Lathe(x, y, z, metal, 0.27f * s, 0f, 0.262f * s, 0.012f * s, 0.20f * s, 0.075f * s, 0.10f * s, 0.12f * s, 0.055f * s, 0.15f * s, 0.05f * s, 0.21f * s, 0f, 0.215f * s); k.Lathe(x, y - 0.002f, z, inside, 0.262f * s, 0.004f, 0.192f * s, 0.068f * s, 0.09f * s, 0.11f * s, 0f, 0.115f * s);
            k.Lathe(x, y + 0.0f, z, k.Shine(hex, 26), 0f, -0.012f * s, 0.045f * s, 0.005f * s, 0.052f * s, 0.045f * s, 0.028f * s, 0.095f * s); k.Spot(V(x, y - 0.02f, z), V(0, -1, 0.0f), 128, hex, power, 0.05f * s); k.Line(V(x - 0.02f, y + 0.02f, z), V(x + 0.02f, y + 0.02f, z), Kit.Lin(hex) * (power * 0.4f), 0.04f);
        }

        /// <summary>Outdoor unit of an air conditioner.</summary>
        public static void AirCon(this Kit k, float x, float y, float z, float s = 1, string paint = "b8b4b0")
        {
            k.In(x, y, z, 0, () =>
            {
                int p = k.Paint(paint, "5a3218", 0.5f, 0, 0.35f), d = k.Plain("121216", 0.5f), m = k.Paint("6a6870", "5a3218", 0.4f, 0.5f, 0.4f); k.Box(0, 0.31f, 0, 0.86f, 0.62f, 0.32f, p, 0.018f); k.In(-0.13f, 0.31f, 0.16f, 0, () =>
                {
                    k.Sheet((u, v) => { float a = u * 6.2832f, r = 0.25f * v; return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.004f); }, 32, 1, d, Vector2.one); for (int i = 1; i <= 6; i++) { float r = 0.25f * i / 6; var c = Enumerable.Range(0, 28).Select(j => V(Mathf.Cos(j * 0.2244f) * r, Mathf.Sin(j * 0.2244f) * r, 0.016f)).ToArray(); k.Tube(c, 0.004f, m, 5, false, true); }
                    for (int i = 0; i < 6; i++) { float a = i * 1.0472f; k.Rod(V(0, 0, 0.018f), V(Mathf.Cos(a) * 0.25f, Mathf.Sin(a) * 0.25f, 0.018f), 0.004f, m, 5); float b = a + 0.3f; k.Tri(V(0, 0, 0.008f), V(Mathf.Cos(b) * 0.22f, Mathf.Sin(b) * 0.22f, 0.006f), V(Mathf.Cos(b + 0.5f) * 0.22f, Mathf.Sin(b + 0.5f) * 0.22f, 0.012f), Vector3.forward, Vector3.forward, Vector3.forward, default, default, default, m); } k.Lathe(V(0, -0.03f, 0.02f), new[] { new Vector2(0.03f, 0), new Vector2(0.03f, 0.06f) }, m, 10);
                });
                for (int i = 0; i < 9; i++) k.Box(0.29f, 0.12f + i * 0.046f, 0.162f, 0.2f, 0.012f, 0.012f, d, 0.002f); k.Box(-0.3f, -0.03f, -0.05f, 0.04f, 0.05f, 0.5f, m); k.Box(0.3f, -0.03f, -0.05f, 0.04f, 0.05f, 0.5f, m); k.Tube(new[] { V(0.43f, 0.12f, -0.02f), V(0.52f, 0.1f, -0.04f), V(0.54f, -0.2f, -0.08f), V(0.53f, -0.9f, -0.1f) }, 0.018f, k.Plain("8a8480", 0.7f), 8);
            }, s);
        }

        // ------------------------------------------------------------------------------------------------ on the ground

        public static void Dumpster(this Kit k, float x, float z, string paint, float yaw = 0, bool open = false, params Print[] prints)
        {
            k.In(x, 0, z, yaw, () =>
            {
                int p = k.Paint(paint, "4a2413", 0.42f, 0.15f, 0.40f, 0.4f, prints), d = k.Plain("17161c", 0.55f, 0, 0.4f), m = k.Paint("3a3a42", "4a2413", 0.4f, 0.5f, 0.6f); float w = 1.9f, h = 0.98f, dp = 0.95f; Vector3 P(float a, float b, float c) => V(a * w * 0.5f * (1 + 0.05f * b), 0.16f + b * h, c * dp * 0.5f * (1 + 0.10f * b));
                k.Face(P(-1, 0, 1), P(1, 0, 1), P(1, 1, 1), P(-1, 1, 1), p, new Rect(-w * 0.5f, 0, w, h)); k.Face(P(-1, 0, -1), P(-1, 0, 1), P(-1, 1, 1), P(-1, 1, -1), p); k.Face(P(1, 0, 1), P(1, 0, -1), P(1, 1, -1), P(1, 1, 1), p); for (int i = 0; i < 6; i++) { float a = -0.86f + i * 0.344f; k.Box(a * w * 0.5f, 0.16f + h * 0.47f, dp * 0.52f, 0.055f, h * 0.84f, 0.05f, p, 0.012f); }
                k.Box(0, 0.16f + h, 0, w * 1.09f, 0.07f, dp * 1.15f, p, 0.02f); k.Box(0, 0.2f, 0, w * 1.02f, 0.07f, dp * 1.05f, p, 0.015f); foreach (int s in new[] { -1, 1 }) { k.Box(s * w * 0.55f, 0.75f, dp * 0.1f, 0.08f, 0.1f, 0.5f, m, 0.01f); foreach (int q in new[] { -1, 1 }) k.In(s * w * 0.4f, 0.08f, q * dp * 0.36f, 90, () => k.Rod(V(0, 0, -0.03f), V(0, 0, 0.03f), 0.08f, d, 16)); }
                k.In(0, 0.2f + h, -dp * 0.56f, 0, () => { var o = k.At; for (int i = 0; i < 2; i++) { k.At = o * Matrix4x4.TRS(V((i - 0.5f) * w * 0.53f, 0.02f, 0), Quaternion.Euler(open && i == 0 ? -58 : -5 - i * 2, 0, 0), Vector3.one); k.Box(0, 0.025f, dp * 0.57f, w * 0.51f, 0.045f, dp * 1.17f, d, 0.015f); for (int j = 0; j < 3; j++) k.Box((j - 1) * 0.26f, 0.055f, dp * 0.57f, 0.05f, 0.025f, dp * 1.05f, d, 0.008f); } k.At = o; });
            });
        }

        public static void Bag(this Kit k, float x, float z, float s, int seed, float y = 0, string col = "101014") { int b = k.Plain(col, 0.24f, 0, 0.15f, 0.9f, 1.5f); k.Blob(x, y + 0.27f * s, z, 0.72f * s, 0.60f * s, 0.66f * s, b, 0.20f, 2.6f, seed); k.Blob(x + 0.03f * s, y + 0.59f * s, z, 0.17f * s, 0.20f * s, 0.17f * s, b, 0.4f, 5f, seed + 3, 12); }
        public static void Crate(this Kit k, float x, float y, float z, float s, string a = "8a5c34", string b = "6a4424", float yaw = 0, float h = 0)
        {
            if (h <= 0) h = s; k.In(x, y, z, yaw, () =>
            {
                int p = k.Planks(a, b, 0.11f, 9f), f = k.Planks(b, a, 0.3f, 9f, true); k.Block(0, 0.02f, 0, s * 0.94f, h - 0.04f, s * 0.94f, p, 0.004f); float t = s * 0.10f; foreach (int q in new[] { -1, 1 })
                {
                    float e = q * (s - t) * 0.5f; foreach (int r in new[] { -1, 1 }) { k.Block(e, 0, r * (s - t * 0.4f) * 0.5f, t, h, t * 0.4f, f, 0.005f); k.Block(e * 1.02f, 0, r * (s - t) * 0.5f, t * 0.4f, h, t, f, 0.005f); }
                    foreach (int r in new[] { -1, 1 }) { k.Box(0, h * 0.5f + r * (h - t) * 0.5f, q * (s - t * 0.4f) * 0.5f, s - t * 2, t, t * 0.42f, p, 0.005f); k.Box(q * (s - t * 0.4f) * 0.5f, h * 0.5f + r * (h - t) * 0.5f, 0, t * 0.42f, t, s - t * 2, p, 0.005f); }
                }
                var o = k.At; k.At = o * Matrix4x4.TRS(V(0, h * 0.5f, (s - t * 0.6f) * 0.5f), Quaternion.Euler(0, 0, Mathf.Atan2(h - 2 * t, s - 2 * t) * Mathf.Rad2Deg), Vector3.one); k.Box(0, 0, 0, Mathf.Sqrt((s - 2 * t) * (s - 2 * t) + (h - 2 * t) * (h - 2 * t)), t * 0.9f, t * 0.3f, p, 0.004f); k.At = o;
            });
        }
        public static void Pallet(this Kit k, float x, float y, float z, float yaw = 0, string a = "9a6a3c", string b = "7a4e2a") => k.In(x, y, z, yaw, () => { int p = k.Planks(a, b, 0.3f, 1.2f); for (int i = 0; i < 6; i++) k.Box(0, 0.125f, -0.44f + i * 0.176f, 1.2f, 0.022f, 0.11f, p, 0.003f); for (int i = 0; i < 3; i++) { k.Box((i - 1) * 0.54f, 0.062f, 0, 0.1f, 0.095f, 1f, p, 0.004f); } for (int i = 0; i < 3; i++) k.Box(0, 0.011f, -0.44f + i * 0.44f, 1.2f, 0.02f, 0.11f, p, 0.003f); });
        public static void Barrel(this Kit k, float x, float z, string paint, float y = 0, float wear = 0.36f, params Print[] prints) { int p = k.Paint(paint, "5a2c14", 0.36f, 0.25f, wear, 0.3f, prints), t = k.Paint(paint, "5a2c14", 0.4f, 0.3f, wear + 0.15f); k.Lathe(x, y, z, p, 0.292f, 0f, 0.300f, 0.012f, 0.292f, 0.028f, 0.287f, 0.285f, 0.299f, 0.297f, 0.299f, 0.306f, 0.287f, 0.318f, 0.287f, 0.565f, 0.299f, 0.577f, 0.299f, 0.586f, 0.287f, 0.598f, 0.287f, 0.850f, 0.300f, 0.866f, 0.298f, 0.880f, 0.284f, 0.882f); k.Lathe(x, y + 0.862f, z, t, 0.286f, 0f, 0f, 0.001f); k.Lathe(x + 0.16f, y + 0.862f, z + 0.08f, t, 0.03f, 0f, 0.03f, 0.018f, 0f, 0.019f); }
        public static void Box2(this Kit k, float x, float y, float z, float w, float h, float d, float yaw, string col = "a87c4c") => k.In(x, y, z, yaw, () => { k.Block(0, 0, 0, w, h, d, k.Plain(col, 0.9f, 0, 0.5f), 0.006f); k.Box(0, h * 0.5f, d * 0.5f + 0.001f, 0.06f, h, 0.002f, k.Plain("c8a878", 0.4f), 0); k.Box(0, h + 0.001f, 0, 0.06f, 0.002f, d, k.Plain("c8a878", 0.4f), 0); });
        public static void Bottle(this Kit k, float x, float y, float z, string col = "1f5a34", float s = 1) => k.Lathe(x, y, z, k.Plain(col, 0.12f, 0, 0.1f, 0, 2f), 0.034f * s, 0f, 0.036f * s, 0.01f * s, 0.036f * s, 0.17f * s, 0.015f * s, 0.225f * s, 0.013f * s, 0.29f * s, 0.016f * s, 0.30f * s, 0f, 0.302f * s);
        public static void Pot(this Kit k, float x, float y, float z, float s, int seed, string leaf = "78a848", bool tall = false)
        {
            k.Lathe(x, y, z, k.Plain("a4532c", 0.85f, 0, 0.6f), 0.11f * s, 0f, 0.155f * s, 0.22f * s, 0.175f * s, 0.225f * s, 0.175f * s, 0.27f * s, 0.15f * s, 0.27f * s, 0.14f * s, 0.24f * s, 0f, 0.24f * s); k.Dice(seed); int a = k.Plain(leaf, 0.5f, 0, 0.6f, 0, 1.2f), b = k.Plain("a8c060", 0.5f, 0, 0.5f, 0, 1.2f); int n = tall ? 34 : 46;
            for (int i = 0; i < n; i++)
            {
                float t = k.Rnd(0, 6.28f), lean = k.Rnd(0.15f, tall ? 0.7f : 1.15f), len = k.Rnd(0.24f, 0.48f) * s * (tall ? 1.9f : 1.1f), wd = k.Rnd(0.022f, 0.045f) * s * (tall ? 0.8f : 1.2f); Vector3 dir = V(Mathf.Cos(t), 0, Mathf.Sin(t)), side = V(-dir.z, 0, dir.x), root = V(x, y + 0.24f * s, z) + dir * k.Rnd(0, 0.08f) * s;
                k.Sheet((u, v) => { float g = Mathf.Sin(v * lean) * len / Mathf.Max(0.1f, lean) , up = (1 - Mathf.Cos(v * lean * 0.6f)) * -len * 0.4f + v * len * Mathf.Cos(lean * v * 0.9f); return root + dir * g + Vector3.up * up + side * ((u - 0.5f) * 2 * wd * Mathf.Sin(Mathf.Min(1, v * 1.02f + 0.06f) * 3.1f)) + Vector3.up * (Mathf.Abs(u - 0.5f) * wd * 0.5f); }, 2, 6, i % 3 == 0 ? b : a, new Vector2(0.05f, 0.4f));
            }
        }
        public static void Stool(this Kit k, float x, float z, string seat, float h = 0.62f) { int m = k.Plain("b8b8c4", 0.22f, 0.9f, 0.2f, 0), s = k.Plain(seat, 0.35f, 0, 0.2f, 0.1f); k.Lathe(x, 0, z, m, 0.17f, 0f, 0.17f, 0.012f, 0.03f, 0.035f, 0.025f, h - 0.03f, 0.1f, h - 0.02f); k.Lathe(x, h - 0.02f, z, s, 0.165f, 0f, 0.18f, 0.02f, 0.18f, 0.045f, 0.16f, 0.065f, 0f, 0.072f); }
        public static void Lantern(this Kit k, float x, float y, float z, string hex, float power, float s = 1) { int c = k.Shine(hex, power, true, 0.85f), d = k.Plain("17100c", 0.5f); var p = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float t = i / 14f; p.Add(new Vector2((0.10f + 0.085f * Mathf.Sin(t * Mathf.PI)) * s * (i % 2 == 0 ? 1f : 0.965f), t * 0.42f * s)); } k.Lathe(V(x, y, z), p, c, 24); k.Lathe(x, y - 0.03f * s, z, d, 0.07f * s, 0, 0.10f * s, 0.01f * s, 0.10f * s, 0.035f * s); k.Lathe(x, y + 0.415f * s, z, d, 0.10f * s, 0, 0.10f * s, 0.03f * s, 0f, 0.035f * s); k.Rod(V(x, y + 0.44f * s, z), V(x, y + 0.8f * s, z), 0.006f, d, 5); k.Line(V(x, y + 0.04f * s, z), V(x, y + 0.38f * s, z), Kit.Lin(hex) * (power * 0.42f * s), 0.12f * s); }

        /// <summary>Drinks machine with a bright front.</summary>
        public static void Vending(this Kit k, float x, float z, string paint, string light, float yaw = 0)
        {
            k.In(x, 0, z, yaw, () =>
            {
                int p = k.Paint(paint, "4a2413", 0.3f, 0.1f, 0.25f), d = k.Plain("101016", 0.3f); k.Block(0, 0, 0, 1.0f, 1.86f, 0.72f, p, 0.03f); k.Box(0, 1.24f, 0.352f, 0.86f, 0.98f, 0.04f, d, 0.01f); for (int r = 0; r < 3; r++) for (int i = 0; i < 7; i++) { k.Dice(r * 10 + i + (int)(x * 7)); string c = new[] { "d8322a", "2a6ad8", "e8b020", "30a850", "e8e8f0", "d850a0" }[(int)k.Rnd(0, 5.99f)]; k.Lathe(-0.345f + i * 0.115f, 0.82f + r * 0.31f, 0.385f, k.Plain(c, 0.25f, 0, 0.1f, 0, 1.5f), 0.03f, 0, 0.036f, 0.01f, 0.036f, 0.15f, 0.014f, 0.19f, 0.014f, 0.215f, 0, 0.22f); }
                for (int r = 0; r < 3; r++) { k.Box(0, 0.80f + r * 0.31f, 0.39f, 0.84f, 0.018f, 0.09f, d, 0.003f); k.Neon(new[] { V(-0.4f, 1.065f + r * 0.31f, 0.40f), V(0.4f, 1.065f + r * 0.31f, 0.40f) }, light, 7, 0.009f, 3f); } k.Panel(V(0, 1.26f, 0.46f), V(0.42f, 0, 0), V(0, 0.46f, 0), V(0, 0, 1), Kit.Lin(light) * 1.0f);
                k.Box(0, 0.33f, 0.36f, 0.62f, 0.2f, 0.02f, d, 0.01f); k.Box(0.36f, 0.6f, 0.365f, 0.12f, 0.16f, 0.02f, k.Shine("40ffa0", 1.4f, false), 0.004f); k.Box(0, 1.80f, 0.363f, 0.7f, 0.07f, 0.01f, k.Shine(light, 5f, false), 0.003f);
            });
        }

        // ------------------------------------------------------------------------------------------------ neon letters

        private static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
        {
            {'A',"0,0 2,6 4,0|0.8,2.2 3.2,2.2"},{'B',"0,0 0,6 2.6,6 3.6,5.2 3.6,4 2.6,3.2 0,3.2|2.6,3.2 4,2.5 4,0.8 2.8,0 0,0"},{'C',"4,1 3,0 1,0 0,1 0,5 1,6 3,6 4,5"},{'D',"0,0 0,6 2.4,6 4,4.6 4,1.4 2.4,0 0,0"},{'E',"4,0 0,0 0,6 4,6|0,3 3,3"},{'F',"0,0 0,6 4,6|0,3 3,3"},
            {'G',"4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1 4,2.8 2.2,2.8"},{'H',"0,0 0,6|4,0 4,6|0,3 4,3"},{'I',"0.5,0 0.5,6"},{'K',"0,0 0,6|4,6 0,2.4|1.4,3.6 4,0"},{'L',"0,6 0,0 3.8,0"},{'M',"0,0 0,6 2,2.4 4,6 4,0"},{'N',"0,0 0,6 4,0 4,6"},{'O',"2,0 1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 2,0"},{'P',"0,0 0,6 3,6 4,5.2 4,3.6 3,2.7 0,2.7"},
            {'R',"0,0 0,6 3,6 4,5.2 4,3.6 3,2.7 0,2.7|2,2.7 4,0"},{'S',"4,5 3,6 1,6 0,5 0,4 1,3.2 3,2.8 4,2 4,1 3,0 1,0 0,1"},{'T',"0,6 4,6|2,6 2,0"},{'U',"0,6 0,1 1,0 3,0 4,1 4,6"},{'V',"0,6 2,0 4,6"},{'W',"0,6 1,0 2,3.6 3,0 4,6"},{'X',"0,0 4,6|0,6 4,0"},{'Y',"0,6 2,3 4,6|2,3 2,0"},{'Z',"0,6 4,6 0,0 4,0"},
            {'2',"0,5 1,6 3,6 4,5 4,4 0,0 4,0"},{'4',"3,0 3,6 0,2 4,2"},{'7',"0,6 4,6 1.4,0"},{'/',"0.4,-0.4 3.6,6.4"},{'!',"0.5,6 0.5,2|0.5,0.5 0.5,0"},{'.',"0.3,0.4 0.3,0"},
            {'ラ',"0.6,5.6 3.6,5.6|0.2,3.8 3.9,3.8 3.4,2 1.2,0"},{'ー',"0.2,3 3.8,3"},{'メ',"3.4,6 2.6,3 0.4,0.2|0.8,3.8 3.4,1.2"},{'ン',"0.4,5.2 1.6,4.2|0.3,0.4 2.4,1.4 3.9,5"},
        };
        private static Vector3[] Soft(Vector3[] p) { if (p.Length < 3) return p; var q = new List<Vector3> { p[0] }; for (int i = 1; i + 1 < p.Length; i++) { q.Add(Vector3.Lerp(p[i], p[i - 1], 0.16f)); q.Add(Vector3.Lerp(p[i], p[i + 1], 0.16f)); } q.Add(p[p.Length - 1]); return q.ToArray(); }
        /// <summary>Lettering of glass tubes; x = middle, y = foot of the letters. Returns its width.</summary>
        public static float Letters(this Kit k, string text, float x, float y, float z, float h, string hex, float power = 9, float r = 0.012f, float boost = 2.2f, bool holders = true)
        {
            float u = h / 6f, gap = 1.5f, all = 0; foreach (char c in text) all += (c == ' ' ? 1.6f : c == 'I' || c == '!' || c == '.' ? 1f : 4f) + gap; all = (all - gap) * u; float at = x - all * 0.5f; int dark = k.Plain("0c0a10", 0.5f);
            foreach (char c in text) { if (c == ' ') { at += (1.6f + gap) * u; continue; } if (!Strokes.TryGetValue(c, out string g)) continue; foreach (string s in g.Split('|')) { var p = s.Split(' ').Select(q => { var n = q.Split(','); return V(at + float.Parse(n[0], System.Globalization.CultureInfo.InvariantCulture) * u, y + float.Parse(n[1], System.Globalization.CultureInfo.InvariantCulture) * u, z); }).ToArray(); k.Neon(Soft(p), hex, power, r, boost); if (holders) k.Rod(p[0], p[0] + V(0, 0, -0.06f), r * 0.7f, dark, 5); } at += ((c == 'I' || c == '!' || c == '.' ? 1f : 4f) + gap) * u; }
            return all;
        }
        public static Vector3[] Arc(float x, float y, float z, float rx, float ry, float from, float to, int n = 14) => Enumerable.Range(0, n + 1).Select(i => { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; return V(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry, z); }).ToArray();
        /// <summary>Bowl of noodles with chopsticks.</summary>
        public static void NeonBowl(this Kit k, float x, float y, float z, float s, string bowl = "ff4ad8", string food = "ffd060")
        {
            float r = 0.011f * s; k.Neon(Arc(x, y, z, 0.5f * s, 0.42f * s, 180, 360, 16), bowl, 10, r); k.Neon(new[] { V(x - 0.56f * s, y, z), V(x + 0.56f * s, y, z) }, bowl, 10, r); k.Neon(new[] { V(x - 0.2f * s, y - 0.42f * s, z), V(x - 0.16f * s, y - 0.5f * s, z), V(x + 0.16f * s, y - 0.5f * s, z), V(x + 0.2f * s, y - 0.42f * s, z) }, bowl, 10, r);
            for (int i = 0; i < 4; i++) { float a = x - 0.3f * s + i * 0.17f * s; k.Neon(Enumerable.Range(0, 9).Select(j => V(a + 0.035f * s * Mathf.Sin(j * 1.5f), y + 0.03f * s + j * 0.035f * s, z)).ToArray(), food, 9, r * 0.9f); } k.Neon(new[] { V(x + 0.05f * s, y + 0.02f * s, z), V(x + 0.55f * s, y + 0.62f * s, z) }, "ff8a3a", 9, r); k.Neon(new[] { V(x + 0.2f * s, y + 0.02f * s, z), V(x + 0.66f * s, y + 0.54f * s, z) }, "ff8a3a", 9, r); k.Neon(Arc(x, y - 0.17f * s, z, 0.4f * s, 0.05f * s, 200, 340, 10), "50e0ff", 7, r * 0.8f);
        }
        /// <summary>Sheet of paper on a wall.</summary>
        public static void Poster(this Kit k, float x, float y, float z, float w, float h, int pic, float turn = 0) { var o = k.At; k.At = o * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(0, 0, turn), Vector3.one); k.Sheet((u, v) => { float c = Mathf.Pow(Mathf.Max(0, u + v - 1.55f) / 0.45f, 2); return V((u - 0.5f) * w - c * 0.03f, (v - 0.5f) * h - c * 0.05f, 0.004f + 0.006f * Mathf.Sin(u * 5 + v * 3) * Mathf.Sin(v * 4) + 0.006f + c * 0.05f); }, 12, 12, pic, Vector2.one); k.At = o; }

        /// <summary>Everything of a prefab or model with one surface; the texture coordinates are laid over it in metres.</summary>
        public static Vector3[] Jitter(int seed, int n, float amount) { var r = new System.Random(seed); return Enumerable.Range(0, n).Select(i => V((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * amount).ToArray(); }
    }
}
