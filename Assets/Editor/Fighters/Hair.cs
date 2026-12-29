using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grows locks of hair on a head. Places are given as azimuth (0 = forehead, 90 = the right ear, 180 = back of the head) and
/// height angle (90 = crown), seen from the middle of the skull.
/// </summary>
public sealed class Hair
{
    public readonly Geo G = new Geo(); public Vector3 Centre = new Vector3(0, 1.735f, 0.012f), Crown = new Vector3(0, 1.84f, -0.03f);
    private readonly Surf _head; private readonly System.Random _r; private readonly Geo.Weights _bone; private int _n;
    public int Sides = 5, Rings = 5, Smooth = 2;
    /// <summary>Every lock takes one of so many painted strips; locks with one strip share their place in the picture.</summary>
    public int Strips = 6;
    /// <summary>Direction in which the hair is combed at a place; without it the locks run away from the crown.</summary>
    public Func<Vector3, Vector3> Flow; public Func<float, float> Taper;

    public Hair(Geo head, Geo.Weights bone, int seed) { _head = new Surf(head); _bone = bone; _r = new System.Random(seed); }
    public float Rnd(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    public bool Root(float az, float el, out Vector3 p, out Vector3 n)
    {
        float a = az * Mathf.Deg2Rad, e = el * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        p = Centre; n = d; if (!_head.Ray(Centre + d * 0.4f, -d, out float t, out int tri, out Vector3 bc)) return false;
        Geo.Vert v = _head.At(tri, bc); p = v.P; n = Vector3.Slerp(v.N, d, 0.5f).normalized; return true;
    }

    /// <summary>One lock. lift: 0 lies on the head, 1 stands up. pull: added direction. bend: how the tip turns.</summary>
    public void Lock(float az, float el, float lift, Vector3 pull, Vector3 bend, float len, float wide, float thick, int tone = 0)
    {
        if (!Root(az, el, out Vector3 p, out Vector3 n)) return;
        Vector3 away = Vector3.ProjectOnPlane(p - Crown, n); away = away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.ProjectOnPlane(Vector3.back, n).normalized;
        if (Flow != null) { Vector3 fl = Vector3.ProjectOnPlane(Flow(p), n); if (fl.sqrMagnitude > 1e-6f) away = fl.normalized; }
        Vector3 dir = (n * lift + away * (1 - lift) + pull).normalized; int strip = _n++ % Strips;
        Geo g = GeoTools.Lock(p - n * 0.010f - dir * 0.006f, dir, bend, len + 0.012f, wide, thick, n, Z.Hair, _bone, 0, Rings, Sides, Taper);
        // all locks with one strip have equal flat coordinates; the light on them follows the whole head a little
        float kind = strip + tone * Strips;
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; v.Uv = new Vector2(v.Q.y * 0.052f + kind * 0.08f, v.Q.x * 0.125f); v.Q.z = kind; Vector3 round = (v.P - Centre).normalized; v.N = Vector3.Slerp(v.N, round, 0.35f).normalized; g.V[i] = v;
        }
        G.Add(g);
    }

