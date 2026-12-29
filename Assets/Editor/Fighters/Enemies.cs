using System.Collections.Generic;
using UnityEngine;
using P = Paints;

/// <summary>Brick "Hammer" Cole: a giant without a shirt, tattooed shoulders, wrapped fists, black shorts with a skull.</summary>
public sealed class Brick : Fighter
{
    private static readonly Color Ink = Brush.Hex("17171d"), White = Brush.Hex("e4e2e0"), Wrap = Brush.Hex("e2dbcd");
    protected override void Make()
    {
        var tone = new SkinTone("cf987a", "6a3628", "f2caac", "bd6450"); Geo head = Faces.Shape(FighterParts.HeroHead(), jaw: 1.10f, chinDown: 0.005f, nose: 1.14f, brow: 0.002f);
        var w = new Wardrobe(Body, head, false); w.Gloves(true); w.Legs = Wardrobe.BareLegs(0.86f, 0.20f, 1.16f); w.Shorts(0.50f, 0.060f); Geo boots = FighterParts.Boots(); GeoTools.Sink(w.Legs, boots, 0.006f, 0.06f, v => v.P.y < 0.345f); w.Wear(boots); w.Wear(Gear.Sash(Body, w.Outside, 1.050f, 0.088f, 0, tilt: 4, tails: false));
        Geo all = w.All; Body.Warp(all, p => Figures.Heavy(p, 1.10f, 1.14f, 0.012f)); G.Add(all).Add(Cut(w.Head));
        Body.Limb("UpperArm", "Forearm", 1.15f).Limb("Forearm", "Hand", 1.12f).SizeBoth("Hand", 1.10f).Size("Head", 1.05f);

        var face = new FaceLook { Tone = tone, Hair = Brush.Hex("3b261a"), Iris = Brush.Hex("4d7796"), Beard = 1, Scalp = 0.80f, Lips = Brush.Hex("b06a58"), BrowColour = Brush.Hex("33211a") };
        Brush.LoadStamp("rose"); Brush.LoadStamp("tribal"); Brush.LoadStamp("skull"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone, 1.1f).Then(P.ArmInk("rose", -1, 0.23f, 1.55f, -0.055f, 0.195f, 0.88f, true)).Then(P.ArmInk("tribal", 1));
        Paints[Z.Hair] = Hair.Colour(Brush.Hex("170f0a"), Brush.Hex("4a3020"), Brush.Hex("9a704c"), null, 0.8f); Paints[Z.Glove] = P.Bandage(tone, Wrap); Paints[Z.Leg] = P.Leg(tone).Then(Sock); Paints[Z.Shorts] = Shorts; Paints[Z.Rim] = P.Cloth(Ink);
        Paints[Z.Sash] = (in Texel t, ref Pixel p) => { P.Woven(Ink, new Vector3(9, 120, 9), 0.0015f, 0.3f, 4, 0.6f)(in t, ref p); float y = t.Q.y; p.A = Color.Lerp(p.A, White, Brush.Between(y, 0.24f, 0.30f, 0.02f) + Brush.Between(y, 0.70f, 0.76f, 0.02f)); };
        Paints[Z.Boot] = P.Leather(Brush.Hex("1f1c1e"), 1, 0.55f); Paints[Z.Sole] = P.Cloth(Brush.Hex("8d8a86"), 0.6f); Paints[Z.Strap] = P.Leather(Brush.Hex("34302f")); Paints[Z.StrapMetal] = P.Metal(Brush.Hex("b0b0b8"));
    }
    private Geo Cut(Geo head)
    {
        // short on top, brushed up; the sides are shaved
        var h = new Hair(head, Body.On("Head"), 8) { Rings = 4, Sides = 4 }; Vector3 back = Vector3.back, up = Vector3.up; h.Flow = p => back;
        h.Row(7, -36, 36, 46, 2, 0.72f, up * 0.4f, back * 0.45f, 0.044f, 0.036f, 0.020f, 0.10f, 0, 2); h.Row(7, -46, 46, 58, 2, 0.62f, up * 0.25f, back * 0.40f, 0.050f, 0.040f, 0.022f, 0.10f, 0, 2); h.Row(6, -75, 75, 72, 3, 0.52f, up * 0.10f, back * 0.30f, 0.052f, 0.042f, 0.022f, 0.10f, 0, 2); h.Row(6, 110, 250, 78, 3, 0.42f, Vector3.zero, Vector3.down * 0.25f, 0.050f, 0.042f, 0.020f, 0.10f, 0, 2); h.Row(6, 118, 242, 62, 3, 0.30f, Vector3.zero, Vector3.down * 0.30f, 0.042f, 0.040f, 0.016f, 0.10f, 0, 2); return h.G;
    }
    private static void Sock(in Texel t, ref Pixel p)
    {
        float y = t.O.y, s = Brush.Step(0.402f, 0.396f, y); if (s <= 0) return; float rib = Mathf.Sin(t.Q.x * 2 * Mathf.PI * 34), stripe = Brush.Between(y, 0.366f, 0.374f, 0.002f) + Brush.Between(y, 0.380f, 0.388f, 0.002f); Color c = Color.Lerp(Brush.Times(White, 0.88f + 0.06f * rib), Ink, stripe); p.A = Color.Lerp(p.A, c, s); p.Skin *= 1 - s; p.Gloss = Mathf.Lerp(p.Gloss, 0.12f, s); p.Height = rib * 0.0003f * s;
    }
    private static void Shorts(in Texel t, ref Pixel p)
    {
        float f = Brush.Folds(t.O, new Vector3(22, 5, 22), 3); f = Brush.Step(0.25f, 0.95f, f); p.A = Color.Lerp(Brush.Times(Ink, 0.55f), Brush.Hex("33343f"), f); float d = P.ShortsSide(t.O), s = Mathf.Clamp01(Brush.Line(d - 0.016f, 0.0065f, 0.002f) + Brush.Line(d + 0.016f, 0.0065f, 0.002f)); p.A = Color.Lerp(p.A, Brush.Times(White, 0.62f + 0.40f * f), s);
        if (t.O.z > 0) { float k = Brush.Stamp("skull", (-t.O.x - 0.050f) / 0.150f, (t.O.y - 0.585f) / 0.150f).a; p.A = Color.Lerp(p.A, Brush.Times(White, 0.70f + 0.34f * f), k); } p.Gloss = 0.34f; p.Bump = 0; p.Height = f * 0.0022f;
    }
}

/// <summary>Jin Park: green bomber jacket with a golden dragon, grey T-shirt, black joggers with an orange strap.</summary>
public sealed class Jin : Fighter
{
    private static readonly Color Green = Brush.Hex("0f7a45"), Ink = Brush.Hex("1a1b22"), White = Brush.Hex("e6e8e6"), Gold = Brush.Hex("eab43c"), Orange = Brush.Hex("f07a1e");
    protected override void Make()
    {
        var tone = new SkinTone("d8a582", "743e2c", "f6d2b2", "c06c56") { Gloss = 0.40f };
        Geo head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.87f, chinDown: -0.005f, nose: 0.86f, noseLength: 0.86f, eyes: 1.16f, mouth: 0.90f, brow: -0.003f, lower: 0.95f);
        var w = new Wardrobe(Body, head, false); Geo tee = w.Tee(0.005f, 0.225f), sleeves = w.Sleeves(0.44f, 0.017f, 7, -0.112f), gloves = w.Gloves(); GeoTools.Sink(gloves, sleeves, 0.004f, 0.03f); w.Vest(0, 0.013f, tee, 0, 0, sleeves);
        w.Legs = FighterParts.CargoLegs(); w.Wear(FighterParts.Belt());
        Geo band = Gear.Headband(Body, head, 1.777f, -9, 0.026f, 1.752f, true, 0.30f, 0.028f); G.Add(w.All).Add(new Hair(w.Head, Body.On("Head"), 17).Spiky(0.80f).G).Add(band); Body.Size("Head", 1.09f).Limb("UpperArm", "Forearm", 0.90f).Limb("Forearm", "Hand", 0.92f);

