using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class CompactBuild
{
    [MenuItem("云庭/构建 Windows 演示版",false,60)]
    public static void Windows()
    {
        StudioLayoutAuditWindow.VerifyAudit();
        // Revalidate a reused build cache if the texture profile changed.
        foreach(string id in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/YT/Surface"})){
            string path=AssetDatabase.GUIDToAssetPath(id);
            TextureImporter importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer!=null && CompactTextures.Configure(path,importer))importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
        WalkBuild.Windows();
    }
}

sealed class CompactTextures : AssetPostprocessor
{
    public override int GetPostprocessOrder(){return 900;}
    void OnPreprocessTexture()
    {
        if(assetPath.StartsWith("Assets/Resources/YT/Surface/",StringComparison.Ordinal))
            Configure(assetPath,(TextureImporter)assetImporter);
    }
    internal static bool Configure(string path,TextureImporter t)
    {
        string id=Path.GetFileNameWithoutExtension(path);
        bool hdr=path.EndsWith(".hdr",StringComparison.OrdinalIgnoreCase);
        bool normal=id.Contains("nor_gl");
        // Resizing to powers of two keeps the non-square paintings and linens
        // block-compressible. Their shader UVs are normalized.
        bool closeup=id=="walnut_veneer_diff_2k"||id=="rough_linen_diff_1k"||id=="marble_01_diff_1k";
        int maxDim=(hdr||id=="walnut_veneer_diff_2k" || id=="39915" || id=="36453"||id=="68450"||id=="69921")?2048:1024;
        TextureImporterFormat format=hdr?TextureImporterFormat.BC6H:
                                  normal||closeup?TextureImporterFormat.BC7:TextureImporterFormat.DXT1;
        var p=t.GetPlatformTextureSettings("Standalone");
        if(p.overridden && p.format==format && p.maxTextureSize==maxDim &&
           t.npotScale==TextureImporterNPOTScale.ToNearest && t.maxTextureSize==maxDim)
            return false;
        t.npotScale=TextureImporterNPOTScale.ToNearest;
        t.maxTextureSize=maxDim;
        p.name="Standalone";p.overridden=true;
        p.maxTextureSize=maxDim;p.format=format;
        p.textureCompression=TextureImporterCompression.CompressedHQ;
        p.compressionQuality=75;
        t.SetPlatformTextureSettings(p);
        return true;
    }
}
