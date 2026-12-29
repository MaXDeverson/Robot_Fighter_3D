using System.Collections.Generic;
using UnityEngine;

/// <summary>Kai Shin: the hero of the key art. White torn hoodie vest with blue trims, blue headband, black gloves.</summary>
public sealed class Kai : Fighter
{
    public static readonly Color Blue = Brush.Hex("1b3fd8"), Navy = Brush.Hex("212a5c"), White = Brush.Hex("d9dcea"), Neon = Brush.Hex("3aa0ff");
    /// <summary>Hair: 0 = combed back, 1..5 = the cuts after the key art (Mane.Cut). The game has 5, the big locks.</summary>
    public int Cut = 5;

    protected override void Make()
    {
        var tone = new SkinTone("cf9a75", "68382a", "f4cfac", "b9684f") { Gloss = 0.44f };
        Geo torso = FighterParts.BareTorso(), head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.90f, chinDown: -0.004f, nose: 0.90f, noseLength: 0.90f, eyes: 1.14f, mouth: 0.92f, brow: -0.002f);
        GeoTools.Join(ref head, ref torso, FighterParts.NeckPoint, FighterParts.NeckUp);
        torso = torso.Take(t => torso.Zone[t] != Z.Glove && torso.Zone[t] != Z.Bracer);
        Geo gloves = FighterParts.Take(FighterRig.P1, Z.Glove); GeoTools.Dress(gloves, torso, 0.004f); GeoTools.Sink(torso, gloves, 0.004f, 0.03f, v => Mathf.Abs(v.P.x) > 0.45f);
        Geo legs = FighterParts.CargoLegs().Clip(v => 1.088f - v.P.y);
        Geo vest = FighterParts.Take(FighterRig.En, Z.Vest); GeoTools.Dress(vest, torso, 0.010f); GeoTools.Sink(torso, vest, 0.007f, 0.035f, v => Mathf.Abs(v.P.x) < 0.30f);
        var under = torso.Copy().Add(vest); Geo waist = legs.Copy().Add(torso);
        torso = GeoTools.Tuck(torso, vest, 0.09f, 0.006f, 0.03f, v => Mathf.Abs(v.P.x) < 0.30f && v.P.y < 1.60f);
        Geo rags = Gear.Rags(vest, v => Mathf.Abs(v.P.x) > 0.17f && v.P.y > 1.22f, 0.034f, Z.Tatter, 3, v => new Vector3(Mathf.Sign(v.P.x), -0.35f, 0), 0.019f);
        Geo hood = Gear.HoodDown(under), sash = Gear.Sash(Body, waist, 1.068f, 0.074f, -128, 0.44f), cords = Gear.Cords(under, 0.098f, 1.485f, 0.17f); GeoTools.Sink(legs, sash, 0.004f, 0.03f, v => v.P.y > 0.98f);

        Geo cap = global::Hair.Cap(head, global::Hair.Hairline, 0.0050f), hair = Cut == 0 ? cap.Copy().Add(new Hair(head, Body.On("Head"), 5).Swept().G) : Mane.Cut(Cut, head, cap, Body.On("Head"));
        Geo band = Cut == 0 ? Gear.Headband(Body, head.Copy().Add(cap), 1.777f, -9, 0.034f, 1.752f) : Gear.Headband(Body, head.Copy().Add(cap), 1.775f, -2, 0.036f, 1.768f); // in the key art the band lies level, close above the brows
        G.Add(torso).Add(head).Add(vest).Add(rags).Add(hood).Add(cords).Add(sash).Add(gloves).Add(legs).Add(hair).Add(band);
        Body.Size("Head", 1.10f).Limb("UpperArm", "Forearm", 0.95f);