        var face = new FaceLook
        {
            Tone = tone, Hair = Brush.Hex("15120f"), Iris = Brush.Hex("4a2f1a"), Lips = Brush.Hex("bd7560"), LipPower = 0.25f, Liner = 0.38f, Lash = 0.75f, Sideburn = 1.724f, Contrast = 0.85f, Even = 0.25f,
            BrowLine = new[] { new Vector3(0.0130f, 1.7450f, 0.0026f), new Vector3(0.027f, 1.7500f, 0.0038f), new Vector3(0.044f, 1.7560f, 0.0030f), new Vector3(0.056f, 1.7540f, 0.0009f) },
        };
        Brush.LoadStamp("dragon"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone, 0.9f); Paints[Z.Hair] = Hair.Colour(Brush.Hex("090808"), Brush.Hex("221d1c"), Brush.Hex("7f7468"), null, 0.9f);
        Paints[Z.Shirt] = P.Cloth(Brush.Hex("9a9ca3"), 0.7f, 0.14f, 0.5f); Paints[Z.Vest] = Jacket; Paints[Z.Sleeve] = P.SleeveCloth(Green, 7, 0.34f).Then(Stripes); Paints[Z.Cuff] = P.Woven(Gold, new Vector3(90, 90, 90), 0.001f, 0.3f, 2, 0.5f);
        Paints[Z.Headband] = P.Woven(Green, new Vector3(24, 90, 24), 0.0012f, 0.30f); Paints[Z.Ribbon] = P.Woven(Green, new Vector3(60, 60, 9), 0.0010f, 0.30f, 5, 0.5f); Paints[Z.Glove] = P.Glove(tone, Ink);
        Paints[Z.Trousers] = P.Cloth(Ink, 1.0f, 0.20f, 0.30f, 0.07f).Then((in Texel t, ref Pixel p) => { float d = P.SideSeam(t.O); p.A = Color.Lerp(p.A, Brush.Times(White, 0.30f + 0.5f * Mathf.Clamp(t.Shade, 0.4f, 1.4f)), Brush.Line(d, 0.005f, 0.002f) * Brush.Step(0.30f, 0.32f, t.O.y)); }).Then(P.Strap(Orange, 1, 0.725f, 0.016f)).Then(P.Strap(Orange, 1, 0.672f, 0.006f));
        Paints[Z.Sock] = P.Cloth(White, 0.7f); Paints[Z.Shoe] = P.Sneaker(Green, White, Brush.Hex("eceeea")); Paints[Z.Sole] = P.Cloth(Brush.Hex("d9dcd6"), 0.6f, 0.25f); Paints[Z.Belt] = P.Leather(Ink); Paints[Z.Buckle] = P.Metal(Brush.Hex("c4c4cc")); Paints[Z.StrapMetal] = P.Metal(Brush.Hex("c4c4cc"));
    }
    private static void Jacket(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f); Color c = Brush.Cloth(in t, Green, 0.85f, 0.35f); c = Color.Lerp(c, Brush.Times(White, 0.45f + 0.45f * s), trim);
        Color d = t.O.z < 0 ? Brush.Stamp("dragon", 0.5f - t.O.x / 0.25f, (t.O.y - 1.165f) / 0.25f) : t.O.x > 0 ? Brush.Stamp("dragon", (0.185f - t.O.x) / 0.125f, (t.O.y - 1.265f) / 0.125f) : Color.clear; c = Color.Lerp(c, Brush.Times(d, 0.72f + 0.32f * s), d.a); float hem = Brush.Step(1.118f, 1.114f, t.O.y); c = Color.Lerp(c, Brush.Times(Gold, 0.55f + 0.4f * s), hem * 0.9f);
        p.A = c; p.Gloss = 0.34f; p.Metal = d.a * 0.35f; p.Bump = 1.1f;
    }
    private static void Stripes(in Texel t, ref Pixel p)
    {
        float s = P.AlongSleeve(t.O), r = s < 0.245f ? P.AroundArm(t.O) : P.AroundForearm(t.O), d = Mathf.Abs(r - 0.25f), k = Brush.Line(d - 0.040f, 0.013f, 0.006f) * Brush.Step(0.02f, 0.03f, s); p.A = Color.Lerp(p.A, Brush.Times(White, 0.45f + 0.9f * Brush.Lum(p.A) / 0.35f * 0.55f), k);
    }
}

/// <summary>Jax "Dock" Carter: docker with a denim hood over the head, dirty shirt, anchor tattoo, tan boots.</summary>
public sealed class Jax : Fighter
{
    private static readonly Color Denim = Brush.Hex("2c4a80"), Ink = Brush.Hex("1b1a1d"), Dirty = Brush.Hex("dcd6c9"), Cargo = Brush.Hex("554a3e"), Tan = Brush.Hex("a8743c");
    protected override void Make()
    {
        var tone = new SkinTone("c08a66", "5c3122", "e8bf98", "ae5e46"); Geo head = Faces.Shape(FighterParts.HeroHead(), jaw: 1.04f, nose: 1.08f, chinDown: 0.003f);
        var w = new Wardrobe(Body, head, false); Geo skin = w.Skin, hood = Gear.HoodUp(skin, Body.On("Head")); w.Gloves(); Geo tank = w.Tight(v => Mathf.Min(Wardrobe.TankLine(v, 1.45f, 1.50f), Wardrobe.UnderVest(v)), 0.0045f, Z.Tank); w.Vest(0.036f, 0.011f, tank);
        w.Legs = FighterParts.CargoLegs().Clip(v => v.P.y - 0.235f); Geo boots = FighterParts.Boots(); GeoTools.Sink(boots, w.Legs, 0.006f, 0.05f); w.Wear(boots).Wear(FighterParts.Belt()); w.Wear(Gear.BeltChain(w.Legs, 1, 1.035f)); w.Wear(Gear.HoodDown(skin, 0.07f, 1.0f, Z.Collar)).Wear(hood);
        G.Add(w.All); Body.Size("Head", 1.06f).Limb("UpperArm", "Forearm", 1.05f).Limb("Forearm", "Hand", 1.04f);

        var face = new FaceLook { Tone = tone, Hair = Brush.Hex("2a1c14"), Iris = Brush.Hex("5b7d8c"), Beard = 1, Scalp = 1, BeardColour = Brush.Hex("33221a"), Lips = Brush.Hex("a8604c") }; Brush.LoadStamp("anchor"); Brush.LoadStamp("tribal"); Brush.LoadStamp("rose");
        Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone).Then(P.ArmInk("anchor", 1, 0.22f, 1.75f, -0.045f, 0.205f)).Then(P.ArmInk("rose", -1, 0.23f, 1.55f, -0.055f, 0.195f, 0.85f, true)).Then(P.ForearmInk("tribal", 1)); Paints[Z.Tank] = Shirt; Paints[Z.Rim] = P.Cloth(Brush.Times(Dirty, 0.7f));
        Paints[Z.Vest] = Vest; Paints[Z.Tatter] = (in Texel t, ref Pixel p) => { p.A = Color.Lerp(Brush.Times(Denim, 0.8f), Brush.Hex("9fb2d4"), t.Q.x * 0.8f); p.Gloss = 0.1f; }; Paints[Z.Hood] = P.Woven(Denim, new Vector3(16, 9, 16), 0.0030f, 0.15f, 6, 0.8f).Then(Seams); Paints[Z.Collar] = P.Woven(Denim, new Vector3(13, 26, 13), 0.0030f, 0.15f, 5, 0.8f); Paints[Z.Cuff] = P.Cloth(Brush.Times(Denim, 0.62f));
        Paints[Z.Glove] = P.Glove(tone, Brush.Hex("2a211d")); Paints[Z.Trousers] = P.Cloth(Cargo, 1.15f, 0.16f, 0.35f, 0.08f); Paints[Z.Boot] = P.Leather(Tan, 1, 0.42f); Paints[Z.Sole] = P.Cloth(Brush.Hex("4a3422")); Paints[Z.Strap] = P.Leather(Brush.Hex("7a5228")); Paints[Z.StrapMetal] = P.Metal(Brush.Hex("b4b2ac")); Paints[Z.Belt] = P.Leather(Brush.Hex("4e301c")); Paints[Z.Buckle] = P.Metal(Brush.Hex("b8b4a8"));
    }
    private static void Shirt(in Texel t, ref Pixel p)
    {
        P.Cloth(Dirty, 0.55f, 0.12f, 0.6f)(in t, ref p); float d = Brush.Fbm(t.O * 9f + Vector3.one * 3, 4), s = Brush.Step(0.54f, 0.72f, d); p.A = Color.Lerp(p.A, Brush.Hex("7a6a56"), s * 0.42f);
    }
    private static void Seams(in Texel t, ref Pixel p) { float x = Mathf.Abs(t.O.x); p.A = Brush.Times(p.A, 1 - 0.45f * Brush.Line(x - 0.004f, 0.0012f, 0.001f)); p.A = Color.Lerp(p.A, Brush.Hex("c79a5a"), Brush.Stitch(t.O.y + t.O.z, x - 0.010f) * 0.7f); }
    private static void Vest(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f), worn = Brush.Fbm(t.O * 40f, 3), twill = Brush.Noise(new Vector3((t.O.x + t.O.y) * 700, (t.O.x - t.O.y) * 90, t.O.z * 200)); Color c = Brush.Cloth(in t, Denim, 0.9f, 0.45f); c = Color.Lerp(c, Brush.Times(Brush.Hex("6f8ab8"), 0.6f + 0.4f * s), trim * 0.8f);
        c = Color.Lerp(c, Brush.Hex("8ea6cf"), Brush.Step(0.60f, 0.80f, worn) * 0.35f); p.A = Brush.Times(c, 0.90f + 0.20f * twill); p.Gloss = 0.14f; p.Bump = 1.15f; p.Height = twill * 0.0002f;
    }
}