    /// <summary>A row of locks along the head.</summary>
    public void Row(int count, float az0, float az1, float el, float elJitter, float lift, Vector3 pull, Vector3 bend, float len, float wide, float thick, float jitter = 0.18f, int tone = 0, int split = 1)
    {
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (count - 1f), az = Mathf.Lerp(az0, az1, t) + Rnd(-1, 1) * (az1 - az0) / Mathf.Max(1, count) * 0.28f;
            Vector3 j = new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * jitter; float k = 1 + Rnd(-1, 1) * jitter * 1.1f;
            float e = el + Rnd(-elJitter, elJitter), w = wide * (1 + Rnd(-0.15f, 0.15f)); Lock(az, e, lift, pull + j, bend + j * 0.6f, len * k, w * (split > 1 ? 0.78f : 1), thick, tone);
            for (int c = 1; c < split; c++)
            {
                // thinner strands beside the main one, a little shorter, turned away from it
                float side = c % 2 == 1 ? 1 : -1, step = side * w * Rnd(0.30f, 0.46f) / (0.105f * Mathf.Max(0.35f, Mathf.Cos(e * Mathf.Deg2Rad))) * Mathf.Rad2Deg; Vector3 j2 = new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * (jitter * 1.4f);
                Lock(az + step, e + Rnd(-5, 5), lift * Rnd(0.75f, 1.05f), pull + j + j2, bend + j2 * 0.8f, len * k * Rnd(0.62f, 0.90f), w * Rnd(0.42f, 0.60f), thick * 0.75f, tone);
            }
        }
    }

    /// <summary>Hair that lies close to the head: the skin above the hairline, lifted. "line": above 0 where hair grows.</summary>
    public static Geo Cap(Geo head, Func<Geo.Vert, float> line, float lift, int zone = Z.HairCap)
    {
        Geo c = GeoTools.DropSlivers(GeoTools.Refine(head, (a, b) => (a - b).magnitude > 0.020f && a.y > 1.62f).Clip(line)); 
        // the border lies on the skin and keeps its light: no step and no dark line
        Vector3[] n = c.SmoothNormals(); var was = new Vector3[c.V.Count]; for (int i = 0; i < c.V.Count; i++) { Geo.Vert v = c.V[i]; was[i] = v.N; v.P += n[i] * (lift * GeoTools.Step(0, 0.018f, line(v)) + 0.0006f); c.V[i] = v; }
        c.RecalcNormals(); for (int i = 0; i < c.V.Count; i++) { Geo.Vert v = c.V[i]; v.N = Vector3.Slerp(was[i], v.N, GeoTools.Step(0, 0.012f, line(v))).normalized; c.V[i] = v; } c.SetZone(zone); return c;
    }
    /// <summary>Usual hairline of a full head of hair (metres on the common head).</summary>
    public static float Hairline(Geo.Vert v) { Vector3 o = v.O; float x = Mathf.Abs(o.x); if (x > 0.0785f && o.y < 1.764f) return -0.02f; return o.y - Figure.Table(o.z, -0.10f, 1.632f, -0.06f, 1.640f, -0.03f, 1.690f, 0.0f, 1.722f, 0.03f, 1.728f, 0.05f, 1.752f, 0.075f, 1.786f, 0.10f, 1.796f); }
    /// <summary>Paint for combed hair: strands run to the knot.</summary>
    public static Paint Combed(Vector3 knot, Color deep, Color mid, Color light, float shine = 1, Color? skin = null) => (in Texel t, ref Pixel p) =>
    {
        Vector3 c = new Vector3(0, 1.735f, 0.012f), axis = (knot - c).normalized, x = Vector3.Cross(axis, Vector3.right).normalized, y = Vector3.Cross(axis, x), d = (t.O - c).normalized; float a = Mathf.Atan2(Vector3.Dot(d, y), Vector3.Dot(d, x)), far = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, axis), -1, 1));
        float strand = Brush.Noise(new Vector3(Mathf.Cos(a) * 26, Mathf.Sin(a) * 26, far * 1.5f)) * 0.55f + Brush.Noise(new Vector3(Mathf.Cos(a) * 70, Mathf.Sin(a) * 70, far * 2.5f)) * 0.45f; Color k = Color.Lerp(deep, mid, 0.25f + 0.85f * strand);
        float band = Mathf.Exp(-Mathf.Pow((far - 0.95f - 0.15f * strand) / 0.20f, 2)) * Brush.Step(0.35f, 0.8f, strand); p.A = Color.Lerp(k, light, band * 0.7f * shine); p.Gloss = 0.35f + 0.35f * strand; p.Metal = 0.25f; p.Height = strand * 0.0014f; p.Bump = 0;
        if (skin.HasValue) { float edge = Hairline(new Geo.Vert { O = t.O }); float thin = Brush.Step(0.013f, 0.001f, edge + 0.012f * (strand - 0.5f)); p.A = Color.Lerp(p.A, skin.Value, thin * 0.92f); p.Metal *= 1 - thin; p.Skin = thin; }
    };

    /// <summary>Wild spikes thrown up and back, a fringe that falls over the forehead (the rival of the hero).</summary>
    public Hair Spiky(float size = 1)
    {
        Rings = 4; Sides = 4; Vector3 up = Vector3.up, back = Vector3.back, fwd = Vector3.forward, down = Vector3.down, right = Vector3.right; float k = size;
        // nape and back
        Row(6, 118, 242, -14, 4, 0.20f, down * 0.55f, down * 0.10f, 0.055f * k, 0.046f, 0.016f, 0.10f);
        Row(6, 105, 255, 6, 4, 0.34f, down * 0.20f + back * 0.20f, down * 0.18f, 0.086f * k, 0.062f, 0.026f, 0.12f, 0, 2);
        Row(6, 100, 260, 28, 5, 0.46f, back * 0.45f + up * 0.05f, down * 0.25f, 0.108f * k, 0.068f, 0.030f, 0.13f, 0, 3);
        Row(5, 98, 262, 50, 5, 0.52f, back * 0.55f + up * 0.10f, down * 0.22f, 0.122f * k, 0.070f, 0.032f, 0.14f, 0, 3);
        // crown
        Row(4, 105, 255, 70, 5, 0.58f, back * 0.65f + up * 0.20f, down * 0.18f, 0.126f * k, 0.070f, 0.032f, 0.14f, 0, 3);
        Row(4, -76, 76, 76, 4, 0.60f, up * 0.25f + right * 0.28f + back * 0.35f, down * 0.16f + right * 0.12f, 0.122f * k, 0.070f, 0.032f, 0.14f, 0, 3);
        // sides over the ears
        Row(3, 62, 104, 20, 3, 0.28f, down * 0.15f + back * 0.25f, down * 0.30f, 0.072f * k, 0.052f, 0.020f, 0.10f, 0, 2); Row(3, -104, -62, 20, 3, 0.28f, down * 0.15f + back * 0.25f, down * 0.30f, 0.072f * k, 0.052f, 0.020f, 0.10f, 0, 2);
        Row(4, 50, 110, 42, 4, 0.50f, right * 0.10f + up * 0.05f + back * 0.12f, down * 0.40f, 0.098f * k, 0.060f, 0.028f, 0.13f, 0, 2); Row(4, -110, -50, 42, 4, 0.50f, right * -0.10f + up * 0.05f + back * 0.12f, down * 0.40f, 0.098f * k, 0.060f, 0.028f, 0.13f, 0, 2);
        // front: thrown to one side, the tips fall over the forehead
        Row(5, -50, 58, 62, 3, 0.62f, fwd * 0.25f + up * 0.20f + right * 0.24f, down * 0.75f + right * 0.18f, 0.118f * k, 0.064f, 0.028f, 0.12f, 0, 3);
        Row(5, -46, 62, 46, 2.5f, 0.55f, fwd * 0.30f + right * 0.16f, down * 0.95f + right * 0.06f, 0.082f * k, 0.050f, 0.018f, 0.11f, 0, 2);
        return this;
    }

    /// <summary>Direction from the middle of the skull by azimuth (0 = forehead, 180 = back) and height angle.</summary>
    public static Vector3 Around(float az, float el) { az *= Mathf.Deg2Rad; el *= Mathf.Deg2Rad; return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)); }
    /// <summary>Direction by side (-1..1) and angle over the head (0 = forehead, 90 = crown, 180 = back): for hair combed from front to back.</summary>
    public static Vector3 Over(float side, float phi) { phi *= Mathf.Deg2Rad; side = Mathf.Clamp(side, -0.98f, 0.98f); float c = Mathf.Sqrt(1 - side * side); return new Vector3(side, Mathf.Sin(phi) * c, Mathf.Cos(phi) * c); }

    /// <summary>A lock that follows guide points (direction from the middle of the skull, height above the skin) instead of sticking out of the head.</summary>
    public void Guided(float wide, float thick, params (Vector3 to, float high)[] k)
    {
        var p = new List<Vector3>(); foreach (var q in k) { Vector3 d = q.to.normalized; float skin = _head.Ray(Centre + d * 0.4f, -d, out float t, out _, out _) ? 0.4f - t : 0.1f; p.Add(Centre + d * (skin + q.high)); }
        float Full(float t) => Mathf.Pow(Mathf.Max(0, 1 - t * t), 0.85f) * Mathf.Lerp(0.70f, 1, GeoTools.Step(0, 0.30f, t)) + 0.012f; int strip = _n++ % Strips;
        Geo g = GeoTools.Tube(GeoTools.Curve(p, Smooth), t => new Vector2(wide, thick) * Full(t), k[0].to, Sides, Z.Hair, _ => _bone);
        // the light follows the whole head more than the single lock: one mass instead of many sticks
        for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.Uv = new Vector2(v.Q.y * 0.052f + strip * 0.08f, v.Q.x * 0.125f); v.Q.z = strip; v.N = Vector3.Slerp(v.N, (v.P - Centre).normalized, Mathf.Lerp(0.52f, 0.92f, GeoTools.Step(0.45f, 1, v.Q.x))).normalized; g.V[i] = v; }
        G.Add(g);
    }

    /// <summary>Thick locks thrown back from the forehead over the crown, short sides, two rebels on the forehead. Needs a cap below.</summary>
    public Hair Swept()
    {
        void Row(int n, float w, float from, float len, float root, float high, float tip, float wide, float thick)
        {
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(-w, w, n == 1 ? 0.5f : i / (n - 1f)) + Rnd(-0.035f, 0.035f), out01 = x * x / (w * w), c = 1 - 0.45f * out01, l = len * Rnd(0.86f, 1.12f), h = high * c * Rnd(0.86f, 1.12f), drift = Rnd(-0.03f, 0.08f), start = from + Rnd(-2, 2) + (from < 90 ? 16 * out01 : 0); // the outer ones start above the band
                Guided(wide * Rnd(0.82f, 1.18f), thick, (Over(x, start), root), (Over(x * 1.02f, start + l * 0.22f), h), (Over(x * 1.03f + drift * 0.4f, start + l * 0.60f), h * 1.06f), (Over(x * 0.98f + drift, start + l * (1 - Mathf.Abs(x) * 0.25f)), tip * c * Rnd(0.80f, 1.25f)));
            }
        }
        Sides = 5; Smooth = 3;
        // from the back to the front, each row covers the roots of the one behind it
        Row(7, 0.56f, 128, 74, 0.008f, 0.034f, 0.050f, 0.056f, 0.026f); Row(8, 0.62f, 98, 76, 0.010f, 0.043f, 0.066f, 0.056f, 0.028f); Row(8, 0.62f, 70, 78, 0.010f, 0.051f, 0.074f, 0.054f, 0.030f); Row(9, 0.60f, 47, 78, 0.002f, 0.047f, 0.072f, 0.052f, 0.030f);
        // thin strands on top break the even surface and the outline
        Sides = 4; Smooth = 2;
        Row(6, 0.46f, 64, 62, 0.034f, 0.056f, 0.088f, 0.026f, 0.014f); Row(6, 0.50f, 88, 64, 0.030f, 0.054f, 0.086f, 0.024f, 0.014f); Row(5, 0.46f, 120, 62, 0.026f, 0.044f, 0.074f, 0.024f, 0.013f);
        // two rebels fall on the forehead
        Guided(0.026f, 0.012f, (Over(0.10f, 51), 0.006f), (Over(0.13f, 45), 0.030f), (Over(0.19f, 31), 0.030f), (Over(0.24f, 13), 0.014f)); Guided(0.018f, 0.010f, (Over(0.02f, 51), 0.006f), (Over(0.03f, 45), 0.026f), (Over(0.07f, 33), 0.026f), (Over(0.10f, 20), 0.015f));
        for (int i = 0; i < 7; i++) { float az = Mathf.Lerp(128, 232, i / 6f) + Rnd(-3, 3); Guided(Rnd(0.030f, 0.036f), 0.010f, (Around(az, 4), 0), (Around(az, -6), 0.009f), (Around(az + Rnd(-4, 4), Rnd(-24, -19)), 0.006f)); }
        return this;
    }

    /// <summary>Short thick hair, brushed up in front.</summary>
    public Hair Short(float size = 1, bool sides = true)
    {
        Rings = 4; Sides = 4; Vector3 up = Vector3.up, back = Vector3.back, fwd = Vector3.forward, down = Vector3.down, right = Vector3.right; float k = size;
        if (sides) { Row(7, 108, 252, -6, 4, 0.16f, down * 0.60f, down * 0.05f, 0.044f * k, 0.040f, 0.014f, 0.08f); Row(8, 92, 268, 14, 4, 0.22f, down * 0.35f, down * 0.10f, 0.056f * k, 0.046f, 0.018f, 0.10f, 0, 2); Row(3, 64, 96, 18, 3, 0.16f, down * 0.40f + back * 0.20f, down * 0.15f, 0.044f * k, 0.036f, 0.013f, 0.08f, 0, 2); Row(3, -96, -64, 18, 3, 0.16f, down * 0.40f + back * 0.20f, down * 0.15f, 0.044f * k, 0.036f, 0.013f, 0.08f, 0, 2); }
        Row(8, 60, 300, 34, 4, 0.34f, back * 0.15f + up * 0.05f, down * 0.18f, 0.064f * k, 0.050f, 0.022f, 0.14f, 0, 2); Row(7, 60, 300, 54, 4, 0.46f, up * 0.20f + back * 0.20f, down * 0.10f, 0.070f * k, 0.052f, 0.024f, 0.18f, 0, 2); Row(6, -60, 240, 74, 5, 0.58f, up * 0.25f + right * 0.15f, right * 0.12f, 0.072f * k, 0.052f, 0.024f, 0.20f, 0, 2);
        Row(7, -50, 52, 58, 3, 0.60f, up * 0.35f + fwd * 0.10f + right * 0.18f, back * 0.15f + right * 0.20f, 0.070f * k, 0.046f, 0.022f, 0.16f, 0, 2); Row(8, -46, 48, 45, 2, 0.55f, fwd * 0.30f + up * 0.15f + right * 0.20f, down * 0.55f + right * 0.20f, 0.058f * k, 0.040f, 0.016f, 0.14f, 0, 2);
        return this;
    }

    /// <summary>A high comb of spikes along the middle of the head, from the forehead to the nape.</summary>
    public Hair Mohawk(float tall, float from = 42, float to = 194, int count = 15)
    {
        Rings = 5; Sides = 4; Vector3 back = Vector3.back, up = Vector3.up; Flow = p => back;
        for (int i = 0; i < count; i++)
        {
            float u = i / (count - 1f), phi = Mathf.Lerp(from, to, u) * Mathf.Deg2Rad, h = tall * Mathf.Lerp(0.70f, 1, GeoTools.Step(0, 0.30f, u)) * Mathf.Lerp(1, 0.55f, GeoTools.Step(0.55f, 1, u)); var mid = new Vector3(0, Mathf.Sin(phi), Mathf.Cos(phi)); var way = new Vector3(0, Mathf.Cos(phi), -Mathf.Sin(phi));
            for (int s = 0; s < 3; s++)
            {
                float turn = s == 0 ? 0 : s == 1 ? 9.5f : -9.5f; Vector3 d = Quaternion.AngleAxis(turn, way) * mid, j = new Vector3(Rnd(-0.10f, 0.10f), Rnd(-0.08f, 0.08f), Rnd(-0.10f, 0.10f)); float az = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, el = Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg;
                Lock(az, el, 0.93f, j + up * 0.12f + (s == 0 ? Vector3.zero : new Vector3(Mathf.Sign(d.x) * 0.02f, 0, 0)), back * 0.20f + j, h * (s == 0 ? Rnd(0.92f, 1.10f) : Rnd(0.62f, 0.88f)), s == 0 ? 0.020f : 0.017f, s == 0 ? 0.060f : 0.046f);
            }
        }
        return this;
    }

    /// <summary>Paint for locks: dark at the root, strands along the lock, a soft band of light.</summary>
    public static Paint Colour(Color deep, Color mid, Color light, Color? tip = null, float shine = 1, float glowTip = 0)
    {
        return (in Texel t, ref Pixel p) =>
        {
            float u = t.Q.x, v = t.Q.y, id = t.Q.z; float strand = Brush.Noise(new Vector3(v * 15f, u * 1.6f + id * 7.3f, id * 3.1f)) * 0.6f + Brush.Noise(new Vector3(v * 38f, u * 2.2f, id * 5.7f + 9)) * 0.4f;
            Color c = Color.Lerp(deep, mid, Brush.Step(0.02f, 0.40f, u) * (0.45f + 0.75f * strand));
            float fine = Brush.Noise(new Vector3(v * 90f, u * 3f + id, id * 2.3f)); c = Brush.Times(c, 0.72f + 0.50f * fine); float band = Mathf.Exp(-Mathf.Pow((u - 0.40f - 0.12f * strand) / 0.12f, 2)) * Brush.Step(0.35f, 0.8f, strand) * (0.6f + 0.6f * fine); c = Color.Lerp(c, light, band * 0.75f * shine);
            if (tip.HasValue) c = Color.Lerp(c, tip.Value, Brush.Step(0.50f, 0.92f, u + (strand - 0.5f) * 0.25f));
            p.A = c; p.Gloss = 0.35f + 0.35f * strand; p.Metal = 0.25f; p.Height = strand * 0.0011f; p.Occlusion = 0; p.Glow = tip.HasValue ? glowTip * Brush.Step(0.55f, 0.95f, u) : 0;
        };
    }
}
