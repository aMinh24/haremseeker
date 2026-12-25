using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.Editor
{
    public static class VfxBatchOptimizerTool
    {
        private static readonly string[] VfxScanFolders =
        {
            "Assets/Effect VFX",
            "Assets/Libraries/TuanAnh/Prefabs",
            "Assets/Libraries/Hieu"
        };

        private const string GameResourcesCsPath = "Assets/Scripts/View/Scenes/Game/Modules/GameResources.cs";
        private const string SkipSamplesPrefix = "Assets/Prefabs/VfxOptimizedSamples";
        private const string SkipCellPrefabsPrefix = "Assets/Prefabs/Game/Cell";
        private const string ReportPath = @"D:\RS\HaremSeeker\Logs\QA\VERIFY-PULL\vfx_batch_optimize_report.txt";

        private static readonly Regex TrailingIndexRegex = new Regex(@"\s*\(\d+\)\s*$", RegexOptions.Compiled);
        private static readonly Regex QuotedPrefabPathRegex = new Regex("\"(Assets/[^\"]+\\.prefab)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private sealed class PrefabOptimizationStats
        {
            public string path;
            public long origBytes;
            public long optBytes;
            public int origPs;
            public int optPs;
            public int origMaxP;
            public int optMaxP;
            public int inactiveRemoved;
            public int distortionRemoved;
            public int clustersMerged;
            public int clampedCount;
            public bool saved;
        }

        [MenuItem("Tools/HaremSeeker/Batch Optimize All VFX Prefabs")]
        public static void OptimizeAllVfxBatch()
        {
            string reportDir = Path.GetDirectoryName(ReportPath);
            if (!string.IsNullOrEmpty(reportDir)) Directory.CreateDirectory(reportDir);

            var targets = CollectTargetPrefabs();
            var report = new StringBuilder();
            report.AppendLine("=== Batch VFX Optimization Report (In-Place) ===");
            report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"Candidate Prefabs Collected: {targets.Count}");
            report.AppendLine();

            int processedCount = 0;
            int modifiedCount = 0;
            int skippedNoPsCount = 0;
            int skippedNonVfxCount = 0;
            int failedCount = 0;
            int guidMismatchCount = 0;

            long totalOrigBytes = 0;
            long totalOptBytes = 0;
            long totalOrigPs = 0;
            long totalOptPs = 0;
            long totalOrigMaxP = 0;
            long totalOptMaxP = 0;

            int totalInactiveRemoved = 0;
            int totalDistortionRemoved = 0;
            int totalClustersMerged = 0;
            int totalClamped = 0;

            var results = new List<PrefabOptimizationStats>();
            var errors = new List<string>();
            var skipped = new List<string>();

            foreach (var assetPath in targets)
            {
                if (ShouldSkipPath(assetPath, out string skipReason))
                {
                    skippedNonVfxCount++;
                    skipped.Add($"{assetPath} ({skipReason})");
                    continue;
                }

                string fullPath = Path.GetFullPath(assetPath);
                if (!File.Exists(fullPath))
                {
                    skipped.Add($"{assetPath} (missing-on-disk)");
                    continue;
                }

                string guidBefore = AssetDatabase.AssetPathToGUID(assetPath);
                long origBytes = new FileInfo(fullPath).Length;

                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(assetPath);
                    if (root == null)
                    {
                        failedCount++;
                        errors.Add($"LoadPrefabContents returned null: {assetPath}");
                        continue;
                    }

                    var origSystems = root.GetComponentsInChildren<ParticleSystem>(true);
                    if (origSystems.Length == 0)
                    {
                        skippedNoPsCount++;
                        skipped.Add($"{assetPath} (no-ParticleSystem)");
                        continue;
                    }

                    int origPs = origSystems.Length;
                    int origMaxP = 0;
                    foreach (var ps in origSystems) origMaxP += ps.main.maxParticles;

                    // Unpack nested prefab instances inside the loaded contents so DestroyImmediate works cleanly.
                    // We only call SaveAsPrefabAsset if an optimization actually modifies the prefab.
                    UnpackNestedPrefabs(root.transform);

                    var stats = new PrefabOptimizationStats
                    {
                        path = assetPath,
                        origBytes = origBytes,
                        origPs = origPs,
                        origMaxP = origMaxP
                    };

                    // 1. Delete inactive GameObjects bottom-up
                    stats.inactiveRemoved = RemoveInactiveBottomUp(root.transform);

                    // 2. Delete Distortion objects (expensive opaque texture grabs under MSAA 4x)
                    stats.distortionRemoved = RemoveByNameSubstring(root.transform, "distortion");

                    // 3. Merge duplicate sibling clusters at same quantized pose OR cap huge identical AoE stacks > 5
                    stats.clustersMerged = MergeDuplicateClustersRecursive(root.transform, 0, 3);

                    // 4. Tight maxParticles clamping (16..128) based on rate*life + bursts * 1.5f
                    var remainingSystems = root.GetComponentsInChildren<ParticleSystem>(true);
                    stats.clampedCount = ClampMaxParticles(remainingSystems);

                    bool changed = stats.inactiveRemoved > 0 ||
                                   stats.distortionRemoved > 0 ||
                                   stats.clustersMerged > 0 ||
                                   stats.clampedCount > 0;

                    stats.optPs = remainingSystems.Length;
                    int optMaxP = 0;
                    foreach (var ps in remainingSystems) optMaxP += ps.main.maxParticles;
                    stats.optMaxP = optMaxP;

                    if (changed)
                    {
                        bool saved;
                        PrefabUtility.SaveAsPrefabAsset(root, assetPath, out saved);
                        stats.saved = saved;
                        if (!saved)
                        {
                            failedCount++;
                            errors.Add($"SaveAsPrefabAsset returned false: {assetPath}");
                            continue;
                        }

                        string guidAfter = AssetDatabase.AssetPathToGUID(assetPath);
                        if (!string.Equals(guidBefore, guidAfter, StringComparison.Ordinal))
                        {
                            guidMismatchCount++;
                            errors.Add($"GUID changed for {assetPath}: {guidBefore} -> {guidAfter}");
                        }

                        stats.optBytes = new FileInfo(fullPath).Length;
                        modifiedCount++;
                    }
                    else
                    {
                        stats.optBytes = origBytes;
                    }

                    processedCount++;
                    totalOrigBytes += stats.origBytes;
                    totalOptBytes += stats.optBytes;
                    totalOrigPs += stats.origPs;
                    totalOptPs += stats.optPs;
                    totalOrigMaxP += stats.origMaxP;
                    totalOptMaxP += stats.optMaxP;

                    totalInactiveRemoved += stats.inactiveRemoved;
                    totalDistortionRemoved += stats.distortionRemoved;
                    totalClustersMerged += stats.clustersMerged;
                    totalClamped += stats.clampedCount;

                    results.Add(stats);
                }
                catch (Exception ex)
                {
                    failedCount++;
                    errors.Add($"{assetPath}: {ex.Message}");
                    Debug.LogError($"[VfxBatchOptimizerTool] Failed on {assetPath}: {ex}");
                }
                finally
                {
                    if (root != null)
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            float origMb = totalOrigBytes / (1024f * 1024f);
            float optMb = totalOptBytes / (1024f * 1024f);

            report.AppendLine("=== Summary ===");
            report.AppendLine($"Processed VFX Prefabs : {processedCount}");
            report.AppendLine($"Modified & Saved      : {modifiedCount}");
            report.AppendLine($"Unchanged             : {processedCount - modifiedCount}");
            report.AppendLine($"Skipped (non-VFX path): {skippedNonVfxCount}");
            report.AppendLine($"Skipped (0 PS)        : {skippedNoPsCount}");
            report.AppendLine($"Failed                : {failedCount}");
            report.AppendLine($"GUID Mismatches       : {guidMismatchCount}");
            report.AppendLine();
            report.AppendLine($"Total File Size (MB)  : {origMb:F2} MB -> {optMb:F2} MB ({Pct(origMb, optMb)})");
            report.AppendLine($"Total ParticleSystems : {totalOrigPs:N0} -> {totalOptPs:N0} ({Pct(totalOrigPs, totalOptPs)})");
            report.AppendLine($"Total Sum maxParticles: {totalOrigMaxP:N0} -> {totalOptMaxP:N0} ({Pct(totalOrigMaxP, totalOptMaxP)})");
            report.AppendLine();
            report.AppendLine($"Inactive GOs Removed  : {totalInactiveRemoved:N0}");
            report.AppendLine($"Distortion GOs Removed: {totalDistortionRemoved:N0}");
            report.AppendLine($"Clusters Merged/Pruned: {totalClustersMerged:N0}");
            report.AppendLine($"PS maxParticles Clamp : {totalClamped:N0}");
            report.AppendLine();

            if (errors.Count > 0)
            {
                report.AppendLine($"=== Errors ({errors.Count}) ===");
                foreach (var e in errors) report.AppendLine("  " + e);
                report.AppendLine();
            }

            report.AppendLine("=== Modified Prefabs (sorted by maxParticles saved) ===");
            foreach (var r in results.Where(x => x.saved).OrderByDescending(x => x.origMaxP - x.optMaxP))
            {
                float rOrigMb = r.origBytes / (1024f * 1024f);
                float rOptMb = r.optBytes / (1024f * 1024f);
                report.AppendLine(
                    $"{r.path} | Size {rOrigMb:F2}->{rOptMb:F2}MB ({Pct(rOrigMb, rOptMb)}) | " +
                    $"PS {r.origPs}->{r.optPs} ({Pct(r.origPs, r.optPs)}) | " +
                    $"MaxP {r.origMaxP}->{r.optMaxP} ({Pct(r.origMaxP, r.optMaxP)}) | " +
                    $"inactive={r.inactiveRemoved}, distort={r.distortionRemoved}, merged={r.clustersMerged}, clamped={r.clampedCount}");
            }

            if (skipped.Count > 0)
            {
                report.AppendLine();
                report.AppendLine($"=== Skipped ({skipped.Count}) ===");
                foreach (var s in skipped) report.AppendLine("  " + s);
            }

            File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
            Debug.Log(
                $"[VfxBatchOptimizerTool] Done. Processed={processedCount}, Modified={modifiedCount}, Failed={failedCount}, " +
                $"Size {origMb:F2}->{optMb:F2}MB ({Pct(origMb, optMb)}), " +
                $"PS {totalOrigPs}->{totalOptPs} ({Pct(totalOrigPs, totalOptPs)}), " +
                $"MaxP {totalOrigMaxP}->{totalOptMaxP} ({Pct(totalOrigMaxP, totalOptMaxP)}). Report: {ReportPath}");
        }

        private static List<string> CollectTargetPrefabs()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();

            var validFolders = VfxScanFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (validFolders.Length > 0)
            {
                var guids = AssetDatabase.FindAssets("t:Prefab", validFolders);
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path) &&
                        path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) &&
                        seen.Add(path.Replace('\\', '/')))
                    {
                        list.Add(path.Replace('\\', '/'));
                    }
                }
            }

            string fullCs = Path.GetFullPath(GameResourcesCsPath);
            if (File.Exists(fullCs))
            {
                string source = File.ReadAllText(fullCs, Encoding.UTF8);
                foreach (System.Text.RegularExpressions.Match m in QuotedPrefabPathRegex.Matches(source))
                {
                    string p = m.Groups[1].Value.Replace('\\', '/');
                    if (seen.Add(p))
                    {
                        list.Add(p);
                    }
                }
            }

            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static bool ShouldSkipPath(string assetPath, out string reason)
        {
            string norm = assetPath.Replace('\\', '/');
            if (!norm.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                reason = "not-a-prefab";
                return true;
            }
            if (norm.StartsWith(SkipSamplesPrefix, StringComparison.OrdinalIgnoreCase))
            {
                reason = "vfx-optimized-samples";
                return true;
            }
            if (norm.StartsWith(SkipCellPrefabsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                reason = "non-vfx-cell-spawnable";
                return true;
            }
            if (norm.StartsWith("Assets/Spines/", StringComparison.OrdinalIgnoreCase))
            {
                reason = "spine-prefab";
                return true;
            }
            reason = null;
            return false;
        }

        private static void UnpackNestedPrefabs(Transform node)
        {
            for (int i = 0; i < node.childCount; i++)
            {
                var child = node.GetChild(i);
                if (PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                {
                    PrefabUtility.UnpackPrefabInstance(
                        child.gameObject,
                        PrefabUnpackMode.Completely,
                        InteractionMode.AutomatedAction);
                }
                UnpackNestedPrefabs(child);
            }
        }

        private static int ClampMaxParticles(ParticleSystem[] systems)
        {
            int clampedCount = 0;
            foreach (var ps in systems)
            {
                var main = ps.main;
                var emission = ps.emission;

                float life = Mathf.Max(0.1f, GetCurveMax(main.startLifetime));
                float rate = emission.enabled ? GetCurveMax(emission.rateOverTime) : 0f;
                float expected = rate * life;

                if (emission.enabled && emission.burstCount > 0)
                {
                    var bursts = new ParticleSystem.Burst[emission.burstCount];
                    emission.GetBursts(bursts);
                    foreach (var b in bursts)
                    {
                        float burstCount = Mathf.Max(b.maxCount, GetCurveMax(b.count));
                        int cycles = b.cycleCount > 0 ? b.cycleCount : 1;
                        expected += burstCount * cycles;
                    }
                }

                int desiredMax = Mathf.Clamp(Mathf.CeilToInt(expected * 1.5f), 16, 128);
                if (desiredMax < main.maxParticles)
                {
                    main.maxParticles = desiredMax;
                    clampedCount++;
                }
            }
            return clampedCount;
        }

        private static int RemoveInactiveBottomUp(Transform node)
        {
            int removed = 0;
            for (int i = node.childCount - 1; i >= 0; i--)
            {
                var child = node.GetChild(i);
                if (!child.gameObject.activeSelf)
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                    removed++;
                }
                else
                {
                    removed += RemoveInactiveBottomUp(child);
                }
            }
            return removed;
        }

        private static int RemoveByNameSubstring(Transform node, string keywordLower)
        {
            int removed = 0;
            for (int i = node.childCount - 1; i >= 0; i--)
            {
                var child = node.GetChild(i);
                if (child.name.ToLowerInvariant().Contains(keywordLower))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                    removed++;
                }
                else
                {
                    removed += RemoveByNameSubstring(child, keywordLower);
                }
            }
            return removed;
        }

        private static string NormalizeBaseName(string name)
        {
            return TrailingIndexRegex.Replace(name.Trim(), string.Empty).Trim();
        }

        private static string QuantizeKey(Transform tf)
        {
            var baseName = NormalizeBaseName(tf.name);
            var p = tf.localPosition;
            var e = tf.localEulerAngles;
            int px = Mathf.RoundToInt(p.x / 0.15f);
            int py = Mathf.RoundToInt(p.y / 0.15f);
            int pz = Mathf.RoundToInt(p.z / 0.15f);
            int rx = Mathf.RoundToInt(e.x / 5f);
            int ry = Mathf.RoundToInt(e.y / 5f);
            int rz = Mathf.RoundToInt(e.z / 5f);
            int psCount = tf.GetComponentsInChildren<ParticleSystem>(true).Length;
            return $"{baseName}|{px},{py},{pz}|{rx},{ry},{rz}|{psCount}";
        }

        private static int MergeDuplicateClustersRecursive(Transform parent, int depth, int maxDepth)
        {
            if (depth > maxDepth) return 0;
            int removed = 0;

            if (parent.childCount > 1)
            {
                // Phase A: exact same pose duplicates -> merge bursts into earliest representative
                var poseGroups = new Dictionary<string, List<Transform>>();
                for (int i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    string key = QuantizeKey(child);
                    if (!poseGroups.TryGetValue(key, out var list))
                    {
                        list = new List<Transform>();
                        poseGroups[key] = list;
                    }
                    list.Add(child);
                }

                var toDestroy = new List<GameObject>();
                foreach (var kv in poseGroups)
                {
                    if (kv.Value.Count <= 1) continue;
                    var sorted = kv.Value.OrderBy(GetEarliestDelay).ToList();
                    var rep = sorted[0];
                    for (int i = 1; i < sorted.Count; i++)
                    {
                        MergeBurstsIntoRepresentative(rep, sorted[i]);
                        toDestroy.Add(sorted[i].gameObject);
                    }
                }

                foreach (var go in toDestroy)
                {
                    if (go != null)
                    {
                        UnityEngine.Object.DestroyImmediate(go);
                        removed++;
                    }
                }

                // Phase B: huge spatially-spread identical-name clusters (> 5 copies at same depth)
                var nameGroups = new Dictionary<string, List<Transform>>();
                for (int i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    string key = $"{NormalizeBaseName(child.name)}|{child.GetComponentsInChildren<ParticleSystem>(true).Length}";
                    if (!nameGroups.TryGetValue(key, out var list))
                    {
                        list = new List<Transform>();
                        nameGroups[key] = list;
                    }
                    list.Add(child);
                }

                var pruned = new List<GameObject>();
                const int maxSpreadCopies = 5;
                foreach (var kv in nameGroups)
                {
                    if (kv.Value.Count <= maxSpreadCopies) continue;
                    var ordered = kv.Value.OrderBy(GetEarliestDelay).ToList();
                    var keepIndices = new HashSet<int>();
                    for (int k = 0; k < maxSpreadCopies; k++)
                    {
                        int idx = Mathf.RoundToInt(k * (ordered.Count - 1f) / (maxSpreadCopies - 1f));
                        keepIndices.Add(idx);
                    }
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        if (!keepIndices.Contains(i))
                        {
                            pruned.Add(ordered[i].gameObject);
                        }
                    }
                }

                foreach (var go in pruned)
                {
                    if (go != null)
                    {
                        UnityEngine.Object.DestroyImmediate(go);
                        removed++;
                    }
                }
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                removed += MergeDuplicateClustersRecursive(parent.GetChild(i), depth + 1, maxDepth);
            }

            return removed;
        }

        private static float GetEarliestDelay(Transform root)
        {
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            if (systems.Length == 0) return 0f;
            float min = float.MaxValue;
            foreach (var ps in systems)
            {
                float d = GetCurveMax(ps.main.startDelay);
                if (d < min) min = d;
            }
            return min == float.MaxValue ? 0f : min;
        }

        private static void MergeBurstsIntoRepresentative(Transform rep, Transform dup)
        {
            var repSystems = rep.GetComponentsInChildren<ParticleSystem>(true);
            var dupSystems = dup.GetComponentsInChildren<ParticleSystem>(true);
            int count = Mathf.Min(repSystems.Length, dupSystems.Length);

            for (int i = 0; i < count; i++)
            {
                var rPs = repSystems[i];
                var dPs = dupSystems[i];
                if (rPs == null || dPs == null) continue;

                var rMain = rPs.main;
                var dMain = dPs.main;
                var rEm = rPs.emission;
                var dEm = dPs.emission;
                if (!dEm.enabled || dEm.burstCount <= 0) continue;

                float rDelay = GetCurveMax(rMain.startDelay);
                float dDelay = GetCurveMax(dMain.startDelay);
                float shift = Mathf.Max(0f, dDelay - rDelay);

                var merged = new List<ParticleSystem.Burst>();
                if (rEm.burstCount > 0)
                {
                    var existing = new ParticleSystem.Burst[rEm.burstCount];
                    rEm.GetBursts(existing);
                    merged.AddRange(existing);
                }

                var extra = new ParticleSystem.Burst[dEm.burstCount];
                dEm.GetBursts(extra);
                float maxBurstTime = rMain.duration;
                foreach (var b in extra)
                {
                    var shifted = b;
                    shifted.time = Mathf.Max(0f, b.time + shift);
                    if (shifted.time + 0.05f > maxBurstTime) maxBurstTime = shifted.time + 0.1f;
                    merged.Add(shifted);
                }

                if (maxBurstTime > rMain.duration && !rPs.isPlaying)
                {
                    rMain.duration = maxBurstTime;
                }
                rEm.enabled = true;
                rEm.SetBursts(merged.ToArray());
            }
        }

        private static float GetCurveMax(ParticleSystem.MinMaxCurve curve)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    return curve.constant;
                case ParticleSystemCurveMode.TwoConstants:
                    return Mathf.Max(curve.constantMin, curve.constantMax);
                default:
                    return curve.curveMultiplier;
            }
        }

        private static string Pct(float before, float after)
        {
            if (before <= 0.0001f) return "0%";
            float p = (1f - after / before) * 100f;
            return p >= 0f ? $"-{p:F1}%" : $"+{-p:F1}%";
        }
    }
}
