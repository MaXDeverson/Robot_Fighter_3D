using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Map of the clothes of an enemy (Name_Z.png), by which the shader Neon/Fighter gives them other colours. RGB is the number of the
/// part in bits (parts next to bare skin have one bit, so that no other part appears between them and the skin), A the accents:
/// prints, trims, neon. The material also gets the mean brightness of every part: the paint divided by it is the shade that a new colour keeps.
/// </summary>
public static class FighterZones
{
    public const int Jacket = 1, Trousers = 2, Shoes = 3, Gloves = 4, Shirt = 5, Hair = 6, Belts = 7, Accent = 8;
    /// <summary>Colours in the material by the number of the part.</summary>
    public static readonly string[] Colours = { null, "_JacketColor", "_TrousersColor", "_ShoesColor", "_GlovesColor", "_ShirtColor", "_HairColor", "_BeltsColor", "_AccentColor" };

    // Armour: metal takes the colour of the jacket; Plain: zones without accents (the lines of a tartan are none); Cloth: second colour of the cloth, no accent
    private sealed class Rule { public Dictionary<int, int> Part = new Dictionary<int, int>(); public string[] Accents = new string[0], Keep = new string[0]; public bool Armour; public string[] Cloth = new string[0]; public int[] Plain = new int[0]; }

    private static readonly Dictionary<int, int> Usual = new Dictionary<int, int>
    {
        { Z.Vest, Jacket }, { Z.Sleeve, Jacket }, { Z.Hood, Jacket }, { Z.Collar, Jacket }, { Z.Cuff, Jacket }, { Z.Tatter, Jacket }, { Z.Trousers, Trousers }, { Z.Shorts, Trousers }, { Z.Shoe, Shoes }, { Z.Boot, Shoes }, { Z.Sole, Shoes }, { Z.Sock, Shoes },
        { Z.Glove, Gloves }, { Z.Foot, Gloves }, { Z.Leg, Gloves }, { Z.Tank, Shirt }, { Z.Shirt, Shirt }, { Z.Top, Shirt }, { Z.Rim, Shirt }, { Z.Hair, Hair }, { Z.HairTie, Hair },
        { Z.Belt, Belts }, { Z.Sash, Belts }, { Z.Strap, Belts }, { Z.Headband, Belts }, { Z.Ribbon, Belts }, { Z.ArmBand, Belts }, { Z.Choker, Belts }, { Z.Pad, Belts }, { Z.Wrap, Belts },
    };
    private static readonly Dictionary<string, Rule> Rules = new Dictionary<string, Rule>
    {
        { "Riot", new Rule { Part = { { Z.Cuff, Belts } }, Accents = new[] { "a6ff1e" }, Keep = new[] { "e6e2d6" }, Plain = new[] { Z.Trousers } } },
        { "Jax", new Rule() },
        { "Kao", new Rule { Part = { { Z.Rim, Trousers } }, Accents = new[] { "e9b03a" }, Keep = new[] { "ebe6de" } } },
        { "Brick", new Rule { Part = { { Z.Rim, Trousers } }, Accents = new[] { "e4e2e0" }, Plain = new[] { Z.Boot, Z.Strap, Z.Sole } } },
        { "Blaze", new Rule { Accents = new[] { "d3161d", "ff5a1e", "ffb030" } } },
        { "Vexa", new Rule { Accents = new[] { "ff2d95", "5a2bb8" } } },
        { "Krane", new Rule { Part = { { Z.Top, Jacket }, { Z.Rim, Jacket }, { Z.Pad, Jacket } }, Accents = new[] { "ff2a2a" }, Armour = true } },
        { "Zero", new Rule { Accents = new[] { "27e4ff", "ff2fa8" }, Cloth = new[] { "3b4050" } } },
    };
    public static IEnumerable<string> Names => Rules.Keys;
    public static string MapOf(string name) => Fighter.Folder + name + "/" + name + "_Z.png";

