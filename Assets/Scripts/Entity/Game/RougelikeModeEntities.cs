using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using UnityEngine.Serialization;

namespace Game.Rougelike.Entities
{
    public enum ActionItemType
    {
        Relic,
        Potion,
        Trap,
        Bonfire,
        Story,
        None
    }

    public enum StoryEnemyType
    {
        [EnumMember(Value = "easy")]
        Easy, 
        [EnumMember(Value = "normal")]
        Normal, 
        [EnumMember(Value = "hard")]
        Hard
    }

    [Serializable]
    public class StoryEnemyData
    {
        public StoryEnemyType type = StoryEnemyType.Normal;
    }
    
    [Serializable]
    public class ShopItemData<T>
    {
        public T itemData;
        public int price;
    }
    
    [Serializable]
    public class RougelikeJsonData
    {
        [JsonProperty("gate_quests")] public readonly List<GateQuestData> GateQuests = new();
        [JsonProperty("traps")] public readonly List<TrapData> Traps = new();
        [JsonProperty("relics")] public readonly List<RelicData> Relics = new();
        [JsonProperty("potions")]public readonly List<PotionData> Potions = new();
        [JsonProperty("stories")] public readonly List<StoryData> Stories = new();
        [JsonProperty("scoring_criteria")] public readonly List<ScoreCriteria> ScoringCriteria = new();
        [JsonProperty("maps_assets")] public readonly Dictionary<string, MapAssetData> MapAssetsByIds = new();
    }

    public class MapAssetData
    {
        public string rootPath = null;
        public string custom1x1Path = null;
        public string custom1x2Path = null;
        public string custom2x1Path = null;
        public string custom2x2Path = null;
        public string customPlatePath = null;
        public string customParticlePath = null;
        public string customWallPath = null;
        [JsonProperty("1x1")] public MapBlockAssetData b1x1 = null;
        [JsonProperty("1x2")] public MapBlockAssetData b1x2 = null;
        [JsonProperty("2x1")] public MapBlockAssetData b2x1 = null;
        [JsonProperty("2x2")] public MapBlockAssetData b2x2 = null;
        public MapBlockAssetData wall = null;
        public MapBlockAssetData particle = null;
        public MapBlockAssetData plate = null;
        public bool notAvailable = false;
    }

    public class MapBlockAssetData
    {
        public List<string> common;
        public List<string> uncommon;
        public float customUncommonSpawnRate = 0;
        public Dictionary<string, List<string>> custom;
    }
    
    [Serializable]
    public enum StoryRarity
    {
        [EnumMember(Value = "common")]
        Common,
        [EnumMember(Value = "rare")]
        Rare, 
        [EnumMember(Value = "epic")]
        Epic,
    }

    [Serializable]
    public enum GateQuestType
    {
        [EnumMember(Value = "has_relic")]
        HasRelic, 
        [EnumMember(Value = "has_rune")]
        HasRune,
        [EnumMember(Value = "has_potion")]
        HasPotion,
        [EnumMember(Value = "has_obol_spent")]
        HasObolSpent,
        [EnumMember(Value = "has_enlightened")]
        HasEnlightened,
        [EnumMember(Value = "kill_map_boss")]
        KillMapBoss,
        [EnumMember(Value = "kill_enemies")]
        KillEnemies,
    }


    [Serializable]
    public class GateQuestData
    {
        public string id;
        public string name = "???";
        [JsonProperty("name_es")] public string nameEs = "???";
        [JsonProperty("name_fr")] public string nameFr = "???";
        [JsonProperty("name_ru")] public string nameRu = "???";
        [JsonProperty("name_vi")] public string nameVi = "???";
        [JsonProperty("name_zh")] public string nameZh = "???";
        public GateQuestType type;
        public string desc = "???";
        [JsonProperty("desc_es")] public string descEs = "???";
        [JsonProperty("desc_fr")] public string descFr = "???";
        [JsonProperty("desc_ru")] public string descRu = "???";
        [JsonProperty("desc_vi")] public string descVi = "???";
        [JsonProperty("desc_zh")] public string descZh = "???";
        public GateQuestVarData var = new();
        
        public Dictionary<string, DisplayData> LocaleData = new();
        
        public DisplayData LocaleDisplayData => LocaleData[GameSettingsController.Instance.gameSettings.langCode];


    }

