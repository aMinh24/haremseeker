using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;

namespace dnntung.Tutorial
{
    public class TutorialController
    {
        public event Action<TutorialSignalData> OnNewSignal;
        
        private Queue<TutorialSignalData> _queue = new();
        private TutorialStorageData _data = null;
        public bool IsBroadcasting = false;
        public TutorialStorageData Data => _data;
        
        public async Task<bool> Init()
        {

            
            // Get mission from game storage
            await Load();
            await SyncWithAchievement();
            Common.gameConfig.Achievement.OnNotificationReceived += HandleOnNewAchievement;
            return true;
        }
        
        public async Task SyncWithAchievement()
        {
            var claimableMissionId = "";
            var unfinishedMissionId = "";
            var questDict = Common.gameConfig.GameStorage.QuestDictionary;
            if (questDict == null || !questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var rpcAchievements) || rpcAchievements?.Achievements == null)
            {
                Logger.Warning("TutorialController", "QuestDictionary missing 'tutorial' key in offline mode; skipping SyncWithAchievement.");
                await Save();
                return;
            }
            foreach (var i in rpcAchievements.Achievements)
            {
                
                
                var canClaim = QuestManager.CheckCanClaim(i);
                var isClaimed = QuestManager.CheckIsClaimed(i);
                Logger.Info($"@dnntung: Checking achievement {i.Id}: " + JsonConvert.SerializeObject(i));
                Logger.ConditionalInfo("@dnntung: Checking achievement -> canClaim", isTrue: canClaim);
                Logger.ConditionalInfo("@dnntung: Checking achievement -> isClaimed", isTrue: isClaimed);
                var missionIndex = _data.Progress.FindIndex(i2 => i2.Id == i.Id);
                if (missionIndex < 0) continue;

                
                if (canClaim)
                {
                    Logger.Info("@dnntung: Can claim achievement " + i.Id);
                    _data.Progress[missionIndex].IsCompleted = true;

                    if (isClaimed)
                    {
                        Logger.Info("@dnntung: Is claimed achievement " + i.Id);
                        _data.Progress[missionIndex].ClaimedAt = QuestManager.GetClaimTime(i);  
                        continue;
                    }

                    if (string.IsNullOrEmpty(claimableMissionId)) claimableMissionId = i.Id;
                    HandleOnNewAchievement(new AchievementAcquiredData()
                    {
                        AchievementId = i.Id
                    });
                }
                else
                {
                    Logger.Info("@dnntung: Cannot claim achievement " + i.Id);
                    if (string.IsNullOrEmpty(unfinishedMissionId)) unfinishedMissionId = i.Id;
                    if (_data.Progress[missionIndex].IsCompleted)
                    {
                        _data.Progress[missionIndex].IsCompleted = false;
                    }
                }
            }

            // ALl completed or none completed
            if (string.IsNullOrEmpty(claimableMissionId))
            {
                var lastCompletedMissionId = _data.Progress.LastOrDefault(i => i.IsCompleted)?.Id;
                _data.CurrentMissionId = lastCompletedMissionId;

                TryStart(shouldSave: false);
                GetNextMission(shouldSave: false);
                TryEnd(shouldSave: false);
            }
            else if (string.IsNullOrEmpty(unfinishedMissionId))
            {
                _data.CurrentMissionId = claimableMissionId;
            }
            else
            {
                _data.CurrentMissionId = unfinishedMissionId;
            }
            // if (_updateNewVersion)
            // {
                // Logger.Info("HoaiNam", $"FixTutorialStorageProgress_29_10_2024 Before _updateNewVersion = {_updateNewVersion}");
                // FixTutorialStorageProgress_29_10_2024();
            // }
            await Save();
            Logger.ValidInfo("HoaiNam",$"FixTutorialStorageProgress_29_10_2024 After. MissionId{_data.CurrentMissionId}");
        }

        private bool _updateNewVersion = false;
        public async Task Load()
        {
            var storageJsonData = await GQLController.Instance.LoadStorage("private", GlobalConstants.STORAGE_KEY, Common.gameConfig.Owner.id);
			
            if (storageJsonData == null)
            {
                Logger.Info("No tutorial data found. Creating new one");
                await Save(true);
                return;
            }

            try
            {
                var storageData = JsonConvert.DeserializeObject<TutorialStorageData>(storageJsonData.data.ToString());
                if (storageData.Version != GlobalConstants.VERSION)
                {
                    _updateNewVersion = true;
                    await Save(true);
                    return;
                }

                _data = storageData;
            }
            catch (Exception e)
            {
                Logger.Error("Error loading tutorial data");
                Logger.Exception(e);
                await Save(true);
                return;
            }
        }
        
