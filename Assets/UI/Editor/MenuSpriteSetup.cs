using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes the generated menu sprites (Assets/UI/Sprite/Menu) usable right after a pull: sets them to
/// Sprite type, no compression / mipmaps, and gives buttons, panels, sliders and bars their 9-slice borders.
/// Runs automatically for textures that aren't Sprites yet. Tools > UI > Fix Menu Sprites re-applies it to all of them.
/// </summary>
public static class MenuSpriteSetup
{
    private const string Folder = "Assets/UI/Sprite/Menu";

    [InitializeOnLoadMethod]
    private static void AutoFix()
    {
        EditorApplication.delayCall += () => FixAll(false);
    }

    [MenuItem("Tools/UI/Fix Menu Sprites")]
    private static void FixMenu()
    {
        FixAll(true);
    }

    private static void FixAll(bool force)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!AssetDatabase.IsValidFolder(Folder)) return;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (!force && importer.textureType == TextureImporterType.Sprite) continue;

            Apply(importer, path);
            importer.SaveAndReimport();
        }
    }

    private static void Apply(TextureImporter importer, string path)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;

        float b = BorderFor(System.IO.Path.GetFileNameWithoutExtension(path));
        importer.spriteBorder = b > 0f ? new Vector4(b, b, b, b) : Vector4.zero;
    }

    // 9-slice border in pixels (left = bottom = right = top).
    private static float BorderFor(string name)
    {
        switch (name)
        {
            case "button_normal":
            case "button_hover":
            case "button_pressed":
            case "button_disabled": return 24f;
            case "panel": return 44f;
            case "slider_track":
            case "slider_fill": return 12f;
            case "bar_bg":
            case "bar_fill": return 14f;
            default: return 0f;
        }
    }
}
