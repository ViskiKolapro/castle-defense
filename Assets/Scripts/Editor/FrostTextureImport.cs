#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class FrostTextureImport : AssetPostprocessor
{
    internal static bool IsManagedPath(string path)
    {
        if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return false;
        string name=Path.GetFileNameWithoutExtension(path);
        return name.Equals("SupportPanoramas",StringComparison.OrdinalIgnoreCase)||
            FrostArt.ResourceKeys.Any(key=>string.Equals(Path.GetFileName(key),name,StringComparison.OrdinalIgnoreCase));
    }
    void OnPreprocessTexture()
    {
        if(!IsManagedPath(assetPath))return;
        var tex=(TextureImporter)assetImporter;
        tex.textureType=TextureImporterType.Default;
        tex.npotScale=TextureImporterNPOTScale.None;
        tex.mipmapEnabled=false;
        tex.alphaSource=TextureImporterAlphaSource.FromInput;
        tex.alphaIsTransparency=true;
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Bilinear;
        tex.maxTextureSize=4096;
        tex.textureCompression=TextureImporterCompression.Uncompressed;
        tex.isReadable=false;
        // Old imported platform overrides can otherwise resize the atlas in the EXE.
        if(tex.GetPlatformTextureSettings("Standalone").overridden)
            tex.ClearPlatformTextureSettings("Standalone");
    }
}
#endif