        public async Task Save(bool overwrite = false)
        {

            var dataString = ToJson(overwrite);
            
            try
            {
                await GQLController.Instance.SaveStorage("private", GlobalConstants.STORAGE_KEY,dataString ,
                    false);
            }
            catch (Exception e)
            {
                Logger.Error("Error saving tutorial data");
                Logger.Exception(e);
            }
        }

        public string ToJson(bool overwrite = false)
        {
            if (_data == null || overwrite)
            {
                _data = new TutorialStorageData()
                {
                    Progress = GetProgressFromJson(),
                    Version = GlobalConstants.VERSION
                };   
            }
            return JsonConvert.SerializeObject(_data);
        }

        public List<TutorialProgressData> GetProgressFromJson()
        {
            var rs = new List<TutorialProgressData>();
            Common.BaseTutorialMissionContentData.Mission.ForEach(i =>
            {
                rs.Add(new ()
                {
                    Id = i.Id,
                    Tasks = i.Vi.Tasks.Select(t => false).ToList()
                });
            });
            return rs;
        }
        
        public void ScheduleBroadcast(TutorialSignalData data, bool forceEnqueueOnly = false)
        {
            // Prevent queuing duplicated
            if (_queue.Any(i =>
                {
                    return i.Data != null && i.Data.MissionId == data.Data.MissionId
                           && i.Data.TaskIndex == data.Data.TaskIndex
                           && i.Signal == data.Signal;
                }))
            {
                return;
            }
            
            // Logger.Info("HoaiNam","@dnntung: Queuing signal "+ JsonConvert.SerializeObject(data));
            _queue.Enqueue(data);
            // Logger.ConditionalInfo("HoaiNam","@dnntung: IsBroadcasting", isTrue: IsBroadcasting);
            if (!IsBroadcasting && !forceEnqueueOnly)
            {
                BroadcastSignal();
            }
        }

        public void TryEnd(bool shouldSave = true)
        {
            if (_data.CompletedAt != null) return;
            if (_data.Progress.All(i => i.IsCompleted))
            {
                Logger.NotificationInfo("@dnntung: All missions completed");
                
                _data.CompletedAt = DateTime.Now;
                if(shouldSave) Save();
                
                ScheduleBroadcast(new TutorialSignalData()
                {
                    Signal = TutorialSignal.TuturialCompleted
                });
            }
        }

        public void TryClaimReward(string missionId, bool shouldSave = true)
        {
            var missionIndex = _data.Progress.FindIndex(i => i.Id == missionId);
            if (missionIndex < 0) return;
            if (!_data.Progress[missionIndex].IsCompleted) return;
            // if (_data.Progress[missionIndex].ClaimedAt != null) return;
            _data.Progress[missionIndex].ClaimedAt = DateTime.Now;
            
            if (shouldSave) Save();
            ScheduleBroadcast(new TutorialSignalData()
            {
                Signal = TutorialSignal.AchievementClaimable,
                Data = new TutorialSignalPayload()
                {
                    AchievementId = missionId
                }
            });
        }

        private void TryStart(bool shouldSave = true)
        {
            // If is first mission
            if (_data.StartedAt == null)
            {
                _data.StartedAt = DateTime.Now;
                ScheduleBroadcast(new TutorialSignalData()
                {
                    Signal = TutorialSignal.TutorialStarted,
                }, true);

                if (shouldSave) Save();
            }
        }

        public void GetNextMission(bool shouldBroadcast = false, bool shouldReset = false, bool shouldSave = true)
        {
            var currentMissionIndex = _data.Progress.FindIndex(i => i.Id == _data.CurrentMissionId);
            if (currentMissionIndex > -1 && currentMissionIndex < _data.Progress.Count - 1)
            {
                _data.CurrentMissionId = Common.BaseTutorialMissionContentData.Mission[currentMissionIndex + 1].Id;
            }
            else if (shouldReset)
            {
                // Get first mission
                _data.CurrentMissionId = Common.BaseTutorialMissionContentData.Mission[0].Id;            
            }
            else
            {
                return;
            }
            
            if (shouldSave) Save();
            if (!shouldBroadcast) return;
            ScheduleBroadcast(new TutorialSignalData()
            {
                Signal = TutorialSignal.MissionUpdated,
                Data = new TutorialSignalPayload()
                {
                    MissionId = _data.CurrentMissionId
                }
            });
        }

