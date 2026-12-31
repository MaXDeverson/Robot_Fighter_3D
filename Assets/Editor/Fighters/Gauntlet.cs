using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Steel gauntlets: a sleeve on the forearm with a shield on it, a plate on the back of the hand, a knuckle guard and one plate for every
/// finger bone. Every plate hangs on one bone only, so the metal never bends. Everything is built on the right arm and reflected.
/// Q of the plates: x = along 0..1, y = across 0..1, z = kind (Sleeve, Shield, Hand, Knuckles, Finger), w = metres to the edge of the plate (below 0: its thickness).
/// </summary>
public sealed class Gauntlet
{
    public const int Sleeve = 0, Shield = 1, Hand = 2, Knuckles = 3, Finger = 4;

    // the hand of the common body, right side: d = to the fingers, s = to the thumb, n = out of the back of the hand
    private static readonly Vector3 H = new Vector3(0.671f, 1.108f, 0.037f), D = new Vector3(0.706f, -0.670f, 0.228f).normalized, S = Vector3.ProjectOnPlane(new Vector3(-0.131f, 0.202f, 0.970f), D).normalized, N = Vector3.Cross(S, D).normalized;
    private static readonly Vector3 Elbow = new Vector3(0.47f, 1.27f, -0.03f), F = (new Vector3(0.67f, 1.11f, 0.04f) - Elbow).normalized, FN = Vector3.ProjectOnPlane(N, F).normalized, FS = Vector3.Cross(F, FN).normalized;

    private readonly Figure _f; private readonly Surf _arm, _glove; private readonly Geo _gloveGeo; private int _id;

    private Gauntlet(Figure f, Geo arm, Geo glove) { _f = f; _gloveGeo = glove; _glove = new Surf(glove); _arm = new Surf(arm.Copy().Add(glove)); }

    /// <summary>All plates of both hands. "arm": skin of the arms, "glove": what is worn below the metal.</summary>
    public static Geo Make(Figure f, Geo arm, Geo glove)
    {
        var g = new Gauntlet(f, arm.Take(t => arm.Mid(t).x > 0.40f), glove.Take(t => glove.Mid(t).x > 0)); Geo all = g.ForearmSleeve().Add(g.ForearmShield()).Add(g.HandPlate()).Add(g.KnuckleGuard()).Add(g.Fingers());
        return all.Add(GeoTools.Reflect(all));
    }

    // ------------------------------------------------------------------------------------------------ forearm

    private static float Lobe(float deg, float half) => Mathf.Pow(Mathf.Max(0, Mathf.Cos(Mathf.Clamp(deg / half, -1, 1) * Mathf.PI * 0.5f)), 1.4f);
    private static float Top(float deg) => 0.112f - 0.040f * Lobe(deg, 95);                       // the sleeve reaches up to the elbow on the outer side
    private const float Low = 0.226f;

    /// <summary>Distance of the arm from its axis; small dents are bridged.</summary>
    private float Around(float a, float deg)
    {
        float best = 0; for (int k = -1; k <= 1; k++) for (int m = -1; m <= 1; m++) { Vector3 d = Dir(deg + k * 9); if (_arm.Ray(Elbow + F * (a + m * 0.010f) + d * 0.12f, -d, out float t, out _, out _)) best = Mathf.Max(best, 0.12f - t); }
        return best > 0 ? best : 0.036f;
    }
    private static Vector3 Dir(float deg) => FN * Mathf.Cos(deg * Mathf.Deg2Rad) + FS * Mathf.Sin(deg * Mathf.Deg2Rad);

    /// <summary>Metres that a point of the arm lies below the upper end of the sleeve (skin deeper than that is never seen).</summary>
    public static float Under(Vector3 p) { if (Mathf.Abs(p.x) < 0.42f) return -1; Vector3 q = new Vector3(Mathf.Abs(p.x), p.y, p.z) - Elbow; return Vector3.Dot(q, F) - Top(Mathf.Atan2(Vector3.Dot(q, FS), Vector3.Dot(q, FN)) * Mathf.Rad2Deg); }

