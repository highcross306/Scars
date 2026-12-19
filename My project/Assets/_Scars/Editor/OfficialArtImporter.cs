using UnityEditor;
using UnityEngine;

namespace Scars.Editor
{
    // Resources/Official · Resources/UIPackage 아래 그림은 항상 Sprite (2D and UI)로 들인다
    // (.meta가 빠지거나 다시 만들어져도 Resources.Load<Sprite>가 실패하지 않게)
    public class OfficialArtImporter : AssetPostprocessor
    {
        const string OfficialRoot = "Assets/_Scars/Resources/Official/";
        const string PackageRoot = "Assets/_Scars/Resources/UIPackage/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(OfficialRoot) && !assetPath.StartsWith(PackageRoot)) return;
            var importer = (TextureImporter)assetImporter;
            if (importer.textureType == TextureImporterType.Sprite) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
        }
    }
}
