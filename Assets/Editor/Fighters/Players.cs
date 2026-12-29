using System.Collections.Generic;
using UnityEngine;
using P = Paints;

/// <summary>Rick "Bull" Mason: yellow sleeveless hoodie over a white tank top, brown undercut and beard.</summary>
public sealed class Rick : Fighter
{
    private static readonly Color Yellow = Brush.Hex("f0ab16"), Ink = Brush.Hex("17171f"), White = Brush.Hex("dedfe6"), Cargo = Brush.Hex("5c4431"), Gold = Brush.Hex("e8b040");
    protected override void Make()
    {
        var tone = new SkinTone("d09873", "6a3728", "f5cda8", "bc6850"); Geo head = Faces.Shape(FighterParts.HeroHead(), jaw: 1.03f, chinDown: 0.004f);
        var w = new Wardrobe(Body, head, false) { Legs = FighterParts.CargoLegs() }; w.Gloves();
        Geo tank = w.Tight(v => Mathf.Min(Wardrobe.TankLine(v, 1.43f, 1.50f), Wardrobe.UnderVest(v)), 0.0045f, Z.Tank); w.Vest(0.030f, 0.011f, tank);
        Geo hood = Gear.HoodDown(w.Outside), cords = Gear.Cords(w.Outside, 0.100f, 1.485f, 0.16f); w.Wear(hood).Wear(cords); w.Wear(FighterParts.Belt()); var on = Gear.Like(w.Torso);
        w.Wear(Gear.Necklace(w.Torso.Copy().Add(tank), 0.088f, 1.375f, on, 0.017f)); w.Wear(Gear.BeltChain(w.Legs, 1, 1.035f));
        G.Add(w.All).Add(Cut(w.Head)); Body.Size("Head", 1.08f);

        var face = new FaceLook { Tone = tone, Hair = Brush.Hex("4a2c1b"), Iris = Brush.Hex("5d6f3a"), Beard = 1, Scalp = 0.9f, Lips = Brush.Hex("b06a56"), BrowColour = Brush.Hex("3a2216"), BeardColour = Brush.Hex("4a2c1b") };
        Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone).Then(Tattoo); Paints[Z.Hair] = Hair.Colour(Brush.Hex("1d100a"), Brush.Hex("5a3620"), Brush.Hex("b98450"), null, 0.9f);
        Brush.LoadStamp("bull"); Brush.LoadStamp("tribal"); Paints[Z.Tank] = P.Cloth(White, 0.45f, 0.14f, 0.7f); Paints[Z.Rim] = P.Cloth(Brush.Times(White, 0.8f)); Paints[Z.Vest] = Vest; Paints[Z.Tatter] = (in Texel t, ref Pixel p) => { p.A = Brush.Times(Yellow, 0.70f + 0.30f * t.Q.x); p.Gloss = 0.12f; };
        Paints[Z.Hood] = P.Woven(Yellow, new Vector3(13, 26, 13), 0.003f, 0.16f, 5, 0.8f).Then((in Texel t, ref Pixel p) => p.A = Color.Lerp(p.A, Ink, Brush.Step(0.20f, 0.17f, t.Q.y))); Paints[Z.Trim] = P.Cloth(White, 1, 0.3f);
        Paints[Z.Glove] = P.Glove(tone, Ink).Then(Stripe); Paints[Z.Trousers] = P.Cloth(Cargo, 1.15f, 0.18f, 0.35f, 0.07f); Paints[Z.Sock] = P.Cloth(Ink, 0.8f);
        Paints[Z.Shoe] = Shoe; Paints[Z.Sole] = P.Cloth(Yellow, 0.6f, 0.25f); Paints[Z.Belt] = P.Leather(Brush.Hex("2a1d16")); Paints[Z.Buckle] = P.Metal(Brush.Hex("b9b3a6")); Paints[Z.StrapMetal] = P.Metal(Gold); Paints[Z.Chain] = P.Links(Gold);
    }

    private Geo Cut(Geo head)
    {
        var h = new Hair(head, Body.On("Head"), 5) { Rings = 5, Sides = 4 }; Vector3 back = Vector3.back, up = Vector3.up, right = Vector3.right, down = Vector3.down, fwd = Vector3.forward;
        // long on top, combed back; the sides are shaved
        h.Flow = p => back + up * 0.12f + right * (p.x > 0 ? 0.10f : 0.22f);
        h.Row(8, -44, 46, 42, 1.5f, 0.60f, up * 0.28f, back * 0.75f + down * 0.10f, 0.074f, 0.044f, 0.026f, 0.06f, 0, 2); h.Row(8, -52, 52, 52, 2, 0.44f, up * 0.12f, back * 0.55f + down * 0.24f, 0.092f, 0.046f, 0.028f, 0.06f, 0, 2);
        h.Row(7, -66, 66, 64, 2, 0.32f, up * 0.04f, back * 0.30f + down * 0.34f, 0.100f, 0.050f, 0.028f, 0.07f, 0, 2); h.Row(6, -95, 95, 78, 3, 0.30f, Vector3.zero, down * 0.35f, 0.100f, 0.050f, 0.026f, 0.09f, 0, 2);
        h.Row(6, 115, 245, 76, 3, 0.24f, Vector3.zero, down * 0.45f, 0.088f, 0.050f, 0.024f, 0.09f, 0, 2); h.Row(6, 112, 248, 56, 3, 0.18f, down * 0.35f, down * 0.25f, 0.066f, 0.048f, 0.018f, 0.09f, 0, 2);
        return h.G;
    }

    private static void Vest(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)), dark = Brush.Step(0.30f, 0.18f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f);
        Color c = Brush.Cloth(in t, Yellow, 0.72f, 0.45f); c = Color.Lerp(c, Brush.Times(Ink, 0.7f + 0.6f * s), trim); if (t.O.z < 0) c = Color.Lerp(c, Brush.Times(Ink, 0.8f + 0.4f * s), Brush.Stamp("bull", 0.5f - t.O.x / 0.21f, (t.O.y - 1.165f) / 0.21f).a);
        p.A = Color.Lerp(c, Brush.Times(Yellow, 0.42f), dark * 0.45f); p.Gloss = 0.18f; p.Bump = 1.15f; p.Height = (Brush.Noise(t.O * 420f) - 0.5f) * 0.0002f;
    }
    private static void Stripe(in Texel t, ref Pixel p)
    {
        if (p.Skin > 0.5f) return; float a = P.AlongForearm(t.O), s = Brush.Between(a, 0.158f, 0.176f, 0.002f) + Brush.Between(a, 0.186f, 0.194f, 0.002f) + Brush.Line(a - 0.288f, 0.005f, 0.002f); p.A = Color.Lerp(p.A, Yellow, Mathf.Clamp01(s)); p.Gloss = Mathf.Lerp(p.Gloss, 0.4f, s);
    }
    private static void Shoe(in Texel t, ref Pixel p)
    {
        Color.RGBToHSV(t.C, out _, out float sat, out float v); float bright = Brush.Step(0.22f, 0.40f, v) * Brush.Step(0.25f, 0.45f, sat), sole = Brush.Step(0.047f, 0.040f, t.O.y); p.A = Color.Lerp(Brush.Times(Ink, 0.7f + 0.8f * Mathf.Clamp(t.Shade, 0.4f, 2.2f)), Yellow, bright); p.A = Color.Lerp(p.A, Brush.Hex("d9d6cc"), sole); p.Gloss = 0.45f;
    }
    private static void Tattoo(in Texel t, ref Pixel p)
    {
        if (t.O.x > -0.17f) return; float a = P.AlongArm(t.O), r = P.AroundArm(t.O); float ink = Brush.Stamp("tribal", 1 - Mathf.Repeat(r * 1.55f + 0.20f, 1), 1 - (a + 0.075f) / 0.235f).a; p.A = Color.Lerp(p.A, new Color(p.A.r * 0.20f, p.A.g * 0.22f, p.A.b * 0.30f), ink * 0.92f);
    }
}

