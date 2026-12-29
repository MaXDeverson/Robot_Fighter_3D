using System;
using UnityEngine;

/// <summary>Changes the shape of the head of the bearded man so that every fighter gets a face of his own.</summary>
public static class Faces
{
    /// <summary>Takes the shape of moustache and beard away and switches to the clean picture.</summary>
    public static Geo Shave(Geo head)
    {
        FighterParts.Load();
        for (int i = 0; i < head.V.Count; i++) { Geo.Vert v = head.V[i]; if (v.Src == 0 && !IsEye(v)) { v.Src = 3; head.V[i] = v; } }
        GeoTools.Relax(head, v =>
        {
            if (IsEye(v) || v.P.z < 0.02f) return 0; float x = Mathf.Abs(v.P.x), y = v.P.y;
            float lips = GeoTools.Step(1.25f, 0.95f, new Vector2(x / 0.026f, (y - 1.6635f) / 0.0085f).magnitude) * GeoTools.Step(0.085f, 0.10f, v.P.z);
            // moustache, corners of the mouth, jaw
            float m = Mathf.Max(GeoTools.Step(1.2f, 0.7f, new Vector2(x / 0.034f, (y - 1.6745f) / 0.0075f).magnitude), GeoTools.Step(1.1f, 0.6f, new Vector2((x - 0.038f) / 0.016f, (y - 1.655f) / 0.020f).magnitude));
            float jaw = GeoTools.Step(1.665f, 1.650f, y) * GeoTools.Step(1.595f, 1.605f, y) * 0.55f; return Mathf.Clamp01(Mathf.Max(m, jaw)) * (1 - lips);
        }, 6);
        // folds of the beard keep normals of their own: the shaved jaw is one smooth surface
        Vector3[] n = head.SmoothNormals(); for (int i = 0; i < head.V.Count; i++) { Geo.Vert v = head.V[i]; if (IsEye(v) || v.P.z < 0.01f || n[i] == Vector3.zero) continue; v.N = Vector3.Slerp(v.N, n[i], GeoTools.Step(1.660f, 1.648f, v.P.y)).normalized; head.V[i] = v; }
        return head;
    }
    private static bool IsEye(Geo.Vert v) => v.Uv.x > 940 / 1024f && v.Uv.y < 1 - 935 / 1024f;

    /// <summary>Softer features: full cheeks, small ears that lie close.</summary>
    public static Geo Soften(Geo head)
    {
        Vector3[] n = head.SmoothNormals(); for (int i = 0; i < head.V.Count; i++)
        {
            Geo.Vert v = head.V[i]; float x = Mathf.Abs(v.P.x), y = v.P.y, z = v.P.z; float cheek = GeoTools.Step(1.25f, 0.2f, new Vector3((x - 0.052f) / 0.026f, (y - 1.672f) / 0.026f, (z - 0.062f) / 0.045f).magnitude); v.P += n[i] * (0.0062f * cheek);
            if (x > 0.074f && y > 1.66f && y < 1.77f && z > -0.045f && z < 0.045f) { float s = Mathf.Sign(v.P.x); v.P = new Vector3(s * (0.074f + (x - 0.074f) * 0.62f), 1.715f + (y - 1.715f) * 0.80f, 0.004f + (z - 0.004f) * 0.84f); } head.V[i] = v;
        }
        head.TurnNormals(n); return head;
    }

    /// <summary>jaw / chin / nose / brow: 1 = unchanged. cheek: metres outwards.</summary>
    public static Geo Shape(Geo head, float jaw = 1, float chinDown = 0, float nose = 1, float noseLength = 1, float cheek = 0, float eyes = 1, float mouth = 1, float brow = 0, float neck = 1, float lower = 1, float chin = 1)
    {
        return head.Bend(v =>
        {
            Vector3 p = v.P; float y = p.y, z = p.z, front = GeoTools.Step(0.02f, 0.07f, z);
            // jaw: from the ears down to the chin
            float j = GeoTools.Step(1.70f, 1.635f, y) * GeoTools.Step(-0.045f, 0.02f, z); p.x *= Mathf.Lerp(1, jaw, j); p.y -= chinDown * GeoTools.Step(1.655f, 1.612f, y) * GeoTools.Step(0.03f, 0.07f, z);
            if (chin != 1) p.x *= Mathf.Lerp(1, chin, GeoTools.Step(1.650f, 1.610f, y) * GeoTools.Step(0.02f, 0.06f, z));
            // nose
            float n = GeoTools.Step(0.026f, 0.010f, Mathf.Abs(p.x)) * GeoTools.Step(1.683f, 1.690f, y) * GeoTools.Step(1.752f, 1.735f, y) * GeoTools.Step(0.105f, 0.120f, z); p.x *= Mathf.Lerp(1, nose, n); p.z = Mathf.Lerp(p.z, 0.108f + (p.z - 0.108f) * noseLength, n);
            float c = GeoTools.Step(1.3f, 0.2f, new Vector2((Mathf.Abs(p.x) - 0.055f) / 0.025f, (y - 1.700f) / 0.022f).magnitude) * front; p.x += Mathf.Sign(p.x) * cheek * c;
            // eyes: opening of the lids together with the ball
            float ex = Mathf.Sign(v.P.x) * 0.0305f, e = GeoTools.Step(1.5f, 0.6f, new Vector2((v.P.x - ex) / 0.022f, (y - 1.731f) / 0.014f).magnitude) * front; p.x = Mathf.Lerp(p.x, ex + (p.x - ex) * eyes, e); p.y = Mathf.Lerp(p.y, 1.731f + (p.y - 1.731f) * (1 + (eyes - 1) * 1.35f), e);
            float m = GeoTools.Step(1.3f, 0.7f, new Vector2(p.x / 0.032f, (y - 1.664f) / 0.014f).magnitude) * front; p.x *= Mathf.Lerp(1, mouth, m);
            float b = GeoTools.Step(1.3f, 0.3f, new Vector2((Mathf.Abs(p.x) - 0.022f) / 0.036f, (y - 1.752f) / 0.016f).magnitude) * front; p.z += brow * b;
            if (lower != 1) p.y += (1.690f - y) * (1 - lower) * GeoTools.Step(1.690f, 1.680f, y) * GeoTools.Step(1.575f, 1.606f, y);
            float k = GeoTools.Step(1.625f, 1.60f, y) * (1 - front * 0.5f); if (neck != 1) { p.x *= Mathf.Lerp(1, neck, k); p.z = Mathf.Lerp(p.z, p.z * neck, k); }
            return p;
        });
    }
}
