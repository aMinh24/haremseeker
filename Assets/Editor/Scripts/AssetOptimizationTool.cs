using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace HaremSeeker.Editor
{
    public static class AssetOptimizationTool
    {
        private static readonly string[] ScanRoots =
        {
            "Assets/Images",
            "Assets/UI",
            "Assets/Effect VFX"
        };

        private static readonly (string Name, string Folder)[] AtlasTargets =
        {
            ("ResourceIcons", "Assets/Images/resourceIcons"),
            ("UnitAvatars", "Assets/Images/avatar/units"),
            ("BuildingIcons", "Assets/Images/CityBlock/BuildingImg"),
            ("CommonElements", "Assets/Images/Common")
        };

        private const string AtlasOutputDir = "Assets/UI/Atlases";
        private const string ReportPath = "Logs/QA/OPT-W3/texture_optimization_report.json";
        private const int MaxAllowedTextureSize = 2048;
        private const int MinCrunchDimension = 64;
        private const int CrunchQuality = 75;

        [Serializable]
        private sealed class OptimizationReport
        {
            public string unityVersion;
            public string spritePackerMode;
            public int scannedTextures;
            public int compressedUncompressedCount;
            public int clampedOversizedCount;
            public int disabledSpriteMipMapsCount;
            public int skippedCount;
            public int modifiedAssetCount;
            public List<string> compressedSamples = new List<string>();
            public List<string> clampedSamples = new List<string>();
            public List<string> atlasesGenerated = new List<string>();
            public List<string> modifiedPaths = new List<string>();
        }

        [MenuItem("Tools/HaremSeeker/Optimize Textures & Generate UI Atlases")]
        public static void RunFromMenu()
        {
            var report = ExecuteOptimization();
            Debug.Log(
                $"[AssetOptimizationTool] Done. Scanned={report.scannedTextures}, " +
                $"Compressed={report.compressedUncompressedCount}, Clamped>{MaxAllowedTextureSize}={report.clampedOversizedCount}, " +
                $"MipMapsDisabled={report.disabledSpriteMipMapsCount}, Atlases={report.atlasesGenerated.Count}.");
        }

        public static void RunBatchOptimization()
        {
            var report = ExecuteOptimization();
            Debug.Log(
                $"[AssetOptimizationTool] Batch done. Scanned={report.scannedTextures}, " +
                $"Compressed={report.compressedUncompressedCount}, Clamped>{MaxAllowedTextureSize}={report.clampedOversizedCount}, " +
                $"MipMapsDisabled={report.disabledSpriteMipMapsCount}, Modified={report.modifiedAssetCount}, " +
                $"Atlases={report.atlasesGenerated.Count}.");
        }

        private static OptimizationReport ExecuteOptimization()
        {
            var report = new OptimizationReport
            {
                unityVersion = Application.unityVersion,
                spritePackerMode = EditorSettings.spritePackerMode.ToString()
            };

            var existingRoots = ScanRoots.Where(AssetDatabase.IsValidFolder).ToArray();
            var guids = AssetDatabase.FindAssets("t:Texture2D", existingRoots);
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var modifiedPaths = new List<string>();

            AssetDatabase.StartAssetEditing();
            try
            {
                for (var i = 0; i < guids.Length; i++)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path) || !seenPaths.Add(path))
                    {
                        continue;
                    }

                    if (ShouldSkipPath(path))
                    {
                        report.skippedCount++;
                        continue;
                    }

                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                    {
                        report.skippedCount++;
                        continue;
                    }

                    report.scannedTextures++;
                    var dirty = false;

                    importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
                    var maxSrcDim = Math.Max(srcW, srcH);

                    // Rule 1: Compress uncompressed non-normal, non-LUT textures (>= 64px)
                    if (importer.textureType != TextureImporterType.NormalMap &&
                        importer.textureType != TextureImporterType.Lightmap &&
                        importer.textureCompression == TextureImporterCompression.Uncompressed &&
                        maxSrcDim >= MinCrunchDimension)
                    {
                        importer.textureCompression = TextureImporterCompression.Compressed;
                        importer.crunchedCompression = true;
                        importer.compressionQuality = CrunchQuality;
                        dirty = true;
                        report.compressedUncompressedCount++;
                        if (report.compressedSamples.Count < 30)
                        {
                            report.compressedSamples.Add($"{path} ({srcW}x{srcH})");
                        }
                    }

                    // Rule 2: Clamp oversized sources (>2048px)
                    if (maxSrcDim > MaxAllowedTextureSize && importer.maxTextureSize > MaxAllowedTextureSize)
                    {
                        importer.maxTextureSize = MaxAllowedTextureSize;
                        dirty = true;
                        report.clampedOversizedCount++;
                        if (report.clampedSamples.Count < 30)
                        {
                            report.clampedSamples.Add($"{path} ({srcW}x{srcH} -> max {MaxAllowedTextureSize})");
                        }
                    }

                    // Rule 3: Disable mipmaps on UI/2D Sprite textures
                    if (importer.textureType == TextureImporterType.Sprite && importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        dirty = true;
                        report.disabledSpriteMipMapsCount++;
                    }

                    if (dirty)
                    {
                        importer.SaveAndReimport();
                        modifiedPaths.Add(path);
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            report.modifiedAssetCount = modifiedPaths.Count;
            report.modifiedPaths = modifiedPaths;

            // Rule 4: Generate UI SpriteAtlas assets
            GenerateUiAtlases(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var reportFullPath = Path.GetFullPath(ReportPath);
            var reportDir = Path.GetDirectoryName(reportFullPath);
            if (!string.IsNullOrEmpty(reportDir))
            {
                Directory.CreateDirectory(reportDir);
            }
            File.WriteAllText(reportFullPath, JsonConvert.SerializeObject(report, Formatting.Indented));

            return report;
        }

        private static bool ShouldSkipPath(string assetPath)
        {
            var normalized = assetPath.Replace('\\', '/');
            if (normalized.StartsWith("Assets/Spines/", StringComparison.OrdinalIgnoreCase)) return true;
            if (normalized.IndexOf("/Spines/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (normalized.IndexOf("TextMesh Pro/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (normalized.IndexOf("/cursors/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static void GenerateUiAtlases(OptimizationReport report)
        {
            EnsureFolderExists(AtlasOutputDir);

            var useV2 = EditorSettings.spritePackerMode == SpritePackerMode.SpriteAtlasV2 ||
                        EditorSettings.spritePackerMode == SpritePackerMode.SpriteAtlasV2Build;

            var packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = false,
                padding = 4
            };

            var textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear
            };

            foreach (var (atlasName, sourceFolder) in AtlasTargets)
            {
                if (!AssetDatabase.IsValidFolder(sourceFolder))
                {
                    Debug.LogWarning($"[AssetOptimizationTool] Skipping missing folder: {sourceFolder}");
                    continue;
                }

                var folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(sourceFolder);
                if (folderObj == null)
                {
                    continue;
                }

                if (useV2)
                {
                    var atlasPath = $"{AtlasOutputDir}/{atlasName}.spriteatlasv2";
                    var atlasAsset = new SpriteAtlasAsset();
                    atlasAsset.Add(new[] { folderObj });
                    SpriteAtlasAsset.Save(atlasAsset, atlasPath);
                    AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);

                    var atlasImporter = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
                    if (atlasImporter != null)
                    {
                        atlasImporter.packingSettings = packingSettings;
                        atlasImporter.textureSettings = textureSettings;
                        atlasImporter.includeInBuild = true;
                        atlasImporter.SaveAndReimport();
                    }
                    report.atlasesGenerated.Add(atlasPath);
                }
                else
                {
                    var atlasPath = $"{AtlasOutputDir}/{atlasName}.spriteatlas";
                    var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                    if (atlas == null)
                    {
                        atlas = new SpriteAtlas();
                        AssetDatabase.CreateAsset(atlas, atlasPath);
                    }
                    var existingPackables = SpriteAtlasExtensions.GetPackables(atlas);
                    if (existingPackables != null && existingPackables.Length > 0)
                    {
                        SpriteAtlasExtensions.Remove(atlas, existingPackables);
                    }
                    SpriteAtlasExtensions.Add(atlas, new[] { folderObj });
                    SpriteAtlasExtensions.SetPackingSettings(atlas, packingSettings);
                    SpriteAtlasExtensions.SetTextureSettings(atlas, textureSettings);
                    SpriteAtlasExtensions.SetIncludeInBuild(atlas, true);
                    EditorUtility.SetDirty(atlas);
                    report.atlasesGenerated.Add(atlasPath);
                }
            }
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            var parts = folderPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
