using UnityEditor;
using UnityEngine;

namespace WW1GrandStrategy.EditorTools
{
    /// <summary>
    /// Mengatur opsi impor tekstur secara otomatis agar:
    /// 1. ProvinceMap.png selalu Point-filtered, Uncompressed, Read/Write Enabled, ukuran penuh 4096.
    /// 2. VisualMap.png memakai ukuran penuh 4096 tanpa turun ke 2048 di platform Standalone.
    /// 3. Countryballs, Portraits, dan UI diimpor sebagai Sprite 2D beresolusi penuh dan tajam.
    /// </summary>
    public class WW1AssetImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            string path = assetPath.Replace('\\', '/');

            if (path.EndsWith("Assets/Art/Map/ProvinceMap.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                SetStandalonePlatform(importer, 4096, TextureImporterCompression.Uncompressed);
            }
            else if (path.EndsWith("Assets/Art/Map/VisualMap.png"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 100f;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.compressionQuality = 100;
                importer.maxTextureSize = 4096;
                SetStandalonePlatform(importer, 4096, TextureImporterCompression.CompressedHQ);
            }
            else if (path.StartsWith("Assets/Art/Countryballs/") ||
                     path.StartsWith("Assets/Art/Portraits/") ||
                     path.StartsWith("Assets/Art/UI/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
            }
        }

        private static void SetStandalonePlatform(TextureImporter importer, int maxSize, TextureImporterCompression compression)
        {
            var settings = importer.GetPlatformTextureSettings("Standalone");
            settings.name = "Standalone";
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.textureCompression = compression;
            settings.compressionQuality = 100;
            importer.SetPlatformTextureSettings(settings);
        }

        [MenuItem("WW1 Strategy/Reapply Art Import Settings")]
        public static void ReimportAllArt()
        {
            string[] folders =
            {
                "Assets/Art/Map",
                "Assets/Art/Countryballs",
                "Assets/Art/Portraits",
                "Assets/Art/UI"
            };
            foreach (string folder in folders)
            {
                string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                }
            }
            Debug.Log("[WW1AssetImportSettings] Seluruh pengaturan impor art (4096px peta & uncompressed sprites) telah diterapkan.");
        }
    }
}