    [Serializable]
    public class GateQuestVarData
    {
        public string id;
        public int quantity = 1;
    }

    [Serializable]
    public enum StoryType
    {
        [EnumMember(Value = "battle")]
        Battle,
        [EnumMember(Value = "default")]
        Default
    }
    
    [Serializable]
    public enum StoryOptionType
    {
        [EnumMember(Value = "navigate")]
        JumpToScene,
        [EnumMember(Value = "battle")]
        Battle,
        [EnumMember(Value = "lose_hp")]
        LoseHp,
        [EnumMember(Value = "receive_hp")]
        ReceiveHp,
        [EnumMember(Value = "lose_obol")]
        LoseObol,
        [EnumMember(Value = "get_rune")]
        GetRune,
        [EnumMember(Value = "get_relic")]
        GetRelic,
        [EnumMember(Value = "get_potion")]
        GetPotion,
        [EnumMember(Value = "get_status_fx")]
        GetStatusFx,
        [EnumMember(Value = "get_torch")]
        GetTorch,
        [EnumMember(Value = "exit")]
        Exit
    }

    [Serializable]
    public class StoryOptionAction
    {
        public StoryOptionType type = StoryOptionType.Exit;
        public object value;
    }

    [Serializable]
    public class StoryRelicReward
    {
        [JsonProperty("rarity_rate")] public Dictionary<float,  List<RelicRarity>> rarityRate;
        public string id;
    }
    
    [Serializable]
    public class StoryPotionReward
    {
        [JsonProperty("rarity_rate")] public Dictionary<float,  List<PotionRarity>> rarityRate;
        public string id;
    }

    [Serializable]
    public class StoryOptionData
    {
        public string id;
        [JsonProperty("confirm_msg")] public string confirmMessage;
        [JsonProperty("confirm_msg_es")] public string confirmMessageEs;
        [JsonProperty("confirm_msg_fr")] public string confirmMessageFr;
        [JsonProperty("confirm_msg_ru")] public string confirmMessageRu;
        [JsonProperty("confirm_msg_vi")] public string confirmMessageVi;
        [JsonProperty("confirm_msg_zh")] public string confirmMessageZh;
        [JsonProperty("label")] public string title = "???";
        [JsonProperty("label_es")] public string titleEs = "???";
        [JsonProperty("label_fr")] public string titleFr = "???";
        [JsonProperty("label_ru")] public string titleRu = "???";
        [JsonProperty("label_vi")] public string titleVi = "???";
        [JsonProperty("label_zh")] public string titleZh = "???";
        public List<StoryOptionAction> actions = new();
        
