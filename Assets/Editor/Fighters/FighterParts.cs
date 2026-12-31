using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Paint zones: what a triangle is made of.</summary>
public static class Z
{
    public const int Skin = 1, Head = 2, Eye = 3, Hair = 4, HairCap = 5, Vest = 6, Tank = 7, Shirt = 8, Glove = 9, Trousers = 10, Shoe = 11, Sole = 12, Boot = 13, Sock = 14, Belt = 15,
        Buckle = 16, Strap = 17, StrapMetal = 18, Pad = 19, ArmBand = 20, Bracer = 21, Ear = 22,
        Headband = 30, Ribbon = 31, Hood = 32, Sash = 33, Sleeve = 35, Cuff = 36, Shorts = 37, Chain = 38, Wrap = 39, Choker = 40, Implant = 41, Visor = 42, Rim = 43, Tatter = 44,
        HairTie = 46, Collar = 47, Pouch = 48, Top = 49, Foot = 50, Leg = 51, Trim = 52, Lash = 53, Plate = 54;
}

/// <summary>Cuts the base models into named parts and prepares their pictures.</summary>
public static class FighterParts
{
    // centre of the island in pixels of the 1024 picture (from the top left) → what it is; the first match counts
    private static readonly (int x0, int y0, int x1, int y1, int zone)[] P1Map =
    {
        (960,0,1024,45,Z.Belt),(620,0,712,112,Z.Belt),(944,570,1024,745,Z.Belt),(985,870,1024,935,Z.Buckle),(264,470,352,580,Z.Buckle),(530,238,600,305,Z.HairCap),(268,215,565,462,Z.Glove),(280,0,655,232,Z.Skin),(430,730,510,780,Z.Sock),
        (0,0,36,70,Z.Shoe),(0,440,200,536,Z.Sole),(0,0,300,490,Z.Trousers),(0,536,300,1024,Z.Trousers),(610,985,650,1012,Z.HairTie),(655,535,935,725,Z.HairCap),(860,790,1020,940,Z.HairCap),
        (640,715,940,1020,Z.Shoe),(940,935,1020,1015,Z.Eye),(270,460,660,1024,Z.Shirt),(0,0,1024,1024,Z.Head),
    };
    private static readonly (int x0, int y0, int x1, int y1, int zone)[] P2Map =
    {
        (285,250,478,490,Z.Glove),(905,0,1024,90,Z.Ear),(415,180,482,242,Z.Eye),(425,125,512,155,Z.Strap),(400,0,585,72,Z.Strap),(0,225,126,474,Z.Skin),(130,292,206,474,Z.Sock),(130,474,175,565,Z.Belt),(176,480,200,548,Z.Belt),
        (200,310,285,720,Z.ArmBand),(130,720,226,800,Z.Buckle),(0,470,130,812,Z.Belt),(205,968,290,1014,Z.Belt),(0,805,216,1016,Z.Pad),(585,920,665,1016,Z.Pad),(940,552,1024,670,Z.ArmBand),
        (290,488,450,560,Z.Sole),(456,384,660,566,Z.Shoe),(500,30,640,120,Z.Bracer),(225,556,1005,1018,Z.Trousers),(484,8,1020,552,Z.Skin),(0,0,432,310,Z.Head),
    };
    private static readonly (int x0, int y0, int x1, int y1, int zone)[] EnMap =
    {
        (612,165,686,256,Z.Ear),(612,5,712,108,Z.Eye),(672,300,812,386,Z.Belt),(684,262,776,322,Z.Belt),(918,528,1020,1018,Z.Belt),(0,940,86,1020,Z.Buckle),(230,944,410,1018,Z.Sole),(0,565,56,640,Z.StrapMetal),
        (0,376,60,560,Z.Belt),(296,500,410,598,Z.Strap),(22,376,296,664,Z.Boot),(0,0,640,378,Z.Trousers),(585,665,938,1012,Z.Skin),(670,500,896,668,Z.Glove),(255,258,792,494,Z.Tank),(5,606,630,1016,Z.Vest),(688,0,1024,394,Z.Head),
    };

