using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BaseTutorial;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game;
using Game.Rougelike.Entities;
using Game.WaveDefense.Entities;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;
using UnityEngine.UI;
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;
using Random = System.Random;
using RegexMatch = System.Text.RegularExpressions.Match;

#region GAME ENUMS

public enum ScreenAspectRatio
{
    iPadRatio4_3,
    StandardRatio16_9,
    WideRatio195_9
}


public enum RuneShardAITag
{
    Auto = 0,
    Earth = 1,
    Water = 2,
    Fire = 3,
    Wind = 4,
    Ally = 5,
    Enemy = 6,
    None = 7, // do nothing
    ApplyOnGroup = 8, // sort cell have total around unit descending or apply on unit in group
    ApplyExceptWater = 9, //apply on cell except water element
    ForceApplySafeCell = 10, //if 2 rune not work => apply on cell has no unit around.
    ApplyWindFirst = 11, // for thunderRod
    ApplyEarthFirst = 12, // for wolf totem
    ApplySupportCard = 13, //apply for support cell (ally) or conflict cell(enemy) ex: HC-09 HC-28 
}

public enum TypeLogin
{
    None,
    Email,// login & register account by mail
    Google,
    Facebook,
    Apple,
    Device // acc guest
}
//NOT apply by number, APPLY BY "SCENE NAME" ONLY
public enum GameScenes
{
    SplashScene,
    Login,
    Register,
    RecoverPassword,
    BaseScene,
    CardDesk,
    Game01,
    BattlePass,
    Quest,
    Leaderboard,
    BrokkForgeUI,
    TowerModeMB,
    InventoryUI,
    CivicCentreUI,
    Mobile_CampaignMapScene,
    Mobile_WaveDefenseInitScene,
    Mobile_RoguelikeMapScene,
    Mobile_RoguelikeInitScene,
    Mobile_TowerModeInitScene,
    Mobile_ArenaModeScene,
    ArtworkConstructionUI,
    ProductionBuildingUI,
    HatchingEggUI,
    BettingHouse,
    ProfileScene,
    VideoPlayer,
    SampleScene,
    GameGenerator,
    Tablet_CampaignMapScene,
    Tablet_Game01,
    Tablet_RoguelikeMapScene
}

public static class PrefKeys
{
    public const string AuthToken = "authToken";
    public const string RefreshToken = "refreshToken";
    public const string LanguageCode = "languageCode";

}

public static class UpdateXPKeys
{
    public const string FirstRoguelikeOfDay = "first_roguelike_of_day";
    public const string WinPve = "win_pve";
    public const string FinishPvp = "win_lose_pvp";
    public const string Demo50XP = "mb_dev";
}

public enum LangCodes
{
    English,
    Vietnamese
}

public enum ElementType
{
    None = 0,
    Earth = 1, //Thổ
    Water = 2, //Thuỷ
    Fire = 3, //Hoả
    Wind = 4  //Phong
}

public enum ElementNameType
{
    None = 0,
    Tera = 1,
    Aqua = 2,
    Ignis = 3,
    Aer = 4
}



public enum CellEffectType
{
    None = 0,
    Attack = 1,
    Speed = 2,
    MaxHp = 3,
    HpEarnAtActionPhase = 4, //base on current HP
    BlockAddDefenceAtActionPhase = 5,
    DamageWhileBeingAttacked = 6,
    HpLoseAtActionPhase = 7, //base on Current HP
}



public enum RewardStateType
{
    Disable = -1,
    Default = 0,
    Active = 1,
};

public enum ResourceCategories
{
    Building, BuildingOnMap, Resource, Unit, Blueprint, Card, InitGame, BaseScene, MainHall, GearLevel, Gear, Xp, UserInfo, BattlePassInfo, Quest, Feature, Map_Slot
}

public enum QuestCategories
{
    daily, weekly, challenges, events, achievements, wave_defense, battlepass_daily, battlepass_weekly, battlepass_level, tower_reward, tutorial
}

#endregion

public class Common
{
    public static Random random = new Random();
    public static readonly bool isLoadExternalResource = false;

    private static int _nextCounter = 0;
    public static int NextCounter => _nextCounter++;

    public static GameConfig gameConfig = new GameConfig();

    public static GameScenes lastLoadedGameScene = GameScenes.SplashScene;

    public static Action battleGuideAction = null;

    public static Dictionary<string, string[]> TerrainEffectsNoteByCardID = new()
    {
        { "HC-82", new[] { "yam_troop" } },
        { "HC-83", new[] { "sol_troop" } },
        { "HC-84", new[] { "pan_troop" } },
        { "HC-85", new[] { "shu_troop" } },

        { "HC-77", new[] { "aer_buff", "aer_debuff" } },
        { "HC-22", new[] { "aer_buff", "aer_debuff" } },
        { "HC-18", new[] { "aer_buff", "aer_debuff" } },
        { "HC-04", new[] { "aer_buff", "aer_debuff" } },
        { "HC-03", new[] { "aer_buff", "aer_debuff" } },
        { "HC-78", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-19", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-17", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-06", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-05", new[] { "ignis_buff", "ignis_debuff" } },
        { "HC-75", new[] { "terra_buff", "terra_debuff" } },
        { "HC-20", new[] { "terra_buff", "terra_debuff" } }, 
        { "HC-16", new[] { "terra_buff", "terra_debuff" } },
        { "HC-02", new[] { "terra_buff", "terra_debuff" } },
        { "HC-01", new[] { "terra_buff", "terra_debuff" } },
        { "HC-76", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-21", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-15", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-08", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-07", new[] { "aqua_buff", "aqua_debuff" } },
        { "HC-64", new[] { "flamengo_effect" } },
        { "HC-65", new[] { "airbas_effect" } },
        { "HC-66", new[] { "rocky_effect" } },
        { "HC-67", new[] { "qaterlulu_effect" } },
        { "HC-80", new[] { "undine_effect" } },
        { "HC-13", new[] { "spirit_call_effect" } },
        { "UC-05", new[] { "star_dial_effect" } },
        { "UC-07", new[] { "moon_dial_effect" } },
        { "UC-09", new[] { "sun_dial_effect" } },
    };

    //========================

    #region Load Resource Functions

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
        // Logger.Info("GetBuildingConfig", "buildingId" + buildingId);

