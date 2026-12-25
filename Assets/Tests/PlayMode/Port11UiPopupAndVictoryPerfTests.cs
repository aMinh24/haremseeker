using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    [Category("Port11")]
    public sealed class Port11UiPopupAndVictoryPerfTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";

        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;
        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.15f;

        private const string OutputDir = "Logs/QA/UI-OPT";
        private const string ReportPath = OutputDir + "/ui_popup_benchmark.json";

        private static readonly string[] RealSaveFilesToBackup =
        {
            "offline_state.json",
            "private_storage.json",
            "public_storage.json",
            "action_history.json",
            "campaign_data.json",
            "roguelike_state.json",
            "tower_state.json",
            "wave_state.json"
        };

        private sealed class PopupTimingSample
        {
            public double openActivateMs;
            public double openPeakFrameMs;
            public double closeDurationMs;
            public double closePeakFrameMs;
            public int backdropPoolCount;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            var modalCtrlType = PlayModeTestHarness.FindType("ModalController");
            if (modalCtrlType != null)
            {
                TrySetStaticMember(modalCtrlType, "EnableModalBlur", false);
            }
            yield return null;
        }

        private static string Fmt(double value) => value.ToString("0.000", CultureInfo.InvariantCulture);

        private static bool TrySetStaticMember(Type type, string name, object value)
        {
            if (type == null) return false;
            var prop = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return true;
            }
            var field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return true;
            }
            return false;
        }

        private static object GetFieldOrProperty(object instance, string name)
        {
            if (instance == null) return null;
            var type = instance.GetType();
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) return field.GetValue(instance);
            var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(instance);
            return null;
        }

        private static Dictionary<string, byte[]> BackupRealSaveFiles(Type storageType)
        {
            if (storageType == null) return null;
            object defaultStorage = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
            string realSaveDir = defaultStorage != null
                ? PlayModeTestHarness.GetMemberValue(defaultStorage, "BaseDirectory")?.ToString()
                : null;
            if (string.IsNullOrEmpty(realSaveDir)) return null;

            var backup = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < RealSaveFilesToBackup.Length; i++)
            {
                string fullPath = Path.Combine(realSaveDir, RealSaveFilesToBackup[i]);
                backup[fullPath] = File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
            }
            return backup;
        }

        private static void RestoreFiles(Dictionary<string, byte[]> backup)
        {
            if (backup == null) return;
            foreach (var kv in backup)
            {
                try
                {
                    if (kv.Value == null)
                    {
                        if (File.Exists(kv.Key)) File.Delete(kv.Key);
                    }
                    else
                    {
                        string parent = Path.GetDirectoryName(kv.Key);
                        if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                        File.WriteAllBytes(kv.Key, kv.Value);
                    }
                }
                catch
                {
                    // Best-effort restore.
                }
            }
        }

        private static IEnumerator BootIntoBaseScene(Type gqlType)
        {
            object gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
            if (gqlInstance == null)
            {
                var splashOp = SceneManager.LoadSceneAsync(SplashSceneName, LoadSceneMode.Single);
                while (!splashOp.isDone) yield return null;
                yield return PlayModeTestHarness.WaitUntilOrTimeout(
                    () => SceneManager.GetActiveScene().name == BaseSceneName &&
                          PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance") != null,
                    30f,
                    "SplashScene to boot into BaseScene");
                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
            }
            else if (SceneManager.GetActiveScene().name != BaseSceneName)
            {
                var baseOp = SceneManager.LoadSceneAsync(BaseSceneName, LoadSceneMode.Single);
                while (!baseOp.isDone) yield return null;
                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
            }

            bool authOk = false;
            yield return PlayModeTestHarness.AwaitTask(
                PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null }),
                15f,
                r => authOk = r is bool b && b);
            Assert.IsTrue(authOk, "Offline InitAuth failed.");
            yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
        }

        private static void EnsureOutputDir()
        {
            var fullDir = PlayModeTestHarness.ResolveProjectRelativePath(OutputDir);
            if (!Directory.Exists(fullDir))
            {
                Directory.CreateDirectory(fullDir);
            }
        }

        private static void AuditAndCapture(string label, string relativePath)
        {
            int pinkMaterials = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> diags);
            Assert.AreEqual(0, pinkMaterials, $"Pink materials detected on {label}:\n{string.Join("\n", diags.Take(20))}");

            EnsureOutputDir();
            var fullPath = PlayModeTestHarness.ResolveProjectRelativePath(relativePath);
            var stats = PlayModeTestHarness.CaptureActiveScenePng(fullPath, CaptureWidth, CaptureHeight);
            Debug.Log($"[PORT-11] {label} capture: {stats}");
            Assert.IsTrue(stats.success, $"Screenshot failed for {label}: {stats.error}");
            Assert.LessOrEqual(stats.pinkPixelRatio, MaxPinkPixelRatio, $"Pink pixels in {label}: {stats.pinkPixelRatio:P4}");
            Assert.Greater(stats.nonBlackRatio, MinNonBlackRatio, $"Frame too dark for {label}: {stats.nonBlackRatio:P2}");
            Assert.IsFalse(stats.isSolidColor, $"Frame is solid color for {label}");
        }

        private static bool HasOpeningModal(object modalCtrl)
        {
            if (modalCtrl == null) return false;
            var val = GetFieldOrProperty(modalCtrl, "HasOpeningModal");
            return val is bool b && b;
        }

        private static GameObject FindActiveModalInstance(object modalCtrl, GameObject expectedPrefab)
        {
            if (modalCtrl == null || expectedPrefab == null) return null;
            var list = GetFieldOrProperty(modalCtrl, "OpeningModalConfigs") as IList;
            if (list == null || list.Count == 0) return null;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var cfg = list[i];
                if (cfg == null) continue;
                var prefab = GetFieldOrProperty(cfg, "prefab") as GameObject;
                if (!ReferenceEquals(prefab, expectedPrefab)) continue;
                var instance = GetFieldOrProperty(cfg, "modalInstance") as GameObject;
                if (instance != null && instance.activeInHierarchy)
                {
                    return instance;
                }
            }
            return null;
        }

        private static int ReadBackdropPoolCount(object modalCtrl)
        {
            if (modalCtrl == null) return 0;
            var val = GetFieldOrProperty(modalCtrl, "BackdropPoolCount");
            return val != null ? Convert.ToInt32(val) : 0;
        }

        private static IEnumerator CloseModalAndWait(object modalCtrl, float settleSeconds = 0.25f)
        {
            if (modalCtrl != null && HasOpeningModal(modalCtrl))
            {
                GameObject topInstance = FindTopActiveModalInstance(modalCtrl);
                PlayModeTestHarness.InvokeMethod(modalCtrl, "CloseModal", new object[] { topInstance, null, false });
                yield return PlayModeTestHarness.WaitUntilOrTimeout(
                    () => topInstance == null,
                    10f,
                    "Modal close and destroy");
                // Clear any background tutorial popup that opened underneath during the sweep step.
                if (HasOpeningModal(modalCtrl))
                {
                    PlayModeTestHarness.InvokeMethod(modalCtrl, "CleanUp");
                }
            }
            if (settleSeconds > 0f)
            {
                yield return PlayModeTestHarness.WaitSecondsRealtime(settleSeconds);
            }
        }

        private static GameObject FindTopActiveModalInstance(object modalCtrl)
        {
            if (modalCtrl == null) return null;
            var list = GetFieldOrProperty(modalCtrl, "OpeningModalConfigs") as IList;
            if (list == null || list.Count == 0) return null;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var cfg = list[i];
                if (cfg == null) continue;
                var instance = GetFieldOrProperty(cfg, "modalInstance") as GameObject;
                if (instance != null) return instance;
            }
            return null;
        }

        private static IEnumerator MeasureSettingsOpenClose(
            Component mainCtrl,
            object modalCtrl,
            PopupTimingSample outSample)
        {
            double openPeakMs = 0.0;
            var openSw = Stopwatch.StartNew();
            PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameSettingsModal");

            GameObject activeInstance = null;
            while (openSw.Elapsed.TotalSeconds < 10.0)
            {
                var expectedPrefab = GetFieldOrProperty(mainCtrl, "generalSettingModal") as GameObject;
                activeInstance = FindActiveModalInstance(modalCtrl, expectedPrefab);
                if (activeInstance != null && HasOpeningModal(modalCtrl))
                {
                    break;
                }
                yield return null;
                double frameMs = Time.unscaledDeltaTime * 1000.0;
                if (frameMs > openPeakMs) openPeakMs = frameMs;
            }
            openSw.Stop();
            outSample.openActivateMs = openSw.Elapsed.TotalMilliseconds;

            // Sample animation window to capture any blur capture / tween spike
            var animSw = Stopwatch.StartNew();
            while (animSw.Elapsed.TotalSeconds < 0.35)
            {
                yield return null;
                double frameMs = Time.unscaledDeltaTime * 1000.0;
                if (frameMs > openPeakMs) openPeakMs = frameMs;
            }
            outSample.openPeakFrameMs = openPeakMs;

            double closePeakMs = 0.0;
            var closeSw = Stopwatch.StartNew();
            PlayModeTestHarness.InvokeMethod(modalCtrl, "CloseModal", new object[] { null, null, false });
            while (closeSw.Elapsed.TotalSeconds < 10.0 && (HasOpeningModal(modalCtrl) || activeInstance != null))
            {
                yield return null;
                double frameMs = Time.unscaledDeltaTime * 1000.0;
                if (frameMs > closePeakMs) closePeakMs = frameMs;
            }
            closeSw.Stop();
            outSample.closeDurationMs = closeSw.Elapsed.TotalMilliseconds;

            for (int f = 0; f < 3; f++)
            {
                yield return null;
                double frameMs = Time.unscaledDeltaTime * 1000.0;
                if (frameMs > closePeakMs) closePeakMs = frameMs;
            }
            outSample.closePeakFrameMs = closePeakMs;
            outSample.backdropPoolCount = ReadBackdropPoolCount(modalCtrl);
            yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);
        }

        private static string SerializeSamples(string label, List<PopupTimingSample> samples)
        {
            double avgOpen = samples.Average(s => s.openActivateMs);
            double avgOpenPeak = samples.Average(s => s.openPeakFrameMs);
            double avgClose = samples.Average(s => s.closeDurationMs);
            double avgClosePeak = samples.Average(s => s.closePeakFrameMs);
            int maxPool = samples.Max(s => s.backdropPoolCount);

            var sb = new StringBuilder();
            sb.Append("  \"").Append(label).AppendLine("\": {");
            sb.Append("    \"avgOpenActivateMs\": ").Append(Fmt(avgOpen)).AppendLine(",");
            sb.Append("    \"avgOpenPeakFrameMs\": ").Append(Fmt(avgOpenPeak)).AppendLine(",");
            sb.Append("    \"avgCloseDurationMs\": ").Append(Fmt(avgClose)).AppendLine(",");
            sb.Append("    \"avgClosePeakFrameMs\": ").Append(Fmt(avgClosePeak)).AppendLine(",");
            sb.Append("    \"maxBackdropPoolCount\": ").Append(maxPool).AppendLine(",");
            sb.Append("    \"samples\": [");
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                if (i > 0) sb.Append(", ");
                sb.Append("{")
                  .Append("\"openActivateMs\": ").Append(Fmt(s.openActivateMs)).Append(", ")
                  .Append("\"openPeakFrameMs\": ").Append(Fmt(s.openPeakFrameMs)).Append(", ")
                  .Append("\"closeDurationMs\": ").Append(Fmt(s.closeDurationMs)).Append(", ")
                  .Append("\"closePeakFrameMs\": ").Append(Fmt(s.closePeakFrameMs)).Append(", ")
                  .Append("\"backdropPoolCount\": ").Append(s.backdropPoolCount)
                  .Append("}");
            }
            sb.AppendLine("]");
            sb.Append("  }");
            return sb.ToString();
        }

        [UnityTest]
        public IEnumerator Port11_01_BlurAB_DynamicDropdowns_LazyLibrary_AndModalSweep()
        {
            Type gqlType = PlayModeTestHarness.FindType("GQLController");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type modalCtrlType = PlayModeTestHarness.FindType("ModalController");
            Type assetServiceType = PlayModeTestHarness.FindType("HaremSeeker.Core.Assets.AssetService");
            Type tabCtrl2Type = PlayModeTestHarness.FindType("TabController2");
            Type dropdownType = PlayModeTestHarness.FindType("DropdownSetting");
            Type cardDeckTabEnum = PlayModeTestHarness.FindType("CardDeckTabType");

            Assert.IsNotNull(gqlType);
            Assert.IsNotNull(modalCtrlType);
            Assert.IsNotNull(assetServiceType);
            Assert.IsNotNull(tabCtrl2Type);
            Assert.IsNotNull(dropdownType);
            Assert.IsNotNull(cardDeckTabEnum);

            Dictionary<string, byte[]> backup = null;
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    backup = BackupRealSaveFiles(storageType);
                    yield return BootIntoBaseScene(gqlType);

                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrl, "MainScreenControllers missing on BaseScene.");
                    object modalCtrl = PlayModeTestHarness.GetStaticMemberValue(modalCtrlType, "Instance");
                    Assert.IsNotNull(modalCtrl, "ModalController.Instance missing on BaseScene.");

                    // =====================================================================
                    // A. Blur ON vs Blur OFF A/B Benchmark (GeneralSetting, warmed up first)
                    // =====================================================================
                    Assert.IsTrue(TrySetStaticMember(modalCtrlType, "EnableModalBlur", false));
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameSettingsModal");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var expectedPrefab = GetFieldOrProperty(mainCtrl, "generalSettingModal") as GameObject;
                            return FindActiveModalInstance(modalCtrl, expectedPrefab) != null && HasOpeningModal(modalCtrl);
                        },
                        15f,
                        "Warmup GeneralSetting open");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);
                    yield return CloseModalAndWait(modalCtrl, 0.30f);

                    var blurOnSamples = new List<PopupTimingSample>(3);
                    TrySetStaticMember(modalCtrlType, "EnableModalBlur", true);
                    for (int i = 0; i < 3; i++)
                    {
                        var sample = new PopupTimingSample();
                        yield return MeasureSettingsOpenClose(mainCtrl, modalCtrl, sample);
                        blurOnSamples.Add(sample);
                    }

                    var blurOffSamples = new List<PopupTimingSample>(3);
                    TrySetStaticMember(modalCtrlType, "EnableModalBlur", false);
                    for (int i = 0; i < 3; i++)
                    {
                        var sample = new PopupTimingSample();
                        yield return MeasureSettingsOpenClose(mainCtrl, modalCtrl, sample);
                        blurOffSamples.Add(sample);
                    }

                    double avgOnOpen = blurOnSamples.Average(s => s.openActivateMs);
                    double avgOffOpen = blurOffSamples.Average(s => s.openActivateMs);
                    double avgOnPeak = blurOnSamples.Average(s => s.openPeakFrameMs);
                    double avgOffPeak = blurOffSamples.Average(s => s.openPeakFrameMs);
                    Debug.Log($"[PORT-11] Blur A/B: ON open={Fmt(avgOnOpen)}ms peak={Fmt(avgOnPeak)}ms | OFF open={Fmt(avgOffOpen)}ms peak={Fmt(avgOffPeak)}ms");

                    // Write benchmark JSON
                    EnsureOutputDir();
                    var jsonSb = new StringBuilder();
                    jsonSb.AppendLine("{");
                    jsonSb.Append("  \"unityVersion\": \"").Append(Application.unityVersion).AppendLine("\",");
                    jsonSb.AppendLine(SerializeSamples("blurOn", blurOnSamples) + ",");
                    jsonSb.AppendLine(SerializeSamples("blurOff", blurOffSamples) + ",");
                    jsonSb.AppendLine("  \"delta\": {");
                    jsonSb.Append("    \"openActivateMsSaved\": ").Append(Fmt(avgOnOpen - avgOffOpen)).AppendLine(",");
                    jsonSb.Append("    \"openPeakFrameMsSaved\": ").Append(Fmt(avgOnPeak - avgOffPeak)).AppendLine(",");
                    jsonSb.Append("    \"closeDurationMsSaved\": ").Append(Fmt(blurOnSamples.Average(s => s.closeDurationMs) - blurOffSamples.Average(s => s.closeDurationMs))).AppendLine();
                    jsonSb.AppendLine("  }");
                    jsonSb.AppendLine("}");
                    var fullReportPath = PlayModeTestHarness.ResolveProjectRelativePath(ReportPath);
                    File.WriteAllText(fullReportPath, jsonSb.ToString(), new UTF8Encoding(false));

                    // =====================================================================
                    // B. Dynamic Dropdown Verification
                    // =====================================================================
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameSettingsModal");
                    GameObject settingGo = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var expectedPrefab = GetFieldOrProperty(mainCtrl, "generalSettingModal") as GameObject;
                            settingGo = FindActiveModalInstance(modalCtrl, expectedPrefab);
                            return settingGo != null;
                        },
                        15f,
                        "GeneralSetting reopen for dropdown verification");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.35f);

                    Assert.IsNotNull(settingGo, "Instantiated GeneralSetting modal missing from ModalController.OpeningModalConfigs.");
                    var dropdowns = settingGo.GetComponentsInChildren(dropdownType, true);
                    Assert.AreEqual(4, dropdowns.Length, "Expected 4 DropdownSetting components in GeneralSetting.");

                    for (int i = 0; i < dropdowns.Length; i++)
                    {
                        var inlineMenu = GetFieldOrProperty(dropdowns[i], "dropdownMenu") as GameObject;
                        Assert.IsNull(inlineMenu, $"DropdownSetting '{dropdowns[i].name}' must start with dropdownMenu == null.");
                    }

                    Component targetDropdown = dropdowns.FirstOrDefault(d =>
                        d.gameObject.name.IndexOf("Language", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        d.gameObject.name.IndexOf("FPS", StringComparison.OrdinalIgnoreCase) >= 0) ?? dropdowns[0];

                    var ddButton = GetFieldOrProperty(targetDropdown, "button") as Button;
                    Assert.IsNotNull(ddButton, $"DropdownSetting '{targetDropdown.name}' missing Button.");
                    ddButton.onClick.Invoke();
                    yield return null;
                    yield return null;

                    var spawnedMenu = GetFieldOrProperty(targetDropdown, "dropdownMenu") as GameObject;
                    Assert.IsNotNull(spawnedMenu, $"DropdownSetting '{targetDropdown.name}' did not spawn dropdownMenu on click.");
                    Assert.IsTrue(spawnedMenu.activeInHierarchy, $"DropdownSetting '{targetDropdown.name}' dropdownMenu is not active.");

                    int spawnedOptionCount = 0;
                    var itemList = GetFieldOrProperty(targetDropdown, "dropdownItemObjectList") as IList;
                    if (itemList != null) spawnedOptionCount = itemList.Count;
                    if (spawnedOptionCount == 0)
                    {
                        var listTrans = GetFieldOrProperty(targetDropdown, "dropdownListTrans") as Transform;
                        if (listTrans != null)
                        {
                            for (int c = 0; c < listTrans.childCount; c++)
                            {
                                if (listTrans.GetChild(c).gameObject.activeSelf) spawnedOptionCount++;
                            }
                        }
                    }
                    Assert.Greater(spawnedOptionCount, 0, $"DropdownSetting '{targetDropdown.name}' spawned 0 options.");
                    AuditAndCapture("Settings_DropdownOpen", $"{OutputDir}/settings_dropdown_open.png");

                    yield return CloseModalAndWait(modalCtrl, 0.25f);
                    Assert.IsFalse(HasOpeningModal(modalCtrl), "HasOpeningModal must be false after closing Settings.");

                    // =====================================================================
                    // C. Lazy Modular Library Verification
                    // =====================================================================
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenLibraryModal");
                    GameObject libraryGo = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var expectedPrefab = GetFieldOrProperty(mainCtrl, "libraryModal") as GameObject;
                            libraryGo = FindActiveModalInstance(modalCtrl, expectedPrefab);
                            return libraryGo != null;
                        },
                        15f,
                        "Library modal open");

                    Assert.IsNotNull(libraryGo, "Instantiated Library modal missing from ModalController.OpeningModalConfigs.");
                    var tabCtrl2 = libraryGo.GetComponentInChildren(tabCtrl2Type, true);
                    Assert.IsNotNull(tabCtrl2, "TabController2 missing inside Library modal.");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var pages = GetFieldOrProperty(tabCtrl2, "_pages") as GameObject[];
                            return pages != null && pages.Length > 0 && pages[0] != null && pages[0].activeInHierarchy;
                        },
                        15f,
                        "Library tab 0 lazy load");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.25f);

                    var pagesAfter0 = GetFieldOrProperty(tabCtrl2, "_pages") as GameObject[];
                    Assert.IsNotNull(pagesAfter0);
                    Assert.IsNotNull(pagesAfter0[0]);
                    Assert.IsTrue(pagesAfter0[0].activeInHierarchy, "Library tab 0 must be active.");
                    int nullOtherPages = 0;
                    for (int i = 1; i < pagesAfter0.Length; i++)
                    {
                        if (pagesAfter0[i] == null) nullOtherPages++;
                    }
                    Assert.GreaterOrEqual(nullOtherPages, 5, $"Expected >= 5 unloaded Library tabs on initial open, got {nullOtherPages}.");
                    AuditAndCapture("Library_Tab0", $"{OutputDir}/library_tab0.png");

                    // Tab 1
                    PlayModeTestHarness.InvokeMethod(tabCtrl2, "OpenPage", 1);
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var pages = GetFieldOrProperty(tabCtrl2, "_pages") as GameObject[];
                            return pages != null && pages.Length > 1 && pages[1] != null && pages[1].activeInHierarchy;
                        },
                        15f,
                        "Library tab 1 lazy load");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);
                    var pagesAfter1 = GetFieldOrProperty(tabCtrl2, "_pages") as GameObject[];
                    Assert.IsFalse(pagesAfter1[0].activeInHierarchy, "Library tab 0 must be inactive after switching to tab 1.");
                    AuditAndCapture("Library_Tab1", $"{OutputDir}/library_tab1.png");

                    // Tab 3
                    PlayModeTestHarness.InvokeMethod(tabCtrl2, "OpenPage", 3);
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var pages = GetFieldOrProperty(tabCtrl2, "_pages") as GameObject[];
                            return pages != null && pages.Length > 3 && pages[3] != null && pages[3].activeInHierarchy;
                        },
                        15f,
                        "Library tab 3 lazy load");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);
                    AuditAndCapture("Library_Tab3", $"{OutputDir}/library_tab3.png");

                    yield return CloseModalAndWait(modalCtrl, 0.25f);
                    Assert.IsFalse(HasOpeningModal(modalCtrl), "HasOpeningModal must be false after closing Library.");

                    // =====================================================================
                    // D. Modal Open/Close Sweep & Leak Check
                    // =====================================================================
                    var sweepSteps = new (string Label, Action OpenAction, string FieldName, string CaptureFile)[]
                    {
                        ("GameMode", () => PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal"), "gameModeModal", $"{OutputDir}/gamemode_modal.png"),
                        ("Quest", () => PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenQuestModal"), "questModal", $"{OutputDir}/quest_modal.png"),
                        ("Inventory", () => PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenInventoryModel"), "inventoryModal", null),
                        ("Brokk", () => PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenBrokkForgeModal"), "brokkModal", $"{OutputDir}/brokk_modal.png"),
                        ("CardDesk", () => PlayModeTestHarness.InvokeMethod(mainCtrl, "GoToCardDesk", Enum.Parse(cardDeckTabEnum, "Units")), "cardDeskModal", null),
                    };

                    foreach (var step in sweepSteps)
                    {
                        step.OpenAction();
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                var expectedPrefab = GetFieldOrProperty(mainCtrl, step.FieldName) as GameObject;
                                return FindActiveModalInstance(modalCtrl, expectedPrefab) != null;
                            },
                            15f,
                            $"{step.Label} modal open");
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.35f);

                        if (!string.IsNullOrEmpty(step.CaptureFile))
                        {
                            AuditAndCapture($"Sweep_{step.Label}", step.CaptureFile);
                        }

                        yield return CloseModalAndWait(modalCtrl, 0.25f);
                    }

                    int finalPoolCount = ReadBackdropPoolCount(modalCtrl);
                    Assert.LessOrEqual(finalPoolCount, 4, $"BackdropPoolCount grew unexpectedly: {finalPoolCount}.");
                    Assert.IsFalse(HasOpeningModal(modalCtrl), "HasOpeningModal must be false after modal sweep.");

                    object assetService = PlayModeTestHarness.GetStaticMemberValue(assetServiceType, "Instance");
                    int leakedHandles = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "LeakedHandleCount"));
                    Assert.AreEqual(0, leakedHandles, $"Expected 0 leaked AssetService handles, got {leakedHandles}.");

                    int pinkBase = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> finalDiags);
                    Assert.AreEqual(0, pinkBase, $"Pink materials detected after modal sweep:\n{string.Join("\n", finalDiags.Take(20))}");

                    Debug.Log($"[PORT-11] Sweep OK: backdropPool={finalPoolCount}, leaks={leakedHandles}, pink=0, report={fullReportPath}");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    TrySetStaticMember(modalCtrlType, "EnableModalBlur", false);
                    RestoreFiles(backup);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port11_02_FightMode_Campaign_Tower_CloseButtons_And_ClearDataRestart()
        {
            Type gqlType = PlayModeTestHarness.FindType("GQLController");
            Type modalCtrlType = PlayModeTestHarness.FindType("ModalController");
            Type serverCtrlType = PlayModeTestHarness.FindType("ServerController");
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Assert.IsNotNull(gqlType);
            Assert.IsNotNull(modalCtrlType);
            Assert.IsNotNull(serverCtrlType);
            Assert.IsNotNull(commonType);

            var backup = BackupRealSaveFiles(storageType);

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return BootIntoBaseScene(gqlType);
                    object modalCtrl = PlayModeTestHarness.GetStaticMemberValue(modalCtrlType, "Instance");
                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(modalCtrl, "ModalController.Instance is null.");
                    Assert.IsNotNull(mainCtrl, "MainScreenControllers missing on BaseScene.");

                    // 1. Open Fight (GameModeModal) -> CloseBtn closes cleanly.
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                    Component gameModeCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false);
                            return gameModeCtrl != null;
                        },
                        15f,
                        "GameModeModal open #1");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.25f);
                    var closeBtn1 = GetFieldOrProperty(gameModeCtrl, "CloseBtn") as Button;
                    Assert.IsNotNull(closeBtn1, "GameModeModalController.CloseBtn is null.");
                    closeBtn1.onClick.Invoke();
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => !HasOpeningModal(modalCtrl) &&
                              PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false) == null,
                        5f,
                        "GameModeModal close #1");

                    // 2. Fight -> TowerMode -> Exit -> GameModeModal CloseBtn closes cleanly.
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false);
                            return gameModeCtrl != null;
                        },
                        15f,
                        "GameModeModal open #2 (Tower)");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);
                    var towerBtn = GetFieldOrProperty(gameModeCtrl, "TowerBtn") as Button;
                    Assert.IsNotNull(towerBtn, "GameModeModalController.TowerBtn is null.");
                    towerBtn.onClick.Invoke();

                    Component towerCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            towerCtrl = PlayModeTestHarness.FindComponentByTypeName("DreamFuel.View.Mobile_TowerModeScene.Mobile_TowerModeScene", includeInactive: false);
                            return towerCtrl != null;
                        },
                        15f,
                        "TowerMode modal open");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.30f);
                    PlayModeTestHarness.InvokeMethod(towerCtrl, "Exit");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => PlayModeTestHarness.FindComponentByTypeName("DreamFuel.View.Mobile_TowerModeScene.Mobile_TowerModeScene", includeInactive: false) == null,
                        5f,
                        "TowerMode Exit");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);

                    gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false);
                    Assert.IsNotNull(gameModeCtrl, "GameModeModal should still be open after exiting TowerMode.");
                    var closeBtn2 = GetFieldOrProperty(gameModeCtrl, "CloseBtn") as Button;
                    closeBtn2.onClick.Invoke();
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => !HasOpeningModal(modalCtrl) &&
                              PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false) == null,
                        5f,
                        "GameModeModal close after TowerMode");

                    // 3. Fight -> Campaign -> click stage -> verify 0 exceptions -> close stage -> exit Campaign -> NO zombie GameModeModal!
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false);
                            return gameModeCtrl != null;
                        },
                        15f,
                        "GameModeModal open #3 (Campaign)");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.20f);
                    var campaignBtn = GetFieldOrProperty(gameModeCtrl, "CampaignBtn") as Button;
                    Assert.IsNotNull(campaignBtn, "GameModeModalController.CampaignBtn is null.");
                    campaignBtn.onClick.Invoke();

                    Component campaignScene = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            campaignScene = PlayModeTestHarness.FindComponentByTypeName("Mobile.UI.Mobile_CampaignMapScene", includeInactive: false);
                            if (campaignScene == null) return false;
                            var loaded = GetFieldOrProperty(campaignScene, "_mapLoaded");
                            return loaded is bool b && b;
                        },
                        20f,
                        "Mobile_CampaignMapScene loaded");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.30f);

                    // Trigger first stage selection.
                    var stagesObj = GetFieldOrProperty(campaignScene, "_stages") as IList;
                    if (stagesObj != null && stagesObj.Count > 0 && stagesObj[0] != null)
                    {
                        var stageInfo = GetFieldOrProperty(stagesObj[0], "stage");
                        var stageId = stageInfo != null ? GetFieldOrProperty(stageInfo, "id")?.ToString() : null;
                        if (!string.IsNullOrEmpty(stageId))
                        {
                            PlayModeTestHarness.InvokeMethod(campaignScene, "HandleStageOnSelect", stageId);
                            yield return PlayModeTestHarness.WaitSecondsRealtime(0.45f);
                            var stageModal = PlayModeTestHarness.FindComponentByTypeName("Mobile.UI.Mobile_CampaignStageModal", includeInactive: false)
                                ?? PlayModeTestHarness.FindComponentByTypeName("Game.Tablet.Modals.Tablet_CampaignStageModal", includeInactive: false);
                            Assert.IsNotNull(stageModal, "Campaign stage detail modal failed to open!");
                            PlayModeTestHarness.InvokeMethod(stageModal, "Exit");
                            yield return PlayModeTestHarness.WaitSecondsRealtime(0.30f);
                        }
                    }

                    PlayModeTestHarness.InvokeMethod(campaignScene, "Exit");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => SceneManager.GetActiveScene().name == BaseSceneName &&
                              PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: false) != null,
                        20f,
                        "Return to BaseScene from Campaign");
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(10f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.35f);

                    // Verify NO zombie GameModeModal / TowerMode / CampaignStageModal survived Campaign exit.
                    var openList = GetFieldOrProperty(modalCtrl, "OpeningModalConfigs") as IList;
                    var openNames = new List<string>();
                    if (openList != null)
                    {
                        for (int oi = 0; oi < openList.Count; oi++)
                        {
                            var cfg = openList[oi];
                            var p = cfg != null ? GetFieldOrProperty(cfg, "prefab") as GameObject : null;
                            var mi = cfg != null ? GetFieldOrProperty(cfg, "modalInstance") as GameObject : null;
                            var label = p != null ? p.name : (mi != null ? mi.name : "<null>");
                            openNames.Add(label);
                            Assert.IsFalse(
                                label.IndexOf("GameMode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                label.IndexOf("TowerMode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                label.IndexOf("CampaignStage", StringComparison.OrdinalIgnoreCase) >= 0,
                                $"Zombie gameplay modal remained in OpeningModalConfigs after Campaign exit: {label}");
                        }
                    }
                    if (openNames.Count > 0)
                    {
                        Debug.Log($"[PORT-11_02] Non-zombie modal(s) open after Campaign exit (e.g. tutorial reward): {string.Join(", ", openNames)}");
                        PlayModeTestHarness.InvokeMethod(modalCtrl, "CleanUp");
                        yield return null;
                    }
                    Assert.IsNull(
                        PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false),
                        "Zombie GameModeModalController remained active on BaseScene after returning from Campaign!");

                    // Re-open Fight & close cleanly to confirm BaseScene UI works post-Campaign.
                    mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: false);
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false);
                            return gameModeCtrl != null;
                        },
                        15f,
                        "GameModeModal reopen post-Campaign");
                    (GetFieldOrProperty(gameModeCtrl, "CloseBtn") as Button)?.onClick.Invoke();
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => !HasOpeningModal(modalCtrl) &&
                              PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: false) == null,
                        5f,
                        "GameModeModal close post-Campaign");

                    // 4. Clear Data restarts cleanly from SplashScene -> BaseScene with fresh level 1 / xp 0 state.
                    object serverCtrl = PlayModeTestHarness.GetStaticMemberValue(serverCtrlType, "Instance");
                    Assert.IsNotNull(serverCtrl, "ServerController.Instance is null.");
                    PlayModeTestHarness.InvokeMethod(serverCtrl, "ClearAllOfflineDataAndRestart");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => SceneManager.GetActiveScene().name == BaseSceneName &&
                              PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: false) != null &&
                              GetFieldOrProperty(PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance"), "IsUserDataLoaded") is bool loaded && loaded,
                        30f,
                        "ClearData restart -> SplashScene -> BaseScene");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.50f);

                    var gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
                    var owner = GetFieldOrProperty(gameConfig, "Owner");
                    Assert.IsNotNull(owner, "Owner must be initialized after ClearData restart.");
                    var wallet = GetFieldOrProperty(owner, "wallet");
                    Assert.IsNotNull(wallet, "Owner.wallet must be initialized after ClearData restart.");
                    Assert.AreEqual(1, Convert.ToInt32(GetFieldOrProperty(wallet, "level")), "Fresh hero level must be 1 after ClearData.");
                    Assert.AreEqual(0, Convert.ToInt32(GetFieldOrProperty(wallet, "xp")), "Fresh hero xp must be 0 after ClearData.");

                    var tutorial = GetFieldOrProperty(gameConfig, "Tutorial");
                    var tutData = GetFieldOrProperty(tutorial, "Data");
                    Assert.IsNotNull(tutData, "Tutorial.Data must exist after ClearData restart.");

                    Assert.AreEqual(0, logs.ExceptionCount, $"Exceptions in Port11_02:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Errors in Port11_02:\n{logs.FormatFailures()}");
                    Debug.Log("[PORT-11_02] Fight/Tower/Campaign close buttons & ClearData restart PASS!");
                }
                finally
                {
                    Time.timeScale = 1f;
                    RestoreFiles(backup);
                }
            }
        }
    }
}