/// <summary>Alex "Brick" Hayes: black tank top, curly hair, tattooed shoulder, wrapped hands, boots.</summary>
public sealed class Alex : Fighter
{
    private static readonly Color Ink = Brush.Hex("1b1b22"), Cargo = Brush.Hex("6a5138"), Wrap = Brush.Hex("e2dccf");
    protected override void Make()
    {
        var tone = new SkinTone("c58d68", "5e3123", "edc49d", "b06046"); Geo head = Faces.Shape(FighterParts.HeroHead(), jaw: 0.97f, nose: 1.04f);
        var w = new Wardrobe(Body, head, false) { Legs = FighterParts.CargoLegs().Clip(v => v.P.y - 0.235f) }; w.Gloves(true); w.Tight(v => Wardrobe.TankLine(v, 1.425f, 1.47f, 0.112f, 0.026f), 0.006f, Z.Tank);
        Geo boots = FighterParts.Boots(); GeoTools.Sink(boots, w.Legs, 0.006f, 0.05f); w.Wear(boots); w.Wear(FighterParts.Belt()); w.Wear(Gear.BeltChain(w.Legs, -1, 1.035f)); w.Wear(Gear.Necklace(w.Outside, 0.085f, 1.39f, Gear.Like(w.Torso), 0.013f));
        G.Add(w.All).Add(Cut(w.Head)); Body.Size("Head", 1.08f).Limb("UpperArm", "Forearm", 1.03f);

        var face = new FaceLook { Tone = tone, Hair = Brush.Hex("21160f"), Iris = Brush.Hex("4e331d"), Beard = 1, Scalp = 1, BeardColour = Brush.Hex("231710"), Lips = Brush.Hex("a8604c") };
        Brush.LoadStamp("tribal"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone).Then(Tattoo); Paints[Z.Hair] = Hair.Colour(Brush.Hex("0f0907"), Brush.Hex("3a2619"), Brush.Hex("7d5a3c"), null, 0.8f);
        Paints[Z.Tank] = P.Cloth(Ink, 1.0f, 0.24f, 0.18f); Paints[Z.Rim] = P.Cloth(Ink); Paints[Z.Glove] = P.Bandage(tone, Wrap); Paints[Z.Trousers] = P.Cloth(Cargo, 1.15f, 0.18f, 0.35f, 0.07f);
        Paints[Z.Boot] = P.Leather(Brush.Hex("1d1a1c"), 1, 0.6f); Paints[Z.Sole] = P.Cloth(Brush.Hex("15151a")); Paints[Z.Strap] = P.Leather(Brush.Hex("2a2220")); Paints[Z.StrapMetal] = P.Metal(Brush.Hex("a8a8b0")); Paints[Z.Belt] = P.Leather(Brush.Hex("241a15")); Paints[Z.Buckle] = P.Metal(Brush.Hex("b8b8c0")); Paints[Z.Chain] = P.Links(Brush.Hex("b8bcc8"));
    }

