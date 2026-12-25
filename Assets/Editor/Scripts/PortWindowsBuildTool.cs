using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class PortWindowsBuildTool
{
    private const string OutputDirectory = @"D:\RS\Builds\HaremSeeker_Win64";
    private const string OutputExecutableName = "HaremSeeker.exe";
    private const string ReportRelativePath = "Logs/QA/PORT-08/1/agent/windows_build_report.json";
    private const int DefaultWidth = 1920;
    private const int DefaultHeight = 1080;
    private const string AddressablesPrefKey = "Addressables.BuildAddressablesWithPlayerBuild";

    [Serializable]
    private class WindowsBuildReport
    {
        public string timestampUtc;
        public string unityVersion;
        public string result;
        public int totalErrors;
        public int totalWarnings;
        public long totalSizeBytes;
        public string outputPath;
        public double durationSeconds;
        public int sceneCount;
        public List<string> scenes = new List<string>();
        public string addressablesMode;
        public List<string> errorMessages = new List<string>();
    }

    [MenuItem("Tools/HaremSeeker/Build Windows64 Offline")]
    public static void BuildWindows64Offline()
    {
        var stopwatch = Stopwatch.StartNew();
        var outputPath = Path.Combine(OutputDirectory, OutputExecutableName);
        var report = new WindowsBuildReport
        {
            timestampUtc = DateTime.UtcNow.ToString("o"),
            unityVersion = Application.unityVersion,
            result = BuildResult.Failed.ToString(),
            outputPath = outputPath,
            addressablesMode = "Unknown"
        };

        var succeeded = false;

        try
        {
            // 1. Collect all enabled build scenes.
            var buildScenes = EditorBuildSettings.scenes;
            for (var i = 0; i < buildScenes.Length; i++)
            {
                var scene = buildScenes[i];
                if (scene != null && scene.enabled && !string.IsNullOrEmpty(scene.path))
                {
                    report.scenes.Add(scene.path);
                }
            }

            report.sceneCount = report.scenes.Count;
            if (report.sceneCount < 1)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.scenes.");
            }

            // 2. Ensure output directory exists.
            if (!Directory.Exists(OutputDirectory))
            {
                Directory.CreateDirectory(OutputDirectory);
            }

            // 3. Ensure active build target is StandaloneWindows64.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                Debug.Log("[PortWindowsBuildTool] Switching active build target to StandaloneWindows64...");
                var switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneWindows64);
                if (!switched)
                {
                    throw new InvalidOperationException("Failed to switch active build target to StandaloneWindows64.");
                }
            }

            // 4. Configure safe Standalone Windows 64 settings only when they differ.
            ConfigureStandalonePlayerSettings();

            // 5. Respect Addressables BuildWithPlayer setting to avoid double-building bundles.
            var aaSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (aaSettings == null)
            {
                report.addressablesMode = "MissingSettings";
                Debug.LogWarning("[PortWindowsBuildTool] AddressableAssetSettingsDefaultObject.Settings is null; skipping Addressables check.");
            }
            else
            {
                var option = aaSettings.BuildAddressablesWithPlayerBuild;
                var buildsWithPlayer =
                    option == AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer ||
                    (option == AddressableAssetSettings.PlayerBuildOption.PreferencesValue &&
                     EditorPrefs.GetBool(AddressablesPrefKey, true));

                if (buildsWithPlayer)
                {
                    report.addressablesMode = $"BuildWithPlayer ({option})";
                    Debug.Log($"[PortWindowsBuildTool] Addressables configured with {report.addressablesMode}; BuildPipeline.BuildPlayer will build local content automatically.");
                }
                else
                {
                    report.addressablesMode = $"ExplicitBuild ({option})";
                    Debug.Log("[PortWindowsBuildTool] Building local Addressables content explicitly before player build...");
                    AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult aaResult);
                    if (aaResult != null && !string.IsNullOrEmpty(aaResult.Error))
                    {
                        throw new InvalidOperationException($"Addressables build failed: {aaResult.Error}");
                    }
                }
            }

            // 6. Execute player build.
            var buildOptions = new BuildPlayerOptions
            {
                scenes = report.scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            Debug.Log($"[PortWindowsBuildTool] Starting Windows64 build with {report.sceneCount} scenes -> {outputPath}");
            var buildReport = BuildPipeline.BuildPlayer(buildOptions);
            var summary = buildReport.summary;

            report.result = summary.result.ToString();
            report.totalErrors = summary.totalErrors;
            report.totalWarnings = summary.totalWarnings;
            report.totalSizeBytes = (long)summary.totalSize;

            CollectErrorMessages(buildReport, report.errorMessages);

            if (summary.result == BuildResult.Succeeded && File.Exists(outputPath))
            {
                succeeded = true;
            }
            else if (summary.result == BuildResult.Succeeded && !File.Exists(outputPath))
            {
                report.result = BuildResult.Failed.ToString();
                report.totalErrors++;
                report.errorMessages.Add($"Build reported Succeeded but output executable was not found: {outputPath}");
            }
        }
        catch (Exception ex)
        {
            report.result = BuildResult.Failed.ToString();
            report.totalErrors = Math.Max(report.totalErrors + 1, 1);
            report.errorMessages.Add(ex.ToString());
            Debug.LogError($"[PortWindowsBuildTool] Build failed with exception: {ex}");
        }
        finally
        {
            stopwatch.Stop();
            report.durationSeconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 3);
            WriteReport(report);
        }

        Debug.Log($"[PortWindowsBuildTool] Build finished: result={report.result}, errors={report.totalErrors}, warnings={report.totalWarnings}, sizeBytes={report.totalSizeBytes}, duration={report.durationSeconds}s, output={report.outputPath}");

        if (Application.isBatchMode)
        {
            EditorApplication.Exit(succeeded ? 0 : 1);
        }
    }

    private static void ConfigureStandalonePlayerSettings()
    {
        if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        }

        if (PlayerSettings.fullScreenMode != FullScreenMode.FullScreenWindow)
        {
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        }

        if (!PlayerSettings.defaultIsNativeResolution)
        {
            PlayerSettings.defaultIsNativeResolution = true;
        }

        if (PlayerSettings.defaultScreenWidth != DefaultWidth)
        {
            PlayerSettings.defaultScreenWidth = DefaultWidth;
        }

        if (PlayerSettings.defaultScreenHeight != DefaultHeight)
        {
            PlayerSettings.defaultScreenHeight = DefaultHeight;
        }

        if (!PlayerSettings.resizableWindow)
        {
            PlayerSettings.resizableWindow = true;
        }
    }

    private static void CollectErrorMessages(BuildReport buildReport, List<string> errors)
    {
        if (buildReport == null || buildReport.steps == null)
        {
            return;
        }

        for (var i = 0; i < buildReport.steps.Length; i++)
        {
            var step = buildReport.steps[i];
            if (step.messages == null)
            {
                continue;
            }

            for (var j = 0; j < step.messages.Length; j++)
            {
                var msg = step.messages[j];
                if (msg.type == LogType.Error || msg.type == LogType.Exception || msg.type == LogType.Assert)
                {
                    errors.Add($"[{step.name}] {msg.type}: {msg.content}");
                }
            }
        }
    }

    private static void WriteReport(WindowsBuildReport report)
    {
        try
        {
            var fullReportPath = Path.GetFullPath(ReportRelativePath);
            var reportDir = Path.GetDirectoryName(fullReportPath);
            if (!string.IsNullOrEmpty(reportDir) && !Directory.Exists(reportDir))
            {
                Directory.CreateDirectory(reportDir);
            }

            File.WriteAllText(fullReportPath, JsonUtility.ToJson(report, true));
            Debug.Log($"[PortWindowsBuildTool] Wrote build report to {fullReportPath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[PortWindowsBuildTool] Failed to write build report: {ex}");
        }
    }
}
