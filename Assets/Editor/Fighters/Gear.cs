using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Clothes and equipment that the base models do not have.</summary>
public static class Gear
{
    /// <summary>Cloth band around the head with a knot at the back and two loose ends on own bones.</summary>
    public static Geo Headband(Figure f, Geo head, float y, float tilt, float height, float knotY, bool tails = true, float tail = 0.44f, float width = 0.036f)
    {
        var s = new Surf(head); Vector3 axis = Quaternion.Euler(tilt, 0, 0) * Vector3.up, c = new Vector3(0, y, 0.012f); float h = height * 0.5f;
        var g = GeoTools.Band(s, c, axis, Vector3.forward, new[] { new Vector2(-h, 0.0005f), new Vector2(-h, 0.0042f), new Vector2(-h * 0.45f, 0.0054f), new Vector2(h * 0.45f, 0.0054f), new Vector2(h, 0.0040f), new Vector2(h, 0.0005f) }, 28, Z.Headband, _ => f.On("Head"), 3);
        if (!tails) return g;
        // knot: where the band crosses the back
        s.Ray(new Vector3(0, knotY, -0.5f), Vector3.forward, out float t, out _, out _); Vector3 k = new Vector3(0, knotY, -0.5f + t - 0.006f); Geo.Weights on = f.On("Head");
        var knot = GeoTools.Tube(new[] { k + new Vector3(0, 0.013f, 0.004f), k + new Vector3(0, 0.010f, -0.006f), k + new Vector3(0, 0, -0.011f), k + new Vector3(0, -0.010f, -0.006f), k + new Vector3(0, -0.013f, 0.004f) }, u => new Vector2(0.020f, 0.016f) * (0.7f + 0.5f * Mathf.Sin(u * Mathf.PI)), Vector3.back, 6, Z.Headband, _ => on);
        g.Add(knot);
        for (int side = -1; side <= 1; side += 2) g.Add(Tail(f, side < 0 ? "RibbonL" : "RibbonR", "Head", k + new Vector3(side * 0.004f, 0, -0.008f), new Vector3(side * 0.16f, side < 0 ? -0.30f : -0.52f, -1f), tail * (side < 0 ? 1.08f : 0.90f), width, side * 24f, side * 0.7f));
        return g;
    }

    /// <summary>A loose cloth end with its own chain of four bones, wavy, a little wider at the end.</summary>
    public static Geo Tail(Figure f, string name, string parent, Vector3 from, Vector3 dir, float length, float width, float twist, float phase, int zone = Z.Ribbon, float wave = 1, int bones = 4)
    {
        dir.Normalize(); Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(side, dir); var pts = new List<Vector3>(); const int N = 12;
        for (int i = 0; i <= N; i++) { float u = i / (float)N; pts.Add(from + dir * (length * u) + up * (Mathf.Sin(u * 5.2f + phase) * 0.030f * u * wave * length / 0.44f) + side * (Mathf.Sin(u * 3.4f + phase * 2) * 0.018f * u * wave * length / 0.44f)); }
        var joints = new List<Vector3>(); for (int i = 0; i <= bones; i++) joints.Add(pts[Mathf.RoundToInt(i * N / (float)bones)]);
        int[] b = f.Chain(name, parent, joints);
        Geo.Weights W(float u)
        {
            float k = u * bones - 0.5f; int i = Mathf.Clamp(Mathf.FloorToInt(k), 0, bones - 1), j = Mathf.Min(bones - 1, i + 1); float w = Mathf.Clamp01(k - i); var r = new Geo.Weights();
            if (u < 0.5f / bones) { float a = u * bones * 2; r.Add(f.Bone(parent), 1 - a); r.Add(b[0], a); } else { r.Add(b[i], 1 - w); r.Add(b[j], w); }
            r.Normalize(); return r;
        }
        return GeoTools.Strip(pts, u => width * (0.55f + 0.45f * Mathf.Min(1, u * 5)) * (u > 0.93f ? 1 - (u - 0.93f) * 3f : 1), u => Quaternion.AngleAxis(twist * u + Mathf.Sin(u * 6 + phase) * 14, dir) * up, zone, W);
    }

