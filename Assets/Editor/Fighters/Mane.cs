using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// The hair of the key art. The locks that the picture shows were drawn over it and laid onto the head (Art); the sides and the back that it does not
/// show go on in the same manner (Rest). A cut is this set with other lengths, heights and widths.
/// </summary>
public sealed class Mane
{
    /// <summary>A place on the way of a lock: direction from the middle of the skull and centimetres above the skin.</summary>
    public struct Spot { public Vector3 D; public float Up; }
    /// <summary>Azimuth (0 = forehead, 90 = the right ear, 180 = back of the head), height angle (90 = crown), centimetres above the skin.</summary>
    public static Spot At(float az, float el, float up) => new Spot { D = Hair.Around(az, el), Up = up };

    /// <summary>One lock: the part of the head it belongs to, width and thickness in centimetres, its way from the root to the tip.</summary>
    private struct Tress { public char Part; public float Wide, Thick; public Spot[] Way; }
    private static Tress T(char part, float wide, float thick, params float[] k) { var r = new Spot[k.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = At(k[i * 3], k[i * 3 + 1], k[i * 3 + 2]); return new Tress { Part = part, Wide = wide, Thick = thick, Way = r }; }

    // f = fringe, t = tuft on the left of the parting, o = arcs over the head to the right, s = tips that stand out on the right, l = left side
    private static readonly Tress[] Art =
    {
        T('f', 2.1f, 0.8f, -20.4f,33.9f,1.8f, -16.2f,32.2f,3.2f, -12,29.6f,3.7f, -7.5f,25.3f,3.0f, -3.5f,20.3f,2.0f, -1,14.5f,1.2f),
        T('f', 2.7f, 0.9f, -22.7f,37.6f,2.1f, -16,35.6f,3.7f, -9.5f,33.5f,4.2f, -3.5f,29.3f,4.2f, 1.8f,24.6f,3.6f, 6.8f,18.8f,2.6f, 10.1f,12.8f,1.8f, 11.9f,6.5f,1.2f),
        T('f', 2.0f, 0.9f, -9.4f,36.3f,3.8f, -3.1f,32.6f,4.4f, 3.4f,29.3f,4.4f, 9.7f,25,4.0f, 16.2f,19.8f,3.1f, 22.3f,15.1f,2.4f, 24.4f,12.1f,1.9f),
        T('f', 1.8f, 0.9f, -3.3f,34.1f,4.3f, 3.5f,30.6f,4.8f, 10.5f,27.2f,4.7f, 17.7f,22.4f,4.5f, 24.3f,16.7f,4.1f, 30.2f,10.4f,3.8f, 33.6f,5.4f,3.7f),
        T('f', 0.9f, 0.6f, 3.2f,29.4f,3.7f, 7.5f,26.3f,3.6f, 11.7f,23.2f,3.1f, 16.1f,20.2f,2.6f, 19.3f,18.7f,2.2f),
        T('f', 0.9f, 0.6f, 10.3f,26.2f,4.5f, 16.7f,21.1f,3.9f, 22.9f,15.8f,3.4f, 26.6f,10.3f,2.9f, 30,4.4f,2.6f),
        T('o', 2.3f, 0.9f, -25.4f,43.5f,2.3f, -16.3f,40.1f,4.6f, -9,38.8f,5.2f, -1.9f,37,5.4f, 5.1f,34.5f,5.5f, 11.5f,32.7f,5.7f, 19.3f,31.4f,6.0f, 31.5f,29.8f,6.2f),
        T('o', 2.3f, 0.9f, -28.4f,48.9f,2.4f, -18,46.2f,4.7f, -9.5f,45.7f,5.4f, -1.3f,44.3f,5.5f, 5.9f,41,5.8f, 13.8f,37.9f,5.9f, 24.9f,37.3f,6.1f, 35.8f,38.7f,7.0f, 39.7f,40.2f,8.9f),
        T('o', 1.9f, 0.9f, -29.5f,52.9f,3.4f, -20.1f,54.2f,5.0f, -9.3f,53.6f,5.3f, 0.4f,50.7f,5.7f, 8.5f,47.8f,5.9f, 17.7f,47.3f,6.0f, 31.2f,49.5f,6.4f, 39,50.6f,7.8f),
        T('o', 2.2f, 0.9f, -32.8f,51.3f,2.6f, -26.2f,52.0f,4.8f, -20.3f,53.9f,5.4f, -9.8f,59.9f,5.7f, 8,64.5f,5.9f, 27.9f,64.7f,6.2f, 38.3f,60,6.9f),
        T('o', 2.0f, 0.9f, -38.7f,53.4f,2.6f, -34.7f,54.1f,4.8f, -30.6f,57.6f,5.5f, -22.8f,65.4f,5.9f, -5.5f,73.3f,6.1f, 25,76.5f,6.7f),
        T('o', 1.8f, 0.9f, -42,53.6f,2.8f, -42.1f,56.7f,4.9f, -45.7f,60,5.6f, -52.4f,66.6f,5.9f, -66.9f,73.3f,6.8f),
        T('s', 1.2f, 0.7f, 0,57.5f,5.7f, 10.6f,55.5f,5.8f, 21,53.9f,5.9f, 33.4f,51.5f,6.4f),
        T('s', 1.1f, 0.7f, 5.6f,44.6f,5.8f, 13,43.3f,6.0f, 21.7f,43.8f,6.1f, 30.6f,43.1f,6.3f, 36.5f,39.9f,7.0f),
        T('s', 1.7f, 0.8f, 8.3f,33,5.3f, 14,32.3f,5.5f, 21.8f,32.3f,5.9f, 30.7f,31.8f,6.4f, 37.1f,30,7.4f, 41.8f,28.3f,8.8f),
        T('s', 1.5f, 0.8f, 12.8f,29.5f,4.9f, 18.9f,28.4f,5.3f, 25.7f,26.5f,5.6f, 32.7f,23.7f,6.1f, 36.8f,20.7f,6.8f, 38.6f,17.4f,7.6f),
        T('s', 1.2f, 0.7f, 14.4f,27.2f,4.7f, 20.6f,24.5f,4.9f, 26.9f,20.9f,5.1f, 31.8f,16.2f,5.5f, 34.4f,11.7f,6.1f),
        T('s', 0.9f, 0.6f, 17.7f,25.1f,4.4f, 23.4f,21.5f,4.4f, 28.9f,17.5f,4.4f, 32.9f,12.5f,4.6f),
        T('t', 1.7f, 0.8f, -23.4f,36.4f,2.1f, -26,32.3f,3.3f, -27.4f,27.9f,3.4f, -27.1f,23.6f,2.8f, -24.8f,19.4f,2.0f, -21,14.6f,1.4f),
        T('t', 2.0f, 0.9f, -27,40.9f,2.3f, -31,37.5f,3.8f, -34.2f,33.2f,4.3f, -35.8f,28.4f,3.8f, -36.1f,23.2f,3.0f, -36.3f,16.7f,1.9f),
        T('t', 1.2f, 0.7f, -32.4f,37.6f,4.1f, -36.3f,33.5f,4.6f, -38.4f,28.8f,4.2f, -39.9f,24.1f,3.3f, -41.2f,19.3f,2.5f),
        T('l', 1.7f, 0.9f, -33,45.9f,2.5f, -36.7f,41.6f,4.6f, -42.4f,38.7f,5.0f, -48.1f,34.5f,4.9f, -53.8f,30,4.3f, -60.9f,23.9f,3.7f, -67,19.6f,3.2f),
        T('l', 1.4f, 0.8f, -34.2f,38.8f,4.0f, -39.2f,34.9f,4.7f, -44.5f,30.7f,4.4f, -50.5f,26.2f,3.8f, -57.4f,21.4f,2.9f),
        T('l', 1.8f, 0.9f, -38.4f,50,2.8f, -41.2f,46,5.0f, -48.2f,42.8f,5.6f, -55.3f,39.4f,5.8f, -62.2f,36.7f,6.1f, -69.3f,35.5f,7.1f),
        T('l', 1.3f, 0.8f, -38.4f,49.4f,4.5f, -44.8f,47,5.6f, -53.7f,45.1f,5.9f, -60.7f,44.3f,6.4f, -67,43.7f,7.4f),
        T('l', 1.6f, 0.8f, -44.7f,40.4f,5.2f, -51.5f,36.6f,5.6f, -58.1f,33.6f,5.7f, -64.4f,29.8f,5.9f, -70.4f,25.1f,6.4f),
        T('l', 1.4f, 0.8f, -46.9f,36.8f,5.1f, -52.9f,33.3f,5.2f, -59.1f,29.7f,5.1f, -65.8f,24.9f,5.0f, -71.5f,19.3f,5.3f),
        T('l', 1.3f, 0.7f, -50,32.9f,4.6f, -55.3f,28.2f,4.6f, -62.1f,23.7f,4.3f, -68.6f,19.5f,4.0f, -74,14.7f,4.1f),
        T('l', 1.1f, 0.6f, -45.8f,34,4.6f, -52,29.2f,4.2f, -58.9f,24.3f,3.9f, -66.3f,19.2f,3.4f), T('l', 2.0f, 0.8f, -50,44,3.6f, -56,40,4.5f, -62,34,4.5f, -68,27,4.1f, -74,19,3.8f),
    };

    /// <summary>A lock that falls steeply and then turns away: place of the root, place of the tip, height of the tip.</summary>
    private static Tress S(char part, float wide, float az0, float el0, float az1, float el1, float up1)
    {
        float up0 = part == 'u' ? 3.9f : part == 'U' ? 2.9f : part == 'm' ? 4.7f : part == 'n' ? 5.2f : 3.9f, bow = part == 'u' ? 0.75f : part == 'U' ? 0.1f : part == 'm' ? 0.35f : part == 'n' ? 0.2f : 0; var w = new Spot[6];
        for (int j = 0; j < 6; j++) { float x = j / 5f; w[j] = At(Mathf.Lerp(az0, az1, Mathf.Pow(x, 1.5f)), Mathf.Lerp(el0, el1, 1 - Mathf.Pow(1 - x, 1.5f)), Mathf.Lerp(up0, up1, x * x) + bow * 4 * x * (1 - x)); } return new Tress { Part = part, Wide = wide, Thick = part == 'U' ? 0.7f : part == 'u' ? 0.8f : 0.9f, Way = w };
    }

    // u = lowest row, over the band; m, n = middle rows; k = from the parting over the crown; x = tips that break the outline. Capital letters: the left side, where the hair is shorter
    private static readonly Tress[] Rest =
    {
        S('u', 2.6f, 18,38, 48,4, 3.4f), S('u', 2.8f, 34,42, 67,10, 4.3f), S('u', 3.3f, 50,44, 84,-1, 3.7f), S('u', 2.7f, 66,45, 106,9, 4.7f), S('u', 3.4f, 84,45, 124,-2, 3.9f), S('u', 2.8f, 104,45, 146,7, 5.0f), S('u', 3.4f, 126,45, 153,-5, 4.0f),
        S('u', 2.9f, 148,45, 170,3, 4.9f), S('u', 3.4f, 172,45, 186,-6, 3.9f), S('u', 3.2f, -162,45, -165,-1, 4.2f), S('U', 3.2f, -135,44, -150,1, 3.1f), S('U', 2.9f, -112,43, -140,7, 2.7f), S('U', 2.9f, -91,40, -122,9, 2.5f), S('U', 2.6f, -72,37, -105,15, 2.8f),

        S('m', 2.7f, 4,55, 50,22, 5.9f), S('m', 2.9f, 20,59, 67,25, 6.7f), S('m', 3.4f, 38,61, 89,27, 7.1f), S('m', 2.7f, 58,62, 104,19, 6.2f), S('m', 3.4f, 76,62, 127,29, 7.6f), S('m', 2.8f, 98,62, 146,19, 6.4f), S('m', 3.5f, 120,62, 154,26, 7.5f),
        S('m', 3.2f, 136,60, 143,13, 6.2f), S('m', 3.0f, 146,62, 171,16, 6.3f), S('m', 3.4f, 172,62, 190,22, 7.0f), S('m', 3.2f, -158,62, -164,17, 6.2f), S('M', 3.2f, -142,60, -153,13, 5.4f), S('M', 3.2f, -122,60, -146,19, 5.0f), S('M', 3.1f, -96,57, -134,21, 3.8f), S('M', 2.8f, -72,52, -111,22, 3.3f),

        T('k', 3.0f, 0.9f, -40,54,2.6f, -34,60,4.8f, -10,70,5.6f, 40,73,5.8f, 60,64,6.0f, 70,54,6.2f, 77,45,7.0f), T('k', 3.2f, 0.9f, -43,56,2.6f, -44,66,4.9f, -30,80,5.7f, 80,79,5.9f, 97,66,6.1f, 104,54,6.3f, 108,43,7.2f), T('k', 3.4f, 0.9f, -46,57,2.6f, -55,70,4.9f, -90,84,5.7f, 142,78,5.9f, 133,63,6.1f, 131,51,6.3f, 132,40,7.2f),
        T('k', 3.4f, 0.9f, -50,57,2.6f, -64,69,4.9f, -110,79,5.6f, 178,73,5.8f, 166,59,6.0f, 162,47,6.2f, 161,36,7.1f), T('k', 3.2f, 0.9f, -53,56,2.6f, -70,66,4.8f, -110,71,5.4f, -150,66,5.6f, -163,54,5.7f, -168,43,5.9f, -171,33,6.8f), T('K', 3.1f, 0.9f, -55,54,2.6f, -70,62,4.6f, -98,64,4.9f, -125,57,4.8f, -136,46,4.4f, -143,34,4.6f),
        T('K', 2.9f, 0.9f, -52,52,2.6f, -64,57,4.6f, -84,56,4.6f, -102,50,4.1f, -112,42,3.8f, -118,35,4.5f), T('K', 2.6f, 0.9f, -47,51,2.6f, -57,52,4.7f, -71,50,4.8f, -84,45,4.2f, -93,39,3.7f, -99,34,4.3f),
        S('n', 2.9f, 14,72, 58,41, 6.6f), S('n', 3.1f, 44,74, 92,37, 7.0f), S('n', 3.2f, 84,75, 118,38, 6.7f), S('n', 3.3f, 120,75, 146,34, 7.1f), S('n', 3.2f, 156,74, 175,33, 6.6f), S('n', 3.2f, -164,72, -172,31, 6.4f), S('N', 3.0f, -120,68, -148,32, 4.6f), S('N', 2.8f, -92,64, -124,33, 3.7f),

        T('x', 1.6f, 0.8f, -36,58,4.3f, -20,66,5.5f, 0,70,6.6f, 18,71,8.4f), T('x', 1.7f, 0.8f, -44,62,4.4f, -46,72,5.6f, -50,81,6.6f, -70,87,8.0f), T('x', 1.5f, 0.8f, -56,62,4.4f, -68,68,5.4f, -82,71,6.0f, -94,70,7.2f), T('x', 1.7f, 0.8f, 0,72,5.0f, 34,73,5.8f, 62,68,6.7f, 78,63,8.4f),
        T('x', 1.6f, 0.8f, 100,78,5.2f, 112,70,5.8f, 119,61,6.7f, 123,54,8.4f), T('x', 1.7f, 0.8f, 168,79,5.2f, 169,69,5.8f, 168,60,6.8f, 167,53,8.6f), T('x', 1.5f, 0.8f, -132,74,5.0f, -140,66,5.5f, -147,58,6.2f, -152,51,7.6f), T('x', 1.4f, 0.7f, 74,46,5.0f, 86,41,5.6f, 97,37,6.3f, 107,35,7.8f),
        T('x', 1.5f, 0.7f, 128,42,5.0f, 138,36,5.6f, 146,32,6.4f, 153,30,8.0f), T('x', 1.4f, 0.7f, 150,30,4.6f, 158,23,5.1f, 164,18,5.9f, 169,15,7.4f), T('x', 1.3f, 0.7f, 112,28,4.4f, 121,21,4.8f, 128,16,5.5f, 134,13,6.9f),
    };

    public readonly Geo G = new Geo(); public static readonly Vector3 C = new Vector3(0, 1.735f, 0.012f);
    private const int NA = 72, NE = 33; private readonly float[,] _skull = new float[NE, NA]; private readonly Geo.Weights _bone; private readonly System.Random _r; private int _n; private readonly List<Geo> _locks = new List<Geo>(); private float _sharp, _tuck;
    private float Rnd(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    public Mane(Geo head, Geo.Weights bone, int seed)
    {
        _bone = bone; _r = new System.Random(seed); var s = new Surf(head);
        for (int e = 0; e < NE; e++) for (int a = 0; a < NA; a++) { Vector3 d = Hair.Around(a * 5, e * 5 - 70); _skull[e, a] = s.Ray(C + d * 0.4f, -d, out float t, out _, out _) ? 0.4f - t : 0.09f; }
        // the locks pass over the ears as if there were none
        for (int e = 0; e < NE; e++) { float el = e * 5 - 70; if (el < -40 || el > 18) continue; for (int q = 0; q < 2; q++) { int from = q == 0 ? 13 : 48, to = q == 0 ? 24 : 59; for (int a = from + 1; a < to; a++) _skull[e, a] = Mathf.Lerp(_skull[e, from], _skull[e, to], (a - from) / (float)(to - from)); } }
        for (int k = 0; k < 2; k++) { var o = (float[,])_skull.Clone(); for (int e = 1; e < NE - 1; e++) for (int a = 0; a < NA; a++) _skull[e, a] = (o[e, a] * 2 + o[e - 1, a] + o[e + 1, a] + o[e, (a + 1) % NA] + o[e, (a + NA - 1) % NA]) / 6; }
    }

    /// <summary>Distance of the skin from the middle of the skull.</summary>
    public float Skull(Vector3 d)
    {
        float az = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360) / 5, el = (Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg + 70) / 5; int a = (int)az % NA, b = (a + 1) % NA, e = Mathf.Clamp((int)el, 0, NE - 2); float fa = az - (int)az, fe = Mathf.Clamp01(el - e);
        return Mathf.Lerp(Mathf.Lerp(_skull[e, a], _skull[e, b], fa), Mathf.Lerp(_skull[e + 1, a], _skull[e + 1, b], fa), fe);
    }

    // ------------------------------------------------------------------------------------------------ one lock

    /// <summary>A place on the way, s = 0 (root) .. 1 (tip); beyond the tip the lock goes on in its last direction.</summary>
    private static Spot On(Spot[] w, float s)
    {
        int n = w.Length; float x = Mathf.Max(0, s) * (n - 1); int i = Mathf.Min((int)x, n - 2); float t = x - i; Spot Q(int k) => k < 0 ? new Spot { D = w[0].D * 2 - w[1].D, Up = w[0].Up * 2 - w[1].Up } : k >= n ? new Spot { D = w[n - 1].D * 2 - w[n - 2].D, Up = w[n - 1].Up * 2 - w[n - 2].Up } : w[k];
        if (t > 1) { Spot a1 = w[n - 2], b1 = w[n - 1]; return new Spot { D = (b1.D + (b1.D - a1.D) * (t - 1)).normalized, Up = b1.Up + (b1.Up - a1.Up) * (t - 1) * 0.5f }; }
        float t2 = t * t, t3 = t2 * t, a = -0.5f * t3 + t2 - 0.5f * t, b = 1.5f * t3 - 2.5f * t2 + 1, c = -1.5f * t3 + 2 * t2 + 0.5f * t, e = 0.5f * t3 - 0.5f * t2; Spot p = Q(i - 1), q = Q(i), r = Q(i + 1), o = Q(i + 2);
        return new Spot { D = (p.D * a + q.D * b + r.D * c + o.D * e).normalized, Up = p.Up * a + q.Up * b + r.Up * c + o.Up * e };
    }

    private const float Glow = 0.75f;
    // three kinds of locks: rooted at the parting; coming out from below other locks; thin ends
    private const int Rooted = 0, Loose = 1, End = 2; private static readonly int[] Rings = { 15, 11, 7 }, Strips = { 4, 3, 4 }, First = { 0, 4, 7 }; private static readonly float[] From = { 0, 0.05f, 0.30f }, Root = { 0.45f, 0.12f, 0.12f };
    // sections: a flat blade with a round back, a simple one for the ends
    private static readonly float[] X = { -1, -0.50f, 0.50f, 1, 0 }, Y = { 0, 0.92f, 0.92f, 0, -0.25f }, Across = { 0, 0.24f, 0.56f, 0.8f, 0.9f, 1 }, X3 = { -1f, 0, 1 }, Y3 = { 0, 1f, 0 }, Across3 = { 0, 0.4f, 0.8f, 1 };

    /// <summary>Width along the lock: narrow at the root, full in the middle, a long sharp tip.</summary>
    private static float Blade(float u, float full, float root, float sharp) => Mathf.Lerp(root, 1, GeoTools.Step(0, full * 0.8f, u)) * (1 - Mathf.Pow(Mathf.Clamp01((u - full) / (1 - full)), sharp)) + 0.010f;

    /// <summary>wide, thick: centimetres. roll: how far the lower edge stands out, degrees.</summary>
    private void Lock(Func<float, Spot> way, float wide, float thick, float roll, int kind, float full = 0.52f, float sharp = 1.7f, float flat = 0.30f)
    {
        float[] xs = kind == End ? X3 : X, ys = kind == End ? Y3 : Y, across = kind == End ? Across3 : Across; int sides = xs.Length, m = Rings[kind], strip = First[kind] + _n++ % Strips[kind]; const int Fine = 48; var fine = new Vector3[Fine + 1]; var run = new float[Fine + 1];
        for (int i = 0; i <= Fine; i++) { Spot p = way(i / (float)Fine); fine[i] = C + p.D * (Skull(p.D) + 0.01f * p.Up); if (i > 0) run[i] = run[i - 1] + (fine[i] - fine[i - 1]).magnitude; }
        var line = new Vector3[m]; var ring = new float[m]; for (int i = 0, k = 0; i < m; i++) { ring[i] = 1 - Mathf.Pow(1 - i / (m - 1f), 1.3f); float at = run[Fine] * ring[i]; while (k < Fine - 1 && run[k + 1] < at) k++; line[i] = Vector3.Lerp(fine[k], fine[k + 1], (at - run[k]) / Mathf.Max(1e-6f, run[k + 1] - run[k])); }
        var g = new Geo(); Vector3 up = Vector3.up;
        // the edge that looks down stands out, so that the locks lie over each other like tiles
        { int h = m / 2; Vector3 dir = (line[h + 1] - line[h - 1]).normalized, b = Vector3.Cross(dir, (line[h] - C).normalized); if (b.y > 0.25f) roll = -roll; else if (b.y > -0.25f) roll *= 0.4f; }
        for (int i = 0; i < m; i++)
        {
            float u = ring[i]; Vector3 dir = (line[Mathf.Min(m - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized, o = Vector3.ProjectOnPlane(line[i] - C, dir).normalized; up = i == 0 ? o : Vector3.ProjectOnPlane(up + o, dir).normalized;
            Quaternion q = Quaternion.AngleAxis(-roll * GeoTools.Step(0, 0.3f, u), dir); Vector3 N = q * up, B = q * Vector3.Cross(dir, up); float f = Blade(u, full, Root[kind], sharp), w = 0.005f * wide * f, h = 0.01f * thick * Mathf.Lerp(0.6f, 1, GeoTools.Step(0, 0.3f, u)) * Mathf.Pow(f, 0.7f);
            for (int k = 0; k <= sides; k++) { int j = k % sides; Vector3 p = line[i] + B * (xs[j] * w) + N * (ys[j] * h); g.V.Add(new Geo.Vert { P = p, O = p, N = N, Src = -1, Uv = new Vector2(across[k] * 0.075f + strip * 0.11f, u * 0.26f), Q = new Vector4(From[kind] + (1 - From[kind]) * u, across[k], strip, 3), W = _bone }); }
        }
        for (int i = 0; i < m - 1; i++) for (int k = 0; k < sides; k++) { int a = i * (sides + 1) + k, b = a + 1, c = a + sides + 1, e = c + 1; g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(Z.Hair); g.Zone.Add(Z.Hair); }
        float sum = 0; for (int t = 0; t < g.Tris; t++) { Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P; int r = Mathf.Min(m - 1, t / (sides * 2)); sum += Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - (line[r] + line[Mathf.Min(m - 1, r + 1)]) * 0.5f); }
        if (sum < 0) GeoTools.Flip(g); g = GeoTools.DropSlivers(g).RecalcNormals();
        // roots shine like the head as a whole; the ends look along the lock, so that the neon of the street catches them
        Vector3 Along(float u) { int i = 1; while (i < m - 1 && ring[i] < u) i++; return (line[i] - line[i - 1]).normalized; }
        for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; float u = (v.Q.x - From[kind]) / (1 - From[kind]); v.N = (Vector3.Slerp(v.N, (v.P - C).normalized, Mathf.Lerp(0.85f, flat, GeoTools.Step(0, 0.35f, v.Q.x))).normalized + Along(u) * (Glow * GeoTools.Step(0.66f, 1, u))).normalized; g.V[i] = v; }
        _locks.Add(g);
    }

    /// <summary>A lock with split ends: they lie hidden inside it and come out where it gets narrow.</summary>
    private void Split(Spot[] w, float length, float wide, float thick, float roll, int ends, int kind, Func<Spot, float, Spot> change = null)
    {
        Spot Main(float x) { Spot p = On(w, x * length); return change == null ? p : change(p, x); }
        Lock(Main, wide, thick, roll, kind, Mathf.Lerp(0.52f, 0.36f, _sharp), Mathf.Lerp(1.7f, 1.2f, _sharp)); float side = Rnd(0, 1) < 0.5f ? -1 : 1;
        for (int e = 0; e < ends; e++, side = -side)
        {
            float away = Rnd(0.25f, 0.85f) * Mathf.Sqrt(wide / 2), last = Rnd(0.76f, 0.96f), lift = Rnd(-0.1f, 0.5f), way = side;
            Lock(u =>
            {
                float x = Mathf.Lerp(0.30f + 0.14f * _sharp, last, u); Spot p = Main(x), q = Main(Mathf.Min(1, x + 0.04f)), o = Main(x - 0.04f); Vector3 across = Vector3.Cross((q.D - o.D).normalized, p.D); float far = Mathf.InverseLerp(0.5f, 1, x);
                p.D = (p.D + across * (way * ((0.24f - 0.10f * _sharp) * wide + away * far * far) / 14f)).normalized; p.Up += thick * Mathf.Lerp(-0.45f - 0.25f * _sharp, 0.10f - _tuck, GeoTools.Step(0.45f, 0.85f, x)) + lift * far * far; return p;
            }, wide * Rnd(0.42f, 0.56f), thick * 0.72f, roll, End, 0.45f, 1.6f);
        }
    }

    /// <summary>The dark mass below the locks: closes all gaps. up: centimetres above the skin by place; edge: height angle where it begins.</summary>
    private Geo Core(Func<Vector3, float> up, Func<float, float> edge)
    {
        const int A = 28, R = 8; var g = new Geo(); for (int i = 0; i <= A; i++) for (int j = 0; j <= R; j++) { float az = i % A * 360f / A, v = Mathf.Pow(j / (float)R, 1.5f), el = Mathf.Lerp(edge(az), 90, v); Vector3 d = Hair.Around(az, el), p = C + d * (Skull(d) + 0.01f * up(d) * GeoTools.Step(0, 0.14f, v) - 0.002f * (1 - v)); g.V.Add(new Geo.Vert { P = p, O = p, N = d, Src = -1, Uv = new Vector2(i / (float)A * 0.60f, v * 0.11f), Q = new Vector4(v, i / (float)A, 0, 0), W = _bone }); }
        for (int i = 0; i < A; i++) for (int j = 0; j < R; j++) { int a = i * (R + 1) + j, b = a + 1, c = a + R + 1, e = c + 1; g.T.AddRange(new[] { a, b, c, b, e, c }); g.Zone.Add(Z.HairCap); g.Zone.Add(Z.HairCap); }
        float s = 0; for (int t = 0; t < g.Tris; t++) { Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P; s += Vector3.Dot(Vector3.Cross(b - a, c - a), a - C); } if (s < 0) GeoTools.Flip(g); return GeoTools.DropSlivers(g).RecalcNormals();
    }

    /// <summary>
    /// Joins the locks. Each point gets the shadow of the locks above it (Q.w = 2 + light, 0..1): the dark gaps that part the locks in the picture.
    /// </summary>
    private void Join()
    {
        int n = _locks.Count; var mid = new Vector3[n]; var far = new float[n]; for (int l = 0; l < n; l++) { Vector3 s = Vector3.zero; foreach (Geo.Vert v in _locks[l].V) s += v.P; mid[l] = s / _locks[l].V.Count; far[l] = _locks[l].V.Max(v => (v.P - mid[l]).magnitude); }
        var a = new Vector3[n][]; var e1 = new Vector3[n][]; var e2 = new Vector3[n][]; for (int l = 0; l < n; l++) { Geo g = _locks[l]; a[l] = new Vector3[g.Tris]; e1[l] = new Vector3[g.Tris]; e2[l] = new Vector3[g.Tris]; for (int t = 0; t < g.Tris; t++) { a[l][t] = g.V[g.T[t * 3]].P; e1[l][t] = g.V[g.T[t * 3 + 1]].P - a[l][t]; e2[l][t] = g.V[g.T[t * 3 + 2]].P - a[l][t]; } }
        const float Reach = 0.040f; float Hit(int own, Vector3 o, Vector3 d)
        {
            float best = Reach; for (int l = 0; l < n; l++)
            {
                if (l == own) continue; Vector3 c = mid[l] - o; float along = Vector3.Dot(c, d); if (along < -far[l] || along > Reach + far[l] || c.sqrMagnitude - along * along > far[l] * far[l]) continue;
                for (int t = 0; t < a[l].Length; t++) { Vector3 p = Vector3.Cross(d, e2[l][t]); float det = Vector3.Dot(e1[l][t], p); if (det < 1e-12f && det > -1e-12f) continue; float inv = 1 / det; Vector3 s = o - a[l][t]; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) continue; Vector3 q = Vector3.Cross(s, e1[l][t]); float v = Vector3.Dot(d, q) * inv; if (v < 0 || u + v > 1) continue; float k = Vector3.Dot(e2[l][t], q) * inv; if (k > 0 && k < best) best = k; }
            }
            return best;
        }
        var light = new float[n][]; Parallel.For(0, n, l =>
        {
            Geo g = _locks[l]; light[l] = new float[g.V.Count]; for (int i = 0; i < g.V.Count; i++)
            {
                Vector3 d = (g.V[i].P - C).normalized, x = Vector3.Cross(d, Vector3.up).normalized, y = Vector3.Cross(x, d), o = g.V[i].P + d * 0.0008f; float sum = 0, free = 0;
                for (int k = 0; k < 13; k++) { float turn = k * 60 * Mathf.Deg2Rad, tilt = (k == 0 ? 0 : k < 7 ? 32 : 62) * Mathf.Deg2Rad, w = k == 0 ? 1.5f : k < 7 ? 1 : 0.6f; Vector3 r = d * Mathf.Cos(tilt) + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * Mathf.Sin(tilt); sum += w; free += w * Mathf.Pow(Hit(l, o, r) / Reach, 0.6f); }
                light[l][i] = free / sum;
            }
        });
        for (int l = 0; l < n; l++)
        {
            Geo g = _locks[l]; for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.Q.w = 2 + light[l][i]; g.V[i] = v; } G.Add(g);
        }
    }

