using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using Constants;
using Game;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;

namespace dnntung.Tutorial
{
    public class TutorialSignalHandler : MonoBehaviour
    {
        
        private static TutorialSignalHandler _instance;
        public static TutorialSignalHandler Instance 
        { 
            get
            {
                if (_instance == null)
                {
                    // Get the first instance of the TutorialSignalHandler in the scene
                    _instance = FindObjectOfType<TutorialSignalHandler>();
                }

                return _instance;
            }
        }
        
        public bool ShouldReNotify = true;
        [SerializeField, ReadOnly] public bool IsLoaded  = false;

        [Header("Modal")]
        [SerializeField]  private GameObject _smallAlertPopup;
        [SerializeField] private GameObject _rewardPopup;

        [Header("Battle guide")] 
        public BattleGuide battleGuide;

        [Header("Unlocked feature objects")] 
        public List<GameFeature> GameFeatureObjects;

        [Header("DEBUG ONLY")]
        
        [SerializeField, ReadOnly] private TutorialStorageData _data;
        [SerializeField, ReadOnly] private bool _shouldSave = false;
        [SerializeField] private string _actionCode;
        
        private void Awake()
        {
#if UNITY_EDITOR
            // Common.gameConfig.Tutorial.ShouldSave = _shouldSave;
#endif

            if (battleGuide != null)
            {
                battleGuide.isGoblin = false;
            }
         

        }

        private IEnumerator Start()
        {   
            // Get claimable reward on scene load
            if (Common.LoadSceneData?.initSceneData?.action == SceneActions.ClaimTutorialRewards)
            {
                yield return new WaitForSeconds(0.5f);
            }
            if (ShouldReNotify)  Common.gameConfig.Tutorial.BroadcastLatestSignal();

            
            Logger.Info("@dnntung: TutorialSignalHandler Loaded");
            IsLoaded = true;
        }

        public void TryInitNewMission()
        {
            if (string.IsNullOrEmpty(Common.gameConfig.Tutorial.Data.CurrentMissionId))
            {
                Common.gameConfig.Tutorial.GetNextMission(true, true);
            }
        }

        private void OnEnable()
        {
            Common.gameConfig.Tutorial.OnNewSignal += HandleOnNewSignal;
            if (IsLoaded)
            {
                Logger.Info("@dnntung: TutorialSignalHandler OnEnable");
                Common.gameConfig.Tutorial.BroadcastLatestSignal();
            }
        }

        private void OnDisable()
        {
            Common.gameConfig.Tutorial.OnNewSignal -= HandleOnNewSignal;
        }

        private  void HandleOnNewSignal(TutorialSignalData signalData)
        {
            Logger.Info("@dnntung: HandleOnNewSignal: " + JsonConvert.SerializeObject(signalData));

            switch (signalData.Signal)
            {
                case TutorialSignal.AchievementCompleted:
                {
                    //BACKGROUND VOLUME FADE
                    SoundManager.Instance.SetBgVolumeFade(0,0.5f);
                    
                    ModalController.Instance.OpenModal(_rewardPopup, modal =>
                    {
                        var controller = modal.GetComponent<ModalMissionReward>();
                        controller.SetData(ModalMissionReward.TypeMissionReward.Accomplished, signalData.Data.AchievementId);
                        
                        // controller.OnComplete += () =>
                        // {
                        //     Common.gameConfig.Tutorial.ScheduleBroadcast(new()
                        //     {
                        //         Signal = TutorialSignal.AchievementClaimable,
                        //         Data= new()
                        //         {
                        //             AchievementId = Common.gameConfig.Tutorial.Data.CurrentMissionId
                        //         }
                        //     });
                        // };
                        
                        Canvas _canvas; //in case modal layer gacha rune > layer modal rewardMission 
                        if (modal.TryGetComponent<Canvas>(out _canvas))
                        {
                            _canvas.sortingLayerName = "RewardSubscenes";
                            _canvas.sortingOrder = 5;
                        }
                    });
                    
                    Common.gameConfig.Tutorial.Next();
                    break;
                }
                case TutorialSignal.TaskCompleted:
                {
                    var mission = Common.BaseTutorialMissionContentData.Mission.FirstOrDefault(m => m.Id == signalData.Data.MissionId);
                    if (mission == null)
                    {
                        Logger.Error("@dnntung: Mission not found");
                        return;
                    }
                    
                   // SoundManager.Instance.SetBgVolumeFade(0,0.4f); //open again soundBr when close modal
                    
                    ModalController.Instance.OpenModal(_smallAlertPopup, modal  =>
                    {
                     
                        
                        var task = mission.CurrentLang.Tasks.ElementAtOrDefault(signalData.Data.TaskIndex);
                        if (task == null)
                        {
                            Logger.Error("@dnntung: Task not found");
                            return;
                        }
                        
                        ModalSuccessTutorial modalNoti = modal.GetComponent<ModalSuccessTutorial>();
                        modalNoti.SetData(mission.CurrentLang.Name, task.Name );
                        StartCoroutine(modalNoti.DestroyTimer(2.5f, () =>
                        {
                           // SoundManager.Instance.FadeInBgVolume(0.5f);
                            Common.gameConfig.Tutorial.Next();
                        }));
                    },
                        showPopupAnimation:false,
                        backdropType:ModalBackdropType.Transparent);
                    break;
                }
                case TutorialSignal.MissionUpdated:
                {
                    Common.gameConfig.Tutorial.Next();
                    break;
                }
                case TutorialSignal.AchievementClaimable:
                {
                    SoundManager.Instance.SetBgVolumeFade(0,0.4f); //open again soundBr when close modal
                    ModalController.Instance.OpenModal(_rewardPopup, async modal =>
                    {
                        var controller = modal.GetComponent<ModalMissionReward>();
                      
                        controller.OnComplete += () =>
                        {
                            SoundManager.Instance.FadeInBgVolume(0.5f); //open again soundBr when close modal
                            
                            Common.gameConfig.Tutorial.GetNextMission(true);
                            Common.gameConfig.Tutorial.TryEnd();
                        };
                        
                        controller.OnAfterDisplayReward = ReloadResourceByMission;
                        
                        Canvas _canvas; //in case modal layer gacha rune > layer modal rewardMission 
                        if (modal.TryGetComponent<Canvas>(out _canvas))
                        {
                            _canvas.sortingLayerName = "RewardSubscenes";
                            _canvas.sortingOrder = 5;
                        }
                        // Do something
                        Logger.Info("HoaiNam", "HandleNewSignal.ClaimAchievement");
                        try
                        {
                            await ServerController.Instance.Rpc.ClaimAchievement(Common.gameConfig.Session, signalData.Data.AchievementId);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"Error claiming achievement: {ex.Message}");
                            // Optional: Add additional error handling logic here, such as retrying or showing a user message
                        }

                        controller.SetData(ModalMissionReward.TypeMissionReward.Resources, signalData.Data.AchievementId);
                        
                        //controller.AnimateFade();
                    });
                    Common.gameConfig.Tutorial.Next();
                    break;
                }
                case TutorialSignal.TuturialCompleted:
                {
                  //  ModalController.Instance.ShowAlert("Yayyyy!!!", "You have completed the tutorial!");
                  SoundManager.Instance.SetBgVolumeFade(0,0.4f); //open again soundBr when close modal
                  ModalController.Instance.OpenModal(_smallAlertPopup, modal =>
                  {
                      ModalSuccessTutorial modalNoti = modal.GetComponent<ModalSuccessTutorial>();
                      modalNoti.ModalEndTutorial();
                      StartCoroutine(modalNoti.DestroyTimer(3f, () =>
                      {
                          SoundManager.Instance.FadeInBgVolume(0.5f); //open again soundBr when close modal
                      }));
                  });                   
                  Common.gameConfig.Tutorial.Next();
                    
                    break;
                }
                case TutorialSignal.TutorialStarted:
                {
                    battleGuide.OnActionChange += OnAfterTutorialStarted;
                    battleGuide.NextAction(50);
                    break;
                }
            }
            