        return buildingConfigData.data.FirstOrDefault(buildingConfig => buildingConfig.id == buildingId) ?? null;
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
                var terrainBuff = Common.RuneEffectDescription.terrainEffects.ToList().Find(i => i.id == effectId);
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
    #endregion
    
    
    public static KeyValuePair<string, string> GetQuestNameAndDescByLanguage(string questId, string category)
    {
        QuestDataEntity questDisplayData;
        switch (category)
        {
            case "daily":
                questDisplayData = QuestData.questEntities
                    .FirstOrDefault(x => x.id == questId);
                break;
            case "weekly":
                questDisplayData = WeeklyQuestData.questEntities
                    .FirstOrDefault(x => x.id == questId);
                break;
            case "challenges":
                questDisplayData = ChallengeQuestData.chalengeQuestEntities
                    .FirstOrDefault(x => x.id == questId);
                break;
            case "achievements":
                questDisplayData = AchievementQuestData.achievementQuestEntities
                    .FirstOrDefault(x => x.id == questId);
                break;
            case "battlepass_daily":
                questDisplayData = BattlePassDailyQuestData.questEntities
                    .FirstOrDefault(x => x.id == questId);
                break;
            case "battlepass_weekly":
                questDisplayData = BattlePassWeeklyQuestData.questEntities
                    .FirstOrDefault(x => x.id == questId);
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


    public static List<CardInfo> genCardList(
        string clientId,
        int quantity = 1,
        List<string> requiredUnitShardIds = null,
        List<string> requiredTerrainShardIds = null,
        List<string> excludedCardIds = null,
        List<string> excludedTerrainShardIds = null,
        List<string> excludedUnitShardIds = null,
        int minSkull = -1, int maxSkull = -1)
    {
        var cards = new List<CardInfo>();
        var unitShards = new List<UnitShard>();
        var terrainShards = new List<TerrainShard>();

        unitShards.AddRange(RuneInfoData.unitShards.Where(x =>
        {
            if (ServerController.IsDevServer)
            {
                return true;
            }

            return !x.note.Contains("[DISABLED]");
        }));
        terrainShards.AddRange(RuneInfoData.terrainShards.Where(x =>
        {
            if (ServerController.IsDevServer)
            {
                return true;
            }

            return !x.note.Contains("[DISABLED]");
        }));

        if (requiredUnitShardIds is not null)
            unitShards = unitShards.FindAll(s => requiredUnitShardIds.Contains(s.id));
        if (requiredTerrainShardIds is not null)
            terrainShards = terrainShards.FindAll(s => requiredTerrainShardIds.Contains(s.id));

        excludedUnitShardIds ??= new List<string>();
        excludedTerrainShardIds ??= new List<string>();
        if (excludedCardIds is not null)
        {
            foreach (var item in excludedCardIds)
            {
                var parts = item.Split(("|"));
                var unitShardId = parts[^2];
                var terrainShardId = parts[^1];
                excludedUnitShardIds.ForceAdd(unitShardId);
                excludedTerrainShardIds.ForceAdd(terrainShardId);
            }
        }

        unitShards = Common.Shuffle(unitShards.FindAll(s => !excludedUnitShardIds.Contains(s.id)));
        terrainShards = Common.Shuffle(terrainShards.FindAll(s => !excludedTerrainShardIds.Contains(s.id)));
        var maxGenCount = Math.Min(unitShards.Count * terrainShards.Count, quantity);

        while (cards.Count < maxGenCount)
        {
            if (unitShards.Count == 0 || terrainShards.Count == 0) break;

            var unitShard = unitShards[random.Next(0, unitShards.Count)];
            var terrainShard = terrainShards[random.Next(0, terrainShards.Count)];

            var card = CardInfo.init(clientId, unitShard, terrainShard);
            if (minSkull > -1 && card.cardLoad < minSkull) continue;
            if (maxSkull > -1 && card.cardLoad > maxSkull) continue;
            if (cards.Any(c => c.id == card.id)) continue;
            cards.Add(card);
        }
        return cards;
    }

    public static bool IsMainHall(string resourceId)
    {
        return resourceId == "BD-14";
    }

    public static string FormatMoney(int number)
    {
        return number.ToString("#,##0");
    }

    public static string FormatCurrency(int number)
    {
        var text = number.ToString("#,##0");

        var divider = number;

        var unitMaps = new List<string>() { "", "K", "M", "B" };
        var divisionCount = 0;

        while (divider >= 1000)
        {
            divider /= 1000;
            divisionCount += 1;
        }

        var divisor = (int)Math.Round(Math.Pow(1000f, divisionCount), 0); // if k -> 1000 || m -> 1000000; etc...
        var remainderInt = number % divisor;

        var reminderFormat = remainderInt.ToString();

        if (divisionCount > 0)
        {
            reminderFormat = reminderFormat.PadLeft(divisor.ToString().Length - 1, '0').Substring(0, 2); // e.g: 44 -> 044
            text = $"{divider},{reminderFormat}{unitMaps[divisionCount]}";
        }

        return text;
    }

    public static string FormatTextQuantity(string text, bool comparison)
    {
        var color = comparison ? "white" : "red";
        print("color " + color);
        return $"<color={color}>{text}</color>";
    }

    public static string FormatTextMeshResource(
        int number,
        int requiredQuantity,
        bool shouldHighlightOnSatisfied = true,
        bool shouldHighlightOnDisatisfied = true)
    {
        var text = "";
        var color = "white";
        var requiredColor = "#F9DDA6"; // Mã màu F9DDA6
        print($"number : {number}");

        if (number >= 1000)
        {
            var thousands = number / 1000;
            var remainder = (number % 1000) / 100;

            text = $"{thousands},{remainder}K";
        }
        else
        {
            text = number.ToString("#,##0");
        }

        if (number < requiredQuantity && shouldHighlightOnDisatisfied)
        {
            color = "red";
        }
        else if (number > requiredQuantity && shouldHighlightOnSatisfied)
        {
            color = "white";
        }

        var requiredText = "";
        if (requiredQuantity >= 1000)
        {
            var thousands = requiredQuantity / 1000;
            var remainder = (requiredQuantity % 1000) / 100;

            requiredText = $"<color={requiredColor}>{thousands},{remainder}K";
        }
        else
        {
            requiredText = $"<color={requiredColor}>{requiredQuantity}</color>";
        }

        //var requiredText = $"<color={requiredColor}>{requiredQuantity:#,##0}</color>";

        return $"<color={color}>{text}</color>/{requiredText}";
    }


    // public static string FormatTextMeshResource(
    //     int number,
    //     int requiredQuantity,
    //     bool shouldHighlightOnSatisfied = true,
    //     bool shouldHighlightOnDisatisfied = true)
    // {
    //     var text = number.ToString("#,##0");
    //     var color = "white";
    //     var requiredColor = "#F9DDA6"; // Mã màu F9DDA6
    //     if (number < requiredQuantity && shouldHighlightOnDisatisfied)
    //     {
    //         color = "red";
    //     }
    //     else if (number > requiredQuantity && shouldHighlightOnSatisfied)
    //     {
    //         color = "white";
    //         text = $"{requiredQuantity:#,##0}+";
    //     }
    //     var requiredText = $"<color={requiredColor}>{requiredQuantity:#,##0}</color>";
    //
    //     return $"<color={color}>{text}</color>/{requiredText}";
    // }

    public static DateTime ParseToLocalTime(string timeString)
    {
        // Get the current time zone information
        TimeZoneInfo localZone = TimeZoneInfo.Local;

        // Parse the time string with specified format (assuming US date format)
        DateTime parsedTime = DateTime.ParseExact(timeString, "MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

        var offsetInHours = localZone.GetUtcOffset(DateTime.Now).Hours;
        // Apply the timezone offset as a TimeSpan
        TimeSpan offset = TimeSpan.FromHours(offsetInHours);

        // If offset is positive, add it. If negative, subtract it.
        DateTime localTime = offsetInHours >= 0 ? parsedTime.AddHours(offsetInHours) : parsedTime.Subtract(offset);

        // Convert the adjusted time to local time zone
        return localTime;
    }


    public static void print(object obj)
    {
        MonoBehaviour.print(obj);
    }

    public static List<GameObject> getChildrenByTag(GameObject gameObj, String tag)
    {
        var rs = new List<GameObject>();

        var t = gameObj.transform;


        for (var i = 0; i < t.childCount; i++)
        {
            if (t.GetChild(i).gameObject.tag == tag)
            {
                rs.Add(t.GetChild(i).gameObject);
            }
        }

        return rs;
    }

    public static IEnumerator loadSprite(string image, SpriteLoadedDelegate spriteLoadedDelegate,
        string fallbackImage = null, bool shouldOverridePath = false, bool shouldOverrideFallbackPath = false)
    {
        yield return loadSprite(image, null, spriteLoadedDelegate, fallbackImage, shouldOverridePath, shouldOverrideFallbackPath);
    }

    public static IEnumerator loadSprite(string image, string data, SpriteLoadedDelegate spriteLoadedDelegate,
        string fallbackImage = null, bool shouldOverridePath = false, bool shouldOverrideFallbackPath = false)
    {

        Sprite[] spriteArray;
        Sprite sprite;
        var path = "Assets/Images/" + image;
        if (shouldOverridePath) path = image;
        var fallbackPath = "Assets/Images/" + fallbackImage;
        if (shouldOverrideFallbackPath) fallbackPath = fallbackImage;

        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            spriteArray = (Sprite[])handlerResult;
            sprite = spriteArray.First();
            spriteLoadedDelegate(image, data, sprite);
            yield break;
        }


        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<Sprite[]>(path);
        yield return handler;
        if (handler.Status == AsyncOperationStatus.Succeeded)
        {
            handler = Addressables.LoadAssetAsync<Sprite[]>(path);
            yield return handler;
            spriteArray = handler.Result;
            sprite = spriteArray.First();
            // Set loaded handler
            _addressableGetter.Set(path, handler);
            spriteLoadedDelegate(image, data, sprite);
            yield break;
        }
        Addressables.Release(handler);

        if (string.IsNullOrEmpty(fallbackImage))
        {
            yield break;
        }

        // Load fallback asset
        Logger.Info("Failed loading main. Loading fallback = ", fallbackPath);
        handler = Addressables.LoadAssetAsync<Sprite[]>(fallbackPath);
        yield return handler;
        if (handler.Status == AsyncOperationStatus.Succeeded)
        {
            spriteArray = handler.Result;
            sprite = spriteArray.First();
            // Set loaded handler
            _addressableGetter.Set(path, handler);
            spriteLoadedDelegate(image, data, sprite);
            yield break;
        }
        Addressables.Release(handler);

    }



    public static IEnumerator loadSkeleton(string asset, SkeletonLoadedDelegate skeletonLoadedDelegate, bool shouldPersistent = false)
    {
        yield return loadSkeleton(asset, null, skeletonLoadedDelegate, shouldPersistent);
    }

    public static IEnumerator loadSkeleton(string asset, string data, SkeletonLoadedDelegate spriteLoadedDelegate, bool shouldPersistent = false)
    {
        var path = "Assets/Spines/" + asset;

        if (asset.StartsWith("@")) path = asset[1..];

        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            spriteLoadedDelegate?.Invoke(path, data, ((SkeletonDataAsset[])handlerResult).Last());
            yield return ((SkeletonDataAsset[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<SkeletonDataAsset[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var skeletonArray = handler.Result;
        var skeleton = skeletonArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);
        spriteLoadedDelegate?.Invoke(asset, data, skeleton);

        yield return skeleton;
    }
    public static IEnumerator Delay(Action callback = null){
        yield return new WaitForEndOfFrame();
        callback?.Invoke();
    }
    public static IEnumerator DelayForSeconds(float second, Action callback = null){
        yield return new WaitForSecondsRealtime(second);
        callback?.Invoke();
    }
    public static IEnumerator loadGameObject(string path, bool shouldPersistent = false)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            print("handlerResult " + handlerResult);
            yield return ((GameObject[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<GameObject[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var objectArray = handler.Result;
        var item = objectArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);

        yield return item;
    }

    public static IEnumerator loadSprite(string path, bool shouldPersistent = false)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            yield return ((Sprite[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<Sprite[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var objectArray = handler.Result;
        var item = objectArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);

        yield return item;
    }

    public static void CleanAddressable()
    {
        _addressableGetter.CleanUp();
    }

    public static IEnumerator SpawnPrefab(string path, Transform parent = null, Action<GameObject> onLoaded = null)
    {
        if (string.IsNullOrEmpty(path)) yield break;
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            Logger.Info("has previous getter ", ((GameObject)handlerResult)?.name);
            onLoaded?.Invoke((GameObject)handlerResult);
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.InstantiateAsync(path, parent);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }
        _addressableGetter.Set(path, handler);
        onLoaded?.Invoke(handler.Result);
    }

    public static IEnumerator SpawnPrefab(AssetReference assetReference, Transform parent = null, Action<GameObject> onLoaded = null)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", assetReference.AssetGUID);
        handlerResult = _addressableGetter.Get(assetReference.AssetGUID);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            onLoaded?.Invoke((GameObject)handlerResult);
            yield break;
        }

        if ((bool)!assetReference?.RuntimeKeyIsValid())
        {
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", assetReference.AssetGUID);
        var handler = assetReference.InstantiateAsync(parent);
        yield return handler;

        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        _addressableGetter.Set(assetReference.AssetGUID, handler);
        onLoaded?.Invoke(handler.Result);
    }
    //khoa add
    public static IEnumerator SpawnPrefab(string path, Action<GameObject> onLoaded = null)
    {
        if (string.IsNullOrEmpty(path)) yield break;
        var handler = Addressables.LoadAssetAsync<GameObject>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }
        onLoaded?.Invoke(handler.Result);
    }



    public static GameObject duplicateObject(GameObject gameObject, Vector3? position = null, Transform parent = null)
    {
        var obj = Object.Instantiate(gameObject, position ?? Vector3.zero, Quaternion.identity);
        if (parent != null)
        {
            obj.transform.SetParent(parent);
            obj.transform.localPosition = position ?? gameObject.transform.localPosition;
        }

        obj.transform.localScale = gameObject.transform.localScale;

        return obj;
    }



    public static IEnumerator moveObject(GameObject obj, Vector3 target, float duration)
    {
        var speed = 9 / duration;
        float t = 0;
        while (obj.transform.position != target)
        {
            t += Time.deltaTime;
            obj.transform.position = Vector3.Lerp(obj.transform.position, target, Time.deltaTime * speed);
            if (t >= duration)
            {
                obj.transform.position = target;
                break;
            }

            yield return null;
        }
    }

    public static IEnumerator moveObjectEaseInOut(GameObject obj, Vector3 targetPos, float duration)
    {
        var startPos = obj.transform.position;
        var timePassed = 0f;

        while (timePassed < duration)
        {
            var factor = timePassed / duration;
            factor = Mathf.SmoothStep(0, 1, factor);
            obj.transform.position = Vector3.Lerp(startPos, targetPos, factor);
            timePassed += Time.deltaTime;
            if (Vector3.Distance(obj.transform.position, targetPos) < 0.001f)
                break;

            yield return null;
        }

        obj.transform.position = targetPos;
    }


    public static IEnumerator AnimateOpacityObject(
        GameObject obj, float fromOpacity, float targetOpacity, float duration, float? postDelay = null)
    {
        if (GameConfig.ShouldSkipVisual)
        {
            setObjOpacity(obj, targetOpacity);
            yield break;
        }
        var currentValue = fromOpacity;

        DOTween.To(() => currentValue, x => currentValue = x, targetOpacity, duration)
            .OnUpdate(() => { setObjOpacity(obj, currentValue); });
        yield return new WaitForSeconds(postDelay ?? duration);
    }

    public static String capitalizeFirstWord(string text)
    {
        TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;
        return textInfo.ToTitleCase(text);
    }

    public static void setObjOpacity(GameObject gameObject, float opacity)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            var color = spriteRenderer.color;
            color.a = opacity;
            spriteRenderer.color = color;
        }

        var textObj = gameObject.GetComponent<Text>();
        if (textObj != null)
        {
            var color = textObj.color;
            color.a = opacity;
            textObj.color = color;
        }

        var textMeshObj = gameObject.GetComponent<TextMeshProUGUI>();
        if (textMeshObj != null)
        {
            var color = textMeshObj.color;
            color.a = opacity;
            textMeshObj.color = color;
        }

        // var translucentImg = gameObject.GetComponent<TranslucentImage>();
        // if (translucentImg != null)
        // {
        //     var color = translucentImg.color;
        //     color.a = opacity;
        //     translucentImg.color = color;
        // }

        var image = gameObject.GetComponent<Image>();
        if (image != null)
        {
            var color = image.color;
            color.a = opacity;
            image.color = color;
        }

        var renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            foreach (var material in renderer.materials)
            {
                if (material.HasColor("FrontColor_"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxFrontColor"))
                        material.SetColor("_MaxFrontColor", material.GetColor("FrontColor_"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxFrontColor").a);
                    var prevColor = material.GetColor("FrontColor_");
                    material.SetColor("FrontColor_", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasColor("BackColor_"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxBackColor"))
                        material.SetColor("_MaxBackColor", material.GetColor("BackColor_"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxBackColor").a);
                    var prevColor = material.GetColor("BackColor_");
                    material.SetColor("BackColor_", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasColor("_TintColor"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxTintColor"))
                        material.SetColor("_MaxTintColor", material.GetColor("_TintColor"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxTintColor").a);
                    var prevColor = material.GetColor("_TintColor");
                    material.SetColor("_TintColor", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasFloat("_Opacity"))
                {
                    // Save max opacity to its own material
                    if (!material.HasFloat("_MaxOpacity"))
                        material.SetFloat("_MaxOpacity", material.GetFloat("_Opacity"));
                    else opacity = Math.Clamp(opacity, 0, material.GetFloat("_MaxOpacity"));
                    material.SetFloat("_Opacity", opacity);
                }

                if (material.HasFloat("_Alpha"))
                {
                    // Save max opacity to its own material
                    if (!material.HasFloat("_MaxAlpha"))
                        material.SetFloat("_MaxAlpha", material.GetFloat("_Alpha"));
                    else opacity = Math.Clamp(opacity, 0, material.GetFloat("_MaxAlpha"));
                    material.SetFloat("_Alpha", opacity);
                }

                if (material.HasColor("_Color"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxColor"))
                        material.SetColor("_MaxColor", material.GetColor("_Color"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxColor").a);
                    var prevColor = material.GetColor("_Color");
                    material.SetColor("_Color", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }
            }
        }

        var skeletonGraphic = gameObject.GetComponent<SkeletonGraphic>();
        if (skeletonGraphic != null)
        {
            var color = skeletonGraphic.color;
            color.a = opacity;
            skeletonGraphic.color = color;
        }

        var skeletonAnim = gameObject.GetComponent<SkeletonAnimation>();
        if (skeletonAnim != null && skeletonAnim.skeleton != null)
        {
            skeletonAnim.skeleton.A = opacity;
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjOpacity(gameObject.transform.GetChild(i).gameObject, opacity);
        }
    }

    [Obsolete]
    public static void setParticleSystemOpacity(GameObject gameObject, float opacity)
    {
        var particleSystem = gameObject.GetComponent<ParticleSystem>();
        var psRenderer = gameObject.GetComponent<ParticleSystemRenderer>();

        if (particleSystem != null && psRenderer != null && psRenderer.enabled)
        {

            var maxOpacity = 1.0f;
            if (gameObject.name.Contains(".::."))
            {
                maxOpacity = float.Parse(gameObject.name.Split(".::.")[1]);
            }
            else
            {
                maxOpacity = particleSystem.startColor.a;
                gameObject.name = gameObject.name + ".::." + maxOpacity;
            }

            var color = particleSystem.startColor;
            color.a = maxOpacity * opacity;
            particleSystem.startColor = color;
        }




        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setParticleSystemOpacity(gameObject.transform.GetChild(i).gameObject, opacity);
        }
    }

    public static void setObjColor(GameObject gameObject, Color color)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjColor(gameObject.transform.GetChild(i).gameObject, color);
        }
    }



    public static void setObjMontionBlur(GameObject gameObject, float blur = 0.125f, float alpha = 0.5f,
        float angle = 0.25f)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.material.shader = Shader.Find("2DShaderCollection/MotionBlurFast");
            spriteRenderer.material.SetFloat("_MotionBlurFast_Angle_1", angle);
            spriteRenderer.material.SetFloat("_MotionBlurFast_Distance_1", blur * 16.0f);
            spriteRenderer.material.SetFloat("SpriteFade", alpha);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjMontionBlur(gameObject.transform.GetChild(i).gameObject, blur, alpha, angle);
        }
    }

    public static void setObjTintColor(GameObject gameObject, float alpha = 1, float white = 0)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            var color = new Color(1, 1, 1, alpha);
            var black = new Color(white, white, white, 1);
            foreach (var item in spriteRenderer.materials)
            {
                item.shader = Shader.Find("Spine/Skeleton Tint");
                item.SetInt("_StraightAlphaInput", 1);
                item.SetColor("_Color", color);
                item.SetColor("_Black", black);
            }
        }

        var image = gameObject.GetComponent<Image>();
        if (image != null)
        {
            var color = new Color(1, 1, 1, alpha);
            var black = new Color(white, white, white, 1);
            image.material.shader = Shader.Find("Spine/Skeleton Tint");
            image.material.SetInt("_StraightAlphaInput", 1);
            image.material.SetColor("_Color", color);
            image.material.SetColor("_Black", black);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjTintColor(gameObject.transform.GetChild(i).gameObject, alpha, white);
        }
    }

    public static string GetUniqueId()
    {
        return Guid.NewGuid().ToString();
    }

    public static Color hexColor(string hex, float alpha = 1.0f)
    {
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length != 6) throw new Exception("Color not valid");

        return new Color(
            int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber) / 255.0f,
            int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber) / 255.0f,
            int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber) / 255.0f,
            alpha);
    }

    public static readonly SceneLoader SceneLoader = new SceneLoader();
    private static AddressableGetter _addressableGetter = new AddressableGetter();
    public static RSLoadSceneData LoadSceneData => SceneLoader.SceneData;

    public static void LoadScene(
        GameScenes scene,
        RSLoadSceneData data = null,
        bool shouldCleanUpAddressable = true,
        Action onAfterLoad = null,
        bool showLoading = true,
        bool forceClearPersistentAddressable = false,
        bool forceRestartScene = true,
        Action onComplete = null,
        Action<object> onLoading = null,
        MonoBehaviour context = null
        )
    {
        if (showLoading)
        {

            // Show loading if force restart scene is true or the scene is not the same as the current scene
            if (forceRestartScene || SceneLoader.IsInOtherScene(scene))
            {
                UnityThread.executeInFixedUpdate(() =>
                {
                    ModalController.Instance?.ShowLoading();
                });
            }

        }

        SceneLoader.LoadScene(scene: scene, data: data,
            onBeforeLoad: (scene) =>
            {
                ModalController.Instance?.CleanUp();
                if (QuitController.Instance != null) QuitController.Instance.OverridingSceneController = null;
                QuitController.Instance?.ResetDialog();

                // if (scene.Equals(GameScenes.BaseScene))
                // {
                //     GameStorage.ReloadResourceByCategory(ResourceCategories.BaseScene);
                // }
            },
            onAfterLoad: (scene) =>
            {
                Common.lastLoadedGameScene = scene;
                if (shouldCleanUpAddressable)
                {
                    _addressableGetter.CleanUp(forceClearPersistentAddressable);
                    if (forceClearPersistentAddressable) ClearCache();
                }

                var excludedTrackScenes = new List<GameScenes>()
                    { GameScenes.Login, GameScenes.Register, GameScenes.RecoverPassword };
                if (excludedTrackScenes.Contains(scene)) return;

                Tracker.Instance?.TrackScreenEvent(scene.ToString());

                // if (data is not null)
                // {
                //     Tracker.Instance.SendData("ScreenData", new Dictionary<string, object>()
                //     {
                //         { "screen", scene.ToString() },
                //         { "data", data }
                //     });
                // }

                onAfterLoad?.Invoke();
            }, forceRestartScene: forceRestartScene, onComplete: onComplete, onLoading: onLoading, context: context);

    }

    public static void LoadPreviousScene(Action onAfterLoad = null, bool shouldCleanUpAddressable = true, bool forceClearPersistentAddressable = false)
    {
        SceneLoader.LoadPreviousScene(
            (scene) =>
            {
                ModalController.Instance?.CleanUp();
                if (QuitController.Instance != null) QuitController.Instance.OverridingSceneController = null;
                QuitController.Instance?.ResetDialog();

                if (scene.Equals(GameScenes.BaseScene))
                {
                    GameStorage.ReloadResourceByCategory(ResourceCategories.BaseScene);
                }

            },
            (scene) =>
            {
                if (shouldCleanUpAddressable)
                {
                    _addressableGetter.CleanUp(forceClearPersistentAddressable);
                }
                ClearCache();
                var excemptTrackScenes = new List<GameScenes>()
                    { GameScenes.Login, GameScenes.Register, GameScenes.RecoverPassword };
                if (excemptTrackScenes.Contains(scene)) return;

                Tracker.Instance.TrackScreenEvent(scene.ToString());

                onAfterLoad?.Invoke();
            });
    }

    public static int round(float number)
    {
        if (number >= 0) return round2(number);

        return -round2(-number);
    }
    public static int round2(float number)
    {
        if (number is > 0 and < 1) return 1;

        var rightNum = number - (int)number;
        return rightNum switch
        {
            > 0 and < 0.5f => (int)number,
            >= 0.5f and < 1 => (int)number + 1,
            _ => (int)number
        };
    }

    public static void SetRectTransformLeft(RectTransform rt, float left)
    {
        rt.offsetMin = new Vector2(left, rt.offsetMin.y);
    }

    public static void SetRectTransformRight(RectTransform rt, float right)
    {
        rt.offsetMax = new Vector2(-right, rt.offsetMax.y);
    }

    public static void SetRectTransformTop(RectTransform rt, float top)
    {
        rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
    }

    public static void SetRectTransformBottom(RectTransform rt, float bottom)
    {
        rt.offsetMin = new Vector2(rt.offsetMin.x, bottom);
    }

    public static string substringBetween(string text, string start, string end, bool keepStartEndText = false)
    {
        var startIndex = text.IndexOf(start);
        var endIndex = text.LastIndexOf(end);

        if (!text.Contains(start) || !text.Contains(end)) return null;

        if (keepStartEndText)
            return text.Substring(startIndex, (endIndex + end.Length) - startIndex);
        return text.Substring(startIndex + start.Length, endIndex - (startIndex + start.Length));
    }

    public static IEnumerator initEffectSpine(SkeletonDataAsset ds, Transform parentTransform = null,
        Vector3? scale = null, float offsetY = 0, float offsetX = 0, float delayDestroy = 1.2f,
        String layerName = "Popup", int sortingOrder = 0, Transform customPosition = null)
    {
        var spine = new SpineAnimator(ds, parentTransform);
        spine.skeletonAnimation.gameObject.transform.position =
            (customPosition is null ? parentTransform.position : customPosition.position) +
            new Vector3(offsetX, offsetY);
        if (scale.HasValue) spine.skeletonAnimation.gameObject.transform.localScale = scale.Value;
        spine.SetLayerSortingOrder(layerName, sortingOrder);
        spine.SetAnimation(0, false);
        spine.Reload();

        yield return new WaitForSeconds(delayDestroy);
        spine.StopAnimation();
        spine.Destroy();
        spine = null;
    }

    public static bool HasPossibility(float percentage)
    {
        var value = Common.random.Next(0, 101);
        Logger.ConditionalInfo("HasPossibility", $"{value}/{percentage}", isTrue: value < percentage);
        return value < percentage;
    }


    public static IEnumerator CoutdownTimeRemainToward(TextMeshProUGUI text, string Desc, Action callback)
    {
        while (true)
        {
            DateTime now = VietnamTimeZone;
            DateTime midnight = now.Date.AddDays(1);
            TimeSpan timeUntilMidnight = midnight - now;

            while (timeUntilMidnight.TotalSeconds > 0)
            {
                int hoursLeft = timeUntilMidnight.Hours;
                int minutesLeft = timeUntilMidnight.Minutes;
                int secondsLeft = timeUntilMidnight.Seconds;

                string timeString = string.Format("{0:D2}:{1:D2}:{2:D2}",
                    hoursLeft,
                    minutesLeft,
                    secondsLeft);

                text.text = Desc + timeString;

                yield return new WaitForSeconds(1f);

                now = VietnamTimeZone;
                timeUntilMidnight = midnight - now;
            }
            callback?.Invoke();
            yield return null;
        }
    }
    public static IEnumerator initEffectObject(
        GameObject srcObj,
        Transform parentTransform = null,
        Vector3? scale = null,
        float offsetY = 0,
        float offsetX = 0,
        float delayDestroy = 1.2f,
        string layerName = null,
        string sortingOrder = null,
        Transform customPosition = null,
        float initDelay = 0,
        bool isLooped = false,
        float fadeInDuration = 0.2f,
        float fadeOutDuration = 0.2f,
        Action<GameObject> onInitialized = null,
        Action<GameObject> onAfterSpawn = null
        )
    {
        if (srcObj == null) yield break;

        yield return new WaitForSeconds(initDelay);
        var obj = duplicateObject(srcObj);
        var zPos = obj.transform.position.z;

        if (parentTransform != null) obj.transform.SetParent(parentTransform);

        obj.gameObject.transform.position =
            (customPosition == null
                ? new Vector3(parentTransform.position.x, parentTransform.position.y, zPos)
                : customPosition.position) + new Vector3(offsetX, offsetY);

        var finalScale = scale ?? new Vector3(1, 1, 1);
        obj.gameObject.transform.localScale = finalScale;
        if (layerName != null) SetSortingLayer(obj, layerName, sortingOrder, null);
        obj.SetActive(true);
        yield return Common.AnimateOpacityObject(obj, 0, 1, fadeInDuration);
        onAfterSpawn?.Invoke(obj);
        if (isLooped)
        {
            onInitialized?.Invoke(obj);
            yield break;
        }

        yield return new WaitForSeconds(delayDestroy);
        yield return AnimateOpacityObject(obj, 1f, 0, fadeOutDuration);
        obj.SetActive(false);
        MonoBehaviour.Destroy(obj);
    }

    public static Vector3 mousePosition()
    {
        var mp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Logger.Info("(tung) -> mousePosition", mp.ToString());
        return new Vector3(mp.x, mp.y);
    }

    public static void SetSortingLayer(GameObject gameObject, int sortingOrder)
    {
        SetSortingLayer(gameObject, null, sortingOrder.ToString(), null);
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName)
    {
        SetSortingLayer(gameObject, layerName, null, null);
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName, int sortingOrder)
    {
        SetSortingLayer(gameObject, layerName, sortingOrder.ToString(), null);
    }

    public static void setSortingLayerOffset(GameObject gameObject, String layerName, int sortingOrderOffset)
    {
        SetSortingLayer(gameObject, layerName, null, sortingOrderOffset.ToString());
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName, String sortingOrder,
        String sortingOrderOffset)
    {
        var psRenderer = gameObject.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            if (layerName != null) psRenderer.sortingLayerName = layerName;
            if (sortingOrder != null) psRenderer.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) psRenderer.sortingOrder += int.Parse(sortingOrderOffset);
        }

        var spRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spRenderer != null)
        {
            if (layerName != null) spRenderer.sortingLayerName = layerName;
            if (sortingOrder != null) spRenderer.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) spRenderer.sortingOrder += int.Parse(sortingOrderOffset);

        }

        var canvas = gameObject.GetComponent<Canvas>();
        if (canvas != null)
        {
            if (layerName != null) canvas.sortingLayerName = layerName;
            if (sortingOrder != null) canvas.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) canvas.sortingOrder += int.Parse(sortingOrderOffset);
        }

        var meshRender = gameObject.GetComponent<MeshRenderer>();
        if (meshRender != null)
        {
            if (layerName != null) meshRender.sortingLayerName = layerName;
            if (sortingOrder != null) meshRender.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) meshRender.sortingOrder += int.Parse(sortingOrderOffset);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            SetSortingLayer(gameObject.transform.GetChild(i).gameObject, layerName, sortingOrder, sortingOrderOffset);
        }
    }


    public static void setRenderLayer(GameObject gameObject, String layerName, bool applyChildren = true)
    {
        gameObject.layer = LayerMask.NameToLayer(layerName);

        if (!applyChildren) return;

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setRenderLayer(gameObject.transform.GetChild(i).gameObject, layerName);
        }
    }

    public static Texture2D resizeTexture(Texture2D texture2D, int targetWidth, int targetHeight)
    {
        var rt = new RenderTexture(targetWidth, targetHeight, 24);
        RenderTexture.active = rt;
        Graphics.Blit(texture2D, rt);
        var result = new Texture2D(targetWidth, targetHeight, TextureFormat.ARGB32, false);
        result.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
        result.Apply();
        result.name = texture2D.name;
        return result;
    }

    public static SkeletonDataAsset resizeDataAsset(SkeletonDataAsset dataAsset, int maxSize)
    {
        var newJson = dataAsset.skeletonJSON;
        var atlasAsset = (SpineAtlasAsset)dataAsset.atlasAssets[0];
        var newAtlas = atlasAsset.atlasFile;

        var mainMaterial = atlasAsset.PrimaryMaterial;
        var newTextures = new Texture2D[atlasAsset.MaterialCount];
        var newMaterials = new Material[atlasAsset.MaterialCount];

        for (var i = 0; i < atlasAsset.MaterialCount; i++)
        {
            var matTemp = atlasAsset.materials[i];
            var textureTemp = (Texture2D)matTemp.GetTexture("_MainTex");
            var newTexture = resizeTexture(textureTemp, maxSize, maxSize);
            newTexture.name = textureTemp.name;
            newTextures[i] = textureTemp;

            var newMaterial = new Material(Shader.Find(matTemp.shader.name));
            newMaterial.SetTexture("_MainTex", newTexture);
            newMaterial.name = matTemp.name;
            newMaterials[i] = newMaterial;
        }

        var runtimeAtlasAsset = SpineAtlasAsset.CreateRuntimeInstance(newAtlas, newMaterials, true);
        Debug.Log("Skeleton resized!");
        return SkeletonDataAsset.CreateRuntimeInstance(newJson, runtimeAtlasAsset, true);
    }

    // yield return Common.Run<int>(CalculationCoroutine(), (output) => result = output);
    public static IEnumerator Run<T>(IEnumerator target, Action<T> output)
    {
        object result = null;
        while (target.MoveNext())
        {
            result = target.Current;
            yield return result;
        }

        print($@">> Common.Run result: {result} {typeof(T)}");

        output((T)result);
    }

    public static IEnumerator ShakeCamera(float shakingDuration, float delay = 0, int maxAmplitude = 15,
        Camera customCamera = null)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        var remain = shakingDuration;
        var camera = customCamera == null ? Camera.main : customCamera;
        var pos = camera.transform.position;

        while (remain > 0)
        {
            camera.transform.position =
                new Vector3(pos.x + (random.Next(0, maxAmplitude) - random.Next(0, maxAmplitude)) / 100F, pos.y, pos.z);
            remain -= Time.deltaTime;
            yield return new WaitForEndOfFrame();
            yield return new WaitUntil(() => Time.timeScale != 0);
        }

        camera.transform.position = pos;
    }

