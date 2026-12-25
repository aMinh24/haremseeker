using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Constants;
using HaremSeeker.Core.Assets;
using HaremSeeker.Core.Messaging;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader
{
    private bool _isLoadingScene = false;
    private GameScenes? _currentScene = null;
    private GameScenes? _previousScene = null;
    private bool _hasActiveOverlayAddressableHandle = false;
    private AsyncOperationHandle<SceneInstance> _activeOverlayAddressableHandle;
    private readonly List<GameObject> _overlayRootsBuffer = new List<GameObject>();
    private readonly List<Camera> _overlayCameraBuffer = new List<Camera>();
    private readonly List<Canvas> _overlayCanvasBuffer = new List<Canvas>();
    private readonly List<AudioListener> _overlayAudioListenerBuffer = new List<AudioListener>();
    private readonly List<EventSystem> _overlayEventSystemBuffer = new List<EventSystem>();
    private readonly List<GraphicRaycaster> _overlayRaycasterBuffer = new List<GraphicRaycaster>();
    public RSLoadSceneData SceneData { get; private set; }

    public static event Action OnSceneLoaded;
    public bool IsLoadingScene => _isLoadingScene;
    public GameScenes? CurrentScene => _currentScene;
    public float LastSceneLoadDurationMs { get; private set; }
    public GameScenes? LastUnloadedOverlayScene { get; private set; }
    public bool LastTransitionWasAdditive { get; private set; }

    public SceneLoader()
    {
        UnityThread.initUnityThread();
    }

    public void ResetForFullRestart()
    {
        _isLoadingScene = false;
        _currentScene = GameScenes.SplashScene;
        _previousScene = null;
        SceneData = null;
        LastUnloadedOverlayScene = null;
        LastTransitionWasAdditive = false;
        ClearActiveOverlayHandle();
    }

    public static bool IsSingleOnlyScene(GameScenes scene)
    {
        return scene == GameScenes.SplashScene ||
               scene == GameScenes.Login ||
               scene == GameScenes.Register ||
               scene == GameScenes.RecoverPassword;
    }

    public async Task LoadPreviousScene(
        Action<GameScenes> onBeforeLoad = null,
        Action<GameScenes> onAfterLoad = null
    )
    {
        if (_previousScene == null) return;
        var scene = _previousScene;
        await LoadScene(scene: scene.Value, data: null, onBeforeLoad: onBeforeLoad, onAfterLoad: onAfterLoad);
        _previousScene = null;
    }

    /// <summary>
    /// Get scene data by device
    /// </summary>
    /// <param name="scene"></param>
    /// <param name="forceRestartScene"></param>
    /// <returns>(1) Replace scene</returns>
    /// <returns>(2) Scene init data</returns>
    /// <returns>(3) Force restart scene</returns>
    private (GameScenes, RSInitSceneData, bool) GetSceneDataByDevice(GameScenes scene, bool forceRestartScene = false)
    {
        // Return corresponding scene for device using isTablet variable, never routing to disabled Tablet_* scenes
        switch (scene)
        {
            case GameScenes.Mobile_RoguelikeMapScene:
                return (ResolveDeviceScene(GameScenes.Mobile_RoguelikeMapScene, GameScenes.Tablet_RoguelikeMapScene), null, forceRestartScene);
            case GameScenes.Game01:
                return (ResolveDeviceScene(GameScenes.Game01, GameScenes.Tablet_Game01), null, forceRestartScene);
            case GameScenes.Mobile_CampaignMapScene:
                return (ResolveDeviceScene(GameScenes.Mobile_CampaignMapScene, GameScenes.Tablet_CampaignMapScene), null, forceRestartScene);
            case GameScenes.Tablet_RoguelikeMapScene:
                return (Application.CanStreamedLevelBeLoaded(scene.ToString()) ? scene : GameScenes.Mobile_RoguelikeMapScene, null, forceRestartScene);
            case GameScenes.Tablet_Game01:
                return (Application.CanStreamedLevelBeLoaded(scene.ToString()) ? scene : GameScenes.Game01, null, forceRestartScene);
            case GameScenes.Tablet_CampaignMapScene:
                return (Application.CanStreamedLevelBeLoaded(scene.ToString()) ? scene : GameScenes.Mobile_CampaignMapScene, null, forceRestartScene);
            case GameScenes.Mobile_ArenaModeScene:
                return (GameScenes.BaseScene, new RSInitSceneData()
                {
                    action = SceneActions.OpenArenaModal
                }, false);
            default:
                return (scene, null, forceRestartScene);
        }
    }

    private static GameScenes ResolveDeviceScene(GameScenes defaultScene, GameScenes tabletScene)
    {
        if (Common.IsTablet && Application.CanStreamedLevelBeLoaded(tabletScene.ToString()))
        {
            return tabletScene;
        }
        return defaultScene;
    }

    public bool IsInOtherScene(GameScenes scene)
    {
        var finalSceneData = GetSceneDataByDevice(scene);
        return _currentScene != finalSceneData.Item1;
    }

    public async Task LoadScene(
        GameScenes scene,
        RSLoadSceneData data = null,
        Action<GameScenes> onBeforeLoad = null,
        Action<GameScenes> onAfterLoad = null,
        bool forceRestartScene = false,
        Action onComplete = null,
        Action<object> onLoading = null,
        MonoBehaviour context = null
    )
    {
        var sceneData = GetSceneDataByDevice(scene, forceRestartScene);
        scene = sceneData.Item1;
        data ??= new RSLoadSceneData()
        {
            initSceneData = sceneData.Item2
        };
        forceRestartScene = sceneData.Item3;

        if (BaseSceneHost.IsSuspended && !BaseSceneHost.IsBaseSceneLoaded())
        {
            BaseSceneHost.ForceClearState();
            ClearActiveOverlayHandle();
        }

        var isResumingSuspendedBase = scene == GameScenes.BaseScene &&
                                      BaseSceneHost.IsSuspended &&
                                      BaseSceneHost.ActiveOverlayScene != null;

        if (!isResumingSuspendedBase && !IsInOtherScene(scene) && !forceRestartScene)
        {
            Logger.NotificationInfo("Scene already loaded.");
            SceneData = data;
            OnSceneLoaded?.Invoke();
            onComplete?.Invoke();
            return;
        }

        Logger.NotificationInfo($"Loading scene {scene}");
        if (_isLoadingScene)
            return;
        _isLoadingScene = true;

        UnityThread.executeInUpdate(async () =>
        {
            try
            {
                SceneData = data;
                var fromScene = _currentScene;
                if (_currentScene != scene)
                {
                    _previousScene = _currentScene;
                }
                _currentScene = scene;
                NotifyGameFlowTransition(scene);

                var baseLoaded = BaseSceneHost.IsBaseSceneLoaded();
                var baseSuspended = BaseSceneHost.IsSuspended;
                var activeOverlay = BaseSceneHost.ActiveOverlayScene;

                LastUnloadedOverlayScene = null;
                LastTransitionWasAdditive = false;

                // Path 1: Single-only destination or BaseScene is not loaded.
                if (IsSingleOnlyScene(scene) || !baseLoaded)
                {
                    BaseSceneHost.ForceClearState();
                    ClearActiveOverlayHandle();
                    onBeforeLoad?.Invoke(_currentScene.Value);
                    AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                    await LoadSceneSingle(fromScene, scene, onAfterLoad, onComplete, onLoading, context);
                    return;
                }

                // Path 2: Overlay -> BaseScene (fast additive resume even when forceRestartScene == true).
                if (scene == GameScenes.BaseScene && baseSuspended && activeOverlay.HasValue)
                {
                    LastTransitionWasAdditive = true;
                    LastUnloadedOverlayScene = activeOverlay.Value;
                    onBeforeLoad?.Invoke(_currentScene.Value);
                    AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                    await ResumeBaseSceneAdditive(
                        activeOverlay.Value,
                        fromScene,
                        scene,
                        data,
                        onAfterLoad,
                        onComplete,
                        onLoading,
                        context);
                    return;
                }

                // Path 3: Overlay A -> Overlay B (swap overlay additively while BaseScene remains suspended).
                if (baseSuspended && activeOverlay.HasValue && scene != GameScenes.BaseScene)
                {
                    LastTransitionWasAdditive = true;
                    LastUnloadedOverlayScene = activeOverlay.Value;
                    onBeforeLoad?.Invoke(_currentScene.Value);
                    AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                    await SwapOverlaySceneAdditive(
                        activeOverlay.Value,
                        fromScene,
                        scene,
                        onAfterLoad,
                        onComplete,
                        onLoading,
                        context);
                    return;
                }

                // Path 4: BaseScene -> Overlay (suspend BaseScene and load overlay additively).
                if (scene != GameScenes.BaseScene && baseLoaded && !baseSuspended)
                {
                    onBeforeLoad?.Invoke(_currentScene.Value);
                    if (BaseSceneHost.TrySuspendBaseScene())
                    {
                        LastTransitionWasAdditive = true;
                        LastUnloadedOverlayScene = null;
                        BaseSceneHost.ActiveOverlayScene = scene;
                        AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                        await LoadOverlaySceneAdditive(
                            fromScene,
                            scene,
                            Stopwatch.StartNew(),
                            onAfterLoad,
                            onComplete,
                            onLoading,
                            context);
                        return;
                    }

                    // Defensive fallback to Single if suspend failed.
                    BaseSceneHost.ForceClearState();
                    ClearActiveOverlayHandle();
                    AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                    await LoadSceneSingle(fromScene, scene, onAfterLoad, onComplete, onLoading, context);
                    return;
                }

                // Path 5: Explicit BaseScene -> BaseScene restart (not suspended).
                BaseSceneHost.ForceClearState();
                ClearActiveOverlayHandle();
                onBeforeLoad?.Invoke(_currentScene.Value);
                AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                await LoadSceneSingle(fromScene, scene, onAfterLoad, onComplete, onLoading, context);
            }
            catch (Exception e)
            {
                _isLoadingScene = false;
                Logger.Exception(e);
            }
        });
    }

    private void ClearActiveOverlayHandle()
    {
        _hasActiveOverlayAddressableHandle = false;
        _activeOverlayAddressableHandle = default;
    }

    private async Task LoadSceneSingle(
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading,
        MonoBehaviour context)
    {
        if (context is not null && onLoading is not null)
        {
            context.StartCoroutine(LoadSceneWithProgressCallback(fromScene: fromScene, scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete, onLoading: onLoading));
        }
        else
        {
            await LoadSceneWithoutProgressCallback(fromScene: fromScene, scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        }
    }

    private async Task ResumeBaseSceneAdditive(
        GameScenes overlayToUnload,
        GameScenes? fromScene,
        GameScenes scene,
        RSLoadSceneData data,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading,
        MonoBehaviour context)
    {
        if (context is not null && onLoading is not null)
        {
            context.StartCoroutine(ResumeBaseSceneAdditiveCoroutine(overlayToUnload, fromScene, scene, data, onAfterLoad, onComplete, onLoading));
            return;
        }

        var sw = Stopwatch.StartNew();
        // Silence overlay rendering/audio/input immediately so BaseScene can resume first
        // with zero duplicate AudioListeners, EventSystems, or double-rendered frames.
        SilenceOverlaySceneForUnload(overlayToUnload);

        if (!BaseSceneHost.TryResumeBaseScene(data))
        {
            sw.Stop();
            LastTransitionWasAdditive = false;
            LastUnloadedOverlayScene = null;
            BaseSceneHost.ForceClearState();
            ClearActiveOverlayHandle();
            await LoadSceneWithoutProgressCallback(fromScene: fromScene, scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
            return;
        }

        sw.Stop();
        LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;

        // Kick off overlay unload on the same frame so it finishes within 1-2 frames without blocking resume.
        await UnloadOverlayAsync(overlayToUnload);
        AssetService.Instance.ReleaseSceneScope(overlayToUnload);
        CompleteSceneTransition(fromScene, scene, onAfterLoad, onComplete);
    }

    private IEnumerator ResumeBaseSceneAdditiveCoroutine(
        GameScenes overlayToUnload,
        GameScenes? fromScene,
        GameScenes scene,
        RSLoadSceneData data,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading)
    {
        var sw = Stopwatch.StartNew();
        onLoading?.Invoke(0.2f);
        SilenceOverlaySceneForUnload(overlayToUnload);

        if (!BaseSceneHost.TryResumeBaseScene(data))
        {
            sw.Stop();
            LastTransitionWasAdditive = false;
            LastUnloadedOverlayScene = null;
            BaseSceneHost.ForceClearState();
            ClearActiveOverlayHandle();
            yield return LoadSceneWithProgressCallback(fromScene: fromScene, scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete, onLoading: onLoading);
            yield break;
        }

        sw.Stop();
        LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;
        onLoading?.Invoke(0.5f);

        yield return UnloadOverlayCoroutine(overlayToUnload, onLoading, 0.5f, 1f);
        AssetService.Instance.ReleaseSceneScope(overlayToUnload);
        onLoading?.Invoke(1f);
        CompleteSceneTransition(fromScene, scene, onAfterLoad, onComplete);
    }

    private void SilenceOverlaySceneForUnload(GameScenes overlayToUnload)
    {
        var overlayScene = SceneManager.GetSceneByName(overlayToUnload.ToString());
        if (!overlayScene.IsValid() || !overlayScene.isLoaded)
        {
            return;
        }

        _overlayRootsBuffer.Clear();
        overlayScene.GetRootGameObjects(_overlayRootsBuffer);
        for (var i = 0; i < _overlayRootsBuffer.Count; i++)
        {
            var root = _overlayRootsBuffer[i];
            if (root == null || !root.activeInHierarchy) continue;

            root.GetComponentsInChildren(false, _overlayAudioListenerBuffer);
            for (var j = 0; j < _overlayAudioListenerBuffer.Count; j++)
            {
                if (_overlayAudioListenerBuffer[j] != null) _overlayAudioListenerBuffer[j].enabled = false;
            }

            root.GetComponentsInChildren(false, _overlayEventSystemBuffer);
            for (var j = 0; j < _overlayEventSystemBuffer.Count; j++)
            {
                if (_overlayEventSystemBuffer[j] != null) _overlayEventSystemBuffer[j].enabled = false;
            }

            root.GetComponentsInChildren(false, _overlayCameraBuffer);
            for (var j = 0; j < _overlayCameraBuffer.Count; j++)
            {
                if (_overlayCameraBuffer[j] != null) _overlayCameraBuffer[j].enabled = false;
            }

            root.GetComponentsInChildren(false, _overlayCanvasBuffer);
            for (var j = 0; j < _overlayCanvasBuffer.Count; j++)
            {
                if (_overlayCanvasBuffer[j] != null) _overlayCanvasBuffer[j].enabled = false;
            }

            root.GetComponentsInChildren(false, _overlayRaycasterBuffer);
            for (var j = 0; j < _overlayRaycasterBuffer.Count; j++)
            {
                if (_overlayRaycasterBuffer[j] != null) _overlayRaycasterBuffer[j].enabled = false;
            }
        }

        _overlayRootsBuffer.Clear();
        _overlayAudioListenerBuffer.Clear();
        _overlayEventSystemBuffer.Clear();
        _overlayCameraBuffer.Clear();
        _overlayCanvasBuffer.Clear();
        _overlayRaycasterBuffer.Clear();
    }

    private async Task SwapOverlaySceneAdditive(
        GameScenes overlayToUnload,
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading,
        MonoBehaviour context)
    {
        if (context is not null && onLoading is not null)
        {
            context.StartCoroutine(SwapOverlaySceneAdditiveCoroutine(overlayToUnload, fromScene, scene, onAfterLoad, onComplete, onLoading));
            return;
        }

        var sw = Stopwatch.StartNew();
        await UnloadOverlayAsync(overlayToUnload);
        AssetService.Instance.ReleaseSceneScope(overlayToUnload);
        BaseSceneHost.ActiveOverlayScene = scene;
        await LoadOverlaySceneAdditive(fromScene, scene, sw, onAfterLoad, onComplete, null, null);
    }

    private IEnumerator SwapOverlaySceneAdditiveCoroutine(
        GameScenes overlayToUnload,
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading)
    {
        var sw = Stopwatch.StartNew();
        yield return UnloadOverlayCoroutine(overlayToUnload, onLoading, 0f, 0.35f);
        AssetService.Instance.ReleaseSceneScope(overlayToUnload);
        BaseSceneHost.ActiveOverlayScene = scene;
        yield return LoadOverlaySceneAdditiveCoroutine(fromScene, scene, sw, onAfterLoad, onComplete, onLoading, 0.35f, 1f);
    }

    private async Task LoadOverlaySceneAdditive(
        GameScenes? fromScene,
        GameScenes scene,
        Stopwatch sw,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading,
        MonoBehaviour context)
    {
        if (context is not null && onLoading is not null)
        {
            context.StartCoroutine(LoadOverlaySceneAdditiveCoroutine(fromScene, scene, sw, onAfterLoad, onComplete, onLoading, 0f, 1f));
            return;
        }

        var builtInOp = TryCreateBuiltInSceneOp(fromScene, scene, LoadSceneMode.Additive, sw, onAfterLoad, onComplete);
        if (builtInOp != null)
        {
            var tcs = new TaskCompletionSource<bool>();
            builtInOp.completed += (_) => tcs.TrySetResult(true);
            await tcs.Task;
            return;
        }

        var loadSceneOp = CreateLoadSceneTask(fromScene, scene, LoadSceneMode.Additive, sw, onAfterLoad, onComplete);
        await loadSceneOp.Task;
    }

    private IEnumerator LoadOverlaySceneAdditiveCoroutine(
        GameScenes? fromScene,
        GameScenes scene,
        Stopwatch sw,
        Action<GameScenes> onAfterLoad,
        Action onComplete,
        Action<object> onLoading,
        float startProgress,
        float endProgress)
    {
        var builtInOp = TryCreateBuiltInSceneOp(fromScene, scene, LoadSceneMode.Additive, sw, onAfterLoad, onComplete);
        if (builtInOp != null)
        {
            while (!builtInOp.isDone)
            {
                onLoading?.Invoke(Mathf.Lerp(startProgress, endProgress, builtInOp.progress));
                yield return null;
            }
            onLoading?.Invoke(endProgress);
            yield break;
        }

        var loadSceneOp = CreateLoadSceneTask(fromScene, scene, LoadSceneMode.Additive, sw, onAfterLoad, onComplete);
        while (!loadSceneOp.IsDone)
        {
            onLoading?.Invoke(Mathf.Lerp(startProgress, endProgress, loadSceneOp.PercentComplete));
            yield return null;
        }
        onLoading?.Invoke(endProgress);
    }

    private AsyncOperation TryCreateBuiltInSceneOp(
        GameScenes? fromScene,
        GameScenes scene,
        LoadSceneMode mode,
        Stopwatch sw,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null)
    {
        var sceneName = scene.ToString();
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            return null;
        }

        sw ??= Stopwatch.StartNew();
        var op = SceneManager.LoadSceneAsync(sceneName, mode);
        if (op == null)
        {
            sw.Stop();
            return null;
        }

        if (mode == LoadSceneMode.Additive)
        {
            ClearActiveOverlayHandle();
        }

        op.completed += (_) =>
        {
            if (mode == LoadSceneMode.Additive)
            {
                var loadedScene = SceneManager.GetSceneByName(sceneName);
                if (loadedScene.IsValid() && loadedScene.isLoaded)
                {
                    SceneManager.SetActiveScene(loadedScene);
                }
                BaseSceneHost.ActiveOverlayScene = scene;
            }
            sw.Stop();
            LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            CompleteSceneTransition(fromScene, scene, onAfterLoad, onComplete);
        };
        return op;
    }

    private IEnumerator LoadSceneWithProgressCallback(
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null,
        Action<object> onLoading = null)
    {
        var builtInOp = TryCreateBuiltInSceneOp(fromScene: fromScene, scene: scene, mode: LoadSceneMode.Single, sw: null, onAfterLoad: onAfterLoad, onComplete: onComplete);
        if (builtInOp != null)
        {
            while (!builtInOp.isDone)
            {
                onLoading?.Invoke(builtInOp.progress);
                yield return null;
            }
            onLoading?.Invoke(1f);
            yield break;
        }

        var loadSceneOp = CreateLoadSceneTask(fromScene: fromScene, scene: scene, mode: LoadSceneMode.Single, sw: null, onAfterLoad: onAfterLoad, onComplete: onComplete);
        while (!loadSceneOp.IsDone)
        {
            var percent = loadSceneOp.PercentComplete;
            onLoading?.Invoke(percent);
            yield return null;
        }
        onLoading?.Invoke(1f);
    }

    private async Task LoadSceneWithoutProgressCallback(
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        var builtInOp = TryCreateBuiltInSceneOp(fromScene: fromScene, scene: scene, mode: LoadSceneMode.Single, sw: null, onAfterLoad: onAfterLoad, onComplete: onComplete);
        if (builtInOp != null)
        {
            var tcs = new TaskCompletionSource<bool>();
            builtInOp.completed += (_) => tcs.TrySetResult(true);
            await tcs.Task;
            return;
        }

        var loadSceneOp = CreateLoadSceneTask(fromScene: fromScene, scene: scene, mode: LoadSceneMode.Single, sw: null, onAfterLoad: onAfterLoad, onComplete: onComplete);
        await loadSceneOp.Task;
    }

    private AsyncOperationHandle<SceneInstance> CreateLoadSceneTask(
        GameScenes? fromScene,
        GameScenes scene,
        LoadSceneMode mode,
        Stopwatch sw,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        sw ??= Stopwatch.StartNew();
        var loadSceneOp = Addressables.LoadSceneAsync(scene.ToString(), mode);
        if (mode == LoadSceneMode.Additive)
        {
            _activeOverlayAddressableHandle = loadSceneOp;
            _hasActiveOverlayAddressableHandle = true;
        }

        loadSceneOp.Completed += (opHandler) =>
        {
            sw.Stop();
            LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            if (opHandler.Status != AsyncOperationStatus.Succeeded)
            {
                if (mode == LoadSceneMode.Additive)
                {
                    ClearActiveOverlayHandle();
                    BaseSceneHost.ActiveOverlayScene = null;
                    if (BaseSceneHost.IsSuspended)
                    {
                        BaseSceneHost.TryResumeBaseScene();
                    }
                }
                _isLoadingScene = false;
                Logger.Warning("SceneLoader", $"Addressables.LoadSceneAsync failed for {scene}: {opHandler.OperationException?.Message}");
                return;
            }

            if (mode == LoadSceneMode.Additive)
            {
                var loadedScene = opHandler.Result.Scene;
                if (!loadedScene.IsValid() || !loadedScene.isLoaded)
                {
                    loadedScene = SceneManager.GetSceneByName(scene.ToString());
                }
                if (loadedScene.IsValid() && loadedScene.isLoaded)
                {
                    SceneManager.SetActiveScene(loadedScene);
                }
                BaseSceneHost.ActiveOverlayScene = scene;
            }

            CompleteSceneTransition(fromScene, scene, onAfterLoad, onComplete);
        };
        return loadSceneOp;
    }

    private async Task UnloadOverlayAsync(GameScenes overlayToUnload)
    {
        if (_hasActiveOverlayAddressableHandle)
        {
            var handle = _activeOverlayAddressableHandle;
            ClearActiveOverlayHandle();
            if (handle.IsValid())
            {
                var unloadHandle = Addressables.UnloadSceneAsync(handle);
                await unloadHandle.Task;
                return;
            }
        }

        var overlayScene = SceneManager.GetSceneByName(overlayToUnload.ToString());
        if (overlayScene.IsValid() && overlayScene.isLoaded)
        {
            var unloadOp = SceneManager.UnloadSceneAsync(overlayScene);
            if (unloadOp != null)
            {
                var tcs = new TaskCompletionSource<bool>();
                unloadOp.completed += (_) => tcs.TrySetResult(true);
                await tcs.Task;
            }
        }
    }

    private IEnumerator UnloadOverlayCoroutine(
        GameScenes overlayToUnload,
        Action<object> onLoading,
        float startProgress,
        float endProgress)
    {
        if (_hasActiveOverlayAddressableHandle)
        {
            var handle = _activeOverlayAddressableHandle;
            ClearActiveOverlayHandle();
            if (handle.IsValid())
            {
                var unloadHandle = Addressables.UnloadSceneAsync(handle);
                while (!unloadHandle.IsDone)
                {
                    onLoading?.Invoke(Mathf.Lerp(startProgress, endProgress, unloadHandle.PercentComplete));
                    yield return null;
                }
                onLoading?.Invoke(endProgress);
                yield break;
            }
        }

        var overlayScene = SceneManager.GetSceneByName(overlayToUnload.ToString());
        if (overlayScene.IsValid() && overlayScene.isLoaded)
        {
            var unloadOp = SceneManager.UnloadSceneAsync(overlayScene);
            if (unloadOp != null)
            {
                while (!unloadOp.isDone)
                {
                    onLoading?.Invoke(Mathf.Lerp(startProgress, endProgress, unloadOp.progress));
                    yield return null;
                }
            }
        }
        onLoading?.Invoke(endProgress);
    }

    private void CompleteSceneTransition(
        GameScenes? fromScene,
        GameScenes scene,
        Action<GameScenes> onAfterLoad,
        Action onComplete)
    {
        AssetService.Instance.OnAfterSceneLoaded(scene);
        onAfterLoad?.Invoke(scene);
        PublishSceneTransition(fromScene, scene, LastSceneLoadDurationMs);
        OnSceneLoaded?.Invoke();
        _isLoadingScene = false;
        onComplete?.Invoke();
    }

    private static void PublishSceneTransition(GameScenes? fromScene, GameScenes toScene, float durationMs)
    {
        try
        {
            GameMessenger.Global.Publish(
                new SceneTransitionMessage(
                    fromScene?.ToString() ?? string.Empty,
                    toScene.ToString(),
                    durationMs));
        }
        catch (Exception e)
        {
            Logger.Warning("SceneLoader", $"SceneTransitionMessage publish skipped for {toScene}: {e.Message}");
        }
    }

    private static void NotifyGameFlowTransition(GameScenes scene)
    {
        try
        {
            var sceneName = scene.ToString();
            HaremSeeker.Core.State.GameStateManager.Instance?.Flow?.TransitionToScene(sceneName);
        }
        catch (Exception e)
        {
            Logger.Warning("SceneLoader", $"GameStateManager flow transition skipped for {scene}: {e.Message}");
        }
    }
}
