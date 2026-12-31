using System.Collections.Generic;
using UnityEngine;

/// <summary>Kai Shin: the hero. Bare chest, steel gauntlets, blue sash. Only his body comes from here; the head in Kai.fbx is made by hand and wears no headband any more.</summary>
public sealed class Kai : Fighter
{
    public static readonly Color Blue = Brush.Hex("1b3fd8"), Navy = Brush.Hex("212a5c"), White = Brush.Hex("d9dcea"), Neon = Brush.Hex("3aa0ff"), Steel = Brush.Hex("a9b4cc"), Iron = Brush.Hex("3a4052");
    /// <summary>Hair: 0 = combed back, 1..5 = the cuts after the key art (Mane.Cut). The game has 5, the big locks.</summary>
    public int Cut = 5;
    /// <summary>Only the body: the head in Kai.fbx was made by hand, the one from here just gives its shade.</summary>
    public bool Headless;

    protected override void Make()
    {
        var tone = new SkinTone("cf9a75", "68382a", "f4cfac", "b9684f") { Gloss = 0.44f };
        Geo torso = FighterParts.BareTorso(), head = Faces.Shape(Faces.Shave(FighterParts.HeroHead()), jaw: 0.90f, chinDown: -0.004f, nose: 0.90f, noseLength: 0.90f, eyes: 1.14f, mouth: 0.92f, brow: -0.002f);
        GeoTools.Join(ref head, ref torso, FighterParts.NeckPoint, FighterParts.NeckUp);
        torso = torso.Take(t => torso.Zone[t] != Z.Glove && torso.Zone[t] != Z.Bracer);
        // the paint of the belt that the source wears: plain skin there; its folded hem would turn the light away from the belly, so the normals become those of a round waist
        for (int i = 0; i < torso.V.Count; i++)
        {
            Geo.Vert v = torso.V[i]; if (Mathf.Abs(v.P.x) > 0.30f) continue; v.Seam = Mathf.Max(v.Seam, GeoTools.Step(1.165f, 1.135f, v.P.y));
            v.N = Vector3.Slerp(v.N, new Vector3(v.P.x / 0.026f, 0, (v.P.z - 0.005f) / 0.013f).normalized, GeoTools.Step(1.175f, 1.125f, v.P.y)); torso.V[i] = v;
        }
        // the wide cuff of the glove lies under the steel: cut off
        Geo gloves = GeoTools.Symmetric(FighterParts.Take(FighterRig.P1, Z.Glove)).Clip(v => global::Paints.AlongForearm(v.P) - 0.200f), steel = Gauntlet.Make(Body, torso, gloves);
        torso = GeoTools.DropSlivers(torso.Clip(v => 0.022f - Gauntlet.Under(v.P))); GeoTools.Sink(gloves, steel, 0.0022f, 0.02f);
        Geo legs = FighterParts.CargoLegs().Clip(v => 1.088f - v.P.y), waist = legs.Copy().Add(torso);
        Geo sash = Gear.Sash(Body, waist, 1.068f, 0.074f, -128, 0.44f); GeoTools.Sink(legs, sash, 0.004f, 0.03f, v => v.P.y > 0.98f);
        Girdle(torso, v => Mathf.Abs(v.P.x) > 0.30f ? 0 : GeoTools.Step(1.185f, 1.130f, v.P.y)); Girdle(legs, v => GeoTools.Step(0.910f, 1.010f, v.P.y)); int own = FighterSkeleton.Common.Names.Count; Girdle(sash, v => Mathf.Max(Mathf.Max(v.W.B0, v.W.B1), Mathf.Max(v.W.B2, v.W.B3)) >= own ? 0 : 1);

        Geo cap = global::Hair.Cap(head, global::Hair.Hairline, 0.0050f), hair = Cut == 0 ? cap.Copy().Add(new Hair(head, Body.On("Head"), 5).Swept().G) : Mane.Cut(Cut, head, cap, Body.On("Head"));
        Geo band = Cut == 0 ? Gear.Headband(Body, head.Copy().Add(cap), 1.777f, -9, 0.034f, 1.752f) : Gear.Headband(Body, head.Copy().Add(cap), 1.775f, -2, 0.036f, 1.768f); // in the key art the band lies level, close above the brows
        G.Add(torso).Add(sash).Add(gloves).Add(steel).Add(legs); Geo top = head.Copy().Add(hair).Add(band); if (Headless) Around = top; else G.Add(top);
        Body.Size("Head", 1.10f).Limb("UpperArm", "Forearm", 0.95f);

        var face = new FaceLook
        {
            Tone = tone, Hair = Brush.Hex("17131c"), Iris = Brush.Hex("6b4220"), Lips = Brush.Hex("b9705a"), LipPower = 0.25f, Liner = 0.40f, Lash = 0.8f, Sideburn = 1.722f, Extra = Scar,
            BrowLine = new[] { new Vector3(0.0125f, 1.7455f, 0.0030f), new Vector3(0.026f, 1.7500f, 0.0044f), new Vector3(0.043f, 1.7565f, 0.0036f), new Vector3(0.056f, 1.7545f, 0.0010f) },
        };
        Paints[Z.Head] = global::Paints.Face(face); Paints[Z.Eye] = global::Paints.Eye(face); Paints[Z.Skin] = global::Paints.Skin(tone).Then((in Texel t, ref Pixel p) => { if (Mathf.Abs(t.O.x) < 0.30f) p.Occlusion = Brush.Step(1.120f, 1.170f, t.O.y); }); // the hem below the sash lies in two layers and would be black
        Paints[Z.Hair] = global::Hair.Colour(Brush.Hex("0b0910"), Brush.Hex("231c2b"), Brush.Hex("7a6f9e"), null, 0.8f); Paints[Z.HairCap] = global::Hair.Combed(new Vector3(0, 1.82f, -0.041f), Brush.Hex("0b0910"), Brush.Hex("231c2b"), Brush.Hex("7a6f9e"), 0.35f);
        Canvas.Open = v => { Vector3 d = new Vector3(Mathf.Abs(v.O.x) - 0.078f, v.O.y - 1.692f, v.O.z - 0.036f); return GeoTools.Step(0.030f, 0.046f, d.magnitude); }; // no neon in the hollow before the ear
        if (Cut > 0 && !Headless) Mane.Dye(this);
        Paints[Z.Headband] = global::Paints.Woven(Blue, new Vector3(24, 90, 24), 0.0012f, 0.30f); Paints[Z.Ribbon] = global::Paints.Woven(Blue, new Vector3(60, 60, 9), 0.0010f, 0.30f, 5, 0.6f);
        Paints[Z.Sash] = global::Paints.Woven(Blue, new Vector3(9, 70, 9), 0.0022f, 0.26f, 8, 0.75f);
        Paints[Z.Trousers] = Trousers; Paints[Z.Sock] = global::Paints.Cloth(White, 0.7f); Paints[Z.Shoe] = Shoe; Paints[Z.Sole] = global::Paints.Cloth(Brush.Hex("b9bfd2"), 0.6f, 0.25f);
        Paints[Z.Glove] = Gauntlet.Under(Iron); Paints[Z.Plate] = Gauntlet.Steel(Steel, Blue, Neon);
        // both hands share their steel; it is small, so it gets more points per metre
        System.Func<int, bool> shared = Canvas.Shared; System.Func<int, bool, float> density = Canvas.Density; Canvas.Shared = z => z == Z.Plate || shared(z); Canvas.Density = (z, own) => z == Z.Plate ? 1700 : density(z, own);
    }