    // ------------------------------------------------------------------------------------------------ cuts

    /// <summary>What a cut changes. Fringe, Sides, Nape: length; High: height above the head; Flick: how far the tips stand out (cm); Wide: width of the locks; Drop: how far the ends hang down (degrees); Sharp: 0 = full locks, 1 = they taper from the middle on; Tuck: how deep split ends lie below their lock (in thicknesses); Spikes: tips that break the outline; Full: more locks in the fringe; Few: only the big locks.</summary>
    private struct Shape { public float Fringe, Sides, Nape, High, Flick, Wide, Drop, Sharp, Tuck; public int Spikes; public bool Full, Few; }
    private static Shape KeyArt => new Shape { Fringe = 1, Sides = 1, Nape = 1, High = 1, Wide = 1, Spikes = 1 };

    // the locks that stay when there are only big ones: part and number in its row
    private static readonly HashSet<string> Big = new HashSet<string>("f1 f3 o0 o2 o3 o4 o5 s0 s2 s3 t0 t1 l0 l2 l3 l4 l6 l8 u0 u2 u4 u6 u7 u8 u9 u10 u12 m0 m1 m2 m3 m4 m5 m6 m8 m9 m10 m11 m12 m13 m14 n1 n3 n4 n5 n7 k0 k1 k2 k3 k4 k5 k6 k7 x0 x1 x4 x5 x7 x8".Split(' '));

