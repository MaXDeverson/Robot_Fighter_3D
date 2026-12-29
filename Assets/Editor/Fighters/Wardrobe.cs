using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A fighter while he is getting dressed: the bare body, the head and everything that is worn. Every garment is fitted to the
/// body, hides the skin below it and is added to the figure at the end.
/// </summary>
public sealed class Wardrobe
{
    public Geo Torso, Head, Legs; public readonly List<Geo> Worn = new List<Geo>(); public readonly Figure Body;
    /// <summary>Surface that belts, hoods and chains lie on: body plus the garments that are already worn.</summary>
    public Geo Outside { get { Geo g = Torso.Copy().Add(Legs ?? new Geo()); foreach (Geo w in Worn) g.Add(w); return g; } }
    /// <summary>Head, neck and body without clothes.</summary>
    public Geo Skin => Torso.Copy().Add(Head);
    /// <summary>Everything together.</summary>
    public Geo All { get { Geo g = Outside; return g.Add(Head); } }

    public Wardrobe(Figure body, Geo head, bool hands = true)
    {
        Body = body; Torso = FighterParts.BareTorso(); Head = head; GeoTools.Join(ref Head, ref Torso, FighterParts.NeckPoint, FighterParts.NeckUp);
        if (!hands) Torso = Torso.Take(t => Torso.Zone[t] != Z.Glove && Torso.Zone[t] != Z.Bracer);
    }

    public Wardrobe Wear(Geo g) { Worn.Add(g); return this; }
    /// <summary>Takes away what lies well under another garment.</summary>
    private static void Hide(Geo g, Geo below) { Geo c = GeoTools.Tuck(g, below, 0.09f, 0.004f, 0.016f); g.V.Clear(); g.V.AddRange(c.V); g.T.Clear(); g.T.AddRange(c.T); g.Zone.Clear(); g.Zone.AddRange(c.Zone); }
    /// <summary>Limit for tops under a vest: no straps on the shoulders and at the nape, they would look out beside the collar.</summary>
    public static float UnderVest(Geo.Vert v) => Mathf.Min(1.512f - v.O.y, Mathf.Max(1.45f - v.O.y, v.O.z + 0.030f));

    /// <summary>A hard plate that follows the body. "cover": above 0 where it lies.</summary>
    public Geo Plate(Func<Geo.Vert, float> cover, float lift, float bulge, int zone = Z.Pad)
    {
        Torso = GeoTools.Refine(Torso, (a, b) => (a - b).magnitude > 0.030f && Mathf.Abs(a.x) > 0.15f && Mathf.Abs(a.x) < 0.44f && a.y > 1.28f); Geo c = GeoTools.DropSlivers(Torso.Clip(cover)); GeoTools.Relax(c, v => GeoTools.Step(0, 0.02f, cover(v)), 8);
        Geo g = GeoTools.Shell(c, v => lift + bulge * GeoTools.Step(0, 0.030f, cover(v)), lift + 0.003f, zone, zone); Torso = GeoTools.DropSlivers(Torso.Clip(v => 0.014f - cover(v))); Worn.Add(g); return g;
    }

    /// <summary>Softer muscles where the weight is above zero; clothes and pictures are measured on the new surface.</summary>
    public Wardrobe Soften(Func<Vector3, float> weight, int rounds)
    {
        GeoTools.Relax(Torso, v => weight(v.P), rounds); for (int i = 0; i < Torso.V.Count; i++) { Geo.Vert v = Torso.V[i]; v.O = v.P; Torso.V[i] = v; } return this;
    }

