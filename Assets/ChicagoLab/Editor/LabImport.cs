using UnityEditor;
using UnityEngine;

namespace Chicago.Lab.EditorTools
{
    /// <summary>Import settings for the lab's pictures: exact pixels, no mip maps, as ChicagoUnity imports its own.</summary>
    public class LabImport : AssetPostprocessor
    {
        const string Art = "Assets/ChicagoLab/Resources/Lab/";
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art)) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            // the refined cars are painted at twice the game's density, so they need smaller copies for the game's zoom
            t.mipmapEnabled = assetPath.Contains("/Refined/");
            t.filterMode = t.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
            t.alphaIsTransparency = true;
            t.isReadable = false;
            t.maxTextureSize = 4096;
            // ChicagoUnity compresses its figure sheets (BC7); pixel art has to stay exact
            t.textureCompression = assetPath.Contains("/people/") || assetPath.Contains("/People0/") || assetPath.Contains("/People10/")
                ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