        var face = new FaceLook
        {
            Tone = tone, Hair = Brush.Hex("17131c"), Iris = Brush.Hex("6b4220"), Lips = Brush.Hex("b9705a"), LipPower = 0.25f, Liner = 0.40f, Lash = 0.8f, Sideburn = 1.722f, Extra = Scar,
            BrowLine = new[] { new Vector3(0.0125f, 1.7455f, 0.0030f), new Vector3(0.026f, 1.7500f, 0.0044f), new Vector3(0.043f, 1.7565f, 0.0036f), new Vector3(0.056f, 1.7545f, 0.0010f) },
        };
        Paints[Z.Head] = global::Paints.Face(face); Paints[Z.Eye] = global::Paints.Eye(face); Paints[Z.Skin] = Paints[Z.Bracer] = global::Paints.Skin(tone);
        Paints[Z.Hair] = global::Hair.Colour(Brush.Hex("0b0910"), Brush.Hex("231c2b"), Brush.Hex("7a6f9e"), null, 0.8f); Paints[Z.HairCap] = global::Hair.Combed(new Vector3(0, 1.82f, -0.041f), Brush.Hex("0b0910"), Brush.Hex("231c2b"), Brush.Hex("7a6f9e"), 0.35f);
        Canvas.Open = v => { Vector3 d = new Vector3(Mathf.Abs(v.O.x) - 0.078f, v.O.y - 1.692f, v.O.z - 0.036f); return GeoTools.Step(0.030f, 0.046f, d.magnitude); }; // no neon in the hollow before the ear
        if (Cut > 0) Mane.Dye(this);
        Brush.LoadStamp("shin"); Paints[Z.Vest] = Vest; Paints[Z.Tatter] = (in Texel t, ref Pixel p) => { p.A = Brush.Times(White, 0.72f + 0.26f * t.Q.x); p.Gloss = 0.12f; };
        Paints[Z.Hood] = global::Paints.Woven(White, new Vector3(13, 26, 13), 0.0030f, 0.14f, 2, 0.42f).Then((in Texel t, ref Pixel p) => { float lining = Brush.Step(0.20f, 0.17f, t.Q.y); p.A = Color.Lerp(p.A, Brush.Times(Blue, 0.8f), lining); }); Paints[Z.Trim] = global::Paints.Cloth(Blue, 1, 0.3f);
        Paints[Z.Headband] = global::Paints.Woven(Blue, new Vector3(24, 90, 24), 0.0012f, 0.30f); Paints[Z.Ribbon] = global::Paints.Woven(Blue, new Vector3(60, 60, 9), 0.0010f, 0.30f, 5, 0.6f);
        Paints[Z.Sash] = global::Paints.Woven(Blue, new Vector3(9, 70, 9), 0.0022f, 0.26f, 8, 0.75f);
        Paints[Z.Trousers] = Trousers; Paints[Z.Sock] = global::Paints.Cloth(White, 0.7f); Paints[Z.Shoe] = Shoe; Paints[Z.Sole] = global::Paints.Cloth(Brush.Hex("b9bfd2"), 0.6f, 0.25f);
        Paints[Z.Glove] = global::Paints.Glove(tone, Brush.Hex("1a1a24")).Then(Strap);
    }

    private static void Scar(in Texel t, ref Pixel p)
    {
        // on the left cheek
        Vector2 a = new Vector2(-0.044f, 1.7125f), b = new Vector2(-0.060f, 1.7035f), q = new Vector2(t.O.x, t.O.y), d = b - a; if (t.O.z < 0.03f) return; float k = Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude), w = (q - a - d * k).magnitude;
        float s = 1 - Brush.Step(0.0006f, 0.0017f, w); p.A = Color.Lerp(p.A, Brush.Hex("8c3a30"), s * 0.75f); p.Height -= s * 0.0004f;
    }

    private static void Vest(in Texel t, ref Pixel p)
    {
        float yellow = Brush.Step(0.60f, 0.68f, (t.C.g + 0.01f) / (t.C.r + 0.01f)) * Brush.Step(0.34f, 0.48f, Brush.Lum(t.C)), dark = Brush.Step(0.30f, 0.18f, Brush.Lum(t.C));
        Color c = Brush.Cloth(in t, White, 0.72f, 0.7f); float s = Mathf.Clamp(t.Shade, 0.4f, 1.9f);
        c = Color.Lerp(c, Brush.Times(Blue, 0.55f + 0.42f * s), yellow);
        if (t.O.z > 0.02f)
        {
            // shards of blue on the chest, like slashes
            var q = new Vector2(Mathf.Abs(t.O.x), t.O.y); float m = global::Paints.Poly(q, 0.002f, new Vector2(0.112f, 1.425f), new Vector2(0.176f, 1.300f), new Vector2(0.150f, 1.330f), new Vector2(0.096f, 1.372f)) + global::Paints.Poly(q, 0.002f, new Vector2(0.104f, 1.345f), new Vector2(0.150f, 1.235f), new Vector2(0.128f, 1.262f), new Vector2(0.092f, 1.296f));
            c = Color.Lerp(c, Brush.Times(Blue, 0.62f + 0.40f * s), Mathf.Clamp01(m) * (1 - dark));
        }
        else
        {
            float a = Brush.Stamp("shin", 0.5f - t.O.x / 0.170f, (t.O.y - 1.185f) / 0.170f).a; c = Color.Lerp(c, Brush.Times(Blue, 0.50f + 0.50f * s), a);
        }
        p.A = Color.Lerp(c, Brush.Times(c, 0.75f), dark * 0.3f); p.Gloss = 0.16f; p.Bump = 1.1f; float w = Brush.Noise(t.O * 420f) - 0.5f; p.Height = w * 0.0002f;
    }

    private static void Trousers(in Texel t, ref Pixel p)
    {
        float yellow = t.C.r > t.C.b * 1.6f && Brush.Lum(t.C) > 0.3f ? 1 : 0; Color c = Brush.Cloth(in t, Navy, 1.15f, 0.35f); if (yellow > 0) c = Navy;
        float d = global::Paints.SideSeam(t.O), s = Mathf.Clamp(t.Shade, 0.30f, 1.6f), stripe = Brush.Line(d, 0.021f, 0.002f), edge = Brush.Line(Mathf.Abs(d) - 0.027f, 0.0022f, 0.0015f);
        if (t.O.y > 0.245f) { c = Color.Lerp(c, Brush.Times(White, 0.22f + 0.74f * s), stripe); c = Color.Lerp(c, Brush.Times(Blue, 0.4f + 0.7f * s), edge); }
        p.A = c; p.Gloss = 0.20f; p.Bump = 1.15f; float w = Brush.Noise(t.O * 420f) - 0.5f; p.Height = w * 0.0002f;
    }

    private static void Shoe(in Texel t, ref Pixel p)
    {
        Color.RGBToHSV(t.C, out float h, out float sat, out float v); float bright = Brush.Step(0.22f, 0.40f, v) * Brush.Step(0.25f, 0.45f, sat), sole = Brush.Step(0.047f, 0.040f, t.O.y); float s = Mathf.Clamp(t.Shade, 0.4f, 2.2f);
        Color c = Brush.Times(Blue, 0.45f + 0.45f * s); c = Color.Lerp(c, Brush.Times(White, 0.95f), Mathf.Max(bright, sole)); p.A = c; p.Gloss = 0.42f;
    }

    private static void Strap(in Texel t, ref Pixel p)
    {
        float a = global::Paints.AlongForearm(t.O), cuff = Brush.Between(a, 0.150f, 0.192f, 0.003f), line = Brush.Line(a - 0.202f, 0.0028f, 0.0012f); if (p.Skin > 0.5f) return;
        p.A = Color.Lerp(p.A, Brush.Times(Blue, 0.85f + 0.25f * Mathf.Clamp(t.Shade, 0.5f, 1.6f)), cuff); p.Gloss = Mathf.Lerp(p.Gloss, 0.35f, cuff); p.A = Color.Lerp(p.A, Neon, line); p.Glow = line * 0.8f;
    }
}