    /// <summary>Open vest of the punk with its collar, armholes torn or clean.</summary>
    public Geo Vest(float rags = 0.034f, float gap = 0.010f, Geo over = null, float hem = 0, float collar = 0, Geo sleeves = null)
    {
        Geo vest = FighterParts.Take(FighterRig.En, Z.Vest); if (hem > 0) vest = GeoTools.DropSlivers(vest.Clip(v => v.P.y - hem)); if (collar > 0) vest = GeoTools.DropSlivers(vest.Clip(v => collar - v.P.y)); GeoTools.Dress(vest, over == null ? Torso : Torso.Copy().Add(over), gap); GeoTools.Sink(Torso, vest, 0.007f, 0.035f, v => Mathf.Abs(v.P.x) < 0.30f); if (over != null) { GeoTools.Sink(over, vest, 0.005f, 0.035f); Hide(over, vest); } if (sleeves != null) GeoTools.Sink(sleeves, vest, 0.004f, 0.045f);
        Torso = GeoTools.Tuck(Torso, vest, 0.09f, 0.006f, 0.03f, v => Mathf.Abs(v.P.x) < 0.30f && v.P.y < 1.60f); Worn.Add(vest);
        if (rags > 0) Worn.Add(Gear.Rags(vest, v => Mathf.Abs(v.P.x) > 0.17f && v.P.y > 1.22f, rags, Z.Tatter, 3, v => new Vector3(Mathf.Sign(v.P.x), -0.35f, 0), 0.019f));
        return vest;
    }

    /// <summary>Fingerless gloves of the bearded man (leather, or a bandage when they are painted so).</summary>
    public Geo Gloves(bool tight = false)
    {
        Geo g = FighterParts.Take(FighterRig.P1, Z.Glove); GeoTools.Dress(g, Torso, 0.004f);
        if (tight) { var s = new Surf(Torso); g.Bend(v => { float a = Paints.AlongForearm(v.P), k = GeoTools.Step(0.235f, 0.190f, a); if (k <= 0) return v.P; Surf.Near n = s.Nearest(v.P, 0.08f); return n.Ok ? Vector3.Lerp(v.P, n.P + n.N * 0.0035f, k) : v.P; }); } GeoTools.Sink(Torso, g, 0.004f, 0.03f, v => Mathf.Abs(v.P.x) > 0.45f);
        Torso = GeoTools.Tuck(Torso, g, 0.05f, 0.004f, 0.03f, v => Mathf.Abs(v.P.x) > 0.45f); Worn.Add(g); return g;
    }

    /// <summary>T-shirt of the bearded man over the common body.</summary>
    public Geo Tee(float gap = 0.006f, float wide = 0)
    {
        Geo g = FighterParts.Take(FighterRig.P1, Z.Shirt); if (wide > 0) g = GeoTools.DropSlivers(g.Clip(v => wide - Mathf.Abs(v.P.x))); GeoTools.Dress(g, Torso, gap); GeoTools.Sink(Torso, g, 0.006f, 0.035f); Torso = GeoTools.Tuck(Torso, g, 0.08f, 0.006f, 0.03f); Worn.Add(g); return g;
    }

    /// <summary>A tight top cut out of the body itself. "cover": above 0 where the cloth is.</summary>
    public Geo Tight(Func<Geo.Vert, float> cover, float lift, int zone = Z.Top, int rim = Z.Rim, Func<Geo.Vert, float> extra = null, float fine = 0.022f)
    {
        Torso = GeoTools.Refine(Torso, (a, b) => (a - b).magnitude > fine && Mathf.Abs(a.x) < 0.26f && a.y > 1.05f && a.y < 1.58f); Geo c = Torso.Clip(cover); Vector3[] n = c.SmoothNormals();
        Geo g = GeoTools.Shell(GeoTools.DropSlivers(c), v => lift + (extra?.Invoke(v) ?? 0), lift + 0.004f, zone, rim); Torso = GeoTools.DropSlivers(Torso.Clip(v => 0.012f - cover(v))); Worn.Add(g); return g;
    }

    /// <summary>Usual outline of a tank top: neck cut-outs in front and at the back, straps, armholes, hem. Metres on the common body.</summary>
    public static float TankLine(Geo.Vert v, float front = 1.445f, float back = 1.50f, float strap = 0.118f, float half = 0.030f, float hem = 1.075f, float arm = 1.33f)
    {
        float x = Mathf.Abs(v.O.x), y = v.O.y; float low = Mathf.Lerp(front, back, GeoTools.Step(0.045f, -0.085f, v.O.z)); float k = x / (strap - half); float neck = low + 0.115f * k * k * k - y;     // open above the curve
        float a = Mathf.Clamp01((y - arm) / 0.12f), side = Mathf.Lerp(0.215f, strap + half, a * a * (3 - 2 * a)) - x; return Mathf.Min(Mathf.Min(neck, side), y - hem);
    }

