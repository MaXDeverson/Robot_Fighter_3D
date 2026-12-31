using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Writes the fighters to the project: model (FBX), avatar, pictures, material and a prefab with the skeleton for each of them.
/// Files that exist already keep their GUIDs, so nothing in the game loses its links.
/// </summary>
public static class FighterAssets
{
    /// <summary>The prefab with the graphics of a fighter.</summary>
    public static string PrefabOf(string name) => Fighter.Folder + name + "/" + name + ".prefab";

    /// <summary>"hero": can be seen close up in the menu, gets the full size on phones. The models are edited by hand in Blender now,
    /// so a fighter who has his FBX is built anew only with "overwrite", which throws away the edits of the model and of the pictures.</summary>
    public static string Save(Fighter f, bool hero, bool overwrite = false)
    {
        if (!overwrite && File.Exists(FighterModels.ModelOf(f.Name))) return f.Name + ": not saved, " + FighterModels.ModelOf(f.Name) + " may have edits from Blender (use overwrite)";
        string dir = Fighter.Folder + f.Name + "/", at = dir + f.Name; Directory.CreateDirectory(dir); Fighter.Baked b = f.Bake();
        File.WriteAllBytes(at + "_D.jpg", b.Colour.EncodeToJPG(94)); File.WriteAllBytes(at + "_N.png", FighterCanvas.ToTexture(f.Canvas.Normal, 1024, false, true).EncodeToPNG()); File.WriteAllBytes(at + "_M.png", b.Mask.EncodeToPNG());
        foreach (string end in new[] { "_D.jpg", "_N.png", "_M.png" }) Settings(at + end, hero ? "Kai" : "Brick", end); AssetDatabase.Refresh();
        Texture2D d = Import(at + "_D.jpg", TextureImporterType.Default, true, 2048, hero ? 2048 : 1024, TextureImporterFormat.ASTC_8x8), n = Import(at + "_N.png", TextureImporterType.NormalMap, false, 1024, 1024, TextureImporterFormat.ASTC_8x8), m = Import(at + "_M.png", TextureImporterType.Default, false, 1024, hero ? 1024 : 512, TextureImporterFormat.ASTC_8x8);

        Avatar avatar = Keep(b.Avatar, at + "_Avatar.asset"); b.Mat.SetTexture("_BaseMap", d); b.Mat.SetTexture("_BumpMap", n); b.Mat.SetTexture("_MaskMap", m); FighterZones.Dress(f, b.Mat, AssetDatabase.LoadAssetAtPath<Material>(at + ".mat")); Material mat = Keep(b.Mat, at + ".mat");

        var skin = b.Go.GetComponentInChildren<SkinnedMeshRenderer>(); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone4; skin.skinnedMotionVectors = false; b.Go.GetComponent<Animator>().avatar = avatar;
        ClothTails.Tail[] tails = Tails(b.Go); if (tails.Length > 0) b.Go.AddComponent<ClothTails>().Setup(tails);
        // the import of the model takes the skeleton from the prefab, the prefab takes the mesh from the model
        PrefabUtility.SaveAsPrefabAsset(b.Go, PrefabOf(f.Name)); skin.sharedMesh = FighterModels.Export(f.Name, b.Go); PrefabUtility.SaveAsPrefabAsset(b.Go, PrefabOf(f.Name)); Object.DestroyImmediate(b.Go); return b.Report + $"; tails {tails.Length}, files {Directory.GetFiles(dir).Where(x => !x.EndsWith(".meta")).Sum(x => new FileInfo(x).Length) / 1048576f:0.0} MB";
    }

    /// <summary>First bones of the chains that a recipe has added to the common skeleton.</summary>
    public static ClothTails.Tail[] Tails(GameObject go) => go.GetComponentsInChildren<Transform>().Where(t => t.parent != null && t.name.EndsWith("1") && t.childCount > 0 && FighterSkeleton.Common.Index(t.name) < 0).Select(Loose).ToArray();

    /// <summary>Hair is stiffer than cloth, a sash hangs from the hips.</summary>
    private static ClothTails.Tail Loose(Transform root)
    {
        string n = root.name; if (n.StartsWith("Tail")) return new ClothTails.Tail { Root = root, Stiffness = 90, Weight = 0.45f, Wind = 1.2f, Limit = 42 };
        if (n.StartsWith("Bow")) return new ClothTails.Tail { Root = root, Stiffness = 160, Weight = 0.3f, Wind = 1.5f, Limit = 40 }; if (n.StartsWith("Sash")) return new ClothTails.Tail { Root = root, Stiffness = 55, Weight = 0.7f, Wind = 2.2f, Limit = 48 };
        // a headband: with wider bends its ribbons went through the neck and lay across the face in every jump
        return new ClothTails.Tail { Root = root, Stiffness = 45, Weight = 0.5f, Wind = 3.2f, Limit = n.StartsWith("Ribbon") ? 32 : 58 };
    }

    /// <summary>A new picture starts with the import settings of a finished fighter, so that it is compressed only once.</summary>
    private static void Settings(string file, string like, string end)
    {
        string meta = Fighter.Folder + like + "/" + like + end + ".meta"; if (File.Exists(file + ".meta") || !File.Exists(meta)) return;
        File.WriteAllText(file + ".meta", System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(meta), "guid: [0-9a-f]{32}", "guid: " + GUID.Generate()));
    }

    private static T Keep<T>(T made, string path) where T : Object
    {
        var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { made.name = Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(made, path); return made; }
        EditorUtility.CopySerialized(made, old); old.name = Path.GetFileNameWithoutExtension(path); EditorUtility.SetDirty(old); return old;
    }

    private static Texture2D Import(string path, TextureImporterType type, bool colour, int size, int phone, TextureImporterFormat format)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.textureType = type; ti.sRGBTexture = colour; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = size; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.alphaIsTransparency = false;
        foreach (string p in new[] { "Android", "iPhone" }) { TextureImporterPlatformSettings s = ti.GetPlatformTextureSettings(p); s.overridden = true; s.maxTextureSize = phone; s.format = format; s.compressionQuality = 50; ti.SetPlatformTextureSettings(s); }
        if (EditorUtility.IsDirty(ti)) ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