    public static void WriteLog(string filename, string content)
    {
        try
        {
            var path = Path.Combine(Application.persistentDataPath.Replace("/", "//"), filename);
            // Extract folder path and filename from the full path
            string folderPath = Path.GetDirectoryName(path);
            string fileName = Path.GetFileName(path);

            // Ensure folder exists (create it if necessary)
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Write content to the file
            try
            {
                File.WriteAllText(path, content);
                Debug.Log("File written successfully: " + path);
            }
            catch (IOException e)
            {
                Debug.LogError("Error writing to file: " + e.Message);
            }
            Logger.Info($"File written at {path}");
            // var fileWriter = new StreamWriter(path, true);
            // fileWriter.Write(content);
            // fileWriter.Close();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public static string readLog(String filename, string defaultValue = null)
    {
        var path = Application.persistentDataPath + "/" + filename;

        if (!File.Exists(path))
        {
            print($"File NOT EXIST: {path}");
            if (defaultValue == null) return null;
            WriteLog(filename, defaultValue);
            return defaultValue;
        }

        try
        {
            var fileReader = new StreamReader(path, true);
            var content = fileReader.ReadToEnd();
            fileReader.Close();
            return content;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }

        return null;
    }

    public static String readLog(String filename)
    {
        var path = Application.persistentDataPath + "/" + filename;

        try
        {
            var reader = new StreamReader(path);
            var content = reader.ReadToEnd();
            reader.Close();
            return content;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            return null;
        }
    }

    public static bool fileExists(String filename)
    {
        var path = Application.persistentDataPath + "/" + filename;
        return File.Exists(path);
    }


    public static Dictionary<string, object> jsonToDictionary(string json, bool includeFormat = true)
    {
        if (!includeFormat) return JsonConvert.DeserializeObject<Dictionary<string, object>>(json);

        return JsonConvert.DeserializeObject<Dictionary<string, object>>(json, new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.All,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Full
        });
    }

    public static String CensoreEmail(string email)
    {
        string textBeforeASign = null;
        string textAfterASign = null;
        try
        {
            var textArr = email.Split("@");
            textBeforeASign = textArr[0];
            textAfterASign = textArr[1];

        }
        catch (Exception)
        {
        }

        if (string.IsNullOrEmpty(textAfterASign) || string.IsNullOrEmpty(textBeforeASign)) return email;
        if (textBeforeASign.Length <= 3) return $"***@{textAfterASign}";
        var revealableSubtext = textBeforeASign.Substring(textBeforeASign.Length - 3);
        return $"***{revealableSubtext}@{textAfterASign}";
    }

    public static String dictionaryToJson(Dictionary<string, object> data, bool includeFormat = true)
    {
        if (includeFormat)
            return JsonConvert.SerializeObject(data, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.All,
                TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Full
            });

        return JsonConvert.SerializeObject(data);
    }

