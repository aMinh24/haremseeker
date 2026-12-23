using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Constants;
using HaremSeeker.Core.Assets;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

public class SceneLoader
{
    private bool _isLoadingScene = false;
    private GameScenes? _currentScene = null;
    private GameScenes? _previousScene = null;
    public RSLoadSceneData SceneData { get; private set; }

    public static event Action OnSceneLoaded; 
    public bool IsLoadingScene => _isLoadingScene;
    public GameScenes? CurrentScene => _currentScene;
    public float LastSceneLoadDurationMs { get; private set; }

    public SceneLoader()
    {
        UnityThread.initUnityThread();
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
            initSceneData =  sceneData.Item2
        };
        forceRestartScene = sceneData.Item3;

        if (!IsInOtherScene(scene)  && !forceRestartScene)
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

                onBeforeLoad?.Invoke(_currentScene.Value);
                AssetService.Instance.OnBeforeSceneUnload(fromScene, scene);
                
                
                if (context is not null && onLoading is not  null)
                {
                    context.StartCoroutine(LoadSceneWithProgressCallback(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete, onLoading: onLoading));
                }
                else
                {
                    await LoadSceneWithoutProgressCallback(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
                }
            }
            catch (Exception e)
            {
                _isLoadingScene = false;
                Logger.Exception(e);
            }

        });
    }

    private AsyncOperation TryCreateBuiltInSceneOp(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null)
    {
        var sceneName = scene.ToString();
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            return null;
        }

        var sw = Stopwatch.StartNew();
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (op == null)
        {
            sw.Stop();
            return null;
        }

        op.completed += (_) =>
        {
            sw.Stop();
            LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            AssetService.Instance.OnAfterSceneLoaded(scene);
            onAfterLoad?.Invoke(scene);
            OnSceneLoaded?.Invoke();
            _isLoadingScene = false;
            onComplete?.Invoke();
        };
        return op;
    }

    private IEnumerator LoadSceneWithProgressCallback(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null,
        Action<object> onLoading = null)
    {
        var builtInOp = TryCreateBuiltInSceneOp(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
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

        var loadSceneOp = CreateLoadSceneTask(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        while (!loadSceneOp.IsDone)
        {
            var percent = loadSceneOp.PercentComplete;
            onLoading?.Invoke(percent);
            yield return null;
        }
        onLoading?.Invoke(1f);
    }


    private async Task LoadSceneWithoutProgressCallback(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        var builtInOp = TryCreateBuiltInSceneOp(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        if (builtInOp != null)
        {
            var tcs = new TaskCompletionSource<bool>();
            builtInOp.completed += (_) => tcs.TrySetResult(true);
            await tcs.Task;
            return;
        }

        var loadSceneOp = CreateLoadSceneTask(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        await loadSceneOp.Task;
    }

    private AsyncOperationHandle CreateLoadSceneTask(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        var sw = Stopwatch.StartNew();
        var loadSceneOp = Addressables.LoadSceneAsync(_currentScene.ToString());
        loadSceneOp.Completed += (opHandler) =>
        {
            sw.Stop();
            LastSceneLoadDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            if (opHandler.Status != AsyncOperationStatus.Succeeded)
            {
                _isLoadingScene = false;
                Logger.Warning("SceneLoader", $"Addressables.LoadSceneAsync failed for {_currentScene}: {opHandler.OperationException?.Message}");
                return;
            }
            AssetService.Instance.OnAfterSceneLoaded(scene);
            onAfterLoad?.Invoke(scene);
            OnSceneLoaded?.Invoke();
            _isLoadingScene = false;
            onComplete?.Invoke();
        };
        return loadSceneOp;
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