        private void HandleOnNewAchievement(AchievementAcquiredData data)
        {

            if (!data.AchievementId.StartsWith("NV")) return;

            var missionIndex = _data.Progress.FindIndex(i => i.Id == data.AchievementId);
            if (missionIndex < 0)
            {
                return;
            }
            
            Logger.Info("@dnntung: Handling new achievement " + JsonConvert.SerializeObject(data));
            
            for (var i = 0; i < _data.Progress[missionIndex].Tasks.Count; i++)
            {
                var isCompleted = _data.Progress[missionIndex].Tasks[i];
                if (isCompleted) continue;
                _data.Progress[missionIndex].Tasks[i] = true;
                ScheduleBroadcast(new()
                {
                    Signal = TutorialSignal.TaskCompleted,
                    Data = new()
                    {
                        MissionId = data.AchievementId,
                        TaskIndex = i
                    }
                });
            }
            
            ScheduleBroadcast(new TutorialSignalData()
            {
                Signal = TutorialSignal.AchievementCompleted,
                Data = new()
                {
                    AchievementId = data.AchievementId
                }
            });
            
        }

        private void BroadcastSignal()
        {
            IsBroadcasting = true;

            if (!_queue.Any())
            {
                IsBroadcasting = false;    
                return;
            }
            OnNewSignal?.Invoke(_queue.Peek());
        }
        
        public void BroadcastLatestSignal(bool shouldGetCurrentMission = false)
        {
            if (!_queue.Any() && shouldGetCurrentMission)
            {
                if (string.IsNullOrEmpty(_data.CurrentMissionId))
                {
                    GetNextMission(true);
                }
                else
                {
                    ScheduleBroadcast(new TutorialSignalData()
                    {
                        Signal = TutorialSignal.MissionUpdated,
                        Data = new TutorialSignalPayload()
                        {
                            MissionId = _data.CurrentMissionId
                        }
                    });
                }
            
            }
            else
            {
                BroadcastSignal();
            }
        }

        public void Next()
        {
            // Logger.NotificationInfo("@dnntung: Next signal. Current queue length: " + _queue.Count);
            if (!_queue.Any())
            {
                return;
            }
            _queue.Dequeue();
            BroadcastSignal();
        }


        public void CleanUp()
        {
            Common.gameConfig.Achievement.OnNotificationReceived -= HandleOnNewAchievement;

            _data = null;
        }
        
