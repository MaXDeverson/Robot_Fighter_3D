using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>How a face is painted (head of the bearded man, with or without his beard).</summary>
public sealed class FaceLook
{
    public SkinTone Tone; public Color Hair = Brush.Hex("1d1613"), Iris = Brush.Hex("5a3a1e"), Lips = Brush.Hex("b3654f");
    public float Beard = 0, Stubble = 0, Scalp = 1, Brow = 1, LipPower = 0.35f, Liner = 0.35f, Contrast = 1, EyeGlow = 0;
    public Color? BrowColour, BeardColour, IrisRight; public Paint Extra;
    /// <summary>Own brows instead of the painted ones: x = metres from the middle, y = height, z = half thickness.</summary>
    public Vector3[] BrowLine; public float Sideburn = 0, Mouth = 0.6f, Lash = 0, Relief = 0.9f;
    /// <summary>How much of the painted light and shadow of the source is replaced by an even skin (0..1).</summary>
    public float Even = 0;
    /// <summary>Full painted lips (women).</summary>
    public bool FullLips;
}

/// <summary>Ready materials that the recipes share.</summary>
public static class Paints
{
    public static Paint Then(this Paint a, Paint b) => (in Texel t, ref Pixel p) => { a(in t, ref p); b(in t, ref p); };
    private static float Tap(float[] m, Vector2 uv)
    {
        float x = uv.x * 1024 - 0.5f, y = uv.y * 1024 - 0.5f; int x0 = Mathf.Clamp((int)x, 0, 1022), y0 = Mathf.Clamp((int)y, 0, 1022); float fx = Mathf.Clamp01(x - x0), fy = Mathf.Clamp01(y - y0);
        return Mathf.Lerp(Mathf.Lerp(m[y0 * 1024 + x0], m[y0 * 1024 + x0 + 1], fx), Mathf.Lerp(m[(y0 + 1) * 1024 + x0], m[(y0 + 1) * 1024 + x0 + 1], fx), fy);
    }

    // ------------------------------------------------------------------------------------------------ people

    public static Paint Skin(SkinTone tone, float contrast = 1) => (in Texel t, ref Pixel p) =>
    {
        p.A = Brush.Skin(in t, tone, contrast); p.Skin = 1; float wet = Brush.Fbm(t.O * 34f, 3); p.Gloss = tone.Gloss * (0.72f + 0.56f * wet); p.Bump = 1;
    };