    /// <summary>A hood that is not worn: a roll of cloth around the back of the neck that falls down to a point between the shoulder blades. Q: x = around 0..1, y = from the lining over the roll to the tip 0..1.</summary>
    public static Geo HoodDown(Geo body, float drop = 0.185f, float thick = 1, int zone = Z.Hood)
    {
        var s = new Surf(body); var on = Like(body); const int N = 24, R = 5, H = 6; var g = new Geo(); var seat = new Vector3[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float a = Mathf.Lerp(-140, 140, i / (float)N) * Mathf.Deg2Rad, k = Mathf.Abs(a) / (140 * Mathf.Deg2Rad); Vector3 p = new Vector3(Mathf.Sin(a) * Mathf.Lerp(0.096f, 0.112f, k), 0, -0.018f - 0.090f * Mathf.Cos(a));
            p.y = s.Ray(new Vector3(p.x, 1.75f, p.z), Vector3.down, out float t, out _, out _) ? 1.75f - t : 1.50f; seat[i] = p;
        }
        for (int r = 0; r < 4; r++) { var c = (Vector3[])seat.Clone(); for (int i = 1; i < N; i++) c[i].y = Mathf.Max(seat[i].y, (seat[i - 1].y + seat[i + 1].y) * 0.5f); seat = c; }
        float around = 0;
        for (int i = 0; i <= N; i++)
        {
            float deg = Mathf.Lerp(-140, 140, i / (float)N), k = Mathf.Abs(deg) / 140, fall = Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(deg) / 92), 0.85f), r = Mathf.Lerp(0.031f, 0.006f, Mathf.Pow(k, 2.6f)) * thick; Vector3 d = new Vector3(seat[i].x, 0, seat[i].z + 0.018f).normalized, c = seat[i] + Vector3.up * (r * 0.62f);
            float wave = 1 + 0.13f * Mathf.Sin(deg * 0.16f) + 0.08f * Mathf.Sin(deg * 0.37f + 1); if (i > 0) around += (seat[i] - seat[i - 1]).magnitude; float along = 0; Vector3 last = Vector3.zero;
            for (int j = 0; j <= R + H; j++)
            {
                Vector3 p;
                if (j <= R) { float t = Mathf.Lerp(215, 5, j / (float)R) * Mathf.Deg2Rad; p = c + d * (Mathf.Cos(t) * r * 1.25f * wave) + Vector3.up * (Mathf.Sin(t) * r * wave); }
                else
                {
                    float q = (j - R) / (float)H; Vector3 side = c + d * (r * Mathf.Lerp(1.25f, 0.5f, q)) - Vector3.up * (r * 0.9f * q), low = side;
                    if (fall > 0) { Vector3 o = seat[i] + new Vector3(d.x * 0.030f * Mathf.Sin(q * 2.2f), 0, 0); o.y = c.y - drop * fall * q; Vector3 bk = new Vector3(d.x * 0.35f, 0, -1).normalized; if (s.Ray(new Vector3(o.x, o.y, -0.5f), Vector3.forward, out float t, out _, out _)) low = new Vector3(o.x, o.y, -0.5f + t) + bk * (Mathf.Lerp(r * 1.1f, 0.003f, q * q) + 0.030f * thick * Mathf.Sin(Mathf.PI * Mathf.Pow(q, 1.3f)) * fall); }
                    p = Vector3.Lerp(side, low, Mathf.Clamp01(fall * 5));
                }
                if (j > 0) along += (p - last).magnitude; last = p;
                g.V.Add(new Geo.Vert { P = p, O = p, N = d, Src = -1, Uv = new Vector2(around, along), Q = new Vector4(i / (float)N, j / (float)(R + H), fall, 0), W = on(p) });
            }
        }
        const int M = R + H + 1; for (int i = 0; i < N; i++) for (int j = 0; j < M - 1; j++) { int a = i * M + j, b = a + 1, c = a + M, e = c + 1; g.T.AddRange(new[] { a, b, c, b, e, c }); g.Zone.Add(zone); g.Zone.Add(zone); }
        g = GeoTools.DropSlivers(g).RecalcNormals(); float o2 = 0; foreach (Geo.Vert v in g.V) if (v.Q.y > 0.2f && v.Q.y < 0.45f) o2 += v.N.y; if (o2 < 0) GeoTools.Flip(g).RecalcNormals(); return g;
    }

    /// <summary>Two cords that hang from the front ends of the hood.</summary>
    public static Geo Cords(Geo body, float x, float top, float length, int zone = Z.Trim, float thick = 0.0065f)
    {
        var s = new Surf(body); var on = Like(body); var g = new Geo();
        for (int side = -1; side <= 1; side += 2)
        {
            var line = new List<Vector3>(); for (int i = 0; i <= 7; i++) { float u = i / 7f; var o = new Vector3(side * (x + 0.012f * Mathf.Sin(u * 2.4f)), top - length * (side < 0 ? 1 : 0.9f) * u, 0.5f); line.Add(s.Ray(o, Vector3.back, out float t, out _, out _) ? o + Vector3.back * (t - 0.006f) : o + Vector3.back * 0.38f); }
            Geo.Weights w = on(line[3]); g.Add(GeoTools.Tube(line, u => Vector2.one * thick * (u > 0.86f ? 1.35f : 1), Vector3.forward, 5, zone, _ => w));
        }
        return g;
    }

    /// <summary>A wide cloth belt with a knot and two loose ends at the hip. "angle": where the knot sits (0 = front, 90 = the right hip).</summary>
    public static Geo Sash(Figure f, Geo body, float y, float height, float angle, float tail = 0.42f, float width = 0.060f, float tilt = 5, bool tails = true)
    {
        var s = new Surf(body); Vector3 axis = Quaternion.Euler(tilt, 0, 0) * Vector3.up, c = new Vector3(0, y, 0); float h = height * 0.5f;
        var g = GeoTools.Band(s, c, axis, Vector3.forward, new[] { new Vector2(-h, 0.001f), new Vector2(-h, 0.0085f), new Vector2(-h * 0.35f, 0.0125f), new Vector2(h * 0.1f, 0.0075f), new Vector2(h * 0.55f, 0.0115f), new Vector2(h, 0.0080f), new Vector2(h, 0.001f) }, 30, Z.Sash, null, 3);
        if (!tails) return g;
        Vector3 d = Quaternion.Euler(0, angle, 0) * Vector3.forward, o = c + d * 0.5f; s.Ray(o, -d, out float t, out _, out _); Vector3 k = o - d * (t - 0.012f), side = Vector3.Cross(Vector3.up, d); Geo.Weights w = Like(body)(k);
        g.Add(GeoTools.Blob(k + d * 0.006f, new Vector3(0.030f, 0.026f, 0.030f), Z.Sash, _ => w, u => d * (0.004f * Mathf.Sin(u.y * 7)), 8, 5));
        for (int i = -1; i <= 1; i += 2) g.Add(Tail(f, i < 0 ? "SashA" : "SashB", "Pelvis", k + side * (i * 0.012f) + Vector3.down * 0.012f, new Vector3(d.x * 0.16f + side.x * i * 0.20f, -1, d.z * 0.16f + side.z * i * 0.20f), tail * (i < 0 ? 1.0f : 0.82f), width, i * 30f, 1.3f + i * 0.8f, Z.Sash, 0.8f));
        return g;
    }

    /// <summary>A hood that is worn: cloth from the edge of the face to the back of the head, down to the collar. Q: x = 1 on the edge .. 0 behind it, y = from the edge to the back, z = around.</summary>
    public static Geo HoodUp(Geo head, Geo.Weights on, float lift = 0.021f, int zone = Z.Hood)
    {
        var s = new Surf(head); const int N = 40, R = 9; var c = new Vector3(0, 1.712f, 0.005f); var rad = new float[N, R + 1]; var dir = new Vector3[N, R + 1]; Geo.Weights neck = Geo.Weights.One(FighterSkeleton.Common.Index("Bip001 Neck"));
        for (int i = 0; i < N; i++)
        {
            // i = 0 is the nape, the middle of the row the forehead
            float a = (i / (float)N * 2 - 1) * 180, open = Figure.Table(Mathf.Abs(a), 0, 60, 60, 61, 95, 63, 125, 67, 146, 76, 160, 93, 180, 119), psi = a * Mathf.Deg2Rad;
            for (int j = 0; j <= R; j++)
            {
                float th = Mathf.Lerp(open, 180, Mathf.Pow(j / (float)R, 1.15f)) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(psi) * Mathf.Sin(th), Mathf.Cos(psi) * Mathf.Sin(th), Mathf.Cos(th)); dir[i, j] = d;
                float far = Mathf.Lerp(0.40f, 0.20f, GeoTools.Step(-0.3f, -0.75f, d.y)); rad[i, j] = s.Ray(c + d * far, -d, out float t, out _, out _) ? far - t : 0.11f;
            }
        }
        // the cloth is stretched over ears and neck
        for (int r = 0; r < 8; r++)
        {
            var o = (float[,])rad.Clone(); for (int i = 0; i < N; i++) for (int j = 0; j <= R; j++) { float m = o[(i + 1) % N, j] + o[(i + N - 1) % N, j]; int n = 2; if (j > 0) { m += o[i, j - 1]; n++; } if (j < R) { m += o[i, j + 1]; n++; } m /= n; rad[i, j] = r < 5 ? Mathf.Max(o[i, j], m) : Mathf.Lerp(o[i, j], m, 0.6f); }
        }
        var g = new Geo(); var len = new float[N + 1]; float wide = 0; var p = new Vector3[N + 1, R + 1];
        for (int i = 0; i <= N; i++) for (int j = 0; j <= R; j++)
            {
                Vector3 d = dir[i % N, j], q = c + d * (rad[i % N, j] + lift + 0.0022f * Mathf.Sin(i * 1.1f + j * 0.7f) * GeoTools.Step(0.3f, -0.5f, d.y)); float up = GeoTools.Step(0, 0.8f, d.y), rear = GeoTools.Step(0.3f, -0.6f, d.z);
                q += new Vector3(0, 0.010f * up, -0.015f * rear * GeoTools.Step(-0.2f, 0.5f, d.y)); q.z += (j == 0 ? 0.020f : j == 1 ? 0.007f : 0) * GeoTools.Step(-0.5f, 0.2f, d.y);
                var side = new Vector2(q.x, q.z + 0.005f); float min = Mathf.Lerp(0.086f, 0.106f, GeoTools.Step(1.69f, 1.57f, q.y)); if (q.y < 1.70f && side.magnitude < min) { side = Vector2.Lerp(side, side.normalized * min, GeoTools.Step(1.70f, 1.67f, q.y)); q = new Vector3(side.x, q.y, side.y - 0.005f); } p[i, j] = q;
            }
        for (int i = 1; i <= N; i++) { wide = (p[i, 4] - p[i - 1, 4]).magnitude; len[i] = len[i - 1] + wide; }
        for (int i = 0; i <= N; i++) { float along = 0; for (int j = 0; j <= R; j++) { if (j > 0) along += (p[i, j] - p[i, j - 1]).magnitude; g.V.Add(new Geo.Vert { P = p[i, j], O = p[i, j], N = dir[i % N, j], Src = -1, Uv = new Vector2(len[i], along), Q = new Vector4(j == 0 ? 1 : 0, j / (float)R, i / (float)N, 0), W = Geo.Weights.Lerp(neck, on, GeoTools.Step(1.565f, 1.64f, p[i, j].y)) }); } }
        const int M = R + 1; for (int i = 0; i < N; i++) for (int j = 0; j < R; j++) { int a = i * M + j, b = a + 1, e = a + M, h = e + 1; g.T.AddRange(new[] { a, b, e, b, h, e }); g.Zone.Add(zone); g.Zone.Add(zone); }
        g = GeoTools.DropSlivers(g); float o2 = 0; for (int t = 0; t < g.Tris; t++) { Geo.Vert A = g.V[g.T[t * 3]], B = g.V[g.T[t * 3 + 1]], C = g.V[g.T[t * 3 + 2]]; o2 += Vector3.Dot(Vector3.Cross(B.P - A.P, C.P - A.P), A.N); } if (o2 < 0) GeoTools.Flip(g);
        g.RecalcNormals(); return GeoTools.Rim(g, 0.025f, Z.Cuff);
    }

    /// <summary>Mask or scarf in front of the face, smoothed over nose and lips; the face below is pressed in. Q: x, y = place on the mask seen from the front (metres).</summary>
    public static Geo Mask(Geo head, float top, float low, float lift = 0.011f, int zone = Z.Visor, float side = 0.076f, float rear = 0.022f)
    {
        float In(Vector3 p) => Mathf.Min(Mathf.Min(top - p.y, p.y - low), Mathf.Min(p.z - rear, side - Mathf.Abs(p.x))); Geo g = GeoTools.Refine(head, (a, b) => (a - b).magnitude > 0.016f && a.z > -0.01f && a.y > 1.56f && a.y < 1.82f).Take(t => true); g = GeoTools.DropSlivers(g.Clip(v => In(v.P))); g = GeoTools.DropSlivers(g); g.SetZone(zone); GeoTools.Relax(g, v => GeoTools.Step(0.0005f, 0.010f, In(v.P)), 20);
        Vector3[] n = g.SmoothNormals(); for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.P += (n[i] + Vector3.forward * 0.6f * GeoTools.Step(0.03f, 0.07f, v.P.z)).normalized * lift; v.O = v.P; v.Src = -1; v.Q = new Vector4(v.P.x, v.P.y, 0, 0); v.Uv = new Vector2(v.P.x * (1 + 0.6f * Mathf.Abs(v.P.x) / 0.07f) + Mathf.Sign(v.P.x) * Mathf.Max(0, 0.07f - v.P.z) * 0.7f, v.P.y); g.V[i] = v; }
        g.RecalcNormals(); GeoTools.Sink(head, g, 0.0035f, 0.045f); return GeoTools.Rim(g, 0.010f, Z.Cuff);
    }

    /// <summary>Plain band around the neck, an arm or a leg.</summary>
    public static Geo Band(Geo body, float y, float height, float lift, int zone, Geo.Weights on, float tilt = 18) => Band(body, new Vector3(0, y, -0.012f), Quaternion.Euler(tilt, 0, 0) * Vector3.up, height, lift, zone, _ => on, 20);
    public static Geo Band(Geo body, Vector3 centre, Vector3 axis, float height, float lift, int zone, Func<Vector3, Geo.Weights> on, int around = 16, float reach = 0.16f)
    {
        float h = height * 0.5f; return GeoTools.Band(new Surf(body), centre, axis, Vector3.forward, new[] { new Vector2(-h, 0), new Vector2(-h, lift), new Vector2(0, lift * 1.15f), new Vector2(h, lift), new Vector2(h, 0) }, around, zone, on, 3, null, reach);
    }

    /// <summary>Thin chain around the neck with a pendant: a tube that is painted as links.</summary>
    public static Geo Necklace(Geo body, float round, float low, Func<Vector3, Geo.Weights> on, float pendant, float thick = 0.0060f)
    {
        var s = new Surf(body); Vector3 Down(float x, float z) { float y = 1.46f; for (int i = -1; i <= 1; i++) if (s.Ray(new Vector3(x + i * 0.004f + 0.0007f, 1.75f, z), Vector3.down, out float t, out _, out _)) y = Mathf.Max(y, 1.75f - t); return new Vector3(x, y + 0.004f, z); }
        Vector3 Front(float x, float y) => new Vector3(x, y, (s.Ray(new Vector3(x, y, 0.6f), Vector3.back, out float t, out _, out _) ? 0.6f - t : 0.12f) + 0.005f);
        var half = new List<Vector3> { Down(0, -round * 0.95f), Down(round * 0.62f, -round * 0.72f), Down(round * 0.97f, -0.012f), Down(round * 0.90f, round * 0.50f) }; float top = half[3].y; half.Add(Front(round * 0.66f, Mathf.Lerp(top, low, 0.50f))); half.Add(Front(round * 0.32f, Mathf.Lerp(top, low, 0.86f)));
        var line = new List<Vector3>(half) { Front(0, low) }; for (int i = half.Count - 1; i >= 0; i--) line.Add(new Vector3(-half[i].x, half[i].y, half[i].z)); var curve = GeoTools.Curve(line, 4);
        Geo g = GeoTools.Tube(curve, _ => Vector2.one * thick, Vector3.up, 4, Z.Chain, u => on(curve[Mathf.Clamp(Mathf.RoundToInt(u * (curve.Count - 1)), 0, curve.Count - 1)]), 0, true);
        if (pendant > 0) { Vector3 c = Front(0, low - pendant * 0.9f) + Vector3.forward * 0.003f; Geo.Weights w = on(c); g.Add(GeoTools.Blob(c, new Vector3(pendant * 0.62f, pendant, pendant * 0.24f), Z.StrapMetal, _ => w, null, 6, 4)); }
        return g;
    }

    /// <summary>Chain of real links from the front of the belt to the hip pocket. side: 1 = the right hip.</summary>
    public static Geo BeltChain(Geo legs, int side, float y, float sag = 0.115f, float link = 0.030f, float from = 20, float to = 128)
    {
        var s = new Surf(legs); var on = Like(legs); int pelvis = FighterSkeleton.Common.Index("Bip001 Pelvis"); var p = new List<Vector3>();
        for (int i = 0; i <= 6; i++) { float u = i / 6f, a = Mathf.Lerp(from, to, u) * side * Mathf.Deg2Rad; var o = new Vector3(0, y - sag * Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 0.8f), 0); var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); p.Add(s.Ray(o + d * 0.6f, -d, out float t, out _, out _) ? o + d * (0.6f - t + 0.010f) : o + d * 0.17f); }
        return Chain(p, q => Geo.Weights.Lerp(on(q), Geo.Weights.One(pelvis), 0.55f), link, 0.0062f, Z.StrapMetal, 6, 3);
    }

    /// <summary>A long tail of hair on its own bones. "way": points from the knot on; Q.x runs from the root to the tips.</summary>
    public static Geo Ponytail(Figure f, string name, string parent, Vector3 knot, IList<Vector3> way, float width, int bones, int zone = Z.HairTie, int lobes = 6)
    {
        var p = new List<Vector3> { knot }; foreach (Vector3 w in way) p.Add(knot + w); var line = GeoTools.Curve(p, 3); int n = line.Count; var len = new float[n]; for (int i = 1; i < n; i++) len[i] = len[i - 1] + (line[i] - line[i - 1]).magnitude;
        Vector3 At(float u) { float s = Mathf.Clamp01(u) * len[n - 1]; int i = 1; while (i < n - 1 && len[i] < s) i++; return Vector3.Lerp(line[i - 1], line[i], (s - len[i - 1]) / Mathf.Max(1e-5f, len[i] - len[i - 1])); }
        var joints = new List<Vector3>(); for (int i = 0; i <= bones; i++) joints.Add(At(i / (float)bones)); int[] b = f.Chain(name, parent, joints); int up = f.Bone(parent); var g = new Geo();
        Geo.Weights W(float u) { float k = u * bones - 0.5f; int i = Mathf.Clamp(Mathf.FloorToInt(k), 0, bones - 1), j = Mathf.Min(bones - 1, i + 1); float w = Mathf.Clamp01(k - i); var r = new Geo.Weights(); if (u < 0.5f / bones) { float a = u * bones * 2; r.Add(up, 1 - a); r.Add(b[0], a); } else { r.Add(b[i], 1 - w); r.Add(b[j], w); } r.Normalize(); return r; }
        for (int l = 0; l <= lobes; l++)
        {
            bool core = l == 0; float a = l * 2 * Mathf.PI / lobes, end = core ? 1 : 0.80f + 0.17f * Mathf.Abs(Mathf.Sin(l * 2.7f)); const int R = 9; var c = new List<Vector3>();
            for (int i = 0; i <= R; i++) { float u = i / (float)R * end; Vector3 d = (At(u + 0.02f) - At(u - 0.02f)).normalized, x = Vector3.Cross(d, Vector3.right).sqrMagnitude > 0.05f ? Vector3.right : Vector3.up; x = Vector3.ProjectOnPlane(x, d).normalized; Vector3 y = Vector3.Cross(d, x); float spread = core ? 0 : width * 0.52f * Mathf.Sin(Mathf.Clamp01(u * 1.15f + 0.12f) * Mathf.PI) * (1 + 0.25f * Mathf.Sin(u * 7 + l)); c.Add(At(u) + (x * Mathf.Cos(a + u * 0.9f) * 1.1f + y * Mathf.Sin(a + u * 0.9f) * 0.8f) * spread); }
            float full = core ? 1.0f : 0.62f; g.Add(GeoTools.Tube(c, t => new Vector2(width, width * 0.72f) * (full * Mathf.Lerp(0.55f, 1, GeoTools.Step(0, 0.25f, t)) * Mathf.Pow(1 - t * 0.985f, 0.55f)), Vector3.right, 5, zone, t => W(t * end), l));
        }
        for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.Uv = new Vector2(v.Uv.x, v.Uv.y); g.V[i] = v; }
        return g;
    }

    /// <summary>Points of a closed line around the body at the given height function; angle 0 = front.</summary>
    public static List<Vector3> Around(Surf on, Vector3 centre, Func<float, float> height, float lift, int n, bool close = true)
    {
        var r = new List<Vector3>(); for (int i = 0; i < n + (close ? 1 : 0); i++) { float a = i % n * 2 * Mathf.PI / n; Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), o = new Vector3(centre.x, height(i % n / (float)n), centre.z); r.Add(on.Ray(o + d * 0.6f, -d, out float t, out _, out _) ? o + d * (0.6f - t + lift) : o + d * 0.1f); }
        return r;
    }

    /// <summary>Torn edge: small pointed rags along the open edge between two materials.</summary>
    public static Geo Rags(Geo cloth, Func<Geo.Vert, bool> edge, float length, int zone, int seed, Func<Geo.Vert, Vector3> dir, float step = 0.014f)
    {
        var g = new Geo(); var r = new System.Random(seed); Vector3[] n = cloth.SmoothNormals();
        foreach (var (a, b) in cloth.Rims())
        {
            Geo.Vert va = cloth.V[a], vb = cloth.V[b]; if (!edge(va) || !edge(vb)) continue; float len = (vb.P - va.P).magnitude; int parts = Mathf.Max(1, Mathf.RoundToInt(len / step));
            for (int i = 0; i < parts; i++)
            {
                Geo.Vert p = Geo.Vert.Lerp(va, vb, i / (float)parts), q = Geo.Vert.Lerp(va, vb, (i + 1f) / parts), m = Geo.Vert.Lerp(p, q, 0.2f + 0.6f * (float)r.NextDouble());
                float l = length * (0.25f + 0.95f * (float)(r.NextDouble() * r.NextDouble() + 0.15)); Vector3 nn = n[a]; m.P += dir(m).normalized * l + nn * (l * 0.12f);
                int k = g.V.Count; for (int s = 0; s < 2; s++) for (int c = 0; c < 3; c++) { Geo.Vert v = c == 0 ? p : c == 1 ? q : m; v.O = v.P; v.P -= nn * (s == 0 ? 0 : 0.0012f); v.N = s == 0 ? nn : -nn; v.Q = new Vector4(c == 2 ? 1 : 0, 0, s, 0); v.Src = -1; v.Uv = new Vector2((c == 0 ? 0 : c == 1 ? 1 : 0.5f) * len / parts, c == 2 ? l : 0) + new Vector2(k * 0.1f, 0); g.V.Add(v); }
                Vector3 f = Vector3.Cross(g.V[k + 1].P - g.V[k].P, g.V[k + 2].P - g.V[k].P);
                if (Vector3.Dot(f, nn) > 0) { g.T.AddRange(new[] { k, k + 1, k + 2, k + 3, k + 5, k + 4 }); } else { g.T.AddRange(new[] { k, k + 2, k + 1, k + 3, k + 4, k + 5 }); }
                g.Zone.Add(zone); g.Zone.Add(zone);
            }
        }
        return g;
    }

    /// <summary>A hanging chain between points; every link is a flat ring turned by 90 degrees.</summary>
    public static Geo Chain(IList<Vector3> points, Func<Vector3, Geo.Weights> on, float link = 0.020f, float thick = 0.0045f, int zone = Z.Chain, int R = 8, int sides = 4)
    {
        var line = GeoTools.Curve(points, 24); var len = new float[line.Count]; for (int i = 1; i < len.Length; i++) len[i] = len[i - 1] + (line[i] - line[i - 1]).magnitude; int n = Mathf.Max(2, Mathf.RoundToInt(len[len.Length - 1] / (link * 0.74f))); var g = new Geo();
        Vector3 At(float s) { int i = 1; while (i < len.Length - 1 && len[i] < s) i++; return Vector3.Lerp(line[i - 1], line[i], (s - len[i - 1]) / Mathf.Max(1e-5f, len[i] - len[i - 1])); }
        for (int k = 0; k < n; k++)
        {
            float s = len[len.Length - 1] * (k + 0.5f) / n; Vector3 c = At(s), d = (At(s + 0.004f) - At(s - 0.004f)).normalized, u = Vector3.Cross(d, Vector3.Cross(Vector3.up, d).sqrMagnitude > 0.01f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(d, u); if (k % 2 == 1) (u, w) = (w, -u); u = (u + w * 0.35f).normalized; w = Vector3.Cross(d, u);
            var ring = new List<Vector3>(); for (int i = 0; i <= R; i++) { float a = i % R * 2 * Mathf.PI / R; ring.Add(c + d * (Mathf.Cos(a) * link * 0.5f) + u * (Mathf.Sin(a) * link * 0.34f)); }
            Geo.Weights ww = on(c); Geo l = GeoTools.Tube(ring, _ => Vector2.one * thick, w, sides, zone, _ => ww, 0, true); for (int i = 0; i < l.V.Count; i++) { Geo.Vert v = l.V[i]; v.Uv = new Vector2(v.Q.y * 0.016f, v.Q.x * 0.050f); l.V[i] = v; } g.Add(l);
        }
        return g;
    }

    /// <summary>Weights of the nearest point of another part: things that lie on it move with it.</summary>
    public static Func<Vector3, Geo.Weights> Like(Geo body) { var s = new Surf(body); return p => { Surf.Near n = s.Nearest(p, 0.3f); return n.Ok ? s.At(n.Tri, n.Bary).W : Geo.Weights.One(0); }; }
}