    // closes the gap under the parting
    private static readonly Tress[] Heavy =
    {
        T('f', 1.9f, 0.8f, -23.5f,39,2.2f, -20.5f,36.5f,3.5f, -17,31.5f,3.7f, -14.5f,25,3.0f, -13,18,2.0f, -11,11,1.3f), T('f', 1.5f, 0.8f, -15,35,3.6f, -8,31.5f,4.2f, -2,27,4.0f, 3,21.5f,3.2f, 5.5f,15,2.2f, 5.5f,9,1.5f),
        T('t', 1.5f, 0.8f, -25,38,2.6f, -24.5f,33.5f,3.7f, -23,28,3.6f, -20.5f,22,2.8f, -18,16,1.9f, -17,10.5f,1.3f), T('t', 1.6f, 0.8f, -34,36,4.2f, -39,32,4.6f, -43,27,4.2f, -46,21.5f,3.4f, -48,16,2.6f, -49,11,2.2f),
    };

    /// <summary>The five cuts for Kai (1..5), all after the key art.</summary>
    public static Geo Cut(int number, Geo head, Geo cap, Geo.Weights bone)
    {
        var m = new Mane(head, bone, 11); Shape s = KeyArt; bool bald = number < 1 || number > 5;
        Geo own = bald ? cap : cap.Take(t => { for (int k = 0; k < 3; k++) if ((cap.V[cap.T[t * 3 + k]].P - C).normalized.y < 0.69f) return true; return false; }); foreach (Geo.Vert v in own.V) { Geo.Vert w = v; w.Q.w = 1.2f; m.G.V.Add(w); } m.G.T.AddRange(own.T); m.G.Zone.AddRange(own.Zone);
        switch (number)
        {
            case 1: break;                                                                                                                          // as drawn
            case 2: s.Fringe = 0.80f; s.Sides = 0.84f; s.Nape = 0.75f; s.High = 0.76f; s.Flick = -0.3f; s.Wide = 0.94f; s.Spikes = 0; break;       // shorter and tidy, the band stays free
            case 3: s.Fringe = 1.02f; s.Sides = 1.04f; s.Nape = 1.35f; s.High = 1.05f; s.Drop = 7; s.Full = true; break;                           // long heavy fringe down to the brows
            case 4: s.Sides = 1.02f; s.High = 1.08f; s.Flick = 1.3f; s.Wide = 0.98f; s.Sharp = 0.5f; s.Spikes = 3; break;                          // wild mane
            case 5: s.Wide = 1.38f; s.Flick = 0.6f; s.Sharp = 1; s.Tuck = 0.45f; s.Few = true; break;                              // few big locks
            default: return m.G;
        }
        m.Grow(s); return m.G;
    }

