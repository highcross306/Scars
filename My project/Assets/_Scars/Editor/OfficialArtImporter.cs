using UnityEditor;
using UnityEngine;

namespace Scars.Editor
{
    // Art/Official · Art/UIPackage 아래 그림은 항상 Sprite (2D and UI)로 들인다
    // (.meta가 빠지거나 다시 만들어져도 테마·데이터의 Sprite 연결이 끊기지 않게)
    public class OfficialArtImporter : AssetPostprocessor
    {
        const string OfficialRoot = "Assets/_Scars/Art/Official/";
        const string PackageRoot = "Assets/_Scars/Art/UIPackage/";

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