    private Geo Cut(Geo head)
    {
        // short curls: many small round locks that roll in
        var h = new Hair(head, Body.On("Head"), 21) { Rings = 5, Sides = 4, Taper = t => Mathf.Sqrt(Mathf.Max(0, 1 - t * t * t)) * Mathf.Lerp(0.8f, 1, t) + 0.01f }; float[] el = { 14, 27, 40, 53, 66, 80 }; int[] n = { 9, 13, 16, 14, 11, 6 };
        for (int r = 0; r < el.Length; r++) for (int i = 0; i < n[r]; i++)
            {
                float az = r < 2 ? Mathf.Lerp(72, 288, i / (n[r] - 1f)) : (i + 0.5f * (r % 2)) * 360f / n[r]; if (el[r] < 38 && (az < 60 || az > 300)) continue; Vector3 a = new Vector3(h.Rnd(-1, 1), h.Rnd(-0.7f, 1), h.Rnd(-1, 1)).normalized;
                h.Lock(az + h.Rnd(-6, 6), el[r] + h.Rnd(-4, 4), 0.66f, a * 0.75f, -a * 1.5f + Vector3.down * 0.35f, h.Rnd(0.034f, 0.046f), h.Rnd(0.026f, 0.034f), 0.024f);
            }
        for (int i = 0; i < 9; i++) { float az = Mathf.Lerp(-48, 48, i / 8f), q = h.Rnd(-1f, 1f); h.Lock(az, 43, 0.62f, Vector3.forward * 0.5f + Vector3.right * q * 0.7f, Vector3.down * 1.35f - Vector3.right * q * 1.2f, h.Rnd(0.040f, 0.052f), 0.028f, 0.022f); }
        return h.G;
    }

