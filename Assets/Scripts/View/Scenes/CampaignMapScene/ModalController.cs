using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using System.Linq;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HaremSeeker.Core.UI;
using NaughtyAttributes;

using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;
using Unity.VisualScripting;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using HaremSeeker.Contracts;

public enum ModalSlideDirection
{
    FromBottom,
    FromRight,
    FromLeft
}

public enum ModalBackdropType
{
    Blur,
    DarkOverlay,
    None,
    Transparent
}

[Serializable]
public class ModalConfig
{
    public GameObject prefab;
    public Action<GameObject> onBeforeAnimating;
    public Action<GameObject> onAfterAnimation;
    public ModalBackdropType backdropType = ModalBackdropType.Blur;
  //  public float? timing
    public float? customX = null;
    public float? customY = null;
    public float? customScale = null;
    public bool shouldAnimate = true;
    [FormerlySerializedAs("isOverlap")] public bool shouldCloseOnOpenAnother = false;
    public bool shouldDismissOnOutsideClick = false;
    public ModalSlideDirection direction = ModalSlideDirection.FromBottom;
    public GameObject modalInstance = null;
    public GameObject backdropInstance = null;
    public bool isSystemModal = false;
    public bool isActionPopup = false;
    public int sortingOrder;
    public bool shouldPreventDuplicate = false;
}

public class ModalController : MonoBehaviour
{

    private List<GameObject> _loadingObj = new List<GameObject>();
    public GameObject BackdropPrefab;
    [HideInInspector] public GameObject Spawner;
    public static ModalController Instance
    {
        get;
        private set;
    }

    [Header("Cameras/Filters")]
    public Camera ModalViewingCameraTemplate;
    [ReadOnly] public Volume BlurringProcessingVolume;
    [ReadOnly] public Camera BlurringCamera;
    [ReadOnly] public Camera ModalViewingCamera;

    [FormerlySerializedAs("ModalPoolPrefab")]
    [Header("Pool")]
    public GameObject ModalPoolTemplate;

    [FormerlySerializedAs("ChallengeInvitationModal")]
    [Header("Common modals")]
    public GameObject ChallengeInvitationModalTemplate;
    [FormerlySerializedAs("ChallengeInvitationPopup")] public GameObject ChallengeInvitationPopupTemplate;
    [FormerlySerializedAs("Alert")] public GameObject AlertTemplate;

    [FormerlySerializedAs("Confirm")] public GameObject ConfirmTemplate;
    [FormerlySerializedAs("Notifications")] public GameObject NotificationsTemplate;
    public GameObject loadingPrefab;
    
    [Header("Modals addressable")]
    public AssetReference RewardModal_1_Reference; // Sử dụng AssetReference
    public AssetReference RewardModal_2_Reference;
    public AssetReference LevelUpModal_Reference;
    // Biến lưu trữ prefab đã tải
    private GameObject _rewardModal_1;
    private GameObject _rewardModal_2;
    private GameObject _levelUpModal;
    
    [FormerlySerializedAs("cardRewardScene")]
    [Header("Sub scenes")]
    public GameObject ObtainableItemPopupTemplate;
    public GameObject ObtainableBuildingPopupTemplate;
    private GameObject _prefabModalPopUp;
    
    
    [Header("Read only!!!")]
    [ReadOnly] public List<ModalConfig> OpeningModalConfigs = new List<ModalConfig>();
    [ReadOnly] public float CustomScale = 1;
    
    private readonly Dictionary<ModalConfig, UIManager.UIEntry> _uiEntries =
        new Dictionary<ModalConfig, UIManager.UIEntry>();
    private PopUpLevelUp _popUpLevelUp;
    public bool HasOpeningModal => OpeningModalConfigs.Count > 0;
    public bool HasModalWithBlurringBackdrop => OpeningModalConfigs.Any(c => c.backdropType == ModalBackdropType.Blur);
    [ReadOnly] public GameObject Pool;

    private bool _savedCursorVisibility;
    private ModalSlideDirection _direction = ModalSlideDirection.FromBottom;
    private GameObject _cachedPoolRef;
    private Canvas _cachedPoolCanvas;
    private CanvasScaler _cachedPoolScaler;
    private int _lastPoolSearchSceneHandle = int.MinValue;
    private Camera _cachedBlurringCameraRef;
    private UniversalAdditionalCameraData _cachedBlurringCameraData;
    private bool _hasBlurState;
    private bool _isBlurActive;

    private static readonly Vector2 DefaultModalReferenceResolution = new Vector2(2796, 1290);

    public static float ModalAnimationDuration = 0.5f;

