using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;

public enum CampaignRank
{
    S, // 3 alive & hp >= 80%
    A, // 3 alive & hp >= 50%
    B, // 3 alive & hp < 50%
    C, // 2 alive
    D, // 1 alive
    F, // 0 alive
}
public enum CampaignStageMode {
    Easy, Normal, Hard
}

[Serializable]
public class Enemy
{
    public string ingameId;
    public ElementType elemental;
    public bool isBoss;
    public string name;
    public int level;
    public string story;

    public Enemy(string ingameId, ElementType elemental, bool isBoss = false, string name = "Unnamed enemy", int level = 20, string story = "")
    {
        this.ingameId = ingameId;
        this.elemental = elemental;
        this.isBoss = isBoss;
        this.name = name;
        this.level = level;
        this.story = story;

    }
}

[Serializable]
public class CampaignStageV2
{
    public string id;
    public string name = null;
    [JsonProperty("boss")]
    public string bossId = null;
    [JsonProperty("enemies")]
    public List<string> enemyIds = new List<string>();
    [JsonProperty("map")]
    public int mapIndex = 0;
    public Dictionary<CampaignStageMode, CampaignStageModeData> mode = null;
    public CampaignStageBattleScript script = null;
    
    public Dictionary<string, DisplayData> LocaleData = new();
    [JsonProperty("name_vi")] public string nameVi;
    [JsonProperty("name_fr")] public string nameFr;
    [JsonProperty("name_es")] public string nameEs;
    [JsonProperty("name_ru")] public string nameRu;
    [JsonProperty("name_zh")] public string nameZh;

    public DisplayData LocaleDisplayData => LocaleData[GameSettingsController.Instance.gameSettings.langCode];
}

[Serializable]
public class CampaignStageInfo : CampaignStageV2{
    public CampaignStageSubmitableData playedData = new CampaignStageSubmitableData();

    public CampaignStageInfo(CampaignStageV2 stage) {
        this.bossId = stage.bossId;
        this.id = stage.id;
        this.enemyIds = stage.enemyIds ;
        this.mapIndex = stage.mapIndex; 
        this.mode = stage.mode;
        this.script = stage.script;
        this.playedData.id = id;
    }
}

// [Serializable]
// public class CampaignStageDataByMode
// {
//     public CampaignStageModeData easy;
//     public CampaignStageModeData normal;
//     public CampaignStageModeData hard;
// }

[Serializable]
public class CampaignStageModeData
{
    public float powerMultiplier = 1;
    public List<Reward> rewards = new List<Reward>();
    public Dictionary<CampaignRank, List<RewardWithDropRate>> rewardsByRank = new Dictionary<CampaignRank, List<RewardWithDropRate>>();
    public CampaignStageModeDataCard cards;
}

[Serializable]
public class CampaignStageModeDataCard
{
    [JsonProperty("unit_shards")] public List<string> unitShards;
    [JsonProperty("terrain_shards")] public List<string> terrainShards;
}


[Serializable]
public class CampaignStageSubmitableData
{
    public string id = null;
    public Dictionary<CampaignStageMode, CampaignStageModeSubmitableData> dataByMode = new Dictionary<CampaignStageMode, CampaignStageModeSubmitableData>();
}

[Serializable]
public class CampaignStageModeSubmitableData {
    public DateTime completedAt = DateTime.Now;
    public CampaignRank rank = CampaignRank.D;
}


[Serializable]
public class PlayerCampaignModeData
{
    public int currentStageIndex = -1;
    public string currentMapId = null;
    public List<string> unitIds = new List<string>();
    public List<string> unitResourceIds = new List<string>();
    public List<float> unitHpPercentages = new List<float>() { 1f, 1f, 1f };
    public CampaignStageMode currentPlayingMode = CampaignStageMode.Easy;

}

[Serializable]
public class PlayerCampaignModeRankingData: UserInfoData {
    public int winCount = 0;
    public int easyWinCount = 0;
    public int normalWinCount = 0;
    public int hardWinCount = 0;

    public List<string> unitIds = new List<string>();
}



[Serializable]
public class CampaignStageBattleScript
{
    public List<BattleScript> preBattle = new List<BattleScript>();
    public List<BattleScript> preBossBattle = new List<BattleScript>();
    public BattleScriptByResult postBattle = null;
}

[Serializable]
public class BattleScriptByResult {
    public List<BattleScript> victory = new List<BattleScript>();
    public List<BattleScript> defeated = new List<BattleScript>();
}

[Serializable]
public class BattleScript
{
    public int enemyIndex = -1;
    public int unitIndex = -1;
    public string script = "";
    public string script_vi = "";
    public string script_fr = "";
    public string script_es = "";
    public string script_ru = "";
    public string script_zh = "";

    public string GetScripByLang()
    {
        try
        {
            return GameSettingsController.Instance.gameSettings.langCode switch
            {
                "vi" => script_vi,
                "fr" => script_fr,
                "es" => script_es,
                "ru" => script_ru,
                "zh" => script_zh,
                _ => script
            };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return "???";
        }
    }
}

[Serializable]
public class RewardWithDropRate : Reward
{
    public float dropRate = 100f;
}

[Serializable]
public class CampaignStageRewardsByRank
{
    public List<RewardWithDropRate> S = new List<RewardWithDropRate>();
    public List<RewardWithDropRate> A = new List<RewardWithDropRate>();
    public List<RewardWithDropRate> B = new List<RewardWithDropRate>();
    public List<RewardWithDropRate> C = new List<RewardWithDropRate>();
    public List<RewardWithDropRate> D = new List<RewardWithDropRate>();
    public List<RewardWithDropRate> E = new List<RewardWithDropRate>();
}

[Serializable]
public class CampaignMapV2
{
    public string id;
    public string name = null;
    public string iconSpineUri;
    public Vector3? iconSpineLocalScale;
    public Vector3? iconSpineLocalPosTranslate;
    public List<CampaignStageV2> stages;
    public Dictionary<string, DisplayData> LocaleData = new();
    [JsonProperty("name_vi")] public string nameVi;
    [JsonProperty("name_fr")] public string nameFr;
    [JsonProperty("name_es")] public string nameEs;
    [JsonProperty("name_ru")] public string nameRu;
    [JsonProperty("name_zh")] public string nameZh;

    public DisplayData LocaleDisplayData => LocaleData[GameSettingsController.Instance.gameSettings.langCode];

}