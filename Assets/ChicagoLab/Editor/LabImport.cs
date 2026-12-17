using UnityEditor;
using UnityEngine;

namespace Chicago.Lab.EditorTools
{
    /// <summary>Import settings for the lab's pictures: exact pixels, no mip maps, as ChicagoUnity imports its own.</summary>
    public class LabImport : AssetPostprocessor
    {
        const string Art = "Assets/ChicagoLab/Resources/Lab/";
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art)) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.filterMode = FilterMode.Bilinear;
            t.alphaIsTransparency = true;
            t.isReadable = false;
            t.maxTextureSize = 4096;
            // ChicagoUnity compresses its figure sheets (BC7); pixel art has to stay exact
            t.textureCompression = assetPath.Contains("/people/") || assetPath.Contains("/People0/") || assetPath.Contains("/People10/")
                ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