    /// <summary>Paints the map of a fighter that has been baked and puts it into his material. The colours chosen in "old" stay.</summary>
    public static string Dress(Fighter f, Material mat, Material old = null)
    {
        if (!Rules.TryGetValue(f.Name, out Rule rule)) return f.Name + ": no rule, nobody recolours him";
        int size = FighterCanvas.Size; Color32[] colour = f.Canvas.Colour, mask = f.Canvas.Mask; byte[] zones = f.Canvas.Zones; var part = new int[64]; foreach (var u in Usual) part[u.Key] = u.Value; foreach (var u in rule.Part) part[u.Key] = u.Value;
        bool Cloth(int i) => zones[i] != 0 && mask[i].b < 90 && (rule.Armour && part[zones[i]] == Jacket || mask[i].r < 150);

        // the main colour of every zone: the median, prints and trims are smaller than the cloth
        var main = new Vector3[64]; var tables = new int[64][]; for (int i = 0; i < zones.Length; i++) { int z = zones[i]; if (part[z] == 0 || !Cloth(i)) continue; int[] h = tables[z] ??= new int[768]; Color32 c = colour[i]; h[c.r]++; h[256 + c.g]++; h[512 + c.b]++; }
        for (int z = 1; z < 64; z++) if (tables[z] != null) main[z] = new Vector3(Median(tables[z], 0), Median(tables[z], 256), Median(tables[z], 512));

        Vector3[] accents = rule.Accents.Select(Vec).ToArray(), keep = rule.Keep.Select(Vec).ToArray(), cloth = rule.Cloth.Select(Vec).ToArray(); var on = new bool[zones.Length]; var map = new Color32[zones.Length];
        Parallel.For(0, zones.Length, i =>
        {
            int z = zones[i], p = part[z]; if (z == 0) return; on[i] = true; Color32 m = mask[i]; var c = new Vector3(colour[i].r, colour[i].g, colour[i].b) / 255f; float accent = 0, much = 1;
            if (p != 0)
            {
                much = 1 - GeoTools.Step(0.25f, 0.65f, m.b / 255f); float metal = GeoTools.Step(0.45f, 0.70f, m.r / 255f); if (!(rule.Armour && p == Jacket)) much *= 1 - metal;
                if (p != Hair && !rule.Plain.Contains(z)) { accent = Near(c, main[z], accents, cloth) * Mathf.Max(1 - metal, GeoTools.Step(0.12f, 0.35f, m.a / 255f)); much *= 1 - Near(c, main[z], keep); }
            }
            else if (z != Z.Eye && z != Z.HairCap) accent = Near(c, Vector3.zero, accents) * GeoTools.Step(0.12f, 0.35f, m.a / 255f);              // neon on skin, masks and machine arms
            if (accents.Length == 0 || m.b > 128) accent = 0; byte Bit(int b) => (byte)((p & b) != 0 ? Mathf.RoundToInt(255 * much) : 0); map[i] = new Color32(Bit(1), Bit(2), Bit(4), (byte)Mathf.RoundToInt(255 * accent));
        });

        // thin lines: one pixel more, so that their soft edges do not take the colour of the cloth
        var wide = new byte[map.Length]; Parallel.For(size, map.Length - size, i => { if (on[i]) wide[i] = (byte)Mathf.Max(map[i].a, Mathf.Max(Mathf.Max(map[i - 1].a, map[i + 1].a), Mathf.Max(map[i - size].a, map[i + size].a))); }); Parallel.For(0, map.Length, i => map[i].a = wide[i]);

        // brightness and mean colour of every part
        var sum = new double[9, 5]; for (int i = 0; i < zones.Length; i++) { if (!on[i]) continue; Color32 c = colour[i], m = map[i]; int p = m.a > 160 ? Accent : m.a > 60 || Mathf.Max(m.r, Mathf.Max(m.g, m.b)) < 200 ? 0 : part[zones[i]]; if (p == 0) continue; sum[p, 0] += c.r; sum[p, 1] += c.g; sum[p, 2] += c.b; sum[p, 3]++; double l = Brush.Lum(c); sum[p, 4] += l * l; }
        FighterCanvas.Spread(map, on); string at = MapOf(f.Name); File.WriteAllBytes(at, FighterCanvas.ToTexture(map, 1024, true, true).EncodeToPNG()); mat.SetTexture("_ZoneMap", Import(at)); string log = f.Name + ":"; Vector4 a = Vector4.zero, b = Vector4.zero;
        for (int p = 1; p <= 8; p++)
        {
            double n = sum[p, 3]; bool any = n > 1500; Color c = any ? new Color((float)(sum[p, 0] / n / 255), (float)(sum[p, 1] / n / 255), (float)(sum[p, 2] / n / 255), 0) : Color.clear; float light = any ? 1 / Mathf.Max(0.05f, (float)(sum[p, 4] / n) / Brush.Lum(c)) : 0;                         // the bright places count more: much of a shirt is black under the jacket
            if (p <= 4) a[p - 1] = light; else b[p - 5] = light; if (any && old != null && old.HasProperty(Colours[p]) && old.GetColor(Colours[p]).a > 0) c = old.GetColor(Colours[p]); mat.SetColor(Colours[p], c); if (any) log += $" {Colours[p]} #{ColorUtility.ToHtmlStringRGB(c)} {n / zones.Length:0.0%};";
        }
        mat.SetVector("_ZoneLightA", a); mat.SetVector("_ZoneLightB", b); FighterMaterialGUI.Keyword(mat); return log;
    }