    /// <summary>Belly, sash and trousers bend in the same way around the hips, so that none of them comes through the others when he crouches.</summary>
    private void Girdle(Geo g, System.Func<Geo.Vert, float> much)
    {
        int hips = Body.Bone("Pelvis"), low = Body.Bone("Spine"), mid = Body.Bone("Spine1");
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; float k = much(v); if (k <= 0) continue; float a = GeoTools.Step(1.05f, 1.15f, v.P.y), b = GeoTools.Step(1.10f, 1.19f, v.P.y); var w = new Geo.Weights(); w.Add(hips, 1 - a); w.Add(low, a * (1 - 0.6f * b)); w.Add(mid, a * 0.6f * b); w.Normalize(); v.W = Geo.Weights.Lerp(v.W, w, k); g.V[i] = v;
        }
    }

    private static void Scar(in Texel t, ref Pixel p)
    {
        // on the left cheek
        Vector2 a = new Vector2(-0.044f, 1.7125f), b = new Vector2(-0.060f, 1.7035f), q = new Vector2(t.O.x, t.O.y), d = b - a; if (t.O.z < 0.03f) return; float k = Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude), w = (q - a - d * k).magnitude;
        float s = 1 - Brush.Step(0.0006f, 0.0017f, w); p.A = Color.Lerp(p.A, Brush.Hex("8c3a30"), s * 0.75f); p.Height -= s * 0.0004f;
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
}