            _data = Common.gameConfig.Tutorial.Data;
        }


        private void OnAfterTutorialStarted(int index)
        {
            if (index == 51)
            {
                Common.gameConfig.Tutorial.Next();
                battleGuide.OnActionChange -= OnAfterTutorialStarted;
            }
        }
        
        private async Task ReloadResourceByMission(string missionId, List<Reward> rewardList)
        {
            Dictionary<string, List<ResourceCategories>> reloadResourceByMissionId =
                new Dictionary<string, List<ResourceCategories>>()
                {
                    // {
                    //     "NV1",
                    //     new List<ResourceCategories>()
                    //         { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                    // },
                    {
                        "NV2",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource }
                    },
                    {
                        "NV3",
                        new List<ResourceCategories>()
                            {ResourceCategories.Resource }
                    },
                    {
                        "NV4",
                        new List<ResourceCategories>()
                            {ResourceCategories.Resource, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                    },
                    {
                        "NV5",
                        new List<ResourceCategories>()
                            {ResourceCategories.Feature }
                    },
                    {
                        "NV6",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource, ResourceCategories.Building }
                    },
                    { "NV7", new List<ResourceCategories>() { ResourceCategories.Resource } },
                    { "NV9", new List<ResourceCategories>() { ResourceCategories.Feature } },
                    { "NV10", new List<ResourceCategories>() { ResourceCategories.Feature } },
                    { "NV11", new List<ResourceCategories>() { ResourceCategories.Resource } }
                };

            
            var rewardListIds = rewardList.Select(i => i.Id).ToList();
                            
            rewardListIds.ForEach(rewardId =>
            {
                if(rewardId.Contains("GFTE-"))
                    Common.gameConfig.AddGameFeatureToList(rewardId);
            });

            if(reloadResourceByMissionId.TryGetValue(missionId, out var value))
                await GameStorage.ReloadResourceByCategories(value);
      
        }

        [Button]
        private void CompleteTask()
        {
            Common.gameConfig.Tutorial.Do(_actionCode);
        }
        
        [Button]
        private void TestTaskSignal()
        {
            HandleOnNewSignal(new()
            {
                Signal = TutorialSignal.TaskCompleted,
                Data = new()
                {
                    MissionId = "NV1",
                    TaskIndex = 0
                }
            });
        }
        
        [Button]
        private void TestAchievementSignal()
        {
            HandleOnNewSignal(new()
            {
                Signal = TutorialSignal.AchievementCompleted,
                Data = new()
                {
                    AchievementId = "NV1",
                }
            });
        }
        
        [Button]
        private void TestAchievementCompletedSignal()
        {
            HandleOnNewSignal(new()
            {
                Signal = TutorialSignal.AchievementCompleted,
                Data = new()
                {
                    AchievementId = "NV4",
                }
            });
        }
        
    }
}