    private void Grow(Shape c)
    {
        _sharp = c.Sharp; _tuck = c.Tuck; Vector3 parting = Hair.Around(-28, 42); G.Add(Core(d => Mathf.Lerp(1.4f, (4.0f - 1.7f * Mathf.Clamp01(-d.x * 1.3f)) * Low(d) + 1.0f * GeoTools.Step(0.62f, 0.80f, d.y), GeoTools.Step(10, 32, Vector3.Angle(d, parting))) * Mathf.Min(1, c.High), AboveBand));
        var all = Rest.Concat(Art).ToList(); if (c.Full) all.AddRange(Heavy); for (int k = 1; k < c.Spikes; k++) all.AddRange(Rest.Where(t => t.Part == 'x').Concat(k == 1 ? Art.Where(t => t.Part == 's') : new Tress[0]));
        var seen = new HashSet<Tress>(); var row = new Dictionary<char, int>();
        foreach (Tress t in all)
        {
            char p = char.ToLower(t.Part); row.TryGetValue(p, out int at); row[p] = at + 1; if (c.Few && !Big.Contains(p + at.ToString()) || p == 'x' && c.Spikes == 0) continue; bool again = !seen.Add(t);      // a second time: a neighbour of the first one
            bool front = p == 'f' || p == 't', rooted = p == 'k' || p == 'l' || p == 'o' || front, own = p == 'u' || p == 'm' || p == 'n' || p == 'k' || p == 'x'; float length = front ? c.Fringe : c.Sides, wide = (c.Few ? Mathf.Max(t.Wide, 1.6f) : t.Wide) * c.Wide * (own ? 1 : !c.Few ? 1.18f : p == 'o' ? 1.42f : 1.08f) * (again ? Rnd(0.7f, 0.95f) : 1), tall = own || again ? Rnd(-0.25f, 0.25f) : 0, turn = again ? Rnd(0.10f, 0.20f) * (Rnd(0, 1) < 0.5f ? -1 : 1) : own ? Rnd(-0.05f, 0.05f) : 0;
            if (own || again) { length *= Rnd(0.93f, 1.07f); wide *= Rnd(0.9f, 1.12f); } float dip = !c.Few ? 0 : p == 'o' && at == 2 ? 0.55f : p == 'm' && at == 0 ? 0.8f : 0; // big locks: one arc goes below the next one, no root in the hollow between them
            float drop = c.Drop * (p == 'f' || p == 't' ? 0.75f : p == 'u' || p == 's' ? 1 : 0.4f), flick = c.Flick * (front ? 0.12f : p == 's' || p == 'x' ? 1.2f : 1);
            Split(t.Way, length, wide, t.Thick * c.Wide, p == 'f' || p == 'o' ? 12 : 10, wide > 2.1f && !c.Few && (!own || t.Part == 'u' || t.Part == 'm') ? 2 : wide > 1.25f ? 1 : 0, wide < 1.35f ? End : rooted ? Rooted : Loose, (s, x) =>
            {
                if (own && p != 'x') { float low = Low(s.D); s.Up = s.Up * low + 3.6f * (1 - low) * x * x * x * x; }
                s.Up = (s.Up < 1.3f ? s.Up : 1.3f + (s.Up - 1.3f) * c.High) + tall * x + flick * x * x * x - dip * GeoTools.Step(0, 0.15f, x) * (1 - GeoTools.Step(0.45f, 0.85f, x)) - (rooted ? 0 : (c.Few ? 1.6f : 0.9f) * (1 - GeoTools.Step(0, c.Few ? 0.42f : 0.30f, x))); if (turn != 0) s.D = (s.D + Vector3.Cross(s.D, Vector3.up) * (turn * (again ? 0.4f + 0.6f * x : x * x))).normalized;
                if (drop > 0) s.D = Vector3.RotateTowards(s.D, Vector3.down, drop * Mathf.Deg2Rad * x * x, 0).normalized; return s;
            });
        }
        Nape(c.Nape); Join();
    }

