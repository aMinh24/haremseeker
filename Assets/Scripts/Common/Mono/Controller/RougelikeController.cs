
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Newtonsoft.Json;
using UnityEngine;
using Resources = Game.Constants.Resources;

namespace Game.Rougelike
{
    public partial class RougelikeController: GameModeController
    {
        private bool _isTesting = false;
        public bool IsTesting
        {
            get => _isTesting;
            set
            {
                _isTesting = value;
                Logger.ConditionalInfo("Rougelike | Testing mode", _isTesting.ToString(), _isTesting);
            }
        }

        // ONLY CHANGE THIS ON NEW PlayerData Structure
        // This will force users to re-init new PlayerData
        public const string PLAYER_DATA_VERSION = "v5";
        public static bool IsInDebugMode = false;
        private string _dataId = null;
        public PlayerData PlayerData { get; private set; } = null;
        public bool RunEnded = false;
        public List<PotionData> QueuePotionReward = new List<PotionData>();
        public Dictionary<string, int> RunRewardedResources = new Dictionary<string, int>();

        public int TotalMapBossCount
        {
            get
            {
                return _worldMap?.maps?.Values.Count(c => c.hasBoss) ?? 0;
            }
        }

        public MapAssetData CurrentMapAsset
        {
            get
            {
                var themeIdx = CurrentMap?.themeIndex ?? 0;
                if (themeIdx < 0 || themeIdx >= GameConfig.Roguelike.MapIds.Count) themeIdx = 0;
                return Common.RougelikeItemsData?.MapAssetsByIds?.GetValueOrDefault(GameConfig.Roguelike.MapIds[themeIdx]);
            }
        }
        public MapData CurrentMap
        {
            get
            {
                if (_worldMap?.maps == null) return null;
                if (PlayerData?.currentMapPos == null)
                {
                    // Get starting map
                    return _worldMap.maps.Values.FirstOrDefault(m => m.type == MapType.Start);
                }

                return _worldMap.maps.GetValueOrDefault(PlayerData.currentMapPos);
            }
        }
        private WorldMapData _worldMap = null;
        private MapPos _interactingCellPos = null;
        
        
        // Story progress
        private int _storyActionIndex = -1;
        private StoryOptionData _storyOption = null;
        public static bool IsInStory => Common.gameConfig.Rougelike._storyOption != null && Common.gameConfig.Rougelike._storyActionIndex > -1;

        public static bool AllUnitDead
        {
            get
            {
                var hps = Common.gameConfig?.Rougelike?.PlayerData?.unitHps;
                if (hps == null || hps.Count == 0) return false;
                Logger.Info(JsonConvert.SerializeObject(hps));
                return !hps.Values.Any(hp => hp > 0);
            }
        }
        public static bool HasTorch => (Common.gameConfig?.Rougelike?.PlayerData?.lightFuel ?? 0) > 0;
        public static bool HasMaxTorch => (Common.gameConfig?.Rougelike?.PlayerData?.lightFuel ?? 0) >= GameConfig.Roguelike.MAX_TORCH;
        public static bool CanClaimMoreRelics => true;
        public static bool CanClaimMoreRunes => true;
        public static bool CanClaimMorePotions => Common.gameConfig?.Rougelike?.PlayerData != null &&
                                                  Common.gameConfig.Rougelike.PlayerData.ownedPotions.Count < Common.gameConfig.Rougelike.PlayerData.maxPotionSlotCount;
        public static bool HasPreviousSession
        {
            get
            {
                Logger.ConditionalInfo("Has previous session", $"{Common.gameConfig?.Rougelike?.PlayerData != null} | {Common.gameConfig?.Rougelike?.CurrentMap != null}");
                return Common.gameConfig?.Rougelike?.PlayerData != null && Common.gameConfig?.Rougelike?.CurrentMap != null;
            }
        }

        private static bool _isProcessing = false;

        public static bool IsProcessing
        {
            get
            {
                Logger.ConditionalInfo("[ROGUELIKE] Is processing?", isTrue: _isProcessing);
                return _isProcessing;
            }
            set
            {
                Logger.ConditionalInfo("[ROGUELIKE] Setting isProcessing ->", isTrue: value);
                _isProcessing = value;
            }
        }
        public static bool HasEnoughUnitSelected => Common.gameConfig.Rougelike.PlayerData?.unitSpecs?.Count ==
                                                    GameConfig.Roguelike.MAX_UNIT_SELECTION;

        public static WorldMapData WorldMapData => Common.gameConfig.Rougelike._worldMap;
        
        public event Action OnMapProgressChanged;
        public event Action OnPotionChanged;
        public event Action OnResourceChanged;
        public event Action OnRuneChanged;
        public event Action OnRunEnded;
        public event Action OnItemConfirm;

        public async Task<bool> Init(bool isTesting = false)
        {
            ControllerName = "RougelikeController";
            storageCollection = "rougelike";
            LeaderboardName = Leaderboards.RougelikeMode;
            storageKey = "data";

            await GetPlayerData();
            
            // [TESTING]
            if (isTesting && PlayerData == null)
            {
                PlayerData = new PlayerData()
                {
                    unitSpecs = GameStorage.GetPublicStorage2(new List<string>() {"U-06", "U-67", "U-69", "U-03", "U-12"}).unitLiveStats,
                    lightFuel = 999,
                    unitHps = new Dictionary<string, float>()
                    {
                        {"U-06", 1},
                        {"U-67", 0},
                        {"U-69", 0},
                        {"U-03", 1},
                        {"U-12", 1},
                    }
                };
            }

            return true;
        }

        public static async Task InitDebugMode()
        {
            IsInDebugMode = await GameStorage.IsInDebugMode();
        }

        public async Task<bool> InitRun(List<UnitConfig> units)
        {
            RunEnded = false;
            _interactingCellPos = null;
            _storyOption = null;
            _storyActionIndex = -1;
            QueuePotionReward?.Clear();
            RunRewardedResources?.Clear();

            var unitHps = new Dictionary<string, float>();
            var safeUnits = units ?? new List<UnitConfig>();
            var unitIds = new List<string>();
            var cardIds = new List<string>();
            foreach (var u in safeUnits)
            {
                if (u?.unitInfo == null || string.IsNullOrEmpty(u.unitInfo.id)) continue;
                unitIds.Add(u.unitInfo.id);
                unitHps[u.unitInfo.id] = 1f;
                if (u.cards != null)
                {
                    cardIds.AddRange(u.cards.Where(c => c?.cardInfo != null).Select(c => c.cardInfo.id));
                }
            }

            await InitPlayer(
                unitHps, 
                GameStorage.GetPublicStorage2(unitIds)?.unitLiveStats ?? new List<UnitLiveStat>(),
                cardIds);
            await InitPlayerWorldMap(false);
            await MoveToMap(false, shouldLog: false);
            
            return await SavePlayerData();
        }

        public async Task CleanUp(bool shouldCleanUpEvents = true)
        {
            IsProcessing = true;
            if (shouldCleanUpEvents)
            {
                OnRunEnded = null;
                OnMapProgressChanged = null;
                OnPotionChanged = null;
                OnRuneChanged = null;
                OnResourceChanged = null;
            }

            await ProceedStoryAction(shouldSave: false);
            await SavePlayerData();

            PlayerData = null;
            _interactingCellPos = null;
            _worldMap = null;
            RunEnded = false;
            
            Logger.Info("A4");


            IsProcessing = false;
            base.CleanUp();
        }
    }
}
