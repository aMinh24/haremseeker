using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Game;
using Newtonsoft.Json;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;
using Color = UnityEngine.Color;

public enum ActionType
{
    BasicAtk = 0,
    Idle = 1,
    Heal = 2,
    Special = 3,
    CounterAttack = 4,
    Protector = 5
}

public enum AttackType
{
    [EnumMember(Value = "single")]
    Single,
    [EnumMember(Value = "aoe")]
    Aoe,
    [EnumMember(Value = "mixed")]
    Mixed
}

[Serializable]
public class UnitInfoData
{
    [JsonIgnore] public UnitInfo[] unitEnemyTroop;
    
    public UnitInfo[] unit;
    public UnitInfo[] enemy;
    public UnitInfo[] troop;
    
    public UnitSkill[] unitSkills;
    public UnitStatus[] status;
    public GearUpgrade[] gearUpgrades;
}

[Serializable]
public class UnitInfo
{
    public string id;
    public float height = 1;
    [JsonProperty("rougelike_height")]public float rougelikeHeight = 1;

    public string name;

    [JsonProperty("name_es")] public string nameEs;
    [JsonProperty("name_fr")] public string nameFr;
    [JsonProperty("name_ru")] public string nameRu;
    [JsonProperty("name_vi")] public string nameVi;
    [JsonProperty("name_zh")] public string nameZh;
    public int type = 0;
    public ElementType element;
    [JsonProperty("is_boss")] public bool isBoss = false;
    public ActionType action = ActionType.BasicAtk;
    [JsonProperty("atk_type")] public AttackType attackType = AttackType.Single;
    public int atk;
    public int hp;
    public int spd;
    public int eql;
    public string desc = "";
    [JsonProperty("desc_vi")] public string descVi = "";
    public string icon;
    public List<string> skills = new List<string>();
    public List<string> items = new List<string>();
    public List<string> gears = new List<string>();
    [JsonProperty("skeleton_asset_uri")] public string skeletonAssetUri;
    public string story = "";
    [JsonProperty("story_vi")] public string storyVi = "";
    public string note = null;
    [JsonProperty("behavior_eng")] public string behaviorEng;
    [JsonProperty("behavior_vie")] public string behaviorVi;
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

    
    public Dictionary<string, int> liveStat(PublicStorage customStorage = null, bool forceLevel0 = false, List<UnitEquipmentData> customEquipments = null)
    {
        var result = new Dictionary<string, int> {
            {"atk", atk},
            {"hp", hp},
            {"spd", spd },
            {"eql", eql},
        };
        Logger.Info("liveStat", $"base stat = {JsonConvert.SerializeObject(result)}");

        if (customStorage is null)
        {
            var gameGears = Common.gameConfig?.GameStorage?.Gears;
            if (gears == null || gameGears == null) return result;
            foreach (var gearId in gears)
            {
                var gearResourceShard = gameGears.FirstOrDefault(x => x != null && x.Id == gearId);
                if (gearResourceShard == null || string.IsNullOrEmpty(gearResourceShard.Properties)) continue;
                
                var gear = Common.jsonToObject<UnitGear>(gearResourceShard.Properties);
                if (gear == null || string.IsNullOrEmpty(gear.mainstat)) continue;
                var level = forceLevel0 ? 0 : GameStorage.GetEquipmentLevel(id, gearId, customEquipments);
                var key = gear.mainstat.ToLower().Replace("maxhp", "hp").Replace("rf", "eql");
                var value = (level <= 0 || gear.levels == null || gear.levels.Count == 0)
                    ? 0
                    : gear.levels[Math.Min(level - 1, gear.levels.Count - 1)];
                Logger.Info("liveStat", $"id = {gearId} (level = {level}, value = {value}, data = {JsonConvert.SerializeObject(gear)})");
                if (result.ContainsKey(key))
                {
                    result[key] += value;
                }
            }
        }
        else
        {
            var data = customStorage.unitLiveStats?.FirstOrDefault(x => x != null && x.id == id);
            if (data != null)
            {
                result["atk"] = data.atk;
                result["hp"] = data.hp;
                result["spd"] = data.spd;
                result["eql"] = data.eql;
            }
            Logger.Info("liveStat", $"custom storage = {JsonConvert.SerializeObject(data)}");

        }
        Logger.Info("liveStat", $"final stat = {JsonConvert.SerializeObject(result)}");

        return result;
    }