    /// <summary>Short hair below the band: small sharp tips.</summary>
    private void Nape(float len)
    {
        for (int row = 0; row < 2; row++) for (int i = 0; i < 13; i++)
        {
            float az = 110 + (i + row * 0.5f) * 11 + Rnd(-3, 3), mid = 1 - Mathf.Abs(az - 180) / 90, top = row == 0 ? 2 : 14, end = (row == 0 ? -20 - 14 * mid : -8 - 10 * mid) * len + Rnd(-5, 4), turn = (az > 180 ? -6 : 6) + Rnd(-5, 5);
            Split(new[] { At(az, top, 0.0f), At(az, Mathf.Lerp(top, end, 0.4f), 0.40f), At(az + turn * 0.4f, Mathf.Lerp(top, end, 0.75f), 0.55f), At(az + turn, end, 0.9f + Rnd(0, 0.6f)) }, 1, 1.9f * Rnd(0.8f, 1.2f), 0.35f, 5, 0, End);
        }
    }

    /// <summary>The right side lies closer to the head (0.7 .. 1), so that the tips of the picture stand out in front of it.</summary>
    private static float Low(Vector3 d) => 1 - 0.30f * Mathf.Exp(-Mathf.Pow((Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 74) / 30, 2));

    /// <summary>Height angle of the upper edge of the band.</summary>
    private static float AboveBand(float az) => 33 + 1.5f * Mathf.Cos(az * Mathf.Deg2Rad);