/// <summary>Kao "Tiger" Siriwat: Muay Thai fighter, red shorts with a golden tiger, headband, wrapped hands and feet.</summary>
public sealed class Kao : Fighter
{
    private static readonly Color Red = Brush.Hex("b3141c"), Gold = Brush.Hex("e9b03a"), White = Brush.Hex("ebe6de"), Ink = Brush.Hex("1a1518");
    protected override void Make()
    {
        var tone = new SkinTone("bd8258", "562b1a", "e8b988", "a8573c") { Gloss = 0.50f }; Geo head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.92f, chinDown: -0.003f, nose: 1.02f, noseLength: 0.90f, eyes: 1.06f, brow: -0.001f);
        var w = new Wardrobe(Body, head, false); w.Gloves(true); Geo bands = new Geo(); var skin = Gear.Like(w.Torso); foreach (int s in new[] { -1, 1 }) { Vector3 c = new Vector3(s * 0.352f, 1.366f, -0.032f), d = new Vector3(s * 0.785f, -0.62f, 0); bands.Add(Gear.Band(w.Torso, c, d, 0.026f, 0.007f, Z.ArmBand, skin, 18, 0.14f)); }
        w.Legs = Wardrobe.BareLegs(0.86f, 0.10f, 1.02f).Add(Wardrobe.Feet()); w.Shorts(0.575f, 0.066f); w.Wear(Gear.Sash(Body, w.Outside, 1.045f, 0.104f, 0, tilt: 4, tails: false)); w.Wear(bands);
        foreach (int s in new[] { -1, 1 }) w.Wear(Gear.Tail(Body, s < 0 ? "ArmL" : "ArmR", s < 0 ? "L UpperArm" : "R UpperArm", new Vector3(s * 0.392f, 1.408f, -0.040f), new Vector3(s * 0.45f, -0.9f, -0.35f), 0.15f, 0.020f, s * 25, s, Z.Ribbon, 0.6f, 2));
        Geo band = Gear.Headband(Body, head, 1.777f, -9, 0.026f, 1.752f, true, 0.40f, 0.026f); G.Add(w.All).Add(new Hair(w.Head, Body.On("Head"), 31).Short(1.05f).G).Add(band); Body.Size("Head", 1.08f).Limb("UpperArm", "Forearm", 0.97f);

        var face = new FaceLook
        {
            Tone = tone, Hair = Brush.Hex("130f0d"), Iris = Brush.Hex("3f2615"), Lips = Brush.Hex("a9654c"), LipPower = 0.25f, Liner = 0.35f, Lash = 0.6f, Sideburn = 1.716f,
            BrowLine = new[] { new Vector3(0.0120f, 1.7440f, 0.0032f), new Vector3(0.026f, 1.7490f, 0.0046f), new Vector3(0.044f, 1.7545f, 0.0036f), new Vector3(0.056f, 1.7520f, 0.0010f) },
        };
        Brush.LoadStamp("tiger"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone, 1.15f); Paints[Z.Hair] = Hair.Colour(Brush.Hex("090706"), Brush.Hex("231b18"), Brush.Hex("7c6a5c"), null, 0.9f); Paints[Z.Glove] = P.Bandage(tone, White).Then((in Texel t, ref Pixel p) => { float l = Brush.Line(P.AlongForearm(t.O) - 0.135f, 0.006f, 0.002f); p.A = Color.Lerp(p.A, Red, l * (1 - p.Skin)); });
        Paints[Z.Leg] = P.Leg(tone).Then(Ankle); Paints[Z.Foot] = P.Foot(tone, White); Paints[Z.Shorts] = Shorts; Paints[Z.Rim] = P.Cloth(Gold, 1, 0.4f); Paints[Z.Sash] = Belt;
        Paints[Z.ArmBand] = Paints[Z.Headband] = (in Texel t, ref Pixel p) => { float k = Mathf.Repeat(t.Q.x * 26, 1), y = t.Q.y; p.A = Color.Lerp(White, Red, Brush.Line(k - 0.5f, 0.26f, 0.05f) * Brush.Between(y, 0.28f, 0.72f, 0.05f)); p.A = Color.Lerp(p.A, Red, Mathf.Clamp01(Brush.Step(0.20f, 0.17f, y) + Brush.Step(0.80f, 0.83f, y))); p.Gloss = 0.2f; };
        Paints[Z.Ribbon] = (in Texel t, ref Pixel p) => { P.Woven(Red, new Vector3(60, 60, 9), 0.0010f, 0.26f, 5, 0.5f)(in t, ref p); p.A = Color.Lerp(p.A, White, Mathf.Clamp01(Brush.Step(0.14f, 0.10f, t.Q.y) + Brush.Step(0.86f, 0.90f, t.Q.y))); };
    }
    private static void Ankle(in Texel t, ref Pixel p)
    {
        float y = t.O.y, s = Brush.Step(0.292f, 0.286f, y + 0.010f * Mathf.Sin(t.Q.x * 6.28f)); if (s <= 0) return; Vector2 q = Brush.Wrap(y, t.Q.x, 0.026f, 1); Color c = Brush.Times(White, q.x * (0.88f + 0.16f * Brush.Fbm(t.O * 30f, 3))); c = Color.Lerp(c, Brush.Times(c, 0.55f), q.y * 0.7f); c = Color.Lerp(c, Red, Brush.Between(y, 0.255f, 0.266f, 0.002f)); p.A = Color.Lerp(p.A, c, s); p.Skin *= 1 - s; p.Gloss = Mathf.Lerp(p.Gloss, 0.12f, s); p.Height = q.x * 0.0012f * s;
    }
    private static void Shorts(in Texel t, ref Pixel p)
    {
        float f = Brush.Step(0.25f, 0.95f, Brush.Folds(t.O, new Vector3(22, 5, 22), 9)); p.A = Color.Lerp(Brush.Times(Red, 0.42f), Color.Lerp(Red, Brush.Hex("ff6a50"), 0.35f), f * f); float y = t.O.y, d = P.ShortsSide(t.O); float hem = Brush.Between(y, 0.583f, 0.603f, 0.002f) + Brush.Between(y, 0.610f, 0.614f, 0.0015f), zig = Brush.Line(y - 0.593f - 0.005f * Mathf.Sin((t.O.x + t.O.z) * 260), 0.0016f, 0.001f);
        Color gold = Brush.Times(Gold, 0.62f + 0.45f * f); float side = Brush.Line(Mathf.Abs(d) - 0.020f, 0.0026f, 0.0015f); p.A = Color.Lerp(p.A, gold, Mathf.Clamp01(hem + side)); p.A = Color.Lerp(p.A, Red, zig);
        float metal = Mathf.Clamp01(hem + side); if (t.O.z > -0.02f) { float x = Mathf.Abs(t.O.x); Color k = Brush.Stamp("tiger", t.O.x < 0 ? (x - 0.050f) / 0.175f : 1 - (x - 0.050f) / 0.175f, (y - 0.640f) / 0.175f); p.A = Color.Lerp(p.A, Brush.Times(k, 0.70f + 0.40f * f), k.a); metal = Mathf.Max(metal, k.a * 0.8f); }
        p.Gloss = 0.46f; p.Metal = metal * 0.4f; p.Bump = 0; p.Height = f * 0.0022f;
    }
    private static void Belt(in Texel t, ref Pixel p)
    {
        float y = t.Q.y, k = Mathf.Repeat(t.Q.x * 14, 1); P.Woven(Gold, new Vector3(20, 90, 20), 0.001f, 0.4f, 4, 0.5f)(in t, ref p); float dia = Brush.Step(0.30f, 0.24f, Mathf.Abs(k - 0.5f) + Mathf.Abs(y - 0.5f) * 0.9f), rim = Mathf.Clamp01(Brush.Step(0.24f, 0.21f, y) + Brush.Step(0.80f, 0.83f, y)); p.A = Color.Lerp(p.A, Ink, rim); p.A = Color.Lerp(p.A, Brush.Times(Red, 0.9f), dia); p.Metal = (1 - rim) * (1 - dia) * 0.5f;
    }
}

