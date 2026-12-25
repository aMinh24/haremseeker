using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HaremSeeker.Editor
{
    public static class VfxOptimizeCompareBuilder
    {
        private const string OutputPrefabDir = "Assets/Prefabs/VfxOptimizedSamples";
        private const string OutputScenePath = "Assets/Scenes/VfxOptimizeCompare.unity";
        private const string ReportPath = @"D:\RS\HaremSeeker\Logs\QA\VERIFY-PULL\vfx_optimize_report.txt";

        private static readonly (string DisplayName, string SrcPath, string DstPath)[] Targets =
        {
            (
                "Drawf Sword Slash 2",
                "Assets/Libraries/TuanAnh/Prefabs/280523/Drawf Sword Slash 2.prefab",
                OutputPrefabDir + "/Drawf Sword Slash 2_OPT.prefab"
            ),
            (
                "Elven High Mage Skill 2 (U-03)",
                "Assets/Libraries/TuanAnh/Prefabs/040323/Elven High Mage Skill 2.prefab",
                OutputPrefabDir + "/Elven High Mage Skill 2_OPT.prefab"
            ),
            (
                "Fairy Frog Skill 3 (U-80)",
                "Assets/Libraries/Hieu/FX Update 19_03/Fairy Frog Skill 3.prefab",
                OutputPrefabDir + "/Fairy Frog Skill 3_OPT.prefab"
            )
        };

        private static readonly Regex TrailingIndexRegex = new Regex(@"\s*\(\d+\)\s*$", RegexOptions.Compiled);

        [MenuItem("Tools/HaremSeeker/Build VFX Optimize Compare Scene")]
        public static void BuildAllBatch()
        {
            Directory.CreateDirectory(OutputPrefabDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            AssetDatabase.Refresh();

            var report = new StringBuilder();
            report.AppendLine("=== VFX Optimization Sample Report ===");
            report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine();

            var entries = new List<VfxCompareEntry>();

            foreach (var target in Targets)
            {
                var origPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(target.SrcPath);
                if (origPrefab == null)
                {
                    Debug.LogError($"[VfxOptimizeCompareBuilder] Missing source prefab: {target.SrcPath}");
                    report.AppendLine($"[MISSING] {target.DisplayName}: {target.SrcPath}");
                    continue;
                }

                float origMb = GetAssetFileSizeMb(target.SrcPath);
                var (origPs, origMaxP) = MeasurePrefabStats(origPrefab);

                var clone = (GameObject)PrefabUtility.InstantiatePrefab(origPrefab);
                PrefabUtility.UnpackPrefabInstance(clone, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                clone.name = Path.GetFileNameWithoutExtension(target.DstPath);
                clone.transform.position = Vector3.zero;

                var notes = OptimizePrefab(clone);

                var savedOpt = PrefabUtility.SaveAsPrefabAsset(clone, target.DstPath);
                UnityEngine.Object.DestroyImmediate(clone);
                AssetDatabase.ImportAsset(target.DstPath, ImportAssetOptions.ForceUpdate);

                float optMb = GetAssetFileSizeMb(target.DstPath);
                var (optPs, optMaxP) = MeasurePrefabStats(savedOpt);

                entries.Add(new VfxCompareEntry
                {
                    displayName = target.DisplayName,
                    originalPrefab = origPrefab,
                    optimizedPrefab = savedOpt,
                    originalSizeMb = origMb,
                    optimizedSizeMb = optMb,
                    originalPsCount = origPs,
                    optimizedPsCount = optPs,
                    originalMaxParticles = origMaxP,
                    optimizedMaxParticles = optMaxP
                });

                report.AppendLine($"--- {target.DisplayName} ---");
                report.AppendLine($"  Source   : {target.SrcPath}");
                report.AppendLine($"  Optimized: {target.DstPath}");
                report.AppendLine($"  Size     : {origMb:F2} MB -> {optMb:F2} MB ({Pct(origMb, optMb)})");
                report.AppendLine($"  PS Count : {origPs} -> {optPs} ({Pct(origPs, optPs)})");
                report.AppendLine($"  Sum MaxP : {origMaxP:N0} -> {optMaxP:N0} ({Pct(origMaxP, optMaxP)})");
                foreach (var n in notes) report.AppendLine($"  * {n}");
                report.AppendLine();
            }

            // Build comparison scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -20f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
            camGo.AddComponent<AudioListener>();

            // Thin center divider quad
            var divider = GameObject.CreatePrimitive(PrimitiveType.Quad);
            divider.name = "CenterDivider";
            UnityEngine.Object.DestroyImmediate(divider.GetComponent<Collider>());
            divider.transform.position = new Vector3(0f, 0f, 5f);
            divider.transform.localScale = new Vector3(0.04f, 14f, 1f);
            var divRenderer = divider.GetComponent<MeshRenderer>();
            if (divRenderer != null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    var mat = new Material(shader) { color = new Color(1f, 1f, 1f, 0.25f) };
                    divRenderer.sharedMaterial = mat;
                }
            }

            var ctrlGo = new GameObject("VfxCompareController");
            var ctrl = ctrlGo.AddComponent<VfxCompareController>();
            ctrl.entries = entries;
            ctrl.sideOffsetX = 5.5f;
            ctrl.autoLoop = true;
            ctrl.replayInterval = 4.0f;

            EditorSceneManager.SaveScene(scene, OutputScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            report.AppendLine($"Scene saved: {OutputScenePath}");
            File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
            Debug.Log("[VfxOptimizeCompareBuilder] Built comparison scene & optimized samples.\n" + report);
        }

        private static string Pct(float before, float after)
        {
            if (before <= 0.0001f) return "0%";
            float p = (1f - after / before) * 100f;
            return p >= 0f ? $"-{p:F1}%" : $"+{-p:F1}%";
        }

        private static float GetAssetFileSizeMb(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            return File.Exists(full) ? new FileInfo(full).Length / (1024f * 1024f) : 0f;
        }

        private static (int psCount, int sumMaxParticles) MeasurePrefabStats(GameObject prefab)
        {
            if (prefab == null) return (0, 0);
            var systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            int sum = 0;
            foreach (var ps in systems) sum += ps.main.maxParticles;
            return (systems.Length, sum);
        }

        private static List<string> OptimizePrefab(GameObject root)
        {
            var notes = new List<string>();

            // 1. Delete inactive GameObjects bottom-up
            int inactiveRemoved = RemoveInactiveBottomUp(root.transform);
            if (inactiveRemoved > 0) notes.Add($"Removed {inactiveRemoved} inactive GameObjects.");

            // 2. Delete Distortion objects (expensive opaque texture grabs under MSAA 4x)
            int distortionRemoved = RemoveByNameSubstring(root.transform, "distortion");
            if (distortionRemoved > 0) notes.Add($"Removed {distortionRemoved} Distortion GameObjects.");

            // 3. Merge duplicate sibling clusters at same quantized pose OR cap huge identical AoE stacks
            int mergedCount = MergeDuplicateClustersRecursive(root.transform, 0, 3);
            if (mergedCount > 0) notes.Add($"Merged/pruned {mergedCount} duplicate sibling VFX clusters.");

            // 4. Tight maxParticles clamping + ensure disabled heavy modules stay off
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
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
            notes.Add($"Clamped maxParticles on {clampedCount}/{systems.Length} remaining ParticleSystems (range 16..128).");
            return notes;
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

                // Phase B: huge spatially-spread identical-name clusters (> 6 copies at same depth)
                // Keep up to 6 evenly spaced representatives across the delay/order timeline to preserve AoE silhouette without 9x-18x overdraw.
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

            // Recurse into remaining children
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
    }
}
