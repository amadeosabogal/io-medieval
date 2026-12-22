using UnityEditor;
using UnityEngine;

/// <summary>Importa los PNG de Resources/IoMedieval sin cambiar su tamaño ni su proporción (sin ajuste a potencia de 2).</summary>
public class IoMedievalImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/IoMedieval")) return;
        var ti = (TextureImporter)assetImporter;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.isReadable = false;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = assetPath.EndsWith("pasto.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
    }
}
