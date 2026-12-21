using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine.Serialization;

namespace GameLogger
{
    public class GameMode
    {
        public static string Arena = "arena";
        public static string WaveDefense = "wave_defense";
        public static string Campaign = "campaign";
        public static string Tower = "tower";
        public static string RougeLike = "rougelike";
    }

    public class GameResult
    {
        public static string Win = "win";
        public static string Lose = "lose";
    }

    public class ArenaGameType
    {
        public static string Custom = "custom";
        public static string Matchmaking = "match_making";
    }

    public class CampaignGameType
    {
        public static string Easy = "easy";
        public static string Normal = "normal";
        public static string Hard = "hard";
    }

    public class Element
    {
        public static string Fire = "fire";
        public static string Wind = "wind";
        public static string Water = "water";
        public static string Earth = "earth";
        public static string None = "none";
    }

    public class RuneType
    {
        public static string Unit = "unit";
        public static string Terrain = "terrain";
    }
    
    [Serializable]
    public class GameLogData
    {
        [JsonProperty("game_mode")] public string gameMode; // GameMode
        [JsonProperty("type")] public string type;// ArenaGameType, 
        [JsonProperty("level")] public string level; // CampaignGameType
        [JsonProperty("started_at")] public DateTime startedAt = DateTime.Now;
        [JsonProperty("ended_at")] public DateTime endedAt = DateTime.Now;
        [JsonProperty("stage_id")] public string stageId;
        [JsonProperty("chapter_id")] public string chapterId;
        [JsonProperty("wave_passed_count")] public int wavePassedCount = 0;
        [JsonProperty("turn_passed_count")] public int turnPassedCount = 0;
        [JsonProperty("node_passed_count")] public int nodePassedCount = 0;
        [JsonProperty("battle_passed_count")] public int battlePassedCount = 0;
        [JsonProperty("boss_passed_count")] public int bossPassedCount = 0;
        [JsonProperty("match_id")] public string matchId;
        [JsonProperty("result")] public string result; // GameResult
        [JsonProperty("enemy_killed")] public List<EnemyKilledData> enemyKilled = new List<EnemyKilledData>();
        [JsonProperty("shard_used")] public List<ShardUsedData> runeShardUsed = new List<ShardUsedData>();
        [JsonProperty("great_terrain_formed")]
        public List<GreatTerrainFormedData> greatTerrainFormed = new List<GreatTerrainFormedData>();
        [JsonProperty("crit_dealed")] public List<CritDealedData> critDealed = new List<CritDealedData>();
        public List<PlayedUnit> units = new List<PlayedUnit>();
        [JsonProperty("enemy_units")] public List<PlayedUnit> enemyUnits = new List<PlayedUnit>();
        public List<PlayedRune> runes = new List<PlayedRune>();
        [JsonProperty("evaded")] public List<EvadedData> evaded = new List<EvadedData>();
    }

    public class PlayedRune
    {
        [JsonProperty("user_resource_id")] public string resourceId;
        [JsonProperty("resource_id")] public string id;
    }

    public class PlayedUnit
    {
        [JsonProperty("user_resource_id")] public string resourceId;
        [JsonProperty("ingame_id")] public string ingameUniqueId;
        [JsonProperty("resource_id")] public string id;
        [JsonProperty("hp_percentage_left")] public float hpLeft = 0;
    }

    [Serializable]
    public class EnemyKilledData
    {
        [JsonProperty("uid")] public string uniqueId;
        [JsonProperty("id")] public string unitId;
        [JsonProperty("count")] public int count = 1;
        [JsonProperty("created_at")] public DateTime killedAt = DateTime.Now;
        [JsonProperty("element")] public string element; // Element
        [JsonProperty("is_boss")] public bool isBoss = false;
    }

    [Serializable]
    public class ShardUsedData
    {
        [JsonProperty("id")] public string shardId;
        [JsonProperty("type")] public string runeType; // RuneType
        [JsonProperty("count")] public int count = 1;
        [JsonProperty("created_at")] public DateTime usedAt = DateTime.Now;
    }

    [Serializable]
    public class GreatTerrainFormedData
    {
        [JsonProperty("id")] public string terrainInfoId;
        [JsonProperty("count")] public int count = 1;
        [JsonProperty("created_at")] public DateTime formedAt = DateTime.Now;
        [JsonProperty("element")] public string element; // Element
    }

    [Serializable]
    public class CritDealedData
    {
        [JsonProperty("dmg")] public int dmg = 0;
        [JsonProperty("count")] public int count = 1;
        [JsonProperty("created_at")] public DateTime dealedAt = DateTime.Now;
        [JsonProperty("element")] public string element; // ELement
    }

    [Serializable]
    public class EvadedData
    {
        [JsonProperty("dmg")] public int dmg = 0;
        [JsonProperty("count")] public int count = 1;
        [JsonProperty("element")] public string element; // Element
        [JsonProperty("created_at")] public DateTime evadedAt = DateTime.Now;
    }
}