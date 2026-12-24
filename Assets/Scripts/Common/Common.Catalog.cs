using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BaseTutorial;
using Game;
using Game.Rougelike.Entities;
using Game.WaveDefense.Entities;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;
using RegexMatch = System.Text.RegularExpressions.Match;

public partial class Common
{
    #region O(1) Catalog Lookup Caches

    private static readonly HashSet<string> _loggedMissingResourceIds = new HashSet<string>();

    private static List<NewBuildingConfig> _buildingConfigCacheSource;
    private static int _buildingConfigCacheCount = -1;
    private static NewBuildingConfig _buildingConfigCacheFirst;
    private static NewBuildingConfig _buildingConfigCacheLast;
    private static Dictionary<string, NewBuildingConfig> _buildingConfigById;

    private static RuneEffect[] _runeEffectCacheSource;
    private static int _runeEffectCacheLength = -1;
    private static RuneEffect _runeEffectCacheFirst;
    private static RuneEffect _runeEffectCacheLast;
    private static Dictionary<string, RuneEffect> _runeEffectById;

    private static UnitStatus[] _unitStatusCacheSource;
    private static int _unitStatusCacheLength = -1;
    private static UnitStatus _unitStatusCacheFirst;
    private static UnitStatus _unitStatusCacheLast;
    private static Dictionary<string, UnitStatus> _unitStatusById;

    private static UnitInfo[] _unitEnemyTroopCacheSource;
    private static int _unitEnemyTroopCacheLength = -1;
    private static UnitInfo _unitEnemyTroopCacheFirst;
    private static UnitInfo _unitEnemyTroopCacheLast;
    private static Dictionary<string, UnitInfo> _unitEnemyTroopById;

    private static QuestDataEntity[] _dailyQuestCacheSource;
    private static int _dailyQuestCacheLength = -1;
    private static QuestDataEntity _dailyQuestCacheFirst;
    private static QuestDataEntity _dailyQuestCacheLast;
    private static Dictionary<string, QuestDataEntity> _dailyQuestById;

    private static QuestDataEntity[] _weeklyQuestCacheSource;
    private static int _weeklyQuestCacheLength = -1;
    private static QuestDataEntity _weeklyQuestCacheFirst;
    private static QuestDataEntity _weeklyQuestCacheLast;
    private static Dictionary<string, QuestDataEntity> _weeklyQuestById;

    private static ChallengeQuestEntity[] _challengeQuestCacheSource;
    private static int _challengeQuestCacheLength = -1;
    private static ChallengeQuestEntity _challengeQuestCacheFirst;
    private static ChallengeQuestEntity _challengeQuestCacheLast;
    private static Dictionary<string, ChallengeQuestEntity> _challengeQuestById;

    private static AchievementQuestEntity[] _achievementQuestCacheSource;
    private static int _achievementQuestCacheLength = -1;
    private static AchievementQuestEntity _achievementQuestCacheFirst;
    private static AchievementQuestEntity _achievementQuestCacheLast;
    private static Dictionary<string, AchievementQuestEntity> _achievementQuestById;

    private static QuestDataEntity[] _bpDailyQuestCacheSource;
    private static int _bpDailyQuestCacheLength = -1;
    private static QuestDataEntity _bpDailyQuestCacheFirst;
    private static QuestDataEntity _bpDailyQuestCacheLast;
    private static Dictionary<string, QuestDataEntity> _bpDailyQuestById;

    private static QuestDataEntity[] _bpWeeklyQuestCacheSource;
    private static int _bpWeeklyQuestCacheLength = -1;
    private static QuestDataEntity _bpWeeklyQuestCacheFirst;
    private static QuestDataEntity _bpWeeklyQuestCacheLast;
    private static Dictionary<string, QuestDataEntity> _bpWeeklyQuestById;

    private static List<RpcResource> _serverBlueprintCacheSource;
    private static int _serverBlueprintCacheCount = -1;
    private static RpcResource _serverBlueprintCacheFirst;
    private static RpcResource _serverBlueprintCacheLast;
    private static Dictionary<string, RpcResource> _serverBlueprintByNormalizedId;
    private static Dictionary<string, string> _blueprintNameById;
    private static string _blueprintNameCacheLang;

    private static List<RpcResource> _serverResourcesCacheSource;
    private static int _serverResourcesCacheCount = -1;
    private static RpcResource _serverResourcesCacheFirst;
    private static RpcResource _serverResourcesCacheLast;
    private static Dictionary<string, RpcResource> _serverResourceById;
    private static Dictionary<string, string> _resourceNameById;
    private static string _resourceNameCacheLang;

