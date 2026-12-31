using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>A fighter of the game: what he is cut from, his figure and his paints. The recipes are in Roster.cs.</summary>
public abstract class Fighter
{
    public const string Folder = "Assets/Art/Models/Characters/Fighters/";
    public string Name => GetType().Name;
    /// <summary>Size of the whole figure compared with the base models (1.84 m).</summary>
    public float Scale = 1;
    public readonly Figure Body = new Figure(); public Geo G = new Geo(); public readonly Dictionary<int, Paint> Paints = new Dictionary<int, Paint>(); public readonly FighterCanvas Canvas = new FighterCanvas();
    /// <summary>Middle of the face in the rest pose (for portraits).</summary>
    public Vector3 Face => new Vector3(0, Body.Pose().World[Body.Bone("Head")].GetColumn(3).y + 0.07f, 0.03f);
    /// <summary>Height compared with the base models, after the recipe has run (for pictures).</summary>
    public float Tall => (Body.Pose().World[Body.Bone("Head")].GetColumn(3).y + 0.19f) / 1.84f;
    /// <summary>Material values that differ from the usual ones.</summary>
    public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
    /// <summary>Parts that only give shade to the others: a head that comes from another file.</summary>
    protected Geo Around;
    protected abstract void Make();

    public sealed class Baked { public UnityEngine.Mesh Mesh; public Material Mat; public Avatar Avatar; public GameObject Go; public Texture2D Colour, Normal, Mask; public string Report; }

    /// <summary>Builds everything in memory.</summary>
    public Baked Bake()
    {
        FighterParts.Load(); double t0 = EditorApplication.timeSinceStartup; Make(); double t1 = EditorApplication.timeSinceStartup;
        int loose = Tie(G); Body.Apply(G); if (Around != null) Body.Apply(Around); Canvas.Run(G, Paints, Brush.Finish, Around);
        var b = new Baked { Report = $"{Name}: make {t1 - t0:0.0}s; {Canvas.Report}" };
        b.Colour = FighterCanvas.ToTexture(Canvas.Colour, 2048, false, false); b.Normal = FighterCanvas.ToTexture(Canvas.Normal.Select(c => new Color32(255, c.g, 255, c.r)).ToArray(), 1024, true, true); b.Mask = FighterCanvas.ToTexture(Canvas.Mask, 1024, true, true);
        b.Mat = new Material(Shader.Find("Neon/Fighter")) { name = Name }; b.Mat.SetTexture("_BaseMap", b.Colour); b.Mat.SetTexture("_BumpMap", b.Normal); b.Mat.SetTexture("_MaskMap", b.Mask); foreach (var v in Values) b.Mat.SetFloat(v.Key, v.Value);

        FighterSkeleton pose = Body.Pose(); b.Go = new GameObject(Name); var bones = new Transform[pose.Names.Count];
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i] = new GameObject(pose.Names[i]).transform; bones[i].SetParent(pose.Parent[i] < 0 ? b.Go.transform : bones[pose.Parent[i]], false); bones[i].SetPositionAndRotation(pose.World[i].GetColumn(3), pose.World[i].rotation);
        }
        b.Mesh = Skin(Canvas.Out, bones); b.Mesh.name = Name;
        var body = new GameObject("Body"); body.transform.SetParent(b.Go.transform, false); var r = body.AddComponent<SkinnedMeshRenderer>();
        r.sharedMesh = b.Mesh; r.bones = bones; r.rootBone = bones[pose.Index("Bip001 Pelvis")]; r.sharedMaterial = b.Mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        Bounds box = b.Mesh.bounds; r.localBounds = new Bounds(r.rootBone.InverseTransformPoint(box.center), Vector3.one * 2.6f);
        b.Avatar = MakeAvatar(b.Go, bones, pose); var a = b.Go.AddComponent<Animator>(); a.avatar = b.Avatar; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        b.Report += (loose > 0 ? $"; {loose} points without a bone" : "") + $"; avatar {(b.Avatar.isValid && b.Avatar.isHuman ? "ok" : "BROKEN")}, bones {bones.Length}"; return b;
    }

    /// <summary>Points that no bone moves would stay behind on the floor: they take the bones of the nearest point.</summary>
    private static int Tie(Geo g)
    {
        float Sum(Geo.Weights w) => w.W0 + w.W1 + w.W2 + w.W3; int n = 0; List<Geo.Vert> good = null;
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; if (Sum(v.W) > 0.5f) continue; good ??= g.V.Where(x => Sum(x.W) > 0.5f).ToList(); n++;
            float best = float.MaxValue; foreach (Geo.Vert q in good) { float d = (q.P - v.P).sqrMagnitude; if (d < best) { best = d; v.W = q.W; } } g.V[i] = v;
        }
        return n;
    }

    private static UnityEngine.Mesh Skin(Geo g, Transform[] bones)
    {
        var m = new UnityEngine.Mesh { indexFormat = g.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(g.V.Select(v => v.P).ToList()); m.SetNormals(g.V.Select(v => v.N).ToList()); m.SetTangents(g.V.Select(v => v.Tan).ToList()); m.SetUVs(0, g.V.Select(v => v.At).ToList()); m.SetColors(g.V.Select(v => (Color32)v.Tint).ToList()); m.SetTriangles(g.T, 0);
        m.boneWeights = g.V.Select(v => new BoneWeight { boneIndex0 = v.W.B0, boneIndex1 = v.W.B1, boneIndex2 = v.W.B2, boneIndex3 = v.W.B3, weight0 = v.W.W0, weight1 = v.W.W1, weight2 = v.W.W2, weight3 = v.W.W3 }).ToArray();
        m.bindposes = bones.Select(b => b.worldToLocalMatrix).ToArray(); m.RecalculateBounds(); MeshUtility.Optimize(m); return m;
    }

    private static Avatar MakeAvatar(GameObject go, Transform[] bones, FighterSkeleton pose)
    {
        var from = ((ModelImporter)AssetImporter.GetAtPath(FighterRig.Models + "Player/PlayerRig.FBX")).humanDescription; var list = new List<SkeletonBone>();
        list.Add(new SkeletonBone { name = go.name, position = Vector3.zero, rotation = Quaternion.identity, scale = Vector3.one });
        var turn = from.skeleton.ToDictionary(s => s.name, s => s.rotation);
        for (int i = 0; i < bones.Length; i++) list.Add(new SkeletonBone { name = bones[i].name, position = bones[i].localPosition, rotation = turn.TryGetValue(bones[i].name, out Quaternion q) ? q : bones[i].localRotation, scale = Vector3.one });
        from.skeleton = list.ToArray(); Avatar a = AvatarBuilder.BuildHumanAvatar(go, from); a.name = go.name + "Avatar"; return a;
    }

    /// <summary>Puts the figure into a moment of an animation of the game.</summary>
    public static void PoseAt(GameObject go, AnimationClip clip, float time01)
    {
        var an = go.GetComponent<Animator>(); var graph = UnityEngine.Playables.PlayableGraph.Create("pose"); var o = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", an); var p = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, p); an.cullingMode = AnimatorCullingMode.AlwaysAnimate; UnityEngine.Playables.PlayableExtensions.SetTime(p, clip.length * time01); graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual); graph.Play(); graph.Evaluate(0); graph.Destroy();
    }
}