/// <summary>Blaze: the hero's rival. Blond spikes, black leather vest with flames, red gloves, chain.</summary>
public sealed class Blaze : Fighter
{
    private static readonly Color Red = Brush.Hex("d3161d"), Ink = Brush.Hex("18161b"), Steel = Brush.Hex("c0c2cc"), Fire = Brush.Hex("ff5a1e");
    protected override void Make()
    {
        var tone = new SkinTone("d29b78", "6e3829", "f5cdac", "c0644e"); Geo head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.97f, chinDown: 0.002f, nose: 0.94f, noseLength: 0.94f, eyes: 1.06f, mouth: 1.02f, brow: 0.001f);
        var w = new Wardrobe(Body, head, false); w.Gloves(); w.Vest(0, 0.010f); var on = Gear.Like(w.Torso); w.Wear(Gear.Necklace(w.Torso, 0.090f, 1.360f, on, 0.018f, 0.0085f)); w.Legs = FighterParts.CargoLegs(); w.Wear(FighterParts.Belt()); w.Wear(Gear.BeltChain(w.Legs, -1, 1.035f)); w.Wear(FighterParts.KneePads());
        G.Add(w.All).Add(new Hair(w.Head, Body.On("Head"), 23).Spiky(0.98f).G); Body.Size("Head", 1.09f);

        var face = new FaceLook
        {
            Tone = tone, Hair = Brush.Hex("7a5220"), Iris = Brush.Hex("c0341a"), Lips = Brush.Hex("b8705c"), LipPower = 0.25f, Liner = 0.55f, Lash = 0.7f, Sideburn = 1.722f, BrowColour = Brush.Hex("6a4418"), EyeGlow = 0.35f,
            BrowLine = new[] { new Vector3(0.0110f, 1.7425f, 0.0036f), new Vector3(0.025f, 1.7490f, 0.0052f), new Vector3(0.043f, 1.7580f, 0.0040f), new Vector3(0.056f, 1.7570f, 0.0010f) },
        };
        Brush.LoadStamp("flames"); Paints[Z.Head] = P.Face(face); Paints[Z.Eye] = P.Eye(face); Paints[Z.Skin] = P.Skin(tone); Paints[Z.Hair] = Hair.Colour(Brush.Hex("6b4312"), Brush.Hex("dc9e32"), Brush.Hex("ffedb0"), null, 0.9f); Paints[Z.Vest] = Vest; Paints[Z.Chain] = P.Links(Steel, 0.014f); Paints[Z.StrapMetal] = P.Metal(Steel); Paints[Z.Pad] = P.Leather(Brush.Hex("26262e"), 1.1f, 0.6f, 0.5f);
        Paints[Z.Glove] = P.Glove(tone, Red, 0.62f).Then((in Texel t, ref Pixel p) => { if (p.Skin > 0.5f) return; float a = P.AlongForearm(t.O), c = Brush.Between(a, 0.150f, 0.180f, 0.002f); p.A = Color.Lerp(p.A, Ink, c); });
        Paints[Z.Trousers] = Trousers; Paints[Z.Sock] = P.Cloth(Ink, 0.8f); Paints[Z.Shoe] = P.Sneaker(Ink, Red, Brush.Hex("e2dfe2"), 0.7f, 0.6f); Paints[Z.Sole] = P.Cloth(Red, 0.6f, 0.25f); Paints[Z.Belt] = P.Leather(Ink); Paints[Z.Buckle] = P.Metal(Steel);
    }
    private static void Vest(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f), w = Brush.Fbm(t.O * 260f, 2); Color c = Brush.Times(Brush.Cloth(in t, Ink, 1.0f, 0.30f), 0.92f + 0.16f * w); c = Color.Lerp(c, Brush.Times(Red, 0.45f + 0.45f * s), trim);
        float x = Mathf.Abs(t.O.x), u = t.O.z < 0 ? 0.5f - t.O.x / 0.44f : (x - 0.02f) / 0.24f; Color f = Brush.Stamp("flames", u, (t.O.y - 1.120f) / 0.235f); c = Color.Lerp(c, Brush.Times(f, 0.75f + 0.25f * s), f.a); p.A = c; p.Gloss = 0.60f * (0.75f + 0.5f * w); p.Glow = f.a * 0.30f; p.Bump = 1.15f; p.Height = w * 0.0003f;
    }
    private static void Trousers(in Texel t, ref Pixel p)
    {
        P.Cloth(Ink, 1.0f, 0.24f, 0.28f, 0.07f)(in t, ref p); float d = P.SideSeam(t.O), s = Mathf.Clamp(t.Shade, 0.3f, 1.6f), y = t.O.y; float lick = 0.018f + 0.010f * Mathf.Sin(y * 55) + 0.006f * Mathf.Sin(y * 131 + 1), k = Brush.Line(d, lick, 0.002f) * Brush.Step(0.28f, 0.30f, y); p.A = Color.Lerp(p.A, Brush.Times(Red, 0.35f + 0.65f * s), k);
    }
}

