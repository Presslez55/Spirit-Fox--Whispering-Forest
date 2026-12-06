#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace TunaGame.Core.Editor
{
    /// <summary>
    /// Editor utilities for sprite import normalization, SpriteAtlas generation,
    /// asset inventory auditing, and build-readiness validation.
    /// </summary>
    public static class AssetPolishingTools
    {
        [MenuItem("Tuna Game/Polishing/1. Normalize All Sprite Import Settings")]
        public static void NormalizeSpriteImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            int updated = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.compressionQuality = 50;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;

                if (fileName.Contains("forest_bg") || fileName.StartsWith("bg_"))
                {
                    importer.maxTextureSize = 1024;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spritePixelsPerUnit = 100f;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }
                else if (fileName.StartsWith("platform_"))
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spritePixelsPerUnit = 128f;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }
                else if (fileName.StartsWith("enemy_"))
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spriteMeshType = SpriteMeshType.Tight;
                    settings.spritePixelsPerUnit = 270f;
                    settings.spritePivot = new Vector2(0.5f, 0.48f);
                }
                else if (fileName.StartsWith("fox_"))
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spriteMeshType = SpriteMeshType.Tight;
                    settings.spritePixelsPerUnit = 100f;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }
                else if (fileName == "prop_bush")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 160f;
                    settings.spritePivot = new Vector2(0.5f, 0.45f);
                }
                else if (fileName == "prop_portal")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 140f;
                    settings.spritePivot = new Vector2(0.5f, 0.22f);
                }
                else if (fileName == "prop_checkpoint")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 190f;
                    settings.spritePivot = new Vector2(0.5f, 0.25f);
                }
                else if (fileName == "prop_mushroom")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 220f;
                    settings.spritePivot = new Vector2(0.5f, 0.05f);
                }
                else if (fileName == "prop_lantern")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 190f;
                    settings.spritePivot = new Vector2(0.5f, 0.04f);
                }
                else if (fileName == "prop_ruin_pillar")
                {
                    importer.maxTextureSize = 512;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spritePixelsPerUnit = 180f;
                    settings.spritePivot = new Vector2(0.5f, 0.04f);
                }

                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[AssetPolishingTools] Normalized import settings for {updated} textures.");
        }

        [MenuItem("Tuna Game/Polishing/2. Build Sprite Atlas")]
        public static void BuildSpriteAtlas()
        {
            const string atlasDir = "Assets/Art/Atlases";
            const string atlasPath = atlasDir + "/TunaGame_Sprites.spriteatlas";
            if (!Directory.Exists(atlasDir)) Directory.CreateDirectory(atlasDir);

            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, atlasPath);
            }

            SpriteAtlasPackingSettings packSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                enableRotation = false,
                enableTightPacking = false,
                padding = 4
            };
            atlas.SetPackingSettings(packSettings);

            SpriteAtlasTextureSettings texSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear
            };
            atlas.SetTextureSettings(texSettings);

            Object spritesFolder = AssetDatabase.LoadAssetAtPath<Object>("Assets/Resources/Art/Sprites");
            if (spritesFolder != null)
            {
                atlas.Add(new[] { spritesFolder });
            }

            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AssetPolishingTools] Built SpriteAtlas at {atlasPath}");
        }

        [MenuItem("Tuna Game/Polishing/3. Export Asset Inventory Report")]
        public static void ExportAssetInventory()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("AssetName,Path,Width,Height,PPU,WrapMode,MaxSize,Status");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (tex == null || imp == null) continue;

                string status = imp.textureType == TextureImporterType.Sprite ? "OK" : "NeedsFix";
                csv.AppendLine($"{tex.name},{path},{tex.width},{tex.height},{imp.spritePixelsPerUnit},{imp.wrapMode},{imp.maxTextureSize},{status}");
            }

            string outPath = Path.Combine(Application.dataPath, "../AssetInventory.csv");
            File.WriteAllText(outPath, csv.ToString(), Encoding.UTF8);
            Debug.Log($"[AssetPolishingTools] Exported Asset Inventory to {outPath}");
        }
    }
}
#endif