        /// <summary>
        /// </summary>
        /// <param name="actionCode">
        /// A combined string of mission id and task index
        /// Ex: NV1_1
        /// </param>
        /// <param name="force">
        /// DEBUG ONLY
        /// </param>
        public void Do(string actionCode, bool force = false)
        {
            var missionId = actionCode.Split('_')[0];
            
            Logger.NotificationInfo("@dnntung: Doing action " + actionCode);
            
            if (missionId != _data.CurrentMissionId && !force )
            {
                Logger.Error($"Not the current mission. Current mission is {_data.CurrentMissionId}, action mission is {missionId}");
                return;
            }
            
            var taskIndex = int.Parse(actionCode.Split('_')[1]) - 1;
            
            var missionIndex = _data.Progress.FindIndex(i => i.Id == missionId);
            if (missionIndex < 0 || missionIndex >= _data.Progress.Count)
            {
                Logger.Error("Mission not found");
                return;
            }
            if (_data.Progress[missionIndex].Tasks[taskIndex])
            {
                Logger.Error("Task already completed");
                return;
            }
            _data.Progress[missionIndex].Tasks[taskIndex] = true;
            
            Save();
            ScheduleBroadcast(new TutorialSignalData()
            {
                Signal = TutorialSignal.TaskCompleted,
                Data = new TutorialSignalPayload()
                {
                    MissionId = missionId,
                    TaskIndex = taskIndex
                }
            });
            
            // Do something here
            // DEBUG ONLY
#if UNITY_EDITOR
            // if (_data.Progress[missionIndex].IsCompleted)
            // {
            //     HandleOnNewAchievement(new AchievementAcquiredData()
            //     {
            //         AchievementId = missionId
            //     });
            // }
#endif
        }
        public async Task TryClaimOnLoadGame()
        {
            var questDict = Common.gameConfig.GameStorage.QuestDictionary;
            if (questDict == null || !questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var tutorialGroup) || tutorialGroup?.Achievements == null)
            {
                Logger.Warning("TutorialController", "QuestDictionary missing 'tutorial' key in offline mode; skipping TryClaimOnLoadGame.");
                return;
            }
            var tutoriaList = tutorialGroup.Achievements.ToList();
            for (int i = 0; i < Common.BaseTutorialMissionContentData.Mission.Count && i < tutoriaList.Count; i++)
            {
                string missionId = "NV" + (i + 1);  // Tạo missionId từ NV1 đến NV10
                await TryClaimMission(missionId,tutoriaList[i]);  // Gọi hàm TryClaimOnLoadGame cho mỗi mission
            }
            //after claim -> reload resource in game
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
            {
                ResourceCategories.Building,
                ResourceCategories.BuildingOnMap,
                ResourceCategories.Resource,
                ResourceCategories.Feature
            });
        }
        /// <summary>
        /// Trong trường hợp user đã xong nhiệm vu nhưng chưa claim
        /// rào lại trường hợp khi user vào lại game -> kiểm tra xem đã NV nào đã xong and chưa nhận -> claim reward
        /// </summary>
        /// <param name="missionId"></param>
        private async Task TryClaimMission(string missionId,RpcAchievement tutorialAchive)
        {
            var missionIndex = _data.Progress.FindIndex(i => i.Id == missionId);
            if (missionIndex < 0) return;
            if (QuestManager.CheckIsClaimed(tutorialAchive)) return;
            if (_data.Progress[missionIndex].IsCompleted && QuestManager.CheckCanClaim(tutorialAchive))
            {
                await ServerController.Instance.Rpc.ClaimAchievement(Common.gameConfig.Session, missionId);
            }
            
        }

        #region namdh - temp fix
        /// <summary>
        /// Tutorial 29/10/2024 change: Mission NV3 become Misson NV3 and NV4
        /// Problem: All old accounts which have not finish tutorial still store 10 missions (NV1 - NV10) in their storages
        /// Fix: Check if there are missing missions in storage data => add to it
        /// Call: After Save(overwrite: true) is called
        /// </summary>
        private void FixTutorialStorageProgress_29_10_2024()
        {
            if (_data is null) return;
            var currentMissionId = _data.CurrentMissionId;

            for (var index = _data.Progress.Count - 1; index > 0; index--)
            {
                var mission = _data.Progress[index];
                try
                {
                    // get claim time from previous mission for every mission after mission 3
                    // because every mission after NV3 moved up 1 index in V3
                    if (int.TryParse(mission.Id[2..], out int idNumber) && idNumber >= 4)
                    {
                        var prevMission = _data .Progress[index - 1];
                        mission.ClaimedAt = prevMission.ClaimedAt;
                    }
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }
                
            }

            if (!currentMissionId.StartsWith("NV")) return;
            if (!int.TryParse(currentMissionId[2..], out var missionIndex)) return;
            bool skipCurrentMission = false;
            // If in V2, Id is >= NV4 then Mission index has already increase 1 index in V3
            if (missionIndex >= 4 && missionIndex < 11)
            {
                skipCurrentMission = true;
            }
            // Mission NV3 in V2 become mission NV3 and NV4 in V3
            // If all task has finished
            else if (missionIndex == 3)
            {
                var currentTasks = (Common.gameConfig.Tutorial.Data.Progress.Find(m => m.Id == "NV3")).Tasks;
                var finishedTaskCount = currentTasks.Count(t => t);
                // If haven't done any task in mission NV3 => Stay in mission NV3
                // Else switch to mission NV4
                if (finishedTaskCount > 0)
                {
                    skipCurrentMission = true;
                }
            }

            if (skipCurrentMission)
            {
                // _data.CurrentMissionId = $"NV{++missionIndex}";
                var currentMission = _data.Progress.Find(x => x.Id == currentMissionId);
                currentMission.IsCompleted = true;
                GetNextMission();
            }
        }

        

        #endregion
    }
}