    public void CloseAllAlert(){
          foreach(var e in OpeningModalConfigs){
                if(e.prefab.TryGetComponent(out AlertController alert)){
                  CloseModal(e.modalInstance);
                }
          }
    }
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
        UnityThread.initUnityThread();
    }

    public bool InitInScene(
        Volume blurringFilter,
        Camera blurringCamera,
        Transform viewerSpawnableParent)
    {
        BlurringCamera = blurringCamera;
        _cachedBlurringCameraRef = blurringCamera;
        _cachedBlurringCameraData = blurringCamera != null ? blurringCamera.GetUniversalAdditionalCameraData() : null;
        _hasBlurState = false;
        _cachedPoolRef = null;
        _cachedPoolCanvas = null;
        _cachedPoolScaler = null;
        _lastPoolSearchSceneHandle = int.MinValue;
        ModalViewingCamera = Instantiate(ModalViewingCameraTemplate, viewerSpawnableParent);
        ModalViewingCamera.gameObject.SetActive(true);
        BlurringProcessingVolume = blurringFilter;

        if (BlurringCamera != null)
        {
            BlurringCamera.RemoveLayerFromCullingMask(LayerMask.NameToLayer("Modal"));
            if (_cachedBlurringCameraData != null)
            {
                _cachedBlurringCameraData.cameraStack.Add(ModalViewingCamera);
            }
        }
        return true;
    }

    private UniversalAdditionalCameraData GetBlurringCameraData()
    {
        if (BlurringCamera == null)
        {
            _cachedBlurringCameraRef = null;
            _cachedBlurringCameraData = null;
            return null;
        }
        if (!ReferenceEquals(BlurringCamera, _cachedBlurringCameraRef) || _cachedBlurringCameraData == null)
        {
            _cachedBlurringCameraRef = BlurringCamera;
            _cachedBlurringCameraData = BlurringCamera.GetUniversalAdditionalCameraData();
        }
        return _cachedBlurringCameraData;
    }

    private (GameObject, bool) GetPool()
    {
        if (Pool != null) return (Pool, false);

        var activeSceneHandle = SceneManager.GetActiveScene().handle;
        if (_lastPoolSearchSceneHandle != activeSceneHandle)
        {
            _lastPoolSearchSceneHandle = activeSceneHandle;
            Logger.InvalidInfo("No pool found! Getting pool");
            Pool = GameObject.FindWithTag("ModalSpawner");
            if (Pool != null)
            {
                CachePoolComponents(Pool);
                return (Pool, false);
            }
        }

        Logger.InvalidInfo("No pool found in scene! Modals will be spawned in the default pool");
        Pool = Instantiate(ModalPoolTemplate);
        CachePoolComponents(Pool);
        return (Pool, true);
    }

    private void CachePoolComponents(GameObject pool)
    {
        if (pool == null)
        {
            _cachedPoolRef = null;
            _cachedPoolCanvas = null;
            _cachedPoolScaler = null;
            return;
        }
        if (!ReferenceEquals(pool, _cachedPoolRef) || _cachedPoolCanvas == null || _cachedPoolScaler == null)
        {
            _cachedPoolRef = pool;
            _cachedPoolCanvas = pool.GetComponent<Canvas>();
            _cachedPoolScaler = pool.GetComponent<CanvasScaler>();
        }
    }

    public void OpenModal(ModalConfig config)
    {
        UnityThread.executeInUpdate(() =>
        {
            _savedCursorVisibility = MouseMgr.Visibility;
            _direction = config.direction;

            if (HasOpeningModal && (OpeningModalConfigs.LastOrDefault()?.shouldCloseOnOpenAnother ?? false))
            {
                CloseModal(onModalClosed: () => OpenModal(config));
                return;
            }

            StartCoroutine(IE_OpenModal(config));
        });
    }

    private IEnumerator IE_OpenModal(ModalConfig config)
    {
        
        if (config.shouldPreventDuplicate && OpeningModalConfigs.Any(c => c.prefab == config.prefab))
        {
            Logger.InvalidInfo("Preventing duplicate modal");
            yield break;
        }
        
        if (!config.prefab)
        {
            Logger.InvalidInfo("No modal prefab found!");
            yield break;
        }

        var poolData = GetPool();
        var pool = Pool;
        CachePoolComponents(pool);
        var canvas = _cachedPoolCanvas;
        if (canvas != null)
        {
            if (canvas.worldCamera != ModalViewingCamera) canvas.worldCamera = ModalViewingCamera;
            if (canvas.renderMode != RenderMode.ScreenSpaceCamera) canvas.renderMode = RenderMode.ScreenSpaceCamera;
            if (canvas.overrideSorting) canvas.overrideSorting = false;
            if (canvas.sortingLayerName != "Modals") canvas.sortingLayerName = "Modals";
        }

        var scaler = _cachedPoolScaler;
        if (scaler != null)
        {
            if (scaler.referenceResolution != DefaultModalReferenceResolution) scaler.referenceResolution = DefaultModalReferenceResolution;
            if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            var targetMatch = Common.IsTablet ? 0.35f : 1f;
            if (!Mathf.Approximately(scaler.matchWidthOrHeight, targetMatch)) scaler.matchWidthOrHeight = targetMatch;
        }

        GameObject backdrop = null;
        GameObject createdModal = null;
        
        if (config.backdropType != ModalBackdropType.None)
        {
            ToggleBlur(true);

            // Init backdrop
            backdrop = Instantiate(BackdropPrefab);
            backdrop.transform.SetParent(pool.transform, false);
            backdrop.GetComponent<ModalBackdrop>().CanDismiss = config.shouldDismissOnOutsideClick;

            config.backdropInstance = backdrop;

            if (config.backdropType == ModalBackdropType.Transparent)
            {
                backdrop.TryGetComponent(out Image bgImage);
                if (bgImage != null)
                {
                    bgImage.color = new Color(0f, 0f, 0f, 0f);
                }
            }
            else
            {
                backdrop.GetComponent<ModalBackdrop>().AnimateFadeIn();
            }
        }

        // Init modal
        createdModal = Instantiate(config.prefab, pool.transform);

        var modalCanvas = createdModal.GetComponent<Canvas>();
        if (modalCanvas == null)
        {
            modalCanvas = createdModal.AddComponent<Canvas>();
        }
        var uiLayer = config.isSystemModal ? UILayer.System : UILayer.Popup;
        var uiEntry = UIManager.Instance.TrackEntry(uiLayer, config.prefab.name, config);
        var modalSortingOrder = uiEntry.SortingOrder;
        var modalRaycaster = createdModal.GetComponent<GraphicRaycaster>() ;
        if (modalRaycaster == null)
        {
            modalRaycaster = createdModal.AddComponent<GraphicRaycaster>();
        }
        
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingLayerName = config.isSystemModal ? "SystemModal" : "Modals";
        modalCanvas.sortingOrder = modalSortingOrder;
        if (config.backdropInstance != null)
        {
            var backdropCanvas = backdrop.GetComponent<Canvas>();
            if (backdropCanvas == null)
            {
                backdropCanvas = backdrop.AddComponent<Canvas>();
            }
            var backdropRaycaster = backdrop.GetComponent<GraphicRaycaster>();
            if (backdropRaycaster == null)
            {
                backdropRaycaster = backdrop.AddComponent<GraphicRaycaster>();
            }
            
            backdropCanvas.overrideSorting = true;
            backdropCanvas.sortingLayerName = config.isSystemModal ? "SystemModal" : "Modals";
            backdropCanvas.sortingOrder = modalSortingOrder - 1;
        
        }

        createdModal.SetLayerRecursively(LayerMask.NameToLayer("Modal"), LayerMask.NameToLayer("FX"));
        config.modalInstance = createdModal;
        config.sortingOrder = modalSortingOrder;
        _uiEntries[config] = uiEntry;
        config.onBeforeAnimating?.Invoke(createdModal);
        OpeningModalConfigs.Add(config);

        InitModal(
            config.customX,
            config.customY,
            scale:config.customScale??1,
            fixBlurUI: config.backdropType == ModalBackdropType.Blur,
            shouldAnimate: config.shouldAnimate,
            isActionPopup: config.isActionPopup);

        config.onAfterAnimation?.Invoke(createdModal);

        MouseMgr.SetVisible(true);
    }

    public void OpenModal(
        GameObject modalPrefab,
        Action<GameObject> onModalSpawned = null,
        Action<GameObject> onBeforeModalSpawn = null,
        ModalBackdropType backdropType = ModalBackdropType.Blur,
        float? customX = null, float? customY = null, float? scale=null,
        ModalSlideDirection direction = ModalSlideDirection.FromBottom,
        bool showPopupAnimation = true,
        bool isOverlap = false,
        bool canDismissByClickingBackdrop = false,
        bool isSystemModal = false,
        bool isActionPopup = false,
        bool shouldPreventDuplicate = false
        )
    {

        OpenModal(new ModalConfig()
        {
            prefab = modalPrefab,
            onAfterAnimation = onModalSpawned,
            onBeforeAnimating = onBeforeModalSpawn,
            backdropType = backdropType,
            customX = customX,
            customY = customY,
            customScale = scale,
            direction = direction,
            shouldAnimate = showPopupAnimation,
            shouldCloseOnOpenAnother = isOverlap,
            shouldDismissOnOutsideClick = canDismissByClickingBackdrop,
            isSystemModal = isSystemModal,
            isActionPopup = isActionPopup,
            shouldPreventDuplicate = shouldPreventDuplicate
        });
    }

    private void InitBackdrop(ModalConfig config)
    {
        if (config.backdropInstance == null) return;

        config.backdropInstance.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
        config.backdropInstance.transform.localPosition = new Vector3(
            config.backdropInstance.transform.localPosition.x,
            config.backdropInstance.transform.localPosition.y, 0);
    }

    private void InitModal(
        float? customX = null,
        float? customY = null,
        float scale = 1,
        bool fixBlurUI = true,
        bool shouldAnimate = true,
        bool isActionPopup = false)
    {
        // if(fixBlurUI) BlurCanvasPath.Instance?.Show();
        var config = OpeningModalConfigs.Last();
        InitBackdrop(config);

        config.modalInstance.transform.localScale = new Vector3(
            (float)(scale ) ,
            (float)(scale ),
            (float)(scale ));
        config.modalInstance.transform.position = new Vector2(
            customX ?? config.modalInstance.transform.position.x,
            customY ?? config.modalInstance.transform.position.y
        );
        config.modalInstance.transform.localPosition = new Vector3(
            config.modalInstance.transform.localPosition.x,
            config.modalInstance.transform.localPosition.y, 0);


        if (!shouldAnimate) return;
        var modalRT = config.modalInstance.transform.GetComponent<RectTransform>();
        if (!modalRT) return;
        StartCoroutine(IE_AnimateModal(modalRT, true, customX, customY, isActionPopup));
    }

    public void CloseModal(GameObject modalToBeClosed = null, Action onModalClosed = null, bool shouldCloseSystemModalOnly = false)
    {
        UnityThread.executeCoroutine(IE_CloseModal(modalToBeClosed, onModalClosed, shouldCloseSystemModalOnly));
    }

    private static void KillTweensOnHierarchy(GameObject root)
    {
        if (root == null) return;
        DOTween.Kill(root);
        DOTween.Kill(root.transform);
        var canvasGroups = root.GetComponentsInChildren<CanvasGroup>(true);
        for (var i = 0; i < canvasGroups.Length; i++)
        {
            var cg = canvasGroups[i];
            if (cg != null) DOTween.Kill(cg);
        }
    }

    private void DestroyInstance(ModalConfig config)
    {
        try
        {
            if (config.modalInstance != null)
            {
                KillTweensOnHierarchy(config.modalInstance);
                Destroy(config.modalInstance);
            }
            if (config.backdropInstance == null) return;

            var backdrop = config.backdropInstance;
            backdrop.TryGetComponent(out ModalBackdrop modalBackDrop);

            if (modalBackDrop != null)
            {
                modalBackDrop.AnimateFadeOut(() =>
                {
                    if (backdrop != null)
                    {
                        KillTweensOnHierarchy(backdrop);
                        Destroy(backdrop);
                    }
                });
            }
            else
            {
                KillTweensOnHierarchy(backdrop);
                Destroy(backdrop);
            }
        }
        catch (Exception) { }
    }

    [Button("Close all modals")]
    public void CleanUp()
    {
        for (var i = 0; i < OpeningModalConfigs.Count; i++)
        {
            var cfg = OpeningModalConfigs[i];
            if (cfg == null) continue;
            KillTweensOnHierarchy(cfg.modalInstance);
            KillTweensOnHierarchy(cfg.backdropInstance);
        }
        ReleaseTrackedEntries();
        OpeningModalConfigs.Clear();
        ToggleBlur(false);
        _cachedPoolRef = null;
        _cachedPoolCanvas = null;
        _cachedPoolScaler = null;
        _lastPoolSearchSceneHandle = int.MinValue;
    }

    private IEnumerator IE_CloseModal(GameObject modalToBeClosed = null, Action onModalClosed = null, bool shouldCloseSystemModalOnly = false)
    {
        if (!HasOpeningModal) yield return null;
        var config = OpeningModalConfigs.FirstOrDefault(c => c.modalInstance == modalToBeClosed);
        if (shouldCloseSystemModalOnly) config = OpeningModalConfigs.LastOrDefault(c => c.isSystemModal);

        config ??= OpeningModalConfigs.LastOrDefault();

        if (config != null)
        {
            if (config.modalInstance != null)
            {
                var modalRT = config.modalInstance.GetComponent<RectTransform>();
                if (!modalRT) yield return null;
            }

            OpeningModalConfigs.Remove(config);
            RemoveTrackedEntry(config);
            DestroyInstance(config);

            if (!HasModalWithBlurringBackdrop) ToggleBlur(false);

            // BlurCanvasPath.Instance?.Hide();
        }
        
        if (!HasOpeningModal)
        {
            var cameraData = GetBlurringCameraData();
            if (cameraData != null && cameraData.renderPostProcessing)
            {
                cameraData.renderPostProcessing = false;
            }
            _hasBlurState = true;
            _isBlurActive = false;

            yield return null;
            MouseMgr.SetVisible(_savedCursorVisibility);
        }

        onModalClosed?.Invoke();
    }

    private IEnumerator IE_AnimateModal(RectTransform rt, bool isOpen = false, float? posX = null, float? posY = null, bool isActionPopup = false)
    {
        if (rt == null) yield break;

        rt.anchoredPosition = new Vector3(
            posX ?? 0,
            posY ?? 0,
            0
        );

        var vectorY = -1000f;
        var duration = ModalAnimationDuration;

        if (isActionPopup)
        {
            // vectorY = -100f;
            vectorY = 50;
            duration = 0.25f;
        }

        var vector = new Vector3(
            rt.anchoredPosition.x, vectorY, 0
        );

        switch (_direction)
        {
            case ModalSlideDirection.FromRight:
                vector = new Vector3(
                    1000f, rt.anchoredPosition.y, 0
                );
                break;
            case ModalSlideDirection.FromLeft:
                vector = new Vector3(
                    -1000f, rt.anchoredPosition.y, 0
                );
                break;
            case ModalSlideDirection.FromBottom:
                break;
                // default:
                //     throw new ArgumentOutOfRangeException();
        }

        DOTween.Kill(rt);
        Tween infoTween = rt.DOAnchorPos(vector, duration)
            .From()
            .SetEase(Ease.InOutQuart)
            .SetUpdate(true);
        yield return infoTween.WaitForCompletion();
        yield return null;
    }

    public void ShowError(string title = "Oops",
        string message = "Something went wrong!!\nPlease try again later.",
        Action onOk = null,
        string okText = "Return",
        Action<AlertController> onModalSpawned = null,
        string imagePath = null,
        bool showPopupAnimation = false,
        ModalBackdropType backdropType = ModalBackdropType.DarkOverlay
        )
    {
        ShowAlert(title, message, onOk, okText, onModalSpawned, imagePath, showPopupAnimation, backdropType);
    }

    public void ShowAlert(
        string title = "",
        string message = "",
        Action onOk = null,
        string okText = null,
        Action<AlertController> onModalSpawned = null,
        string imagePath = null,
        bool shouldAnimate = true,
        ModalBackdropType backdropType = ModalBackdropType.Blur
        )
    {
        OpenModal(new ModalConfig()
        {
            prefab = AlertTemplate,
            isSystemModal = true,
            onBeforeAnimating = modal =>
            {
                if (onModalSpawned == null) return;
                var controller = modal.GetComponent<AlertController>();
                onModalSpawned.Invoke(controller);
            },
            onAfterAnimation = modal =>
            {
                var controller = modal.GetComponent<AlertController>();
                controller.title.text = title;
                controller.message.text = message;
                if (imagePath is not null)
                {
                    var fallbackPath = $"avatar/frame_avatar_null.png";
                    StartCoroutine(Common.loadSprite(imagePath, (image, data, sprite) =>
                    {
                        if (controller.image is null) return;
                        controller.imageContainer.SetActive(true);
                        controller.image.sprite = sprite;
                    }, fallbackImage: fallbackPath));
                }
                if (okText != null) controller.okText.text = okText;
                controller.cancelBtn.SetActive(false);
                controller.onOk = new Task(() => {
                   UnityThread.executeInUpdate(() =>
                   {
                       controller.imageContainer.SetActive(false);
                       controller.image.sprite = null;
                       onOk?.Invoke();
                       CloseModal(modal);
                   });
                });
            },
            shouldAnimate = shouldAnimate,
            backdropType = backdropType,
            shouldDismissOnOutsideClick = false
        });
    }
    // weird naming ._.
    public void ShowAlertButCloseBeforeExecuteOK(
        string title = "",
        string message = "",
        Action onOk = null,
        string okText = null,
        Action<AlertController> onModalSpawned = null,
        string imagePath = null,
        bool shouldAnimate = true,
        ModalBackdropType backdropType = ModalBackdropType.Blur
    )
    {
        OpenModal(new ModalConfig()
        {
            prefab = AlertTemplate,
            isSystemModal = true,
            onBeforeAnimating = modal =>
            {
                if (onModalSpawned == null) return;
                var controller = modal.GetComponent<AlertController>();
                onModalSpawned.Invoke(controller);
            },
            onAfterAnimation = modal =>
            {
                var controller = modal.GetComponent<AlertController>();
                controller.title.text = title;
                controller.message.text = message;
                if (imagePath is not null)
                {
                    var fallbackPath = $"avatar/frame_avatar_null.png";
                    StartCoroutine(Common.loadSprite(imagePath, (image, data, sprite) =>
                    {
                        if (controller.image is null) return;
                        controller.imageContainer.SetActive(true);
                        controller.image.sprite = sprite;
                    }, fallbackImage: fallbackPath));
                }
                if (okText != null) controller.okText.text = okText;
                controller.cancelBtn.SetActive(false);
                controller.onOk = new Task(() => {
                    UnityThread.executeInUpdate(() =>
                    {
                        controller.imageContainer.SetActive(false);
                        controller.image.sprite = null;
                        CloseModal(modal);
                        onOk?.Invoke();
                    });
                });
            },
            shouldAnimate = shouldAnimate,
            backdropType = backdropType,
            shouldDismissOnOutsideClick = false
        });
    }
       public void ShowRewardArena(
        string title = "",
        Action onOk = null,
        bool shouldAnimate = false,
        bool shouldCloseAfterOk = false,
        ModalBackdropType backdropType = ModalBackdropType.Blur,
        bool isSystemModal = false,
        bool isActionPopup = false,
        JArray Rewards = null
    ){
        OpenLazyModal(
            RewardModal_2_Reference,
            () => _rewardModal_2,
            modal => _rewardModal_2 = modal,
            prefab => OpenModal(new ModalConfig()
            {
                prefab = prefab,
                onAfterAnimation = modal =>
                {
                    var controller = modal.GetComponent<RewardController>();
                    controller.title.text = title;
                    controller.SetUpReward(Rewards, true);
                    controller.onOk = new Task(() =>
                    {
                        UnityThread.executeInUpdate(() =>
                        {
                            onOk?.Invoke();
                            if (shouldCloseAfterOk) CloseModal(modal);
                        });
                    });
                },
                shouldAnimate = shouldAnimate,
                backdropType = backdropType,
                shouldDismissOnOutsideClick = true,
                isSystemModal = isSystemModal,
                isActionPopup = isActionPopup
            }));
    }
    public void ShowReward(
        string title = "",
        Action onOk = null,
        bool shouldAnimate = true,
        bool shouldCloseAfterOk = false,
        ModalBackdropType backdropType = ModalBackdropType.Blur,
        bool isSystemModal = false,
        bool isActionPopup = false,
        JArray Rewards = null
    ){
        OpenLazyModal(
            RewardModal_1_Reference,
            () => _rewardModal_1,
            modal => _rewardModal_1 = modal,
            prefab => OpenModal(new ModalConfig()
            {
                prefab = prefab,
                onAfterAnimation = modal =>
                {
                    var controller = modal.GetComponent<RewardController>();
                    controller.title.text = title;
                    controller.SetUpReward(Rewards);
                    controller.onOk = new Task(() =>
                    {
                        UnityThread.executeInUpdate(() =>
                        {
                            onOk?.Invoke();
                            if (shouldCloseAfterOk) CloseModal(modal);
                        });
                    });
                },
                shouldAnimate = shouldAnimate,
                backdropType = backdropType,
                shouldDismissOnOutsideClick = false,
                isSystemModal = isSystemModal,
                isActionPopup = isActionPopup
            }));
    }
    public void ShowConfirm(
        string title = "",
        string message = "",
        Action onOk = null,
        Action onCancel = null,
        string okText = null,
        string cancelText = null,
        Action<AlertController> onModalSpawned = null,
        bool shouldAnimate = true,
        bool shouldCloseAfterOk = false,
        ModalBackdropType backdropType = ModalBackdropType.Blur,
        bool isSystemModal = false,
        bool isActionPopup = false,
        bool IsInviteArena = false
        )
    {
        Coroutine inviteCoroutine;
        if(IsInviteArena){
            inviteCoroutine = StartCoroutine(Common.delayCoroutine(GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC,()=>{
                inviteCoroutine = null;
                onCancel?.Invoke();
                CloseModal();
            }));
            onOk += () =>
            {
                if(inviteCoroutine != null) StopCoroutine(inviteCoroutine);
            } ;
            onCancel += () => 
            {
                if(inviteCoroutine != null) StopCoroutine(inviteCoroutine);
            };
        }
        OpenModal(new ModalConfig()
        {
            prefab = AlertTemplate,
            onBeforeAnimating = modal =>
            {
                if (onModalSpawned == null) return;
                var controller = modal.GetComponent<AlertController>();
                onModalSpawned.Invoke(controller);
            },
            onAfterAnimation = modal =>
            {
                var controller = modal.GetComponent<AlertController>();
                controller.title.text = title;
                controller.message.text = message;

                if (okText != null) controller.okText.text = okText;
                if (cancelText != null) controller.cancelText.text = cancelText;
                controller.onOk = new Task(() => {
                    UnityThread.executeInUpdate(() =>
                    {
                        onOk?.Invoke();
                        if (shouldCloseAfterOk) CloseModal(modal);
                    });
                });
                controller.onCancel = new Task(() =>
                {
                    UnityThread.executeInUpdate(() => {
                        onCancel?.Invoke();
                        CloseModal(shouldCloseSystemModalOnly: true);
                    });
                });
            },
            shouldAnimate = shouldAnimate,
            backdropType = backdropType,
            shouldDismissOnOutsideClick = false,
            isSystemModal = isSystemModal,
            isActionPopup = isActionPopup
        });
    }
    public void ShowQuestChallengeAbandonConfirm(
        string title = "",
        string message = "",
        string resourceId = null,
        int resourceAmount = 0,
        Action onOk = null,
        Action onCancel = null,
        string okText = null,
        string cancelText = null,
        Action<ConfirmController> onModalSpawned = null,
        bool shouldAnimate = true,
        ModalBackdropType backdropType = ModalBackdropType.Blur
    )
    {
        OpenModal(new ModalConfig()
        {
            prefab = ConfirmTemplate,
            onBeforeAnimating = modal =>
            {
                if (onModalSpawned == null) return;
                var controller = modal.GetComponent<ConfirmController>();
                onModalSpawned.Invoke(controller);
            },
            onAfterAnimation = modal =>
            {
                var controller = modal.GetComponent<ConfirmController>();

                controller.reverseButtons = true;

                controller.title.text = title;
                controller.message.text = message;
                if (resourceId != null)
                {
                    Logger.Info("In form", resourceId);
                    Logger.Info("In form", resourceAmount.ToString());
                    controller.SetResource(resourceId, resourceAmount);
                }

                if (okText != null) controller.okText.text = okText;
                if (cancelText != null) controller.cancelText.text = cancelText;
                controller.onOk = new Task(() => {
                    UnityThread.executeInUpdate(onOk);
                });
                controller.onCancel = new Task(() => {
                    UnityThread.executeInUpdate(() => {
                        onCancel?.Invoke();
                        CloseModal();
                    });
                });

            },
            shouldAnimate = shouldAnimate,
            backdropType = backdropType,
            shouldDismissOnOutsideClick = false
        });
    }

    public void ShowRewards(
        Dictionary<RewardType, List<string>> rewardIdByType,
        bool isRandom = false,
        Action onModalSpawned = null,
        Action onComplete = null,
        bool shouldDestroyLastScene = true)
    {
        UnityThread.executeInUpdate(() =>
        {
            StartCoroutine(IE_ShowRewardsScene(rewardIdByType, isRandom,onModalSpawned, onComplete, shouldDestroyLastScene));
        });
    }

    public void HidePool()
    {
        if (HasModalWithBlurringBackdrop)ToggleBlur(false);
        GetPool().Item1.SetActive(false);
    }
    public void ShowPool()
    {
        if (HasModalWithBlurringBackdrop)ToggleBlur(true);
        GetPool().Item1.SetActive(true);

    }
    
    public void ToggleBlur(bool isShow)
    {
        if (BlurringProcessingVolume == null) return;
        var targetWeight = isShow ? 1f : 0f;
        var cameraData = GetBlurringCameraData();
        if (_hasBlurState && _isBlurActive == isShow &&
            Mathf.Approximately(BlurringProcessingVolume.weight, targetWeight) &&
            (cameraData == null || cameraData.renderPostProcessing == isShow))
        {
            return;
        }
        _hasBlurState = true;
        _isBlurActive = isShow;
        if (cameraData != null && cameraData.renderPostProcessing != isShow)
        {
            cameraData.renderPostProcessing = isShow;
        }
        if (!Mathf.Approximately(BlurringProcessingVolume.weight, targetWeight))
        {
            BlurringProcessingVolume.weight = targetWeight;
        }
    }

    private IEnumerator IE_ShowRewardsScene(
        Dictionary<RewardType, List<string>> rewardIdByType,
        bool isRandom,
        Action onModalSpawned = null,
        Action onComplete = null,
        bool shouldDestroyLastScene = true)
    {
        yield return null;

        var SCENE_SCALE_AMOUNT = 0.0093f;
        // Show reward subscene respectively

        var keys = rewardIdByType.Keys.ToList();
        for (var index = 0; index < keys.Count; index++)
        {
            var key = keys[index];
            var isLastKey = index == keys.Count - 1;
            if (rewardIdByType[key] == null) continue;
            switch (key)
            {
                case RewardType.Unit:
                    {
                        foreach (var unitRewardId in rewardIdByType[key])
                        {
                            if (string.IsNullOrEmpty(unitRewardId)) continue;
                            MysteriousUnitRewardModal controller = null;
                            //gacha unit( carck egg)
                            yield return Common.SpawnPrefab("Assets/Prefabs/Modals/MysteriousRewardModal.prefab", null, objectTemp => {
                                var tempController = objectTemp.GetComponent<MysteriousUnitRewardModal>();
                                controller = tempController;
                                
                                onModalSpawned?.Invoke();
                            });
                            
                            controller.transform.localScale = new Vector3(
                            SCENE_SCALE_AMOUNT,
                            SCENE_SCALE_AMOUNT,
                            SCENE_SCALE_AMOUNT);
                            controller.gameObject.transform.localPosition = new Vector3(
                                controller.gameObject.transform.localPosition.x,
                                controller.gameObject.transform.localPosition.y,
                                0);
                            controller.gameObject.GetComponent<Transform>().localScale = new Vector3(0.01f, 0.01f, 0.01f);
                            
                            var config = Common.gameConfig.Units.First(
                                item => item.unitInfo.id == unitRewardId);
                            
                            controller.onClaimed = () => {
                                Logger.Info("Destroying subscene");
                                if (isLastKey && !shouldDestroyLastScene) return;
                                
                                Destroy(controller.gameObject);
                                Common.CleanAddressable();
                            };
                            yield return controller.Run(config, isRandom);
                        }
                        break;
                    }
                case RewardType.Rune:
                {
                    _prefabModalPopUp = null;
                        foreach (var runeRewardId in rewardIdByType[key])
                        {
                            MysteriousCardRewardScene controller = null;
                            if (string.IsNullOrEmpty(runeRewardId)) continue;
                            //GACHA RUNE
                            GameObject CardRewardObject = null;
                          
                            if (_prefabModalPopUp == null)
                            {
                               GameObject objLoading= ShowLoading(); //if first download -> need loading bar
                                yield return Common.SpawnPrefab("Assets/Prefabs/Subscenes/MysteriousCardReward(Mobile).prefab", null, CardRewardObejctTemp => {
                                    CardRewardObject = CardRewardObejctTemp;
                                    CardRewardObject.transform.parent = this.gameObject.transform;
                                    CardRewardObject.SetActive(false);
                                    _prefabModalPopUp = CardRewardObject;
                                });
                                Destroy(objLoading);//after load success popupGaChaRune -> destroy loading bar
                            }
                          
                          
                            OpenModal(new ModalConfig()
                            {
                                prefab = _prefabModalPopUp,
                                onBeforeAnimating = modal =>
                                {
                                    modal.SetActive(true);
                                    controller = modal.GetComponent<MysteriousCardRewardScene>();
                                },
                                onAfterAnimation = modal =>
                                {
                                    modal.TryGetComponent(out Canvas canvas);
                                    if (!canvas.overrideSorting)
                                    {
                                        canvas.overrideSorting = true;
                                    }
                                },
                                shouldAnimate = false,
                                backdropType = ModalBackdropType.Blur
                            });
                            
                            yield return new WaitUntil(() => controller != null);

                            // Get card info
                            var info = CardInfo.init("NEW|" + runeRewardId);
                            if (info == null) continue;
                            var config = new CardConfig(info);
                            
                            controller.onClaimed = () => {
                                Logger.Info("Destroying subscene");
                                if (isLastKey && !shouldDestroyLastScene) return;

                                CloseModal(controller.gameObject);
                             
                            };

                            yield return controller.Run(config.cardInfo);

                        }

                        break;
                    }
            }
        }

        onComplete?.Invoke();
    }


    public void ShowObtainableItems(
        List<ObtainableItem> items,
        ObtainableItemType type,
        string popupTitle = "Obtained",
        Action<GameObject, int> OnItemAtIndexShown = null,
        Action OnClaim1 = null,
        Action OnClaim2 = null,
        bool canClaim2 = false,
        int maxColumns = 3
    )
    {
       // StartCoroutine(ShowObtainableItemsCoroutine(items, type, popupTitle, OnItemAtIndexShown, OnClaim1, OnClaim2, canClaim2, maxColumns));
       OpenModal(new ModalConfig()
       {
           prefab = ObtainableItemPopupTemplate, 
           onBeforeAnimating = modal => {
               var controller = modal.GetComponent<ObtainableItemPopupController>();
               controller.AnimateItems();
           }, 
           onAfterAnimation = modal =>
           {
               var controller = modal.GetComponent<ObtainableItemPopupController>();
               controller.title.text = popupTitle;
               controller.OnClaim1 = OnClaim1;
               controller.canClaim2 = canClaim2;
               controller.OnClaim2 = OnClaim2;
               controller.RenderItems(type, items);
           }, 
           shouldAnimate = false, 
           backdropType=  ModalBackdropType.Blur 
       });  
    }



    public void ShowObtainableBuilding(
    RpcResource buildingData,
    Action OnClaim1 = null,
    Action OnClaim2 = null,
    bool canClaim2 = false
)
    {
        //StartCoroutine(ShowObtainableBuildingCoroutine(buildingData, OnClaim1, OnClaim2, canClaim2));
        OpenModal(new ModalConfig()
        {
            prefab = ObtainableBuildingPopupTemplate,
            onBeforeAnimating = modal =>
            {
                var controller = modal.GetComponent<ObtainableBuildingPopupController>();
                controller.OnClaim1 = OnClaim1;
                controller.canClaim2 = canClaim2;
                controller.OnClaim2 = OnClaim2;
                controller.Render(buildingData);
            },
            shouldAnimate = false,
            backdropType = ModalBackdropType.Blur
        });
    }
    

    public void OpenGameModeTutorial(string header, string content, int bgIndex, Action onClick)
    {
       /* OpenModal(
            GameModeTutorialModal,
            onModalSpawned: (modal) =>
            {
                var controller = modal.GetComponent<GameModeTutorialModal>();
                controller.SetData(
                    header,
                    bgIndex,
                    content
                );

                controller.onButtonClick = onClick;
            }
        );*/
    }

    public void OpenLevelUpModal(int level)
    {
        if (_popUpLevelUp)
        {
            _popUpLevelUp.Show(level);

            return;
        }

        OpenLazyModal(
            LevelUpModal_Reference,
            () => _levelUpModal,
            modal => _levelUpModal = modal,
            prefab => OpenModal(
                prefab,
                onModalSpawned: (modal) =>
                {
                    var popup = modal.GetComponent<PopUpLevelUp>();
                    popup.Show(level);

                    var canvas = modal.GetComponent<Canvas>();
                    canvas.sortingOrder = -1;

                    popup.FxSortingGroup.sortingLayerName = "Modals";
                    popup.FxSortingGroup.sortingOrder = canvas.sortingOrder - 1;

                    _popUpLevelUp = popup;
                },
                showPopupAnimation: false,
                isSystemModal: false,
                backdropType: ModalBackdropType.None
            ));
    }

    public GameObject ShowLoading()
    {
        GameObject obj = Common.duplicateObject(loadingPrefab);
        _loadingObj.Add(obj);
        return obj;
    }
    public void ClearLoading(){
        foreach(var e in _loadingObj) {
            if(e != null && !e.IsDestroyed()) Destroy(e);
        }
        _loadingObj.Clear();
    }

    private void OnDestroy()
    {
        //clear temp modalSpawm after close modal
        _prefabModalPopUp = null;
        ReleaseTrackedEntries();
        if (Instance == this)
        {
            ReleaseModals();
        }
    }

    private void RemoveTrackedEntry(ModalConfig config)
    {
        if (config == null) return;
        if (_uiEntries.TryGetValue(config, out var entry))
        {
            _uiEntries.Remove(config);
            UIManager.Instance.RemoveEntry(entry);
        }
        else
        {
            UIManager.Instance.RemoveEntryByPayload(config);
        }
    }

    private void ReleaseTrackedEntries()
    {
        if (_uiEntries.Count == 0) return;
        foreach (var entry in _uiEntries.Values)
        {
            UIManager.Instance.RemoveEntry(entry);
        }
        _uiEntries.Clear();
    }

    #region Lazy load prefabs via UIManager

    private void OpenLazyModal(
        AssetReference modalReference,
        Func<GameObject> getCached,
        Action<GameObject> setCached,
        Action<GameObject> onReady)
    {
        var key = UIManager.ResolveKey(modalReference);
        if (string.IsNullOrEmpty(key))
        {
            var fallback = getCached?.Invoke();
            if (fallback != null) onReady?.Invoke(fallback);
            return;
        }

        var cached = getCached?.Invoke();
        if (cached != null && UIManager.Instance.TryGetCachedPrefab(key, out var activePrefab))
        {
            setCached?.Invoke(activePrefab);
            onReady?.Invoke(activePrefab);
            return;
        }

        if (!UIManager.Instance.TryBeginOpen(key))
        {
            return;
        }

        OpenLazyModalAsync(key, setCached, onReady).Forget();
    }

    private async UniTaskVoid OpenLazyModalAsync(
        string key,
        Action<GameObject> setCached,
        Action<GameObject> onReady)
    {
        GameObject prefab = null;
        try
        {
            prefab = await UIManager.Instance.AcquirePrefabAsync(key);
        }
        finally
        {
            UIManager.Instance.EndOpen(key);
        }

        if (this == null || prefab == null) return;
        setCached?.Invoke(prefab);
        onReady?.Invoke(prefab);
    }

    private void ReleaseModals()
    {
        UIManager.Instance.ReleasePrefab(RewardModal_1_Reference);
        UIManager.Instance.ReleasePrefab(RewardModal_2_Reference);
        UIManager.Instance.ReleasePrefab(LevelUpModal_Reference);
        _rewardModal_1 = null;
        _rewardModal_2 = null;
        _levelUpModal = null;
    }

    #endregion
}