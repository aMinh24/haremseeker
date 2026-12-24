using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaremSeeker.Contracts
{
    #region Request

    public class IdsRequest
    {
        public int count;
    }

    public class OpponentDataRequest
    {
        public string user_id;
    }

    public class OtpRequest
    {
        public string email;
        public string type;
    }

    public class OtpVerifyRequest
    {
        public string email;
        public string otp;
        public string password;
    }

    public class ChallengeMatchRequest
    {
        public string match_id;
        public string receiver_id;
        public string password;

        public void SetPassword(string pw)
        {
            password = pw;
        }
    }

    public class ParameterRequest
    {
        public string key;
    }

    public class GetUsersInfoRequest
    {
        public string[] ids;
    }

    public class UpdateAccountInfoRequest
    {
        public string display_name;
        public string avatar_url;
        public string avatar_frame_url;
    }

    public class ChangePasswordRequest
    {
        public string current_password;
        public string password;
    }

    public class TowerClimbRequest
    {
        public string opponent_id;
    }

    public class UpdateWalletRequest
    {
        public Dictionary<string, long> changeset;
        public Dictionary<string, object> metadata;
    }

    public class UpdateXpRequest
    {
        public string action;
        public Dictionary<string, object> metadata;
    }

    public class ListUserBySearchRequest
    {
        public string kw;
    }

    public class ListChannelByModeRequest
    {
        public string channel_id;
        public int mode;
    }

    public class ListResourceRequest
    {
        public string category;
        public string kw;
    }

    public class ListMatchHistoryRequest
    {
        public string game_mode;
    }

    public class EstimateStatRequest
    {
        public string user_resource_id;
        public string property;
        public IEnumerable<string> units;
    }

    public class ResourceRequest
    {
        public string resource_id;
    }

    public class ResourceOnMapRequest
    {
        public IEnumerable<string> user_resource_ids;
    }

    public class ResourceToMapRequest
    {
        public string user_resource_id;
        public string slot;
        public string property;
    }

    public class PropertyResourceToMapRequest : ResourceToMapRequest
    {
        public int quantity;
        public int position;
        public bool use_instant;
    }

    public class UnitToMapRequest : ResourceToMapRequest
    {
        public string unit;
    }

    public class SellRuneRequest
    {
        public string[] user_resource_ids;
        public int quantity;
    }

    public class SkipProduceJob
    {
        public string user_resource_id;
        public string slot;
        public string property;
        public int quantity;
        public int position;
        public string resource_id;
        public int amount;
    }

    public class CardGachaRequest
    {
        public int quantity;
    }

    public class MergeBuildingRequest
    {
        public string src_user_resource_id;
        public string dest_user_resource_id;
    }

    public class UpgradeGearLevelRequest
    {
        public string user_resource_id;
        public string gear_id;
    }

    public class UnitCardToMapRequest
    {
        public string user_resource_id;
        public string card_resource_id;
    }

    public class UnitCardsToMapRequest
    {
        public string[] user_resource_ids;
    }

    public class ListGearLevelRequest
    {
        public string opponent_id;
    }

    public class WaveDefenseRewardRequest
    {
        public int total_wave;
    }

    public class WaveDefenseRequest
    {
        public string wave_type;
    }

    public class CampaignRewardRequest
    {
        public string campaign_id;
        public string stage_id;
        public string mode;
        public bool claim;
    }

    public class ListAchievementRequest
    {
        public string achievement_id;
        public string category;
    }

    public class ClaimAchievementRequest
    {
        public string achievement_id;
    }

    public class ChallengeRequest
    {
        public string achievement_id;
    }

    public class RoguelikeRequest
    {
        public string roguelike_id;
        public string metadata;
    }

    public class RoguelikeLootRewardRequest
    {
        public int map_modifier;
    }

    public class RoguelikeRewardRequest
    {
        public int light_fuel;
        public float map_modifier;
    }

    public class MatchRewardRequest
    {
        public string match_id;
    }

    public class BattlePassRequest
    {
        public string battle_pass_id;
        public bool is_premium_plus;
        public int num_level;
    }

    public class BettingMatchRequest
    {
        public string betting_match_id;
        public string bet_user_id;
    }

    public class PullBettingMatchRequest
    {
        public string access_token;
    }

    public class UnBlockFriendRequest
    {
        public string user_id;
    }

    public class ReportAbuseRequest
    {
        public string content;
    }

    public class SaveBettingMatchRequest
    {
        public string betting_match_id;
        public string win_user_id;
        public string metadata;
        public string access_token;
        public string replay_data;
    }

    public class GetOpponentDataRequest
    {
        public string user_id;
    }

    #endregion

    #region Response

    public class RpcIds
    {
        public IEnumerable<string> ids;
    }

    public class RpcParameter
    {
        [JsonProperty("key")] public string Key;
        [JsonProperty("value")] public string Value;
    }

    public class RpcServerInfo
    {
        [JsonProperty("timestamp")] public long Timestamp;
    }

    public class RpcTopUnit
    {
        [JsonProperty("resource_id")] public string ResourceId;
        [JsonProperty("total_match")] public int TotalMatch;
    }

    public class RpcUserInfo
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("user_name")] public string UserName;
        [JsonProperty("display_name")] public string DisplayName;
        [JsonProperty("avatar_url")] public string AvatarUrl;
        [JsonProperty("avatar_frame_url")] public string AvatarFrameUrl;
        [JsonProperty("level")] public int Level;
    }

    public class RpcAccountInfo : RpcUserInfo
    {
        [JsonProperty("xp")] public int Xp;
    }

    public class RpcAccountStats
    {
        [JsonProperty("total_rune")] public int TotalRune;
        [JsonProperty("total_unit")] public int TotalUnit;
        [JsonProperty("total_days_up")] public int TotalDaysUp;
        [JsonProperty("total_match_complete")] public int TotalMatchComplete;
        [JsonProperty("total_building")] public int TotalBuilding;
        [JsonProperty("rank_in_tower")] public int RankInTower;
        [JsonProperty("rank_in_arena")] public int RankInArena;
        [JsonProperty("max_fuel_roguelike")] public int MaxFuelRoguelike;
        [JsonProperty("max_wave_wavedefense")] public int MaxWaveDefense;
        [JsonProperty("total_stage_complete")] public int TotalStageComplete;
        [JsonProperty("top_units")] public IEnumerable<RpcTopUnit> TopUnits;
    }

    public class RpcLeaderboard
    {
        [JsonProperty("id")] public string Id;
    }

    public class RpcTowerClimb
    {
        [JsonProperty("user_id")] public string UserId;
        [JsonProperty("rank")] public long Rank;
        [JsonProperty("metadata")] public string Metadata;
    }

    public class RpcResponseClimb
    {
        [JsonProperty("data")] public RpcTowerClimb[] Data;
        [JsonProperty("owner_data")] public RpcTowerClimb OwnerData;
    }

    public class RpcDailyReward
    {
        [JsonProperty("day")] public string Day;
        [JsonProperty("create_time")] public string CreateTime;
    }

    public class RsMatch
    {
        [JsonProperty("user_id")] public string UserId;
        [JsonProperty("match_id")] public string MatchId;
        [JsonProperty("opponent_id")] public string OpponentId;
        [JsonProperty("status_code")] public int StatusCode;
        [JsonProperty("status_msg")] public string StatusMsg;
        [JsonProperty("game_mode")] public string GameMode;
        [JsonProperty("metadata")] public string Metadata;
        [JsonProperty("create_time")] public string CreateTime;
    }

    public class RpcLabel
    {
        public string Value;
    }

    public class RpcMatch
    {
        [JsonProperty("match_id")] public string Id;
        [JsonProperty("label")] public RpcLabel Label;
        [JsonProperty("size")] public int Size;
    }

    public class RpcResponseMatch
    {
        [JsonProperty("data")] public RpcMatch Data;
    }

    public class RpcResponseListMatch
    {
        [JsonProperty("data")] public IEnumerable<RpcMatch> Data;
    }

    public class RpcResourceOnTask
    {
        [JsonProperty("stat")] public int Stat;
        [JsonProperty("sub_stat")] public int SubStat;
        [JsonProperty("start_time")] public string StartTime;
        [JsonProperty("end_time")] public string EndTime;
        [JsonProperty("position")] public int Position;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("quantity_used")] public int QuantityUsed;
    }

    public class RpcResource
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("properties")] public string Properties;
        [JsonProperty("resource_id")] public string ResourceId;
        [JsonProperty("rarity")] public int Rarity;
        [JsonProperty("slot")] public string Slot;
        [JsonProperty("category")] public string Category;
        [JsonProperty("item_sets")] public IEnumerable<string> ItemSets;
        [JsonProperty("units")] public IEnumerable<string> Units;
        [JsonProperty("resources")] public Dictionary<string, RpcResourceOnTask> Resources;
        [JsonProperty("waiting_resources")] public Dictionary<string, int> PendingResources;
        [JsonProperty("count")] public int Count;
        [JsonProperty("sub_count")] public int SubCount;
        [JsonProperty("dp")] public int Dp;
        [JsonProperty("star")] public int Star;
        [JsonProperty("cp")] public int Cp;
        [JsonProperty("create_time")] public string StartTime;
        [JsonProperty("update_time")] public string UpdateTime;
        [JsonProperty("waiting_fail_resources")] public Dictionary<string, int> PendingFailResources;
    }

    public class RpcResponseResource
    {
        [JsonProperty("data")] public IEnumerable<RpcResource> Data;
    }

    public class RpcCards
    {
        [JsonProperty("cards")] public IEnumerable<RpcResource> Cards;
    }

    public class RpcResponseCardResource
    {
        [JsonProperty("data")] public Dictionary<string, RpcCards> Data;
    }

    public class RpcResourceShard
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("properties")] public string Properties;
        [JsonProperty("category")] public string Category;
    }

    public class RpcResponseResourceShard
    {
        [JsonProperty("data")] public IEnumerable<RpcResourceShard> Data;
    }

    public class RpcCastle
    {
        [JsonProperty("level")] public int Level;
        [JsonProperty("hero_level")] public int HeroLevel;
        [JsonProperty("location")] public IEnumerable<string> Locations;
        [JsonProperty("slot")] public IEnumerable<string> Slots;
    }

    public class RpcResponseCastle
    {
        [JsonProperty("data")] public RpcCastle Data;
    }

    public class RpcHero
    {
        [JsonProperty("level")] public int Level;
        [JsonProperty("xp")] public int Xp;
        [JsonProperty("next_xp")] public int NextXp;
    }

    public class RpcResponseHero
    {
        [JsonProperty("data")] public RpcHero Data;
    }

    public class RpcResponseStat
    {
        [JsonProperty("data")] public RpcResourceOnTask Data;
    }

    public class RpcResponseCount
    {
        [JsonProperty("data")] public int Data;
    }

    public class RpcResponseGearLevel
    {
        [JsonProperty("data")] public int Data;
    }

    public class RpcGearLevel
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("gear_id")] public string GearId;
        [JsonProperty("level")] public int Level;
        [JsonProperty("upgrade_time")] public string UpgradeTime;
    }

    public class RpcResponseListGearLevel
    {
        [JsonProperty("data")] public IEnumerable<RpcGearLevel> Data;
    }

    public class RpcWaveDefense
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("description")] public string Description;
        [JsonProperty("type")] public string Type;
    }

    public class RpcResponseWaveDefense
    {
        [JsonProperty("good")] public RpcWaveDefense Good;
        [JsonProperty("bad")] public RpcWaveDefense Bad;
    }

    public class RpcResponseGameReward
    {
        [JsonProperty("data")] public Dictionary<string, int> Data;
    }

    public class RpcAchievementValue
    {
        public string Key;
        public int Value;
        public int Target;
    }

    public class RpcAchievement
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("category")] public string Category;
        [JsonProperty("properties")] public string Properties;
        [JsonProperty("time_key")] public string TimeKey;
        [JsonProperty("Rewards")] public string Rewards;
        [JsonProperty("values")] public IEnumerable<RpcAchievementValue> Values;
        [JsonProperty("claim_time")] public string ClaimTime;
        [JsonProperty("create_time")] public string CreateTime;
        [JsonProperty("position")] public int Position;
        [JsonProperty("challenging")] public bool Challenging;
    }

    public class RpcAchievements
    {
        [JsonProperty("achievements")] public IEnumerable<RpcAchievement> Achievements;
    }

    public class RpcResponseListAchievement
    {
        [JsonProperty("data")] public Dictionary<string, RpcAchievements> Data;
    }

    public class RpcResponseWaveDefenseTicket
    {
        [JsonProperty("data")] public IEnumerable<string> Data;
    }

    public class RpcClaimAchievement
    {
        [JsonProperty("resourceId")] public string ResourceId;
        [JsonProperty("count")] public int Count;
    }

    public class RpcResponseClaimAchievement
    {
        [JsonProperty("data")] public IEnumerable<RpcClaimAchievement> Data;
    }

    public class RpcGearRes
    {
        [JsonProperty("resourceId")] public string ResourceId;
        [JsonProperty("quantity")] public int Quantity;
    }

    public class RpcResourceQuantity
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("quantity")] public int Quantity;
    }

    public class RpcGearUpgrade
    {
        [JsonProperty("resources")] public List<RpcResourceQuantity> Resources;
        [JsonProperty("blueprint")] public int Blueprint;
        [JsonProperty("rate")] public int Rate;
    }

    public class RpcResponseGearUpgrade
    {
        [JsonProperty("data")] public Dictionary<int, RpcGearUpgrade> Data;
    }

    public class RpcResponseRoguelikeLootReward
    {
        [JsonProperty("data")] public List<RpcResourceQuantity> Data;
    }

    public class RpcResponseReward
    {
        [JsonProperty("data")] public List<RpcResourceQuantity> Data;
    }

    public class RpcRoguelike
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("mapdata")] public string MapData;
        [JsonProperty("metadata")] public string MetaData;
    }

    public class RpcResponseRoguelike
    {
        [JsonProperty("data")] public RpcRoguelike Data;
    }

    public class BattlePass
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("desc")] public string Description;
        [JsonProperty("level")] public int Level;
        [JsonProperty("is_premium_plus")] public bool IsPremiumPlus;
        [JsonProperty("premium_time")] public string PremiumTime;
        [JsonProperty("properties")] public string Properties;
    }

    public class MatchStats
    {
        [JsonProperty("pvp_counter")] public int PvpCounter;
    }

    public class RpcResponseBattlePass
    {
        [JsonProperty("data")] public List<BattlePass> Data;
    }

    public class RpcResponseMatchStats
    {
        [JsonProperty("data")] public MatchStats Data;
    }

    public class BettingMatch
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("start_time")] public string StartTime;
        [JsonProperty("end_time")] public string EndTime;
        [JsonProperty("format")] public string Format;
        [JsonProperty("metadata")] public string Metadata;
        [JsonProperty("user_id_1")] public string UserId1;
        [JsonProperty("user_id_2")] public string UserId2;
        [JsonProperty("cp_1")] public int Cp1;
        [JsonProperty("cp_2")] public int Cp2;
        [JsonProperty("total_bet_1")] public int TotalBet1;
        [JsonProperty("total_bet_2")] public int TotalBet2;
        [JsonProperty("replay_url")] public string ReplayUrl;
    }

    public class BettingPlace
    {
        [JsonProperty("betting_match_id")] public string BettingMatchId;
        [JsonProperty("user_id")] public string UserId;
        [JsonProperty("bet_user_id")] public string BetUserId;
        [JsonProperty("create_time")] public string StartTime;
        [JsonProperty("claim_time")] public string EndTime;
        [JsonProperty("result")] public string Result;
    }

    public class RpcResponseBettingMatch
    {
        [JsonProperty("data")] public BettingMatch Data;
        [JsonProperty("betting_place")] public BettingPlace BettingPlace;
    }

    public class RpcResponseBettingPlace
    {
        [JsonProperty("data")] public BettingPlace Data;
    }

    public class RpcResourceUnitCard
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("resource_id")] public string ResourceId;
        [JsonProperty("unit_resource_id")] public string UnitResourceId;
    }

    public class RpcResponseOpponentData
    {
        [JsonProperty("data")] public IEnumerable<RpcResource> Units;
        [JsonProperty("cards")] public IEnumerable<RpcResource> Cards;
        [JsonProperty("unit_cards")] public IEnumerable<RpcResourceUnitCard> UnitCards;
        [JsonProperty("gear_levels")] public IEnumerable<RpcGearLevel> GearLevels;
    }

    public class RpcResponseBetOpponentData
    {
        [JsonProperty("data1")] public RpcResponseOpponentData Data1;
        [JsonProperty("data2")] public RpcResponseOpponentData Data2;
    }

    public class RpcReceiptRequest
    {
        [JsonProperty("user_id")] public string UserId { get; set; }
        [JsonProperty("store")] public string Store { get; set; }
        [JsonProperty("product_id")] public string ProductId { get; set; }
        [JsonProperty("transaction_id")] public string TransactionId { get; set; }
        [JsonProperty("raw_response")] public string RawResponse { get; set; }
    }

    public class RpcExchangeResourceRequest
    {
        [JsonProperty("quantityCrystal")] public int QuantityCrystal;
        [JsonProperty("resource_id")] public string ResourceIdExchange;
        [JsonProperty("quantityResource")] public int QuantityExchange;
    }

    public class OfflineCampaignModeProgress
    {
        [JsonProperty("mode")] public string Mode = "easy";
        [JsonProperty("cleared")] public bool Cleared;
        [JsonProperty("bestStars")] public int BestStars;
        [JsonProperty("bestRank")] public string BestRank = string.Empty;
        [JsonProperty("clearCount")] public int ClearCount;
        [JsonProperty("firstClearRewardClaimed")] public bool FirstClearRewardClaimed;
        [JsonProperty("completedAt")] public string CompletedAt = string.Empty;
    }

    public class OfflineCampaignStageProgress
    {
        [JsonProperty("stageId")] public string StageId = string.Empty;
        [JsonProperty("mapId")] public string MapId = string.Empty;
        [JsonProperty("cleared")] public bool Cleared;
        [JsonProperty("bestStars")] public int BestStars;
        [JsonProperty("bestRank")] public string BestRank = string.Empty;
        [JsonProperty("clearCount")] public int ClearCount;
        [JsonProperty("firstClearRewardClaimed")] public bool FirstClearRewardClaimed;
        [JsonProperty("completedAt")] public string CompletedAt = string.Empty;
        [JsonProperty("modes")] public Dictionary<string, OfflineCampaignModeProgress> Modes = new Dictionary<string, OfflineCampaignModeProgress>(StringComparer.OrdinalIgnoreCase);
    }

    public class OfflineCampaignData
    {
        [JsonProperty("currentMapId")] public string CurrentMapId = string.Empty;
        [JsonProperty("currentStageIndex")] public int CurrentStageIndex = -1;
        [JsonProperty("stages")] public Dictionary<string, OfflineCampaignStageProgress> Stages = new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase);
        [JsonProperty("claimedRewards")] public List<string> ClaimedRewards = new List<string>();
    }

    public class OfflineCampaignClearResult
    {
        public string CampaignId;
        public string StageId;
        public string Mode;
        public int BestStars;
        public string BestRank;
        public int ClearCount;
        public bool FirstClearRewardGranted;
        public bool AlreadyClaimed;
        public Dictionary<string, int> Rewards = new Dictionary<string, int>();
    }

    public class OfflineRoguelikeRunState
    {
        [JsonProperty("runId")] public string RunId = string.Empty;
        [JsonProperty("status")] public string Status = "active";
        [JsonProperty("currentMapPos")] public string CurrentMapPos = string.Empty;
        [JsonProperty("currentNodeId")] public string CurrentNodeId = string.Empty;
        [JsonProperty("unitHps")] public Dictionary<string, float> UnitHps = new Dictionary<string, float>();
        [JsonProperty("relics")] public List<string> Relics = new List<string>();
        [JsonProperty("runes")] public List<string> Runes = new List<string>();
        [JsonProperty("potions")] public List<string> Potions = new List<string>();
        [JsonProperty("passedNodeIds")] public List<string> PassedNodeIds = new List<string>();
        [JsonProperty("claimedNodeIds")] public List<string> ClaimedNodeIds = new List<string>();
        [JsonProperty("obol")] public int Obol;
        [JsonProperty("lightFuel")] public int LightFuel;
        [JsonProperty("turnPassed")] public int TurnPassed;
        [JsonProperty("bossDefeated")] public bool BossDefeated;
        [JsonProperty("ended")] public bool Ended;
        [JsonProperty("victory")] public bool Victory;
        [JsonProperty("endRewardClaimed")] public bool EndRewardClaimed;
        [JsonProperty("startedAt")] public string StartedAt = string.Empty;
        [JsonProperty("endedAt")] public string EndedAt;
        [JsonProperty("updatedAt")] public string UpdatedAt = string.Empty;
        [JsonProperty("mapData")] public string MapData = "{}";
        [JsonProperty("metaData")] public string MetaData = "{}";
    }

    public class OfflineRoguelikeClaimResult
    {
        public bool Claimed;
        public bool AlreadyClaimed;
        public string RunId = string.Empty;
        public string NodeId = string.Empty;
        public string RewardType = string.Empty;
        public string RewardId = string.Empty;
        public List<RpcResourceQuantity> GrantedResources = new List<RpcResourceQuantity>();
        public List<string> ClaimedNodeIds = new List<string>();
        public OfflineRoguelikeRunState RunState;
    }

    public class OfflineRoguelikeStateSnapshot
    {
        [JsonProperty("currentId")] public string CurrentId = string.Empty;
        [JsonProperty("activeRun")] public OfflineRoguelikeRunState ActiveRun;
        [JsonProperty("claimedNodeIds")] public List<string> ClaimedNodeIds = new List<string>();
        [JsonProperty("claimedNodeKeys")] public List<string> ClaimedNodeKeys = new List<string>();
        [JsonProperty("maps")] public Dictionary<string, RpcRoguelike> Maps = new Dictionary<string, RpcRoguelike>();
        [JsonProperty("runs")] public Dictionary<string, OfflineRoguelikeRunState> Runs = new Dictionary<string, OfflineRoguelikeRunState>();
    }

    #endregion
}
