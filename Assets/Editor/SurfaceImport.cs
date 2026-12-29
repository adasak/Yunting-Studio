using UnityEditor;
using UnityEngine;

class SurfaceImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/YT/Surface/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Default;
        importer.textureShape=TextureImporterShape.Texture2D;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.sRGBTexture=!assetPath.Contains("nor_gl")&&!assetPath.EndsWith(".hdr");
        importer.filterMode=FilterMode.Trilinear;
        importer.anisoLevel=6;
        importer.mipmapEnabled=true;
        importer.maxTextureSize=assetPath.Contains("39915")?4096:2048;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.wrapMode=assetPath.Contains("36453")||assetPath.Contains("39915")||assetPath.Contains("931206")?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
    }
}