    // ------------------------------------------------------------------------------------------------ paint

    /// <summary>Colours of the hair and of the mass below it, light between the locks and on their tips.</summary>
    public static void Dye(Fighter f)
    {
        Color deep = Brush.Hex("0c080d"), mid = Brush.Hex("241a21"), light = Brush.Hex("9c88a2"); f.Paints[Z.Hair] = Colour(deep, mid, light);
        f.Paints[Z.HairCap] = Hair.Combed(Hair.Around(-30, 48) * 0.13f + C, Brush.Hex("0b080c"), Brush.Hex("1c1419"), Brush.Hex("3a2e36"), 0.3f).Then((in Texel t, ref Pixel p) => { if (t.O.y > 1.765f) p.Height = 0; if (t.Src >= 0) return; p.A = Brush.Times(p.A, 0.70f); p.Gloss *= 0.3f; p.Height = 0; });
        Func<int, bool, float> usual = f.Canvas.Density; f.Canvas.Density = (zone, own) => usual(zone, own) * (zone == Z.Hair ? 1.7f : 1);
        f.Canvas.Dim = v => v.Q.w > 1.5f ? 0.12f + 0.88f * GeoTools.Step(0.08f, 0.70f, v.Q.w - 2) : 1;
        Func<Geo.Vert, float> open = f.Canvas.Open; f.Canvas.Open = v => (open?.Invoke(v) ?? 1) * (v.Q.w > 1.5f ? Mathf.Lerp(0.12f, 1, GeoTools.Step(0.35f, 0.9f, v.Q.x)) * GeoTools.Step(0.25f, 0.75f, v.Q.w - 2) : v.Q.w > 1 ? 0.25f : 1); // neon only on the tips
    }

