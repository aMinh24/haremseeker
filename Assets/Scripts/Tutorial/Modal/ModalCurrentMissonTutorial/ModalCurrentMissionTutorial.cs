using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using DG.Tweening;
using dnntung.Tutorial;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ModalCurrentMissionTutorial : MonoBehaviour
{
    [Header("Tutorial Handler")] [SerializeField]
    private TutorialSignalHandler _handler;
    
    [Header("DATA")] 
    private BaseTutorialMissionContent _currentMission; //NEED SET DATA BEFORE RENDER UI

    [Header("UI Element")] [SerializeField]
    private Transform _containerTf;
    [SerializeField]
    private TMP_Text textNameTask;
    [SerializeField] private GameObject BodyModal;
    [SerializeField] private Button btnToggle;
    [SerializeField] private Transform parentReward;
    [SerializeField] private Transform parentTask;
    public Button ClaimBtn;
    [Header("Prefab")] 
    [SerializeField] private GameObject PrefabDetailReward;
    [SerializeField] private ItemTask PrefabDetailTask;
    [SerializeField] private GameObject ModalNotiGuides;
    [Header("Modal")] [SerializeField] private GameObject ModalSuccesTutorial;
    [Header("Variable")] private bool _toggleBody = false;
    [Header("Content fitter refresh")]
    [SerializeField]
    ContentFitterRefresh FitterRefreshMain;
    [SerializeField]
    ContentFitterRefresh FitterRefreshBody;
    [Header("DEBUG")] [SerializeField] private int indexMission = 0;

    [Header("TutorialSignalHandler")] 
    public TutorialSignalHandler tutorialSignalHandler;
    
    private readonly Throttle _throttle = new Throttle(1);

    private Coroutine _renderer;
    private void Awake()
    {
        _containerTf.gameObject.SetActive(false);
        btnToggle.onClick.AddListener(ToggleBodyModal);
        
        ClaimBtn.onClick.AddListener( () =>
        {
            _throttle.Run(async () =>
            {
                await ClaimAchievement();
            });
        });
    }

    [Button]
    private void RefreshLayout()
    {
        FitterRefreshMain.RefreshContentFitters();
        // FitterRefreshBody.RefreshContentFitters();
    }

    [Header("DEBUG ONLY")] [SerializeField]
    private string _missionId;
    [SerializeField] private float hideAnchorX;
    
    
    [Button]
    private void TestRenderMission()
    {
        var mission = GetMissonById(_missionId);
        if (mission != null)
        {
            _currentMission = mission;
            RenderUI(reRender:true);
        }
    }

    private IEnumerator Start()
    {
        while (_handler != null && !_handler.IsLoaded)
        {
            yield return new WaitForSeconds(0.2f);
        }
        
        Logger.Info("@dnntung: Tutorial Handler is loaded");
        var tutorial = Common.gameConfig?.Tutorial;
        if (tutorial?.Data == null) yield break;
      
        _currentMission = GetMissonById(tutorial.Data.CurrentMissionId);
        if (tutorial.Data.CompletedAt != null) _currentMission = null;
        if (_currentMission != null)
        {
            Logger.Info("@dnntung: Current mission: " + JsonConvert.SerializeObject(_currentMission));
            if (_containerTf != null) _containerTf.gameObject.SetActive(tutorial.Data.CompletedAt == null);
            RenderUI(onComplete: () =>
            {
                Common.gameConfig?.Tutorial?.BroadcastLatestSignal();
            });
            
            var progress = tutorial.Data.Progress?.FirstOrDefault(p =>
                p != null && p.Id == tutorial.Data.CurrentMissionId);
            
            if (ClaimBtn != null) ClaimBtn.gameObject.SetActive(progress?.IsCompleted ?? false);
        }
        tutorial.OnNewSignal += HandleSignal;

        if (string.IsNullOrEmpty(tutorial.Data.CurrentMissionId) && _handler != null)
        {
            Logger.Info("@dnntung: IsBroadcasting =" + tutorial.IsBroadcasting);
            _handler.TryInitNewMission();
        }
    }
    
    private void OnDestroy()
    {
        if (Common.gameConfig?.Tutorial != null)
        {
            Common.gameConfig.Tutorial.OnNewSignal -= HandleSignal;
        }
    }

    #region Flow

    private async void HandleSignal(TutorialSignalData signalData)
    {
        if (!isActiveAndEnabled) return;
        var tutorial = Common.gameConfig?.Tutorial;
        if (signalData == null || tutorial?.Data == null) return;

        switch (signalData.Signal)
        {
            case TutorialSignal.TaskCompleted:
            {
                StartCoroutine(Common.delayCoroutine(3f, () =>
                {
                    string id = signalData.Data?.MissionId;
                    var missionProgress = Common.gameConfig?.Tutorial?.Data?.Progress?.FirstOrDefault(i => i != null && i.Id == id);
                    if (missionProgress?.Tasks == null) return;
                
                    var statusTask = missionProgress.Tasks.Select(i => i ? StatusTask.complete : StatusTask.UnComplete).ToList();
                    RenderTask(statusTask);
                }));
                break;
            }
            case TutorialSignal.TuturialCompleted:
            {
                if (_containerTf != null) _containerTf.gameObject.SetActive(tutorial.Data.CompletedAt == null);
                break;
            }
            case TutorialSignal.MissionUpdated:
            {
                await ToggleSlidingAnim(false);
                
                string id = signalData.Data?.MissionId;
                _currentMission = GetMissonById(id);
                if (_currentMission != null && ModalController.Instance != null && ModalSuccesTutorial != null)
                {
                    SoundManager.Instance?.SetBgVolumeFade(0,0.5f);//OFF soundBr when open modal
                    // open modal NEW MISSION
                    ModalController.Instance.OpenModal(ModalSuccesTutorial, modal =>
                        {
                            if (!isActiveAndEnabled) return;
                            ModalSuccessTutorial modalNoti = modal != null ? modal.GetComponent<ModalSuccessTutorial>() : null;
                            if (modalNoti == null) return;
                            modalNoti.SetData(_currentMission);
                            
                            modalNoti.OnModalOpen = ValidateNotify;
                            modalNoti.OnModalClose = ReloadGameFeature;
                            
                            StartCoroutine(modalNoti.DestroyTimer(3f, () =>
                            {
                                SoundManager.Instance?.FadeInBgVolume(0.5f);//OPEN soundBr when CLOSE modal
                                
                                if (_containerTf != null)
                                    _containerTf.gameObject.SetActive(!string.IsNullOrEmpty(Common.gameConfig?.Tutorial?.Data?.CurrentMissionId));
                                RenderUI(reRender:true);

                                ToggleSlidingAnim(true);
                            }));
                        },showPopupAnimation:false,backdropType:ModalBackdropType.Blur);
                }
                break;
            }
        }
        
        var mission = Common.gameConfig?.Tutorial?.Data?.Progress?.FirstOrDefault(i => i != null && i.Id == Common.gameConfig?.Tutorial?.Data?.CurrentMissionId);
        if (ClaimBtn != null) ClaimBtn.gameObject.SetActive(mission?.IsCompleted ?? false);
    }

    private void ValidateNotify(string missionId)
    {
        // _currentMission.CurrentLang.Tasks
    }
    
    private async Task ReloadGameFeature(string missionId)
    {
        Dictionary<string, List<ResourceCategories>> reloadResourceByMissionId =
            new Dictionary<string, List<ResourceCategories>>()
            {
                {
                    "NV1",
                    new List<ResourceCategories>()
                        { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                },
                {
                    "NV2",
                    new List<ResourceCategories>()
                        { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                },
                {
                    "NV3",
                    new List<ResourceCategories>()
                        {ResourceCategories.Resource, ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                },
                {
                    "NV4",
                    new List<ResourceCategories>()
                        {ResourceCategories.Feature, ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                },
                {
                    "NV5",
                    new List<ResourceCategories>()
                        { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                },
                { "NV6", new List<ResourceCategories>() { ResourceCategories.Feature,ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall } },
                { "NV8", new List<ResourceCategories>() { ResourceCategories.Feature } },
                { "NV9", new List<ResourceCategories>() { ResourceCategories.Feature } },
                // { "NV10", new List<ResourceCategories>() { ResourceCategories.Feature } }
            };
        
        if (!string.IsNullOrEmpty(missionId) && reloadResourceByMissionId.TryGetValue(missionId, out var value))
            await GameStorage.ReloadResourceByCategories(value);
    }

    #endregion
    #region Render

    public IEnumerator RenderUI_IE(bool reRender=false, Action onComplete = null)
    {
      
        if (_currentMission == null) yield break;
        if (reRender)
        {
            DestroyAllChill(parentTask);
            DestroyAllChill(parentReward,1);
        
        }
        
        RenderReward();
        var mission = Common.gameConfig?.Tutorial?.Data?.Progress?.FirstOrDefault(i => i != null && i.Id == _currentMission.Id);
        var statusTask = mission?.Tasks?.Select(i => i ? StatusTask.complete : StatusTask.UnComplete).ToList();
        RenderTask(statusTask);
        
        yield return null;
        RefreshLayout();
        
        onComplete?.Invoke();
    }

    public void RefreshCurrentMissionState()
    {
        if (!isActiveAndEnabled) return;
        var tutorial = Common.gameConfig?.Tutorial;
        if (tutorial?.Data == null) return;

        _currentMission = tutorial.Data.CompletedAt != null || string.IsNullOrEmpty(tutorial.Data.CurrentMissionId)
            ? null
            : GetMissonById(tutorial.Data.CurrentMissionId);

        if (_containerTf != null)
        {
            _containerTf.gameObject.SetActive(_currentMission != null);
        }

        if (_currentMission != null)
        {
            if (_renderer != null)
            {
                StopCoroutine(_renderer);
                _renderer = null;
            }
            RenderUI(reRender: true);
        }

        var progress = tutorial.Data.Progress?.FirstOrDefault(p =>
            p != null && p.Id == tutorial.Data.CurrentMissionId);
        if (ClaimBtn != null)
        {
            ClaimBtn.gameObject.SetActive(_currentMission != null && (progress?.IsCompleted ?? false));
        }

        tutorial.BroadcastLatestSignal();
    }

    [Button]
    void ClaimReward()
    {
        if (_currentMission == null) return;
        Common.gameConfig?.Tutorial?.TryClaimReward(_currentMission.Id);
    }
    
    public void RenderUI(bool reRender=false, Action onComplete = null)
    {
        _renderer = StartCoroutine(RenderUI_IE(reRender, onComplete));
    }

    private bool _isShow = false;
    [Button]
    private void ToggleSLide()
    {
        _isShow = !_isShow;
        ToggleSlidingAnim(_isShow);
    }
    
    private async Task ToggleSlidingAnim(bool isShow)
    {
        var rectTransform = transform.GetComponent<RectTransform>();
        var targetX = isShow ? 0 : hideAnchorX;
        rectTransform.DOAnchorPosX(targetX, 0.5f).SetEase(Ease.OutExpo);
        
        await Task.Delay(500);
    }
    
    /// <summary>
    /// Instance item task and set data it (status of this task and string content)
    /// </summary>
    private void RenderTask(List<StatusTask> statusTasks=null)
    {
        DestroyAllChill(parentTask);
        List<BaseTutorialMissionTask> tasks = null;

        var mission = _currentMission?.CurrentLang;
        if (mission == null) return;

        tasks = mission.Tasks?.ToList();
        if (textNameTask != null) textNameTask.text = mission.Name;
        
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                GameObject objItem = Instantiate(PrefabDetailTask.gameObject, parentTask);
                ItemTask task = objItem.GetComponent<ItemTask>();
                bool status = statusTasks != null && i < statusTasks.Count && statusTasks[i] == StatusTask.complete;
    
                var currentTask = tasks[i];
                objItem.SetActive(true);
                if (task != null)
                {
                    task.SetData(status, currentTask.Name);
                    task.OnSelect = () => SelectTask(currentTask);
                }
            }
        }
        else
        {
            Debug.LogWarning("Unsupported language code or tasks list is null.");
        }
        
    }
    private void RenderReward()
    {
        var rewards = _currentMission?.CurrentLang?.Rewards?.ToList();
        
        if (rewards != null)
        {
            foreach (var itemReward in rewards)
            {
                GameObject objItem = Instantiate(PrefabDetailReward, parentReward);
                objItem.SetActive(true);
                var label = objItem.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = itemReward;
            }
        }
        else
        {
            Debug.LogWarning("Unsupported language code or rewards list is null.");
        }
    }

    #endregion
    #region UI

    public void ToggleBodyModal() //Set event in button toggle in UI
    {
        try
        {
            CanvasGroup canvasGrBody = BodyModal.GetComponent<CanvasGroup>();
            int valueFade = _toggleBody ? 1 : 0;
            float rotateAngle = _toggleBody ? -90 : 90f;
        
            // Animate fade and set interactable after animation completes
            canvasGrBody.DOFade(valueFade, 0.1f)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() => canvasGrBody.blocksRaycasts =!_toggleBody);

            // Animate rotation
            btnToggle.transform.DORotate(new Vector3(0, 0, rotateAngle), 0.2f)
                .SetEase(Ease.InOutQuad);

            // Toggle the state
            _toggleBody = !_toggleBody;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    #endregion

    #region Logic

    private void SelectTask(BaseTutorialMissionTask taskTutorial)
    {
        Debug.Log("Click task");
        SoundManager.Instance?.PlaySfx(SfxClips.CardMove);
        ModalController.Instance?.OpenModal(ModalNotiGuides, modal =>
        {
            ModalNotiTutorial NotiTutorial = modal != null ? modal.GetComponent<ModalNotiTutorial>() : null;
            if (NotiTutorial != null) NotiTutorial.CurrentTask = taskTutorial;
        },showPopupAnimation:false);
    }

    private BaseTutorialMissionContentData GetAllMission()
    {
        return Common.BaseTutorialMissionContentData;
    }

    private BaseTutorialMissionContent GetMissonById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return Common.BaseTutorialMissionContentData?.Mission?.FirstOrDefault(i => i != null && i.Id == id);
    }

    public async Task ClaimAchievement()
    {
        try
        {
            // var rs = await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, _currentMission.Id);
            ClaimReward();
            
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }     
    }
    
    #endregion

    #region DEBUG
    
    private void DestroyAllChill(Transform parent,int lastIndex=0)
    {
        for (int i = parent.childCount - 1; i >lastIndex ; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
        // FitterRefreshMain.RefreshContentFitters();
   
    }
    [Button]
    public void RERENDER()
    {
        DestroyAllChill(parentTask);
        DestroyAllChill(parentReward,1);
        
        _currentMission = Common.BaseTutorialMissionContentData.Mission[indexMission]; //FAKE DATA INDEX TO DEBUG
      
        RenderReward();
        RenderTask();
        RefreshLayout();
    }
    [Button]
    private void HandleMissionUpdated()
    {
        HandleSignal(new ()
        {
            Signal = TutorialSignal.MissionUpdated
        });
    }
    [Button]
    private void HandleTaskCompleted()
    {
        HandleSignal(new ()
        {
            Signal = TutorialSignal.TaskCompleted
        });
    }
    #endregion
}
