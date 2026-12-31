using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Inspector of the material of a fighter: a tick and a colour for every piece of his clothes, below it the usual values.</summary>
public sealed class FighterMaterialGUI : ShaderGUI
{
    private const string On = "_RECOLOR";
    private static readonly string[] Hidden = FighterZones.Colours.Skip(1).Concat(new[] { "_ZoneMap", "_ZoneLightA", "_ZoneLightB" }).ToArray();

    public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
    {
        var mat = (Material)editor.target; EditorGUILayout.LabelField("Clothes", EditorStyles.boldLabel);
        if (mat.GetTexture("_ZoneMap") == null) EditorGUILayout.HelpBox("This fighter has no map of his clothes (_Z.png), his parts cannot be recoloured.", MessageType.Info);
        else
        {
            for (int p = 1; p < FighterZones.Colours.Length; p++) if (Light(mat, p) > 0) Part(editor, FindProperty(FighterZones.Colours[p], props));
            EditorGUILayout.HelpBox("Without a tick a part keeps its painted colour. For enemies in different colours duplicate the material and give the copy to the Body of the enemy's prefab.", MessageType.None);
        }
        EditorGUILayout.Space(); foreach (MaterialProperty p in props) if (!Hidden.Contains(p.name) && (p.propertyFlags & UnityEngine.Rendering.ShaderPropertyFlags.HideInInspector) == 0) editor.ShaderProperty(p, p.displayName);
        editor.RenderQueueField(); editor.EnableInstancingField();
    }

    // alpha of the colour: 0 = as painted, 1 = recoloured
    private static void Part(MaterialEditor editor, MaterialProperty p)
    {
        Color c = p.colorValue; Rect r = EditorGUILayout.GetControlRect(); MaterialEditor.BeginProperty(r, p); EditorGUI.showMixedValue = p.hasMixedValue; EditorGUI.BeginChangeCheck();
        bool on = EditorGUI.ToggleLeft(new Rect(r.x, r.y, EditorGUIUtility.labelWidth, r.height), p.displayName, c.a > 0.5f); bool ticked = EditorGUI.EndChangeCheck(); EditorGUI.BeginChangeCheck();
        Color n = EditorGUI.ColorField(new Rect(r.x + EditorGUIUtility.labelWidth, r.y, r.width - EditorGUIUtility.labelWidth, r.height), GUIContent.none, new Color(c.r, c.g, c.b, 1), true, false, false); bool picked = EditorGUI.EndChangeCheck(); EditorGUI.showMixedValue = false; MaterialEditor.EndProperty();
        if (!ticked && !picked) return; editor.RegisterPropertyChangeUndo(p.displayName); n.a = picked || on ? 1 : 0; p.colorValue = n; foreach (Object o in p.targets) Keyword((Material)o);
    }

    private static float Light(Material m, int part) => part <= 4 ? m.GetVector("_ZoneLightA")[part - 1] : m.GetVector("_ZoneLightB")[part - 5];

    /// <summary>The shader looks into the map only when some part has a colour of its own.</summary>
    public static void Keyword(Material m) { if (FighterZones.Colours.Skip(1).Any(c => m.GetColor(c).a > 0)) m.EnableKeyword(On); else m.DisableKeyword(On); }
    public override void ValidateMaterial(Material m) => Keyword(m);
}
