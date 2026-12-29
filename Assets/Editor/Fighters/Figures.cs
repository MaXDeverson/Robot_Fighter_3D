using UnityEngine;

/// <summary>Builds that differ a lot from the common body: functions for Figure.Warp.</summary>
public static class Figures
{
    /// <summary>A heavy man. "broad": width of chest and shoulders, "deep": from chest to back, "belly": more of it in front (metres).</summary>
    public static Vector3 Heavy(Vector3 p, float broad, float deep, float belly = 0)
    {
        float y = p.y, x = Mathf.Abs(p.x), s = Mathf.Sign(p.x); if (y > 1.70f) return p; float edge = y < 1.12f ? 0.35f : 0.20f, a = y < 0.86f ? 0 : GeoTools.Step(edge, edge + 0.04f, x);
        float up = GeoTools.Step(0.84f, 1.08f, y), neck = GeoTools.Step(1.54f, 1.60f, y) * GeoTools.Step(0.14f, 0.09f, x), top = GeoTools.Step(1.70f, 1.62f, y); float kx = Mathf.Lerp(Mathf.Lerp(1, broad, up), Mathf.Lerp(1, 1 + (broad - 1) * 0.9f, top * GeoTools.Step(0.06f, 0.02f, p.z)), neck), kz = Mathf.Lerp(Mathf.Lerp(1, deep, up), 1, GeoTools.Step(1.50f, 1.60f, y));
        float z = -0.005f + (p.z + 0.005f) * kz + belly * Mathf.Exp(-Mathf.Pow((y - 1.17f) / 0.10f, 2)) * GeoTools.Step(0.02f, 0.12f, p.z) * GeoTools.Step(0.18f, 0.06f, x);
        return new Vector3(s * Mathf.Lerp(x * kx, x + 0.20f * (broad - 1), a), y, Mathf.Lerp(z, p.z, a));
    }
}

/// <summary>Common base of the women: from the broad common body to a slim, athletic one.</summary>
public abstract class Lady : Fighter
{
    /// <summary>Softer head than that of the men.</summary>
    protected static Geo LadyHead(float jaw = 0.77f, float chin = 0.80f, float eyes = 1.38f, float mouth = 0.84f) =>
        Faces.Shape(Faces.Soften(Faces.Shave(FighterParts.HeroHead())), jaw: jaw, chinDown: -0.001f, nose: 0.68f, noseLength: 0.70f, cheek: 0.001f, eyes: eyes, mouth: mouth, brow: -0.006f, lower: 0.88f, chin: chin);

    /// <summary>The body before it is dressed: softer arms, shoulders and belly.</summary>
    protected Wardrobe Start(Geo head)
    {
        var w = new Wardrobe(Body, head, false); w.Soften(p => { float x = Mathf.Abs(p.x); return Mathf.Max(GeoTools.Step(0.16f, 0.24f, x) * GeoTools.Step(0.60f, 0.52f, x), 0.4f * GeoTools.Step(1.10f, 1.16f, p.y) * GeoTools.Step(1.60f, 1.54f, p.y)); }, 5);
        return w.Soften(p => { float x = Mathf.Abs(p.x); return GeoTools.Step(1.42f, 1.47f, p.y) * GeoTools.Step(1.60f, 1.55f, p.y) * GeoTools.Step(0.05f, 0.08f, x) * GeoTools.Step(0.32f, 0.26f, x); }, 12);
    }

    protected static float Bust(Vector3 o)
    {
        float x = Mathf.Abs(o.x); if (o.z < 0) return 0; float r = new Vector2((x - 0.088f) / 0.090f, (o.y - 1.345f) / (o.y > 1.345f ? 0.105f : 0.070f)).magnitude; return 0.056f * GeoTools.Step(1.10f, 0.0f, r) + 0.016f * GeoTools.Step(0.09f, 0, x) * GeoTools.Step(0.10f, 0, Mathf.Abs(o.y - 1.345f));
    }

