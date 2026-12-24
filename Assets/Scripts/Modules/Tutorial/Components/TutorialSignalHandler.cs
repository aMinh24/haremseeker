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
            if (ShouldReNotify) Common.gameConfig?.Tutorial?.BroadcastLatestSignal();

            
            Logger.Info("@dnntung: TutorialSignalHandler Loaded");
            IsLoaded = true;
        }

        public void TryInitNewMission()
        {
            if (Common.gameConfig?.Tutorial?.Data == null) return;
            if (string.IsNullOrEmpty(Common.gameConfig.Tutorial.Data.CurrentMissionId))
            {
                Common.gameConfig.Tutorial.GetNextMission(true, true);
            }
        }

        private void OnEnable()
        {
            if (Common.gameConfig?.Tutorial == null) return;
            Common.gameConfig.Tutorial.OnNewSignal += HandleOnNewSignal;
            if (IsLoaded)
            {
                Logger.Info("@dnntung: TutorialSignalHandler OnEnable");
                Common.gameConfig.Tutorial.BroadcastLatestSignal();
            }
        }

        private void OnDisable()
        {
            if (Common.gameConfig?.Tutorial == null) return;
            Common.gameConfig.Tutorial.OnNewSignal -= HandleOnNewSignal;
        }

        private  void HandleOnNewSignal(TutorialSignalData signalData)
        {
            if (signalData == null)
            {
                Common.gameConfig?.Tutorial?.Next();
                return;
            }
            Logger.Info("@dnntung: HandleOnNewSignal: " + JsonConvert.SerializeObject(signalData));

            switch (signalData.Signal)
            {
                case TutorialSignal.AchievementCompleted:
                {
                    var achievementId = signalData.Data?.AchievementId;
                    if (!string.IsNullOrEmpty(achievementId) && ModalController.Instance != null && _rewardPopup != null)
                    {
                        //BACKGROUND VOLUME FADE
                        SoundManager.Instance?.SetBgVolumeFade(0,0.5f);
                        
                        ModalController.Instance.OpenModal(_rewardPopup, modal =>
                        {
                            var controller = modal != null ? modal.GetComponent<ModalMissionReward>() : null;
                            if (controller != null)
                            {
                                controller.SetData(ModalMissionReward.TypeMissionReward.Accomplished, achievementId);
                            }
                            
                            Canvas _canvas; //in case modal layer gacha rune > layer modal rewardMission 
                            if (modal != null && modal.TryGetComponent<Canvas>(out _canvas))
                            {
                                _canvas.sortingLayerName = "RewardSubscenes";
                                _canvas.sortingOrder = 5;
                            }
                        });
                    }
                    
                    Common.gameConfig?.Tutorial?.Next();
                    break;
                }
                case TutorialSignal.TaskCompleted:
                {
                    var missionId = signalData.Data?.MissionId;
                    var mission = Common.BaseTutorialMissionContentData?.Mission?.FirstOrDefault(m => m != null && m.Id == missionId);
                    if (mission == null)
                    {
                        Logger.Warning("TutorialSignalHandler", $"Mission '{missionId}' not found for TaskCompleted.");
                        Common.gameConfig?.Tutorial?.Next();
                        return;
                    }

                    if (ModalController.Instance == null || _smallAlertPopup == null)
                    {
                        Common.gameConfig?.Tutorial?.Next();
                        return;
                    }
                    
                    ModalController.Instance.OpenModal(_smallAlertPopup, modal =>
                    {
                        var task = mission.CurrentLang?.Tasks?.ElementAtOrDefault(signalData.Data.TaskIndex);
                        if (task == null)
                        {
                            Logger.Warning("TutorialSignalHandler", $"Task {signalData.Data.TaskIndex} not found for mission '{missionId}'.");
                            Common.gameConfig?.Tutorial?.Next();
                            return;
                        }
                        
                        ModalSuccessTutorial modalNoti = modal != null ? modal.GetComponent<ModalSuccessTutorial>() : null;
                        if (modalNoti == null)
                        {
                            Common.gameConfig?.Tutorial?.Next();
                            return;
                        }
                        modalNoti.SetData(mission.CurrentLang.Name, task.Name);
                        StartCoroutine(modalNoti.DestroyTimer(2.5f, () =>
                        {
                            Common.gameConfig?.Tutorial?.Next();
                        }));
                    },
                        showPopupAnimation:false,
                        backdropType:ModalBackdropType.Transparent);
                    break;
                }
                case TutorialSignal.MissionUpdated:
                {
                    Common.gameConfig?.Tutorial?.Next();
                    break;
                }
                case TutorialSignal.AchievementClaimable:
                {
                    var achievementId = signalData.Data?.AchievementId;
                    if (!string.IsNullOrEmpty(achievementId) && ModalController.Instance != null && _rewardPopup != null)
                    {
                        SoundManager.Instance?.SetBgVolumeFade(0,0.4f); //open again soundBr when close modal
                        ModalController.Instance.OpenModal(_rewardPopup, async modal =>
                        {
                            var controller = modal != null ? modal.GetComponent<ModalMissionReward>() : null;
                            if (controller == null) return;
                          
                            controller.OnComplete += () =>
                            {
                                SoundManager.Instance?.FadeInBgVolume(0.5f); //open again soundBr when close modal
                                
                                Common.gameConfig?.Tutorial?.GetNextMission(true);
                                Common.gameConfig?.Tutorial?.TryEnd();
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
                                if (ServerController.Instance?.RpcClient != null && Common.gameConfig?.Session != null)
                                {
                                    await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, achievementId);
                                    if (Common.gameConfig?.GameStorage != null)
                                    {
                                        await GameStorage.ReloadResourceByCategories(new List<ResourceCategories> { ResourceCategories.Quest });
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.LogError($"Error claiming achievement: {ex.Message}");
                            }

                            controller.SetData(ModalMissionReward.TypeMissionReward.Resources, achievementId);
                        });
                    }
                    Common.gameConfig?.Tutorial?.Next();
                    break;
                }
                case TutorialSignal.TuturialCompleted:
                {
                    if (ModalController.Instance != null && _smallAlertPopup != null)
                    {
                        SoundManager.Instance?.SetBgVolumeFade(0,0.4f); //open again soundBr when close modal
                        ModalController.Instance.OpenModal(_smallAlertPopup, modal =>
                        {
                            ModalSuccessTutorial modalNoti = modal != null ? modal.GetComponent<ModalSuccessTutorial>() : null;
                            if (modalNoti == null) return;
                            modalNoti.ModalEndTutorial();
                            StartCoroutine(modalNoti.DestroyTimer(3f, () =>
                            {
                                SoundManager.Instance?.FadeInBgVolume(0.5f); //open again soundBr when close modal
                            }));
                        });
                    }
                    Common.gameConfig?.Tutorial?.Next();
                    break;
                }
                case TutorialSignal.TutorialStarted:
                {
                    if (battleGuide != null)
                    {
                        battleGuide.OnActionChange += OnAfterTutorialStarted;
                        battleGuide.NextAction(50);
                    }
                    else
                    {
                        Common.gameConfig?.Tutorial?.Next();
                    }
                    break;
                }
            }
            
            _data = Common.gameConfig?.Tutorial?.Data;
        }


        private void OnAfterTutorialStarted(int index)
        {
            if (index == 51)
            {
                Common.gameConfig?.Tutorial?.Next();
                if (battleGuide != null) battleGuide.OnActionChange -= OnAfterTutorialStarted;
            }
        }
        
        private async Task ReloadResourceByMission(string missionId, List<Reward> rewardList)
        {
            Dictionary<string, List<ResourceCategories>> reloadResourceByMissionId =
                new Dictionary<string, List<ResourceCategories>>()
                {
                    {
                        "NV1",
                        new List<ResourceCategories>()
                            { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall, ResourceCategories.Resource }
                    },
                    {
                        "NV2",
                        new List<ResourceCategories>()
                            { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall, ResourceCategories.Resource }
                    },
                    {
                        "NV3",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource }
                    },
                    {
                        "NV4",
                        new List<ResourceCategories>()
                            { ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall, ResourceCategories.Resource }
                    },
                    {
                        "NV5",
                        new List<ResourceCategories>()
                            { ResourceCategories.Feature, ResourceCategories.Building, ResourceCategories.Map_Slot, ResourceCategories.BuildingOnMap, ResourceCategories.MainHall }
                    },
                    {
                        "NV6",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource, ResourceCategories.Building }
                    },
                    {
                        "NV7",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource, ResourceCategories.Feature }
                    },
                    {
                        "NV8",
                        new List<ResourceCategories>()
                            { ResourceCategories.Resource }
                    },
                    {
                        "NV9",
                        new List<ResourceCategories>()
                            { ResourceCategories.Feature, ResourceCategories.Map_Slot, ResourceCategories.MainHall }
                    }
                };

            
            if (rewardList != null)
            {
                foreach (var reward in rewardList)
                {
                    if (reward?.Id != null && reward.Id.Contains("GFTE-"))
                    {
                        Common.gameConfig?.AddGameFeatureToList(reward.Id);
                    }
                }
            }

            if (!string.IsNullOrEmpty(missionId) && reloadResourceByMissionId.TryGetValue(missionId, out var value))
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