    private static readonly int[][] ZoneCache = new int[3][];

    /// <summary>Zone of every triangle of the model.</summary>
    public static int[] Zones(FighterRig rig)
    {
        if (ZoneCache[rig.Index] != null && ZoneCache[rig.Index].Length == rig.Body.Tris) return ZoneCache[rig.Index];
        var map = rig.Index == 0 ? P1Map : rig.Index == 1 ? P2Map : EnMap; var byChart = new int[rig.Charts.Count];
        foreach (var c in rig.Charts)
        {
            float x = (c.Min.x + c.Max.x) * 512, y = 1024 - (c.Min.y + c.Max.y) * 512; int zone = 0;
            if (rig.Index == 0 && c.Tris > 800 && x > 400 && x < 500 && y > 700) { byChart[c.Id] = Z.Shirt; continue; }
            if (rig.Index == 2 && c.Tris > 100 && x > 255 && x < 792 && y > 258 && y < 494) { byChart[c.Id] = Z.Tank; continue; }
            foreach (var m in map) if (x >= m.x0 && x <= m.x1 && y >= m.y0 && y <= m.y1) { zone = m.zone; break; }
            // the punk: the green locks lie between everything else
            if (rig.Index == 2) { Color s = FighterRig.Sample(rig.Colour, rig.Size, (c.Min.x + c.Max.x) * 0.5f, (c.Min.y + c.Max.y) * 0.5f); if (s.g > s.r * 1.4f && s.g > s.b * 1.4f) zone = Z.HairCap; }
            // belt texture at the thighs = straps of the pockets
            if (rig.Index == 1 && c.Centre.y < 0.97f && c.Centre.y > 0.85f && (zone == Z.Buckle || zone == Z.Belt)) zone = Z.StrapMetal;
            if (rig.Index == 1 && zone == Z.Strap && c.Centre.y > 0.97f) zone = Z.Belt;
            byChart[c.Id] = zone;
        }
        return ZoneCache[rig.Index] = rig.Chart.Select(c => byChart[c]).ToArray();
    }

    /// <summary>The parts of a model that are made of the given materials.</summary>
    public static Geo Take(FighterRig rig, params int[] zones)
    {
        int[] z = Zones(rig); var g = rig.Body.Copy(); for (int i = 0; i < z.Length; i++) g.Zone[i] = z[i];
        return g.Take(t => Array.IndexOf(zones, z[t]) >= 0);
    }

    // -------------------------------------------------------------------------------------------- bodies

    public static readonly Vector3 NeckPoint = new Vector3(0, 1.618f, -0.005f), NeckUp = new Vector3(0, 0.949f, 0.316f);
    private static Geo _bare;

    /// <summary>Bare chest, back and arms with hands (P2), both sides equal, open at the neck and at the belt.</summary>
    public static Geo BareTorso()
    {
        if (_bare == null)
        {
            _bare = GeoTools.Symmetric(Take(FighterRig.P2, Z.Skin, Z.Glove, Z.Bracer, Z.Head));
            _bare = _bare.Clip(v => 1.70f - v.P.y);                       // the head itself goes, the neck stays until the join
            for (int t = 0; t < _bare.Tris; t++) if (_bare.Zone[t] == Z.Head) _bare.Zone[t] = Z.Skin;
            // the waist goes on a little below the belt so that no gap opens in deep poses
            Waist(_bare);
        }
        return _bare.Copy();
    }

