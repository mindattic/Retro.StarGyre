using UnityEditor;
using UnityEngine;

namespace StarGyre.EditorTools
{
    /// <summary>Import settings for the generated sprite atlases (RSG-T90): crisp, mipmapped, uncompressed alpha edges.</summary>
    public sealed class SpriteImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Sprites/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = true;
            t.mipMapsPreserveCoverage = false;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 1;
            t.wrapMode = TextureWrapMode.Clamp;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
