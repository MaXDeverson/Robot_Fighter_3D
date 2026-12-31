using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEngine;

/// <summary>
/// The bodies of the fighters are FBX files (Fighters/Name/Name.fbx) that are edited in Blender. The skeleton, the avatar and the
/// ribbons stay in Name.prefab, which only takes the mesh "Body" from the file.
/// </summary>
public static class FighterModels
{
    public const string Body = "Body";

    public static string ModelOf(string name) => Fighter.Folder + name + "/" + name + ".fbx";

    /// <summary>The mesh of a fighter, null when there is no file yet.</summary>
    public static Mesh MeshOf(string name) => BodyIn(ModelOf(name));

    public static Mesh BodyIn(string path)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); SkinnedMeshRenderer skin = g == null ? null : g.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.name == Body); return skin == null ? null : skin.sharedMesh;
    }

    /// <summary>Writes the skinned body and its bones to the FBX of the fighter. The prefab must exist: the import takes the skeleton from it.</summary>
    public static Mesh Export(string name, GameObject from)
    {
        GameObject copy = Object.Instantiate(from); copy.name = name; copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); copy.transform.localScale = Vector3.one;
        foreach (Component c in copy.GetComponentsInChildren<Component>(true).Where(c => !(c is Transform) && !(c is SkinnedMeshRenderer)).OrderBy(c => c is Animator).ToArray()) Object.DestroyImmediate(c);
        // the exporter knows only the texture names of the Standard shader; with them Blender shows the paints
        var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>(true); var look = new Material(Shader.Find("Standard")) { name = name }; string at = Fighter.Folder + name + "/" + name;
        look.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(at + "_D.jpg")); look.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(at + "_N.png")); skin.sharedMaterial = look;
        try
        {
            var how = new ExportModelOptions { ExportFormat = ExportFormat.Binary, ModelAnimIncludeOption = Include.Model, ObjectPosition = ObjectPosition.Reset, UseMayaCompatibleNames = false, AnimateSkinnedMesh = false, ExportUnrendered = true, EmbedTextures = false };
            if (ModelExporter.ExportObject(Path.GetFullPath(ModelOf(name)), copy, how) == null) throw new IOException("FBX export failed: " + name);
        }
        finally { Object.DestroyImmediate(copy); Object.DestroyImmediate(look); }
        AssetDatabase.ImportAsset(ModelOf(name)); var mi = (ModelImporter)AssetImporter.GetAtPath(ModelOf(name)); Settings(mi); mi.SaveAndReimport(); return MeshOf(name);
    }

    // with the animation type None the import drops the bones
    private static void Settings(ModelImporter mi)
    {
        mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.importVisibility = false; mi.importBlendShapes = false;
        mi.isReadable = false; mi.meshCompression = ModelImporterMeshCompression.Low; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk;
    }
}

/// <summary>
/// Fits a fighter that comes back from Blender to the skeleton of the game. Blender may change the order, the axes and the scale of
/// the bones; here the mesh gets the bones in the order of the prefab, metres and the rest pose of the game, so that the prefabs
/// never have to be touched after an edit.
/// </summary>
public sealed class FighterModelImport : AssetPostprocessor
{
    public override uint GetVersion() => 6;

