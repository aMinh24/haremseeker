using System.Collections.Generic;
using System.Threading.Tasks;
using dnntung.Tutorial;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BaseSceneHost
{
    public const string BaseSceneName = "BaseScene";

    public static bool IsSuspended { get; private set; }
    public static Scene BaseScene { get; private set; }
    public static GameScenes? ActiveOverlayScene { get; set; }

    private static readonly List<GameObject> _rootsBuffer = new List<GameObject>();

    private static readonly List<Camera> _suspendedCameras = new List<Camera>();
    private static readonly List<AudioListener> _suspendedAudioListeners = new List<AudioListener>();
    private static readonly List<Volume> _suspendedVolumes = new List<Volume>();
    private static readonly List<EventSystem> _suspendedEventSystems = new List<EventSystem>();
    private static readonly List<Canvas> _suspendedCanvases = new List<Canvas>();
    private static readonly List<GraphicRaycaster> _suspendedRaycasters = new List<GraphicRaycaster>();
    private static readonly List<Renderer> _suspendedRenderers = new List<Renderer>();
    private static readonly List<SkeletonAnimation> _suspendedSkeletonAnimations = new List<SkeletonAnimation>();
    private static readonly List<bool> _suspendedSkeletonClearOnDisable = new List<bool>();
    private static readonly List<SkeletonGraphic> _suspendedSkeletonGraphics = new List<SkeletonGraphic>();
    private static readonly List<ParticleSystem> _pausedParticleSystems = new List<ParticleSystem>();
    private static readonly List<NPCWalkController> _suspendedNpcWalkers = new List<NPCWalkController>();
    private static readonly List<CameraZoomController> _suspendedCameraZooms = new List<CameraZoomController>();

    private static readonly List<Camera> _cameraScanBuffer = new List<Camera>();
    private static readonly List<AudioListener> _audioListenerScanBuffer = new List<AudioListener>();
    private static readonly List<Volume> _volumeScanBuffer = new List<Volume>();
    private static readonly List<EventSystem> _eventSystemScanBuffer = new List<EventSystem>();
    private static readonly List<Canvas> _canvasScanBuffer = new List<Canvas>();
    private static readonly List<GraphicRaycaster> _raycasterScanBuffer = new List<GraphicRaycaster>();
    private static readonly List<Renderer> _rendererScanBuffer = new List<Renderer>();
    private static readonly List<SkeletonAnimation> _skeletonAnimScanBuffer = new List<SkeletonAnimation>();
    private static readonly List<SkeletonGraphic> _skeletonGraphicScanBuffer = new List<SkeletonGraphic>();
    private static readonly List<ParticleSystem> _particleScanBuffer = new List<ParticleSystem>();
    private static readonly List<NPCWalkController> _npcWalkerScanBuffer = new List<NPCWalkController>();
    private static readonly List<CameraZoomController> _cameraZoomScanBuffer = new List<CameraZoomController>();

    private static ModalInitializer _cachedModalInitializer;
    private static MainScreenControllers _cachedMainScreenControllers;
    private static BaseBuildingController _cachedBaseBuildingController;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ForceClearState()
    {
        IsSuspended = false;
        BaseScene = default;
        ActiveOverlayScene = null;
        ClearSuspendedLists();
        ClearScanBuffers();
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

        ClearSuspendedLists();
        ClearScanBuffers();
        _cachedModalInitializer = null;
        _cachedMainScreenControllers = null;
        _cachedBaseBuildingController = null;

        scene.GetRootGameObjects(_rootsBuffer);
        CacheBaseSceneControllers(_rootsBuffer);

        // In-place component-level hibernation: keep root GameObjects active so uGUI Canvas
        // batches stay warm and Unity does not re-run OnEnable() across ~370 MonoBehaviours.
        for (var i = 0; i < _rootsBuffer.Count; i++)
        {
            var root = _rootsBuffer[i];
            if (root == null || !root.activeInHierarchy) continue;

            SuspendComponentsUnderRoot(root);
        }
        ClearScanBuffers();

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

        RestoreSuspendedComponents();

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

        if (_cachedBaseBuildingController != null)
        {
            // OnBaseSceneResumed reloads dirty categories and refreshes ModalCurrentMissionTutorial.
            _cachedBaseBuildingController.OnBaseSceneResumed();
        }
        else
        {
            _ = RefreshDirtyStateFallbackAsync();
        }

        return true;
    }

    private static void SuspendComponentsUnderRoot(GameObject root)
    {
        root.GetComponentsInChildren(false, _cameraScanBuffer);
        for (var j = 0; j < _cameraScanBuffer.Count; j++)
        {
            var cam = _cameraScanBuffer[j];
            if (cam != null && cam.enabled)
            {
                _suspendedCameras.Add(cam);
                cam.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _audioListenerScanBuffer);
        for (var j = 0; j < _audioListenerScanBuffer.Count; j++)
        {
            var listener = _audioListenerScanBuffer[j];
            if (listener != null && listener.enabled)
            {
                _suspendedAudioListeners.Add(listener);
                listener.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _volumeScanBuffer);
        for (var j = 0; j < _volumeScanBuffer.Count; j++)
        {
            var vol = _volumeScanBuffer[j];
            if (vol != null && vol.enabled)
            {
                _suspendedVolumes.Add(vol);
                vol.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _eventSystemScanBuffer);
        for (var j = 0; j < _eventSystemScanBuffer.Count; j++)
        {
            var es = _eventSystemScanBuffer[j];
            if (es != null && es.enabled)
            {
                _suspendedEventSystems.Add(es);
                es.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _canvasScanBuffer);
        for (var j = 0; j < _canvasScanBuffer.Count; j++)
        {
            var canvas = _canvasScanBuffer[j];
            if (canvas != null && canvas.enabled)
            {
                _suspendedCanvases.Add(canvas);
                canvas.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _raycasterScanBuffer);
        for (var j = 0; j < _raycasterScanBuffer.Count; j++)
        {
            var raycaster = _raycasterScanBuffer[j];
            if (raycaster != null && raycaster.enabled)
            {
                _suspendedRaycasters.Add(raycaster);
                raycaster.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _rendererScanBuffer);
        for (var j = 0; j < _rendererScanBuffer.Count; j++)
        {
            var renderer = _rendererScanBuffer[j];
            if (renderer != null && renderer.enabled)
            {
                _suspendedRenderers.Add(renderer);
                renderer.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _skeletonAnimScanBuffer);
        for (var j = 0; j < _skeletonAnimScanBuffer.Count; j++)
        {
            var skel = _skeletonAnimScanBuffer[j];
            if (skel != null && skel.enabled)
            {
                _suspendedSkeletonAnimations.Add(skel);
                _suspendedSkeletonClearOnDisable.Add(skel.clearStateOnDisable);
                skel.clearStateOnDisable = false;
                skel.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _skeletonGraphicScanBuffer);
        for (var j = 0; j < _skeletonGraphicScanBuffer.Count; j++)
        {
            var skelGraphic = _skeletonGraphicScanBuffer[j];
            if (skelGraphic != null && skelGraphic.enabled)
            {
                _suspendedSkeletonGraphics.Add(skelGraphic);
                skelGraphic.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _particleScanBuffer);
        for (var j = 0; j < _particleScanBuffer.Count; j++)
        {
            var ps = _particleScanBuffer[j];
            if (ps != null && ps.isPlaying)
            {
                _pausedParticleSystems.Add(ps);
                ps.Pause(true);
            }
        }

        root.GetComponentsInChildren(false, _npcWalkerScanBuffer);
        for (var j = 0; j < _npcWalkerScanBuffer.Count; j++)
        {
            var walker = _npcWalkerScanBuffer[j];
            if (walker != null && walker.enabled)
            {
                _suspendedNpcWalkers.Add(walker);
                walker.enabled = false;
            }
        }

        root.GetComponentsInChildren(false, _cameraZoomScanBuffer);
        for (var j = 0; j < _cameraZoomScanBuffer.Count; j++)
        {
            var zoom = _cameraZoomScanBuffer[j];
            if (zoom != null && zoom.enabled)
            {
                _suspendedCameraZooms.Add(zoom);
                zoom.enabled = false;
            }
        }
    }

    private static void RestoreSuspendedComponents()
    {
        for (var i = 0; i < _suspendedCameras.Count; i++)
        {
            var cam = _suspendedCameras[i];
            if (cam != null) cam.enabled = true;
        }
        for (var i = 0; i < _suspendedAudioListeners.Count; i++)
        {
            var listener = _suspendedAudioListeners[i];
            if (listener != null) listener.enabled = true;
        }
        for (var i = 0; i < _suspendedVolumes.Count; i++)
        {
            var vol = _suspendedVolumes[i];
            if (vol != null) vol.enabled = true;
        }
        for (var i = 0; i < _suspendedEventSystems.Count; i++)
        {
            var es = _suspendedEventSystems[i];
            if (es != null) es.enabled = true;
        }
        for (var i = 0; i < _suspendedCanvases.Count; i++)
        {
            var canvas = _suspendedCanvases[i];
            if (canvas != null) canvas.enabled = true;
        }
        for (var i = 0; i < _suspendedRaycasters.Count; i++)
        {
            var raycaster = _suspendedRaycasters[i];
            if (raycaster != null) raycaster.enabled = true;
        }
        for (var i = 0; i < _suspendedRenderers.Count; i++)
        {
            var renderer = _suspendedRenderers[i];
            if (renderer != null) renderer.enabled = true;
        }
        for (var i = 0; i < _suspendedSkeletonAnimations.Count; i++)
        {
            var skel = _suspendedSkeletonAnimations[i];
            if (skel != null)
            {
                skel.enabled = true;
                if (i < _suspendedSkeletonClearOnDisable.Count)
                {
                    skel.clearStateOnDisable = _suspendedSkeletonClearOnDisable[i];
                }
            }
        }
        for (var i = 0; i < _suspendedSkeletonGraphics.Count; i++)
        {
            var skelGraphic = _suspendedSkeletonGraphics[i];
            if (skelGraphic != null)
            {
                skelGraphic.enabled = true;
                if (skelGraphic.isActiveAndEnabled)
                {
                    skelGraphic.SetAllDirty();
                    skelGraphic.Rebuild(CanvasUpdate.PreRender);
                }
            }
        }
        for (var i = 0; i < _pausedParticleSystems.Count; i++)
        {
            var ps = _pausedParticleSystems[i];
            if (ps != null) ps.Play(false);
        }
        for (var i = 0; i < _suspendedNpcWalkers.Count; i++)
        {
            var walker = _suspendedNpcWalkers[i];
            if (walker != null) walker.enabled = true;
        }
        for (var i = 0; i < _suspendedCameraZooms.Count; i++)
        {
            var zoom = _suspendedCameraZooms[i];
            if (zoom != null) zoom.enabled = true;
        }

        ClearSuspendedLists();
        Canvas.ForceUpdateCanvases();
    }

    private static async Task RefreshDirtyStateFallbackAsync()
    {
        try
        {
            await GameStorage.ReloadBaseSceneIfDirtyAsync();
            var handler = TutorialSignalHandler.Instance;
            if (handler != null && handler.isActiveAndEnabled && handler.IsLoaded)
            {
                Common.gameConfig?.Tutorial?.BroadcastLatestSignal();
            }
        }
        catch (System.Exception e)
        {
            Logger.Warning("BaseSceneHost", $"Dirty refresh after resume failed: {e.Message}");
        }
    }

    private static void ClearSuspendedLists()
    {
        _suspendedCameras.Clear();
        _suspendedAudioListeners.Clear();
        _suspendedVolumes.Clear();
        _suspendedEventSystems.Clear();
        _suspendedCanvases.Clear();
        _suspendedRaycasters.Clear();
        _suspendedRenderers.Clear();
        _suspendedSkeletonAnimations.Clear();
        _suspendedSkeletonClearOnDisable.Clear();
        _suspendedSkeletonGraphics.Clear();
        _pausedParticleSystems.Clear();
        _suspendedNpcWalkers.Clear();
        _suspendedCameraZooms.Clear();
    }

    private static void ClearScanBuffers()
    {
        _rootsBuffer.Clear();
        _cameraScanBuffer.Clear();
        _audioListenerScanBuffer.Clear();
        _volumeScanBuffer.Clear();
        _eventSystemScanBuffer.Clear();
        _canvasScanBuffer.Clear();
        _raycasterScanBuffer.Clear();
        _rendererScanBuffer.Clear();
        _skeletonAnimScanBuffer.Clear();
        _skeletonGraphicScanBuffer.Clear();
        _particleScanBuffer.Clear();
        _npcWalkerScanBuffer.Clear();
        _cameraZoomScanBuffer.Clear();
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
