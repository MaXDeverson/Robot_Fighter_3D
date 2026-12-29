using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Build of a fighter: longer or shorter bones, thicker or thinner limbs. The skeleton and all parts change together, turns of the
/// bones stay as they are, so the animations of the game keep working.
/// </summary>
public sealed class Figure
{
    public readonly FighterSkeleton Rest;                      // common pose plus own bones (ribbons, tails)
    private readonly List<Matrix4x4> _all = new List<Matrix4x4>(), _girth = new List<Matrix4x4>();

    public Figure() { Rest = FighterSkeleton.Common.Copy(); Fit(); }
    private void Fit() { while (_all.Count < Rest.Names.Count) { _all.Add(Matrix4x4.identity); _girth.Add(Matrix4x4.identity); } }

    public int Bone(string name) { int i = Rest.Index(name); if (i < 0) i = Rest.Index("Bip001 " + name); if (i < 0) throw new Exception("no bone " + name); return i; }
    public Vector3 At(string name) => Rest.World[Bone(name)].GetColumn(3);
    public Geo.Weights On(string name) => Geo.Weights.One(Bone(name));

    /// <summary>A chain of own bones along the points; returns their numbers.</summary>
    public int[] Chain(string name, string parent, IList<Vector3> points)
    {
        int up = Bone(parent); var r = new int[points.Count - 1];
        for (int i = 0; i < r.Length; i++)
        {
            Vector3 d = (points[i + 1] - points[i]).normalized; Quaternion q = Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up);
            up = r[i] = Rest.Add(name + (i + 1), up, Matrix4x4.TRS(points[i], q, Vector3.one));
        }
        Fit(); return r;
    }

    private bool Below(int i, int top) { while (i >= 0) { if (i == top) return true; i = Rest.Parent[i]; } return false; }
    private void Tree(int top, Matrix4x4 m) { for (int i = 0; i < Rest.Names.Count; i++) if (Below(i, top)) _all[i] = m * _all[i]; }

    /// <summary>Moves a joint with everything below it (metres).</summary>
    public Figure Move(string bone, Vector3 d) { Tree(Bone(bone), Matrix4x4.Translate(d)); return this; }
    /// <summary>Moves the left joint by d and the right one by its reflection.</summary>
    public Figure MoveBoth(string bone, Vector3 left) { Move("L " + bone, left); return Move("R " + bone, new Vector3(-left.x, left.y, left.z)); }
    /// <summary>Changes the size of a joint with everything below it.</summary>
    public Figure Size(string bone, float s) => Size(bone, Vector3.one * s);
    public Figure Size(string bone, Vector3 s) { int b = Bone(bone); Vector3 p = _all[b].MultiplyPoint3x4(Rest.World[b].GetColumn(3)); Tree(b, Matrix4x4.Translate(p) * Matrix4x4.Scale(s) * Matrix4x4.Translate(-p)); return this; }
    public Figure SizeBoth(string bone, float s) { Size("L " + bone, s); return Size("R " + bone, s); }

    /// <summary>Thickness across the bone; the length does not change. x = sideways, z = front to back for upright bones.</summary>
    public Figure Girth(string bone, float x, float z)
    {
        int b = Bone(bone); Vector3 p = Rest.World[b].GetColumn(3); _girth[b] = Matrix4x4.Translate(p) * Matrix4x4.Scale(new Vector3(x, 1, z)) * Matrix4x4.Translate(-p) * _girth[b]; return this;
    }
    /// <summary>Thickness of a limb around the line to the next joint.</summary>
    public Figure Limb(string bone, string next, float s)
    {
        foreach (string side in new[] { "L ", "R " })
        {
            int b = Bone(side + bone), n = Bone(side + next); Vector3 p = Rest.World[b].GetColumn(3), d = ((Vector3)Rest.World[n].GetColumn(3) - p).normalized; Quaternion q = Quaternion.FromToRotation(Vector3.right, d); Matrix4x4 r = Matrix4x4.Rotate(q);
            _girth[b] = Matrix4x4.Translate(p) * r * Matrix4x4.Scale(new Vector3(1, s, s)) * r.inverse * Matrix4x4.Translate(-p) * _girth[b];
        }
        return this;
    }

    /// <summary>Changes the shape of everything at once: clothes, body and joints follow the same function (before bones are made longer or limbs thinner).</summary>
    public Figure Warp(Geo g, Func<Vector3, Vector3> f)
    {
        g.Bend(v => f(v.P)); for (int i = 0; i < Rest.World.Count; i++) { Matrix4x4 m = Rest.World[i]; Vector3 p = f(m.GetColumn(3)); m.SetColumn(3, new Vector4(p.x, p.y, p.z, 1)); Rest.World[i] = m; } return this;
    }
    /// <summary>Value between the points of a table, x rising.</summary>
    public static float Table(float x, params float[] xy) { if (x <= xy[0]) return xy[1]; for (int i = 2; i < xy.Length; i += 2) if (x <= xy[i]) return Mathf.Lerp(xy[i - 1], xy[i + 1], Mathf.SmoothStep(0, 1, (x - xy[i - 2]) / (xy[i] - xy[i - 2]))); return xy[xy.Length - 1]; }

    public Geo Apply(Geo g)
    {
        Fit(); var m = _all.Select((a, i) => a * _girth[i]).ToArray(); if (m.All(x => x.isIdentity)) return g;
        Vector3[] was = g.SmoothNormals();
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; Vector3 p = Vector3.zero; if (v.W.W0 > 0) p += m[v.W.B0].MultiplyPoint3x4(v.P) * v.W.W0; if (v.W.W1 > 0) p += m[v.W.B1].MultiplyPoint3x4(v.P) * v.W.W1; if (v.W.W2 > 0) p += m[v.W.B2].MultiplyPoint3x4(v.P) * v.W.W2; if (v.W.W3 > 0) p += m[v.W.B3].MultiplyPoint3x4(v.P) * v.W.W3;
            v.P = p; g.V[i] = v;
        }
        g.TurnNormals(was); return g;
    }

    /// <summary>The skeleton of the finished figure: joints moved, turns kept.</summary>
    public FighterSkeleton Pose()
    {
        var s = new FighterSkeleton();
        for (int i = 0; i < Rest.Names.Count; i++) { Vector3 p = _all[i].MultiplyPoint3x4(Rest.World[i].GetColumn(3)); s.Add(Rest.Names[i], Rest.Parent[i], Matrix4x4.TRS(p, Rest.World[i].rotation, Vector3.one)); }
        return s;
    }
}
