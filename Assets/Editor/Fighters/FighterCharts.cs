using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>Pictures and tables of the UV islands of the base models: used to decide what every island is made of.</summary>
public static class FighterCharts
{
    public static string Table(FighterRig rig, int min = 4)
    {
        var sb = new StringBuilder(rig.Name + " verts " + rig.Body.V.Count + " tris " + rig.Body.Tris + " charts " + rig.Charts.Count + "\n");
        foreach (var c in rig.Charts) if (c.Tris >= min)
                sb.AppendLine(string.Format("{0}: t{1} uv({2:0},{3:0})-({4:0},{5:0}) f{6} c({7:0.00},{8:0.00},{9:0.00}) {10}", c.Id, c.Tris, c.Min.x * 1024, (1 - c.Max.y) * 1024, c.Max.x * 1024, (1 - c.Min.y) * 1024, c.Flipped ? 1 : 0, c.Centre.x, c.Centre.y, c.Centre.z, c.Bone.Replace("Bip001 ", "")));
        return sb.ToString();
    }

    /// <summary>The source picture with island outlines and numbers: normal islands on the left, mirrored ones on the right.</summary>
    public static void Draw(FighterRig rig, string file)
    {
        const int S = 1024; var tex = new Texture2D(S * 2, S, TextureFormat.RGB24, false); var px = new Color32[S * 2 * S];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                Color32 c = rig.Colour[y * rig.Size / S * rig.Size + x * rig.Size / S], d = new Color32((byte)(c.r * 0.75f), (byte)(c.g * 0.75f), (byte)(c.b * 0.75f), 255);
                px[y * S * 2 + x] = d; px[y * S * 2 + x + S] = d;
            }
        tex.SetPixels32(px);
        void Line(Vector2 a, Vector2 b, int ox, Color col)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) * S) + 1;
            for (int i = 0; i <= n; i++) { Vector2 p = Vector2.Lerp(a, b, i / (float)n); tex.SetPixel(Mathf.Clamp((int)(p.x * S), 0, S - 1) + ox, Mathf.Clamp((int)(p.y * S), 0, S - 1), col); }
        }
        for (int t = 0; t < rig.Body.Tris; t++)
        {
            int ch = rig.Chart[t]; int ox = rig.Charts[ch].Flipped ? S : 0;
            for (int k = 0; k < 3; k++) Line(rig.Body.V[rig.Body.T[t * 3 + k]].Uv, rig.Body.V[rig.Body.T[t * 3 + (k + 1) % 3]].Uv, ox, Tint(ch));
        }
        foreach (var c in rig.Charts)
        {
            if (c.Tris < 4) continue;
            Vector2 m = (c.Min + c.Max) * 0.5f; int x = (int)(m.x * S) + (c.Flipped ? S : 0) - 6, y = (int)(m.y * S) - 5;
            for (int i = -2; i < c.Id.ToString().Length * 8 + 1; i++) for (int j = -2; j < 12; j++) tex.SetPixel(x + i, y + j, Color.black);
            FighterLab.Text(tex, x, y, c.Id.ToString(), Color.white);
        }
        tex.Apply(); File.WriteAllBytes(file, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
    }

    public static Color Tint(int i) => Color.HSVToRGB(i * 0.381f % 1f, 1, 1);

    public static GameObject Show(FighterRig rig) => FighterLab.Show(rig.Body.ToStatic(t => (Color32)Color.HSVToRGB(rig.Chart[t] * 0.381f % 1f, 0.7f, 1)), FighterLab.VertexColor());
    /// <summary>The model with its own painted texture (unchanged), for comparing.</summary>
    public static GameObject Painted(FighterRig rig)
    {
        string[] maps = { "Player1_ColorMap,Player1_NormalMap", "Player2_ColorMap,Player2_NormalMap", "Enemy_D,Enemy_N" };
        string[] m = maps[rig.Index].Split(',');
        var mat = new Material(Shader.Find("Neon/Character")) { hideFlags = HideFlags.HideAndDontSave };
        mat.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(FighterRig.Textures + m[0] + ".png"));
        mat.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(FighterRig.Textures + m[1] + ".png"));
        return FighterLab.Show(rig.Body.ToStatic(), mat);
    }
}
