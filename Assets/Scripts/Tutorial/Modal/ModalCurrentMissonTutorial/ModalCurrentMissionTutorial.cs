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
        while (true)
        {
            if (_handler.IsLoaded) break;
            yield return new WaitForSeconds(0.2f);
        }
        
        Logger.Info("@dnntung: Tutorial Handler is loaded");
      
        _currentMission= GetMissonById(Common.gameConfig.Tutorial.Data.CurrentMissionId);
        if (Common.gameConfig.Tutorial.Data.CompletedAt != null) _currentMission = null;
        if (_currentMission != null)
        {
            Logger.Info("@dnntung: Current mission: " + JsonConvert.SerializeObject(_currentMission));
            _containerTf.gameObject.SetActive(Common.gameConfig.Tutorial.Data.CompletedAt == null);
            RenderUI(onComplete: () =>
            {
                Common.gameConfig.Tutorial.BroadcastLatestSignal();
            });
            
            // todo
            var progress = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(progress =>
                progress.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
            
            ClaimBtn.gameObject.SetActive(progress?.IsCompleted ?? false);
        }
        Common.gameConfig.Tutorial.OnNewSignal += HandleSignal;

        if (string.IsNullOrEmpty(Common.gameConfig.Tutorial.Data.CurrentMissionId))
        {
            Logger.Info("@dnntung: IsBroadcasting =" + Common.gameConfig.Tutorial.IsBroadcasting);
            _handler.TryInitNewMission();
        }
    }
    
    private void OnDestroy()
    {
        Common.gameConfig.Tutorial.OnNewSignal -= HandleSignal;
    }

    #region Flow

    private async void HandleSignal(TutorialSignalData signalData)
    {

        switch (signalData.Signal)
        {
          
            case TutorialSignal.TaskCompleted:
            {

                StartCoroutine(Common.delayCoroutine(3f, () =>
                {
                    //NEED INPUT:
                    //--ID current mission--
                    //--Index in task complete ( list<int> ? )
                    // string id = "NV1";
                    // List<StatusTask> statusTask = new List<StatusTask>() { StatusTask.UnComplete, StatusTask.complete }; //
                    string id = signalData.Data.MissionId;
                    var mission = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(i => i.Id == id);

                    if (mission == null) return;
                
                    var statusTask = mission.Tasks.Select(i => i ? StatusTask.complete : StatusTask.UnComplete).ToList();
                    RenderTask(statusTask);
                }));
                
                break;
            }
            case TutorialSignal.TuturialCompleted:
            {
                _containerTf.gameObject.SetActive(Common.gameConfig.Tutorial.Data.CompletedAt == null);
                break;
            }
            case TutorialSignal.MissionUpdated:
            {
                
                await ToggleSlidingAnim(false);
                
                //NEED INPUT: --ID new mission--
                // var id ="NV1";
                string id = signalData.Data.MissionId;
                //get current mission by id
                _currentMission= GetMissonById(id);
                if (_currentMission != null)
                {
                    SoundManager.Instance.SetBgVolumeFade(0,0.5f);//OFF soundBr when open modal
                    // open modal NEW MISSION
                    ModalController.Instance.OpenModal(ModalSuccesTutorial, modal  =>
                        {
                            ModalSuccessTutorial modalNoti = modal.GetComponent<ModalSuccessTutorial>();
                            modalNoti.SetData(_currentMission);
                            
                            modalNoti.OnModalOpen = ValidateNotify;
                            modalNoti.OnModalClose = ReloadGameFeature;
                            
                            StartCoroutine(modalNoti.DestroyTimer(3f, () =>
                            {
                                SoundManager.Instance.FadeInBgVolume(0.5f);//OPEN soundBr when CLOSE modal
                                
                                _containerTf.gameObject.SetActive(!string.IsNullOrEmpty(Common.gameConfig.Tutorial.Data.CurrentMissionId));
                                RenderUI(reRender:true);

                                 ToggleSlidingAnim(true);
                            }));
                        },showPopupAnimation:false,backdropType:ModalBackdropType.Blur);
                }
                break;
            }
        }
        
        var mission = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(i => i.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
        ClaimBtn.gameObject.SetActive(mission?.IsCompleted ?? false);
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
        
        if(reloadResourceByMissionId.TryGetValue(missionId, out var value))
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
        var mission = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(i => i.Id == _currentMission.Id);
        var statusTask = mission.Tasks.Select(i => i ? StatusTask.complete : StatusTask.UnComplete).ToList();
        RenderTask(statusTask);
        
        yield return new WaitForEndOfFrame();
        RefreshLayout();
        
        onComplete?.Invoke();
    }

    [Button]
    void ClaimReward()
    {
        // Logger.Info(JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data));
        Common.gameConfig.Tutorial.TryClaimReward(_currentMission.Id);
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

        var mission = _currentMission.CurrentLang;

        tasks =mission.Tasks.ToList();
        textNameTask.text = mission.Name;
        
        if (tasks != null)
        {
            

            for (int i = 0; i < tasks.Count; i++)
            {
                GameObject objItem = Instantiate(PrefabDetailTask.gameObject, parentTask);
                ItemTask task = objItem.GetComponent<ItemTask>();
                bool status = false;
                if (statusTasks != null)
                {
                    status = statusTasks[i] == StatusTask.complete;
                }
    
                // Sử dụng một biến cục bộ để lưu trữ giá trị hiện tại của tasks[i]
                var currentTask = tasks[i];
                objItem.SetActive(true);
                task.SetData(status, currentTask.Name);
                task.OnSelect = () => SelectTask(currentTask);
                try
                {
                   
                }
                catch (Exception e)
                {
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
        List<string> rewards = null;

       
            rewards = _currentMission.CurrentLang.Rewards.ToList();
        
        if (rewards != null)
        {
            foreach (var itemReward in rewards)
            {
                GameObject objItem = Instantiate(PrefabDetailReward, parentReward);
                objItem.SetActive(true);
                objItem.GetComponentInChildren<TMP_Text>().text = itemReward;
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
        SoundManager.Instance.PlaySfx(SfxClips.CardMove);
        ModalController.Instance.OpenModal(ModalNotiGuides, modal =>
        {
            ModalNotiTutorial NotiTutorial = modal.GetComponent<ModalNotiTutorial>();
            NotiTutorial.CurrentTask = taskTutorial;
        },showPopupAnimation:false);
    }

    private BaseTutorialMissionContentData GetAllMission()
    {
        return Common.BaseTutorialMissionContentData;
    }

    private BaseTutorialMissionContent GetMissonById(string id)
    {
        var mission = Common.BaseTutorialMissionContentData.Mission.FirstOrDefault(i => i.Id == id);
        if (mission == null) return null;

        return mission;

    }

    public async Task ClaimAchievement()
    {
        try
        {
            // var rs = await ServerController.Instance.Rpc.ClaimAchievement(Common.gameConfig.Session, _currentMission.Id);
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
