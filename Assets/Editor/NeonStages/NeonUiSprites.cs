using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Import settings of the neon interface sprites: borders of the stretched ones, digits of the combo counter.</summary>
public static class NeonUiSprites
{
    public const string Dir = "Assets/Art/UI/Neon/";

    // left, bottom, right, top border in pixels
    private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "panel", new Vector4(76, 76, 76, 76) }, { "card", new Vector4(58, 58, 58, 58) }, { "card_selected", new Vector4(58, 58, 58, 58) },
        { "button_main", new Vector4(56, 56, 56, 56) }, { "button_alt", new Vector4(56, 56, 56, 56) }, { "button_buy", new Vector4(56, 56, 56, 56) },
        { "header", new Vector4(84, 0, 84, 0) }, { "hud_panel", new Vector4(70, 0, 70, 0) }, { "hud_tag", new Vector4(24, 0, 24, 0) },
        { "hud_bar_fill", new Vector4(30, 0, 30, 0) }, { "hud_bar_lag", new Vector4(30, 0, 30, 0) }, { "enemy_bar_fill", new Vector4(14, 0, 14, 0) },
        { "slider_bg", new Vector4(26, 0, 26, 0) }, { "slider_fill", new Vector4(20, 0, 20, 0) },
    };

    [MenuItem("Tools/Neon Stages/Import interface sprites")]
    public static void ImportAll()
    {
        foreach (string file in Directory.GetFiles(Dir, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            Borders.TryGetValue(name, out Vector4 border);
            ImportSprite(Dir + name + ".png", border, 1024);
        }
        foreach (string file in Directory.GetFiles(Dir + "Menu", "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            bool wide = name == "key_menu" || name == "bg_garage" || name == "bg_map";
            ImportSprite(Dir + "Menu/" + name + ".png", Vector4.zero, wide ? 2048 : name.StartsWith("level_") || name.StartsWith("face_") || name.StartsWith("mb_") ? 512 : 1024);
        }
    }

    public static Sprite Get(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        return sprite != null ? sprite : AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "Menu/" + name + ".png");
    }

    public static void ImportSprite(string path, Vector4 border, int size)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spriteBorder = border;
        ti.spritePixelsPerUnit = 100;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = size;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings);
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_5x5 });
        ti.SaveAndReimport();
    }
}