    /// <summary>Sleeves: cloth around the arms from the shoulder to "end" (metres from the shoulder joint; 0.25 elbow, 0.50 wrist).</summary>
    public Geo Sleeves(float end, float loose, int seed, float start = 0.00f, int zone = Z.Sleeve)
    {
        float S(Vector3 p) { float a = Paints.AlongArm(p), f = Paints.AlongForearm(p); return f > 0 ? 0.245f + f : a; }
        Geo c = GeoTools.Refine(Torso, (a, b) => (a - b).magnitude > 0.030f && Mathf.Abs(a.x) > 0.20f && S(a) < end + 0.05f).Clip(v => Mathf.Abs(v.P.x) < 0.17f ? -1 : Mathf.Min(S(v.P) - start, end - S(v.P)));
        Geo g = GeoTools.Shell(GeoTools.DropSlivers(c), v => { float s = S(v.O), k = Mathf.InverseLerp(start, end, s), f = Brush.Ridge(new Vector3(s * 26 + seed, v.O.y * 9 + v.O.z * 11, v.O.z * 13), 2); return loose * (0.55f + 0.45f * Mathf.Sin(k * Mathf.PI * 0.9f)) + loose * 0.7f * (f - 0.4f) + (k > 0.86f ? loose * 0.5f * (k - 0.86f) / 0.14f : 0); }, 0.012f, zone, Z.Cuff);
        Torso = GeoTools.DropSlivers(Torso.Clip(v => Mathf.Abs(v.P.x) < 0.20f ? 1 : Mathf.Max(start + 0.012f - S(v.P), S(v.P) - end + 0.012f))); Worn.Add(g); return g;
    }

