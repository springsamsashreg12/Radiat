using System;
using UnityEditor;
using UnityEngine;

namespace Radiat
{
    internal sealed class MenuTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool mascot = assetPath.StartsWith("Assets/Radiat/Resources/Radiat/Radik/", StringComparison.Ordinal);
            bool branding = assetPath.StartsWith("Assets/Radiat/Branding/", StringComparison.Ordinal);
            bool progress = assetPath.StartsWith("Assets/Radiat/Resources/Radiat/Progress/", StringComparison.Ordinal);
            bool menu = assetPath.StartsWith("Assets/Radiat/Resources/Radiat/Menu/", StringComparison.Ordinal);
            if (!mascot && !branding && !progress && !menu) return;

            var texture = (TextureImporter)assetImporter;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.mipmapEnabled = false;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.alphaIsTransparency = true;
            texture.filterMode = mascot || branding || progress && System.IO.Path.GetFileNameWithoutExtension(assetPath) is
                ("Signal" or "Practice" or "Preset" or "Optics" or "Secondary" or "Course" or "Equipment" or "Hundred" or "Array" or "RadikGuide" or "Independent" or "Assistant")
                ? FilterMode.Point : FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
