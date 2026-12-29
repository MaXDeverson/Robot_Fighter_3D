using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Colours of one kind of skin.</summary>
public sealed class SkinTone
{
    public Color Mid, Deep, Light, Blush; public float Contrast = 1, Gloss = 0.42f;
    public SkinTone(string mid, string deep, string light, string blush) { Mid = Brush.Hex(mid); Deep = Brush.Hex(deep); Light = Brush.Hex(light); Blush = Brush.Hex(blush); }
}

/// <summary>Paint helpers: colours, noise, lines, stamps. All of them are safe for many threads.</summary>
public static class Brush
{
    public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out Color c); return c; }
    public static float Lum(Color c) => c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
    public static float Step(float a, float b, float x) => GeoTools.Step(a, b, x);
    /// <summary>1 inside |x| &lt; half, soft border.</summary>
    public static float Line(float x, float half, float soft) => 1 - Step(half - soft * 0.5f, half + soft * 0.5f, Mathf.Abs(x));
    public static float Between(float x, float a, float b, float soft) => Step(a - soft * 0.5f, a + soft * 0.5f, x) * (1 - Step(b - soft * 0.5f, b + soft * 0.5f, x));
    public static Color Times(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    public static Color Times(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

    // ------------------------------------------------------------------------------------------------ noise

    private static float Hash(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f; } }
    /// <summary>Smooth noise 0..1.</summary>
    public static float Noise(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z); float fx = p.x - x, fy = p.y - y, fz = p.z - z; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float a = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy), b = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy);
        return Mathf.Lerp(a, b, fz);
    }
    public static float Fbm(Vector3 p, int oct = 4) { float s = 0, a = 0.5f, n = 0; for (int i = 0; i < oct; i++) { s += Noise(p) * a; n += a; p = p * 2.03f + new Vector3(17.1f, 3.7f, 9.2f); a *= 0.5f; } return s / n; }
    /// <summary>Sharp crests, like folds of cloth: 1 on the crest.</summary>
    public static float Ridge(Vector3 p, int oct = 3) { float s = 0, a = 0.5f, n = 0; for (int i = 0; i < oct; i++) { s += (1 - Mathf.Abs(Noise(p) * 2 - 1)) * a; n += a; p = p * 2.1f + new Vector3(5.1f, 13.7f, 2.2f); a *= 0.5f; } return s / n; }

    // ------------------------------------------------------------------------------------------------ materials

    /// <summary>Cloth or leather of the wanted colour that keeps the painted folds of the source.</summary>
    public static Color Cloth(in Texel t, Color mid, float contrast = 1, float light = 0.45f)
    {
        float s = Mathf.Lerp(Mathf.Pow(Mathf.Clamp(t.Shade, 0.02f, 4f), contrast), 1, t.Seam);
        if (s < 1) { var deep = new Color(mid.r * 0.20f, mid.g * 0.18f, mid.b * 0.30f); return Color.Lerp(deep, mid, Mathf.Pow(s, 0.9f)); }
        float k = 1 - 1 / (1 + (s - 1) * 1.1f); return Color.Lerp(mid, Color.Lerp(mid * 1.7f, Color.white, light), k);
    }

    /// <summary>Skin of the wanted tone; muscles and redness of the source stay.</summary>
    public static Color Skin(in Texel t, SkinTone tone, float contrast = 1)
    {
        Color mean = FighterParts.Mean(t.Src, t.Zone); float s = Mathf.Pow(Mathf.Clamp(t.Shade, 0.05f, 3f), contrast * tone.Contrast); s = Mathf.Lerp(s, 1, t.Seam);
        Color c = s < 1 ? Color.Lerp(tone.Deep, tone.Mid, Step(0.10f, 1.0f, s) * 0.55f + 0.45f * Mathf.InverseLerp(0.2f, 1, s)) : Color.Lerp(tone.Mid, tone.Light, 1 - 1 / (1 + (s - 1) * 1.7f));
        // redder than usual: ears, nose, lips
        float red = (t.C.r + 0.02f) / (mean.r + 0.02f) / Mathf.Max(0.05f, (t.C.g + 0.02f) / (mean.g + 0.02f)); c = Color.Lerp(c, Times(tone.Blush, Mathf.Clamp(s * 1.15f, 0.35f, 1.25f)), Mathf.Clamp01((red - 1.12f) * 1.6f) * (1 - t.Seam));
        // living skin is never one flat colour
        float m = Fbm(t.O * 26f, 3) - 0.5f; c = Times(c, 1 + m * 0.07f); return c;
    }

    /// <summary>Own cloth without a source picture: folds from noise, stretched along "flow".</summary>
    public static float Folds(Vector3 p, Vector3 stretch, float seed = 0) => Ridge(Vector3.Scale(p, stretch) + Vector3.one * seed, 3);

    /// <summary>Thread on the seams: dashes along "u" (metres).</summary>
    public static float Stitch(float u, float across, float dash = 0.006f, float half = 0.0008f) => Line(across, half, 0.0008f) * (Mathf.Repeat(u, dash) < dash * 0.62f ? 1 : 0);

    /// <summary>Spiral of a bandage: x = shade of the overlap, y = edge line.</summary>
    public static Vector2 Wrap(float along, float angle01, float width, float skew = 1)
    {
        float k = along / width + angle01 * skew; float f = k - Mathf.Floor(k); return new Vector2(Mathf.Lerp(0.70f, 1, Step(0, 0.35f, f)) * Mathf.Lerp(1, 0.94f, Step(0.7f, 1, f)), 1 - Step(0, 0.09f, f));
    }

    // ------------------------------------------------------------------------------------------------ stamps

    private static readonly Dictionary<string, (Color32[] c, int w, int h)> _stamps = new Dictionary<string, (Color32[], int, int)>();
    /// <summary>Loads a picture from the Decals folder. Call it before painting starts.</summary>
    public static void LoadStamp(string name)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes("Assets/Editor/Fighters/Decals/" + name + ".png")); _stamps[name] = (t.GetPixels32(), t.width, t.height); UnityEngine.Object.DestroyImmediate(t);
    }
    /// <summary>Stamp at u, v (0..1 inside of it, v up); outside = clear.</summary>
    public static Color Stamp(string name, float u, float v)
    {
        if (u <= 0 || v <= 0 || u >= 1 || v >= 1 || !_stamps.TryGetValue(name, out var s)) return Color.clear;
        float x = u * s.w - 0.5f, y = v * s.h - 0.5f; int x0 = Mathf.Clamp((int)x, 0, s.w - 1), y0 = Mathf.Clamp((int)y, 0, s.h - 1), x1 = Mathf.Min(s.w - 1, x0 + 1), y1 = Mathf.Min(s.h - 1, y0 + 1); float fx = Mathf.Clamp01(x - x0), fy = Mathf.Clamp01(y - y0);
        return Color.Lerp(Color.Lerp(s.c[y0 * s.w + x0], s.c[y0 * s.w + x1], fx), Color.Lerp(s.c[y1 * s.w + x0], s.c[y1 * s.w + x1], fx), fy);
    }

    /// <summary>Usual last step: soft shade, light from above, a trace of dirt.</summary>
    public static void Finish(in Texel t, ref Pixel p)
    {
        float ao = Mathf.Lerp(1, Mathf.Clamp01(t.Ao * 1.12f), p.Occlusion); ao = Mathf.Pow(ao, 1.15f);
        Color tint = Color.Lerp(new Color(0.17f, 0.14f, 0.26f), new Color(0.35f, 0.19f, 0.22f), p.Skin); float g = 1 - p.Glow;
        Color k = Color.Lerp(tint, Color.white, ao); float up = 0.95f + 0.09f * t.N.y;
        p.A = Color.Lerp(p.A, new Color(p.A.r * k.r * up, p.A.g * k.g * up, p.A.b * k.b * up), g);
        p.Gloss *= Mathf.Lerp(0.5f, 1, ao);
    }
}