    /// <summary>Bare legs around the joints: thigh, knee cap, calf and ankle are shaped by hand. Q: x = angle 0..1 from the front, y = height.</summary>
    public static Geo BareLegs(float top, float low, float girth = 1)
    {
        var sk = FighterSkeleton.Common; const int N = 16; int R = Mathf.CeilToInt((top - low) / 0.032f); var g = new Geo(); float E(float y, float at, float wide) => Mathf.Exp(-Mathf.Pow((y - at) / wide, 2));
        foreach (int s in new[] { -1, 1 })
        {
            string q = "Bip001 " + (s > 0 ? "R " : "L "); int th = sk.Index(q + "Thigh"), ca = sk.Index(q + "Calf"), fo = sk.Index(q + "Foot"); Vector3 hip = new Vector3(s * 0.094f, 0.953f, 0.040f), knee = new Vector3(s * 0.130f, 0.538f, 0.046f), foot = new Vector3(s * 0.165f, 0.131f, -0.028f); int k0 = g.V.Count;
            for (int j = 0; j <= R; j++)
            {
                float y = Mathf.Lerp(low, top, j / (float)R); Vector3 c = y > knee.y ? Vector3.LerpUnclamped(knee, hip, (y - knee.y) / (hip.y - knee.y)) : Vector3.LerpUnclamped(foot, knee, (y - foot.y) / (knee.y - foot.y)); c.y = y;
                float r0 = Figure.Table(y, 0.10f, 0.036f, 0.17f, 0.034f, 0.22f, 0.036f, 0.30f, 0.043f, 0.38f, 0.051f, 0.44f, 0.053f, 0.50f, 0.050f, 0.545f, 0.053f, 0.60f, 0.059f, 0.70f, 0.073f, 0.80f, 0.085f, 0.92f, 0.092f);
                var w = new Geo.Weights(); float calf = GeoTools.Step(0.61f, 0.47f, y), at = GeoTools.Step(0.19f, 0.11f, y) * 0.85f; w.Add(th, 1 - calf); w.Add(ca, calf * (1 - at)); w.Add(fo, calf * at); w.Normalize();
                for (int i = 0; i <= N; i++)
                {
                    // the seam runs down the inner side
                    float a = (i / (float)N * 2 - 0.5f) * Mathf.PI; Vector3 d = new Vector3(Mathf.Sin(a) * s, 0, Mathf.Cos(a)); float back = Mathf.Max(0, -d.z), front = Mathf.Max(0, d.z), outer = Mathf.Max(0, d.x * s), inner = Mathf.Max(0, -d.x * s);
                    float r = r0 + back * 0.021f * E(y, 0.425f, 0.066f) + outer * 0.006f * E(y, 0.44f, 0.060f) + inner * 0.005f * E(y, 0.40f, 0.050f) + front * 0.008f * E(y, 0.545f, 0.026f) - back * 0.009f * E(y, 0.550f, 0.036f) + front * 0.012f * E(y, 0.71f, 0.10f) + front * inner * 0.016f * E(y, 0.605f, 0.035f) + outer * 0.007f * E(y, 0.70f, 0.10f) + back * 0.008f * E(y, 0.71f, 0.09f) + front * front * 0.004f * E(y, 0.34f, 0.10f);
                    Vector3 p = c + d * (r * Mathf.Lerp(1, girth, GeoTools.Step(0.33f, 0.45f, y))); g.V.Add(new Geo.Vert { P = p, O = p, N = d, Src = -1, Uv = new Vector2(i / (float)N * 0.36f + (s > 0 ? 1 : 0), y), Q = new Vector4(Mathf.Repeat(a / (2 * Mathf.PI), 1), y, s, 0), W = w });
                }
            }
            for (int j = 0; j < R; j++) for (int i = 0; i < N; i++) { int a = k0 + j * (N + 1) + i, b = a + 1, c = a + N + 1, e = c + 1; g.T.AddRange(s > 0 ? new[] { a, b, c, b, e, c } : new[] { a, c, b, b, c, e }); g.Zone.Add(Z.Leg); g.Zone.Add(Z.Leg); }
        }
        // the winding must look outwards
        float o = 0; for (int t = 0; t < g.Tris; t++) { Geo.Vert A = g.V[g.T[t * 3]], B = g.V[g.T[t * 3 + 1]], C = g.V[g.T[t * 3 + 2]]; o += Vector3.Dot(Vector3.Cross(B.P - A.P, C.P - A.P), A.N); } if (o < 0) GeoTools.Flip(g); return g.RecalcNormals();
    }

    /// <summary>Bare foot from the sneaker: lower, narrower, without the edge of the sole.</summary>
    public static Geo Feet()
    {
        Geo g = GeoTools.Symmetric(FighterParts.Take(FighterRig.P2, Z.Shoe, Z.Sole)); g.SetZone(Z.Foot);
        g.Bend(v => { Vector3 p = v.P; float s = Mathf.Sign(p.x), cx = 0.135f, x = Mathf.Abs(p.x) - cx, toe = GeoTools.Step(0.04f, 0.17f, p.z), up = GeoTools.Step(0.0f, 0.09f, p.y); return new Vector3(s * (cx + x * Mathf.Lerp(0.80f, 0.86f, toe)), p.y * Mathf.Lerp(0.96f, 0.62f, toe * up), -0.03f + (p.z + 0.03f) * 0.87f); });
        return g.RecalcNormals();
    }

    /// <summary>A high, smooth waistband over the upper edge of the trousers, painted like them.</summary>
    public Geo Yoke(float low, float top, float lift, int zone = Z.Trousers)
    {
        Geo on = Outside; const int R = 7; var p = new List<Vector2> { new Vector2((low - top) * 0.5f, 0.0005f) }; for (int i = 0; i <= R; i++) p.Add(new Vector2(Mathf.Lerp(low - top, top - low, i / (float)R) * 0.5f, lift)); p.Add(new Vector2((top - low) * 0.5f, 0));
        Geo g = GeoTools.Band(new Surf(on), new Vector3(0, (low + top) * 0.5f, 0), Vector3.up, Vector3.forward, p, 36, zone, Gear.Like(on), 3); Worn.Add(g);
        Torso = GeoTools.DropSlivers(Torso.Clip(v => Mathf.Abs(v.P.x) > 0.3f ? 1 : v.P.y - (top - 0.020f))); return g;        // the skin below would look out at the hips
    }

