using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

namespace dnntung.Tutorial
{
    public class TutorialController
    {
        private static readonly HashSet<string> OfflineSkippedMissionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "NV10",
            "NV11"
        };

        public static bool IsMissionSkippedOffline(string missionId)
        {
            return !string.IsNullOrEmpty(missionId) && OfflineSkippedMissionIds.Contains(missionId);
        }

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
            if (Common.gameConfig?.Achievement != null)
            {
                Common.gameConfig.Achievement.OnNotificationReceived += HandleOnNewAchievement;
            }
            return true;
        }
        
        public async Task SyncWithAchievement()
        {
            if (_data?.Progress == null)
            {
                await Save(true);
            }

            var claimableMissionId = "";
            var unfinishedMissionId = "";
            var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
            if (questDict == null || !questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var rpcAchievements) || rpcAchievements?.Achievements == null)
            {
                Logger.Warning("TutorialController", "QuestDictionary missing 'tutorial' key in offline mode; skipping SyncWithAchievement.");
                await Save();
                return;
            }
            foreach (var i in rpcAchievements.Achievements)
            {
                if (i == null || string.IsNullOrEmpty(i.Id) || IsMissionSkippedOffline(i.Id)) continue;

                var canClaim = SafeCheckCanClaim(i);
                var isClaimed = SafeCheckIsClaimed(i);
                Logger.Info($"@dnntung: Checking achievement {i.Id}: " + JsonConvert.SerializeObject(i));
                Logger.ConditionalInfo("@dnntung: Checking achievement -> canClaim", isTrue: canClaim);
                Logger.ConditionalInfo("@dnntung: Checking achievement -> isClaimed", isTrue: isClaimed);
                var missionIndex = _data.Progress.FindIndex(i2 => i2 != null && i2.Id == i.Id);
                if (missionIndex < 0) continue;

                if (canClaim)
                {
                    Logger.Info("@dnntung: Can claim achievement " + i.Id);
                    _data.Progress[missionIndex].IsCompleted = true;

                    if (isClaimed)
                    {
                        Logger.Info("@dnntung: Is claimed achievement " + i.Id);
                        _data.Progress[missionIndex].ClaimedAt = SafeGetClaimTime(i);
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
                    // In offline mode, preserve locally completed tasks saved via Tutorial.Do()
                    // so reloading before backend achievement values advance doesn't wipe progress.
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
            if (GQLController.Instance == null || Common.gameConfig?.Owner == null)
            {
                Logger.Warning("TutorialController", "GQLController or Owner missing; initializing local tutorial data.");
                ToJson(true);
                return;
            }

            var storageJsonData = await GQLController.Instance.LoadStorage("private", GlobalConstants.STORAGE_KEY, Common.gameConfig.Owner.id);
			
            if (storageJsonData == null || storageJsonData.data == null)
            {
                Logger.Info("No tutorial data found. Creating new one");
                await Save(true);
                return;
            }

            try
            {
                var storageData = JsonConvert.DeserializeObject<TutorialStorageData>(storageJsonData.data.ToString());
                if (storageData == null || storageData.Version != GlobalConstants.VERSION)
                {
                    _updateNewVersion = true;
                    await Save(true);
                    return;
                }

                storageData.Progress ??= GetProgressFromJson();
                storageData.Progress.RemoveAll(p => p == null || IsMissionSkippedOffline(p.Id));
                if (IsMissionSkippedOffline(storageData.CurrentMissionId))
                {
                    storageData.CurrentMissionId = null;
                }
                _data = storageData;
            }
            catch (Exception e)
            {
                Logger.Warning("TutorialController", $"Error loading tutorial data; resetting cleanly: {e.Message}");
                await Save(true);
                return;
            }
        }
        
        public async Task Save(bool overwrite = false)
        {

            var dataString = ToJson(overwrite);
            if (GQLController.Instance == null) return;
            
            try
            {
                await GQLController.Instance.SaveStorage("private", GlobalConstants.STORAGE_KEY, dataString,
                    false);
            }
            catch (Exception e)
            {
                Logger.Warning("TutorialController", $"Error saving tutorial data: {e.Message}");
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
            var missions = Common.BaseTutorialMissionContentData?.Mission;
            if (missions == null) return rs;

            missions.ForEach(i =>
            {
                if (i == null || string.IsNullOrEmpty(i.Id) || IsMissionSkippedOffline(i.Id)) return;
                var taskSource = i.Vi?.Tasks ?? i.En?.Tasks;
                rs.Add(new ()
                {
                    Id = i.Id,
                    Tasks = taskSource?.Select(t => false).ToList() ?? new List<bool>()
                });
            });
            return rs;
        }
        
        public void ScheduleBroadcast(TutorialSignalData data, bool forceEnqueueOnly = false)
        {
            if (data == null) return;

            // Prevent queuing duplicated
            if (_queue.Any(i =>
                i != null &&
                i.Signal == data.Signal &&
                i.Data?.MissionId == data.Data?.MissionId &&
                i.Data?.TaskIndex == data.Data?.TaskIndex &&
                i.Data?.AchievementId == data.Data?.AchievementId))
            {
                return;
            }
            
            _queue.Enqueue(data);
            if (!IsBroadcasting && !forceEnqueueOnly)
            {
                BroadcastSignal();
            }
        }

        public void TryEnd(bool shouldSave = true)
        {
            if (_data?.Progress == null || _data.CompletedAt != null) return;
            if (_data.Progress.Count > 0 && _data.Progress.All(i => i != null && i.IsCompleted))
            {
                Logger.NotificationInfo("@dnntung: All missions completed");
                
                _data.CompletedAt = DateTime.Now;
                if (shouldSave) Save();
                
                ScheduleBroadcast(new TutorialSignalData()
                {
                    Signal = TutorialSignal.TuturialCompleted
                });
            }
        }

        public void TryClaimReward(string missionId, bool shouldSave = true)
        {
            if (_data?.Progress == null || string.IsNullOrEmpty(missionId)) return;
            var missionIndex = _data.Progress.FindIndex(i => i != null && i.Id == missionId);
            if (missionIndex < 0) return;
            if (!_data.Progress[missionIndex].IsCompleted) return;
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
            if (_data == null) return;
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
            if (_data?.Progress == null) return;
            var missions = Common.BaseTutorialMissionContentData?.Mission?
                .Where(m => m != null && !string.IsNullOrEmpty(m.Id) && !IsMissionSkippedOffline(m.Id))
                .ToList();
            if (missions == null || missions.Count == 0) return;

            var currentMissionIndex = missions.FindIndex(m => m.Id == _data.CurrentMissionId);
            if (currentMissionIndex > -1)
            {
                if (currentMissionIndex + 1 < missions.Count)
                {
                    _data.CurrentMissionId = missions[currentMissionIndex + 1].Id;
                }
                else
                {
                    _data.CurrentMissionId = null;
                    if (shouldSave) Save();
                    return;
                }
            }
            else if (shouldReset)
            {
                // Get first mission
                _data.CurrentMissionId = missions[0].Id;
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
            if (data == null || string.IsNullOrEmpty(data.AchievementId) || !data.AchievementId.StartsWith("NV")) return;
            if (_data?.Progress == null) return;

            var missionIndex = _data.Progress.FindIndex(i => i != null && i.Id == data.AchievementId);
            if (missionIndex < 0)
            {
                return;
            }
            
            Logger.Info("@dnntung: Handling new achievement " + JsonConvert.SerializeObject(data));
            
            var tasks = _data.Progress[missionIndex].Tasks;
            if (tasks != null)
            {
                for (var i = 0; i < tasks.Count; i++)
                {
                    if (tasks[i]) continue;
                    tasks[i] = true;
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
            var signal = _queue.Peek();
            GameMessenger.Global.Publish(new TutorialSignalMessage(signal));
            OnNewSignal?.Invoke(signal);
        }
        
        public void BroadcastLatestSignal(bool shouldGetCurrentMission = false)
        {
            if (!_queue.Any() && shouldGetCurrentMission)
            {
                if (string.IsNullOrEmpty(_data?.CurrentMissionId))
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
                IsBroadcasting = false;
                return;
            }
            _queue.Dequeue();
            BroadcastSignal();
        }


        public void CleanUp()
        {
            if (Common.gameConfig?.Achievement != null)
            {
                Common.gameConfig.Achievement.OnNotificationReceived -= HandleOnNewAchievement;
            }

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
            if (string.IsNullOrWhiteSpace(actionCode)) return;
            if (_data?.Progress == null)
            {
                Logger.Warning("TutorialController", $"Ignoring tutorial action '{actionCode}': tutorial data not initialized.");
                return;
            }

            var parts = actionCode.Split('_');
            if (parts.Length < 2 || !int.TryParse(parts[1], out var oneBasedTaskIndex))
            {
                Logger.Warning("TutorialController", $"Ignoring malformed tutorial action code: '{actionCode}'.");
                return;
            }

            var missionId = parts[0];
            Logger.NotificationInfo("@dnntung: Doing action " + actionCode);
            
            if (missionId != _data.CurrentMissionId && !force)
            {
                Logger.Warning("TutorialController", $"Skipping out-of-order tutorial action '{actionCode}'. Current mission is '{_data.CurrentMissionId}', action mission is '{missionId}'.");
                return;
            }
            
            var taskIndex = oneBasedTaskIndex - 1;
            var missionIndex = _data.Progress.FindIndex(i => i != null && i.Id == missionId);
            if (missionIndex < 0 || missionIndex >= _data.Progress.Count)
            {
                Logger.Warning("TutorialController", $"Tutorial mission '{missionId}' not found for action '{actionCode}'.");
                return;
            }

            var missionProgress = _data.Progress[missionIndex];
            if (missionProgress.Tasks == null || taskIndex < 0 || taskIndex >= missionProgress.Tasks.Count)
            {
                Logger.Warning("TutorialController", $"Tutorial task index {taskIndex} out of range for mission '{missionId}' (action '{actionCode}').");
                return;
            }

            if (missionProgress.Tasks[taskIndex])
            {
                Logger.Warning("TutorialController", $"Tutorial task already completed for action '{actionCode}'.");
                return;
            }

            missionProgress.Tasks[taskIndex] = true;
            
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

            // In offline mode there is no push notification from Nakama when all tasks finish,
            // so persist completion and emit AchievementCompleted directly once the mission's tasks are all done.
            if (missionProgress.IsCompleted)
            {
                _ = ServerController.Instance?.RpcClient?.MarkTutorialMissionCompleted(Common.gameConfig?.Session, missionId);
                HandleOnNewAchievement(new AchievementAcquiredData()
                {
                    AchievementId = missionId
                });
            }
        }
        public async Task TryClaimOnLoadGame()
        {
            if (_data?.Progress == null) return;
            var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
            if (questDict == null || !questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var tutorialGroup) || tutorialGroup?.Achievements == null)
            {
                Logger.Warning("TutorialController", "QuestDictionary missing 'tutorial' key in offline mode; skipping TryClaimOnLoadGame.");
                return;
            }
            var missions = Common.BaseTutorialMissionContentData?.Mission;
            if (missions == null) return;

            var tutorialList = tutorialGroup.Achievements.Where(a => a != null && !string.IsNullOrEmpty(a.Id)).ToList();
            foreach (var mission in missions)
            {
                if (mission == null || string.IsNullOrEmpty(mission.Id)) continue;
                var achievement = tutorialList.FirstOrDefault(a => a.Id == mission.Id);
                if (achievement != null)
                {
                    await TryClaimMission(mission.Id, achievement);
                }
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
        private async Task TryClaimMission(string missionId, RpcAchievement tutorialAchive)
        {
            if (_data?.Progress == null || tutorialAchive == null || string.IsNullOrEmpty(missionId)) return;
            if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null) return;

            var missionIndex = _data.Progress.FindIndex(i => i != null && i.Id == missionId);
            if (missionIndex < 0) return;
            if (SafeCheckIsClaimed(tutorialAchive)) return;
            if (_data.Progress[missionIndex].IsCompleted && SafeCheckCanClaim(tutorialAchive))
            {
                await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, missionId);
            }
        }

        private static bool SafeCheckCanClaim(RpcAchievement achievement)
        {
            if (achievement == null || achievement.Values == null) return false;
            try
            {
                return QuestManager.CheckCanClaim(achievement);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool SafeCheckIsClaimed(RpcAchievement achievement)
        {
            if (achievement == null || string.IsNullOrWhiteSpace(achievement.ClaimTime)) return false;
            if (!DateTime.TryParse(achievement.ClaimTime, out _)) return false;
            try
            {
                return QuestManager.CheckIsClaimed(achievement);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static DateTime? SafeGetClaimTime(RpcAchievement achievement)
        {
            if (achievement == null || string.IsNullOrWhiteSpace(achievement.ClaimTime)) return null;
            return DateTime.TryParse(achievement.ClaimTime, out var parsed) ? parsed : (DateTime?)null;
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
            if (_data?.Progress == null) return;
            var currentMissionId = _data.CurrentMissionId;
            if (string.IsNullOrEmpty(currentMissionId)) return;

            for (var index = _data.Progress.Count - 1; index > 0; index--)
            {
                var mission = _data.Progress[index];
                if (mission?.Id == null || mission.Id.Length <= 2) continue;
                try
                {
                    // get claim time from previous mission for every mission after mission 3
                    // because every mission after NV3 moved up 1 index in V3
                    if (int.TryParse(mission.Id[2..], out int idNumber) && idNumber >= 4)
                    {
                        var prevMission = _data.Progress[index - 1];
                        if (prevMission != null) mission.ClaimedAt = prevMission.ClaimedAt;
                    }
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }
                
            }

            if (!currentMissionId.StartsWith("NV") || currentMissionId.Length <= 2) return;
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
                var currentTasks = Common.gameConfig?.Tutorial?.Data?.Progress?.Find(m => m != null && m.Id == "NV3")?.Tasks;
                var finishedTaskCount = currentTasks?.Count(t => t) ?? 0;
                // If haven't done any task in mission NV3 => Stay in mission NV3
                // Else switch to mission NV4
                if (finishedTaskCount > 0)
                {
                    skipCurrentMission = true;
                }
            }

            if (skipCurrentMission)
            {
                var currentMission = _data.Progress.Find(x => x != null && x.Id == currentMissionId);
                if (currentMission != null) currentMission.IsCompleted = true;
                GetNextMission();
            }
        }

        

        #endregion
    }
}