/// <summary>Vexa: street punk with neon pink hair, short leather jacket and a machine arm.</summary>
public sealed class Vexa : Lady
{
    private static readonly Color Pink = Brush.Hex("ff2d95"), Ink = Brush.Hex("17141d"), Violet = Brush.Hex("5a2bb8"), Steel = Brush.Hex("c0c2cc");
    protected override void Make()
    {
        var tone = new SkinTone("d8a48a", "7a4236", "f3d0ba", "c86c68") { Contrast = 0.5f, Gloss = 0.38f }; Geo head = LadyHead(0.76f, 0.78f, 1.40f, 0.82f); Wardrobe w = Start(head); w.Gloves();
        Geo top = w.Tight(v => Mathf.Min(Wardrobe.TankLine(v, 1.420f, 1.480f, 0.112f, 0.030f, 1.235f, 1.34f), Wardrobe.UnderVest(v)), 0.005f, Z.Top, Z.Rim, v => Bust(v.O), 0.026f); w.Vest(0, 0.012f, top, 1.215f); w.Legs = Hips(FighterParts.SlimLegs()); w.Wear(FighterParts.Boots()); w.Yoke(0.985f, 1.108f, 0.004f); w.Wear(Gear.Sash(Body, w.Outside, 1.090f, 0.046f, 0, tilt: 3, tails: false)); var both = Canvas.Shared; Canvas.Shared = z => z != Z.Glove && both(z);
        Geo all = w.All; Body.Warp(all, Shape); G.Add(all).Add(Choker(all, 0.021f, 0.0045f)).Add(Cut(w.Head)); Slim(1.02f, 0.94f);

        FaceLook face = LadyLook(tone, "24101f", "2fc4e6", "8a2458"); face.Liner = 0.85f; face.Scalp = 0; face.EyeGlow = 0.25f; Brush.LoadStamp("demon"); Paints[Z.Head] = P.Face(face).Then(Marks); Paints[Z.Eye] = P.Eye(face, 0.0305f, 1.7300f, 0.0068f);
        Paint arm = P.Cyber(Brush.Hex("6e7286"), Pink, 0.03f, -1); Paints[Z.Skin] = P.Skin(tone, 0.8f).Then((in Texel t, ref Pixel p) => p.Bump = 0.30f).Then(arm); Paints[Z.Glove] = P.Glove(tone, Ink).Then(arm); Paints[Z.HairCap] = Shaved(tone); Paints[Z.Hair] = Hair.Colour(Brush.Hex("5a0d3a"), Brush.Hex("f0268a"), Brush.Hex("ffc4e4"), Brush.Hex("7a3cff"), 0.9f, 0.18f);
        Paints[Z.Top] = Top; Paints[Z.Rim] = P.Cloth(Pink, 1, 0.3f); Paints[Z.Vest] = Vest; Paints[Z.Sash] = Studs; Paints[Z.Choker] = (in Texel t, ref Pixel p) => { P.Leather(Ink)(in t, ref p); float k = Brush.Step(0.30f, 0.22f, new Vector2(Mathf.Repeat(t.Q.x * 18, 1) - 0.5f, (t.Q.y - 0.5f) * 1.0f).magnitude); p.A = Color.Lerp(p.A, Steel, k); p.Metal = k; };
        Paints[Z.Trousers] = Trousers; Paints[Z.Boot] = P.Leather(Ink, 1, 0.65f); Paints[Z.Sole] = P.Cloth(Pink, 0.4f, 0.3f).Then((in Texel t, ref Pixel p) => p.Glow = 0.35f); Paints[Z.Strap] = P.Leather(Violet, 1, 0.6f); Paints[Z.StrapMetal] = P.Metal(Steel);
    }
    /// <summary>Slim trousers of the men with the hips of a woman and a high waist.</summary>
    private static Geo Hips(Geo g)
    {
        Wardrobe.SmoothWaist(g, 0.930f, 0.970f, 1.040f);
        g.Bend(v => { Vector3 p = v.P; float k = Figure.Table(p.y, 0.60f, 1.0f, 0.84f, 1.10f, 0.95f, 1.15f, 1.04f, 1.10f), z = Figure.Table(p.y, 0.62f, 1.0f, 0.88f, 1.10f, 1.04f, 1.02f); return new Vector3(p.x * k, p.y, 0.03f + (p.z - 0.03f) * (p.z < 0.03f ? z * 1.06f : z)); }); return g.RecalcNormals();
    }
    private Geo Cut(Geo head)
    {
        // one side shaved, long hair thrown to the other one
        Geo g = Hair.Cap(head, Hair.Hairline, 0.0045f); var h = new Hair(head, Body.On("Head"), 12) { Rings = 6, Sides = 4 }; Vector3 left = Vector3.left, down = Vector3.down, back = Vector3.back, up = Vector3.up, fwd = Vector3.forward; h.Flow = p => left + back * 0.25f;
        h.Row(6, 40, -40, 58, 2, 0.62f, up * 0.35f + fwd * 0.10f, down * 0.75f + left * 0.15f, 0.150f, 0.046f, 0.020f, 0.08f, 0, 3); h.Row(6, 60, -70, 70, 3, 0.55f, up * 0.30f, down * 0.70f + back * 0.05f, 0.165f, 0.050f, 0.022f, 0.08f, 0, 3); h.Row(6, 130, 230, 70, 3, 0.45f, up * 0.20f, down * 0.75f + back * 0.10f, 0.165f, 0.050f, 0.022f, 0.08f, 0, 3);
        h.Flow = p => left * 0.4f + down; h.Row(6, -52, -130, 40, 3, 0.36f, left * 0.15f, down * 0.35f, 0.150f, 0.046f, 0.018f, 0.08f, 0, 3); h.Row(5, -75, -150, 18, 3, 0.26f, left * 0.05f, down * 0.20f, 0.120f, 0.044f, 0.016f, 0.08f, 0, 2); h.Row(5, 200, 240, 30, 4, 0.30f, back * 0.1f, down * 0.30f, 0.140f, 0.046f, 0.017f, 0.08f, 0, 2);
        h.Flow = null; h.Lock(-34, 47, 0.42f, fwd * 0.45f + left * 0.30f, down * 0.95f, 0.110f, 0.034f, 0.013f); h.Lock(-48, 43, 0.36f, fwd * 0.35f + left * 0.25f, down * 0.75f, 0.140f, 0.036f, 0.013f); h.Lock(-18, 50, 0.46f, fwd * 0.50f + left * 0.45f, down * 0.95f, 0.085f, 0.030f, 0.012f);
        return g.Add(h.G);
    }
    private static Paint Shaved(SkinTone tone) => (in Texel t, ref Pixel p) =>
    {
        float n = Brush.Noise(t.O * 900f), lines = Mathf.Clamp01(Brush.Line(t.O.y - 1.768f - 0.25f * t.O.z, 0.0016f, 0.001f) + Brush.Line(t.O.y - 1.756f - 0.25f * t.O.z, 0.0016f, 0.001f)) * Brush.Step(0.02f, 0.05f, t.O.x); p.A = Color.Lerp(Brush.Hex("2a1424"), Brush.Hex("5c2348"), n); float e = Hair.Hairline(new Geo.Vert { O = t.O }); p.A = Color.Lerp(p.A, Brush.Times(tone.Mid, 0.85f), Brush.Step(0.012f, 0.001f, e + 0.008f * (n - 0.5f))); p.A = Color.Lerp(p.A, Pink, lines); p.Glow = lines * 0.6f; p.Gloss = 0.25f; p.Bump = 0; p.Skin = 0.2f;
    };
    private static void Marks(in Texel t, ref Pixel p)
    {
        if (t.O.z < 0.03f) return; float x = Mathf.Abs(t.O.x), l = P.Stroke(new Vector2(x, t.O.y), new[] { new Vector3(0.036f, 1.7150f, 0.0012f), new Vector3(0.044f, 1.7050f, 0.0020f), new Vector3(0.047f, 1.6900f, 0.0008f) }) * (t.O.x < 0 ? 1 : 0); p.A = Color.Lerp(p.A, Pink, l); p.Glow = Mathf.Max(p.Glow, l * 0.6f); p.Skin *= 1 - l;
    }
    private static void Top(in Texel t, ref Pixel p)
    {
        float s = Mathf.Lerp(1, Mathf.Clamp(t.Shade, 0.5f, 1.5f), 0.35f), f = Brush.Folds(t.O, new Vector3(10, 26, 10), 3); p.A = Brush.Times(Brush.Hex("2b2438"), s * (0.75f + 0.45f * f)); if (t.O.z > 0) { float k = Brush.Stamp("demon", (t.O.x + 0.058f) / 0.116f, (t.O.y - 1.285f) / 0.116f).a; p.A = Color.Lerp(p.A, Pink, k); p.Glow = k * 0.35f; } p.Gloss = 0.30f; p.Bump = 0; p.Height = f * 0.0012f;
    }
    private static void Vest(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f), w = Brush.Fbm(t.O * 260f, 2); p.A = Brush.Times(Brush.Cloth(in t, Ink, 1.0f, 0.36f), 0.92f + 0.16f * w); p.A = Color.Lerp(p.A, Brush.Times(Violet, 0.5f + 0.5f * s), trim); float hem = Brush.Line(t.O.y - 1.226f, 0.0030f, 0.0015f); p.A = Color.Lerp(p.A, Pink, hem); p.Glow = hem * 0.7f; p.Gloss = 0.66f * (0.75f + 0.5f * w); p.Bump = 1.1f; p.Height = w * 0.0003f;
    }
    private static void Studs(in Texel t, ref Pixel p) { P.Leather(Ink)(in t, ref p); float k = Brush.Step(0.30f, 0.22f, new Vector2(Mathf.Repeat(t.Q.x * 46, 1) - 0.5f, (t.Q.y - 0.5f) * 1.7f).magnitude); p.A = Color.Lerp(p.A, Steel, k); p.Metal = k; p.Gloss = Mathf.Lerp(p.Gloss, 0.8f, k); }
    private static void Trousers(in Texel t, ref Pixel p)
    {
        float f = Brush.Step(0.25f, 0.95f, Brush.Folds(t.O, new Vector3(20, 11, 20), 6)); Color c = Color.Lerp(Brush.Hex("121018"), Brush.Hex("2f2941"), f * f); float d = P.SideSeam(t.O), line = Brush.Line(d, 0.0032f, 0.0015f) * Brush.Step(0.33f, 0.35f, t.O.y); p.A = Color.Lerp(c, Pink, line); p.Glow = line * 0.75f; p.Gloss = 0.62f; p.Bump = 0; p.Height = f * 0.0020f;
        float strap = t.O.x > 0 ? Mathf.Clamp01(Brush.Between(t.O.y, 0.735f, 0.758f, 0.002f) + Brush.Between(t.O.y, 0.785f, 0.808f, 0.002f)) : 0; p.A = Color.Lerp(p.A, Violet, strap); p.Glow *= 1 - strap;
    }
}