    private void OnPostprocessModel(GameObject g)
    {
        if (!assetPath.StartsWith(Fighter.Folder)) return; string prefabPath = Path.ChangeExtension(assetPath, ".prefab"); if (!File.Exists(prefabPath)) return;
        context.DependsOnArtifact(prefabPath); var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath); if (prefab == null) return; // imported later: then this file is imported again
        SkinnedMeshRenderer game = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true), skin = BodyOf(g);
        string[] others = g.GetComponentsInChildren<Renderer>(true).Where(r => r != skin && !(r is SkinnedMeshRenderer)).Select(r => r.name).ToArray();
        if (skin == null) { context.LogImportError($"{assetPath}: there is no skinned object \"{FighterModels.Body}\", the fighter will be invisible. Objects in the file: {string.Join(", ", others)}"); return; }
        if (others.Length > 0) context.LogImportWarning($"{assetPath}: these objects have no bones and are not used in the game, join them with the body (Ctrl+J in Blender): {string.Join(", ", others)}");

        Fit(skin.sharedMesh, skin.transform.localToWorldMatrix, game.sharedMaterials.Length); Weigh(skin, game);
        foreach (SkinnedMeshRenderer part in g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s != skin).ToArray())
        {
            Mesh piece = part.sharedMesh; Fit(piece, part.transform.localToWorldMatrix, 1); Weigh(part, game); Join(skin.sharedMesh, piece); Object.DestroyImmediate(part); Object.DestroyImmediate(piece);
        }
        Matrix4x4 root = prefab.transform.localToWorldMatrix; Transform[] bones = game.bones;
        skin.sharedMesh.bindposes = bones.Select(b => b.worldToLocalMatrix * root).ToArray();

        // the skeleton of the file stands like the one of the game, so that the file itself looks right too
        Dictionary<string, Transform> rest = bones.ToDictionary(b => b.name), mine = new Dictionary<string, Transform>();
        foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
        {
            t.localScale = Vector3.one; if (!rest.TryGetValue(t.name, out Transform r)) { t.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); continue; }
            t.SetPositionAndRotation(prefab.transform.InverseTransformPoint(r.position), Quaternion.Inverse(prefab.transform.rotation) * r.rotation); mine[t.name] = t;
        }
        skin.bones = bones.Select(b => mine.TryGetValue(b.name, out Transform t) ? t : g.transform).ToArray(); if (mine.TryGetValue(game.rootBone.name, out Transform hips)) skin.rootBone = hips;
        skin.localBounds = game.localBounds; skin.sharedMaterials = game.sharedMaterials;
    }

    /// <summary>The object "Body". Blender may have given it another name: the largest skinned object of the file is the body then. The mesh
    /// keeps the name from the file, Pin needs it.</summary>
    private static SkinnedMeshRenderer BodyOf(GameObject g)
    {
        SkinnedMeshRenderer[] all = g.GetComponentsInChildren<SkinnedMeshRenderer>(true); SkinnedMeshRenderer body = all.FirstOrDefault(s => s.name == FighterModels.Body);
        if (body == null) body = all.OrderByDescending(s => s.sharedMesh.vertexCount).FirstOrDefault();
        if (body != null) body.name = FighterModels.Body;
        return body;
    }

    // the id that Unity gives to a mesh called "Body"; the prefabs of all the fighters point to it
    private const long BodyId = 2959467708922500008;
    private const int MeshClass = 43;

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string path in imported) if (path.StartsWith(Fighter.Folder) && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) Pin(path);
    }

    /// <summary>Unity makes the id of a mesh from its name in the file, so a renamed body is lost for the prefabs. The import settings give
    /// the new name the old id.</summary>
    private static void Pin(string path)
    {
        Mesh m = FighterModels.BodyIn(path); if (m == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out _, out long id) || id == BodyId) return;
        var mi = AssetImporter.GetAtPath(path); var so = new SerializedObject(mi); SerializedProperty table = so.FindProperty("m_InternalIDToNameTable");
        for (int i = table.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty old = table.GetArrayElementAtIndex(i); if (old.FindPropertyRelative("first.second").longValue != BodyId) continue;
            if (old.FindPropertyRelative("second").stringValue == m.name) { Debug.LogError($"{path}: the mesh \"{m.name}\" did not get the id of the body, the fighter will be invisible"); return; }
            table.DeleteArrayElementAtIndex(i);
        }
        table.arraySize++; SerializedProperty e = table.GetArrayElementAtIndex(table.arraySize - 1);
        e.FindPropertyRelative("first.first").intValue = MeshClass; e.FindPropertyRelative("first.second").longValue = BodyId; e.FindPropertyRelative("second").stringValue = m.name;
        so.ApplyModifiedPropertiesWithoutUndo(); mi.SaveAndReimport();
    }

    /// <summary>Points in metres from the soles of the fighter, one material unless the prefab has one for every material of the file, colours for the shade.</summary>
    private static void Fit(Mesh m, Matrix4x4 to, int materials)
    {
        if (!Same(to, Matrix4x4.identity))
        {
            Matrix4x4 turn = to.inverse.transpose; m.vertices = m.vertices.Select(v => to.MultiplyPoint3x4(v)).ToArray(); m.normals = m.normals.Select(n => turn.MultiplyVector(n).normalized).ToArray();
            m.tangents = m.tangents.Select(t => { Vector3 d = to.MultiplyVector(t).normalized; return new Vector4(d.x, d.y, d.z, t.w); }).ToArray();
        }
        if (m.subMeshCount > 1 && m.subMeshCount != materials) { int[] all = m.triangles; m.subMeshCount = 1; m.SetTriangles(all, 0); }
        if (m.colors32.Length == 0) m.colors32 = Enumerable.Repeat(new Color32(255, 255, 255, 255), m.vertexCount).ToArray();
        m.RecalculateBounds();
    }

    /// <summary>Adds a separate piece (ribbons, a belt) to the body. It gets the first material, the paint of the body.</summary>
    private static void Join(Mesh body, Mesh piece)
    {
        int n = body.vertexCount; Vector3[] normals = body.normals; Vector4[] tangents = body.tangents; Vector2[] uv = body.uv; Color32[] colors = body.colors32; BoneWeight[] weights = body.boneWeights; int[] triangles = body.GetTriangles(0);
        if (n + piece.vertexCount > 65535) body.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        body.vertices = body.vertices.Concat(piece.vertices).ToArray(); body.normals = normals.Concat(piece.normals).ToArray(); body.tangents = tangents.Concat(piece.tangents).ToArray();
        body.uv = uv.Concat(piece.uv).ToArray(); body.colors32 = colors.Concat(piece.colors32).ToArray(); body.boneWeights = weights.Concat(piece.boneWeights).ToArray();
        body.SetTriangles(triangles.Concat(piece.triangles.Select(i => i + n)).ToArray(), 0); body.RecalculateBounds();
    }

    /// <summary>Weights with the bone numbers of the prefab. Bones that the game does not have hand their points over to the parent.</summary>
    private void Weigh(SkinnedMeshRenderer skin, SkinnedMeshRenderer game)
    {
        var number = new Dictionary<string, int>(); for (int i = 0; i < game.bones.Length; i++) number[game.bones[i].name] = i; int hips = number[game.rootBone.name]; var unknown = new List<string>();
        int[] map = skin.bones.Select(b => { Transform t = b; while (t != null && !number.ContainsKey(t.name)) t = t.parent; if (t != b) unknown.Add(b.name); return t != null ? number[t.name] : hips; }).ToArray();
        if (unknown.Count > 0) context.LogImportWarning($"{assetPath}: the game has no such bones, their points go to the parent: {string.Join(", ", unknown)}");
        BoneWeight[] w = skin.sharedMesh.boneWeights; int loose = 0;
        for (int i = 0; i < w.Length; i++)
        {
            if (w[i].weight0 <= 0f) { loose++; w[i] = new BoneWeight { boneIndex0 = hips, weight0 = 1f }; continue; }
            w[i].boneIndex0 = map[w[i].boneIndex0]; w[i].boneIndex1 = map[w[i].boneIndex1]; w[i].boneIndex2 = map[w[i].boneIndex2]; w[i].boneIndex3 = map[w[i].boneIndex3];
        }
        skin.sharedMesh.boneWeights = w; if (loose > 0) context.LogImportWarning($"{assetPath}: {loose} points have no bone, they follow the hips");
    }

    private static bool Same(Matrix4x4 a, Matrix4x4 b) { for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-5f) return false; return true; }
}