    private Geo ForearmSleeve()
    {
        const int A = 20; Geo.Weights on = _f.On("R Forearm"); var g = new Geo();
        // along the arm: x = place between the two ends, y = metres from there, z = lift
        var rows = new[] { new Vector3(0, 0, -0.008f), new Vector3(0, 0, 0.0085f), new Vector3(0, 0.0125f, 0.0095f), new Vector3(0, 0.0150f, 0.0050f), new Vector3(0.27f, 0, 0.0048f), new Vector3(0.60f, 0, 0.0048f), new Vector3(1, -0.0165f, 0.0046f), new Vector3(1, -0.0145f, 0.0085f), new Vector3(1, 0, 0.0080f), new Vector3(1, 0, -0.003f) };
        int R = rows.Length; var rad = new float[R, A]; var at = new float[R, A];
        for (int i = 0; i < R; i++) for (int k = 0; k < A; k++) { float deg = k * 360f / A - 180; at[i, k] = Mathf.Lerp(Top(deg), Low, rows[i].x) + rows[i].y; rad[i, k] = Around(at[i, k], deg); }
        for (int r = 0; r < 3; r++) { var c = (float[,])rad.Clone(); for (int i = 0; i < R; i++) for (int k = 0; k < A; k++) rad[i, k] = Mathf.Max(c[i, k], (c[i, (k + 1) % A] + c[i, (k + A - 1) % A]) * 0.5f); }
        float along = 0; for (int i = 0; i < R; i++)
        {
            if (i > 0) along += new Vector2(Mathf.Lerp(0.1f, Low, rows[i].x) + rows[i].y - Mathf.Lerp(0.1f, Low, rows[i - 1].x) - rows[i - 1].y, rows[i].z - rows[i - 1].z).magnitude;
            for (int k = 0; k <= A; k++)
            {
                int q = k % A; float deg = q * 360f / A - 180; Vector3 p = Elbow + F * at[i, q] + Dir(deg) * (rad[i, q] + rows[i].z); bool rim = i >= 1 && i <= 2 || i == 7 || i == 8; float edge = i == 0 || i == R - 1 ? -0.004f : rim ? 0.0006f : i == 4 || i == 5 ? 0.03f : 0;
                g.V.Add(new Geo.Vert { P = p, O = p, N = Dir(deg), Src = -1, Uv = new Vector2(k / (float)A * 0.27f, along), Q = new Vector4(i <= 2 ? -1 : i >= 7 ? 2 : i == 3 ? 0 : i == 4 ? 0.27f : i == 5 ? 0.60f : 1, k / (float)A, Sleeve, edge), W = on });
            }
        }
        for (int i = 0; i < R - 1; i++) for (int k = 0; k < A; k++) { int a = i * (A + 1) + k, b = a + 1, c = a + A + 1, e = c + 1; g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(Z.Plate); g.Zone.Add(Z.Plate); }
        // the paint of a row must not run into the next one: the steps are sharp
        return Harden(Outward(g, p => Vector3.ProjectOnPlane(p - Elbow, F)), 38);
    }

    private Geo ForearmShield()
    {
        float[] a = { 0.080f, 0.098f, 0.150f, 0.196f, 0.216f }, half = { 9, 34, 40, 31, 17 }; float[] v = { -1, -0.42f, 0, 0.42f, 1 }, up = { 0.0105f, 0.0165f, 0.0205f, 0.0165f, 0.0105f };
        var rad = new float[a.Length, v.Length]; for (int i = 0; i < a.Length; i++) for (int j = 0; j < v.Length; j++) rad[i, j] = Around(a[i], v[j] * half[i]);
        // straight from one end to the other: a plate, not a skin
        for (int i = 1; i < a.Length - 1; i++) for (int j = 0; j < v.Length; j++) rad[i, j] = Mathf.Max(rad[i, j], Mathf.Lerp(rad[0, j], rad[a.Length - 1, j], (a[i] - a[0]) / (a[a.Length - 1] - a[0])) - 0.002f);
        Vector3 P(int i, int j, float lift) => Elbow + F * a[i] + Dir(v[j] * half[i]) * (rad[i, j] + lift);
        return Patch(a.Length, v.Length, (i, j) => P(i, j, up[j] - (i == 0 || i == a.Length - 1 ? 0.0035f : 0)), (i, j) => P(i, j, 0.003f), Shield, _f.On("R Forearm"), F, FN, 30);
    }