/// <summary>Krane: bald enforcer of a corporation, armoured vest, machine arm, red eye.</summary>
public sealed class Krane : Fighter
{
    private static readonly Color Ink = Brush.Hex("1c1e26"), Plate = Brush.Hex("8b909e"), Red = Brush.Hex("ff2a2a"), Grey = Brush.Hex("454a56");
    protected override void Make()
    {
        var tone = new SkinTone("c29078", "5e3428", "e6bda2", "ac6452"); Geo head = FighterParts.BruteHead(); var w = new Wardrobe(Body, head, false); w.Gloves();
        w.Tight(v => Wardrobe.TankLine(v, 1.500f, 1.545f, 0.140f, 0.050f, 1.055f, 1.30f), 0.011f, Z.Top, Z.Rim, v => Relief(v.O)); w.Legs = FighterParts.CargoLegs().Clip(v => v.P.y - 0.235f); Geo boots = FighterParts.Boots(); GeoTools.Sink(boots, w.Legs, 0.006f, 0.05f); w.Wear(boots).Wear(FighterParts.Belt()).Wear(FighterParts.KneePads());
        var like = Gear.Like(w.Torso);
        // plates over the shoulders, a lens in place of the right eye, cables from the neck to the arm; the right arm is a machine
        float Outer(Vector3 o) { var q = new Vector3(Mathf.Abs(o.x), o.y, o.z); Vector3 d = new Vector3(0.785f, -0.620f, 0), e = q - new Vector3(0.28f, 1.42f, -0.03f); return Vector3.Dot(e - d * Vector3.Dot(e, d), new Vector3(0.620f, 0.785f, 0)); }
        w.Plate(v => Mathf.Min(Mathf.Min(P.AlongArm(v.O) - 0.030f, 0.122f - P.AlongArm(v.O)), Outer(v.O) + 0.012f), 0.010f, 0.004f); w.Plate(v => Mathf.Min(Mathf.Min(P.AlongArm(v.O) + 0.085f, 0.052f - P.AlongArm(v.O)), Mathf.Min(Outer(v.O) - 0.004f, Mathf.Abs(v.O.x) - 0.165f)), 0.017f, 0.006f);
        var both = Canvas.Shared; Canvas.Shared = z => z != Z.Glove && both(z);
        Geo.Weights skull = Body.On("Head"); Geo lens = GeoTools.Blob(new Vector3(0.0335f, 1.7375f, 0.0830f), new Vector3(0.0150f, 0.0150f, 0.0120f), Z.Visor, _ => skull, null, 10, 6); w.Wear(lens); Geo cables = new Geo();
        for (int k = 0; k < 3; k++) { var line = GeoTools.Curve(new[] { new Vector3(0.050f, 1.690f - k * 0.016f, -0.060f), new Vector3(0.090f, 1.640f - k * 0.012f, -0.100f - k * 0.008f), new Vector3(0.150f + k * 0.012f, 1.560f, -0.110f), new Vector3(0.215f + k * 0.012f, 1.500f, -0.070f) }, 3); Geo.Weights a = Body.On("Neck"), b = Body.On("R Clavicle"); cables.Add(GeoTools.Tube(line, _ => Vector2.one * 0.011f, Vector3.up, 5, Z.Implant, u => Geo.Weights.Lerp(u < 0.25f ? skull : a, b, u))); } w.Wear(cables);
        Geo all = w.All; Body.Warp(all, p => Figures.Heavy(p, 1.07f, 1.05f)); G.Add(all); Body.Limb("UpperArm", "Forearm", 1.10f).Limb("Forearm", "Hand", 1.10f).SizeBoth("Hand", 1.06f).Size("Head", 1.03f);

        Paint arm = P.Cyber(Brush.Hex("767b8a"), Red, 0.02f, 1); Paints[Z.Head] = P.Skin(tone, 1.1f).Then(Implants); Paints[Z.Ear] = P.Skin(tone); Paints[Z.Eye] = (in Texel t, ref Pixel p) => { p.A = t.C; p.Gloss = 0.8f; }; Paints[Z.Skin] = P.Skin(tone, 1.1f).Then(arm); Paints[Z.Glove] = P.Glove(tone, Ink).Then(arm);
        Paints[Z.Top] = Armour; Paints[Z.Rim] = P.Cloth(Ink); Paints[Z.Pad] = Shield; Paints[Z.Visor] = (in Texel t, ref Pixel p) => { float r = new Vector2(t.O.x - 0.0335f, t.O.y - 1.7375f).magnitude; p.A = Color.Lerp(Red, Brush.Hex("20222a"), Brush.Step(0.0078f, 0.0090f, r)); p.A = Color.Lerp(p.A, Brush.Hex("ffd0c0"), Brush.Step(0.0034f, 0.0020f, r)); p.Glow = Brush.Step(0.0090f, 0.0078f, r); p.Gloss = 0.9f; p.Metal = 1 - p.Glow; };
        Paints[Z.Implant] = (in Texel t, ref Pixel p) => { float k = Mathf.Repeat(t.Q.x * 26, 1); p.A = Brush.Times(Brush.Hex("2a2c36"), 0.6f + 0.8f * Brush.Step(0.1f, 0.4f, k) * Brush.Step(0.95f, 0.6f, k)); p.Gloss = 0.6f; p.Metal = 0.5f; }; Paints[Z.Trousers] = P.Cloth(Grey, 1.1f, 0.2f, 0.30f, 0.07f).Then((in Texel t, ref Pixel p) => { float d = P.SideSeam(t.O), l = Brush.Line(d, 0.0025f, 0.0015f) * Brush.Between(t.O.y, 0.62f, 0.82f, 0.004f); p.A = Color.Lerp(p.A, Red, l); p.Glow = l * 0.8f; });
        Paints[Z.Boot] = P.Leather(Ink, 1, 0.55f); Paints[Z.Sole] = P.Cloth(Brush.Hex("101116")); Paints[Z.Strap] = P.Leather(Grey); Paints[Z.StrapMetal] = P.Metal(Plate); Paints[Z.Belt] = P.Leather(Ink); Paints[Z.Buckle] = P.Metal(Red);
    }
    private static float Relief(Vector3 o) { float x = Mathf.Abs(o.x); if (o.z < 0) return 0.004f * Brush.Between(o.y, 1.20f, 1.44f, 0.02f) * Brush.Step(0.15f, 0.12f, x); float chest = Brush.Between(o.y, 1.300f, 1.455f, 0.016f) * Brush.Between(x, 0.010f, 0.165f, 0.014f); return 0.007f * chest; }
    private static void Armour(in Texel t, ref Pixel p)
    {
        float x = Mathf.Abs(t.O.x), y = t.O.y, wear = Brush.Fbm(t.O * 55f, 3), s = Mathf.Lerp(1, Mathf.Clamp(t.Shade, 0.5f, 1.5f), 0.35f); bool front = t.O.z > 0; float plate = front ? Brush.Between(y, 1.300f, 1.455f, 0.004f) * Brush.Between(x, 0.010f, 0.165f, 0.004f) : Brush.Between(y, 1.20f, 1.44f, 0.004f) * Brush.Step(0.146f, 0.142f, x), abs = front ? Brush.Between(Mathf.Repeat(y - 1.075f, 0.052f), 0.004f, 0.047f, 0.003f) * Brush.Between(x, 0.006f, 0.098f, 0.003f) * Brush.Between(y, 1.075f, 1.282f, 0.004f) : 0;
        Color cloth = Brush.Times(Ink, s * (0.8f + 0.4f * Brush.Noise(t.O * 300f))), metal = Brush.Times(Plate, s * (0.55f + 0.35f * wear)), rubber = Brush.Times(Brush.Hex("353a47"), s * (0.8f + 0.4f * wear)); p.A = Color.Lerp(Color.Lerp(cloth, rubber, abs), metal, plate); float line = front ? Brush.Line(y - 1.378f - 0.12f * x, 0.0022f, 0.0012f) * Brush.Between(x, 0.030f, 0.140f, 0.003f) : Brush.Line(x, 0.003f, 0.0015f) * Brush.Between(y, 1.22f, 1.42f, 0.004f);
        p.A = Color.Lerp(p.A, Red, line); p.Glow = line; p.Metal = plate * 0.85f * (1 - line); p.Gloss = Mathf.Lerp(Mathf.Lerp(0.18f, 0.4f, abs), 0.65f - 0.2f * wear, plate); p.Bump = 0; p.Height = Mathf.Max(plate, abs) * 0.0014f;
    }
    private static void Shield(in Texel t, ref Pixel p)
    {
        float wear = Brush.Fbm(t.O * 55f, 3); if (t.O.y < 1.0f) { P.Leather(Ink, 1, 0.5f)(in t, ref p); p.A = Color.Lerp(p.A, Brush.Times(Plate, 0.5f * Mathf.Clamp(t.Shade, 0.4f, 1.8f)), 0.6f); p.Metal = 0.6f; return; }
        float a = P.AlongArm(t.O), line = Mathf.Clamp01(Brush.Line(a - 0.036f, 0.0022f, 0.0012f) + Brush.Line(a - 0.106f, 0.0022f, 0.0012f)), groove = Brush.Line(a + 0.018f, 0.0016f, 0.0010f); p.A = Brush.Times(Plate, 0.50f + 0.40f * wear); p.A = Brush.Times(p.A, 1 - 0.7f * groove); p.A = Color.Lerp(p.A, Red, line); p.Glow = line; p.Metal = 0.85f * (1 - line); p.Gloss = 0.68f - 0.22f * wear; p.Bump = 0; p.Height = -groove * 0.0012f;
    }
    private static void Implants(in Texel t, ref Pixel p)
    {
        float x = t.O.x, y = t.O.y, z = t.O.z; float plate = x > 0.012f ? P.Poly(new Vector2(z, y), 0.002f, new Vector2(-0.075f, 1.770f), new Vector2(-0.020f, 1.758f), new Vector2(0.030f, 1.762f), new Vector2(0.052f, 1.752f), new Vector2(0.070f, 1.775f), new Vector2(0.045f, 1.806f), new Vector2(-0.020f, 1.822f), new Vector2(-0.070f, 1.808f)) : 0; float ring = x > 0 && z > 0.03f ? Brush.Step(0.0235f, 0.0215f, new Vector2(x - 0.0335f, y - 1.7375f).magnitude) : 0, on = Mathf.Max(plate, ring); if (on <= 0) return;
        float wear = Brush.Fbm(t.O * 60f, 3), cut = Mathf.Clamp01(Brush.Line(z - 0.004f, 0.0010f, 0.0008f) + Brush.Line(y - 1.788f, 0.0010f, 0.0008f)) * plate, led = Brush.Line(y - 1.7965f, 0.0014f, 0.0008f) * Brush.Between(z, 0.010f, 0.042f, 0.002f) * plate; Color c = Color.Lerp(Brush.Times(Plate, 0.62f + 0.36f * wear), Brush.Hex("0c0d12"), cut); c = Color.Lerp(c, Red, led); p.A = Color.Lerp(p.A, c, on); p.Metal = on * 0.85f * (1 - led); p.Gloss = Mathf.Lerp(p.Gloss, 0.68f, on); p.Skin *= 1 - on; p.Glow = led; p.Height = on * 0.0012f - cut * 0.0010f;
    }
}

