using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace HaremSeeker.Editor
{
    public static class VfxAddressablesSyncTool
    {
        private const string MoveSrcPath = "Assets/Effect VFX/Resources_moved/Prefabs/Mushroom Vagabond Skill 3.prefab";
        private const string MoveDstPath = "Assets/Effect VFX/Prefabs/Mushroom Vagabond Skill 3.prefab";
        private const string DstFolder = "Assets/Effect VFX/Prefabs";

        private const string OldPrefix = "Assets/Effect VFX/Resources/Prefabs/";
        private const string NewPrefix = "Assets/Effect VFX/Prefabs/";

        private const string GameBattleEffectsGroupName = "GameResources-GameBattleEffects";
        private const string FxPrefabsGroupName = "GameResources-FxPrefabs";

        private const string GameResourcesCsPath = "Assets/Scripts/View/Scenes/Game/Modules/GameResources.cs";
        private const string ReportPath = @"D:\RS\HaremSeeker\Logs\QA\VERIFY-PULL\vfx_addressables_audit.txt";

        private static readonly (string AssetPath, string TargetGroup)[] RequiredVfxEntries =
        {
            // Note: curly apostrophe U+2019 in "Eldur’S"
            ("Assets/Libraries/Hieu/FX Update 19_03/Eldur\u2019S Servant Skill 2.prefab", GameBattleEffectsGroupName),
            ("Assets/Libraries/TuanAnh/Prefabs/Jungle Mammoth FX TieUp.prefab", FxPrefabsGroupName),
            (MoveDstPath, GameBattleEffectsGroupName)
        };

        private static readonly Regex QuotedAssetsPathRegex = new Regex("\"((?:Assets)/[^\"]+)\"", RegexOptions.Compiled);
        private static readonly Regex QuotedShortPrefabRegex = new Regex("\"(Prefabs/[^\"]+|Voodoo Trigger)\"", RegexOptions.Compiled);

        [MenuItem("Tools/HaremSeeker/Sync VFX Addressables")]
        public static void SyncAllBatch()
        {
            EnsureReportDir();
            var report = new StringBuilder();
            report.AppendLine("=== VFX Addressables Sync & Audit Report ===");
            report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine();

            // 1. Move Mushroom Vagabond Skill 3.prefab (+ .meta via AssetDatabase.MoveAsset)
            report.AppendLine("--- Step 1: Move Prefab ---");
            EnsureFolderExists(DstFolder);
            string srcFull = Path.GetFullPath(MoveSrcPath);
            string dstFull = Path.GetFullPath(MoveDstPath);

            if (File.Exists(srcFull) && !File.Exists(dstFull))
            {
                string moveError = AssetDatabase.MoveAsset(MoveSrcPath, MoveDstPath);
                if (!string.IsNullOrEmpty(moveError))
                {
                    report.AppendLine($"[ERROR] MoveAsset failed: {MoveSrcPath} -> {MoveDstPath} | {moveError}");
                    Debug.LogError($"[VfxAddressablesSyncTool] MoveAsset failed: {moveError}");
                }
                else
                {
                    report.AppendLine($"[MOVED] {MoveSrcPath} -> {MoveDstPath}");
                    Debug.Log($"[VfxAddressablesSyncTool] Moved {MoveSrcPath} -> {MoveDstPath}");
                }
            }
            else if (File.Exists(dstFull))
            {
                report.AppendLine($"[OK/ALREADY_AT_DST] {MoveDstPath}");
            }
            else
            {
                report.AppendLine($"[MISSING] Neither source nor destination exists: {MoveSrcPath} / {MoveDstPath}");
                Debug.LogWarning($"[VfxAddressablesSyncTool] Neither source nor destination exists: {MoveSrcPath}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            report.AppendLine();

            // 2. Load AddressableAssetSettings
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                const string msg = "[VfxAddressablesSyncTool] AddressableAssetSettingsDefaultObject.Settings is null!";
                Debug.LogError(msg);
                report.AppendLine(msg);
                File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
                return;
            }

            // Ensure target groups exist and use PackSeparately
            var groupCache = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
            foreach (var groupName in new[] { GameBattleEffectsGroupName, FxPrefabsGroupName })
            {
                var group = GetOrCreatePackSeparatelyGroup(settings, groupName, report);
                groupCache[groupName] = group;
            }

            // 3. Register/update the 3 required VFX entries with PackSeparately
            report.AppendLine();
            report.AppendLine("--- Step 2: Register/Verify Required VFX Entries ---");
            bool settingsChanged = false;
            foreach (var item in RequiredVfxEntries)
            {
                string full = Path.GetFullPath(item.AssetPath);
                if (!File.Exists(full))
                {
                    report.AppendLine($"[MISSING_ON_DISK] {item.AssetPath} (target group: {item.TargetGroup})");
                    Debug.LogWarning($"[VfxAddressablesSyncTool] Missing on disk: {item.AssetPath}");
                    continue;
                }

                string guid = AssetDatabase.AssetPathToGUID(item.AssetPath);
                if (string.IsNullOrEmpty(guid))
                {
                    AssetDatabase.ImportAsset(item.AssetPath, ImportAssetOptions.ForceSynchronousImport);
                    guid = AssetDatabase.AssetPathToGUID(item.AssetPath);
                }

                if (string.IsNullOrEmpty(guid))
                {
                    report.AppendLine($"[ERROR_NO_GUID] {item.AssetPath}");
                    continue;
                }

                var targetGroup = groupCache[item.TargetGroup];
                var existing = settings.FindAssetEntry(guid);
                string prevInfo = existing != null
                    ? $"{existing.parentGroup?.Name ?? "none"} | {existing.address}"
                    : "<none>";

                var entry = settings.CreateOrMoveEntry(guid, targetGroup, false, false);
                if (entry == null)
                {
                    report.AppendLine($"[ERROR_CREATE_ENTRY] {item.AssetPath} (GUID={guid})");
                    continue;
                }

                bool entryChanged = existing == null || existing.parentGroup != targetGroup || !string.Equals(entry.address, item.AssetPath, StringComparison.Ordinal);
                entry.SetAddress(item.AssetPath, false);
                if (entryChanged)
                {
                    EditorUtility.SetDirty(targetGroup);
                    if (existing?.parentGroup != null && existing.parentGroup != targetGroup)
                    {
                        EditorUtility.SetDirty(existing.parentGroup);
                    }
                    settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true, true);
                    settingsChanged = true;
                    report.AppendLine($"[REGISTERED] GUID={guid} | {prevInfo} -> {targetGroup.Name} | {item.AssetPath}");
                }
                else
                {
                    report.AppendLine($"[OK] GUID={guid} | {targetGroup.Name} | {item.AssetPath}");
                }
            }

            // 4. Normalize all entries starting with "Assets/Effect VFX/Resources/Prefabs/" -> "Assets/Effect VFX/Prefabs/"
            report.AppendLine();
            report.AppendLine("--- Step 3: Normalize Legacy VFX Prefab Addresses ---");
            int normalizedCount = 0;
            int mismatchCount = 0;
            var allEntries = new List<AddressableAssetEntry>();
            foreach (var group in settings.groups)
            {
                if (group == null) continue;
                allEntries.AddRange(group.entries);
            }

            foreach (var entry in allEntries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.address)) continue;
                if (!entry.address.StartsWith(OldPrefix, StringComparison.OrdinalIgnoreCase)) continue;

                string suffix = entry.address.Substring(OldPrefix.Length);
                if (string.IsNullOrEmpty(suffix)) continue;

                string normalizedAddr = NewPrefix + suffix;
                string diskPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                bool diskExists = !string.IsNullOrEmpty(diskPath) && File.Exists(Path.GetFullPath(diskPath));
                bool newPathExists = File.Exists(Path.GetFullPath(normalizedAddr));

                if (!newPathExists)
                {
                    mismatchCount++;
                    report.AppendLine($"[SKIP_DISK_MISMATCH] GUID={entry.guid} | Group={entry.parentGroup?.Name} | OldAddr={entry.address} | DiskPath={diskPath} (diskExists={diskExists}, newExists=false)");
                    Debug.LogWarning($"[VfxAddressablesSyncTool] Cannot normalize {entry.address} -> {normalizedAddr} (missing on disk)");
                    continue;
                }

                string oldAddr = entry.address;
                entry.SetAddress(normalizedAddr, false);
                if (entry.parentGroup != null)
                {
                    EditorUtility.SetDirty(entry.parentGroup);
                }
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true, true);
                settingsChanged = true;
                normalizedCount++;
                report.AppendLine($"[NORMALIZED] Group={entry.parentGroup?.Name} | {oldAddr} -> {normalizedAddr} (GUID={entry.guid}, diskMatch={string.Equals(diskPath, normalizedAddr, StringComparison.Ordinal)})");
            }
            report.AppendLine($"Normalized entries: {normalizedCount}, Skipped mismatches: {mismatchCount}");

            if (settingsChanged)
            {
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Audit every "Assets/..." path in GameResources.cs against both disk and Addressables
            report.AppendLine();
            report.AppendLine("--- Step 4: Audit GameResources.cs Against Disk & Addressables ---");
            AuditGameResources(settings, report);

            File.WriteAllText(ReportPath, report.ToString(), Encoding.UTF8);
            Debug.Log($"[VfxAddressablesSyncTool] Complete. Normalized={normalizedCount}, Mismatches={mismatchCount}. Report: {ReportPath}");
        }

        private static AddressableAssetGroup GetOrCreatePackSeparatelyGroup(
            AddressableAssetSettings settings,
            string groupName,
            StringBuilder report)
        {
            var group = settings.FindGroup(groupName);
            if (group == null)
            {
                group = settings.CreateGroup(
                    groupName,
                    false,
                    false,
                    true,
                    null,
                    typeof(BundledAssetGroupSchema),
                    typeof(ContentUpdateGroupSchema));
                report.AppendLine($"[GROUP_CREATED] {groupName}");
            }

            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema == null)
            {
                schema = group.AddSchema<BundledAssetGroupSchema>();
            }

            if (schema.BundleMode != BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
            {
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                EditorUtility.SetDirty(schema);
                EditorUtility.SetDirty(group);
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaModified, group, true, true);
                report.AppendLine($"[GROUP_SCHEMA_UPDATED] {groupName} -> PackSeparately");
            }
            else
            {
                report.AppendLine($"[GROUP_OK] {groupName} (PackSeparately)");
            }

            return group;
        }

        private static void AuditGameResources(AddressableAssetSettings settings, StringBuilder report)
        {
            string fullCsPath = Path.GetFullPath(GameResourcesCsPath);
            if (!File.Exists(fullCsPath))
            {
                report.AppendLine($"[ERROR] GameResources.cs not found at {fullCsPath}");
                return;
            }

            // Build lookup: address -> (groupName, guid, diskPath)
            var addrMap = new Dictionary<string, List<AddressableAssetEntry>>(StringComparer.Ordinal);
            var guidMap = new Dictionary<string, AddressableAssetEntry>(StringComparer.Ordinal);
            foreach (var group in settings.groups)
            {
                if (group == null) continue;
                foreach (var entry in group.entries)
                {
                    if (entry == null) continue;
                    if (!string.IsNullOrEmpty(entry.address))
                    {
                        if (!addrMap.TryGetValue(entry.address, out var list))
                        {
                            list = new List<AddressableAssetEntry>();
                            addrMap[entry.address] = list;
                        }
                        list.Add(entry);
                    }
                    if (!string.IsNullOrEmpty(entry.guid))
                    {
                        guidMap[entry.guid] = entry;
                    }
                }
            }

            string rawSource = File.ReadAllText(fullCsPath, Encoding.UTF8);
            string stripped = StripCSharpComments(rawSource);

            var assetPaths = new List<string>();
            var seenAssets = new HashSet<string>(StringComparer.Ordinal);
            foreach (System.Text.RegularExpressions.Match m in QuotedAssetsPathRegex.Matches(stripped))
            {
                string p = m.Groups[1].Value;
                if (seenAssets.Add(p)) assetPaths.Add(p);
            }

            var shortKeys = new List<string>();
            var seenShort = new HashSet<string>(StringComparer.Ordinal);
            foreach (System.Text.RegularExpressions.Match m in QuotedShortPrefabRegex.Matches(stripped))
            {
                string p = m.Groups[1].Value;
                if (seenShort.Add(p)) shortKeys.Add(p);
            }

            int okCount = 0;
            int missingDiskCount = 0;
            int missingAddrCount = 0;
            int mismatchGuidCount = 0;
            int duplicateAddrCount = 0;

            var issues = new List<string>();
            foreach (var p in assetPaths)
            {
                bool diskExists = File.Exists(Path.GetFullPath(p));
                bool addrExists = addrMap.TryGetValue(p, out var entries) && entries.Count > 0;
                bool dupAddr = entries != null && entries.Count > 1;
                string diskGuid = diskExists ? AssetDatabase.AssetPathToGUID(p) : string.Empty;

                if (!diskExists)
                {
                    missingDiskCount++;
                    string extra = !p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.GetFullPath(p + ".prefab"))
                        ? " (NOTE: omits .prefab; .prefab exists on disk)"
                        : string.Empty;
                    issues.Add($"[MISSING_DISK] addrExists={addrExists} | {p}{extra}");
                }

                if (!addrExists)
                {
                    missingAddrCount++;
                    string guidHint = (!string.IsNullOrEmpty(diskGuid) && guidMap.TryGetValue(diskGuid, out var byGuid))
                        ? $" (NOTE: GUID exists under address '{byGuid.address}' in {byGuid.parentGroup?.Name})"
                        : string.Empty;
                    issues.Add($"[MISSING_ADDR] diskExists={diskExists} | {p}{guidHint}");
                }
                else
                {
                    if (dupAddr)
                    {
                        duplicateAddrCount++;
                        string groups = string.Join(", ", entries.Select(e => e.parentGroup?.Name ?? "none"));
                        issues.Add($"[DUPLICATE_ADDR] count={entries.Count} groups=[{groups}] | {p}");
                    }

                    if (diskExists)
                    {
                        var first = entries[0];
                        string entryDiskPath = AssetDatabase.GUIDToAssetPath(first.guid);
                        if (!string.Equals(entryDiskPath, p, StringComparison.Ordinal))
                        {
                            mismatchGuidCount++;
                            issues.Add($"[GUID_PATH_MISMATCH] addr='{p}' points to GUID={first.guid} ('{entryDiskPath}')");
                        }
                    }
                }

                if (diskExists && addrExists && !dupAddr &&
                    string.Equals(AssetDatabase.GUIDToAssetPath(entries[0].guid), p, StringComparison.Ordinal))
                {
                    okCount++;
                }
            }

            report.AppendLine($"Unique 'Assets/...' paths audited: {assetPaths.Count}");
            report.AppendLine($"  Exact Disk+Addressables OK : {okCount}");
            report.AppendLine($"  Missing on Disk            : {missingDiskCount}");
            report.AppendLine($"  Missing in Addressables    : {missingAddrCount}");
            report.AppendLine($"  GUID/Path Mismatches       : {mismatchGuidCount}");
            report.AppendLine($"  Duplicate Addresses        : {duplicateAddrCount}");
            report.AppendLine();

            if (issues.Count > 0)
            {
                report.AppendLine("Issues:");
                foreach (var line in issues) report.AppendLine("  " + line);
            }
            else
            {
                report.AppendLine("All audited 'Assets/...' paths match Disk and Addressables 1:1.");
            }

            if (shortKeys.Count > 0)
            {
                report.AppendLine();
                report.AppendLine($"Non-'Assets/' keys remaining in GameResources.cs ({shortKeys.Count}):");
                foreach (var k in shortKeys)
                {
                    bool addrExists = addrMap.TryGetValue(k, out var list) && list.Count > 0;
                    string info = addrExists ? $"Addressables OK (group={list[0].parentGroup?.Name}, disk={AssetDatabase.GUIDToAssetPath(list[0].guid)})" : "NOT IN ADDRESSABLES";
                    report.AppendLine($"  {k} -> {info}");
                }
            }
        }

        private static string StripCSharpComments(string src)
        {
            var sb = new StringBuilder(src.Length);
            bool inString = false;
            bool inVerbatimString = false;
            bool inChar = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            for (int i = 0; i < src.Length; i++)
            {
                char c = src[i];
                char next = i + 1 < src.Length ? src[i + 1] : '\0';

                if (inLineComment)
                {
                    if (c == '\n')
                    {
                        inLineComment = false;
                        sb.Append('\n');
                    }
                    continue;
                }

                if (inBlockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        inBlockComment = false;
                        i++;
                    }
                    continue;
                }

                if (inString)
                {
                    sb.Append(c);
                    if (inVerbatimString)
                    {
                        if (c == '"' && next == '"')
                        {
                            sb.Append(next);
                            i++;
                        }
                        else if (c == '"')
                        {
                            inString = false;
                            inVerbatimString = false;
                        }
                    }
                    else
                    {
                        if (c == '\\' && i + 1 < src.Length)
                        {
                            sb.Append(next);
                            i++;
                        }
                        else if (c == '"')
                        {
                            inString = false;
                        }
                    }
                    continue;
                }

                if (inChar)
                {
                    sb.Append(c);
                    if (c == '\\' && i + 1 < src.Length)
                    {
                        sb.Append(next);
                        i++;
                    }
                    else if (c == '\'')
                    {
                        inChar = false;
                    }
                    continue;
                }

                if (c == '/' && next == '/')
                {
                    inLineComment = true;
                    i++;
                    continue;
                }

                if (c == '/' && next == '*')
                {
                    inBlockComment = true;
                    i++;
                    continue;
                }

                if (c == '@' && next == '"')
                {
                    inString = true;
                    inVerbatimString = true;
                    sb.Append(c);
                    sb.Append(next);
                    i++;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    sb.Append(c);
                    continue;
                }

                if (c == '\'')
                {
                    inChar = true;
                    sb.Append(c);
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        private static void EnsureReportDir()
        {
            string dir = Path.GetDirectoryName(ReportPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
