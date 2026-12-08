#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Tự cấu hình ảnh trong Resources/Skin khi import: sprite nguyên tấm, không nén.
// Door_* có viền 9-slice để kéo dài cửa mà không méo góc bo.
public class SkinTextureImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Skin/")) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = 100;

        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteBorder = System.IO.Path.GetFileName(assetPath).StartsWith("Door_")
            ? new Vector4(64, 64, 64, 64)
            : Vector4.zero;
        ti.SetTextureSettings(settings);
    }
}
#endif