    /// <summary>Head of the bearded man: clean skin first, then shaved hair, brows, beard, lips.</summary>
    public static Paint Face(FaceLook k) => (in Texel t, ref Pixel p) =>
    {
        Texel q = t; q.C = FighterRig.Sample(FighterParts.Colour[3], 1024, t.Uv.x, t.Uv.y); q.Shade = Brush.Lum(q.C) / Brush.Lum(FighterParts.Mean(3, Z.Head)); q.Src = 3;
        Color raw = FighterRig.Sample(FighterParts.Colour[0], 1024, t.Uv.x, t.Uv.y); float rl = Brush.Lum(raw); if (k.Even > 0) { q.Shade = Mathf.Lerp(q.Shade, 1.04f, k.Even); q.C = Color.Lerp(q.C, FighterParts.Mean(3, Z.Head), k.Even); }
        Color c = Brush.Skin(in q, k.Tone, k.Contrast); float gloss = k.Tone.Gloss * (0.8f + 0.5f * Brush.Fbm(t.O * 40f, 3));
        float x = Mathf.Abs(t.O.x), y = t.O.y, z = t.O.z; float beard = Tap(FighterParts.Beard, t.Uv) * (1 - Brush.Step(0.040f, 0.020f, z) * Brush.Step(1.645f, 1.630f, y)), brow = Tap(FighterParts.Brow, t.Uv), scalp = Tap(FighterParts.Scalp, t.Uv);
        // corners of the mouth and the chin: no hard painted lines
        float round = Brush.Step(1.5f, 1.0f, new Vector2(x / 0.040f, (y - 1.655f) / 0.026f).magnitude) * Brush.Step(0.06f, 0.08f, z), slit = Brush.Step(0.0050f, 0.0022f, Mathf.Abs(y - 1.6655f)) * Brush.Step(0.027f, 0.023f, x); q.Shade = Mathf.Lerp(q.Shade, Mathf.Max(q.Shade, 0.86f), round * (1 - slit) * k.Mouth); c = Brush.Skin(in q, k.Tone, k.Contrast);
        if (k.Sideburn > 0 && z > 0.006f && y < 1.77f) scalp *= Brush.Step(k.Sideburn - 0.005f, k.Sideburn + 0.004f, y + 0.006f * Brush.Noise(new Vector3(t.O.z * 700, 1, t.O.x * 20)) - 0.25f * Mathf.Max(0, z - 0.030f));
        // lips
        float lip = Brush.Step(1.15f, 1.0f, new Vector2(x / 0.029f, (y - 1.6645f) / (y > 1.6645f ? 0.0055f : 0.0085f)).magnitude) * Brush.Step(0.09f, 0.10f, z); if (k.FullLips) lip = 0; c = Color.Lerp(c, Brush.Times(k.Lips, Mathf.Clamp(q.Shade * 1.05f, 0.25f, 1.4f)), lip * k.LipPower); gloss = Mathf.Lerp(gloss, 0.62f, lip * 0.7f);
        if (k.FullLips)
        {
            const float mid = 1.6652f; float half = 0.0250f, up = 0.0064f * Mathf.Pow(Mathf.Max(0, 1 - x * x / (half * half)), 0.75f) * (1 - 0.24f * Mathf.Exp(-x * x / 1.3e-5f)), down = 0.0092f * Mathf.Pow(Mathf.Max(0, 1 - x * x / (0.0228f * 0.0228f)), 0.62f), at = y - mid - 0.0008f * (x / half) * (x / half), h = at > 0 ? up : down;
            float full = h > 0.0002f ? Brush.Step(1.10f, 0.90f, Mathf.Abs(at) / h) * Brush.Step(0.085f, 0.095f, z) : 0; Color lc = Brush.Times(k.Lips, at > 0 ? 0.88f : 1.06f + 0.42f * Mathf.Exp(-Mathf.Pow((at + 0.0042f) / 0.0019f, 2)) * Mathf.Exp(-x * x / 6e-5f)); float gap = Brush.Step(0.0011f, 0.0004f, Mathf.Abs(at)) * Brush.Step(half + 0.0015f, half - 0.001f, x);
            c = Color.Lerp(c, lc, full * k.LipPower); c = Color.Lerp(c, Brush.Times(k.Lips, 0.34f), gap * Brush.Step(0.085f, 0.095f, z) * 0.9f); gloss = Mathf.Lerp(gloss, 0.66f, full); float under = Mathf.Exp(-Mathf.Pow((at + 0.0125f) / 0.0022f, 2)) * Mathf.Exp(-x * x / 1.2e-4f) * Brush.Step(0.085f, 0.095f, z); c = Color.Lerp(c, k.Tone.Deep, under * 0.22f);
        }
        // darker lids
        float lid = Brush.Step(1.0f, 0.55f, new Vector2((x - 0.031f) / 0.023f, (y - 1.7325f) / 0.0125f).magnitude) * Brush.Step(0.07f, 0.085f, z); c = Color.Lerp(c, Brush.Times(k.Tone.Deep, 0.55f), lid * k.Liner);
        // shaved sides and the beard keep the painted hair
        Color hair = k.Hair, bc = k.BeardColour ?? k.Hair; float fine = Brush.Noise(new Vector3(t.O.x * 900, t.O.y * 420, t.O.z * 900));
        c = Color.Lerp(c, Brush.Times(hair, 0.55f + 1.6f * rl + 0.30f * fine), scalp * k.Scalp); gloss = Mathf.Lerp(gloss, 0.30f, scalp * k.Scalp);
        if (k.Stubble > 0) c = Color.Lerp(c, Brush.Times(bc, 1.15f), beard * k.Stubble * (0.55f + 0.45f * fine));
        if (k.Beard > 0) { c = Color.Lerp(c, Brush.Times(bc, 0.55f + 3.2f * rl + 0.35f * fine), beard * k.Beard); gloss = Mathf.Lerp(gloss, 0.36f, beard * k.Beard); }
        if (k.BrowLine != null) { brow = z < 0.05f ? 0 : Stroke(new Vector2(x, y), k.BrowLine) * (0.72f + 0.40f * Brush.Noise(new Vector3(x * 260 + y * 520, y * 900 - x * 300, 3))); rl = 0.12f; }
        c = Color.Lerp(c, Brush.Times(k.BrowColour ?? k.Hair, 0.75f + 1.2f * rl), Mathf.Clamp01(brow) * k.Brow);
        if (k.Lash > 0) { float up = Stroke(new Vector2(x, y), LashLine) * Brush.Step(0.06f, 0.075f, z); c = Color.Lerp(c, Brush.Hex("0d0709"), up * k.Lash); }
        p.A = c; p.Gloss = gloss; p.Skin = 1 - Mathf.Clamp01(scalp * k.Scalp + beard * k.Beard); p.Bump = t.Src == 3 ? k.Relief * (1 - 0.8f * Brush.Step(1.655f, 1.640f, y) * Brush.Step(1.595f, 1.605f, y)) : 1f; if (k.Beard > 0) p.Bump *= 1 - 0.7f * beard; k.Extra?.Invoke(in t, ref p);
    };

