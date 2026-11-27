using UnityEditor;
using UnityEngine;

namespace WW1GrandStrategy.EditorTools
{
    /// <summary>
    /// Mengatur opsi impor tekstur secara otomatis agar:
    /// 1. ProvinceMap.png selalu Point-filtered, Uncompressed, dan Read/Write Enabled (lookup RGB presisi 100%).
    /// 2. VisualMap.png beresolusi penuh 4096 tanpa pecah.
    /// 3. Countryballs, Portraits, dan UI diimpor sebagai Sprite 2D siap pakai.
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
            }
            else if (path.EndsWith("Assets/Art/Map/VisualMap.png"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 100f;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize = 4096;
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
            }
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
            Debug.Log("[WW1AssetImportSettings] Seluruh pengaturan impor art telah diterapkan.");
        }
    }
}
