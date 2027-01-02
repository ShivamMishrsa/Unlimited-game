using UnityEditor;
using UnityEngine;

namespace Slidventure.EditorTools
{
    /// <summary>Reads Materials.png as eight pictures that lie on top of each other, made small for phones.</summary>
    sealed class MaterialsImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.EndsWith("/Materials.png")) return;
            var t = (TextureImporter)assetImporter;
            var s = new TextureImporterSettings();
            t.ReadTextureSettings(s);
            s.textureShape = TextureImporterShape.Texture2DArray;
            s.flipbookColumns = 2; s.flipbookRows = 4;
            s.sRGBTexture = false; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false;
            s.mipmapEnabled = true; s.readable = false; s.npotScale = TextureImporterNPOTScale.None;
            s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = 3;
            t.SetTextureSettings(s);
            foreach (var on in new[] { "Android", "iPhone", "Standalone" })
            {
                var p = t.GetPlatformTextureSettings(on);
                p.overridden = true; p.maxTextureSize = 2048;
                p.format = on == "Standalone" ? TextureImporterFormat.BC7 : TextureImporterFormat.ASTC_6x6;
                t.SetPlatformTextureSettings(p);
            }
        }
    }
}