/// <summary>Zero: a runner of the night. Black hooded techwear with cyan light, an LED mask instead of a face.</summary>
public sealed class Zero : Fighter
{
    private static readonly Color Ink = Brush.Hex("191b24"), Cyan = Brush.Hex("27e4ff"), Magenta = Brush.Hex("ff2fa8"), Grey = Brush.Hex("3b4050");
    protected override void Make()
    {
        var tone = new SkinTone("c8967a", "643628", "ecc4a4", "b0644e"); Geo head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.92f); var w = new Wardrobe(Body, head, false); Geo skin = w.Skin, hood = Gear.HoodUp(skin, Body.On("Head"), 0.024f), mask = Gear.Mask(w.Head, 1.786f, 1.606f, 0.012f);
        Geo tee = w.Tee(0.005f, 0.225f), sleeves = w.Sleeves(0.44f, 0.016f, 5, -0.112f), gloves = w.Gloves(); GeoTools.Sink(gloves, sleeves, 0.004f, 0.03f); w.Vest(0, 0.013f, tee, 0, 0, sleeves); w.Legs = FighterParts.CargoLegs(); w.Wear(FighterParts.Belt()); w.Wear(Gear.Cords(w.Outside, 0.100f, 1.485f, 0.16f)); w.Wear(Gear.HoodDown(skin, 0.06f, 1.0f, Z.Collar)).Wear(hood).Wear(mask); G.Add(w.All); Body.Size("Head", 1.04f).Limb("UpperArm", "Forearm", 0.92f).Limb("Forearm", "Hand", 0.94f);

        Brush.LoadStamp("demon"); Paints[Z.Head] = Paints[Z.Eye] = P.Woven(Brush.Hex("101218"), new Vector3(30, 60, 30), 0.001f, 0.2f, 3, 0.6f); Paints[Z.Skin] = Paints[Z.Head]; Paints[Z.Visor] = Led; Paints[Z.Hood] = P.Woven(Ink, new Vector3(16, 9, 16), 0.0030f, 0.22f, 6, 0.9f).Then((in Texel t, ref Pixel p) => { float l = Brush.Between(t.Q.x, 0.42f, 0.66f, 0.05f); p.A = Color.Lerp(p.A, Cyan, l); p.Glow = l; });
        Paints[Z.Collar] = P.Woven(Ink, new Vector3(13, 26, 13), 0.0030f, 0.2f, 5, 0.9f); Paints[Z.Cuff] = P.Cloth(Grey); Paints[Z.Trim] = P.Glow(Cyan, 0.7f); Paints[Z.Shirt] = P.Cloth(Grey, 0.8f, 0.2f, 0.3f); Paints[Z.Vest] = Jacket; Paints[Z.Sleeve] = P.SleeveCloth(Ink, 5, 0.30f).Then(Lines); Paints[Z.Glove] = P.Glove(tone, Brush.Hex("12131a")).Then((in Texel t, ref Pixel p) => { float a = P.AlongForearm(t.O), l = Brush.Line(a - 0.288f, 0.0035f, 0.0015f); p.A = Color.Lerp(p.A, Cyan, l); p.Glow = l * (1 - p.Skin); });
        Paints[Z.Trousers] = P.Cloth(Ink, 1.0f, 0.24f, 0.30f, 0.07f).Then((in Texel t, ref Pixel p) => { float d = P.SideSeam(t.O), l = Brush.Line(d, 0.0028f, 0.0015f) * Brush.Step(0.30f, 0.32f, t.O.y); p.A = Color.Lerp(p.A, Cyan, l); p.Glow = l * 0.85f; }).Then(P.Strap(Magenta, -1, 0.725f, 0.013f)).Then(P.Strap(Magenta, -1, 0.680f, 0.005f)); Paints[Z.Sock] = P.Cloth(Ink, 0.8f); Paints[Z.Shoe] = P.Sneaker(Ink, Cyan, Brush.Hex("d6f8ff"), 0.7f, 0.6f).Then((in Texel t, ref Pixel p) => p.Glow = 0.55f * Brush.Step(0.030f, 0.026f, t.O.y)); Paints[Z.Sole] = P.Glow(Cyan, 0.6f); Paints[Z.Belt] = P.Leather(Ink); Paints[Z.Buckle] = P.Metal(Grey); Paints[Z.StrapMetal] = P.Leather(Ink);
    }
    private static void Led(in Texel t, ref Pixel p)
    {
        var q = new Vector2(Mathf.Abs(t.Q.x), t.Q.y); float eye = P.Stroke(q, new[] { new Vector3(0.011f, 1.7240f, 0.0030f), new Vector3(0.029f, 1.7340f, 0.0062f), new Vector3(0.049f, 1.7470f, 0.0026f) }), mouth = P.Stroke(q, new[] { new Vector3(0, 1.6500f, 0.0017f), new Vector3(0.0075f, 1.6600f, 0.0017f), new Vector3(0.015f, 1.6500f, 0.0017f), new Vector3(0.0225f, 1.6600f, 0.0017f), new Vector3(0.030f, 1.6500f, 0.0017f), new Vector3(0.037f, 1.6580f, 0.0012f) });
        float dot = (Mathf.Repeat(q.x, 0.0026f) < 0.0021f ? 1 : 0.35f) * (Mathf.Repeat(q.y, 0.0026f) < 0.0021f ? 1 : 0.35f), frame = Mathf.Clamp01(Brush.Line(q.y - 1.6920f - 0.25f * q.x, 0.0012f, 0.0010f) * Brush.Step(0.016f, 0.020f, q.x)); p.A = Color.Lerp(Brush.Hex("0b0d15"), Brush.Hex("1d2130"), Brush.Fbm(t.O * 30f, 2)); p.A = Brush.Times(p.A, 1 - 0.6f * frame);
        p.A = Color.Lerp(p.A, Cyan, eye * dot); p.A = Color.Lerp(p.A, Magenta, mouth * dot); p.Glow = Mathf.Max(eye, mouth) * dot; p.Gloss = 0.88f; p.Metal = 0.3f; p.Occlusion = 0.6f;
    }
    private static void Jacket(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f); Color c = Brush.Cloth(in t, Ink, 1.0f, 0.30f); c = Color.Lerp(c, Brush.Times(Grey, 0.5f + 0.5f * s), trim); float k = t.O.z < 0 ? Brush.Stamp("demon", 0.5f - t.O.x / 0.19f, (t.O.y - 1.195f) / 0.19f).a : 0, l = Brush.Line(t.O.y - 1.110f, 0.0026f, 0.0014f), g = Mathf.Max(k, l); p.A = Color.Lerp(c, k > l ? Magenta : Cyan, g); p.Glow = g * 0.8f; p.Gloss = 0.30f; p.Bump = 1.1f;
    }
    private static void Lines(in Texel t, ref Pixel p)
    {
        float s = P.AlongSleeve(t.O), r = s < 0.245f ? P.AroundArm(t.O) : P.AroundForearm(t.O), l = Mathf.Clamp01(Brush.Line(r - 0.25f, 0.0085f, 0.004f) * Brush.Step(0.02f, 0.03f, s) + Brush.Line(s - 0.105f, 0.0030f, 0.0015f)); p.A = Color.Lerp(p.A, Cyan, l); p.Glow = l * 0.85f;
    }
}