    public Dictionary<string, int> liveStat2(UnitConfig unitConfig)
    {
        return liveStat2(unitConfig?.resource?.Id);
    }
    public Dictionary<string, int> liveStat2(string userResourceId, PublicStorage customStorage = null)
    {
        Common.print($"liveStat2 {userResourceId}");
        
        var result = new Dictionary<string, int> {
            {"atk", atk},
            {"hp", hp},
            {"spd", spd },
            {"eql", eql},
        };
        Logger.Info("liveStat2", $"base stat = {JsonConvert.SerializeObject(result)}");

        if (customStorage is null)
        {
            var gameGears = Common.gameConfig?.GameStorage?.Gears;
            if (string.IsNullOrEmpty(userResourceId) || gears == null || gameGears == null) return result;
            foreach (var gearId in gears)
            {
                var gearResourceShard = gameGears.FirstOrDefault(x => x != null && x.Id == gearId);
                if (gearResourceShard == null || string.IsNullOrEmpty(gearResourceShard.Properties)) continue;
                var gear = Common.jsonToObject<UnitGear>(gearResourceShard.Properties);
                if (gear == null || string.IsNullOrEmpty(gear.mainstat)) continue;
                var key = gear.mainstat.ToLower().Replace("maxhp", "hp").Replace("rf", "eql");
                var level = GameStorage.GetEquipmentLevel2(userResourceId, gearId);
                var value = (level <= 0 || gear.levels == null || gear.levels.Count == 0)
                    ? 0
                    : gear.levels[Math.Min(level - 1, gear.levels.Count - 1)];
                Logger.Info("liveStat2", $"id = {gearId} (level = {level}, value = {value}, data = {JsonConvert.SerializeObject(gear)})");
                if (result.ContainsKey(key))
                {
                    result[key] += value;
                }
            }
        }
        else
        {
            var data = customStorage.unitLiveStats?.FirstOrDefault(x => x != null && x.userResourceId == userResourceId);
            if (data is null) return result;
            result["atk"] = data.atk;
            result["hp"] = data.hp;
            result["spd"] = data.spd;
            result["eql"] = data.eql;
            Logger.Info("liveStat2", $"custom storage = {JsonConvert.SerializeObject(data)}");
        }

        Logger.Info("liveStat2", $"final stat = {JsonConvert.SerializeObject(result)}");
        return result;
    }
    
    public Dictionary<string, int> liveStat3(string userResourceId, List<RpcGearLevel> gearLevels)
    {
        Common.print($"liveStat3 {userResourceId}");
        
        var result = new Dictionary<string, int> {
            {"atk", atk},
            {"hp", hp},
            {"spd", spd },
            {"eql", eql},
        };

        var gameGears3 = Common.gameConfig?.GameStorage?.Gears;
        if (gearLevels == null || gameGears3 == null) return result;
        foreach (var item in gearLevels.Where(x => x != null && x.Id == userResourceId))
        {
            var gearResourceShard = gameGears3.FirstOrDefault(x => x != null && x.Id == item.GearId);
            if (gearResourceShard is null || string.IsNullOrEmpty(gearResourceShard.Properties)) continue;
            var gear = Common.jsonToObject<UnitGear>(gearResourceShard.Properties);
            if (gear == null || string.IsNullOrEmpty(gear.mainstat) || gear.levels == null || gear.levels.Count == 0) continue;
            var key = gear.mainstat.ToLower().Replace("maxhp", "hp").Replace("rf", "eql");
            if (result.ContainsKey(key))
            {
                result[key] += gear.levels[Math.Clamp(item.Level - 1, 0, gear.levels.Count - 1)];
            }
        }

        Logger.Info("liveStat3", $"final stat = {JsonConvert.SerializeObject(result)}");
        return result;
    }
    
    
}

public enum BonusType {
    Set,
    Add
}

[Serializable]
public class UnitBonusStatData {
    public BonusType type = BonusType.Add;
    public int MaxHP = 0;
    public int Atk = 0;
    public int Spd = 0;
}

[Serializable]
public class UnitLiveData
{
    public int LiveHP = 0;
public int LiveBLK = 0;
public int OriginalATK = 0;
    public int OriginalHP = 0;
    public int OriginalSPD = 0;
    public int ATK = 0;
    public int MaxHP = 0;
    public int SPD = 0;
    public int RecoverHP = 0; //hp recover before each action phase
    public int MaxBLK = 0; //max total block that will apply to unit before action phase
    public int TerrainBLK = 0; //block calculate by arrow cell terrain
    public int DMG = 0; //damage get while being attacked
    public float PercentHP = 0;
    public int CRI = 0; //critical chance
    public int EVADE = 0; //chance to miss a attack
    public string note;

}