    /// <summary>Lower edge of the torso: lines straight down to the hips; a notch in the edge is bridged by its own neighbours.</summary>
    private static void Waist(Geo g)
    {
        const float Low = 1.045f; var rims = g.Rims().Where(e => g.V[e.a].P.y < 1.18f && g.V[e.b].P.y < 1.18f && Mathf.Abs(g.V[e.a].P.x) < 0.3f).ToList();
        foreach (var (a, b) in rims)
        {
            Geo.Vert va = g.V[a], vb = g.V[b]; Geo.Vert Down(Geo.Vert v) { v.P = new Vector3(v.P.x * 0.985f, Low, v.P.z * 0.985f); v.O = v.P; return v; }
            int k = g.V.Count; g.V.Add(va); g.V.Add(vb); g.V.Add(Down(va)); g.V.Add(Down(vb)); g.T.AddRange(new[] { k + 1, k, k + 2, k + 1, k + 2, k + 3 }); g.Zone.Add(Z.Skin); g.Zone.Add(Z.Skin);
        }
        // one smooth surface: the shade of the notch goes away
        Vector3[] n = g.SmoothNormals(); for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; if (v.P.y > 1.17f || Mathf.Abs(v.P.x) > 0.3f) continue; v.N = Vector3.Slerp(v.N, n[i], GeoTools.Step(1.17f, 1.13f, v.P.y)).normalized; v.Seam = Mathf.Max(v.Seam, GeoTools.Step(1.14f, 1.11f, v.P.y)); g.V[i] = v; }
    }

    /// <summary>Head and neck of the bearded man without his hair.</summary>
    public static Geo HeroHead()
    {
        // the folds of the beard catch the neon light as thin lines: softer normals
        Geo g = Take(FighterRig.P1, Z.Head, Z.Eye).Clip(v => v.P.y - 1.52f); Vector3[] n = g.SmoothNormals(); for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; if (n[i] == Vector3.zero) continue; v.N = Vector3.Slerp(v.N, n[i], 0.75f * GeoTools.Step(1.668f, 1.655f, v.P.y) * GeoTools.Step(-0.01f, 0.01f, v.P.z)).normalized; g.V[i] = v; } return g;
    }
    public static Geo HeroHair() => Take(FighterRig.P1, Z.HairCap, Z.HairTie);
    public static Geo BruteHead() => Take(FighterRig.P2, Z.Head, Z.Ear, Z.Eye);
    public static Geo PunkHead() => Take(FighterRig.En, Z.Head, Z.Ear, Z.Eye);

    /// <summary>Cargo trousers with socks and sneakers (P2), both sides equal.</summary>
    public static Geo CargoLegs() => Knees(GeoTools.Symmetric(Take(FighterRig.P2, Z.Trousers, Z.Sock, Z.Shoe, Z.Sole)), 0.68f, 0.52f);
    /// <summary>Slim trousers and buckled boots (punk), both sides equal.</summary>
    public static Geo SlimLegs() => Knees(GeoTools.Symmetric(Take(FighterRig.En, Z.Trousers)), 0.66f, 0.50f);
    public static Geo Boots() { Geo g = Take(FighterRig.En, Z.Boot, Z.Sole, Z.Strap, Z.StrapMetal); return GeoTools.Symmetric(g.Take(t => g.Mid(t).y < 0.5f)); }

    /// <summary>Thigh and calf share the cloth around the knee evenly: folds that lie on each other bend together.</summary>
    private static Geo Knees(Geo g, float top, float low)
    {
        var sk = FighterSkeleton.Common;
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; if (v.P.y > top + 0.05f || v.P.y < low - 0.05f) continue; string s = v.P.x > 0 ? "R " : "L "; int th = sk.Index("Bip001 " + s + "Thigh"), ca = sk.Index("Bip001 " + s + "Calf");
            float k = GeoTools.Step(top, low, v.P.y), blend = GeoTools.Step(top + 0.05f, top, v.P.y) * GeoTools.Step(low - 0.05f, low, v.P.y); var w = new Geo.Weights(); w.Add(ca, k); w.Add(th, 1 - k); w.Normalize(); v.W = Geo.Weights.Lerp(v.W, w, blend); g.V[i] = v;
        }
        return g;
    }
    /// <summary>Leather belt with its buckle and the straps of the pockets (P2).</summary>
    public static Geo Belt() => Take(FighterRig.P2, Z.Belt, Z.Buckle, Z.StrapMetal);
    public static Geo KneePads() => Take(FighterRig.P2, Z.Pad);

    // -------------------------------------------------------------------------------------------- pictures

    /// <summary>Pictures the colour may come from: 0 P1, 1 P2, 2 punk, 3 P1 without beard, brows and hair.</summary>
    public static Color32[][] Colour, Normal; public static float[] Beard, Brow, Scalp;
    private static Dictionary<(int, int), Color> _mean;

    public static void Load()
    {
        if (Colour != null) return;
        FighterRig a = FighterRig.P1, b = FighterRig.P2, c = FighterRig.En; const int S = 1024;
        var p2 = (Color32[])b.Colour.Clone(); var en = (Color32[])c.Colour.Clone();

        // the last columns of the bearded face carry the background of the picture: the middle of the face would get a line
        for (int y = S - 580; y < S; y++) for (int x = 1020; x < S; x++) { a.Colour[y * S + x] = a.Colour[y * S + 1019]; Color32 q = a.Normal[y * S + 1019]; a.Normal[y * S + x] = new Color32((byte)(x > 1021 ? 128 : q.r), q.g, q.b, 255); }
        // scratches of the bald man
        var m = new float[S * S];
        Parallel.For(0, S, y => { for (int x = 0; x < S; x++) { int py = S - 1 - y; Color32 k = p2[y * S + x]; bool torso = x > 484 && py < 552, arm = x < 126 && py > 225 && py < 474, brow = x < 432 && py < 125; if ((torso || arm || brow) && k.b > k.g * 0.9f && k.r > k.g * 1.5f && k.r > 40) m[y * S + x] = 1; } });
        Fill(p2, Grow(m, S, 4), S); var p2N = (Color32[])b.Normal.Clone(); Fill(p2N, Grow(m, S, 6), S);
        // skull on the back of the punk's vest
        m = new float[S * S];
        Parallel.For(0, S, y => { for (int x = 250; x < 390; x++) { int py = S - 1 - y; if (py < 655 || py > 820) continue; Color.RGBToHSV(en[y * S + x], out _, out float s, out float v); if (s < 0.55f) m[y * S + x] = 1; } });
        m = Grow(m, S, 4); Fill(en, m, S); var enN = (Color32[])c.Normal.Clone(); Fill(enN, m, S);

        // the bearded man: masks of beard, brows and shaved hair, then a clean face
        Beard = new float[S * S]; Brow = new float[S * S]; Scalp = new float[S * S]; var wide = new float[S * S]; var gone = new float[S * S]; var no = new float[S * S];
        for (int y = 0; y < S; y++) for (int x = 530; x < S; x++)
            {
                int py = S - 1 - y, i = y * S + x; if (py > 580) continue; Color k = a.Colour[i]; float lum = Lum(k), dark = 1 - GeoTools.Step(0.17f, 0.34f, lum);
                bool nostril = x > 984 && py < 263, lips = In(Lips, x, py);
                if (x > 845 && py >= 226 && py < 396 && !nostril && !(py < 252 && x < 872)) Beard[i] = lips ? 0 : dark;
                if (x > 928 && py > 160 && py < 194 && !(py > 186 && x < 1000)) Brow[i] = 1 - GeoTools.Step(0.20f, 0.42f, lum);
                bool hair = py < 258 && !In(EarShape, x, py) && !(x > 922 && py > 150);
                if (hair) { Scalp[i] = 1 - GeoTools.Step(0.30f, 0.38f, lum); wide[i] = 1 - GeoTools.Step(0.36f, 0.50f, lum); }
                if (lips) no[i] = 1;
            }
        for (int i = 0; i < gone.Length; i++) gone[i] = Mathf.Max(Beard[i], Mathf.Max(Brow[i], wide[i])) > 0.02f ? 1 : 0;
        var edge = new float[S * S]; for (int i = 0; i < edge.Length; i++) edge[i] = Beard[i] > 0.02f ? 1 : 0; edge = Grow(edge, S, 9); gone = Grow(gone, S, 4); for (int i = 0; i < gone.Length; i++) if (edge[i] > 0) gone[i] = 1;
        // outside of the island nothing may flow in
        bool[] on = Inside(a, Z.Head, S); var near = new float[S * S]; for (int i = 0; i < near.Length; i++) near[i] = on[i] ? 1 : 0; near = Grow(near, S, 9);
        for (int i = 0; i < no.Length; i++) { if (near[i] <= 0) no[i] = 1; else if (!on[i]) { no[i] = 0; gone[i] = 1; } }
        var clean = (Color32[])a.Colour.Clone(); Fill(clean, gone, S, no); var flat = (Color32[])a.Normal.Clone(); Fill(flat, gone, S, no);
        Colour = new[] { a.Colour, p2, en, clean }; Normal = new[] { a.Normal, p2N, enN, flat };

        _mean = new Dictionary<(int, int), Color>();
        for (int r = 0; r < 3; r++)
        {
            var rig = FighterRig.Get(r); int[] z = Zones(rig);
            foreach (var g in Enumerable.Range(0, z.Length).GroupBy(t => z[t]))
            {
                Vector3 s = Vector3.zero; float w = 0;
                foreach (int t in g)
                {
                    Vector2 u = rig.Body.V[rig.Body.T[t * 3]].Uv, v = rig.Body.V[rig.Body.T[t * 3 + 1]].Uv, q = rig.Body.V[rig.Body.T[t * 3 + 2]].Uv; float area = Mathf.Abs((v.x - u.x) * (q.y - u.y) - (v.y - u.y) * (q.x - u.x)); Vector2 mid = (u + v + q) / 3;
                    Color k = FighterRig.Sample(Colour[r == 0 && g.Key == Z.Head ? 3 : r], S, mid.x, mid.y); s += new Vector3(k.r, k.g, k.b) * area; w += area;
                }
                if (w > 0) _mean[(r, g.Key)] = new Color(s.x / w, s.y / w, s.z / w);
            }
        }
        // the zones of the finished fighter may be renamed parts: the skin of head and body share one measure per model
        _mean[(3, Z.Head)] = _mean[(0, Z.Head)];
    }

    public static void Forget() { Colour = Normal = null; _bare = null; for (int i = 0; i < 3; i++) ZoneCache[i] = null; FighterRig.Forget(); }

    /// <summary>Average colour of a material in a picture: painted light and shadow is everything that differs from it.</summary>
    public static Color Mean(int src, int zone) { Load(); return _mean.TryGetValue((src, zone), out Color c) || _mean.TryGetValue((src, src == 0 || src == 3 ? Z.Head : Z.Skin), out c) ? c : new Color(0.5f, 0.5f, 0.5f); }
    public static IEnumerable<string> Means() { Load(); return _mean.Select(k => k.Key + " " + (Color32)k.Value); }

    public static float Lum(Color c) => c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;

    // outlines on the picture of the bearded man (pixels from the top left)
    private static readonly Vector2[] Lips = { new Vector2(970, 291), new Vector2(978, 288.5f), new Vector2(988, 285), new Vector2(998, 282.6f), new Vector2(1010, 281.4f), new Vector2(1025, 281), new Vector2(1025, 315), new Vector2(1000, 313), new Vector2(986, 308), new Vector2(974, 297) };
    private static readonly Vector2[] EarShape = { new Vector2(820, 229), new Vector2(816, 210), new Vector2(826, 192), new Vector2(844, 183), new Vector2(864, 188), new Vector2(874, 204), new Vector2(877, 225), new Vector2(869, 251), new Vector2(854, 254), new Vector2(832, 249) };
    private static bool In(Vector2[] p, float x, float y)
    {
        bool c = false; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) if (p[i].y > y != p[j].y > y && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c; return c;
    }

    private static bool[] Inside(FighterRig rig, int zone, int S)
    {
        var on = new bool[S * S]; int[] z = Zones(rig);
        for (int t = 0; t < z.Length; t++)
        {
            if (z[t] != zone) continue;
            Vector2 a = rig.Body.V[rig.Body.T[t * 3]].Uv * S, b = rig.Body.V[rig.Body.T[t * 3 + 1]].Uv * S, c = rig.Body.V[rig.Body.T[t * 3 + 2]].Uv * S; float d = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (Mathf.Abs(d) < 1e-6f) continue;
            for (int y = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))); y <= Mathf.Max(a.y, Mathf.Max(b.y, c.y)); y++) for (int x = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))); x <= Mathf.Max(a.x, Mathf.Max(b.x, c.x)); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, w1 = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / d, w2 = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / d;
                    if (w1 > -0.1f && w2 > -0.1f && w1 + w2 < 1.1f && x >= 0 && y >= 0 && x < S && y < S) on[y * S + x] = true;
                }
        }
        return on;
    }

    private static float[] Grow(float[] m, int S, int r)
    {
        var a = m; for (int k = 0; k < r; k++) { var b = (float[])a.Clone(); var src = a; Parallel.For(1, S - 1, y => { for (int x = 1; x < S - 1; x++) { int i = y * S + x; if (src[i] <= 0 && (src[i - 1] > 0 || src[i + 1] > 0 || src[i - S] > 0 || src[i + S] > 0)) b[i] = 1; } }); a = b; }
        return a;
    }

    /// <summary>Closes the marked area with the colours around it (pyramid fill, then smoothing). Pixels in "no" never give colour.</summary>
    public static void Fill(Color32[] c, float[] hole, int S, float[] no = null)
    {
        var lv = new List<(Vector4[] v, int s)>(); var v0 = new Vector4[S * S];
        for (int i = 0; i < v0.Length; i++) { bool ok = hole[i] <= 0 && (no == null || no[i] <= 0); v0[i] = ok ? new Vector4(c[i].r, c[i].g, c[i].b, 1) : Vector4.zero; }
        lv.Add((v0, S));
        while (lv[lv.Count - 1].s > 1)
        {
            var (p, s) = lv[lv.Count - 1]; int h = s / 2; var q = new Vector4[h * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) { Vector4 k = p[y * 2 * s + x * 2] + p[y * 2 * s + x * 2 + 1] + p[(y * 2 + 1) * s + x * 2] + p[(y * 2 + 1) * s + x * 2 + 1]; q[y * h + x] = k.w > 0 ? new Vector4(k.x / k.w, k.y / k.w, k.z / k.w, 1) * Mathf.Min(1, k.w) : Vector4.zero; }
            for (int i = 0; i < q.Length; i++) if (q[i].w > 0) { float w = q[i].w; q[i] = new Vector4(q[i].x, q[i].y, q[i].z, w); }
            lv.Add((q, h));
        }
        for (int l = lv.Count - 2; l >= 0; l--)
        {
            var (p, s) = lv[l]; var (q, h) = lv[l + 1];
            Parallel.For(0, s, y => { for (int x = 0; x < s; x++) { int i = y * s + x; if (p[i].w >= 1) continue; Vector4 k = Tap(q, h, (x + 0.5f) * 0.5f - 0.5f, (y + 0.5f) * 0.5f - 0.5f); p[i] = new Vector4(p[i].x + k.x * (1 - p[i].w), p[i].y + k.y * (1 - p[i].w), p[i].z + k.z * (1 - p[i].w), 1); } });
        }
        // smoothing inside of the hole
        var a = lv[0].v; for (int k = 0; k < 40; k++) { var b = (Vector4[])a.Clone(); var src = a; Parallel.For(1, S - 1, y => { for (int x = 1; x < S - 1; x++) { int i = y * S + x; if (hole[i] > 0 && (no == null || no[i] <= 0)) b[i] = (src[i - 1] + src[i + 1] + src[i - S] + src[i + S]) * 0.25f; } }); a = b; }
        for (int i = 0; i < c.Length; i++) if (hole[i] > 0 && (no == null || no[i] <= 0)) c[i] = new Color32((byte)Mathf.Clamp(a[i].x, 0, 255), (byte)Mathf.Clamp(a[i].y, 0, 255), (byte)Mathf.Clamp(a[i].z, 0, 255), 255);
    }

    private static Vector4 Tap(Vector4[] q, int h, float x, float y)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0; Vector4 s = Vector4.zero; float w = 0;
        for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int X = Mathf.Clamp(x0 + i, 0, h - 1), Y = Mathf.Clamp(y0 + j, 0, h - 1); float k = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy); Vector4 v = q[Y * h + X]; if (v.w <= 0) continue; s += v * k; w += k; }
        return w > 0 ? s / w : Vector4.zero;
    }
}
