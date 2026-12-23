#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public sealed class EnemyTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Enemies/")||!assetPath.EndsWith(".png"))return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Default;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.mipmapEnabled=false;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency=true;
        importer.filterMode=FilterMode.Bilinear;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.maxTextureSize=1024;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.isReadable=false;
    }
}
#endif