    /// <summary>From the broad common body to hers: narrow ribs and shoulders, waist, thin neck, low trapezius.</summary>
    protected static Vector3 Shape(Vector3 p)
    {
        float y = p.y, x = Mathf.Abs(p.x), s = Mathf.Sign(p.x);
        float kx = Figure.Table(y, 0.55f, 0.97f, 0.86f, 1.0f, 0.95f, 0.955f, 1.03f, 0.83f, 1.10f, 0.68f, 1.17f, 0.640f, 1.26f, 0.655f, 1.38f, 0.690f, 1.50f, 0.72f), kz = Figure.Table(y, 0.60f, 0.98f, 0.88f, 1.02f, 1.02f, 0.90f, 1.12f, 0.78f, 1.22f, 0.76f, 1.36f, 0.82f, 1.50f, 0.86f);
        if (y > 1.52f)
        {   // the neck gets thinner, the head keeps its size
            float d = Vector3.Dot(p - FighterParts.NeckPoint, FighterParts.NeckUp), jaw = GeoTools.Step(0.030f, 0.055f, p.z) * GeoTools.Step(-0.008f, 0.004f, d), n = GeoTools.Step(0.060f, 0.015f, d) * (1 - jaw), neck = Mathf.Lerp(1, 0.73f, n); float wide = GeoTools.Step(0.075f, 0.115f, x);
            kx = Mathf.Lerp(neck, Mathf.Lerp(1, 0.72f, GeoTools.Step(1.66f, 1.58f, y)), wide); kz = Mathf.Lerp(Mathf.Lerp(1, 0.78f, n), 0.86f, wide * GeoTools.Step(1.66f, 1.58f, y));
            float t = GeoTools.Step(1.52f, 1.555f, y); kx = Mathf.Lerp(0.72f, kx, t); kz = Mathf.Lerp(0.86f, kz, t);
        }
        float trunk = x * kx, arm = x < 0.28f ? Mathf.LerpUnclamped(0.137f, 0.182f, (x - 0.20f) / 0.08f) : 0.182f + (x - 0.28f), a = y < 1.10f ? 0 : GeoTools.Step(0.175f, 0.215f, x); var r = new Vector3(s * Mathf.Lerp(trunk, arm, a), y, Mathf.Lerp(p.z * kz, p.z, a));
        r.y -= 0.040f * GeoTools.Step(0.055f, 0.130f, x) * GeoTools.Step(1.38f, 1.54f, y); return r;
    }

    /// <summary>Thin arms and legs, small hands and feet.</summary>
    protected void Slim(float thigh = 0.93f, float calf = 0.88f) => Body.Limb("UpperArm", "Forearm", 0.56f).Limb("Forearm", "Hand", 0.62f).Limb("Thigh", "Calf", thigh).Limb("Calf", "Foot", calf).SizeBoth("Hand", 0.80f).SizeBoth("Foot", 0.90f).Size("Head", 1.02f);

    /// <summary>A narrow band around the finished neck.</summary>
    protected Geo Choker(Geo all, float height = 0.017f, float lift = 0.0036f) => Gear.Band(all.Take(t => all.Zone[t] == Z.Skin || all.Zone[t] == Z.Head), new Vector3(0, 1.592f, -0.010f), Quaternion.Euler(17, 0, 0) * Vector3.up, height, lift, Z.Choker, _ => Body.On("Neck"), 30, 0.100f);

    protected static FaceLook LadyLook(SkinTone tone, string hair, string iris, string lips) => new FaceLook
    {
        Tone = tone, Hair = Brush.Hex(hair), Iris = Brush.Hex(iris), Lips = Brush.Hex(lips), LipPower = 0.85f, FullLips = true, Liner = 0.50f, Lash = 1, Scalp = 0, Contrast = 0.38f, Mouth = 0.9f, Relief = 0.30f, Even = 0.80f, Extra = Blush,
        BrowLine = new[] { new Vector3(0.0135f, 1.7475f, 0.0016f), new Vector3(0.028f, 1.7535f, 0.0026f), new Vector3(0.043f, 1.7585f, 0.0019f), new Vector3(0.055f, 1.7540f, 0.0006f) },
    };
    private static void Blush(in Texel t, ref Pixel p)
    {
        float x = Mathf.Abs(t.O.x); if (t.O.z < 0.03f) return; float b = Brush.Step(1.2f, 0.1f, new Vector2((x - 0.046f) / 0.020f, (t.O.y - 1.7000f) / 0.014f).magnitude); p.A = Color.Lerp(p.A, Brush.Hex("e08074"), b * 0.28f);
        float shadow = global::Paints.Stroke(new Vector2(x, t.O.y), new[] { new Vector3(0.018f, 1.7385f, 0.0014f), new Vector3(0.031f, 1.7425f, 0.0032f), new Vector3(0.046f, 1.7405f, 0.0030f) }); p.A = Color.Lerp(p.A, Brush.Hex("8c4038"), shadow * 0.45f);
    }
}
