using UnityEditor;
public class NatureTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Nature/Textures")) return;
        var importer=(TextureImporter)assetImporter;
        importer.maxTextureSize=1024;
        importer.anisoLevel=4;
        importer.mipmapEnabled=true;
        if(assetPath.Contains("_nor_")) importer.textureType=TextureImporterType.NormalMap;
    }
}
