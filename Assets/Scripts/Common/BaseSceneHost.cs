using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BaseSceneHost
{
    public const string BaseSceneName = "BaseScene";

    public static bool IsSuspended { get; private set; }
    public static Scene BaseScene { get; private set; }
    public static GameScenes? ActiveOverlayScene { get; set; }

    private static readonly List<GameObject> _suspendedRoots = new List<GameObject>();
    private static readonly List<GameObject> _rootsBuffer = new List<GameObject>();

    private static ModalInitializer _cachedModalInitializer;
    private static MainScreenControllers _cachedMainScreenControllers;
    private static BaseBuildingController _cachedBaseBuildingController;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ForceClearState()
    {
        IsSuspended = false;
        BaseScene = default;
        ActiveOverlayScene = null;
        _suspendedRoots.Clear();
        _rootsBuffer.Clear();
        _cachedModalInitializer = null;
        _cachedMainScreenControllers = null;
        _cachedBaseBuildingController = null;
    }

    public static bool IsBaseSceneLoaded()
    {
        var scene = SceneManager.GetSceneByName(BaseSceneName);
        return scene.IsValid() && scene.isLoaded;
    }

    public static bool TrySuspendBaseScene()
    {
        var scene = SceneManager.GetSceneByName(BaseSceneName);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return false;
        }

        if (IsSuspended)
        {
            BaseScene = scene;
            return true;
        }

        ModalController.Instance?.CleanUp();

        _suspendedRoots.Clear();
        _cachedModalInitializer = null;
        _cachedMainScreenControllers = null;
        _cachedBaseBuildingController = null;

        _rootsBuffer.Clear();
        scene.GetRootGameObjects(_rootsBuffer);
        CacheBaseSceneControllers(_rootsBuffer);

        for (var i = 0; i < _rootsBuffer.Count; i++)
        {
            var root = _rootsBuffer[i];
            if (root != null && root.activeSelf)
            {
                _suspendedRoots.Add(root);
                root.SetActive(false);
            }
        }
        _rootsBuffer.Clear();

        BaseScene = scene;
        IsSuspended = true;
        return true;
    }

    public static bool TryResumeBaseScene(RSLoadSceneData data = null)
    {
        var scene = BaseScene;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = SceneManager.GetSceneByName(BaseSceneName);
        }

        if (!scene.IsValid() || !scene.isLoaded)
        {
            ForceClearState();
            return false;
        }

        for (var i = 0; i < _suspendedRoots.Count; i++)
        {
            var root = _suspendedRoots[i];
            if (root != null)
            {
                root.SetActive(true);
            }
        }
        _suspendedRoots.Clear();

        SceneManager.SetActiveScene(scene);
        BaseScene = scene;
        ActiveOverlayScene = null;
        IsSuspended = false;

        if (_cachedModalInitializer == null || _cachedMainScreenControllers == null || _cachedBaseBuildingController == null)
        {
            _rootsBuffer.Clear();
            scene.GetRootGameObjects(_rootsBuffer);
            CacheBaseSceneControllers(_rootsBuffer);
            _rootsBuffer.Clear();
        }

        _cachedModalInitializer?.RebindInScene();

        if (QuitController.Instance != null && _cachedMainScreenControllers != null)
        {
            QuitController.Instance.OverridingSceneController = _cachedMainScreenControllers.gameObject;
        }

        MouseMgr.SetVisible(true);
        ModalController.Instance?.ClearLoading();

        if (SoundManager.Instance != null)
        {
            if (SoundManager.Instance.bgAudioClips != null && SoundManager.Instance.bgAudioClips.Count > (int)BgAudios.Main)
            {
                SoundManager.Instance.PlayBgMusic(BgAudios.Main);
            }
            if (SoundManager.Instance.bgSources != null && SoundManager.Instance.bgSources.Count > 0)
            {
                SoundManager.Instance.FadeInBgVolume(0.5f);
            }
        }

        _cachedBaseBuildingController?.OnBaseSceneResumed();
        return true;
    }

    private static void CacheBaseSceneControllers(List<GameObject> roots)
    {
        for (var i = 0; i < roots.Count; i++)
        {
            var root = roots[i];
            if (root == null) continue;

            if (_cachedModalInitializer == null || !_cachedModalInitializer.gameObject.activeInHierarchy)
            {
                var foundModal = root.GetComponentInChildren<ModalInitializer>(true);
                if (foundModal != null && (_cachedModalInitializer == null || foundModal.gameObject.activeInHierarchy))
                {
                    _cachedModalInitializer = foundModal;
                }
            }

            if (_cachedMainScreenControllers == null || !_cachedMainScreenControllers.gameObject.activeInHierarchy)
            {
                var foundMain = root.GetComponentInChildren<MainScreenControllers>(true);
                if (foundMain != null && (_cachedMainScreenControllers == null || foundMain.gameObject.activeInHierarchy))
                {
                    _cachedMainScreenControllers = foundMain;
                }
            }

            if (_cachedBaseBuildingController == null || !_cachedBaseBuildingController.gameObject.activeInHierarchy)
            {
                var foundBase = root.GetComponentInChildren<BaseBuildingController>(true);
                if (foundBase != null && (_cachedBaseBuildingController == null || foundBase.gameObject.activeInHierarchy))
                {
                    _cachedBaseBuildingController = foundBase;
                }
            }
        }
    }
}