    // ------------------------------------------------------------------------------------------------ hand

    /// <summary>Height of the glove over the plane of the hand at u (to the fingers), w (to the thumb).</summary>
    private float Height(float u, float w)
    {
        float best = -1; for (int k = -1; k <= 1; k++) if (_glove.Ray(H + D * (u + k * 0.004f) + S * w + N * 0.09f, -N, out float t, out _, out _)) best = Mathf.Max(best, 0.09f - t); return best;
    }

    private Geo Plan(float[] u, Func<float, float> left, Func<float, float> right, float[] v, Func<int, int, float> lift, int kind, float sink)
    {
        int R = u.Length, C = v.Length; var h = new float[R, C]; var w = new float[R, C];
        for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { w[i, j] = Mathf.Lerp(left(u[i]), right(u[i]), v[j]); h[i, j] = Height(u[i], w[i, j]); }
        for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) if (h[i, j] < 0) h[i, j] = 0.012f;
        for (int r = 0; r < 2; r++) { var c = (float[,])h.Clone(); for (int i = 0; i < R; i++) for (int j = 0; j < C; j++) { float a = c[Mathf.Max(0, i - 1), j] + c[Mathf.Min(R - 1, i + 1), j], b = c[i, Mathf.Max(0, j - 1)] + c[i, Mathf.Min(C - 1, j + 1)]; h[i, j] = Mathf.Max(c[i, j], j == 0 || j == C - 1 ? a * 0.5f : (a + b) * 0.25f); } }
        return Patch(R, C, (i, j) => H + D * u[i] + S * w[i, j] + N * (h[i, j] + lift(i, j)), (i, j) => H + D * u[i] + S * w[i, j] + N * (h[i, j] - sink), kind, _f.On("R Hand"), D, N, 28);
    }

    private Geo HandPlate()
    {
        float[] u = { 0.024f, 0.048f, 0.082f, 0.108f }, v = { 0, 0.20f, 0.5f, 0.80f, 1 }, up = { 0.0030f, 0.0075f, 0.0100f, 0.0075f, 0.0030f };
        return Plan(u, x => -Mathf.Lerp(0.027f, 0.060f, Mathf.InverseLerp(0.024f, 0.095f, x)), x => Mathf.Lerp(0.027f, 0.052f, Mathf.InverseLerp(0.024f, 0.095f, x)), v, (i, j) => up[j] - (i == 0 ? 0.0025f : 0), Hand, 0.003f);
    }

    private static readonly float[] Knuckle = { -0.0515f, -0.0177f, 0.0160f, 0.0474f };
    private Geo KnuckleGuard()
    {
        // four blocks with grooves between them
        var w = new List<float>(); var up = new List<float>(); for (int k = 0; k < 4; k++) { float half = k == 0 ? 0.0125f : 0.0140f; w.AddRange(new[] { Knuckle[k] - half, Knuckle[k] - half * 0.55f, Knuckle[k] + half * 0.55f, Knuckle[k] + half }); up.AddRange(new[] { 0.0035f, 0.0120f, 0.0120f, 0.0035f }); }
        float a = w[0], b = w[w.Count - 1]; float[] u = { 0.103f, 0.113f, 0.134f, 0.146f }, back = { 0.35f, 1, 1, 0.30f };
        return Plan(u, _ => a, _ => b, w.ConvertAll(x => (x - a) / (b - a)).ToArray(), (i, j) => 0.0025f + up[j] * back[i], Knuckles, 0.004f);
    }

    // ------------------------------------------------------------------------------------------------ fingers

    private Geo Fingers()
    {
        var g = new Geo();
        for (int f = 0; f < 5; f++)
        {
            var bones = new[] { "R Finger" + f, "R Finger" + f + "1", "R Finger" + f + "2" }; var p = new Vector3[4]; for (int i = 0; i < 3; i++) p[i] = _f.At(bones[i]);
            // the tip: the farthest point that hangs on the last bone
            Vector3 way = (p[2] - p[1]).normalized; int last = _f.Bone(bones[2]); float far = 0; foreach (Geo.Vert v in _gloveGeo.V) if (v.W.Of(last) > 0.6f) far = Mathf.Max(far, Vector3.Dot(v.P - p[2], way)); p[3] = p[2] + way * far;
            Vector3 back = f == 0 ? new Vector3(0.30f, 0.30f, 0.95f) : N; if (f == 1) back = (N + S * 0.12f).normalized; if (f == 4) back = (N - S * 0.12f).normalized;
            for (int i = 0; i < 3; i++) g.Add(Phalanx(p[i], p[i + 1], back, bones[i], f == 0 && i == 0 ? 0.20f : i == 0 ? 0.24f : -0.02f, i == 2 ? 0.95f : 1.10f, i == 2));
        }
        return g;
    }

    /// <summary>A plate over the back and the sides of one finger bone; it widens to the front, so the next one slides under it when the hand closes.</summary>
    private Geo Phalanx(Vector3 from, Vector3 to, Vector3 back, string bone, float t0, float t1, bool tip)
    {
        Vector3 e = to - from, d = e.normalized, n = Vector3.ProjectOnPlane(back, d).normalized, s = Vector3.Cross(d, n); float[] t = tip ? new[] { t0, 0.62f, t1 } : new[] { t0, 0.62f, t1 }, lift = tip ? new[] { 0.0010f, 0.0028f, 0.0016f } : new[] { 0.0010f, 0.0034f, 0.0046f }, deg = { -92, -38, 38, 92 };
        var rad = new float[3, 4]; for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++)
            {
                // from the middle outwards: the neighbours are not in the way
                float best = 0; Vector3 q = n * Mathf.Cos(deg[j] * Mathf.Deg2Rad) + s * Mathf.Sin(deg[j] * Mathf.Deg2Rad); if (_glove.Ray(from + e * t[i], q, out float hit, out _, out _)) best = hit; rad[i, j] = Mathf.Clamp(best, 0.008f, 0.019f);
            }
        for (int i = 0; i < 3; i++) { float m = (rad[i, 0] + rad[i, 3]) * 0.5f; rad[i, 0] = Mathf.Min(rad[i, 0], m * 1.12f); rad[i, 3] = Mathf.Min(rad[i, 3], m * 1.12f); m = Mathf.Max(rad[i, 1], rad[i, 2]); rad[i, 1] = rad[i, 2] = m; }
        Vector3 P(int i, int j, float l) => from + e * t[i] + (n * Mathf.Cos(deg[j] * Mathf.Deg2Rad) + s * Mathf.Sin(deg[j] * Mathf.Deg2Rad)) * (rad[i, j] + l);
        // the flat top must clear the round finger below it: its corners stand further out
        return Patch(3, 4, (i, j) => P(i, j, lift[i] + (j == 0 || j == 3 ? 0 : rad[i, j] * 0.16f)), (i, j) => P(i, j, -0.0015f), Finger, _f.On(bone), d, n, 25);
    }

    // ------------------------------------------------------------------------------------------------ plates

    /// <summary>A plate from a grid of points on its upper side; its edges are closed down to "low".</summary>
    private Geo Patch(int R, int C, Func<int, int, Vector3> top, Func<int, int, Vector3> low, int kind, Geo.Weights on, Vector3 along, Vector3 outward, float sharp)
    {
        var g = new Geo(); _id++; var x = new float[C]; var y = new float[R]; int mid = R / 2, half = C / 2;
        for (int j = 1; j < C; j++) x[j] = x[j - 1] + (top(mid, j) - top(mid, j - 1)).magnitude; for (int i = 1; i < R; i++) y[i] = y[i - 1] + (top(i, half) - top(i - 1, half)).magnitude; const float side = 0.004f;
        for (int i = -1; i <= R; i++) for (int j = -1; j <= C; j++)
            {
                int a = Mathf.Clamp(i, 0, R - 1), b = Mathf.Clamp(j, 0, C - 1); bool rim = a != i || b != j; Vector3 p = rim ? low(a, b) : top(a, b);
                float edge = rim ? -side : Mathf.Min(Mathf.Min(x[b], x[C - 1] - x[b]), Mathf.Min(y[a], y[R - 1] - y[a]));
                g.V.Add(new Geo.Vert { P = p, O = p, N = outward, Src = -1, Uv = new Vector2(x[b] + (j < 0 ? -side : j >= C ? side : 0) + _id * 0.2f, y[a] + (i < 0 ? -side : i >= R ? side : 0)), Q = new Vector4(y[a] / y[R - 1], x[b] / x[C - 1], kind, edge), W = on });
            }
        int W = C + 2; for (int i = 0; i < R + 1; i++) for (int j = 0; j < C + 1; j++)
            {
                int a = i * W + j, b = a + 1, c = a + W, e = c + 1; if ((i == 0 || i == R) && (j == 0 || j == C)) { g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(Z.Plate); g.Zone.Add(Z.Plate); continue; }
                g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(Z.Plate); g.Zone.Add(Z.Plate);
            }
        g = GeoTools.DropSlivers(g); float o = 0; for (int t = 0; t < g.Tris; t++) o += Vector3.Dot(Vector3.Cross(g.V[g.T[t * 3 + 1]].P - g.V[g.T[t * 3]].P, g.V[g.T[t * 3 + 2]].P - g.V[g.T[t * 3]].P), outward); if (o < 0) GeoTools.Flip(g);
        return Harden(g, sharp);
    }

    private static Geo Outward(Geo g, Func<Vector3, Vector3> way)
    {
        g = GeoTools.DropSlivers(g); float o = 0; for (int t = 0; t < g.Tris; t++) o += Vector3.Dot(Vector3.Cross(g.V[g.T[t * 3 + 1]].P - g.V[g.T[t * 3]].P, g.V[g.T[t * 3 + 2]].P - g.V[g.T[t * 3]].P), way(g.Mid(t))); if (o < 0) GeoTools.Flip(g); return g;
    }

    /// <summary>Edges that are sharper than the angle stay sharp in the light: every triangle corner gets the mean normal of the faces that are nearly parallel to its own.</summary>
    public static Geo Harden(Geo g, float angle)
    {
        var face = new Vector3[g.Tris]; var at = new Dictionary<(int, int, int), List<int>>(); float min = Mathf.Cos(angle * Mathf.Deg2Rad);
        for (int t = 0; t < g.Tris; t++)
        {
            Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P; face[t] = Vector3.Cross(b - a, c - a);
            for (int k = 0; k < 3; k++) { var key = Geo.Key(g.V[g.T[t * 3 + k]].P); if (!at.TryGetValue(key, out var l)) at[key] = l = new List<int>(); l.Add(t); }
        }
        var r = new Geo(); var made = new Dictionary<(int, int, int, int), int>();
        for (int t = 0; t < g.Tris; t++)
        {
            for (int k = 0; k < 3; k++)
            {
                int i = g.T[t * 3 + k]; Geo.Vert v = g.V[i]; Vector3 n = Vector3.zero; foreach (int o in at[Geo.Key(v.P)]) if (Vector3.Dot(face[o].normalized, face[t].normalized) > min) n += face[o]; v.N = n.normalized;
                var key = (i, Mathf.RoundToInt(v.N.x * 200), Mathf.RoundToInt(v.N.y * 200), Mathf.RoundToInt(v.N.z * 200)); if (!made.TryGetValue(key, out int j)) { j = r.V.Count; made[key] = j; r.V.Add(v); }
                r.T.Add(j);
            }
            r.Zone.Add(g.Zone[t]);
        }
        return r;
    }

    // ------------------------------------------------------------------------------------------------ paints

    /// <summary>Polished steel. There is nothing to mirror on a phone, so the room is painted into it: a bright sky, a dark horizon, a light floor.</summary>
    public static Paint Steel(Color steel, Color trim, Color glow) => (in Texel t, ref Pixel p) =>
    {
        var m = new Vector3(t.N.x * Mathf.Sign(t.O.x), t.N.y, t.N.z); int kind = Mathf.RoundToInt(t.Q.z); float edge = t.Q.w, x = t.Q.x, y = t.Q.y; Vector3 o = new Vector3(Mathf.Abs(t.O.x), t.O.y, t.O.z) - H; float u = Vector3.Dot(o, D), w = Vector3.Dot(o, S);
        float look = Vector3.Dot(m, N) + 0.22f * Vector3.Dot(m, S) + 0.16f * (Brush.Fbm(new Vector3(u * 14, w * 14, 2), 2) - 0.5f) + (kind == Finger ? 0.20f * (x - 0.5f) : 0.12f * Mathf.Sin(u * 38));
        float v = 0.58f + 0.34f * Brush.Step(0.30f, 0.95f, look) + 0.20f * Mathf.Exp(-Mathf.Pow((look - 0.52f) / 0.10f, 2)) - 0.26f * Mathf.Exp(-Mathf.Pow((look - 0.18f) / 0.16f, 2)) + 0.12f * Brush.Step(-0.1f, -0.8f, look);
        float brushed = Brush.Noise(new Vector3(u * 60, w * 1500, 7)) - 0.5f, wear = Brush.Fbm(t.O * 70f, 3); v *= 1 + 0.07f * brushed; v *= 0.93f + 0.14f * wear; Color c = Brush.Times(steel, v);
        float scratch = 0; for (int i = 0; i < 3; i++) { float turn = 0.5f + i * 0.9f, q = u * Mathf.Cos(turn) + w * Mathf.Sin(turn), r = w * Mathf.Cos(turn) - u * Mathf.Sin(turn); scratch = Mathf.Max(scratch, Brush.Step(0.90f, 0.97f, Brush.Noise(new Vector3(q * 900, r * 45, i * 9)))); }
        c = Color.Lerp(c, Brush.Times(steel, 1.40f), scratch * Brush.Step(0.45f, 0.62f, wear) * 0.40f);
        float gloss = 0.80f - 0.22f * wear, line = 0;

        if (kind == Sleeve)
        {
            bool rim = x < -0.5f || x > 1.5f; if (x < -0.5f) c = Color.Lerp(Brush.Times(trim, 0.45f + 0.75f * v), Brush.Times(steel, 1.35f), Brush.Step(0.60f, 0.72f, wear) * 0.35f);
            // panels between the two rims: seams along the arm, rivets below the rims, a lit groove
            float along = Mathf.Clamp01(x), k = Mathf.Repeat(y * 5 + 0.5f, 1), seam = rim ? 0 : Brush.Step(0.030f, 0.012f, Mathf.Min(k, 1 - k)); c = Color.Lerp(c, Brush.Hex("0d0f16"), seam); c = Color.Lerp(c, Brush.Times(steel, 1.4f), rim ? 0 : Brush.Step(0.065f, 0.045f, Mathf.Min(k, 1 - k)) * (1 - seam) * 0.45f); p.Height -= seam * 0.0010f;
            line = rim ? 0 : Brush.Line(along - 0.075f, 0.028f, 0.020f); float dark = rim ? 0 : Brush.Step(0.10f, 0.0f, along) + Brush.Step(0.90f, 1.0f, along); c = Color.Lerp(c, Brush.Times(c, 0.35f), Mathf.Clamp01(dark) * (1 - line));
        }
        else
        {
            // bare metal on the edges, where the plates rub against each other
            float bright = Brush.Step(0.0026f, 0.0010f, edge) * Brush.Step(-0.0008f, 0.0002f, edge), groove = kind == Finger ? 0 : Brush.Line(edge - 0.0052f, 0.0008f, 0.0008f); c = Color.Lerp(c, Brush.Hex("eef3ff"), bright * (0.45f + 0.45f * wear)); c = Color.Lerp(c, Brush.Times(steel, 0.28f), groove * 0.8f); p.Height -= groove * 0.0008f; p.Height += bright * 0.0002f;
        }
        if (kind == Shield) { Vector3 e = o + H - Elbow; x = (Vector3.Dot(e, F) - 0.080f) / 0.136f; y = 0.5f + Vector3.Dot(e, FS) / 0.075f; line = Brush.Line(y - 0.5f, 0.030f, 0.014f) * Brush.Between(x, 0.24f, 0.78f, 0.02f); float slot = Brush.Line(y - 0.5f, 0.062f, 0.014f) * Brush.Between(x, 0.215f, 0.805f, 0.015f); c = Color.Lerp(c, Brush.Hex("10131c"), slot * (1 - line)); p.Height -= slot * 0.0012f; foreach (float at in Bolts) { float r = new Vector2((x - at) * 0.136f, (Mathf.Abs(y - 0.5f) - 0.30f) * 0.075f).magnitude, bolt = Brush.Step(0.0036f, 0.0028f, r); c = Color.Lerp(c, Brush.Times(steel, 0.25f), Brush.Step(0.0050f, 0.0038f, r)); c = Color.Lerp(c, Brush.Times(steel, 1.25f), bolt); p.Height += bolt * 0.0010f; } }
        if (kind == Hand && edge > 0) { float r = Mathf.Abs(y - 0.5f), v2 = Brush.Line(r - 0.24f - 0.06f * x, 0.012f, 0.012f) * Brush.Between(x, 0.16f, 0.88f, 0.03f); c = Color.Lerp(c, Brush.Times(steel, 0.26f), v2 * 0.85f); p.Height -= v2 * 0.0008f; }
        if (edge < 0) c = Color.Lerp(c, Brush.Times(steel, 0.30f), Brush.Step(0, -0.002f, edge) * (kind == Sleeve ? 0.6f : 0.85f));
        c = Color.Lerp(c, glow, line); p.A = c; p.Metal = 1 - line; p.Gloss = gloss; p.Skin = 0; p.Glow = line * 0.9f; p.Bump = 0;
    };
    private static readonly float[] Bolts = { 0.30f, 0.72f };

    /// <summary>What lies below the plates: dark steel, ribs around the wrist and the fingers.</summary>
    public static Paint Under(Color dark) => (in Texel t, ref Pixel p) =>
    {
        Vector3 o = new Vector3(Mathf.Abs(t.O.x), t.O.y, t.O.z), q = o - H, m = new Vector3(t.N.x * Mathf.Sign(t.O.x), t.N.y, t.N.z); float a = Paints.AlongForearm(o), u = Vector3.Dot(q, D), w = Vector3.Dot(q, S), h = Vector3.Dot(q, N), wear = Brush.Fbm(t.O * 50f, 3);
        float wrist = Brush.Step(0.272f, 0.262f, a), finger = Mathf.Max(Brush.Step(0.128f, 0.134f, u), Brush.Step(0.066f, 0.072f, w) * Brush.Step(0.040f, 0.050f, u)), rib = 0.5f + 0.5f * Mathf.Sin(a * 820), ring = Mathf.Abs(Mathf.Repeat(u / 0.0085f, 1) - 0.5f) * 2, cut = Brush.Step(0.80f, 0.95f, ring);
        // the palm: soft pads with grooves between them
        float gx = Mathf.Abs(Mathf.Repeat((u + w * 0.35f) / 0.030f, 1) - 0.5f) * 2, gy = Mathf.Abs(Mathf.Repeat((w - u * 0.10f) / 0.034f + 0.5f, 1) - 0.5f) * 2, pad = Mathf.Max(Brush.Step(0.90f, 0.97f, gx), Brush.Step(0.91f, 0.98f, gy)) * Brush.Step(0.004f, -0.004f, h);
        float look = Vector3.Dot(m, N) * 0.6f + Vector3.Dot(m, S) * 0.5f, sheen = 0.80f + 0.35f * Mathf.Exp(-Mathf.Pow((look - 0.35f) / 0.22f, 2)) + 0.25f * Mathf.Exp(-Mathf.Pow((look + 0.45f) / 0.20f, 2)), hand = Mathf.Lerp(sheen * (1 - 0.55f * pad), sheen * (1.10f - 0.70f * cut), finger), s = Mathf.Lerp(hand, 0.35f + 1.05f * rib, wrist);
        p.A = Brush.Times(dark, s * (0.84f + 0.32f * wear)); p.Metal = 0.85f; p.Gloss = 0.56f - 0.14f * wear - 0.2f * Mathf.Max(cut * finger, pad) * (1 - wrist); p.Skin = 0; p.Bump = 0; p.Height = Mathf.Lerp(Mathf.Lerp(-pad * 0.0007f, -cut * 0.0009f, finger), rib * 0.0010f, wrist);
    };
}