    public static string objectToJson(object obj)
    {
        return JsonConvert.SerializeObject(obj);
    }

    public static T jsonToObject<T>(string json)
    {
        return JsonConvert.DeserializeObject<T>(json);
    }

    public static object forceConvertType(object obj, Type type)
    {
        return obj is JArray ? JsonConvert.DeserializeObject(obj.ToString(), type) : obj;
    }

    public static void QuitApplication(bool forceQuit = false)
    {
        if (forceQuit) QuitController.isAllowToQuit = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }

    [Obsolete]
    public static IEnumerator ShowParticleSystemObject(
        bool isShow,
        GameObject psObject,
        Transform parentTransform,
        string sortingLayerName,
        Vector3? position = null,
        string customName = "", Action<GameObject> onSpawned = null, Action onRemoved = null)
    {
        if (psObject == null) yield break;

        GameObject ebObj = null;
        var objName = "ParticleSystemTemp" + customName;
        if (isShow)
        {
            ebObj = duplicateObject(psObject, position, parentTransform);
            ebObj.name = objName;
            setSortingLayerOffset(ebObj, sortingLayerName, 3);
            setObjOpacity(ebObj, 0);
            onSpawned?.Invoke(ebObj);
        }
        else
        {
            ebObj = psObject;
        }

        if (ebObj is null) yield break;

        yield return AnimateOpacityObject(ebObj, isShow ? 0 : 1, !isShow ? 0 : 1, 0.5f, 0.2f);
        if (isShow) yield break;

        MonoBehaviour.Destroy(ebObj);
        onRemoved?.Invoke();
    }

    public static string genGameId()
    {
        return Guid.NewGuid().ToString("N");
    }



    public static async Task<Texture2D> getRemoteTexture(string url)
    {
        using (var www = UnityWebRequestTexture.GetTexture(url))
        {
            // begin request:
            var asyncOp = www.SendWebRequest();

            // await until it's done: 
            while (asyncOp.isDone == false)
                await Task.Delay(1000 / 30); //30 hertz

            // read results:
            if (www.result == UnityWebRequest.Result.ConnectionError ||
                www.result == UnityWebRequest.Result.ProtocolError)
            // if( www.result!=UnityWebRequest.Result.Success )// for Unity >= 2020.1
            {
                // log error:
#if DEBUG
                Debug.Log($"{www.error}, URL:{www.url}");
#endif

                // nothing to return on error:
                return null;
            }

            // return valid results:
            return DownloadHandlerTexture.GetContent(www);
        }
    }

