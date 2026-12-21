using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PortShaderAuditTool
{
    private const string OutputRelativePath = "Logs/QA/PORT-02/1/agent/shader_audit.json";
    private const string CaptureReportRelativePath = "Logs/QA/PORT-02/1/agent/capture_report.json";
    private const string ErrorShaderName = "Hidden/InternalErrorShader";
    private const int CaptureWidth = 1920;
    private const int CaptureHeight = 1080;

    private struct CaptureTarget
    {
        public string ScenePath;
        public string OutputPath;

        public CaptureTarget(string scenePath, string outputPath)
        {
            ScenePath = scenePath;
            OutputPath = outputPath;
        }
    }

    private static readonly CaptureTarget[] CaptureTargets =
    {
        new CaptureTarget("Assets/Scenes/BaseScene/BaseScene.unity", "Logs/QA/PORT-02/1/agent/basescene_preview.png"),
        new CaptureTarget("Assets/Scenes/Game/Game01.unity", "Logs/QA/PORT-02/1/agent/game01_preview.png")
    };

    private static readonly string[] TargetScenes =
    {
        "Assets/Scenes/BaseScene/BaseScene.unity",
        "Assets/Scenes/Game/Game01.unity"
    };

    [Serializable]
    private class BrokenMaterialEntry
    {
        public string scope;
        public string location;
        public string objectPath;
        public string componentType;
        public string materialName;
        public string materialAssetPath;
        public string shaderName;
        public string reason;
    }

    [Serializable]
    private class AuditReport
    {
        public string timestampUtc;
        public string unityVersion;
        public List<string> scenesScanned = new List<string>();
        public List<string> missingScenes = new List<string>();
        public int sceneRendererComponentsScanned;
        public int sceneGraphicComponentsScanned;
        public int sceneMaterialSlotsScanned;
        public int materialAssetsScanned;
        public int brokenSceneCount;
        public int brokenAssetCount;
        public int totalBrokenCount;
        public List<BrokenMaterialEntry> brokenMaterials = new List<BrokenMaterialEntry>();
    }

    [Serializable]
    private class SceneCaptureEntry
    {
        public string scenePath;
        public string outputPath;
        public int width;
        public int height;
        public string cameraName;
        public int canvasCount;
        public int overlayCanvasesSwitched;
        public int pinkPixelCount;
        public float pinkPixelRatio;
        public float nonBlackRatio;
        public bool success;
        public string error;
    }

    [Serializable]
    private class CaptureReport
    {
        public string timestampUtc;
        public string unityVersion;
        public int capturedCount;
        public int failedCount;
        public List<SceneCaptureEntry> captures = new List<SceneCaptureEntry>();
    }

    private struct CanvasSnapshot
    {
        public Canvas Canvas;
        public RenderMode RenderMode;
        public Camera WorldCamera;
        public float PlaneDistance;
    }

    [MenuItem("Tools/HaremSeeker/Audit URP17 Shaders")]
    public static void RunMenuAudit()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        RunBatchAudit();
    }

    [MenuItem("Tools/HaremSeeker/Capture BaseScene & Game01")]
    public static void RunMenuCapture()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        CaptureScenesBatch();
    }

    public static void CaptureScenesBatch()
    {
        CaptureReport report = new CaptureReport
        {
            timestampUtc = DateTime.UtcNow.ToString("o"),
            unityVersion = Application.unityVersion
        };

        string previousScenePath = SceneManager.GetActiveScene().path;

        for (int i = 0; i < CaptureTargets.Length; i++)
        {
            CaptureTarget target = CaptureTargets[i];
            SceneCaptureEntry entry = CaptureSingleScene(target);
            report.captures.Add(entry);
            if (entry.success)
            {
                report.capturedCount++;
            }
            else
            {
                report.failedCount++;
            }
        }

        string fullReportPath = Path.GetFullPath(CaptureReportRelativePath);
        string reportDir = Path.GetDirectoryName(fullReportPath);
        if (!string.IsNullOrEmpty(reportDir) && !Directory.Exists(reportDir))
        {
            Directory.CreateDirectory(reportDir);
        }

        File.WriteAllText(fullReportPath, JsonUtility.ToJson(report, true));

        if (!Application.isBatchMode && !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }

        Debug.Log(
            $"[PortShaderAuditTool] Scene capture complete -> {CaptureReportRelativePath} " +
            $"(captured={report.capturedCount}, failed={report.failedCount})"
        );
    }

    private static SceneCaptureEntry CaptureSingleScene(CaptureTarget target)
    {
        SceneCaptureEntry entry = new SceneCaptureEntry
        {
            scenePath = target.ScenePath,
            outputPath = target.OutputPath,
            width = CaptureWidth,
            height = CaptureHeight,
            cameraName = string.Empty,
            error = string.Empty
        };

        if (!File.Exists(target.ScenePath))
        {
            entry.error = "scene_not_found";
            Debug.LogWarning($"[PortShaderAuditTool] Capture target scene not found: {target.ScenePath}");
            return entry;
        }

        GameObject tempCameraGo = null;
        Camera captureCamera = null;
        RenderTexture prevTarget = null;
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture rt = null;
        Texture2D tex = null;
        List<CanvasSnapshot> canvasSnapshots = new List<CanvasSnapshot>();

        try
        {
            Scene scene = EditorSceneManager.OpenScene(target.ScenePath, OpenSceneMode.Single);
            captureCamera = FindCaptureCamera(scene, out tempCameraGo);
            if (captureCamera == null)
            {
                entry.error = "camera_unavailable";
                Debug.LogError($"[PortShaderAuditTool] Could not resolve capture camera for {target.ScenePath}");
                return entry;
            }

            entry.cameraName = captureCamera.name;

            float planeDistance = Mathf.Clamp(
                10f,
                Mathf.Max(0.01f, captureCamera.nearClipPlane + 0.1f),
                Mathf.Max(0.1f, captureCamera.farClipPlane - 0.1f)
            );

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Canvas[] canvases = roots[r].GetComponentsInChildren<Canvas>(true);
                for (int c = 0; c < canvases.Length; c++)
                {
                    Canvas canvas = canvases[c];
                    if (canvas == null)
                    {
                        continue;
                    }

                    entry.canvasCount++;

                    if (canvas.isRootCanvas && canvas.gameObject.activeInHierarchy && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        canvasSnapshots.Add(new CanvasSnapshot
                        {
                            Canvas = canvas,
                            RenderMode = canvas.renderMode,
                            WorldCamera = canvas.worldCamera,
                            PlaneDistance = canvas.planeDistance
                        });

                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = captureCamera;
                        canvas.planeDistance = planeDistance;
                        entry.overlayCanvasesSwitched++;
                    }
                }
            }

            Canvas.ForceUpdateCanvases();

            rt = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);
            rt.Create();

            prevTarget = captureCamera.targetTexture;
            captureCamera.targetTexture = rt;
            captureCamera.Render();

            RenderTexture.active = rt;
            tex = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, CaptureWidth, CaptureHeight), 0, 0, false);
            tex.Apply(false, false);

            Color[] pixels = tex.GetPixels();
            int totalPixels = pixels.Length;
            int pinkPixels = 0;
            int nonBlackPixels = 0;
            for (int i = 0; i < totalPixels; i++)
            {
                Color p = pixels[i];
                if (p.r > 0.9f && p.g < 0.1f && p.b > 0.9f)
                {
                    pinkPixels++;
                }

                if (p.r > 0.02f || p.g > 0.02f || p.b > 0.02f)
                {
                    nonBlackPixels++;
                }
            }

            entry.pinkPixelCount = pinkPixels;
            entry.pinkPixelRatio = totalPixels > 0 ? (float)pinkPixels / totalPixels : 0f;
            entry.nonBlackRatio = totalPixels > 0 ? (float)nonBlackPixels / totalPixels : 0f;

            string fullPngPath = Path.GetFullPath(target.OutputPath);
            string pngDir = Path.GetDirectoryName(fullPngPath);
            if (!string.IsNullOrEmpty(pngDir) && !Directory.Exists(pngDir))
            {
                Directory.CreateDirectory(pngDir);
            }

            File.WriteAllBytes(fullPngPath, tex.EncodeToPNG());
            entry.success = true;

            Debug.Log(
                $"[PortShaderAuditTool] Captured {target.ScenePath} -> {target.OutputPath} " +
                $"(camera={entry.cameraName}, canvases={entry.canvasCount}, overlaySwitched={entry.overlayCanvasesSwitched}, " +
                $"pinkPixels={entry.pinkPixelCount}, pinkRatio={entry.pinkPixelRatio:F6}, nonBlackRatio={entry.nonBlackRatio:F6})"
            );
        }
        catch (Exception ex)
        {
            entry.error = ex.Message;
            Debug.LogError($"[PortShaderAuditTool] Capture failed for {target.ScenePath}: {ex}");
        }
        finally
        {
            if (captureCamera != null)
            {
                captureCamera.targetTexture = prevTarget;
            }

            RenderTexture.active = prevActive;

            for (int i = 0; i < canvasSnapshots.Count; i++)
            {
                CanvasSnapshot snap = canvasSnapshots[i];
                if (snap.Canvas != null)
                {
                    snap.Canvas.renderMode = snap.RenderMode;
                    snap.Canvas.worldCamera = snap.WorldCamera;
                    snap.Canvas.planeDistance = snap.PlaneDistance;
                }
            }

            if (tex != null)
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }

            if (rt != null)
            {
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }

            if (tempCameraGo != null)
            {
                UnityEngine.Object.DestroyImmediate(tempCameraGo);
            }
        }

        return entry;
    }

    private static Camera FindCaptureCamera(Scene scene, out GameObject tempCameraGo)
    {
        tempCameraGo = null;

        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.enabled && mainCam.gameObject.activeInHierarchy)
        {
            return mainCam;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            Camera[] cams = roots[r].GetComponentsInChildren<Camera>(true);
            for (int c = 0; c < cams.Length; c++)
            {
                Camera cam = cams[c];
                if (cam != null && cam.enabled && cam.gameObject.activeInHierarchy)
                {
                    return cam;
                }
            }
        }

        tempCameraGo = new GameObject("TempCaptureCamera");
        Camera fallbackCam = tempCameraGo.AddComponent<Camera>();
        fallbackCam.clearFlags = CameraClearFlags.SolidColor;
        fallbackCam.backgroundColor = Color.black;
        fallbackCam.orthographic = true;
        fallbackCam.orthographicSize = 5f;
        fallbackCam.nearClipPlane = 0.3f;
        fallbackCam.farClipPlane = 1000f;
        tempCameraGo.transform.position = new Vector3(0f, 0f, -10f);
        return fallbackCam;
    }

    public static void RunBatchAudit()
    {
        AuditReport report = new AuditReport
        {
            timestampUtc = DateTime.UtcNow.ToString("o"),
            unityVersion = Application.unityVersion
        };

        string previousScenePath = SceneManager.GetActiveScene().path;

        for (int i = 0; i < TargetScenes.Length; i++)
        {
            string scenePath = TargetScenes[i];
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[PortShaderAuditTool] Target scene not found: {scenePath}");
                report.missingScenes.Add(scenePath);
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            report.scenesScanned.Add(scenePath);
            AuditScene(scene, scenePath, report);
        }

        AuditMaterialAssets(report);

        report.totalBrokenCount = report.brokenSceneCount + report.brokenAssetCount;

        string fullOutputPath = Path.GetFullPath(OutputRelativePath);
        string outputDirectory = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(outputDirectory) && !Directory.Exists(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        File.WriteAllText(fullOutputPath, JsonUtility.ToJson(report, true));

        if (!Application.isBatchMode && !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }

        Debug.Log(
            $"[PortShaderAuditTool] Audit complete -> {OutputRelativePath} " +
            $"(scenes={report.scenesScanned.Count}, missingScenes={report.missingScenes.Count}, " +
            $"renderers={report.sceneRendererComponentsScanned}, graphics={report.sceneGraphicComponentsScanned}, " +
            $"materialAssets={report.materialAssetsScanned}, brokenScene={report.brokenSceneCount}, " +
            $"brokenAssets={report.brokenAssetCount}, totalBroken={report.totalBrokenCount})"
        );
    }

    private static void AuditScene(Scene scene, string scenePath, AuditReport report)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            GameObject root = roots[r];

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                report.sceneRendererComponentsScanned++;
                Material[] sharedMaterials = renderer.sharedMaterials;
                string objectPath = GetHierarchyPath(renderer.transform);
                string componentType = renderer.GetType().Name;

                if (sharedMaterials == null || sharedMaterials.Length == 0)
                {
                    report.sceneMaterialSlotsScanned++;
                    AddBrokenEntry(
                        report,
                        "scene",
                        scenePath,
                        objectPath,
                        componentType,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        "renderer_has_no_materials"
                    );
                    continue;
                }

                for (int m = 0; m < sharedMaterials.Length; m++)
                {
                    report.sceneMaterialSlotsScanned++;
                    Material mat = sharedMaterials[m];
                    InspectMaterial(
                        report,
                        "scene",
                        scenePath,
                        $"{objectPath} [mat:{m}]",
                        componentType,
                        mat,
                        mat != null ? AssetDatabase.GetAssetPath(mat) : string.Empty
                    );
                }
            }

            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null)
                {
                    continue;
                }

                report.sceneGraphicComponentsScanned++;
                report.sceneMaterialSlotsScanned++;

                Material mat = graphic.material;
                string componentType = graphic is MaskableGraphic
                    ? $"{graphic.GetType().Name} (MaskableGraphic)"
                    : graphic.GetType().Name;

                InspectMaterial(
                    report,
                    "scene",
                    scenePath,
                    GetHierarchyPath(graphic.transform),
                    componentType,
                    mat,
                    mat != null ? AssetDatabase.GetAssetPath(mat) : string.Empty
                );
            }
        }
    }

    private static void AuditMaterialAssets(AuditReport report)
    {
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            report.materialAssetsScanned++;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            InspectMaterial(report, "asset", assetPath, string.Empty, "MaterialAsset", mat, assetPath);
        }
    }

    private static void InspectMaterial(
        AuditReport report,
        string scope,
        string location,
        string objectPath,
        string componentType,
        Material mat,
        string materialAssetPath)
    {
        if (mat == null)
        {
            AddBrokenEntry(report, scope, location, objectPath, componentType, string.Empty, materialAssetPath, string.Empty, "material_null");
            return;
        }

        Shader shader = mat.shader;
        if (shader == null)
        {
            AddBrokenEntry(report, scope, location, objectPath, componentType, mat.name, materialAssetPath, string.Empty, "shader_null");
            return;
        }

        string shaderName = shader.name ?? string.Empty;
        if (string.Equals(shaderName, ErrorShaderName, StringComparison.Ordinal))
        {
            AddBrokenEntry(report, scope, location, objectPath, componentType, mat.name, materialAssetPath, shaderName, "internal_error_shader");
            return;
        }

        if (ShaderUtil.ShaderHasError(shader))
        {
            AddBrokenEntry(report, scope, location, objectPath, componentType, mat.name, materialAssetPath, shaderName, "shader_has_error");
            return;
        }

        if (!shader.isSupported)
        {
            AddBrokenEntry(report, scope, location, objectPath, componentType, mat.name, materialAssetPath, shaderName, "shader_not_supported");
        }
    }

    private static void AddBrokenEntry(
        AuditReport report,
        string scope,
        string location,
        string objectPath,
        string componentType,
        string materialName,
        string materialAssetPath,
        string shaderName,
        string reason)
    {
        if (string.Equals(scope, "scene", StringComparison.Ordinal))
        {
            report.brokenSceneCount++;
        }
        else
        {
            report.brokenAssetCount++;
        }

        report.brokenMaterials.Add(new BrokenMaterialEntry
        {
            scope = scope,
            location = location,
            objectPath = objectPath,
            componentType = componentType,
            materialName = materialName,
            materialAssetPath = materialAssetPath,
            shaderName = shaderName,
            reason = reason
        });
    }

    private static string GetHierarchyPath(Transform transform)
    {
        if (transform == null)
        {
            return string.Empty;
        }

        List<string> parts = new List<string>();
        Transform current = transform;
        while (current != null)
        {
            parts.Add(current.name);
            current = current.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }
}