    private static void Tattoo(in Texel t, ref Pixel p)
    {
        if (t.O.x < 0.17f) return; float a = P.AlongArm(t.O), r = P.AroundArm(t.O); float ink = Brush.Stamp("tribal", Mathf.Repeat(r * 1.55f + 0.20f, 1), 1 - (a + 0.075f) / 0.235f).a; p.A = Color.Lerp(p.A, new Color(p.A.r * 0.20f, p.A.g * 0.22f, p.A.b * 0.30f), ink * 0.92f);
    }
}

/// <summary>Kira Sato: orange crop top and cargo trousers, long black ponytail with burning tips.</summary>
public sealed class Kira : Lady
{
    private static readonly Color Orange = Brush.Hex("ee6a1c"), Ink = Brush.Hex("1a1a22"), White = Brush.Hex("e9e6ea");
    private static readonly Vector3 Knot = new Vector3(0, 1.838f, -0.082f);
    protected override void Make()
    {
        var tone = new SkinTone("d9a180", "7a412c", "f4d0b2", "c97062") { Contrast = 0.5f, Gloss = 0.36f };
        Geo head = LadyHead(); Wardrobe w = Start(head); w.Legs = FighterParts.CargoLegs(); w.Gloves();
        w.Tight(v => Wardrobe.TankLine(v, 1.440f, 1.500f, 0.112f, 0.028f, 1.225f, 1.34f), 0.005f, Z.Top, Z.Rim, v => Bust(v.O), 0.026f);
        w.Wear(FighterParts.Belt()); Geo all = w.All; Body.Warp(all, Shape);
        G.Add(all).Add(Choker(all)).Add(Cut(w.Head)); Slim();

        FaceLook face = LadyLook(tone, "15101a", "7a4a22", "c4505a");
        Brush.LoadStamp("claw"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face, 0.0305f, 1.7300f, 0.0068f); Paints[Z.Skin] = P.Skin(tone, 0.8f).Then((in Texel t, ref Pixel p) => p.Bump = 0.30f); Paints[Z.HairCap] = Hair.Combed(Knot, Brush.Hex("0a080d"), Brush.Hex("251d2a"), Brush.Hex("8d7fa8"), 1, Brush.Times(tone.Mid, 0.86f));
        Paints[Z.Hair] = Hair.Colour(Brush.Hex("0a080d"), Brush.Hex("251d2a"), Brush.Hex("8d7fa8"), null, 1); Paints[Z.HairTie] = Tail; Paints[Z.Ribbon] = P.Woven(Orange, new Vector3(60, 60, 9), 0.001f, 0.3f, 5, 0.35f); Paints[Z.Headband] = Paints[Z.Ribbon];
        Paints[Z.Top] = Top; Paints[Z.Rim] = P.Cloth(Ink); Paints[Z.Glove] = P.Glove(tone, Ink).Then((in Texel t, ref Pixel p) => { if (p.Skin > 0.5f) return; float a = P.AlongForearm(t.O), l = Brush.Line(a - 0.165f, 0.004f, 0.002f) + Brush.Line(a - 0.235f, 0.004f, 0.002f); p.A = Color.Lerp(p.A, Orange, Mathf.Clamp01(l)); p.Glow = Mathf.Clamp01(l) * 0.25f; });
        Paints[Z.Choker] = P.Leather(Ink); Paints[Z.Trousers] = Trousers; Paints[Z.Sock] = P.Cloth(Ink, 0.8f); Paints[Z.Shoe] = P.Sneaker(White, Orange, Brush.Hex("f2f0ee"), 0.55f, 0.35f); Paints[Z.Sole] = P.Cloth(Orange, 0.6f, 0.25f); Paints[Z.Belt] = P.Leather(Ink); Paints[Z.Buckle] = P.Metal(Brush.Hex("c9c9d2")); Paints[Z.StrapMetal] = P.Leather(Ink);
    }