    public static string md5Hash(string input)
    {
        using var md5Hash = MD5.Create();
        var data = md5Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
        var sBuilder = new StringBuilder();

        for (var i = 0; i < data.Length; i++)
        {
            sBuilder.Append(data[i].ToString("x2"));
        }

        return sBuilder.ToString();
    }

    public static string GetCodeName(string prefix, int index)
    {
        return $"{prefix}-{index:00}";
    }

    public static IEnumerator delayCoroutine(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
        yield return action;
    }

    public static IEnumerator delayCoroutine(float delay, Func<Task> action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
        yield return action;
    }
     public static IEnumerator delayCoroutineFrom(float startTime,float delay, Action action)
    {
       float elapsedTime = 0f;

        while (elapsedTime < delay)
        {
            elapsedTime = Time.time - startTime;
            yield return null;
        }
        action?.Invoke();
    } 

    public static IEnumerator checkInternetConnection(Action<bool> action, float timeout = 8f)
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.Log("Checked internet false in case 1");
            action(false);
            yield break;
        }

        //turn off all ping to 8.8.8.8
        /*var ping = new Ping("8.8.8.8"); // Google's public DNS server
        var startTime = Time.time;

        while (!ping.isDone && Time.time - startTime < timeout)
        {
            Debug.Log("Checked internet false in case 2"+(Time.time - startTime) );
            yield return null;
        }*/

       
        var request = new UnityWebRequest("https://google.com");
        yield return request.SendWebRequest();
         
        Debug.Log("Checked internet false in case 3.5:"+request.result);
        if (request.result == UnityWebRequest.Result.ConnectionError || 
        request.result == UnityWebRequest.Result.ProtocolError)
        {
            Debug.Log("Checked internet false in case 3");
            action(false);
        }
        else
        {
            Debug.Log("Checked internet false in case 4");
            action(true);
        }
       

    }



    public static async Task<bool> CheckInternetConnectionAsync(float timeout = 5f)
    {
        // Check basic reachability
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            return false;
        }

        // Perform ping check
        /*var pingSuccessful = await PingServerAsync("8.8.8.8", timeout);
        if (!pingSuccessful)
        {
            return false;
        }*/

        // Check connection to a specific server using HttpClient
        var serverReachable = await CheckServerReachabilityAsync("https://google.com", timeout);
        return serverReachable;
    }

    private static async Task<bool> PingServerAsync(string ipAddress, float timeout)
    {
        var ping = new Ping(ipAddress);
        var startTime = Time.time;
        while (!ping.isDone && Time.time - startTime < timeout)
        {
            await Task.Delay(10); // Wait briefly before checking again
        }
        return ping.isDone && ping.time >= 0;
    }

    private static async Task<bool> CheckServerReachabilityAsync(string url, float timeout)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(timeout) };
        try
        {
            var response = await client.GetAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }




    public static bool IsValidEmail(string email)
    {
        var trimmedEmail = email.Trim();

        if (trimmedEmail.EndsWith("."))
        {
            return false; // suggested by @TK-421
        }

        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == trimmedEmail;
        }
        catch
        {
            return false;
        }
    }
    private static TimeZoneInfo _vietnamTimeZone;
    public static DateTime VietnamTimeZone
    {
        get
        {
            if (_vietnamTimeZone == null)
            {
                _vietnamTimeZone = TimeZoneInfo.CreateCustomTimeZone("Vietnam Standard Time", new TimeSpan(7, 0, 0), "(GMT+07:00) Hanoi", "Vietnam Standard Time");
            }
            return TimeZoneInfo.ConvertTime(DateTime.UtcNow, _vietnamTimeZone); ;
        }
    }
    public static bool isValidUsername(string name)
    {
        var pattern = @"^[a-zA-Z0-9]+$";
        var regex = new Regex(pattern);
        if (!regex.IsMatch(name))
        {
            throw new Exception("Username can only contain letters and numbers");
        }


        // Prevent creating username with short length
        var MIN_LENGTH = 3;
        if (name.Length < MIN_LENGTH)
        {
            throw new Exception($"Username must have at least {MIN_LENGTH} characters");
        }

        // Prevent creating username with long length
        var MAX_LENGTH = 15;
        if (name.Length > MAX_LENGTH)
        {
            throw new Exception($"Username can only have at most {MAX_LENGTH} characters");
        }

        return true;
    }

    private static Random rng = new Random();

    public static List<T> Shuffle<T>(List<T> list)
    {
        var newList = new List<T>(list);
        var n = newList.Count;
        while (n > 1)
        {
            n--;
            var k = rng.Next(n + 1);
            (newList[k], newList[n]) = (newList[n], newList[k]);
        }

        return newList;
    }

    public static T Min<T>(List<T> list, Func<T, int> selector)
    {
        if (list == null) return default;
        if (list.Count == 0) return default;
        var min = list[0];
        for (var i = 1; i < list.Count; i++)
        {
            if (selector(list[i]) < selector(min)) min = list[i];
        }

        return min;
    }

    public static T Max<T>(List<T> list, Func<T, int> selector)
    {
        if (list == null) return default;
        if (list.Count == 0) return default;
        var max = list[0];
        for (var i = 1; i < list.Count; i++)
        {
            if (selector(list[i]) > selector(max)) max = list[i];
        }

        return max;
    }

    public static string RenderQuantityWithBoundary(int value, int max = 99, string postfix = "+")
    {
        if (value > max) return $"{max}+";
        return value.ToString();
    }

    public static IEnumerator RenderAvatarByIndex(int index, Image renderingImage, Action cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";

        var path = $"avatar/users/avatar{index + 1}.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        },
        fallbackPath);
    }

    public enum AvatarFrameSize
    {
        SM,
        LG
    }

    public static IEnumerator RenderAvatarFrameByIndex(int index, Image renderingImage, AvatarFrameSize size = AvatarFrameSize.SM, Action cb = null)
    {
        var path = $"avatar/frames/{size.ToString().ToLower()}/avatar_frame_{index + 1}.png";
        print("path " + path);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        });
    }

    public static IEnumerator RenderBuilding(string imgUri, Image renderingImage, Action cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        yield return loadSprite(imgUri, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderRuneAvatar(string path, Image renderingImage = null, Action<Sprite> cb = null)
    {
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png");
    }

    public static IEnumerator RenderUnitAvatar(string unitId, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"avatar/units/{unitId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }

            cb?.Invoke(sprite);
        });
    }

    public static IEnumerator RenderRelic(string id, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.RELIC_IMG_PATH}/{id}.png";
        var originalColor = renderingImage.color;
        renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png", true);
        yield return null;
    }

    public static IEnumerator RenderEventBackground(string name, Image renderingImage, Action<Sprite> cb = null, bool shouldHideBeforeLoad = true)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.STORY_IMG_PATH}/{name}.png";
        var originalColor = renderingImage.color;
        if (shouldHideBeforeLoad) renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, shouldOverridePath: true);
        yield return null;
    }

    public static IEnumerator RenderPotion(string id, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.POTION_IMG_PATH}/{id}.png";
        var originalColor = renderingImage.color;
        renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png", shouldOverridePath: true);
        yield return null;

    }

    public static IEnumerator RenderEmpty(Image renderingImage)
    {
        var path = $"avatar/frame_avatar_empty.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
        });
    }
    public static IEnumerator RenderUnitSkill(string path, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {

            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderRoguelikeBlock(string blockPath, SpriteRenderer renderer)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.MAP_IMG_PATH}/{blockPath}.png"
            .Replace("///", "/")
            .Replace("//", "/");
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderer != null)
            {
                renderer.sprite = sprite;
            }
        }, shouldOverridePath: true);
    }

    public static IEnumerator RenderRoguelikeBlock(string blockPath, Image renderingImage = null, Action cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.MAP_IMG_PATH}/{blockPath}.png".Replace("//", "/");
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke();
        }, shouldOverridePath: true);
    }

    public static IEnumerator RenderUnitSkill(UnitSkill skill, Image renderingImage = null, Action<Sprite> cb = null)
    {
        // SYSTEM SET ICON SKILL BEFORE 22-03-2024
        /*switch ((SkillType)(skill.slot - 1))
        {
            case SkillType.Moon:
                yield return Common.RenderUnitSkill("UnitSkills/S-MOON.png", renderingImage, cb);
                break;
            case SkillType.Sun:
                yield return Common.RenderUnitSkill("UnitSkills/S-SUN.png", renderingImage, cb);
                break;
                
            default:
                yield return Common.RenderUnitSkill(skill.icon, renderingImage, cb);
                break;
        }*/

        // NEW WAY SET ICON SKILL
        yield return Common.RenderUnitSkill(skill.icon, renderingImage, cb);

    }

    public static IEnumerator RenderGear(string gearId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Gears/{gearId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    public static IEnumerator RenderGear(string gearId, SpriteRenderer renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Gears/{gearId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    public static IEnumerator RenderResourceIcon(string resourceId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"resourceIcons/{resourceId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    public static IEnumerator RenderResourceIcon(string resourceId, SpriteRenderer spriteRenderer, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"resourceIcons/{resourceId}.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderBuildingIcon(string buildingId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"CityBlock/BuildingImg/{buildingId}.png";
        // print("path building "+ path);

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderElementIcon(string elementId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Common/icon_element_{elementId}.png";
        // print("path building "+ path);

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderStatusFxIcon(string resourceId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Startus FX/{resourceId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static Dictionary<MapPos, T> ToMapPosDict<T>(Dictionary<string, T> dict)
    {
        var rs = new Dictionary<MapPos, T>();
        foreach (var (rawPos, value) in dict)
        {
            rs.Add(MapPos.FromString(rawPos), value);
        }

        return rs;
    }

    public static Dictionary<string, T> ToStringDict<T>(Dictionary<MapPos, T> dict)
    {
        var rs = new Dictionary<string, T>();
        foreach (var (pos, value) in dict)
        {
            rs.Add(pos.ToString(), value);
        }

        return rs;
    }

    public static TValue GetValueOrDefault<TKey, TValue>
        (Dictionary<TKey, TValue> dictionary, TKey key)
    {
        if (dictionary == null) return default;
        TValue ret;
        // Ignore return value
        dictionary.TryGetValue(key, out ret);
        return ret;
    }
    public static T Clone<T>(T source)
    {
        var serialized = JsonConvert.SerializeObject(source);
        return JsonConvert.DeserializeObject<T>(serialized);
    }

    public static T PickFromList<T>(List<T> list)
    {
        return list.Count == 0 ? default : list.ElementAtOrDefault(random.Next(0, list.Count));
    }

    public static T PickFromEnum<T>(Type enumType)
    {
        var values = Enum.GetValues(enumType);
        var random = new Random();
        return (T)values.GetValue(random.Next(values.Length));
    }

    public static List<T> GetSampleFromList<T>(
        List<T> list,
        int elementsCount,
        bool canHaveDuplicated = false)
    {
        var rs = new List<T>();
        if (canHaveDuplicated)
        {
            for (var i = 0; i < elementsCount; i++)
            {
                rs.Add(list.ElementAt(random.Next(0, list.Count)));
            }
        }
        else
        {
            rs = list.OrderBy(arg => Guid.NewGuid()).Take(elementsCount).ToList();
        }
        return rs;
    }
    public static void ResetGameConfig()
    {
        gameConfig = new GameConfig();
    }

    public static string secondTo_h_pString(int second)
    {
        var hours = second / 3600; // Lấy số giờ
        var minutes = (second % 3600) / 60; // Lấy số phút dư sau khi tính giờ
        var seconds = second % 60; // Lấy số giây dư sau khi tính phút

        var hoursText = hours == 0 ? "00" : hours.ToString();
        var minutesText = minutes == 0 ? "00" : minutes.ToString("00");
        var secondsText = seconds == 0 ? "00" : seconds.ToString("00");

        var timeString = string.Format("{0}h:{1}m:{2}s", hoursText, minutesText, secondsText);
        return timeString;
    }

    public static IEnumerator IntervalCoroutine(Action cb, float delay)
    {
        while (true)
        {
            cb?.Invoke();
            yield return new WaitForSeconds(delay);
            Debug.Log("Repeat");
        }
    }



    public static List<ElementType> GetRelateElements(ElementType elementType, bool getConflictElement)
    {
        var result = new List<ElementType>();
        switch (elementType)
        {
            case ElementType.Earth:
                result.Add(getConflictElement ? ElementType.Water : ElementType.Earth);
                break;
            case ElementType.Water:
                result.Add(getConflictElement ? ElementType.Fire : ElementType.Water);
                break;
            case ElementType.Fire:
                result.Add(getConflictElement ? ElementType.Wind : ElementType.Fire);
                break;
            case ElementType.Wind:
                result.Add(getConflictElement ? ElementType.Earth : ElementType.Wind);
                break;
            default:
            case ElementType.None:
                return result;
        }

        return result;
    }

    public static List<ElementType> GetRelateUnitElements(ElementType elementType, bool getConflictElement)
    {
        var result = new List<ElementType>();
        switch (elementType)
        {
            case ElementType.Earth:
                result.Add(getConflictElement ? ElementType.Wind : ElementType.Earth);
                break;
            case ElementType.Water:
                result.Add(getConflictElement ? ElementType.Earth : ElementType.Water);
                break;
            case ElementType.Fire:
                result.Add(getConflictElement ? ElementType.Water : ElementType.Fire);
                break;
            case ElementType.Wind:
                result.Add(getConflictElement ? ElementType.Fire : ElementType.Wind);
                break;
            default:
            case ElementType.None:
                return result;
        }

        return result;
    }

    public static bool HasJson(string path)
    {
        var filePath = Path.Combine(Application.persistentDataPath, path);
        return File.Exists(filePath);
    }

    public static T LoadAdvJson<T>(string path, bool isExternal, bool useJsonConvert, bool shouldReplaceDefault = true)
    {
        var content = "";

        if (isExternal) content = LoadExternalJson(path, shouldReplaceDefault);
        else
        {
            var jsonFile = Resources.Load(path) as TextAsset;
            content = jsonFile.text;
        }

        return useJsonConvert
            ? JsonConvert.DeserializeObject<T>(content)
            //not support JsonProperty
            : JsonUtility.FromJson<T>(content);
    }

    public static string LoadExternalJson(string path, bool shouldReplaceDefault = true)
    {
        var content = "";
        var finalJsonFile = path;
        if (shouldReplaceDefault)
        {
            var jsonFile = Resources.Load(path) as TextAsset;
            content = jsonFile.text;
            finalJsonFile = $"{path.Replace("/", "_")}.json";
        }
        content = readLog(finalJsonFile, content);
        return content;
    }

    public static bool SmartRandom(int percent)
    {
        var result = percent >= random.Next(1, 101);
        return random.Next(2) == 0 ? result : !result;
    }

    private static string GetArg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == name && args.Length > i + 1)
            {
                return args[i + 1];
            }
        }
        return null;
    }
    public static async Task<bool> UpdateXp(string action, Dictionary<string, object> metadata)
    {
        try
        {
            await ServerController.Instance.Rpc.UpdateXp(Common.gameConfig.Session, action, metadata);
            var level = Common.gameConfig.Owner.wallet.level;
            await GQLController.Instance.ReloadOwner();
            if (level != Common.gameConfig.Owner.wallet.level)
            {
                await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
                await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);

                // await GameStorage.GetMyMainHal(true);
                // await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
            }

            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }

        return false;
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

    public static string GetListOfStringInString(List<string> list)
    {
        return string.Join(",", list.ToArray());
    }

    public static DateTime GetFirstDayOfWeek(DateTime date)
    {
        var firstDay = (int)DayOfWeek.Monday;
        var currentDate = (date.DayOfWeek == DayOfWeek.Sunday) ? 7 : (int)date.DayOfWeek;

        var offset = firstDay - currentDate;
        var firstDate = date.AddDays(offset);

        // set time to 0
        var defaultFirstDate = new DateTime(firstDate.Year, firstDate.Month, firstDate.Day, 0, 0, 0);
        return defaultFirstDate;
    }

    public static DateTime GetLastDayOfWeek(DateTime date)
    {
        var lastDate = GetFirstDayOfWeek(date).AddDays(7);

        var defaultLastDate = new DateTime(lastDate.Year, lastDate.Month, lastDate.Day, 0, 0, 0);
        // print("defaultLastDate " + defaultLastDate);
        return defaultLastDate;
    }

    public static void ClearCache()
    {
        Resources.UnloadUnusedAssets();
        GC.Collect();
    }

    public static async Task<PlayerCampaignModeData> GetPlayerData()
    {
        try
        {
            var storageData = await GQLController.Instance.LoadStorage("campaign", "data", Common.gameConfig.Owner.id);
            var playerData = storageData.data.ToObject<PlayerCampaignModeData>();
            return playerData;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }

    public static async Task<RpcResourceOnTask> GetProductEstimateStat(
        string userResourceId,
        string property,
        IEnumerable<string> units)
    {
        RpcResourceOnTask resourceStat = null;

        try
        {
            var rs = await ServerController.Instance.Rpc.EstimateStat(
                Common.gameConfig.Session,
                userResourceId,
                property,
                units
            );

            if (rs != null)
            {
                resourceStat = rs;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return resourceStat;
    }

    public static bool ProductionTaskValid(RpcResource buildingData)
    {
        if (!buildingData.Resources.Any()) return false;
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
        var blueprints = Common.gameConfig.ServerBlueprint.ToList();

        var resource = blueprints.Find(rs => rs.Id.Replace("|", "") == resourceId);

        if (resource == null)
        {
            Debug.Log($"Resource BLUEPRINT with ID {resourceId} not found.");
            return null;
        }
        if (GameSettingsController.Instance.gameSettings.langCode == "en")
        {
            return resource.Name;
        }
        if (string.IsNullOrEmpty(resource.Properties)) return resource.Name;
        var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);

        var itemNameByLang = GameSettingsController.Instance.gameSettings.langCode switch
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

    public static string GetResourceName(string resourceId)
    {
        var resources = Common.gameConfig.ServerResources.ToList();
        var resource = resources.Find(rs => rs.Id == resourceId);

        if (resource == null)
        {
            Debug.Log($"Resource with ID {resourceId} not found.");
            return null;
        }
        if (GameSettingsController.Instance.gameSettings.langCode == "en")
        {
            return resource.Name;
        }
        if (string.IsNullOrEmpty(resource.Properties)) return resource.Name;
        var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);

        var itemNameByLang = GameSettingsController.Instance.gameSettings.langCode switch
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
    public static string GetBuildingName(string buildingId)
    {
        var resources = Common.gameConfig.ServerBuildings.ToList();
        var resource = resources.Find(rs => rs.Id == buildingId);

        if (resource == null)
        {
            Debug.Log($"Resource with ID {buildingId} not found.");
            return null;
        }
        if (GameSettingsController.Instance.gameSettings.langCode == "en")
        {
            return resource.Name;
        }
        if (string.IsNullOrEmpty(resource.Properties)) return resource.Name;
        var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);

        var itemNameByLang = GameSettingsController.Instance.gameSettings.langCode switch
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
    public static string GetBuildingDesc(string buildingId)
    {
        var resources = Common.gameConfig.ServerBuildings.ToList();
        var resource = resources.Find(rs => rs.Id == buildingId);

        if (resource == null)
        {
            Debug.Log($"Resource with ID {buildingId} not found.");
            return null;
        }
        if (string.IsNullOrEmpty(resource.Properties)) return resource.Description;
        var propertiesItem = JsonConvert.DeserializeObject<PropertiesResource>(resource.Properties);

        return GameSettingsController.Instance.gameSettings.langCode switch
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


    public static async void SetSystemLanguage(string langCode)
    {
        print($"SetSystemLanguage {langCode}");

        await UniTask.WaitUntil(() => LocalizationSettings.AvailableLocales.Locales.Count > 0);

        foreach (var item in LocalizationSettings.AvailableLocales.Locales)
        {
            print($"SetSystemLanguage > item: {item}");
            if (item.Identifier.Code != langCode.Trim().ToLower()) continue;
            LocalizationSettings.SelectedLocale = item;
            print($"SetSystemLanguage {langCode}");
            break;
        }
    }

    public static ScreenAspectRatio GetAspectRatio()
    {
        print(Screen.width + "x" + Screen.height);

        var screenRatio = (float)Screen.width / Screen.height;

        const float tabletRatio = 4f / 3f;
        const float standardRatio = 16f / 9f;
        const float wideRatio = 19.5f / 9f;

        if (screenRatio <= tabletRatio + 0.1f)
        {
            return ScreenAspectRatio.iPadRatio4_3;
        }
        else if (screenRatio <= standardRatio + 0.1f)
        {
            return ScreenAspectRatio.StandardRatio16_9;
        }
        // else if ( screenRatio <= wideRatio - 0.1f )
        // {
        //     return ScreenAspectRatio.WideRatio195_9;
        // }
        else
        {
            return ScreenAspectRatio.WideRatio195_9;
        }
    }

    public static bool IsTablet
    {
        get
        {
            var rs = GetAspectRatio() != ScreenAspectRatio.WideRatio195_9;
            Logger.ConditionalInfo("Is tablet?", isTrue: rs);
            return rs;
        }
    }

    public static List<List<int>> GetDeviceResolutions()
    {
        var ratio = Common.GetAspectRatio();
        var orgResolution = Common.gameConfig.OriginalResolution;
        switch (ratio)
        {
            default:
            case ScreenAspectRatio.iPadRatio4_3:
            case ScreenAspectRatio.WideRatio195_9:
            case ScreenAspectRatio.StandardRatio16_9:
                return new List<List<int>>() {
                    new List<int>(){(int)(orgResolution.width * (1024.0f / 1920.0f)), (int)(orgResolution.height * (1024.0f / 1920.0f))},
                    new List<int>(){(int)(orgResolution.width * (1152.0f / 1920.0f)), (int)(orgResolution.height * (1152.0f / 1920.0f))},
                    new List<int>(){(int)(orgResolution.width * (1280.0f / 1920.0f)), (int)(orgResolution.height * (1280.0f / 1920.0f))},
                    new List<int>(){(int)(orgResolution.width * (1366.0f / 1920.0f)), (int)(orgResolution.height * (1366.0f / 1920.0f))},
                    new List<int>(){(int)(orgResolution.width * (1600.0f / 1920.0f)), (int)(orgResolution.height * (1600.0f / 1920.0f))},
                    new List<int>(){orgResolution.width, orgResolution.height},
                };
        }

        return new List<List<int>>() {
            new List<int>(){1024, 576},
            new List<int>(){1152, 648},
            new List<int>(){1280, 720},
            new List<int>(){1366, 768},
            new List<int>(){1600, 900},
            new List<int>(){1920, 1080},
        };
    }

    public static Sprite GetSpriteFromSpriteAtlas(SpriteAtlas spriteAtlas, string spriteName)
    {
        if (spriteAtlas != null && !string.IsNullOrEmpty(spriteName))
        {
            // Get the sprite from the sprite atlas
            Sprite sprite = spriteAtlas.GetSprite(spriteName);

            // Check if the sprite is found
            if (sprite != null)
            {
                // Use the sprite (e.g., assign it to a SpriteRenderer)
                // print($"sprite getted {sprite.name}");
                return sprite;
            }
            else
            {
                Debug.LogWarning("Sprite not found in the sprite atlas: " + spriteName);
            }
        }
        else
        {
            Debug.LogWarning("Sprite atlas or sprite name is not assigned.");
        }

        return null;
    }

    public static bool CompareColor(Color color1, Color color2)
    {
        return color1.r == color2.r && color1.g == color2.g &&
                               color1.b == color2.b && color1.a == color2.a;
    }

    // Fix gameObject or Tutorial scale by canvas (tablet)
    public static void FixObjectScaleByCanvas(Canvas canvas, List<GameObject> objectsToScale)
    {
        var canvasScaler = canvas.GetComponent<CanvasScaler>();
        var knownX = new List<float> { 0.35f, 0.5f, 0.7f };
        var knownY = new List<float> { 0.8436202773f, 0.7843243614f, 0.7116951001f };
        var x = canvasScaler.matchWidthOrHeight;
        var result = 0.0f;
        var n = knownX.Count;

        for (var i = 0; i < n; i++)
        {
            var term = knownY[i];
            for (var j = 0; j < n; j++)
            {
                if (j != i)
                {
                    term = term * (x - knownX[j]) / (knownX[i] - knownX[j]);
                }
            }
            result += term;
        }

        foreach (var obj in objectsToScale)
        {
            obj.transform.localScale = new Vector3(result, result, result);
        }
    }

    public static Dictionary<string, int> GetSettingsBasedOnDevice()
    {
        var systemMemorySize = SystemInfo.systemMemorySize;
        var processorCount = SystemInfo.processorCount;
        var processorType = SystemInfo.processorType;

        Debug.Log($"System Memory: {systemMemorySize} MB");
        Debug.Log($"Processor Count: {processorCount}");
        Debug.Log($"Processor Type: {processorType}");

        var deviceSettings = new Dictionary<string, int>();

        // Determine frame rate and resolution based on RAM and CPU
        if (systemMemorySize >= 8000 && processorCount >= 8)
        {
            // High-end device
            deviceSettings["max_frame_rate"] = 60;
            // QHD resolution
            deviceSettings["max_width"] = 2560;
            deviceSettings["max_height"] = 1440;
            deviceSettings["graphic"] = 1; //best
        }
        else if (systemMemorySize >= 6000 && processorCount >= 6)
        {
            // Upper mid-range device
            // High-end device
            deviceSettings["max_frame_rate"] = 60;
            // Full HD resolution
            deviceSettings["max_width"] = 1920;
            deviceSettings["max_height"] = 1080;
            deviceSettings["graphic"] = 1; //best
        }
        else if (systemMemorySize >= 4000 && processorCount >= 4)
        {
            // Mid-range device
            deviceSettings["max_frame_rate"] = 40;
            // QHD resolution
            deviceSettings["max_width"] = 1280;
            deviceSettings["max_height"] = 720;
            deviceSettings["graphic"] = 0; //normal
        }
        else
        {
            // Low-end device
            deviceSettings["max_frame_rate"] = 30;
            // FWVGA resolution
            deviceSettings["max_width"] = 854;
            deviceSettings["max_height"] = 480;
            deviceSettings["graphic"] = 0; //normal
        }

        print(Common.objectToJson(deviceSettings));

        return deviceSettings;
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
            var status = Common.unitInfoData.status.FirstOrDefault(s => s.id == statusId);
            if (status == null) continue;

            statusFxs.Add(status);
        }
        // Status FX -2 : <status: 48, (pB)>
        var statusFxMatches2 = Regex.Matches(text, statusFxRegex2);
        foreach (RegexMatch match in statusFxMatches2)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = Common.unitInfoData.status.FirstOrDefault(s => s.id == statusId);
            if (status == null) continue;

            statusFxs.Add(status);
        }
        return statusFxs;
    }

    private GameObject modalNotiInternet = null;
    public static async Task<bool> RetryConnectInternet(GameScenes scene, Action actionOk = null, bool isShowModal = false)
    {
        Debug.LogWarning("CHECK CONNECT INTERNET");
        if (!await CheckInternetConnectionAsync())
        {

            ModalController.Instance.ShowAlert(LanguageKeys.LoginDialogErrorSessionExpiredTitle.Text(),
                LanguageKeys.ErrorNoInternet.Text(), okText: LanguageKeys.CommonOkBtn.Text(), onOk:
                async () =>
                {

                    await GQLController.Instance.Logout(ClearDataLogin: false);
                    UnityThread.executeInLateUpdate(() => LoadScene(GameScenes.SplashScene, onAfterLoad: () =>
                    {
                        actionOk?.Invoke();
                    }));


                }, shouldAnimate: false);
            return true;
        }

        return false;
    }
    public static TypeRune GetTypeRune(string idRune)
    {
        if (string.IsNullOrEmpty(idRune))
        {
            throw new ArgumentException("Invalid input");
        }

        string prefix = idRune.Substring(0, 2).ToUpper(); // Lấy hai ký tự đầu tiên và chuyển thành chữ hoa

        switch (prefix)
        {
            case "HC":
                return TypeRune.TerrainShard;
            case "UC":
                return TypeRune.UnitShard;
            default:
                throw new ArgumentException("Unknown type rune prefix");
        }
    }
    public static bool IsRunningOnPC()
    {
        return Application.platform == RuntimePlatform.WindowsPlayer ||
               Application.platform == RuntimePlatform.OSXPlayer ||
               Application.platform == RuntimePlatform.LinuxPlayer ||
               Application.platform == RuntimePlatform.WindowsEditor; // Bao gồm khi chạy trong Unity Editor trên PC
    }

    #region Init load prefab from addressable

 
    /// <summary>
    /// Tải một Addressable prefab và gọi lại khi hoàn thành.
    /// </summary>
    /// <param name="modalReference">AssetReference của modal</param>
    /// <param name="onLoaded">Hàm callback được gọi khi asset tải thành công</param>
    public static void LoadObject(AssetReference modalReference, System.Action<GameObject> onLoaded)
    {
        modalReference.LoadAssetAsync<GameObject>().Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                onLoaded?.Invoke(handle.Result);
                Debug.Log($"{modalReference.RuntimeKey} loaded successfully.");
            }
            else
            {
                Debug.LogError($"Failed to load {modalReference.RuntimeKey}.");
            }
        };
    }
    public static void ReleaseObject(AssetReference modalReference)
    {
        if (modalReference != null)
        {
            modalReference.ReleaseAsset();       // Giải phóng tài nguyên
            Debug.Log($"{modalReference.RuntimeKey} released successfully.");
        }
    }
    #endregion
    #region Sorting algorithms
    public static class Sorting
    { 
        // Swap function
        private static void Swap<T>(IList<T> arr, int i, int j) 
        {
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        
        #region Quick sort
        private static int Partition<T>(IList<T> arr, int low, int high, Func<T, T, bool> compare) 
        {
            T pivot = arr[high];
    
            // Index of smaller element and indicates the right position of pivot found so far
            int i = low - 1;

            // Traverse arr[low..high] and move all smaller elements to the left side
            for (int j = low; j <= high - 1; j++) {
                if (compare(arr[j], pivot)) {
                    i++;
                    Swap(arr, i, j);
                }
            }
    
            // Move pivot after smaller elements and return its position
            Swap(arr, i + 1, high);  
            return i + 1;
        }

        // The QuickSort function implementation
        public static void QuickSort<T>(IList<T> arr, int low, int high, Func<T, T, bool> compare)
        {
            if (low >= high) return;

            // pi is the partition return index of pivot
            int pi = Partition(arr, low, high, compare);

            QuickSort(arr, low, pi - 1, compare);
            QuickSort(arr, pi + 1, high, compare);
        }
        #endregion
    }
    #endregion

    #region Parse
    public static AttackActionType ParseAttackIndex(int attackIndex)
    {
        // Kiểm tra nếu attackIndex nằm trong phạm vi hợp lệ của enum
        if (Enum.IsDefined(typeof(AttackActionType), attackIndex))
        {
            return (AttackActionType)attackIndex;
        }
        else
        {
            // Trường hợp không hợp lệ, trả về giá trị mặc định (ví dụ: Normal)
            Debug.LogWarning($"Attack index {attackIndex} không hợp lệ! Trả về mặc định: Normal");
            return AttackActionType.Normal;
        }
    }

    

    #endregion
}

#region CUSTOM CLASSES

public class ReturnSet
{
    public bool result;
    public object data = null;

    public ReturnSet(bool rs, object dt)
    {
        result = rs;
        data = dt;
    }

    public ReturnSet(bool rs)
    {
        result = rs;
    }

    public static ReturnSet falseResult()
    {
        return new ReturnSet(false);
    }

    public static ReturnSet trueResult()
    {
        return new ReturnSet(true);
    }
}


public static class MyExtensions
{
    public static T Clone<T>(this T source)
    {
        var serialized = JsonConvert.SerializeObject(source);
        return JsonConvert.DeserializeObject<T>(serialized);
    }
    public static int Pow(this int bas, int exp)
    {
        return Enumerable
            .Repeat(bas, exp)
            .Aggregate(1, (a, b) => a * b);
    }
    public static void ScrollToTop(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 1);
    }

    public static bool IsAtStart(this ScrollRect scrollRect)
    {
        return scrollRect.horizontalNormalizedPosition <= 0.01f;
    }
    public static bool IsAtEnd(this ScrollRect scrollRect)
    {
        return scrollRect.horizontalNormalizedPosition >= 0.99f;
    }
    public static bool IsAtTop(this ScrollRect scrollRect)
    {
        return scrollRect.verticalNormalizedPosition <= 0.01f;
    }
    public static bool IsAtBottom(this ScrollRect scrollRect)
    {
        return scrollRect.verticalNormalizedPosition >= 0.99f;
    }
    public static void ScrollToStart(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 0);
    }
    public static void ScrollToEnd(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(1, 0);
    }
    public static void ScrollToBottom(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 0);
    }
    public static void ScrollToTarget(
        this ScrollRect scrollRect,
        RectTransform contentPanel,
        RectTransform targetItem
    )
    {
        if (scrollRect.horizontal)
        {
            // Calculate the normalized position of the target item
            var contentWidth = contentPanel.rect.width;
            var targetPositionX = targetItem.localPosition.x; // Assuming left to right scrolling
            var viewportWidth = scrollRect.viewport.rect.width;
            var targetNormalizedPositionHorizontal = (targetPositionX - viewportWidth / 2) / (contentWidth - viewportWidth);

            // Clamp between 0 and 1
            targetNormalizedPositionHorizontal = Mathf.Clamp01(targetNormalizedPositionHorizontal);

            // Scroll to the target item
            scrollRect.horizontalNormalizedPosition = targetNormalizedPositionHorizontal;

            return;
        }

        if (scrollRect.vertical)
        {
            // Calculate the normalized position of the target item
            var contentHeight = contentPanel.rect.height;
            var targetPositionY = -(targetItem.localPosition.y); // Assuming top to bottom scrolling
            var viewportHeight = scrollRect.viewport.rect.height;
            var targetNormalizedPositionVertical = (targetPositionY - viewportHeight / 2) / (contentHeight - viewportHeight);

            // Clamp between 0 and 1
            targetNormalizedPositionVertical = Mathf.Clamp01(targetNormalizedPositionVertical);

            // Scroll to the target item
            scrollRect.verticalNormalizedPosition = 1 - targetNormalizedPositionVertical; // Invert if necessary depending on your setup

            return;
        }
    }
    public static int GetIdType(this string id)
    {
        // Use regular expression to extract numbers
        string result = Regex.Replace(id, "[^0-9]", "");

        // Convert the result to an integer
        if (int.TryParse(result, out int number))
        {
            return number;
        }
        return -1;
    }
    public static string ToFormattedItemDescription(this string text, Dictionary<string, string> replaceKeys, string localeKey = "en")
    {
        try
        {
            return text.ToFormattedItemDescription(false, replaceKeys, localeKey).Item1;
        }
        catch (Exception)
        {
            return text.ToFormattedItemDescription(false, replaceKeys).Item1;
        }
    }

    public static (string, Dictionary<string, object>) ToFormattedItemDescription(
        this string text,
        bool returnData = false,
        Dictionary<string, string> replaceKeys = null,
        string localeKey = "en")
    {
        const string statusFxRegex = @"<status: (.*?), (.*?)>";
        const string troopRegex = @"<troop: (.*?)>";
        const string statusFx2Regex = @"<status: (.*?)>";
        const string highlightTextRegex = @"\*([^*]+)\*";
        const string resourceRegex = @"<resource:\s*(\d+)\s*>";
        const string potionRegex = @"<potion:\s*(\d+)\s*>";
        var highlightedColor = GameConfig.HIGHLIGHT_COLOR;

        var statusFxs = new List<UnitStatus>();
        var resources = new List<ResourceDB>();
        var potions = new List<PotionData>();

        // Replacing custom keys
        if(replaceKeys != null){
         foreach (var (var, value) in replaceKeys)
         {
            text = text.Replace($"({var})", value);
         }
        }

        // Replacing custom pattern
        // troop
        var troopMatches = Regex.Matches(text, troopRegex);
        foreach (RegexMatch match in troopMatches)
        {
            var unitId = match.Groups[1].ToString().ToId("T");
            var unit = Common.unitInfoData.unitEnemyTroop.FirstOrDefault(u => u.id == unitId);
            if (unit == null) continue;

            text = text.Replace(match.Value, $"<color={highlightedColor}>{unit.LocaleData[localeKey].name}</color>");
        }
        var statusFx2Matches = Regex.Matches(text, statusFx2Regex);
        foreach (RegexMatch match in statusFx2Matches)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = Common.unitInfoData.status.FirstOrDefault(s => s.id == statusId);
            if (status == null) continue;

            statusFxs.Add(status);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{status.LocaleData[localeKey].name}</color>");
        }
        // Status FX
        var statusFxMatches = Regex.Matches(text, statusFxRegex);
        foreach (RegexMatch match in statusFxMatches)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = Common.unitInfoData.status.FirstOrDefault(s => s.id == statusId);
            if (status == null) continue;

            statusFxs.Add(status);
            var textTurn = localeKey switch
            {
                "en" => "Turns",
                "es" => "Turnos",
                "fr" => "Tours",
                "ru" => "Ходы",
                "vi" => "Lượt",
                "zh" => "回合",
                
                _ => "Turns"
            };
            text = text.Replace(match.Value, $"<color={highlightedColor}>{status.LocaleData[localeKey].name}</color> ({match.Groups[2].Value} {textTurn})");
        }

        // Resource
        var resourceMatches = Regex.Matches(text, resourceRegex);
        foreach (RegexMatch match in resourceMatches)
        {
            var resource = Common.gameConfig.Resources.FirstOrDefault(s => s.id == match.Groups[1].ToString().ToId("R"));
            if (resource == null) continue;

            resources.Add(resource);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{Common.GetResourceName(resource.id)}</color>");
        }

        // Potion
        var potionMatches = Regex.Matches(text, potionRegex);
        foreach (RegexMatch match in potionMatches)
        {
            var potion = Common.gameConfig.RougelikeItems.Potions.FirstOrDefault(s => s.id == match.Groups[1].ToString().ToId("RP"));
            if (potion == null) continue;

            potions.Add(potion);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{potion.LocaleData[localeKey].name}</color>");
        }

        return (Regex.Replace(text, highlightTextRegex, $"<color={highlightedColor}>$1</color>"), new Dictionary<string, object>()
        {
            {"statusFxs", statusFxs},
            {"resources", resources},
            {"potions", potions}
        });
    }

    public static string ToId(this string numberAsString, string prefix = "?")
    {
        return int.TryParse(numberAsString, out int number)
            ? $"{prefix}-{number:D2}"
            : null;
    }

    public static T ToObject<T>(this object obj)
    {
        if (obj == null) return default(T);
        return JsonConvert.DeserializeObject<T>(obj.ToString());
    }
    public static float ToFloat(this object obj, float defaultValue = 0)
    {
        if (float.TryParse(obj.ToString(), out float floatValue))
        {
            // Parsing successful, floatValue now contains the float value
            return floatValue;
        }
        else
        {
            // Parsing failed, use a default value
            return defaultValue;
        }
    }

    public static int ToInt(this object obj, int defaultValue = 0)
    {
        if (int.TryParse(obj.ToString(), out int intValue))
        {
            // Parsing successful, intValue now contains the float value
            return intValue;
        }
        else
        {
            // Parsing failed, use a default value
            return defaultValue;
        }
    }

    public static List<T> FindDifference<T>(this List<T> list1, List<T> list2, Func<T, T, bool> equalPredecate)
    {
        return list1.FindAll(el1 => !list2.Any(el2 => equalPredecate(el1, el2)));
    }
    public static string ToValidFileName(this string fileName) => Path.GetInvalidFileNameChars().Aggregate(fileName, (f, c) => f.Replace(c, '_'));
    public static void ChangeShader(this SkeletonAnimation skeletonAnimation, Shader shader)
    {
        var originalMaterials = new List<Material>();
        if (skeletonAnimation.CustomMaterialOverride.Count == 0)
        {
            var atlasAssets = skeletonAnimation.GetComponent<SkeletonRenderer>().skeletonDataAsset.atlasAssets;
            for (var i = 0; i < atlasAssets.Length; i++)
            {
                foreach (var atlasMaterial in atlasAssets[i].Materials)
                {
                    skeletonAnimation.CustomMaterialOverride.Add(atlasMaterial, atlasMaterial);
                    originalMaterials.Add(atlasMaterial);
                }
            }
        }
        else
        {
            foreach (var kvp in skeletonAnimation.CustomMaterialOverride)
            {
                originalMaterials.Add(kvp.Key);
            }
        }
        for (var i = 0; i < originalMaterials.Count; i++)
        {
            skeletonAnimation.CustomMaterialOverride[originalMaterials[i]] = new Material(originalMaterials[i]) { shader = shader };
        }
    }

    public static bool IsNumber(this string str)
    {
        int i;
        return int.TryParse(str, out i);
    }
    public static TValue GetValueOrDefault<TKey, TValue>
        (this Dictionary<TKey, TValue> dictionary, TKey key)
    {
        if (dictionary == null) return default;
        if (key == null) return default;
        // Ignore return value
        dictionary.TryGetValue(key, out var ret);
        return ret;
    }

    public static GameObject FindGameObject(this Transform transform, string objectName)
    {
        for (var i = 0; i < transform.childCount; i++)
        {
            var obj = transform.GetChild(i);
            if (obj.name != objectName) continue;
            return obj.gameObject;
        }

        return null;
    }

    public static List<GameObject> FindGameObjects(this Transform transform, string objectName)
    {
        var result = new List<GameObject>();
        for (var i = 0; i < transform.childCount; i++)
        {
            var obj = transform.GetChild(i);
            if (obj.name != objectName) continue;
            result.Add(obj.gameObject);
        }

        return result;
    }

    public static void MakeACopy(this RawImage obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static void MakeACopy(this SpriteRenderer obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static void MakeACopy(this MeshRenderer obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static string RemoveSpecialCharacters(this string str)
    {
        var sb = new StringBuilder();
        foreach (var c in str)
        {
            if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_')
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    public static void SetLayerRecursively(this GameObject go, int layerNumber, int? excludedLayerNumber = null)
    {
        foreach (var trans in go.GetComponentsInChildren<Transform>(true))
        {
            if (excludedLayerNumber == trans.gameObject.layer) continue;
            trans.gameObject.layer = layerNumber;
        }
    }

    public static string Truncate(this string value, int maxChars)
    {
        return value.Length <= maxChars ? value : value.Substring(0, maxChars) + "...";
    }
    public static void ForceAdd<T1, T2>(
        this Dictionary<T1, T2> dictionary,
        T1 key,
        T2 value,
        bool shouldReplace = false)
    {
        if (dictionary.ContainsKey(key))
        {
            if (shouldReplace) dictionary[key] = value;
            return;
        }
        dictionary.Add(key, value);
    }
    public static void ForceRemove<T1, T2>(this Dictionary<T1, T2> dictionary, T1 key)
    {
        if (!dictionary.ContainsKey(key)) return;
        dictionary.Remove(key);
    }

    public static void ForceRemove<T>(this List<T> list, T element)
    {
        if (list.IndexOf(element) < 0) return;
        list.Remove(element);
    }

    public static void ForceAdd<T>(this List<T> list, T element)
    {
        if (list.IndexOf(element) > -1) return;
        list.Add(element);
    }

    public static void MoveItem<T>(this List<T> list, int oldIndex, int newIndex)
    {
        if (list == null || oldIndex < 0 || oldIndex >= list.Count || newIndex < 0 || newIndex >= list.Count)
        {
            return;
        }
        T item = list[oldIndex];
        list.RemoveAt(oldIndex);
        list.Insert(newIndex, item);
    }


    public static int AddLayerToLayerMask(this int layerMask, int layer)
    {
        return layerMask | 1 << layer;
    }

    public static int RemoveLayerFromLayerMask(this int layerMask, int layer)
    {
        return layerMask & ~(1 << layer);
    }

    public static void AddLayerToCullingMask(this Camera camera, int layer)
    {
        camera.cullingMask |= 1 << layer;
    }

    public static void RemoveLayerFromCullingMask(this Camera camera, int layer)
    {
        camera.cullingMask &= ~(1 << layer);
    }

    public static string Text(this LanguageKeys key, object[] parameters = null)
    {
        return LocalizationManager.GetLocalizedString(key, parameters: parameters);
    }
    public enum AnchorPreset
    {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        BottomLeft, BottomCenter, BottomRight,
        StretchTop, StretchMiddle, StretchBottom,
        StretchLeft, StretchCenter, StretchRight,
        StretchAll
    }

    public static void SetAnchorPreset(this RectTransform rectTransform, AnchorPreset preset)
    {
        switch (preset)
        {
            case AnchorPreset.TopLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 1), new Vector2(0, 1));
                break;
            case AnchorPreset.TopCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                break;
            case AnchorPreset.TopRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 1), new Vector2(1, 1));
                break;
            case AnchorPreset.MiddleLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f));
                break;
            case AnchorPreset.MiddleCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                break;
            case AnchorPreset.MiddleRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f));
                break;
            case AnchorPreset.BottomLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(0, 0));
                break;
            case AnchorPreset.BottomCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0));
                break;
            case AnchorPreset.BottomRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0), new Vector2(1, 0));
                break;
            case AnchorPreset.StretchTop:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 1), new Vector2(1, 1));
                break;
            case AnchorPreset.StretchMiddle:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f));
                break;
            case AnchorPreset.StretchBottom:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(1, 0));
                break;
            case AnchorPreset.StretchLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(0, 1));
                break;
            case AnchorPreset.StretchCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1));
                break;
            case AnchorPreset.StretchRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0), new Vector2(1, 1));
                break;
            case AnchorPreset.StretchAll:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(1, 1));
                break;
            default:
                Debug.LogWarning("Preset not implemented");
                break;
        }
    }

    private static void SetAnchorsAndPivot(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = anchorMin; // Set pivot to match the anchor for simplicity
    }

    public static IEnumerable<T> Replace<T>(this IEnumerable<T> enumerable, int index, T value)
    {
        int current = 0;
        foreach (var item in enumerable)
        {
            yield return current == index ? value : item;
            current++;
        }
    }
   
}

#endregion


