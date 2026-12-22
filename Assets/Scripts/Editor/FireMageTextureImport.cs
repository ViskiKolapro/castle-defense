#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Applies only to the four new files. Original hero sprites are untouched.
public sealed class FireMageTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/FireMage/",System.StringComparison.Ordinal) ||
           !assetPath.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase))return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Default;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency=true;
        importer.mipmapEnabled=false;
        importer.maxTextureSize=2048;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.filterMode=FilterMode.Bilinear;
        importer.wrapMode=TextureWrapMode.Clamp;
    }
}
#endif