    private Geo Cut(Geo head)
    {
        var h = new Hair(head, Body.On("Head"), 3) { Rings = 5, Sides = 4 }; Vector3 right = Vector3.right, down = Vector3.down, fwd = Vector3.forward; Vector3 knot = Knot; Geo g = Hair.Cap(head, Hair.Hairline, 0.0085f);
        h.Row(7, 128, 232, -16, 3, 0.10f, down * 0.75f, down * 0.05f, 0.034f, 0.020f, 0.007f, 0.10f);
        // fringe and long strands beside the face
        h.Row(8, -43, 43, 47, 1.0f, 0.40f, fwd * 0.55f, down * 1.05f, 0.060f, 0.034f, 0.012f, 0.09f, 0, 2); h.Row(5, -30, 34, 53, 1.0f, 0.46f, fwd * 0.55f + right * 0.10f, down * 0.85f, 0.070f, 0.036f, 0.013f, 0.10f, 0, 2);
        for (int s = -1; s <= 1; s += 2) { h.Lock(s * 57, 41, 0.30f, fwd * 0.40f + down * 0.6f + right * s * 0.12f, down * 0.55f - right * s * 0.10f, 0.112f, 0.034f, 0.014f); h.Lock(s * 65, 35, 0.24f, fwd * 0.10f + down * 0.8f, down * 0.35f, 0.100f, 0.030f, 0.012f); h.Lock(s * 73, 30, 0.20f, down * 0.8f, down * 0.25f, 0.072f, 0.026f, 0.010f); }
        g.Add(h.G); g.Add(Gear.Ponytail(Body, "Tail", "Head", knot, new[] { new Vector3(0, 0.044f, -0.060f), new Vector3(0, 0.022f, -0.140f), new Vector3(0, -0.085f, -0.195f), new Vector3(0, -0.235f, -0.210f), new Vector3(0, -0.400f, -0.195f), new Vector3(0, -0.540f, -0.165f) }, 0.078f, 4));
        // ribbon around the knot
        g.Add(GeoTools.Tube(Ring(knot + new Vector3(0, 0.014f, -0.018f), new Vector3(0, 0.45f, -1), 0.026f), _ => new Vector2(0.018f, 0.024f), Vector3.up, 6, Z.Ribbon, _ => Body.On("Head"), 0, true));
        for (int s = -1; s <= 1; s += 2) g.Add(Gear.Tail(Body, s < 0 ? "BowL" : "BowR", "Head", knot + new Vector3(s * 0.022f, 0.012f, -0.020f), new Vector3(s * 0.55f, -0.65f, -0.75f), 0.24f, 0.030f, s * 30, s, Z.Ribbon, 0.7f, 3));
        return g;
    }
    private static List<Vector3> Ring(Vector3 c, Vector3 axis, float r) { axis.Normalize(); Vector3 a = Vector3.Cross(axis, Vector3.right).normalized, b = Vector3.Cross(axis, a); var l = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float t = i % 12 * Mathf.PI / 6; l.Add(c + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * r); } return l; }

    private static void Tail(in Texel t, ref Pixel p) { Hair.Colour(Brush.Hex("0a080d"), Brush.Hex("251d2a"), Brush.Hex("8d7fa8"), Brush.Hex("ff6a14"), 1, 0.30f)(in t, ref p); }
    private static void Top(in Texel t, ref Pixel p)
    {
        float s = Mathf.Lerp(1, Mathf.Clamp(t.Shade, 0.5f, 1.5f), 0.35f), f = Brush.Folds(t.O, new Vector3(10, 26, 10), 3); Color c = Brush.Times(Orange, s * (0.84f + 0.24f * f)); float hem = Brush.Step(1.262f, 1.258f, t.O.y), line = Brush.Line(t.O.y - 1.268f, 0.0022f, 0.0012f); c = Color.Lerp(c, Brush.Times(Ink, s), hem); c = Color.Lerp(c, White, line);
        if (t.O.z > 0) c = Color.Lerp(c, White, Brush.Stamp("claw", (t.O.x + 0.055f) / 0.11f, (t.O.y - 1.300f) / 0.11f).a * 0.95f); p.A = c; p.Gloss = 0.28f; p.Bump = 0; p.Height = f * 0.0012f;
    }
    private static void Trousers(in Texel t, ref Pixel p)
    {
        P.Cloth(Orange, 1.05f, 0.20f, 0.35f, 0.07f)(in t, ref p); float y = t.O.y, dark = Brush.Between(y, 0.700f, 0.726f, 0.002f) + Brush.Between(y, 0.480f, 0.500f, 0.002f) + Brush.Step(0.305f, 0.300f, y); p.A = Color.Lerp(p.A, Brush.Times(Ink, Mathf.Clamp(t.Shade, 0.5f, 1.6f)), Mathf.Clamp01(dark)); p.Gloss = Mathf.Lerp(p.Gloss, 0.45f, Mathf.Clamp01(dark));
    }
}