        public Dictionary<string, DisplayData> LocaleData = new();

        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = title});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }
    }

    [Serializable]
    public class StorySceneData
    {
        public string id;
        public string title = "Unknown???";
        [JsonProperty("title_es")] public string titleEs = "???";
        [JsonProperty("title_fr")] public string titleFr = "???";
        [JsonProperty("title_ru")] public string titleRu = "???";
        [JsonProperty("title_vi")] public string titleVi = "???";
        [JsonProperty("title_zh")] public string titleZh = "???";
        public string desc = "???";
        [JsonProperty("desc_es")] public string descEs = "???";
        [JsonProperty("desc_fr")] public string descFr = "???";
        [JsonProperty("desc_ru")] public string descRu = "???";
        [JsonProperty("desc_vi")] public string descVi = "???";
        [JsonProperty("desc_zh")] public string descZh = "???";
        [JsonProperty("buttons")] public List<StoryOptionData> options = new();
        public string bg;
        
        public Dictionary<string, DisplayData> LocaleData = new();

        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = title, desc = desc});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }
    }

    [Serializable]
    public class StoryData
    {
        public string id;
        public StoryRarity rarity = StoryRarity.Common;
        public string name = "???";
        public string desc = "???";
        public List<StorySceneData> scenes = new();
        [JsonProperty("init_scene_id")] public string initSceneId = "Scene1";
        public StoryType type = StoryType.Default;
        public DataTag tag = DataTag.Unavailable;


    }

    [Serializable]
    public enum RelicRarity
    {
        [EnumMember(Value = "Common")]
        Common,
        [EnumMember(Value = "Rare")]
        Rare, 
        [EnumMember(Value = "Epic")]
        Epic,
    }
    
    [Serializable]
    public enum PotionRarity
    {
        [EnumMember(Value = "Common")]
        Common,
        [EnumMember(Value = "Rare")]
        Rare, 
        [EnumMember(Value = "Epic")]
        Epic,
    }
    
    [Serializable]
    public enum DataTag
    {
        [EnumMember(Value = "Available")]
        Available,
        [EnumMember(Value = "Unavailable")]
        Unavailable, 
    }
    
    [Serializable]
    public enum UsageType
    {
        [EnumMember(Value = "life_time")]
        Lifetime,
        [EnumMember(Value = "one_time")]
        Onetime, 
        [EnumMember(Value = "on_trigger")]
        OnTrigger
    }

    public enum PotionTarget
    {
        [EnumMember(Value = "unit")]
        Unit,
        [EnumMember(Value = "none")]
        None
    }

    public enum ConfirmType
    {
        [EnumMember(Value = "duplicate_rune")]
        DuplicateRune,
        [EnumMember(Value = "first_ingame_rune")]
        FirstInGameRune,
    }
    
    [Serializable]
    public class TrapData
    {
        public string id;
        public string name = "???";
        [JsonProperty("name_es")] public string nameEs = "???";
        [JsonProperty("name_fr")] public string nameFr = "???";
        [JsonProperty("name_ru")] public string nameRu = "???";
        [JsonProperty("name_vi")] public string nameVi = "???";
        [JsonProperty("name_zh")] public string nameZh = "???";
        [JsonProperty("asset_path")] public string assetPath;
        public string desc = "???";
        [JsonProperty("desc_es")] public string descEs = "???";
        [JsonProperty("desc_fr")] public string descFr = "???";
        [JsonProperty("desc_ru")] public string descRu = "???";
        [JsonProperty("desc_vi")] public string descVi = "???";
        [JsonProperty("desc_zh")] public string descZh = "???";
        public int var; 
        public DataTag tag = DataTag.Unavailable;
        [JsonProperty("usage_types")] public List<UsageType> usageTypes = new();
        
        public Dictionary<string, DisplayData> LocaleData = new();

        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = name, desc = desc});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }


    }
    
    [Serializable]
    public class RelicData
    {
        [JsonProperty("usage_types")] public List<UsageType> usageTypes;
        public string id;
        public int pA;
        public int pB;
        public RelicRarity rarity = RelicRarity.Common;
        public string name = "???";
        [JsonProperty("name_es")] public string nameEs = "???";
        [JsonProperty("name_fr")] public string nameFr = "???";
        [JsonProperty("name_ru")] public string nameRu = "???";
        [JsonProperty("name_vi")] public string nameVi = "???";
        [JsonProperty("name_zh")] public string nameZh = "???";
        public string desc = "???";
        [JsonProperty("desc_es")] public string descEs = "???";
        [JsonProperty("desc_fr")] public string descFr = "???";
        [JsonProperty("desc_ru")] public string descRu = "???";
        [JsonProperty("desc_vi")] public string descVi = "???";
        [JsonProperty("desc_zh")] public string descZh = "???";
        public string imgPath = "";
        public DataTag tag = DataTag.Unavailable;
        public int turn = -1;
        [JsonProperty("confirm_required")] public bool confirmRequired;
        [JsonProperty("confirm_type")] public ConfirmType confirmType;
        
        public Dictionary<string, DisplayData> LocaleData = new();
        
        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = name, desc = desc});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }


    }



    [Serializable]
    public class PotionData
    {
        [JsonProperty("usage_types")] public List<UsageType> usageTypes = new() { UsageType.Onetime};
        public string id;
        public int pA;
        public int pB;
        public PotionRarity rarity = PotionRarity.Common;
        public string name = "???";
        public string desc = "???";
        [JsonProperty("name_es")] public string nameEs = "???";
        [JsonProperty("name_fr")] public string nameFr = "???";
        [JsonProperty("name_ru")] public string nameRu = "???";
        [JsonProperty("name_vi")] public string nameVi = "???";
        [JsonProperty("name_zh")] public string nameZh = "???";
        [JsonProperty("desc_es")] public string descEs = "???";
        [JsonProperty("desc_fr")] public string descFr = "???";
        [JsonProperty("desc_ru")] public string descRu = "???";
        [JsonProperty("desc_vi")] public string descVi = "???";
        [JsonProperty("desc_zh")] public string descZh = "???";
        [JsonProperty("usable")] public bool isUsable = true;
        public DataTag tag = DataTag.Unavailable;
        public PotionTarget target = PotionTarget.None;
        
        public Dictionary<string, DisplayData> LocaleData = new();
        
        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = name, desc = desc});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }


    }
    
    [Serializable]
    public enum MapCellLightingLevel
    {
        [EnumMember(Value = "none")]
        None,
        [EnumMember(Value = "half")]
        Half, 
        [EnumMember(Value = "full")]
        Full,
    }
    
    [Serializable]
    public enum MapEngageCellType
    {
        [EnumMember(Value = "key")]
        Gate, 
        [EnumMember(Value = "boss")]
        Boss, 
        [EnumMember(Value = "enemy")]
        Enemy,
        [EnumMember(Value = "loot")]
        Loot, 
        [EnumMember(Value = "trap")]
        Trap
    }
    [Serializable]
    public enum MapEventCellType
    {
        [EnumMember(Value = "Shop")]
        Shop,
        [EnumMember(Value = "Rest")]
        Bonfire,
        [EnumMember(Value = "Treasure")]
        Treasure, 
        [EnumMember(Value = "Story")]
        Story,
    }
    [Serializable]

    public enum MapTerrainCellType
    {
        [EnumMember(Value = "terrain1x1")]
        Size1x1,
        [EnumMember(Value = "terrain1x2")]
        Size1x2,
        [EnumMember(Value = "terrain2x1")]
        Size2x1,
        [EnumMember(Value = "terrain2x2")]
        Size2x2,
    }
    [Serializable]
    public enum MapCellType
    {
        [EnumMember(Value = "terrain")]
        Obstacle,
        [EnumMember(Value = "path")]
        Path,
        [EnumMember(Value = "wall")]
        Wall,
        [EnumMember(Value = "engage")]
        EngageNode,
        [EnumMember(Value = "event")]
        EventNode,
        [EnumMember(Value = "entrance")]
            EntranceNode
    }
    
    [Serializable]
    public enum MapType
    {
        [EnumMember(Value = "start")]
        Start,
        [EnumMember(Value = "path")]
        Path,
        [EnumMember(Value = "boss")]
        End,
    }
    
    [Serializable]
    public enum MapGateDirection
    {
        [EnumMember(Value = "top")]
        Top,
        [EnumMember(Value = "bottom")]
        Bottom,
        [EnumMember(Value = "left")]
        Left,
        [EnumMember(Value = "right")]
        Right
    }

    [Serializable]
    public class WorldMapData
    {
        public MapSize size;
        // Raw world map data received from server
        [JsonProperty("maps")] public Dictionary<string, MapData> rawMaps = new();
        // Parsed world map data
        [JsonProperty("deserialized_maps")] public Dictionary<MapPos, MapData> maps = new();

        /// <summary>
        /// Import player maps data to the current world map
        /// </summary>
        /// <param name="data"></param>
        public void Import(Dictionary<MapPos, PlayerMapData> data)
        {
            foreach (var (pos, savedMap) in data)
            {
                if (!maps.ContainsKey(pos)) continue;
                var mapData = maps[pos];
                mapData.isEntered = savedMap.isEntered;
                mapData.lighting = Common.ToMapPosDict(savedMap.lighting);
                foreach (var (rawCellPos, savedCellData) in savedMap.cells)
                {
                    var cellPos = MapPos.FromString(rawCellPos);
                    if (!mapData.cells.ContainsKey(cellPos)) continue;
                    var cellData = mapData.cells[cellPos];
                    
                    // Import player saved data
                    cellData.canReEnter = Common.gameConfig.Rougelike.CanReEnter(cellPos, cellData);
                    cellData.isEntered = savedCellData.isEntered;
                    cellData.assetIndex = savedCellData.assetIndex;
                    cellData.isUncommonAsset = savedCellData.isUncommonAsset;
                    cellData.plateAssetIndex = savedCellData.plateAssetIndex;
                    cellData.isUncommonPlateAsset = savedCellData.isUncommonPlateAsset;
                    cellData.customAssetType = savedCellData.customAssetType;
                    // Import map's generated data for player
                    if (savedCellData.lootData != null && cellData.engageData != null)  cellData.engageData.lootData = savedCellData.lootData;
                    if (savedCellData.shopData != null && cellData.eventData != null) cellData.eventData.shopData = savedCellData.shopData;
                    if (savedCellData.storyData != null && cellData.eventData != null)
                        cellData.eventData.storyData = savedCellData.storyData;
                    if (savedCellData.enemiesData != null && cellData.engageData != null)
                        cellData.engageData.generatedUnits = savedCellData.enemiesData;

                }
            }
        }
    }
    
  
    
    [Serializable]
    public class MapData
    {
        [JsonProperty("bg")] public int themeIndex = 0;
        public bool hasBoss;
        public bool isEntered;
        public int level;
        [JsonProperty("map_type")] public MapType type = MapType.Path;
        public MapSize size;
        [JsonIgnore] public Dictionary<MapPos, MapCellData> cells = new();
        [JsonProperty("cells")] public Dictionary<string, MapCellData> rawCells = new();
        [JsonProperty("lighting")] public Dictionary<string, MapCellLightingLevel> rawLighting = new();
        [JsonIgnore] public Dictionary<MapPos, MapCellLightingLevel> lighting = new();
        
        public PlayerMapData ToPlayerMapData()
        {
            var playerCells = new Dictionary<MapPos, PlayerMapCellData>();
            foreach (var (pos, data) in cells)
            {
                var playerData = data.ToPlayerMapCellData();
                var dataInString = JsonConvert.SerializeObject(playerData);
                if (dataInString == "{}") continue;
                playerCells.Add(pos, playerData);
            }

            return new PlayerMapData()
            {
                lighting = Common.ToStringDict(lighting),
                isEntered = isEntered,
                cells = Common.ToStringDict(playerCells),
            };
        }
    }
    
    [Serializable]
    public class PlayerMapData
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool isEntered;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public Dictionary<string, MapCellLightingLevel> lighting = new();
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public Dictionary<string, PlayerMapCellData> cells = new();
    }

    [Serializable]
    public class MapCellData
    {
        public string id;
        public int assetIndex;
        public int plateAssetIndex;
        public string customAssetType = null;
        public bool isUncommonAsset = false;
        public bool isUncommonPlateAsset = false;
        public MapCellType type;
        [JsonProperty("engage_data")] public MapEngageNodeData engageData;
        [JsonProperty("event_data")] public MapEventNodeData eventData;
        [JsonProperty("terrain_data")] public MapObstacleNodeData obstacleData;
        public bool isEntered;
        public bool isEnteredBefore;
        public bool canReEnter = true;
        
        public PlayerMapCellData ToPlayerMapCellData()
        {
            return new PlayerMapCellData()
            {
                isEntered = isEntered,
                isUncommonAsset = isUncommonAsset,
                isUncommonPlateAsset = isUncommonPlateAsset,
                assetIndex = assetIndex,
                customAssetType = customAssetType,
                plateAssetIndex = plateAssetIndex,
                isEnteredBefore = isEnteredBefore,
                lootData = engageData?.lootData,
                shopData = eventData?.shopData,
                storyData =  eventData?.storyData, 
                enemiesData = engageData?.generatedUnits
            };
        }
    }

    [Serializable]
    public class PlayerMapCellData
    {
        [JsonProperty("custom_asset_type", NullValueHandling = NullValueHandling.Ignore)] public string customAssetType = null;
        [JsonProperty("asset_index", DefaultValueHandling = DefaultValueHandling.Ignore)] public int assetIndex;
        [JsonProperty("plate_asset_index", DefaultValueHandling = DefaultValueHandling.Ignore)] public int plateAssetIndex;
        [JsonProperty("is_uncommon_asset", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool isUncommonAsset = false;
        [JsonProperty("is_uncommon_plate_asset", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool isUncommonPlateAsset = false;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool isEntered;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool isEnteredBefore;
        [JsonProperty("shop_cached_data", NullValueHandling = NullValueHandling.Ignore)]
        public MapEventShopData shopData;
        [JsonProperty("loot_cached_data", NullValueHandling=NullValueHandling.Ignore)] public MapEngageLootData lootData;
        [JsonProperty("story_cached_data", NullValueHandling = NullValueHandling.Ignore)]
        public MapEventStoryData storyData;
        [JsonProperty("enemies_cache_data", NullValueHandling = NullValueHandling.Ignore)]
        public List<UnitInitData> enemiesData;
    }

    public class MapObstacleNodeData
    {
        public MapTerrainCellType type; // RougelikeObstacleNodeTypes
        [JsonIgnore] public MapPos linkedPos;
    }

    public class MapEngageNodeData
    {
        [JsonProperty("node_id")] public string nodeId;
        public MapEngageCellType type;
        public List<UnitInitData> units = new();
        [JsonProperty("generated_units")] public List<UnitInitData> generatedUnits;
        public UnitInitData boss = null;
        [JsonProperty("standing_unit_id")] public string standingUnitId;
        [JsonProperty("power_multiplier")] public float powerMultiplier = 1;
        [JsonProperty("gate_node_id")] public string gateId;
        [JsonProperty("next_gate_id")] public string rawGateDestinationCellPos;
        [JsonProperty("next_map_id")] public string rawGateDestinationMapPos;
        public MapPos gateDestinationCellPos;
        public MapPos gateDestinationMapPos;
        public MapEngageLootData lootData;
        [JsonIgnore] public GateQuestData gateData = null;
    }

    public class RuneData
    {
        public string id;
        [JsonProperty("turn_showable")] public int turnShowable = -1;
    }

    public class UnitInitData
    {
        [JsonProperty("unit_resource_id")] public string unitResourceId;
        [JsonProperty("unit_id", DefaultValueHandling = DefaultValueHandling.Ignore)] public string id;
        [JsonProperty("attack_multiplier", DefaultValueHandling = DefaultValueHandling.Ignore)] public float atkMultiplier = 1;
        [JsonProperty("maxhp_multiplier", DefaultValueHandling = DefaultValueHandling.Ignore)] public float maxHpMultipler = 1;
        [JsonProperty("speed_multiplier", DefaultValueHandling = DefaultValueHandling.Ignore)] public float spdMultiplier = 1;
        [JsonProperty("hp_percentage", DefaultValueHandling = DefaultValueHandling.Ignore)] public float currentHpPercentage = 1;
        [JsonProperty("custom_hp", NullValueHandling = NullValueHandling.Ignore)] public float? customHp;
        [JsonProperty("custom_max_hp", NullValueHandling = NullValueHandling.Ignore)] public float? customMaxHp;
        [JsonProperty("custom_atk", NullValueHandling = NullValueHandling.Ignore)] public float? customAtk;
        [JsonProperty("custom_spd", NullValueHandling = NullValueHandling.Ignore)] public float? customSpd;
        [JsonProperty("custom_spec", NullValueHandling = NullValueHandling.Ignore)] public UnitLiveStat customSpec;
        [JsonIgnore] public UnitConfig config = null;
        [JsonProperty("custom_star")] public int? starCount;
    }

    public class MapEventNodeData
    {
        [JsonProperty("node_id")] public string nodeId;
        public MapEventCellType type;
        [JsonProperty("shop_data")] public MapEventShopData shopData;
        [JsonProperty("story_data")] public MapEventStoryData storyData;

    }

    [Serializable]
    public class MapEventStoryData
    {
        public string id;
        [JsonProperty("current_scene_id")] public string currentSceneId;
        [JsonProperty("current_scene_option")] public string currentSceneOptionId;
        [JsonProperty("current_scene_option_step")]
        public int currentSceneOptionStepIndex = -1;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool ended;
        [JsonIgnore] public StoryData data;

    }

    public class MapEventShopData
    {
        [JsonProperty("relics_price_by_id", NullValueHandling=NullValueHandling.Ignore)] public Dictionary<string, int> relicsPriceById;
        [JsonProperty("runes_price_by_id", NullValueHandling=NullValueHandling.Ignore)] public Dictionary<string, int> runesPriceById;
        [JsonProperty("potions_price_by_id", NullValueHandling=NullValueHandling.Ignore)] public Dictionary<string, int> potionsPriceById;
    }
    
    public class MapEngageLootData
    {
        public string id;
        public RougelikeRewardType type;
        public int quantity = 0;
    }

    public struct MapSize
    {
        public int column;
        public int row;
    }
    
    public class MapPos: IEquatable<MapPos>
    {
        public int x, y;
        
        public MapPos() {}

        public MapPos(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public static MapPos FromString(string rawPos)
        {
            if (string.IsNullOrEmpty(rawPos)) return null;
            var posInArr = rawPos.Split(",");
            if (
                int.TryParse(posInArr[0].Trim(), out var parsedX) &&
                int.TryParse(posInArr[1].Trim(), out var parsedY))
            {
                return new MapPos() { x = parsedX, y = parsedY };
            }

            return null;
        }

        public override string ToString()
        {
            return $"{x},{y}";
        }
        
        public static MapPos Empty => new(0,0);


        public static bool operator == (MapPos a, MapPos b) =>
            ReferenceEquals(a, b) || (a is not null && a.Equals(b));

        public static bool operator !=(MapPos a, MapPos b) => !(a == b);

        public bool Equals(MapPos other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return x == other.x && y == other.y;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            return obj.GetType() == this.GetType() && Equals((MapPos)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(x, y);
        }
    }

    public enum RougelikeRewardType
    {
        Resources,
        Potions, 
        Relics
    }

    [Serializable]
    public class IngameStatusFxInitData
    {
        public UnitStatusFXs statusFx;
        public int value;
        public int turn = 1;
        public bool applyOnAlly = true;
        [JsonProperty("affected_by")] public string affectedByItemId;
    }

    public class ApplyingData
    {
        [JsonProperty("turn_left")] public int turnLeft = -1;
        [JsonProperty("multiplier")] public int multiplier = 1;
        public bool confirmed = true;
        public ConfirmType confirmType;
    }

    public class StackingData
    {
        [JsonProperty("auto_increasable")] public bool autoIncreasable;
        public int count = 0;
    }
    
    public class PlayerData
    {
        [JsonProperty("turn_passed")] public int turnPassed;
        [JsonProperty("started_at")] public DateTime startedAt = DateTime.Now;
        [JsonProperty("ended_at", NullValueHandling=NullValueHandling.Ignore)] public DateTime? endedAt;
        [JsonProperty("passed_node_id",DefaultValueHandling = DefaultValueHandling.Ignore)] public List<string> passedNodeIds = new();
        [JsonIgnore]public MapPos currentMapPos;
        [JsonProperty("current_minimap_pos")] public string serializedCurrentMapPos;
        [JsonProperty("hp_percentage_by_unit_ids",DefaultValueHandling = DefaultValueHandling.Ignore)] public Dictionary<string, float> unitHps = new();
        public int obol = 0;
        [JsonIgnore] public int lightFuel = 999;
        [JsonProperty("unit_specs", DefaultValueHandling = DefaultValueHandling.Ignore)]
        public List<UnitLiveStat> unitSpecs = new();
        // [JsonProperty("units")] public List<UnitInitData> unitsInitData = new List<UnitInitData>();
        [JsonIgnore] public readonly List<string> selectedUnitIds = new();
        [JsonProperty("runes",DefaultValueHandling = DefaultValueHandling.Ignore)] public List<RuneData> runes = new();
        [JsonProperty("init_rune_ids",DefaultValueHandling = DefaultValueHandling.Ignore)] public List<string> initRuneIds = new();
        [JsonProperty("owned_potions",DefaultValueHandling = DefaultValueHandling.Ignore)] public readonly List<string> ownedPotions = new();
        [JsonProperty("max_potion_slot_count")] public int maxPotionSlotCount = GameConfig.Roguelike.MAX_POTION;
        [JsonProperty("applying_relics",DefaultValueHandling = DefaultValueHandling.Ignore)] public readonly Dictionary<string, ApplyingData> applyingRelics = new();
        [JsonProperty("applying_traps", DefaultValueHandling = DefaultValueHandling.Ignore)] public readonly List<string> applyingTraps = new(); // Debuffs
        [JsonProperty("applying_potions",DefaultValueHandling = DefaultValueHandling.Ignore)] public readonly Dictionary<string, ApplyingData> applyingPotions = new();
        [JsonProperty("applying_ingame_fx", DefaultValueHandling=DefaultValueHandling.Ignore)] public readonly Dictionary<UnitStatusFXs, IngameStatusFxInitData> queueingIngameFxs = new();
        [JsonProperty("stack_counters", DefaultValueHandling = DefaultValueHandling.Ignore)] public readonly Dictionary<string, StackingData> stackCounters = new();
        [JsonProperty("rune_removed_count", DefaultValueHandling = DefaultValueHandling.Ignore)] public int runeRemovedCount;
        [JsonProperty("bonfire_revive_count", DefaultValueHandling = DefaultValueHandling.Ignore)] public int bonfireReviveCount;
        [JsonProperty("leaderboard_data")] public PlayerLeaderboardData leaderboardData = new();
        [JsonIgnore] public Dictionary<MapPos, PlayerMapData> savedMapData { get; private set; }
        [JsonProperty("hashed_map_data")] public string hashedMapData = null;
        public string version = null;
        

        public void Serialize(WorldMapData map)
        {
            Logger.Info("Serialize", JsonConvert.SerializeObject(map));
            var savableMap = new Dictionary<string, PlayerMapData>();
            foreach (var (pos, data) in map.maps)
            {
                var playerData = data.ToPlayerMapData();
                var dataInString = JsonConvert.SerializeObject(playerData);
                if (dataInString == "{}") continue;
                savableMap.Add(pos.ToString(), playerData);
            }
            serializedCurrentMapPos = currentMapPos.ToString();
            var compressor = new TextCompressor();
            hashedMapData = compressor.Compress(JsonConvert.SerializeObject(savableMap));
        }

        public void Deserialize()
        {
            var compressor = new TextCompressor();
            var decompressedMapData = compressor.Decompress(hashedMapData);
            Logger.Info("Deserialized", JsonConvert.SerializeObject(decompressedMapData));
            var serializedSavedMapData =
                JsonConvert.DeserializeObject<Dictionary<string, PlayerMapData>>(decompressedMapData);

            var savableMap = new Dictionary<MapPos, PlayerMapData>();
            foreach (var (rawPos, data) in serializedSavedMapData)
            {
                savableMap.Add(MapPos.FromString(rawPos), data);
            }

            currentMapPos = MapPos.FromString(serializedCurrentMapPos);
            savedMapData = savableMap;
        }
    }

    public class PlayerLeaderboardData
    {
        [JsonProperty("unit_ids")] public readonly List<string> unitIds = new();
        public int score = 0;

        [JsonProperty("total_floor_reached")] public int totalFloorReached = 1;
        [JsonProperty("total_floor_passed")] public int totalFloorPassed;
        [JsonProperty("total_path_enlightened")] public int totalPathEnlightened;
        [JsonProperty("total_battle_won")] public int totalBattleWon;
        [JsonProperty("total_boss_defeated")] public int totalBossDefeated;
        [JsonProperty("total_enemies_defeated")] public int totalEnemiesDefeated;
        [JsonProperty("total_rune_owned")] public int totalRuneOwned;
        [JsonProperty("total_relic_owned")] public int totalRelicOwned;
        [JsonProperty("total_potion_owned")] public int totalPotionOwned;
        [JsonProperty("total_times_100hp_damaged")] public int totalTimesMake100hpDamage;
        [JsonProperty("total_obol_earned")] public int totalObolEarned;
        [JsonProperty("total_obol_spent")] public int totalObolSpent;
        [JsonProperty("total_times_win_boss_without_losing_unit")] public int totalTimesWinBossWithoutLosingAnyUnit;
        
    }

    [Serializable]
    public class ScoreCriteria
    {
        public string id;
        public string name = "???";
        public string description = "???";
        public int score;

        [JsonProperty("description_es")] public string descriptionEs = "???";
        [JsonProperty("description_fr")] public string descriptionFr = "???";
        [JsonProperty("description_ru")] public string descriptionRu = "???";
        [JsonProperty("description_vi")] public string descriptionVi = "???";
        [JsonProperty("description_zh")] public string descriptionZh = "???";
        [JsonProperty("name_es")] public string nameEs = "???";
        [JsonProperty("name_fr")] public string nameFr = "???";
        [JsonProperty("name_ru")] public string nameRu = "???";
        [JsonProperty("name_vi")] public string nameVi = "???";
        [JsonProperty("name_zh")] public string nameZh = "???";
        
        public Dictionary<string, DisplayData> LocaleData = new();

        public DisplayData LocaleDisplayData
        {
            get
            {
                if ((GameSettingsController.Instance?.gameSettings.langCode ?? null) == null
                    || !LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
                {
                    LocaleData.ForceAdd("en",new DisplayData{name = name, desc = description});
                    return LocaleData["en"];
                }
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
        }
    }
}