    /// <summary>Glossy hair: smooth, fine strands along the lock, dark roots and edges, a broad soft light over the arch.</summary>
    private static Paint Colour(Color deep, Color mid, Color light) => (in Texel t, ref Pixel p) =>
    {
        float u = t.Q.x, v = Mathf.Clamp01(t.Q.y / 0.8f) * 2 - 1, id = t.Q.z; bool inner = t.Q.y > 0.801f; float wave = 0.24f * (Brush.Noise(new Vector3(u * 2.2f, id * 5.1f, 1)) - 0.5f);
        float a = Brush.Noise(new Vector3((v + wave) * 1.7f + 20, u * 0.8f, id * 7.3f)), b = Brush.Noise(new Vector3((v + wave) * 5.5f + 40, u * 1.2f, id * 3.1f + 9)), c = Brush.Noise(new Vector3((v + wave) * 13f + 80, u * 1.4f, id * 5.7f + 4)), d = Brush.Noise(new Vector3((v + wave) * 27f + 120, u * 2.0f, id * 2.3f + 6));
        float strand = Brush.Step(0.15f, 0.85f, a * 0.60f + b * 0.24f + c * 0.16f), fine = Brush.Step(0.25f, 0.75f, c * 0.40f + d * 0.60f); Color k = Brush.Times(Color.Lerp(deep, mid, 0.35f + 0.65f * strand), 0.90f + 0.20f * fine);
        float at = 0.36f + 0.18f * (a - 0.5f) + 0.10f * (b - 0.5f), arch = Mathf.Exp(-Mathf.Pow((u - at) / 0.14f, 2)) * (1 - 0.70f * v * v) * (0.38f + 0.62f * fine) * (0.45f + 0.55f * strand), end = Mathf.Exp(-Mathf.Pow((u - 0.74f) / 0.10f, 2)) * fine * 0.20f; k = Color.Lerp(k, light, Mathf.Clamp01((arch + end) * (id > 3.5f ? 0.80f : 0.62f)));
        float root = Mathf.Lerp(0.30f, 1, Brush.Step(0, 0.22f, u)), edge = Mathf.Lerp(1, 0.50f, Brush.Step(0.72f, 1.0f, Mathf.Abs(v))), tip = Mathf.Lerp(1, 0.72f, Brush.Step(0.80f, 1, u)); p.A = Brush.Times(k, inner ? 0.40f : root * edge * tip);
        p.Gloss = (0.34f + 0.24f * strand) * (inner ? 0.3f : Mathf.Lerp(0.15f, 1, Brush.Step(0, 0.22f, u))); p.Metal = 0.25f; p.Height = (strand * 0.5f + fine * 0.3f) * 0.00026f; p.Bump = 0; p.Occlusion = 0;
    };
}