[Serializable]
public class UnitStatus
{
    public string id;
    public UnitStatusFXs type;
    public string name;
    public bool buff;
    [JsonProperty("stack")] public bool stackable;
    public bool timeout;
    public string desc = "???";
    [JsonProperty("desc_es")] public string descEs = "???";
    [JsonProperty("desc_fr")] public string descFr = "???";
    [JsonProperty("desc_ru")] public string descRu = "???";
    [JsonProperty("desc_vi")] public string descVi = "???";
    [JsonProperty("desc_zh")] public string descZh = "???";
    public string techDesc;

    public Dictionary<string, DisplayData> LocaleData = new();
    [JsonProperty("name_es")] public string nameEs;
    [JsonProperty("name_fr")] public string nameFr;
    [JsonProperty("name_ru")] public string nameRu;
    [JsonProperty("name_vi")] public string nameVi;
    [JsonProperty("name_zh")] public string nameZh;

    public DisplayData LocaleDisplayData
    {
        get
        {
            var langCode = GameSettingsController.Instance.gameSettings.langCode;
            return LocaleData.TryGetValue(langCode, out var data) ? data : LocaleData["en"];
        }
    }
}


public enum SkillType {
    Star, Moon, Sun
}
[Serializable]
public class UnitSkill
{
    public string id;
    public string name;
    public UnitSkillType type;
    public int slot;
    public bool active;
    [JsonProperty(PropertyName = "trigger_on_init")]
    public bool OnlyTriggerOnInit = false;
    [JsonProperty(PropertyName = "trigger_on_condition")]
    public bool OnlyTriggerOnCondition = false;
    public string desc = "???";
    [JsonProperty("desc_es")] public string descEs = "???";
    [JsonProperty("desc_fr")] public string descFr = "???";
    [JsonProperty("desc_ru")] public string descRu = "???";
    [JsonProperty("desc_vi")] public string descVi = "???";
    [JsonProperty("desc_zh")] public string descZh = "???";
    public string icon;
    public List<int> pAOE = new List<int>();
    public int pA1;
    public int pB1;
    public int pC1;
    
   	public Dictionary<string, DisplayData> LocaleData = new();
    [JsonProperty("name_es")] public string nameEs;
    [JsonProperty("name_fr")] public string nameFr;
    [JsonProperty("name_ru")] public string nameRu;
    [JsonProperty("name_vi")] public string nameVi;
    [JsonProperty("name_zh")] public string nameZh;

    public DisplayData LocaleDisplayData
    {
        get
        {
            if (GameSettingsController.Instance?.gameSettings?.langCode == null)
            {
                LocaleData.ForceAdd("en",new DisplayData{name = "abc",desc = "abc",story = "abc"});
                return LocaleData["en"];
            }

            try
            {
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
            catch (Exception e)
            {
                return LocaleData["en"];
            }
        }
    }


}


[Serializable]
public class UnitGear
{
    public string id;
    public string name;
    [JsonProperty(PropertyName = "name_vi")]
    public string nameVi;
    public string slot;
    public string mainstat;
    public List<int> levels = new List<int>();
    public int max_level;
    
    [JsonIgnore] public Dictionary<string, DisplayData> LocaleData = new();

    public DisplayData LocaleDisplayData
    {
        get
        {
            if (LocaleData.ContainsKey(GameSettingsController.Instance.gameSettings.langCode))
            {
                return LocaleData[GameSettingsController.Instance.gameSettings.langCode];
            }
            else
            {
                return new();
            }
        }
    }
}


[Serializable]
public class GearUpgrade
{
    public int level;
    public int goldUpgradeChance;
    public int goldCost;
    public int crystalUpgradeChance;
    public int crystalCost;
    public int ironCost;
    public string desc;
}
public class PropertiesResource
{
    public string description_vi { get; set; }
    public string description_fr { get; set; }
    public string description_es { get; set; }
    public string description_ru { get; set; }
    public string description_zh { get; set; }
    public string name_vi { get; set; }
    public string name_fr { get; set; }
    public string name_es { get; set; }
    public string name_ru { get; set; }
    public string name_zh { get; set; }

    public string uuid { get; set; }
}