    /// <summary>How far a paint is an accent and not the cloth under it: compared without the shade.</summary>
    private static float Near(Vector3 c, Vector3 main, Vector3[] others, Vector3[] cloth = null)
    {
        float best = 9, vivid = 0, high = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); foreach (Vector3 o in others)
        {
            float away = Away(c, o); if (away > best || !(Away(o * 0.8f, main) > 0.12f && Away(main, o) > 0.05f)) continue; best = away;
            vivid = GeoTools.Step(0.14f, 0.24f, high) * (Vivid(o) < 0.2f ? 1 : GeoTools.Step(0.45f, 0.65f, Vivid(c) / Vivid(o)));          // black leather is near to every dark colour
        }
        if (best > 8) return 0;
        float d = Away(c, main); if (cloth != null) foreach (Vector3 o in cloth) d = Mathf.Min(d, Away(c, o)); return GeoTools.Step(0.28f, 0.48f, d / (d + best + 1e-4f)) * vivid;
    }
    private static float Vivid(Vector3 c) { float high = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); return (high - Mathf.Min(c.x, Mathf.Min(c.y, c.z))) / Mathf.Max(0.02f, high); }
    private static float Away(Vector3 c, Vector3 paint) { float s = Mathf.Clamp(Vector3.Dot(c, paint) / Mathf.Max(1e-4f, paint.sqrMagnitude), 0.45f, 1.7f); return (c - paint * s).magnitude; }
    private static Vector3 Vec(string hex) { Color c = Brush.Hex(hex); return new Vector3(c.r, c.g, c.b); }
    private static float Median(int[] h, int from) { long all = 0, n = 0; for (int i = 0; i < 256; i++) all += h[from + i]; for (int i = 0; i < 256; i++) { n += h[from + i]; if (n * 2 >= all) return i / 255f; } return 1; }

    private static Texture2D Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaIsTransparency = false; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.CompressedHQ;
        foreach (string p in new[] { "Android", "iPhone" }) { TextureImporterPlatformSettings s = ti.GetPlatformTextureSettings(p); s.overridden = true; s.maxTextureSize = 1024; s.format = TextureImporterFormat.ASTC_6x6; s.compressionQuality = 50; ti.SetPlatformTextureSettings(s); }
        if (EditorUtility.IsDirty(ti)) ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