    private static List<RpcResource> _serverBuildingsCacheSource;
    private static int _serverBuildingsCacheCount = -1;
    private static RpcResource _serverBuildingsCacheFirst;
    private static RpcResource _serverBuildingsCacheLast;
    private static Dictionary<string, RpcResource> _serverBuildingById;
    private static Dictionary<string, string> _buildingNameById;
    private static string _buildingNameCacheLang;
    private static Dictionary<string, string> _buildingDescById;
    private static string _buildingDescCacheLang;

    private static bool IsListCacheValid<T>(
        List<T> source,
        List<T> cachedSource,
        int cachedCount,
        T cachedFirst,
        T cachedLast) where T : class
    {
        if (source == null || !ReferenceEquals(source, cachedSource) || source.Count != cachedCount)
            return false;
        if (cachedCount == 0)
            return true;
        return ReferenceEquals(source[0], cachedFirst) && ReferenceEquals(source[cachedCount - 1], cachedLast);
    }

    private static bool IsArrayCacheValid<T>(
        T[] source,
        T[] cachedSource,
        int cachedLength,
        T cachedFirst,
        T cachedLast) where T : class
    {
        if (source == null || !ReferenceEquals(source, cachedSource) || source.Length != cachedLength)
            return false;
        if (cachedLength == 0)
            return true;
        return ReferenceEquals(source[0], cachedFirst) && ReferenceEquals(source[cachedLength - 1], cachedLast);
    }

    private static void LogMissingResourceOnce(string cacheKey, string message)
    {
        if (_loggedMissingResourceIds.Add(cacheKey))
        {
            Debug.Log(message);
        }
    }

