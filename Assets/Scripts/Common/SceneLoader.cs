using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Constants;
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
        // Return corresponding scene for device using isTablet variable
        switch (scene)
        {
            case GameScenes.Mobile_RoguelikeMapScene:
                return (Common.IsTablet ? GameScenes.Tablet_RoguelikeMapScene : GameScenes.Mobile_RoguelikeMapScene, null, forceRestartScene);
            case GameScenes.Game01:
                return (Common.IsTablet ? GameScenes.Tablet_Game01 : GameScenes.Game01, null, forceRestartScene);
            case GameScenes.Mobile_CampaignMapScene:
                return (Common.IsTablet ? GameScenes.Tablet_CampaignMapScene : GameScenes.Mobile_CampaignMapScene, null, forceRestartScene);
            case GameScenes.Mobile_ArenaModeScene:
                return (GameScenes.BaseScene, new RSInitSceneData()
                {
                    action = SceneActions.OpenArenaModal
                }, false);
            default:
                return (scene, null, forceRestartScene);
        }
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
                if (_currentScene != scene)
                {
                    _previousScene = _currentScene;
                }
                _currentScene = scene;
            
                onBeforeLoad?.Invoke(_currentScene.Value);
                
                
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
                Logger.Exception(e);
            }

        });
    }



    private IEnumerator LoadSceneWithProgressCallback(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null,
        Action<object> onLoading = null)
    {
        var loadSceneOp = CreateLoadSceneTask(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        while (!loadSceneOp.IsDone)
        {
            var percent = loadSceneOp.PercentComplete;
            onLoading.Invoke(percent);
            yield return null;
        }
        onLoading.Invoke(1f);
    }


    private async Task LoadSceneWithoutProgressCallback(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        var loadSceneOp = CreateLoadSceneTask(scene: scene, onAfterLoad: onAfterLoad, onComplete: onComplete);
        await loadSceneOp.Task;
    }

    private AsyncOperationHandle CreateLoadSceneTask(
        GameScenes scene,
        Action<GameScenes> onAfterLoad = null,
        Action onComplete = null
        )
    {
        var loadSceneOp = Addressables.LoadSceneAsync(_currentScene.ToString());
        loadSceneOp.Completed += (opHandler) =>
        {
            onAfterLoad?.Invoke(scene);
            OnSceneLoaded?.Invoke();
            _isLoadingScene = false;
            onComplete?.Invoke();
        };
        return loadSceneOp;
    }
}