    /// <summary>Takes belt, buckle and pockets out of the waist of the trousers; height and girth stay.</summary>
    public static Geo SmoothWaist(Geo g, float from, float to, float top)
    {
        // the upper edge becomes a level line
        var edge = new HashSet<(int, int, int)>(); foreach (var (e, h) in g.Rims()) if (g.V[e].P.y > from && g.V[h].P.y > from) { edge.Add(Geo.Key(g.V[e].P)); edge.Add(Geo.Key(g.V[h].P)); } for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; if (edge.Contains(Geo.Key(v.P))) v.P.y = top; else v.P.y = Mathf.Min(v.P.y, top - 0.012f); g.V[i] = v; }
        var y = new float[g.V.Count]; float a = 0, b = 0; for (int i = 0; i < y.Length; i++) { Vector3 p = g.V[i].P; y[i] = p.y; if (p.y > to) a += Mathf.Sqrt(p.x * p.x + p.z * p.z); }
        GeoTools.Relax(g, v => GeoTools.Step(from, to, v.P.y), 14); for (int i = 0; i < y.Length; i++) if (y[i] > to) { Vector3 p = g.V[i].P; b += Mathf.Sqrt(p.x * p.x + p.z * p.z); } float k = b > 0 ? a / b : 1;
        for (int i = 0; i < y.Length; i++) { Geo.Vert v = g.V[i]; float w = Mathf.Lerp(1, k, GeoTools.Step(from, to, y[i])); v.P = new Vector3(v.P.x * w, y[i], v.P.z * w); g.V[i] = v; } return g;
    }

    /// <summary>Wide shorts from the slim trousers. "hem": height of the lower edge.</summary>
    public Geo Shorts(float hem, float flare, Geo from = null, int zone = Z.Shorts)
    {
        Geo g = GeoTools.DropSlivers(GeoTools.Refine((from ?? FighterParts.SlimLegs()).Clip(v => v.P.y - hem), (a, b) => (a - b).magnitude > 0.05f)); g.SetZone(zone);
        // wide cloth hangs from the thigh and does not follow the shin
        var sk = FighterSkeleton.Common; for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; string q = v.P.x > 0 ? "Bip001 R " : "Bip001 L "; int ca = sk.Index(q + "Calf"), th = sk.Index(q + "Thigh"); if (v.W.B0 == ca) v.W.B0 = th; if (v.W.B1 == ca) v.W.B1 = th; if (v.W.B2 == ca) v.W.B2 = th; if (v.W.B3 == ca) v.W.B3 = th; var w = new Geo.Weights(); w.Add(v.W.B0, v.W.W0); w.Add(v.W.B1, v.W.W1); w.Add(v.W.B2, v.W.W2); w.Add(v.W.B3, v.W.W3); w.Normalize(); v.W = w; g.V[i] = v; }
        g.Bend(v =>
        {
            float k = GeoTools.Step(0.96f, hem, v.P.y), s = Mathf.Sign(v.P.x); var c = new Vector3(s * Mathf.Lerp(0.105f, 0.120f, k), v.P.y, -0.005f); Vector3 d = v.P - c; d.y = 0; float a = Mathf.Atan2(d.z, d.x * s), w = 1 + 0.16f * Mathf.Sin(a * 5 + s * 0.6f) * k; float inner = GeoTools.Step(0.2f, -0.6f, d.normalized.x * s);
            return v.P + d.normalized * (0.010f + flare * k * w * (1 - 0.65f * inner));
        });
        // the source has a belt with a buckle and pockets: a smooth waist lies under the waistband
        SmoothWaist(g, 0.925f, 0.965f, 1.035f); g.RecalcNormals(); if (Legs != null) GeoTools.Sink(Legs, g, 0.004f, 0.05f, v => v.P.y > hem + 0.05f); g = GeoTools.Rim(g, 0.022f, Z.Rim, null, p => p.y < 0.9f); Worn.Add(g); return g;
    }
}