    private static Dictionary<string, TValue> BuildFirstWinsDict<TValue>(
        IList<TValue> source,
        Func<TValue, string> keySelector) where TValue : class
    {
        var dict = new Dictionary<string, TValue>(source.Count);
        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            if (item == null) continue;
            var key = keySelector(item);
            if (key == null || dict.ContainsKey(key)) continue;
            dict[key] = item;
        }
        return dict;
    }

    private static Dictionary<string, NewBuildingConfig> EnsureBuildingConfigCache()
    {
        var source = buildingConfigData?.data;
        if (source == null) return null;
        if (!IsListCacheValid(source, _buildingConfigCacheSource, _buildingConfigCacheCount, _buildingConfigCacheFirst, _buildingConfigCacheLast) || _buildingConfigById == null)
        {
            _buildingConfigById = BuildFirstWinsDict(source, cfg => cfg.id);
            _buildingConfigCacheSource = source;
            _buildingConfigCacheCount = source.Count;
            _buildingConfigCacheFirst = source.Count > 0 ? source[0] : null;
            _buildingConfigCacheLast = source.Count > 0 ? source[source.Count - 1] : null;
        }
        return _buildingConfigById;
    }

    private static Dictionary<string, RuneEffect> EnsureRuneEffectCache()
    {
        var source = RuneEffectDescription?.terrainEffects;
        if (source == null) return null;
        if (!IsArrayCacheValid(source, _runeEffectCacheSource, _runeEffectCacheLength, _runeEffectCacheFirst, _runeEffectCacheLast) || _runeEffectById == null)
        {
            _runeEffectById = BuildFirstWinsDict(source, item => item.id);
            _runeEffectCacheSource = source;
            _runeEffectCacheLength = source.Length;
            _runeEffectCacheFirst = source.Length > 0 ? source[0] : null;
            _runeEffectCacheLast = source.Length > 0 ? source[source.Length - 1] : null;
        }
        return _runeEffectById;
    }

    internal static UnitStatus GetUnitStatusById(string statusId)
    {
        if (statusId == null) return null;
        var source = unitInfoData?.status;
        if (source == null) return null;
        if (!IsArrayCacheValid(source, _unitStatusCacheSource, _unitStatusCacheLength, _unitStatusCacheFirst, _unitStatusCacheLast) || _unitStatusById == null)
        {
            _unitStatusById = BuildFirstWinsDict(source, item => item.id);
            _unitStatusCacheSource = source;
            _unitStatusCacheLength = source.Length;
            _unitStatusCacheFirst = source.Length > 0 ? source[0] : null;
            _unitStatusCacheLast = source.Length > 0 ? source[source.Length - 1] : null;
        }
        return _unitStatusById.TryGetValue(statusId, out var status) ? status : null;
    }

    internal static UnitInfo GetUnitEnemyTroopById(string unitId)
    {
        if (unitId == null) return null;
        var source = unitInfoData?.unitEnemyTroop;
        if (source == null) return null;
        if (!IsArrayCacheValid(source, _unitEnemyTroopCacheSource, _unitEnemyTroopCacheLength, _unitEnemyTroopCacheFirst, _unitEnemyTroopCacheLast) || _unitEnemyTroopById == null)
        {
            _unitEnemyTroopById = BuildFirstWinsDict(source, item => item.id);
            _unitEnemyTroopCacheSource = source;
            _unitEnemyTroopCacheLength = source.Length;
            _unitEnemyTroopCacheFirst = source.Length > 0 ? source[0] : null;
            _unitEnemyTroopCacheLast = source.Length > 0 ? source[source.Length - 1] : null;
        }
        return _unitEnemyTroopById.TryGetValue(unitId, out var unit) ? unit : null;
    }

    private static TQuest LookupQuestCached<TQuest>(
        TQuest[] source,
        ref TQuest[] cachedSource,
        ref int cachedLength,
        ref TQuest cachedFirst,
        ref TQuest cachedLast,
        ref Dictionary<string, TQuest> cache,
        string questId) where TQuest : QuestDataEntity
    {
        if (questId == null || source == null) return null;
        if (!IsArrayCacheValid(source, cachedSource, cachedLength, cachedFirst, cachedLast) || cache == null)
        {
            cache = BuildFirstWinsDict(source, q => q.id);
            cachedSource = source;
            cachedLength = source.Length;
            cachedFirst = source.Length > 0 ? source[0] : null;
            cachedLast = source.Length > 0 ? source[source.Length - 1] : null;
        }
        return cache.TryGetValue(questId, out var quest) ? quest : null;
    }

    private static Dictionary<string, RpcResource> EnsureServerBlueprintCache()
    {
        var source = Common.gameConfig.ServerBlueprint;
        if (source == null) return null;
        if (!IsListCacheValid(source, _serverBlueprintCacheSource, _serverBlueprintCacheCount, _serverBlueprintCacheFirst, _serverBlueprintCacheLast) || _serverBlueprintByNormalizedId == null)
        {
            _serverBlueprintByNormalizedId = BuildFirstWinsDict(source, rs => rs.Id?.Replace("|", ""));
            _serverBlueprintCacheSource = source;
            _serverBlueprintCacheCount = source.Count;
            _serverBlueprintCacheFirst = source.Count > 0 ? source[0] : null;
            _serverBlueprintCacheLast = source.Count > 0 ? source[source.Count - 1] : null;
            _blueprintNameById = null;
            _blueprintNameCacheLang = null;
        }
        return _serverBlueprintByNormalizedId;
    }

    private static Dictionary<string, RpcResource> EnsureServerResourceCache()
    {
        var source = Common.gameConfig.ServerResources;
        if (source == null) return null;
        if (!IsListCacheValid(source, _serverResourcesCacheSource, _serverResourcesCacheCount, _serverResourcesCacheFirst, _serverResourcesCacheLast) || _serverResourceById == null)
        {
            _serverResourceById = BuildFirstWinsDict(source, rs => rs.Id);
            _serverResourcesCacheSource = source;
            _serverResourcesCacheCount = source.Count;
            _serverResourcesCacheFirst = source.Count > 0 ? source[0] : null;
            _serverResourcesCacheLast = source.Count > 0 ? source[source.Count - 1] : null;
            _resourceNameById = null;
            _resourceNameCacheLang = null;
        }
        return _serverResourceById;
    }

    private static Dictionary<string, RpcResource> EnsureServerBuildingCache()
    {
        var source = Common.gameConfig.ServerBuildings;
        if (source == null) return null;
        if (!IsListCacheValid(source, _serverBuildingsCacheSource, _serverBuildingsCacheCount, _serverBuildingsCacheFirst, _serverBuildingsCacheLast) || _serverBuildingById == null)
        {
            _serverBuildingById = BuildFirstWinsDict(source, rs => rs.Id);
            _serverBuildingsCacheSource = source;
            _serverBuildingsCacheCount = source.Count;
            _serverBuildingsCacheFirst = source.Count > 0 ? source[0] : null;
            _serverBuildingsCacheLast = source.Count > 0 ? source[source.Count - 1] : null;
            _buildingNameById = null;
            _buildingNameCacheLang = null;
            _buildingDescById = null;
            _buildingDescCacheLang = null;
        }
        return _serverBuildingById;
    }

    private static string ResolveLocalizedResourceName(RpcResource resource, string langCode)
    {
        if (langCode == "en")
        {
            return resource.Name;
        }
        if (string.IsNullOrEmpty(resource.Properties)) return resource.Name;
        var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);

        var itemNameByLang = langCode switch
        {
            "vi" => propertiesItem?.name_vi,
            "fr" => propertiesItem?.name_fr,
            "es" => propertiesItem?.name_es,
            "ru" => propertiesItem?.name_ru,
            "zh" => propertiesItem?.name_zh,
            _ => resource.Name
        };
        return itemNameByLang ?? resource.Name;
    }

    #endregion

    private static CellInfoData _cellInfoData;

    public static CellInfoData cellInfoData
    {
        get
        {
            if (_cellInfoData != null) return _cellInfoData;

            _cellInfoData = LoadAdvJson<CellInfoData>("Jsons/Cells", isLoadExternalResource, true);

            return _cellInfoData;
        }
    }



    private static UnitInfoData _unitInfoData;

    public static UnitInfoData unitInfoData
    {
        get
        {
            if (_unitInfoData != null) return _unitInfoData;


            _unitInfoData =
                LoadAdvJson<UnitInfoData>($"Jsons/Units", isLoadExternalResource, true);

            var unitEnemyTroop = new List<UnitInfo>();
            unitEnemyTroop.AddRange(_unitInfoData.unit);
            unitEnemyTroop.AddRange(_unitInfoData.enemy);
            unitEnemyTroop.AddRange(_unitInfoData.troop);
            _unitInfoData.unitEnemyTroop = unitEnemyTroop.ToArray();

            return _unitInfoData;
        }
    }

    private static CampaignData _campaignData;

    public static CampaignData campaignData
    {
        get
        {
            if (_campaignData != null) return _campaignData;

            _campaignData = LoadAdvJson<CampaignData>($"Jsons/Campaigns",
                isLoadExternalResource, true);
            return _campaignData;
        }
    }

    private static RougelikeJsonData _rougelikeItemsData;

    public static RougelikeJsonData RougelikeItemsData
    {
        get
        {
            if (_rougelikeItemsData != null) return _rougelikeItemsData;
            _rougelikeItemsData = LoadAdvJson<RougelikeJsonData>($"Jsons/RougelikeModeItems",
                isLoadExternalResource, true);
            return _rougelikeItemsData;
        }
    }

    private static List<WaveDefenseEnemyGenerateData> _waveDefendEnemyGenerateDatas = null;

    public static List<WaveDefenseEnemyGenerateData> WaveDefenseEnemyGenerateDatas
    {
        get
        {
            if (_waveDefendEnemyGenerateDatas != null) return _waveDefendEnemyGenerateDatas;

            // Read data from json
            var data = LoadAdvJson<WaveDefenseJsonData>($"Jsons/WaveDefense", isLoadExternalResource, true);
            _waveDefendEnemyGenerateDatas = data.enemiesByWaves;
            return _waveDefendEnemyGenerateDatas;
        }
    }

    private static BuildingInfoData _buildingInfoData;

    public static BuildingInfoData buildingInfoData
    {
        get
        {
            if (_buildingInfoData != null) return _buildingInfoData;

            _buildingInfoData = LoadAdvJson<BuildingInfoData>($"Jsons/Buildings",
                isLoadExternalResource, false);

            return _buildingInfoData;
        }
    }

    private static BaseTutorialMissionContentData _baseTutorialMissionContentData;

    public static BaseTutorialMissionContentData BaseTutorialMissionContentData
    {
        get
        {
            if (_baseTutorialMissionContentData != null) return _baseTutorialMissionContentData;

            _baseTutorialMissionContentData = LoadAdvJson<BaseTutorialMissionContentData>($"Jsons/BaseTutorial",
                isLoadExternalResource, true);

            return _baseTutorialMissionContentData;
        }
    }


    private static NewBuildingConfigData _buildingConfigData;

    public static NewBuildingConfigData buildingConfigData
    {
        get
        {
            if (_buildingConfigData != null) return _buildingConfigData;

            _buildingConfigData =
                LoadAdvJson<NewBuildingConfigData>($"Jsons/BuildingConfig",
                    isLoadExternalResource, true);

            return _buildingConfigData;
        }

    }

    public static NewBuildingConfig GetBuildingConfig(string id, int level = -1)
    {
        var buildingId = level != -1 ? $"{id}_{level}" : id;
        if (buildingId == null) return null;
        var cache = EnsureBuildingConfigCache();
        if (cache == null) return null;

        return cache.TryGetValue(buildingId, out var buildingConfig) ? buildingConfig : null;
    }

    public static int GetBuildingConfigTotalSpineURI(NewBuildingConfig buildingConfig)
    {
        if (buildingConfig == null) return 0;

        List<string> spinesURI = new List<string>();

        if (buildingConfig.skeletonAssetUri != null)
        {
            spinesURI.Add(buildingConfig.skeletonAssetUri);
        }
        if (buildingConfig.additional != null)
        {
            buildingConfig.additional.ForEach(config =>
            {
                spinesURI.Add(config.skeletonAssetUri);
            });
        }

        return spinesURI.Count;
    }

    private static MainBaseBuildingData _mainBaseBuilding;

    public static MainBaseBuildingData mainBaseBuilding
    {
        get
        {
            if (_mainBaseBuilding != null) return _mainBaseBuilding;

            _mainBaseBuilding = LoadAdvJson<MainBaseBuildingData>($"Jsons/MainBaseBuilding",
                isLoadExternalResource, true);
            return _mainBaseBuilding;
        }
    }

    private static MarketplaceInfoData _marketplaceInfoData;

    public static MarketplaceInfoData marketplaceInfoData
    {
        get
        {
            if (_marketplaceInfoData != null) return _marketplaceInfoData;

            _marketplaceInfoData = LoadAdvJson<MarketplaceInfoData>($"Jsons/Marketplaces",
                isLoadExternalResource, false);

            return _marketplaceInfoData;
        }
    }

    private static RuneShardData _runeInfoData;

    public static RuneShardData RuneInfoData
    {
        get
        {
            if (_runeInfoData != null) return _runeInfoData;

            _runeInfoData = LoadAdvJson<RuneShardData>($"Jsons/Cards",
                isLoadExternalResource, true);

            return _runeInfoData;
        }
    }

    // HoaiNam: add Rune desc json
    private static RuneEffectDescription _runeEffectDescription;

    public static RuneEffectDescription RuneEffectDescription
    {
        get
        {
            if (_runeEffectDescription != null) return _runeEffectDescription;

            _runeEffectDescription = LoadAdvJson<RuneEffectDescription>($"Jsons/RuneEffectDescriptions",
                isLoadExternalResource, true);

            return _runeEffectDescription;
        }
    }

    public static string GetRuneEffectDesc(string runeId)
    {
        var terrainEffectDesc = "";
        if (Common.TerrainEffectsNoteByCardID.TryGetValue(runeId, out var effects))
        {
            foreach (var effectId in effects)
            {
                var runeEffectCache = EnsureRuneEffectCache();
                RuneEffect terrainBuff = null;
                if (effectId != null && runeEffectCache != null) runeEffectCache.TryGetValue(effectId, out terrainBuff);
                terrainEffectDesc += (terrainEffectDesc.Length > 0) ? "\n\n" : "";
                terrainEffectDesc += terrainBuff.LocaleDisplayData.desc;
            }
        }
        return terrainEffectDesc;
    }
    
    
    private static EnemyDescriptions _enemyDescriptions;

    public static EnemyDescriptions EnemyDescriptions
    {
        get
        {

            if (_enemyDescriptions != null)
            {
                return _enemyDescriptions;
            }
            
            _enemyDescriptions = LoadAdvJson<EnemyDescriptions>($"Jsons/Enemy",
                isLoadExternalResource, true);
            return _enemyDescriptions;
        }
    }

    private static List<GearUpgradeInfo> _gearUpgrades;

    public static List<GearUpgradeInfo> GearUpgrades
    {
        get
        {
            if (_gearUpgrades != null) return _gearUpgrades;
            var jsonFile = Resources.Load("Jsons/GearUpgrade") as TextAsset;
            _gearUpgrades = JsonConvert.DeserializeObject<List<GearUpgradeInfo>>(jsonFile.text);
            return _gearUpgrades;
        }
    }

    private static GameBattleMapData _gameBattleMapData;

    public static GameBattleMapData gameBattleMapData
    {
        get
        {
            if (_gameBattleMapData != null) return _gameBattleMapData;

            _gameBattleMapData = LoadAdvJson<GameBattleMapData>($"Jsons/GameBattleMaps",
                Application.isEditor ? true : isLoadExternalResource, true);

            return _gameBattleMapData;
        }
    }

    private static BuffDebuffWaveEntity _buffDebuffWaveDefense;

    public static BuffDebuffWaveEntity BuffDebuffWaveDefense
    {
        get
        {
            if (_buffDebuffWaveDefense != null) return _buffDebuffWaveDefense;
            _buffDebuffWaveDefense = LoadAdvJson<BuffDebuffWaveEntity>($"Jsons/WaveDefenseBuffDebuff",
                isLoadExternalResource, true);
            return _buffDebuffWaveDefense;
        }
    }
    
    private static QuestData _questData;
    public static QuestData QuestData
    {
        get
        {
            if (_questData != null) return _questData;
            _questData = LoadAdvJson<QuestData>($"Jsons/Quest_daily",
                isLoadExternalResource, true);
            return _questData;
        }
    }
    
    private static QuestData _weeklyQuestData;
    public static QuestData WeeklyQuestData
    {
        get
        {
            if (_weeklyQuestData != null) return _weeklyQuestData;
            _weeklyQuestData = LoadAdvJson<QuestData>($"Jsons/Quest_weekly",
                isLoadExternalResource, true);
            return _weeklyQuestData;
        }
    }
    
    private static ChallengeQuestData _challengeQuestData;
    public static ChallengeQuestData ChallengeQuestData
    {
        get
        {
            if (_challengeQuestData != null) return _challengeQuestData;
            _challengeQuestData = LoadAdvJson<ChallengeQuestData>($"Jsons/Quest_challenges",
                isLoadExternalResource, true);
            return _challengeQuestData;
        }
    }
    
    private static AchievementQuestData _achievementQuestData;
    public static AchievementQuestData AchievementQuestData
    {
        get
        {
            if (_achievementQuestData != null) return _achievementQuestData;
            _achievementQuestData = LoadAdvJson<AchievementQuestData>($"Jsons/Quest_achievements",
                isLoadExternalResource, true);
            return _achievementQuestData;
        }
    }
    
    private static QuestData _battlePassDailyQuestData;
    public static QuestData BattlePassDailyQuestData
    {
        get
        {
            if (_battlePassDailyQuestData != null) return _battlePassDailyQuestData;
            _battlePassDailyQuestData = LoadAdvJson<QuestData>($"Jsons/Quest_battlepass_daily",
                isLoadExternalResource, true);
            return _battlePassDailyQuestData;
        }
    }
    
    private static QuestData _battlePassWeeklyQuestData;
    public static QuestData BattlePassWeeklyQuestData
    {
        get
        {
            if (_battlePassWeeklyQuestData != null) return _battlePassWeeklyQuestData;
            _battlePassWeeklyQuestData = LoadAdvJson<QuestData>($"Jsons/Quest_battlepass_weekly",
                isLoadExternalResource, true);
            return _battlePassWeeklyQuestData;
        }
    }
    public static KeyValuePair<string, string> GetQuestNameAndDescByLanguage(string questId, string category)
    {
        QuestDataEntity questDisplayData;
        switch (category)
        {
            case "daily":
                questDisplayData = LookupQuestCached(
                    QuestData?.questEntities,
                    ref _dailyQuestCacheSource, ref _dailyQuestCacheLength,
                    ref _dailyQuestCacheFirst, ref _dailyQuestCacheLast,
                    ref _dailyQuestById, questId);
                break;
            case "weekly":
                questDisplayData = LookupQuestCached(
                    WeeklyQuestData?.questEntities,
                    ref _weeklyQuestCacheSource, ref _weeklyQuestCacheLength,
                    ref _weeklyQuestCacheFirst, ref _weeklyQuestCacheLast,
                    ref _weeklyQuestById, questId);
                break;
            case "challenges":
                questDisplayData = LookupQuestCached(
                    ChallengeQuestData?.chalengeQuestEntities,
                    ref _challengeQuestCacheSource, ref _challengeQuestCacheLength,
                    ref _challengeQuestCacheFirst, ref _challengeQuestCacheLast,
                    ref _challengeQuestById, questId);
                break;
            case "achievements":
                questDisplayData = LookupQuestCached(
                    AchievementQuestData?.achievementQuestEntities,
                    ref _achievementQuestCacheSource, ref _achievementQuestCacheLength,
                    ref _achievementQuestCacheFirst, ref _achievementQuestCacheLast,
                    ref _achievementQuestById, questId);
                break;
            case "battlepass_daily":
                questDisplayData = LookupQuestCached(
                    BattlePassDailyQuestData?.questEntities,
                    ref _bpDailyQuestCacheSource, ref _bpDailyQuestCacheLength,
                    ref _bpDailyQuestCacheFirst, ref _bpDailyQuestCacheLast,
                    ref _bpDailyQuestById, questId);
                break;
            case "battlepass_weekly":
                questDisplayData = LookupQuestCached(
                    BattlePassWeeklyQuestData?.questEntities,
                    ref _bpWeeklyQuestCacheSource, ref _bpWeeklyQuestCacheLength,
                    ref _bpWeeklyQuestCacheFirst, ref _bpWeeklyQuestCacheLast,
                    ref _bpWeeklyQuestById, questId);
                break;
            default:
                return KeyValuePair.Create("","");
        }

        if (questDisplayData is null) return KeyValuePair.Create("","");
        var res = GameSettingsController.Instance.gameSettings.langCode switch
        {
            "en" => KeyValuePair.Create(questDisplayData.name, questDisplayData.description),
            "es" => KeyValuePair.Create(questDisplayData.name_es, questDisplayData.description_es),
            "fr" => KeyValuePair.Create(questDisplayData.name_fr, questDisplayData.description_fr),
            "ru" => KeyValuePair.Create(questDisplayData.name_ru, questDisplayData.description_ru),
            "vi" => KeyValuePair.Create(questDisplayData.name_vi, questDisplayData.description_vi),
            "zh" => KeyValuePair.Create(questDisplayData.name_zh, questDisplayData.description_zh),
            _ => KeyValuePair.Create("","")
        };
        // pre processing for battlepass
        {
            var valueVar = questDisplayData.var;
            var value = res.Value.ToFormattedItemDescription(new Dictionary<string, string>
            {
                { "var", valueVar }
            }, GameSettingsController.Instance.gameSettings.langCode);
            res = KeyValuePair.Create(res.Key, value);
        }
        return res;
    }

    public static KeyValuePair<string, string> GetQuestNameAndDescByLanguage(RpcAchievement quest)
    {
        return GetQuestNameAndDescByLanguage(quest.Id, quest.Category);
    }



    public static bool IsMainHall(string resourceId)
    {
        return resourceId == "BD-14";
    }

    public static int GetTotalResourceProductivity(string resourceId)
    {
        var buildings = Common.gameConfig.GameStorage.BuildingsOnMap;

        var buildingGroup = buildings.Values.Where(building =>
        {
            return building.Resources.ContainsKey(resourceId);
        });

        var totalProductivity = 0;
        // Logger.Info("Resource rate ", JsonConvert.SerializeObject(buildingGroup));

        foreach (var building in buildingGroup)
        {
            var resourceTask = Common.GetValueOrDefault(building.Resources, resourceId);

            var unitPerHour = Math.Max(resourceTask.SubStat, resourceTask.Stat);

            totalProductivity += unitPerHour;
        }

        return totalProductivity;
    }

    public static bool ProductionTaskValid(RpcResource buildingData)
    {
        if (buildingData?.Resources == null || !buildingData.Resources.Any()) return false;
        // print($"ProductionTaskValid {buildingData.Id} {buildingData.Name} {buildingData.ResourceId}");

        foreach (var resourceTask in buildingData.Resources.Values)
        {
            if (resourceTask.Quantity - resourceTask.QuantityUsed != 0)
            {
                return true;
            }

            if (resourceTask.Quantity - resourceTask.QuantityUsed > 0) continue;

            var end = resourceTask.EndTime;
            var endTime = DateTime.Parse(end);

            var currentTime = endTime.Subtract(Common.gameConfig.ServerTime).TotalSeconds;

            if (currentTime > 0) return true;
        }


        return false;
    }

    public static string GetResourceBlueprintName(string resourceId)
    {
        var blueprints = EnsureServerBlueprintCache();
        RpcResource resource = null;
        if (resourceId != null && blueprints != null)
        {
            blueprints.TryGetValue(resourceId, out resource);
        }

        if (resource == null)
        {
            LogMissingResourceOnce($"blueprint:{resourceId}", $"Resource BLUEPRINT with ID {resourceId} not found.");
            return null;
        }
        var langCode = GameSettingsController.Instance?.gameSettings?.langCode;
        if (_blueprintNameById == null || _blueprintNameCacheLang != langCode)
        {
            _blueprintNameById = new Dictionary<string, string>();
            _blueprintNameCacheLang = langCode;
        }
        if (_blueprintNameById.TryGetValue(resourceId, out var cachedName)) return cachedName;

        var localizedName = ResolveLocalizedResourceName(resource, langCode);
        _blueprintNameById[resourceId] = localizedName;
        return localizedName;
    }

    public static string GetResourceName(string resourceId)
    {
        var resources = EnsureServerResourceCache();
        RpcResource resource = null;
        if (resourceId != null && resources != null)
        {
            resources.TryGetValue(resourceId, out resource);
        }

        if (resource == null)
        {
            LogMissingResourceOnce($"resource:{resourceId}", $"Resource with ID {resourceId} not found.");
            return null;
        }
        var langCode = GameSettingsController.Instance?.gameSettings?.langCode;
        if (_resourceNameById == null || _resourceNameCacheLang != langCode)
        {
            _resourceNameById = new Dictionary<string, string>();
            _resourceNameCacheLang = langCode;
        }
        if (_resourceNameById.TryGetValue(resourceId, out var cachedName)) return cachedName;

        var localizedName = ResolveLocalizedResourceName(resource, langCode);
        _resourceNameById[resourceId] = localizedName;
        return localizedName;
    }

    public static string GetBuildingName(string buildingId)
    {
        var resources = EnsureServerBuildingCache();
        RpcResource resource = null;
        if (buildingId != null && resources != null)
        {
            resources.TryGetValue(buildingId, out resource);
        }

        if (resource == null)
        {
            LogMissingResourceOnce($"building:{buildingId}", $"Resource with ID {buildingId} not found.");
            return null;
        }
        var langCode = GameSettingsController.Instance?.gameSettings?.langCode;
        if (_buildingNameById == null || _buildingNameCacheLang != langCode)
        {
            _buildingNameById = new Dictionary<string, string>();
            _buildingNameCacheLang = langCode;
        }
        if (_buildingNameById.TryGetValue(buildingId, out var cachedName)) return cachedName;

        var localizedName = ResolveLocalizedResourceName(resource, langCode);
        _buildingNameById[buildingId] = localizedName;
        return localizedName;
    }

    public static string GetBuildingDesc(string buildingId)
    {
        var resources = EnsureServerBuildingCache();
        RpcResource resource = null;
        if (buildingId != null && resources != null)
        {
            resources.TryGetValue(buildingId, out resource);
        }

        if (resource == null)
        {
            LogMissingResourceOnce($"building:{buildingId}", $"Resource with ID {buildingId} not found.");
            return null;
        }
        var langCode = GameSettingsController.Instance.gameSettings.langCode;
        if (_buildingDescById == null || _buildingDescCacheLang != langCode)
        {
            _buildingDescById = new Dictionary<string, string>();
            _buildingDescCacheLang = langCode;
        }
        if (_buildingDescById.TryGetValue(buildingId, out var cachedDesc)) return cachedDesc;

        string localizedDesc;
        if (string.IsNullOrEmpty(resource.Properties))
        {
            localizedDesc = resource.Description;
        }
        else
        {
            var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);
            localizedDesc = langCode switch
            {
                "en" => resource.Description,
                "es" => propertiesItem?.description_es,
                "fr" => propertiesItem?.description_fr,
                "ru" => propertiesItem?.description_ru,
                "vi" => propertiesItem?.description_vi,
                "zh" => propertiesItem?.description_zh,
                _ => resource.Description
            };
        }
        _buildingDescById[buildingId] = localizedDesc;
        return localizedDesc;
    }
    public static List<UnitStatus> GetStatusFxsFromText(string text)
    {
        var statusFxRegex1 = @"<status: (.*?)>";
        var statusFxRegex2 = @"<status: (.*?), (.*?)>";
        List<UnitStatus> statusFxs = new List<UnitStatus>() { };

        // Status FX - 1 : <status: 48>
        var statusFxMatches1 = Regex.Matches(text, statusFxRegex1);
        foreach (RegexMatch match in statusFxMatches1)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = GetUnitStatusById(statusId);
            if (status == null) continue;

            statusFxs.Add(status);
        }
        // Status FX -2 : <status: 48, (pB)>
        var statusFxMatches2 = Regex.Matches(text, statusFxRegex2);
        foreach (RegexMatch match in statusFxMatches2)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = GetUnitStatusById(statusId);
            if (status == null) continue;

            statusFxs.Add(status);
        }
        return statusFxs;
    }
}
