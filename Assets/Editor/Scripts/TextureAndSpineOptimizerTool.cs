using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HaremSeeker.Editor
{
    public static class TextureAndSpineOptimizerTool
    {
        private const int MaxDiskDimension = 2048;
        private const int MinCompressionDimension = 16;
        private const string ReportPath = @"D:\RS\HaremSeeker\Logs\QA\VERIFY-PULL\texture_optimize_report.txt";

        private static readonly string[] DiskResizeRoots =
        {
            "Assets/Images",
            "Assets/Libraries/NhanThanh93/Spine Card"
        };

        private static readonly string[] PlatformNames =
        {
            "Standalone",
            "Android",
            "iPhone",
            "WebGL"
        };

        private static readonly Regex SecondaryPageRegex = new Regex(@"_([2-9]|\d{2,})\.png$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SmallVfxKeywordRegex = new Regex(@"(noise|glow|spark|flare|smoke|dust|particle|dot|soft|circle|beam|trail|ring|flash|ember|splash)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex BgKeywordRegex = new Regex(@"(/battlebg/|/bossbg/|/loading-screen/|/login ui/|/bg|background|backdrop|map_|lobby|bgr)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex UiSmallKeywordRegex = new Regex(@"(icon|avatar|item|btn|button|badge|frame)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private sealed class AtlasIndex
        {
            public HashSet<string> AtlasDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> ReferencedPngPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        [MenuItem("Tools/HaremSeeker/Optimize Textures And Spine Atlases")]
        public static void OptimizeTexturesBatch()
        {
            string reportDir = Path.GetDirectoryName(ReportPath);
            if (!string.IsNullOrEmpty(reportDir)) Directory.CreateDirectory(reportDir);

            var report = new StringBuilder();
            report.AppendLine("=== Texture & Spine Atlas Optimization Report ===");
            report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"QualitySettings.globalTextureMipmapLimit (untouched): {QualitySettings.globalTextureMipmapLimit}");
            report.AppendLine();

            var atlasIndex = BuildAtlasIndex();
            report.AppendLine($"Indexed Spine atlas directories: {atlasIndex.AtlasDirectories.Count}");
            report.AppendLine($"Indexed Spine atlas PNG refs   : {atlasIndex.ReferencedPngPaths.Count}");
            report.AppendLine();

            // Phase 1: Safe disk downscale of huge non-atlas, non-sliced, non-9-slice PNGs > 2048px
            report.AppendLine("--- Phase 1: Disk PNG Downscale (> 2048px, non-atlas only) ---");
            RunDiskPngDownscale(atlasIndex, report);
            report.AppendLine();

            // Phase 2: TextureImporter rules across Assets/
            report.AppendLine("--- Phase 2: TextureImporter Optimization ---");
            RunTextureImporterPass(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
            Debug.Log($"[TextureAndSpineOptimizerTool] Done. Report: {ReportPath}");
        }

        private static AtlasIndex BuildAtlasIndex()
        {
            var index = new AtlasIndex();
            string assetsFull = Path.GetFullPath(Application.dataPath);
            string projectRoot = Directory.GetParent(assetsFull)?.FullName ?? Path.GetFullPath(".");

            foreach (var pattern in new[] { "*.atlas.txt", "*.atlas" })
            {
                var files = Directory.GetFiles(assetsFull, pattern, SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    string relAtlas = ToAssetPath(file, projectRoot);
                    string dir = Path.GetDirectoryName(relAtlas)?.Replace('\\', '/') ?? string.Empty;
                    if (!string.IsNullOrEmpty(dir))
                    {
                        index.AtlasDirectories.Add(dir);
                    }

                    string content;
                    try
                    {
                        content = File.ReadAllText(file, Encoding.UTF8);
                    }
                    catch
                    {
                        continue;
                    }

                    foreach (var rawLine in content.Split('\n'))
                    {
                        string line = rawLine.Trim();
                        if (line.Length == 0 || !line.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                        string pngRel = string.IsNullOrEmpty(dir) ? line : $"{dir}/{line}".Replace('\\', '/');
                        index.ReferencedPngPaths.Add(pngRel);
                    }
                }
            }

            return index;
        }

        private static bool IsSpineOrAtlasTexture(string assetPath, AtlasIndex atlasIndex)
        {
            string norm = assetPath.Replace('\\', '/');
            if (norm.StartsWith("Assets/Spines/", StringComparison.OrdinalIgnoreCase)) return true;
            if (norm.IndexOf("/Spines/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (atlasIndex.ReferencedPngPaths.Contains(norm)) return true;

            string dir = Path.GetDirectoryName(norm)?.Replace('\\', '/') ?? string.Empty;
            if (atlasIndex.AtlasDirectories.Contains(dir)) return true;

            return false;
        }

        private static void RunDiskPngDownscale(AtlasIndex atlasIndex, StringBuilder report)
        {
            string assetsFull = Path.GetFullPath(Application.dataPath);
            string projectRoot = Directory.GetParent(assetsFull)?.FullName ?? Path.GetFullPath(".");
            int resizedCount = 0;
            int skippedAtlasCount = 0;
            int skippedSpriteMetaCount = 0;
            int failedCount = 0;
            long bytesBefore = 0;
            long bytesAfter = 0;

            var resizedLines = new List<string>();
            var skippedLines = new List<string>();
            var failedLines = new List<string>();
            var reimportPaths = new List<string>();

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var root in DiskResizeRoots)
            {
                string fullRoot = Path.GetFullPath(root);
                if (!Directory.Exists(fullRoot)) continue;

                var files = Directory.GetFiles(fullRoot, "*.png", SearchOption.AllDirectories);
                foreach (var fullFile in files)
                {
                    string assetPath = ToAssetPath(fullFile, projectRoot);
                    if (!seen.Add(assetPath)) continue;

                    if (!TryReadPngDimensions(fullFile, out int w, out int h)) continue;
                    int maxDim = Math.Max(w, h);
                    if (maxDim <= MaxDiskDimension) continue;

                    if (IsSpineOrAtlasTexture(assetPath, atlasIndex))
                    {
                        skippedAtlasCount++;
                        skippedLines.Add($"[SKIP_ATLAS] {w}x{h} | {assetPath}");
                        continue;
                    }

                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer != null)
                    {
                        if (importer.spriteImportMode == SpriteImportMode.Multiple)
                        {
                            skippedSpriteMetaCount++;
                            skippedLines.Add($"[SKIP_MULTIPLE_SPRITE] {w}x{h} | {assetPath}");
                            continue;
                        }
                        if (importer.spriteBorder != Vector4.zero)
                        {
                            skippedSpriteMetaCount++;
                            skippedLines.Add($"[SKIP_9SLICE] {w}x{h} border={importer.spriteBorder} | {assetPath}");
                            continue;
                        }
                    }

                    double scale = (double)MaxDiskDimension / maxDim;
                    int newW = Math.Max(1, (int)Math.Round(w * scale));
                    int newH = Math.Max(1, (int)Math.Round(h * scale));
                    long origLen = new FileInfo(fullFile).Length;

                    if (TryDownscalePngSafely(fullFile, w, h, newW, newH, out string methodUsed, out string err))
                    {
                        long newLen = new FileInfo(fullFile).Length;
                        bytesBefore += origLen;
                        bytesAfter += newLen;
                        resizedCount++;
                        reimportPaths.Add(assetPath);
                        resizedLines.Add(
                            $"[RESIZED:{methodUsed}] {w}x{h} -> {newW}x{newH} | " +
                            $"{origLen / (1024f * 1024f):F2}MB -> {newLen / (1024f * 1024f):F2}MB | {assetPath}");
                    }
                    else
                    {
                        failedCount++;
                        failedLines.Add($"[FAILED] {w}x{h} | {assetPath} | {err}");
                        Debug.LogWarning($"[TextureAndSpineOptimizerTool] Disk resize failed for {assetPath}: {err}");
                    }
                }
            }

            if (reimportPaths.Count > 0)
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var p in reimportPaths)
                    {
                        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }
                AssetDatabase.Refresh();
            }

            float mbBefore = bytesBefore / (1024f * 1024f);
            float mbAfter = bytesAfter / (1024f * 1024f);
            report.AppendLine($"Resized PNGs             : {resizedCount} ({mbBefore:F2} MB -> {mbAfter:F2} MB, saved {mbBefore - mbAfter:F2} MB)");
            report.AppendLine($"Skipped (Spine/atlas)    : {skippedAtlasCount}");
            report.AppendLine($"Skipped (Multiple/9slice): {skippedSpriteMetaCount}");
            report.AppendLine($"Failed                   : {failedCount}");
            foreach (var l in resizedLines) report.AppendLine("  " + l);
            foreach (var l in skippedLines) report.AppendLine("  " + l);
            foreach (var l in failedLines) report.AppendLine("  " + l);
        }

        private static bool TryDownscalePngSafely(
            string fullPath,
            int srcW,
            int srcH,
            int dstW,
            int dstH,
            out string methodUsed,
            out string error)
        {
            string tmpPath = fullPath + ".resize_tmp";
            try
            {
                if (File.Exists(tmpPath)) File.Delete(tmpPath);

                // Primary: Pure CPU alpha-weighted box filter via Unity ImageConversion (no GPU needed).
                if (TryDownscaleWithUnityCpu(fullPath, tmpPath, srcW, srcH, dstW, dstH))
                {
                    methodUsed = "CPU";
                }
                // Fallback: Windows PowerShell System.Drawing HighQualityBicubic (handles >16k/special PNGs under -nographics).
                else if (TryDownscaleWithPowerShellGdi(fullPath, tmpPath, dstW, dstH, out string psErr))
                {
                    methodUsed = "GDI+";
                }
                else
                {
                    methodUsed = "NONE";
                    error = $"UnityCPU and GDI+ fallback failed ({psErr})";
                    if (File.Exists(tmpPath)) File.Delete(tmpPath);
                    return false;
                }

                if (!File.Exists(tmpPath) || new FileInfo(tmpPath).Length == 0)
                {
                    error = "Output temp file missing or empty.";
                    if (File.Exists(tmpPath)) File.Delete(tmpPath);
                    return false;
                }

                if (!TryReadPngDimensions(tmpPath, out int checkW, out int checkH) || checkW != dstW || checkH != dstH)
                {
                    error = $"Output dimensions mismatch: expected {dstW}x{dstH}, got {checkW}x{checkH}";
                    File.Delete(tmpPath);
                    return false;
                }

                File.Copy(tmpPath, fullPath, true);
                File.Delete(tmpPath);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                methodUsed = "NONE";
                error = ex.Message;
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                return false;
            }
        }

        private static bool TryDownscaleWithUnityCpu(string srcPath, string dstPath, int expectedW, int expectedH, int dstW, int dstH)
        {
            Texture2D src = null;
            Texture2D dst = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(srcPath);
                src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(src, bytes, false)) return false;
                if (src.width != expectedW || src.height != expectedH) return false;

                Color32[] srcPixels = src.GetPixels32();
                int srcW = src.width;
                int srcH = src.height;
                Color32[] dstPixels = new Color32[dstW * dstH];

                double xScale = (double)srcW / dstW;
                double yScale = (double)srcH / dstH;

                for (int y = 0; y < dstH; y++)
                {
                    int y0 = Math.Max(0, Math.Min(srcH - 1, (int)Math.Floor(y * yScale)));
                    int y1 = Math.Max(y0 + 1, Math.Min(srcH, (int)Math.Ceiling((y + 1) * yScale)));
                    int dstRow = y * dstW;

                    for (int x = 0; x < dstW; x++)
                    {
                        int x0 = Math.Max(0, Math.Min(srcW - 1, (int)Math.Floor(x * xScale)));
                        int x1 = Math.Max(x0 + 1, Math.Min(srcW, (int)Math.Ceiling((x + 1) * xScale)));

                        double sumR = 0.0;
                        double sumG = 0.0;
                        double sumB = 0.0;
                        double sumA = 0.0;
                        int count = 0;

                        for (int sy = y0; sy < y1; sy++)
                        {
                            int srcRow = sy * srcW;
                            for (int sx = x0; sx < x1; sx++)
                            {
                                Color32 p = srcPixels[srcRow + sx];
                                double a = p.a;
                                sumR += p.r * a;
                                sumG += p.g * a;
                                sumB += p.b * a;
                                sumA += a;
                                count++;
                            }
                        }

                        if (sumA > 0.0 && count > 0)
                        {
                            byte r = (byte)Math.Max(0, Math.Min(255, Math.Round(sumR / sumA)));
                            byte g = (byte)Math.Max(0, Math.Min(255, Math.Round(sumG / sumA)));
                            byte b = (byte)Math.Max(0, Math.Min(255, Math.Round(sumB / sumA)));
                            byte a = (byte)Math.Max(0, Math.Min(255, Math.Round(sumA / count)));
                            dstPixels[dstRow + x] = new Color32(r, g, b, a);
                        }
                        else
                        {
                            dstPixels[dstRow + x] = new Color32(0, 0, 0, 0);
                        }
                    }
                }

                dst = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
                dst.SetPixels32(dstPixels);
                dst.Apply(false, false);
                byte[] outBytes = ImageConversion.EncodeToPNG(dst);
                if (outBytes == null || outBytes.Length == 0) return false;
                File.WriteAllBytes(dstPath, outBytes);

                if ((long)srcW * srcH > 40_000_000L)
                {
                    GC.Collect();
                }
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (src != null) UnityEngine.Object.DestroyImmediate(src);
                if (dst != null) UnityEngine.Object.DestroyImmediate(dst);
            }
        }

        private static bool TryDownscaleWithPowerShellGdi(string srcPath, string dstPath, int dstW, int dstH, out string error)
        {
            try
            {
                const string script =
                    "Add-Type -AssemblyName System.Drawing; " +
                    "$src = [System.Drawing.Image]::FromFile($env:HS_SRC); " +
                    "$dst = New-Object System.Drawing.Bitmap([int]$env:HS_W, [int]$env:HS_H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); " +
                    "$g = [System.Drawing.Graphics]::FromImage($dst); " +
                    "$g.Clear([System.Drawing.Color]::Transparent); " +
                    "$g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy; " +
                    "$g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality; " +
                    "$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic; " +
                    "$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality; " +
                    "$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality; " +
                    "$attrs = New-Object System.Drawing.Imaging.ImageAttributes; " +
                    "$attrs.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY); " +
                    "$rect = New-Object System.Drawing.Rectangle(0, 0, [int]$env:HS_W, [int]$env:HS_H); " +
                    "$g.DrawImage($src, $rect, 0, 0, $src.Width, $src.Height, [System.Drawing.GraphicsUnit]::Pixel, $attrs); " +
                    "$attrs.Dispose(); $g.Dispose(); $src.Dispose(); " +
                    "$dst.Save($env:HS_DST, [System.Drawing.Imaging.ImageFormat]::Png); " +
                    "$dst.Dispose();";

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -Command \"{script}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };
                psi.EnvironmentVariables["HS_SRC"] = srcPath;
                psi.EnvironmentVariables["HS_DST"] = dstPath;
                psi.EnvironmentVariables["HS_W"] = dstW.ToString();
                psi.EnvironmentVariables["HS_H"] = dstH.ToString();

                using (var proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        error = "Failed to start powershell.exe";
                        return false;
                    }
                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(120000);
                    if (proc.ExitCode != 0)
                    {
                        error = $"powershell exit {proc.ExitCode}: {stderr.Trim()}";
                        return false;
                    }
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool TryReadPngDimensions(string fullPath, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                using (var fs = File.OpenRead(fullPath))
                {
                    if (fs.Length < 24) return false;
                    byte[] header = new byte[24];
                    if (fs.Read(header, 0, 24) != 24) return false;
                    // Verify PNG signature
                    if (header[0] != 0x89 || header[1] != 0x50 || header[2] != 0x4E || header[3] != 0x47)
                        return false;
                    width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                    height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                    return width > 0 && height > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void RunTextureImporterPass(StringBuilder report)
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int scannedCount = 0;
            int skippedCount = 0;
            int modifiedCount = 0;
            int resizedCapCount = 0;
            int compressedCount = 0;
            int platformOverrideUpdatedCount = 0;
            var categoryCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var modifiedSamples = new List<string>();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(assetPath)) continue;
                    string norm = assetPath.Replace('\\', '/');
                    if (!seen.Add(norm)) continue;

                    if (ShouldSkipImporterPath(norm))
                    {
                        skippedCount++;
                        continue;
                    }

                    var importer = AssetImporter.GetAtPath(norm) as TextureImporter;
                    if (importer == null)
                    {
                        skippedCount++;
                        continue;
                    }

                    if (importer.textureType == TextureImporterType.NormalMap ||
                        importer.textureType == TextureImporterType.Lightmap ||
                        importer.textureType == TextureImporterType.Cursor ||
                        importer.textureType == TextureImporterType.Shadowmask ||
                        importer.textureType == TextureImporterType.DirectionalLightmap)
                    {
                        skippedCount++;
                        continue;
                    }

                    scannedCount++;
                    importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
                    int maxSrcDim = Math.Max(srcW, srcH);

                    int targetMax = ClassifyTargetMaxSize(norm, maxSrcDim, out string category);
                    bool dirty = false;
                    var changes = new List<string>();

                    if (targetMax > 0 && importer.maxTextureSize > targetMax)
                    {
                        changes.Add($"max {importer.maxTextureSize}->{targetMax}");
                        importer.maxTextureSize = targetMax;
                        resizedCapCount++;
                        dirty = true;
                    }

                    if (importer.textureCompression == TextureImporterCompression.Uncompressed &&
                        maxSrcDim >= MinCompressionDimension)
                    {
                        importer.textureCompression = TextureImporterCompression.Compressed;
                        changes.Add("Compressed");
                        compressedCount++;
                        dirty = true;
                    }

                    foreach (var plat in PlatformNames)
                    {
                        var ps = importer.GetPlatformTextureSettings(plat);
                        if (!ps.overridden) continue;
                        bool pDirty = false;
                        if (targetMax > 0 && ps.maxTextureSize > targetMax)
                        {
                            ps.maxTextureSize = targetMax;
                            pDirty = true;
                        }
                        if (ps.textureCompression == TextureImporterCompression.Uncompressed &&
                            maxSrcDim >= MinCompressionDimension)
                        {
                            ps.textureCompression = TextureImporterCompression.Compressed;
                            pDirty = true;
                        }
                        if (pDirty)
                        {
                            importer.SetPlatformTextureSettings(ps);
                            platformOverrideUpdatedCount++;
                            changes.Add($"{plat}Override");
                            dirty = true;
                        }
                    }

                    if (dirty)
                    {
                        importer.SaveAndReimport();
                        modifiedCount++;
                        categoryCounts[category] = categoryCounts.TryGetValue(category, out int c) ? c + 1 : 1;
                        if (modifiedSamples.Count < 80)
                        {
                            modifiedSamples.Add($"[{category}] {srcW}x{srcH} ({string.Join(", ", changes)}) | {norm}");
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            report.AppendLine($"Scanned Textures             : {scannedCount}");
            report.AppendLine($"Skipped Textures             : {skippedCount}");
            report.AppendLine($"Modified Textures            : {modifiedCount}");
            report.AppendLine($"  maxTextureSize Reduced     : {resizedCapCount}");
            report.AppendLine($"  Enabled Compression        : {compressedCount}");
            report.AppendLine($"  Platform Overrides Clamped : {platformOverrideUpdatedCount}");
            report.AppendLine();
            report.AppendLine("Modified by Category:");
            foreach (var kv in categoryCounts.OrderByDescending(x => x.Value))
            {
                report.AppendLine($"  {kv.Key,-32}: {kv.Value}");
            }
            report.AppendLine();
            report.AppendLine($"Sample Modified Textures (first {modifiedSamples.Count}):");
            foreach (var s in modifiedSamples) report.AppendLine("  " + s);
        }

        private static bool ShouldSkipImporterPath(string normPath)
        {
            if (normPath.IndexOf("TextMesh Pro/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (normPath.StartsWith("Assets/AddressableAssetsData/", StringComparison.OrdinalIgnoreCase)) return true;
            if (normPath.IndexOf("/AssetGroups/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (normPath.IndexOf("/cursors/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (normPath.EndsWith(".renderTexture", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static int ClassifyTargetMaxSize(string normPath, int maxSrcDim, out string category)
        {
            string fileName = Path.GetFileName(normPath);

            // 1. VFX / Particle textures -> 512 (256 for small noise/glow/particle sprites <= 512)
            bool isVfxPath =
                normPath.StartsWith("Assets/Effect VFX/", StringComparison.OrdinalIgnoreCase) ||
                normPath.IndexOf("/VFX_Textures/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.StartsWith("Assets/Spines/Effect/", StringComparison.OrdinalIgnoreCase) ||
                normPath.IndexOf("/Element VFX/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.IndexOf("/Sword slash VFX/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.IndexOf("/ParticleDistortTexture/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.IndexOf("/Particle Button/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.IndexOf("/Water Splash/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                normPath.IndexOf("/Saiyan Ki/", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isVfxPath || (maxSrcDim <= 512 && (fileName.IndexOf("noise", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                   fileName.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                if (maxSrcDim <= 512 && (SmallVfxKeywordRegex.IsMatch(normPath) ||
                                         normPath.IndexOf("/ParticleDistortTexture/", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    category = "VFX_Small_256";
                    return 256;
                }
                category = "VFX_512";
                return 512;
            }

            // 2. Spines/CharacterV2 secondary pages (_2.png, _3.png, _4.png, ...) -> 1024
            if (normPath.StartsWith("Assets/Spines/CharacterV2/", StringComparison.OrdinalIgnoreCase))
            {
                if (SecondaryPageRegex.IsMatch(fileName))
                {
                    category = "Spine_CharacterV2_Secondary_1024";
                    return 1024;
                }
                category = "Spine_CharacterV2_Primary_2048";
                return 2048;
            }

            // 3. Spines/Game -> 2048
            if (normPath.StartsWith("Assets/Spines/Game/", StringComparison.OrdinalIgnoreCase))
            {
                category = "Spine_Game_2048";
                return 2048;
            }

            // 4. Spine Card atlas (NhanThanh93)
            if (normPath.StartsWith("Assets/Libraries/NhanThanh93/Spine Card/", StringComparison.OrdinalIgnoreCase))
            {
                if (SecondaryPageRegex.IsMatch(fileName))
                {
                    category = "Spine_Card_Secondary_1024";
                    return 1024;
                }
                category = "Spine_Card_Primary_2048";
                return 2048;
            }

            // 4b. Spines/Building (BaseScene main hall & buildings must remain sharp; wide CivicCenter atlases need 4096)
            if (normPath.StartsWith("Assets/Spines/Building/", StringComparison.OrdinalIgnoreCase))
            {
                if (normPath.IndexOf("/CivicCenter/", StringComparison.OrdinalIgnoreCase) >= 0 && maxSrcDim > 2048 &&
                    (fileName.IndexOf("Nha Chinh lv1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     fileName.IndexOf("Nha Chinh Lv2", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    category = "Spine_Building_CivicWide_4096";
                    return 4096;
                }
                category = "Spine_Building_2048";
                return 2048;
            }

            // 5. Other Spines (Enemy, Terrain, Egg, Tutorial, Roguelike, SpawnableObjects, etc.) -> 1024
            if (normPath.StartsWith("Assets/Spines/", StringComparison.OrdinalIgnoreCase))
            {
                category = "Spine_Other_1024";
                return 1024;
            }

            // 6. Full-screen BG / Map / Loading -> 2048
            if (BgKeywordRegex.IsMatch(normPath) && !Regex.IsMatch(fileName, @"(icon|avatar|item|btn|button|badge)", RegexOptions.IgnoreCase))
            {
                category = "BG_Map_Loading_2048";
                return 2048;
            }

            // 7. Small UI icons / avatars / buttons / items / frames in Assets/Images
            if (normPath.StartsWith("Assets/Images/", StringComparison.OrdinalIgnoreCase))
            {
                if (maxSrcDim <= 512)
                {
                    category = "UI_Small_512";
                    return 512;
                }
                if (UiSmallKeywordRegex.IsMatch(normPath))
                {
                    if (maxSrcDim <= 1024)
                    {
                        category = "UI_Keyword_512";
                        return 512;
                    }
                    // Large popup frames / misnamed banner icons > 1024px stay sharp at 1024 instead of crushing to 512.
                    category = "UI_LargeFrameOrIcon_1024";
                    return 1024;
                }

                category = "Images_Default_2048";
                return 2048;
            }

            category = "Other_Default_2048";
            return 2048;
        }

        private static string ToAssetPath(string fullPath, string projectRoot)
        {
            string normFull = fullPath.Replace('\\', '/');
            string normRoot = projectRoot.Replace('\\', '/').TrimEnd('/') + "/";
            if (normFull.StartsWith(normRoot, StringComparison.OrdinalIgnoreCase))
            {
                return normFull.Substring(normRoot.Length);
            }
            return normFull;
        }
    }
}