    private static readonly Vector3[] LashLine = { new Vector3(0.017f, 1.7315f, 0.0008f), new Vector3(0.024f, 1.7372f, 0.0016f), new Vector3(0.034f, 1.7388f, 0.0021f), new Vector3(0.043f, 1.7352f, 0.0021f), new Vector3(0.050f, 1.7365f, 0.0006f) };
    /// <summary>A line with changing thickness; 1 = on it.</summary>
    public static float Stroke(Vector2 p, Vector3[] line)
    {
        float best = 0; for (int i = 0; i + 1 < line.Length; i++) { Vector2 a = line[i], d = (Vector2)line[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-12f, d.sqrMagnitude)), h = Mathf.Lerp(line[i].z, line[i + 1].z, t); best = Mathf.Max(best, 1 - Brush.Step(h * 0.70f, h * 1.25f, (p - a - d * t).magnitude)); }
        return best;
    }

    /// <summary>Eyes: white, iris with a dark ring, pupil and a spot of light. Sizes in metres on the common head.</summary>
    public static Paint Eye(FaceLook k, float cx = 0.0305f, float cy = 1.7300f, float iris = 0.0062f) => (in Texel t, ref Pixel p) =>
    {
        float dx = t.O.x - Mathf.Sign(t.O.x) * cx, dy = t.O.y - cy, r = Mathf.Sqrt(dx * dx + dy * dy) / iris; Color white = Color.Lerp(Brush.Hex("e9e3df"), Brush.Hex("a58a86"), Brush.Step(1.1f, 2.6f, r)); white = Brush.Times(white, 1 - 0.45f * Brush.Step(0.0005f, 0.0065f, dy));
        Color tone = t.O.x > 0 && k.IrisRight.HasValue ? k.IrisRight.Value : k.Iris; float ray = Brush.Noise(new Vector3(Mathf.Atan2(dy, dx) * 6, r * 2, 1)); Color i = Color.Lerp(Brush.Times(tone, 0.55f), Brush.Times(tone, 1.75f), Mathf.Clamp01(0.45f * ray + 0.6f * Brush.Step(0.5f, -0.9f, dy / iris)) * Brush.Step(0.25f, 0.7f, r)); i = Color.Lerp(i, Brush.Hex("0c0807"), Brush.Step(0.80f, 1.0f, r) * 0.85f); i = Color.Lerp(i, Brush.Hex("060405"), Brush.Step(0.46f, 0.36f, r));
        Color c = Color.Lerp(i, white, Brush.Step(0.96f, 1.10f, r)); float spot = Brush.Step(0.30f, 0.16f, new Vector2(dx / iris + 0.38f, dy / iris - 0.40f).magnitude); c = Color.Lerp(c, Color.white, spot);
        p.A = c; p.Gloss = 0.85f; p.Skin = 0; p.Bump = 0; p.Occlusion = 0.75f; p.Glow = Mathf.Max(spot * 0.25f, k.EyeGlow * Brush.Step(1.05f, 0.9f, r) * Brush.Step(0.30f, 0.45f, r));
    };

    // ------------------------------------------------------------------------------------------------ clothes

    public static Paint Cloth(Color c, float contrast = 1, float gloss = 0.16f, float light = 0.45f, float weave = 0.05f) => (in Texel t, ref Pixel p) =>
    {
        p.A = Brush.Cloth(in t, c, contrast, light); float w = Brush.Noise(t.O * 420f) - 0.5f; p.A = Brush.Times(p.A, 1 + w * weave * 2); p.Gloss = gloss; p.Height = w * 0.0002f;
    };
    public static Paint Leather(Color c, float contrast = 1, float gloss = 0.55f, float light = 0.35f) => (in Texel t, ref Pixel p) =>
    {
        p.A = Brush.Cloth(in t, c, contrast, light); float w = Brush.Fbm(t.O * 260f, 2); p.A = Brush.Times(p.A, 0.92f + 0.16f * w); p.Gloss = gloss * (0.75f + 0.5f * w); p.Height = w * 0.0003f;
    };
    public static Paint Metal(Color c, float gloss = 0.8f) => (in Texel t, ref Pixel p) => { p.A = Brush.Cloth(in t, c, 1, 0.6f); p.Gloss = gloss; p.Metal = 1; };
    public static Paint Glow(Color c, float power = 1) => (in Texel t, ref Pixel p) => { p.A = c; p.Glow = power; p.Gloss = 0.3f; p.Occlusion = 0; };

    /// <summary>Own cloth without a source: folds from noise.</summary>
    public static Paint Woven(Color c, Vector3 stretch, float depth = 0.0025f, float gloss = 0.18f, float seed = 0, float contrast = 1) => (in Texel t, ref Pixel p) =>
    {
        float f = Brush.Folds(t.O, stretch, seed); f = Brush.Step(0.25f, 0.95f, f); Color deep = Color.Lerp(c, new Color(c.r * 0.45f, c.g * 0.42f, c.b * 0.55f), contrast), high = Color.Lerp(c, Color.Lerp(c * 1.35f, Color.white, 0.14f), contrast);
        p.A = f < 0.5f ? Color.Lerp(deep, c, f * 2) : Color.Lerp(c, high, f * 2 - 1); p.A = Brush.Times(p.A, 0.97f + 0.06f * Brush.Noise(t.O * 420f)); p.Height = f * depth; p.Gloss = gloss;
    };

    /// <summary>Is this part of the glove picture bare finger skin?</summary>
    public static float Finger(in Texel t) => Brush.Step(1.30f, 1.75f, (t.C.r + 0.01f) / (t.C.b + 0.01f)) * Brush.Step(0.16f, 0.26f, Brush.Lum(t.C));

    /// <summary>Fingerless glove of the base models: skin on the fingers, leather on the hand.</summary>
    public static Paint Glove(SkinTone tone, Color leather, float gloss = 0.6f) => (in Texel t, ref Pixel p) =>
    {
        float skin = Finger(in t); Color mean = new Color(0.62f, 0.38f, 0.27f); float s = Mathf.Clamp(Brush.Lum(t.C) / Brush.Lum(mean), 0.3f, 1.6f);
        Color c = s < 1 ? Color.Lerp(tone.Deep, tone.Mid, s) : Color.Lerp(tone.Mid, tone.Light, (s - 1) * 1.2f); Color g = Brush.Cloth(in t, leather, 0.9f, 0.4f); float w = Brush.Fbm(t.O * 260f, 2);
        p.A = Color.Lerp(Brush.Times(g, 0.9f + 0.2f * w), c, skin); p.Gloss = Mathf.Lerp(gloss * (0.7f + 0.6f * w), tone.Gloss, skin); p.Skin = skin; p.Height = w * 0.0003f * (1 - skin);
    };

    /// <summary>The same glove as a cloth bandage: skin on the fingers, overlapping turns of cloth on hand and forearm.</summary>
    public static Paint Bandage(SkinTone tone, Color cloth, float width = 0.030f) => (in Texel t, ref Pixel p) =>
    {
        float skin = Finger(in t), s = Mathf.Clamp(Brush.Lum(t.C) / 0.43f, 0.3f, 1.6f); Color c = s < 1 ? Color.Lerp(tone.Deep, tone.Mid, s) : Color.Lerp(tone.Mid, tone.Light, (s - 1) * 1.2f);
        Vector2 w = Brush.Wrap(AlongForearm(t.O) + 0.004f * Mathf.Sin(t.O.y * 60), AroundForearm(t.O), width, 1); float painted = Mathf.Lerp(1, Mathf.Clamp(t.Shade, 0.45f, 1.5f), 0.35f), dirt = Brush.Fbm(t.O * 30f, 3), thread = Brush.Noise(t.O * 520f);
        Color g = Brush.Times(cloth, w.x * painted * (0.86f + 0.20f * dirt) * (0.96f + 0.08f * thread)); g = Color.Lerp(g, new Color(g.r * 0.50f, g.g * 0.46f, g.b * 0.46f), w.y * 0.75f);
        p.A = Color.Lerp(g, c, skin); p.Gloss = Mathf.Lerp(0.12f, tone.Gloss, skin); p.Skin = skin; p.Bump = Mathf.Lerp(0.35f, 1, skin); p.Height = (w.x * 0.0012f + thread * 0.0002f) * (1 - skin);
    };

    /// <summary>Bare leg without a source picture: shin, knee cap and calf are shaded by hand.</summary>
    public static Paint Leg(SkinTone tone) => (in Texel t, ref Pixel p) =>
    {
        float x = t.O.x > 0 ? 1 : -1, y = t.O.y, front = t.N.z, side = t.N.x * x; float s = 0.94f + 0.12f * front; s -= 0.16f * Brush.Step(0.35f, 0.75f, Mathf.Abs(side)) * Brush.Step(0.58f, 0.44f, y) * Brush.Step(0.28f, 0.36f, y);
        float knee = Mathf.Exp(-Mathf.Pow((y - 0.545f) / 0.022f, 2)); s += 0.12f * knee * Brush.Step(0.4f, 0.9f, front); s -= 0.20f * (Mathf.Exp(-Mathf.Pow((y - 0.578f) / 0.010f, 2)) + Mathf.Exp(-Mathf.Pow((y - 0.508f) / 0.011f, 2))) * Brush.Step(0.2f, 0.8f, front);
        s -= 0.22f * Mathf.Exp(-Mathf.Pow(t.N.x / 0.16f, 2)) * Brush.Step(-0.3f, -0.8f, front) * Brush.Step(0.33f, 0.38f, y) * Brush.Step(0.50f, 0.44f, y); float shin = Mathf.Exp(-Mathf.Pow((side - 0.18f) / 0.16f, 2)) * Brush.Step(0.5f, 0.9f, front) * Brush.Step(0.50f, 0.46f, y); s += 0.14f * shin;
        s += 0.10f * (Brush.Fbm(t.O * 24f, 3) - 0.5f); Color c = s < 1 ? Color.Lerp(tone.Deep, tone.Mid, Mathf.InverseLerp(0.35f, 1, s)) : Color.Lerp(tone.Mid, tone.Light, (s - 1) * 3f); p.A = c; p.Gloss = tone.Gloss * 0.9f; p.Skin = 1;
    };

    /// <summary>Foot in a bandage that leaves the toes free.</summary>
    public static Paint Foot(SkinTone tone, Color cloth) => (in Texel t, ref Pixel p) =>
    {
        float x = Mathf.Abs(t.O.x), z = t.O.z, y = t.O.y; float toes = Brush.Step(0.092f, 0.098f, z), heel = Brush.Step(-0.075f, -0.085f, z) * Brush.Step(0.07f, 0.05f, y); float bare = Mathf.Max(toes, heel); float s = 1.02f - 0.25f * Brush.Step(0.05f, 0.0f, y);
        if (toes > 0) { float w = (x - 0.088f) / 0.090f * 5, f = Mathf.Abs(w - Mathf.Round(w)); s *= 1 - 0.55f * Brush.Step(0.16f, 0.04f, f) * Brush.Step(0.112f, 0.125f, z); s += 0.10f * Brush.Step(0.3f, 0.5f, f); }
        Color c = s < 1 ? Color.Lerp(tone.Deep, tone.Mid, Mathf.InverseLerp(0.3f, 1, s)) : Color.Lerp(tone.Mid, tone.Light, (s - 1) * 3); Vector2 q = Brush.Wrap(z * 0.9f + y * 0.7f, 0.5f + 0.5f * t.N.x, 0.026f, 1); Color g = Brush.Times(cloth, q.x * (0.88f + 0.18f * Brush.Fbm(t.O * 30f, 3))); g = Color.Lerp(g, Brush.Times(g, 0.5f), q.y * 0.7f);
        p.A = Color.Lerp(g, c, bare); p.Skin = bare; p.Gloss = Mathf.Lerp(0.12f, tone.Gloss, bare); p.Bump = 0; p.Height = q.x * 0.001f * (1 - bare);
    };

    /// <summary>Machine arm: armour plates with seams, a dark ribbed joint in the elbow, a lit strip on the forearm. Goes over any other paint on one side of the body.</summary>
    public static Paint Cyber(Color plate, Color glow, float from, int side = 1) => (in Texel t, ref Pixel p) =>
    {
        if (t.O.x * side < 0.10f) return; float arm = OnArm(t.O); if (arm <= 0) return; float f = AlongForearm(t.O), a = f > 0 ? 0.245f + f : AlongArm(t.O), r = f > 0 ? AroundForearm(t.O) : AroundArm(t.O), on = Brush.Step(from - 0.002f, from + 0.002f, a) * arm; if (on <= 0) return;
        float wear = Brush.Fbm(t.O * 60f, 3), zig = Mathf.Clamp(Mathf.Abs(Mathf.Repeat(r * 3 + 0.2f, 1) - 0.5f) * 5 - 1.25f, -0.5f, 0.5f) * 0.014f, cut = 0, edge = 0; int part = 0; float[] at = { from + 0.058f, 0.198f, 0.286f, 0.392f, 0.482f };
        for (int i = 0; i < at.Length; i++) { bool joint = i == 1 || i == 2; float d = a - at[i] - (joint ? 0 : zig); if (d > 0) part = i + 1; d = Mathf.Abs(d); cut = Mathf.Max(cut, Brush.Step(0.0021f, 0.0010f, d)); edge = Mathf.Max(edge, Brush.Step(0.0058f, 0.0030f, d)); }
        float k = Mathf.Repeat(r * 3 + part * 0.37f, 1), split = Brush.Step(0.020f, 0.010f, Mathf.Min(k, 1 - k)); bool elbow = part == 2, hand = part == 5; if (!elbow && !hand) { cut = Mathf.Max(cut, split); edge = Mathf.Max(edge, Brush.Step(0.052f, 0.028f, Mathf.Min(k, 1 - k))); }
        float s = Mathf.Lerp(1, Mathf.Clamp(t.Shade, 0.45f, 1.7f), 0.45f) * (0.86f + 0.26f * Mathf.Sin(r * 4 * Mathf.PI + 0.7f)); Color c = Brush.Times(plate, s * (0.78f + 0.42f * wear) * (part % 2 == 1 ? 0.62f : 1));
        if (hand) { float finger = Finger(in t), l = Brush.Lum(t.C), h = Mathf.Clamp(Mathf.Lerp(l / 0.11f, l / 0.43f, finger), 0.35f, 1.5f), ring = Brush.Step(0.0030f, 0.0014f, Mathf.Abs(Mathf.Repeat(a, 0.030f) - 0.015f)) * finger; c = Brush.Times(plate, h * Mathf.Lerp(0.55f, 0.95f, finger)); cut = Mathf.Max(cut, ring * 0.85f); }
        if (elbow) { float rib = 0.5f + 0.5f * Mathf.Sin(a * 760); c = Brush.Times(Brush.Hex("23252e"), 0.5f + 0.9f * rib); }
        c = Color.Lerp(c, Brush.Times(plate, 1.75f), edge * 0.45f * (elbow ? 0 : 1)); c = Color.Lerp(c, Brush.Hex("07070b"), cut); float rivet = elbow || hand ? 0 : Brush.Step(0.0030f, 0.0021f, new Vector2((Mathf.Min(k, 1 - k) - 0.12f) * 0.085f, Mathf.Min(Mathf.Abs(a - 0.302f), Mathf.Abs(a - 0.182f))).magnitude); c = Color.Lerp(c, Brush.Times(plate, 1.9f), rivet);
        float line = Mathf.Clamp01(Brush.Line(a - from - 0.004f, 0.0030f, 0.0015f) + Brush.Line(a - 0.198f, 0.0024f, 0.0012f) + Brush.Line(a - 0.286f, 0.0024f, 0.0012f) + Brush.Line(k - 0.5f, 0.030f, 0.012f) * Brush.Between(a, 0.312f, 0.372f, 0.003f)); c = Color.Lerp(c, glow, line);
        p.A = Color.Lerp(p.A, c, on); p.Metal = on * (1 - line) * (elbow ? 0.2f : 0.9f); p.Gloss = Mathf.Lerp(p.Gloss, elbow ? 0.35f : 0.74f - 0.25f * wear, on); p.Skin *= 1 - on; p.Glow = line * on; p.Height = (rivet * 0.0010f - cut * 0.0016f) * on; p.Bump = Mathf.Lerp(p.Bump, hand ? 0.9f : 0.35f, on);
    };

    /// <summary>A strap painted on one leg of the trousers.</summary>
    public static Paint Strap(Color c, int side, float y, float half, float tilt = 0.18f) => (in Texel t, ref Pixel p) =>
    {
        if (t.O.x * side < 0) return; float d = t.O.y - y - tilt * (t.O.z - 0.03f), on = Brush.Line(d, half, 0.0015f), near = Brush.Step(half + 0.012f, half, Mathf.Abs(d)) * (1 - on); p.A = Brush.Times(p.A, 1 - 0.45f * near);
        float weave = 0.5f + 0.5f * Mathf.Sin(d * 2600); p.A = Color.Lerp(p.A, Brush.Times(c, (0.62f + 0.42f * Mathf.Clamp(t.Shade, 0.4f, 1.3f)) * (0.93f + 0.09f * weave)), on); p.Gloss = Mathf.Lerp(p.Gloss, 0.35f, on); p.Bump = Mathf.Lerp(p.Bump, 0.3f, on); p.Height = Mathf.Lerp(p.Height, 0.0016f, on);
    };

    /// <summary>Tattoo around the upper arm (side: 1 = right). turn: where the middle of the picture lies.</summary>
    public static Paint ArmInk(string stamp, int side, float turn = 0.20f, float round = 1.55f, float from = -0.075f, float len = 0.235f, float power = 0.92f, bool colour = false) => (in Texel t, ref Pixel p) =>
    {
        if (t.O.x * side < 0.17f) return; float a = AlongArm(t.O), r = AroundArm(t.O), u = Mathf.Repeat(r * round + turn, 1); Color ink = Brush.Stamp(stamp, side > 0 ? u : 1 - u, 1 - (a - from) / len); ink.a *= OnArm(t.O); p.A = Color.Lerp(p.A, colour ? Brush.Times(ink, 0.55f + 0.45f * Brush.Lum(p.A) / 0.6f) : new Color(p.A.r * 0.20f, p.A.g * 0.22f, p.A.b * 0.30f), ink.a * power);
    };
    /// <summary>Tattoo on the forearm.</summary>
    public static Paint ForearmInk(string stamp, int side, float turn = 0.0f, float round = 1.4f, float from = 0.01f, float len = 0.16f, float power = 0.88f) => (in Texel t, ref Pixel p) =>
    {
        if (t.O.x * side < 0.40f) return; float a = AlongForearm(t.O), r = AroundForearm(t.O), u = Mathf.Repeat(r * round + turn, 1); if (a < 0) return; Color ink = Brush.Stamp(stamp, side > 0 ? u : 1 - u, 1 - (a - from) / len); p.A = Color.Lerp(p.A, new Color(p.A.r * 0.20f, p.A.g * 0.22f, p.A.b * 0.30f), ink.a * power);
    };

    /// <summary>Metres from the shoulder joint along the whole arm: 0.245 = elbow, 0.50 = wrist.</summary>
    public static float AlongSleeve(Vector3 o) { float a = AlongArm(o), f = AlongForearm(o); return f > 0 ? 0.245f + f : a; }
    /// <summary>Cloth of the sleeves (Wardrobe.Sleeves with the same seed): light and shade follow the modelled folds.</summary>
    public static Paint SleeveCloth(Color c, int seed, float gloss = 0.22f, float depth = 0.0020f) => (in Texel t, ref Pixel p) =>
    {
        float s = AlongSleeve(t.O), f = Brush.Ridge(new Vector3(s * 26 + seed, t.O.y * 9 + t.O.z * 11, t.O.z * 13), 2), fine = Brush.Ridge(new Vector3(s * 60 + seed, t.O.y * 30 + t.O.z * 26, t.O.z * 30), 2); float k = 0.50f + 0.62f * f + 0.18f * (fine - 0.5f); Color deep = new Color(c.r * 0.30f, c.g * 0.30f, c.b * 0.38f);
        p.A = k < 1 ? Color.Lerp(deep, c, k) : Color.Lerp(c, Color.Lerp(c, Color.white, 0.4f), k - 1); p.A = Brush.Times(p.A, 0.97f + 0.06f * Brush.Noise(t.O * 420f)); p.Gloss = gloss; p.Bump = 0; p.Height = (f * 0.6f + fine * 0.4f) * depth; p.Skin = 0;
    };

    /// <summary>Sneakers: body, bright parts of the source picture, sole.</summary>
    public static Paint Sneaker(Color body, Color bright, Color sole, float low = 0.60f, float high = 0.40f, float gloss = 0.42f) => (in Texel t, ref Pixel p) =>
    {
        Color.RGBToHSV(t.C, out _, out float sat, out float v); float m = Brush.Step(0.22f, 0.40f, v) * Brush.Step(0.25f, 0.45f, sat), s = Brush.Step(0.047f, 0.040f, t.O.y); p.A = Color.Lerp(Brush.Times(body, low + high * Mathf.Clamp(t.Shade, 0.4f, 2.0f)), bright, m); p.A = Color.Lerp(p.A, sole, s); p.Gloss = gloss;
    };

    /// <summary>A thin tube painted as a chain.</summary>
    public static Paint Links(Color c, float link = 0.011f) => (in Texel t, ref Pixel p) =>
    {
        float f = Mathf.Abs(Mathf.Sin(t.Uv.y / link * Mathf.PI)); p.A = Brush.Times(c, 0.30f + 0.95f * Mathf.Sqrt(f)); p.Metal = 1; p.Gloss = 0.85f; p.Height = f * 0.0014f;
    };

    // ------------------------------------------------------------------------------------------------ places on the body

    /// <summary>Distance (metres, front to back) from the outer seam of the leg; big numbers on the inner side.</summary>
    public static float SideSeam(Vector3 o, float shift = 0) { float x = Mathf.Abs(o.x), xc = Mathf.Lerp(0.16f, 0.115f, o.y / 0.9f), zc = Mathf.Lerp(-0.030f, 0.012f, o.y / 0.9f) + shift; return x < xc ? 9 : o.z - zc; }
    /// <summary>The same for wide shorts: way around the leg, 0 on the outer side.</summary>
    public static float ShortsSide(Vector3 o) => Mathf.Atan2(o.z + 0.005f, Mathf.Abs(o.x) - 0.110f) * 0.110f;
    /// <summary>Metres from the elbow to the wrist along the forearm (0.25 = wrist).</summary>
    public static float AlongForearm(Vector3 o) { Vector3 e = new Vector3(0.47f, 1.27f, -0.03f), w = new Vector3(0.67f, 1.11f, 0.04f); return Vector3.Dot(new Vector3(Mathf.Abs(o.x), o.y, o.z) - e, (w - e).normalized); }
    /// <summary>Angle around the forearm, 0..1.</summary>
    public static float AroundForearm(Vector3 o) { Vector3 e = new Vector3(0.47f, 1.27f, -0.03f), d = (new Vector3(0.67f, 1.11f, 0.04f) - e).normalized, q = new Vector3(Mathf.Abs(o.x), o.y, o.z) - e; Vector3 u = Vector3.Cross(d, Vector3.forward).normalized, v = Vector3.Cross(d, u); return Mathf.Atan2(Vector3.Dot(q, u), Vector3.Dot(q, v)) / (2 * Mathf.PI) + 0.5f; }
    /// <summary>1 on the arm, 0 on chest and flank: these share the arm's coordinates, a picture must not go on there.</summary>
    public static float OnArm(Vector3 o)
    {
        var q = new Vector3(Mathf.Abs(o.x), o.y, o.z); Vector3 s = new Vector3(0.28f, 1.42f, -0.03f), e = new Vector3(0.47f, 1.27f, -0.03f), w = new Vector3(0.67f, 1.11f, 0.04f); if (q.x > 0.45f) return 1;
        float D(Vector3 a, Vector3 b) { Vector3 d = b - a; return (q - a - d * Mathf.Clamp01(Vector3.Dot(q - a, d) / d.sqrMagnitude)).magnitude; } return Brush.Step(0.114f, 0.094f, Mathf.Min(D(s, e), D(e, w)));
    }
    /// <summary>Metres from the shoulder joint towards the elbow.</summary>
    public static float AlongArm(Vector3 o) { Vector3 e = new Vector3(0.28f, 1.42f, -0.03f), w = new Vector3(0.47f, 1.27f, -0.03f); return Vector3.Dot(new Vector3(Mathf.Abs(o.x), o.y, o.z) - e, (w - e).normalized); }
    public static float AroundArm(Vector3 o) { Vector3 e = new Vector3(0.28f, 1.42f, -0.03f), d = (new Vector3(0.47f, 1.27f, -0.03f) - e).normalized, q = new Vector3(Mathf.Abs(o.x), o.y, o.z) - e; Vector3 u = Vector3.Cross(d, Vector3.forward).normalized, v = Vector3.Cross(d, u); return Mathf.Atan2(Vector3.Dot(q, u), Vector3.Dot(q, v)) / (2 * Mathf.PI) + 0.5f; }

    /// <summary>Soft-edged polygon on a plane; 1 inside.</summary>
    public static float Poly(Vector2 p, float soft, params Vector2[] v)
    {
        bool c = false; float d = 9; for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 a = v[j], b = v[i], ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-12f, ab.sqrMagnitude)); d = Mathf.Min(d, (p - a - ab * t).magnitude);
            if (v[i].y > p.y != v[j].y > p.y && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) c = !c;
        }
        return Mathf.Clamp01(0.5f + (c ? d : -d) / soft);
    }
}