/// <summary>Riot: gang fighter with a burning mohawk, red leather, bandana with a skull's jaw.</summary>
public sealed class Riot : Fighter
{
    private static readonly Color Acid = Brush.Hex("a6ff1e"), Red = Brush.Hex("a5141c"), Ink = Brush.Hex("17161a"), Steel = Brush.Hex("bfc1ca");
    protected override void Make()
    {
        var tone = new SkinTone("cf9c7e", "6a382a", "f0c9ab", "b9654f"); Geo head = FighterParts.PunkHead(); var w = new Wardrobe(Body, head, false); Geo cloth = Gear.Mask(w.Head, 1.700f, 1.578f, 0.0075f, Z.Wrap, 0.088f, -0.012f); w.Gloves(); Geo tank = w.Tight(v => Mathf.Min(Wardrobe.TankLine(v, 1.42f, 1.48f), Wardrobe.UnderVest(v)), 0.0045f, Z.Tank); w.Vest(0, 0.011f, tank);
        w.Legs = FighterParts.SlimLegs(); w.Wear(FighterParts.Boots()).Wear(Gear.Sash(Body, w.Outside, 1.045f, 0.052f, 0, tilt: 4, tails: false)).Wear(cloth); w.Wear(Gear.BeltChain(w.Legs, 1, 1.010f, 0.13f)); G.Add(w.All).Add(new Hair(w.Head, Body.On("Head"), 9).Mohawk(0.165f).G); Body.Size("Head", 1.08f).Limb("UpperArm", "Forearm", 0.98f);

        Brush.LoadStamp("fist"); Brush.LoadStamp("tribal"); Paints[Z.Head] = P.Skin(tone, 1.0f).Then((in Texel t, ref Pixel p) => { float x = Mathf.Abs(t.O.x), n = Brush.Noise(t.O * 900f), k = Brush.Step(0.060f, 0.030f, x + 0.012f * (n - 0.5f)) * Brush.Step(1.785f, 1.800f, t.O.y + (t.O.z < 0 ? -t.O.z * 1.2f : 0)); p.A = Color.Lerp(p.A, Color.Lerp(Brush.Hex("23340f"), Brush.Hex("3d5a18"), n), k * 0.75f); p.Skin *= 1 - k; }); Paints[Z.Ear] = P.Skin(tone); Paints[Z.Eye] = (in Texel t, ref Pixel p) => { p.A = t.C; p.Gloss = 0.8f; }; Paints[Z.Skin] = P.Skin(tone).Then(P.ArmInk("tribal", -1)); Paints[Z.Hair] = Hair.Colour(Brush.Hex("1d4a08"), Brush.Hex("55a80f"), Brush.Hex("d8ff8a"), Brush.Hex("c8ff2e"), 0.8f, 0.45f);
        Paints[Z.Wrap] = Jaw; Paints[Z.Cuff] = P.Cloth(Ink); Paints[Z.Tank] = P.Cloth(Brush.Hex("c4c2c4"), 0.55f, 0.12f, 0.5f).Then((in Texel t, ref Pixel p) => { if (t.O.z > 0) p.A = Color.Lerp(p.A, Ink, Brush.Stamp("fist", (t.O.x + 0.085f) / 0.17f, (t.O.y - 1.185f) / 0.17f).a * 0.9f); }); Paints[Z.Rim] = P.Cloth(Brush.Hex("8a888a")); Paints[Z.Vest] = Vest; Paints[Z.Sash] = (in Texel t, ref Pixel p) => { P.Leather(Ink)(in t, ref p); float k = Brush.Step(0.30f, 0.22f, new Vector2(Mathf.Repeat(t.Q.x * 46, 1) - 0.5f, (t.Q.y - 0.5f) * 1.7f).magnitude); p.A = Color.Lerp(p.A, Steel, k); p.Metal = k; };
        Paints[Z.Glove] = P.Glove(tone, Ink).Then((in Texel t, ref Pixel p) => { if (p.Skin > 0.5f) return; float a = P.AlongForearm(t.O), r = P.AroundForearm(t.O), k = Brush.Step(0.0052f, 0.0040f, new Vector2(Mathf.Repeat(r * 0.26f, 0.018f) - 0.009f, Mathf.Repeat(a, 0.018f) - 0.009f).magnitude) * Brush.Between(a, 0.10f, 0.19f, 0.002f); p.A = Color.Lerp(p.A, Steel, k); p.Metal = k; });
        Paints[Z.Trousers] = Tartan; Paints[Z.Boot] = P.Leather(Ink, 1, 0.62f); Paints[Z.Sole] = P.Cloth(Brush.Hex("101014")); Paints[Z.Strap] = P.Leather(Red); Paints[Z.StrapMetal] = P.Metal(Steel);
    }
    private static void Jaw(in Texel t, ref Pixel p)
    {
        float x = Mathf.Abs(t.Q.x), y = t.Q.y, f = Brush.Folds(t.O, new Vector3(40, 40, 20), 3); p.A = Brush.Times(Brush.Hex("1d1c22"), 0.7f + 0.6f * f); float teeth = 0; for (int i = 0; i < 6; i++) { float c = 0.0045f + i * 0.0088f, h = 0.0100f - i * 0.0008f; teeth = Mathf.Max(teeth, Brush.Step(1.12f, 0.92f, Mathf.Max(Mathf.Abs(x - c) / 0.0036f, Mathf.Abs(Mathf.Abs(y - 1.6560f - i * 0.0011f) - h * 0.62f) / (h * 0.5f)))); }
        float bone = P.Stroke(new Vector2(x, y), new[] { new Vector3(0.0f, 1.6830f, 0.0030f), new Vector3(0.030f, 1.6860f, 0.0030f), new Vector3(0.058f, 1.6920f, 0.0022f) }) + P.Stroke(new Vector2(x, y), new[] { new Vector3(0.0f, 1.6280f, 0.0040f), new Vector3(0.024f, 1.6330f, 0.0036f), new Vector3(0.050f, 1.6520f, 0.0026f) }); p.A = Color.Lerp(p.A, Brush.Hex("e6e2d6"), Mathf.Clamp01(teeth + bone)); p.Gloss = 0.14f; p.Height = f * 0.0012f; p.Bump = 0;
    }
    private static void Vest(in Texel t, ref Pixel p)
    {
        float trim = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f), w = Brush.Fbm(t.O * 260f, 2); Color c = Brush.Times(Brush.Cloth(in t, Red, 1.0f, 0.30f), 0.92f + 0.16f * w); c = Color.Lerp(c, Brush.Times(Ink, 0.7f + 0.5f * s), trim); float a = t.O.z < 0 ? Brush.Stamp("fist", 0.5f - t.O.x / 0.20f, (t.O.y - 1.185f) / 0.20f).a : 0; p.A = Color.Lerp(c, Acid, a * 0.95f); p.Glow = a * 0.35f; p.Gloss = 0.60f * (0.75f + 0.5f * w); p.Bump = 1.1f; p.Height = w * 0.0003f;
    }
    private static void Tartan(in Texel t, ref Pixel p)
    {
        float a = Mathf.Atan2(t.O.z - 0.03f, Mathf.Abs(t.O.x) - 0.11f) * 0.085f, y = t.O.y, f = Brush.Step(0.25f, 0.95f, Brush.Folds(t.O, new Vector3(20, 11, 20), 6)); float gx = Mathf.Repeat(a, 0.056f), gy = Mathf.Repeat(y, 0.056f); Color c = Brush.Times(Red, 0.62f); c = Color.Lerp(c, Ink, 0.62f * Brush.Between(gx, 0.012f, 0.036f, 0.002f)); c = Color.Lerp(c, Ink, 0.62f * Brush.Between(gy, 0.012f, 0.036f, 0.002f)); c = Color.Lerp(c, Brush.Hex("d8c23c"), 0.75f * Mathf.Max(Brush.Line(gx - 0.048f, 0.0012f, 0.001f), Brush.Line(gy - 0.048f, 0.0012f, 0.001f))); p.A = Brush.Times(c, 0.55f + 0.75f * f); p.Gloss = 0.16f; p.Bump = 0; p.Height = f * 0.0022f;
    }
}
