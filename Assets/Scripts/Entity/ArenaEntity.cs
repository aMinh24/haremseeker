using System;
using System.Collections.Generic;
using System.Linq;
using Game;
using NaughtyAttributes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using HaremSeeker.Contracts;


public static class ArenaOpCodes
{
    public const long AskToLeave = 0;
    public const long PreBattle = 1;
    public const long Battle = 2;
    public const long PostBattle = 3;
}

[Serializable]
public class Challenger : UserInfoData
{
    public int test;
    public List<string> arenaUnitIds = new List<string>();

    public List<string> arenaUnitSkull = new List<string>();

    public List<string> arenaUnitResourceIds = new List<string>();
    public int winCount = 0;
    public int lossCount = 0;
    public int streakCount = 0;
    public string roomId = null;

    public static Challenger FromUserInfoData(UserInfoData user)
    {
        if (user == null) return null;
        return new Challenger()
        {
            id = user.id,
            name = user.name,
            avatarGame = user.avatarGame,
            avatarFrame = user.avatarFrame
        };
    }
    
    public static Challenger FromRpcUserInfo(RpcUserInfo user)
    {
        if (user == null) return null;
        Logger.Info("user data", JsonConvert.SerializeObject(user));
        return new Challenger()
        {
            id = user.Id,
            name = user.DisplayName,
            avatarGame = string.IsNullOrEmpty(user.AvatarUrl) ? 0 : Int32.Parse(user.AvatarUrl),
            avatarFrame = string.IsNullOrEmpty(user.AvatarFrameUrl) ? 0 : Int32.Parse(user.AvatarFrameUrl)
        };
    }
    
    public JObject ToJson()
    {
        var json = new JObject
        {
            ["id"] = this.id,
            ["winCount"] = this.winCount,
            ["lossCount"] = this.lossCount,
            ["streakCount"] = this.streakCount,
            ["arenaUnitIds"] = string.Join(",", this.arenaUnitIds.ToArray()),
            ["arenaSkulls"] = string.Join(",", GameStorage.GetSkullsUnit(arenaUnitIds)),
            ["level"] = wallet.level.ToString(),
            ["arenaUnitResourceIds"] = string.Join(",", this.arenaUnitResourceIds.ToArray()),
        };
        return json;
    }

    public static Challenger FromJson(JObject json)
    {
        var unitIds = new List<string>();
        var unitResourceIds = new List<string>();
        try
        {
            unitIds = json.GetValue("arenaUnitIds").ToString().Split(",").ToList();
        }
        catch (Exception)
        {
        }
        
        try
        {
            unitResourceIds = json.GetValue("arenaUnitResourceIds").ToString().Split(",").ToList();
        }
        catch (Exception)
        {
        }
        return new Challenger
        {
            id = json.GetValue("id").ToString(),
            winCount = int.Parse(json.GetValue("winCount").ToString()),
            lossCount = int.Parse(json.GetValue("lossCount").ToString()),
            streakCount = int.Parse(json.GetValue("streakCount").ToString()),
            arenaUnitIds = unitIds,
            arenaUnitResourceIds = unitResourceIds,
        };
    }
}

[Serializable]
public class ArenaRecord
{
    [JsonProperty("id")] public string id;
    [JsonProperty("winCount")] public int winCount;
    [JsonProperty("lossCount")] public int lossCount;
    [JsonProperty("streakCount")] public int streakCount;
    [JsonProperty("arenaUnitIds")] public string arenaUnitIds;
    [JsonProperty("arenaUnitResourceIds")] public string arenaUnitResourceIds;
}


[Serializable]
public class ChallengeRequest
{
    public string matchId;
    public string userId;

    public static ChallengeRequest FromJson(JObject json)
    {
        return new ChallengeRequest
        {
            matchId = json.GetValue("match_id").ToString(),
            userId = json.GetValue("user_id").ToString()
        };
    }
}

public class Match
{
    public string matchId;
    public string matchName;
    public Challenger host;
    public List<string> unitIds;
    public int size;
    public bool hasPassword;
    public int watchSize;
    
    public class Label
    {
        public string match_name;
        public Challenger host;
        public List<string> units;
        public bool hasPassword;
        public int max_watcher_count;
    }

    public Match(RpcMatch rpcMatch)
    {
        Label label = JsonConvert.DeserializeObject<Label>(rpcMatch.Label.Value);
        
        matchId = rpcMatch.Id;
        matchName = label.match_name;
        host = label.host;
        unitIds = label.units;
        size = rpcMatch.Size;
        hasPassword = label.hasPassword;
        watchSize = label.max_watcher_count;
    }
    
}

[Serializable]
public class ArenaRandomMatchData {
    public Challenger Me = null;
    public Challenger Opponent = null;
    public string MatchId;
}

[Serializable]
public class ArenaCustomMatchCreateData
{
    public string name;
    public string password;
    public int maxGuestCount = 50;
}

[Serializable]
public class ArenaCustomMatchData
{
    public string name = null;
    [JsonProperty("max_watcher_count")] public int maxWatcherCount = 50;
    [JsonProperty("host")] public Challenger Host = null;
    [JsonProperty("joiner")] public Challenger Joiner = null;
    [JsonProperty("watchers")] public List<Challenger> Watchers = new List<Challenger>();
    [JsonProperty("match_id")] public string MatchId;
    [JsonProperty("has_all_players_ready")] public bool HasAllPlayersReady = false;
    [JsonIgnore] public DateTime? ExpiredAt = null;
    [JsonProperty("invalidated_user_ids")] public List<string> InvalidatedUserIds = new List<string>();
    [JsonProperty("is_validated")] public bool IsValidated = false;
    [JsonIgnore] public string password = null;
    [JsonProperty("is_locked")] public bool IsLocked = false;
    [JsonIgnore]public bool IsPlaying => Common.gameConfig.IsInBattle;
    [JsonIgnore]public bool HasEnoughPlayer => Host != null && Joiner != null;
    [JsonIgnore]public bool CanStart => HasEnoughPlayer && HasAllPlayersReady;
    [JsonIgnore]public bool CanWatch => Watchers.Count < maxWatcherCount;



    public List<Challenger> GetAllPlayers(bool includeMe = true)
    {
        var rs = new List<Challenger>();
        if (Host != null) rs.Add(Host);
        if (Joiner != null) rs.Add(Joiner);
        rs.AddRange(Watchers);
        var myIndex = rs.FindIndex(challenger => GameConfig.IsMe(challenger.id));
        if (myIndex > -1 && !includeMe) rs.RemoveAt(myIndex);
        return rs;
    }

    public GameMode? GetPlayerRole(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return null;
        if (Joiner?.id == userId) return GameMode.Client;
        if (Host?.id == userId) return GameMode.Host;
        if (Watchers.Any(p => p.id == userId)) return GameMode.Watcher;
        return null;
    }

 
}
public enum ArenaPreActionType {
    Start,
    KickJoiner,
    Ready,
    NotReady,
    Lock,
    UpdateUnits,
    KickWatcher, 
    ChangeRole,
    RequestValidation,
    ConfirmValidation,
    RequestRoomData, 
    RoomUpdate, 
    NewJoiner
}
[Serializable]
public class ArenaPreBattleActionData {
    public ArenaPreActionType type;
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public GameMode? senderRole = null;
    public string userId;
    public string data = null;
}

[Serializable]
public class ArenaPreBattleKickActionData
{
    public string userId;
}

[Serializable]
public class ArenaPreBattleValidateData
{
    public bool isValidated;
    public GameMode? assignedRole;
    public ArenaCustomMatchData roomData = null;
}

public class ArenaPreBattleNewJoinerData
{
    public GameMode role;
    public string userId;
    public int level;
}

public class ArenaPreBattleRoomUpdateActionData
{
    public ArenaCustomMatchData updatedRoom;
}

public class ArenaChallengeCancellationData
{
    [JsonProperty("match_id")] public string matchId;
    [JsonProperty("user_id")] public string userId;
}

[Serializable]
public class ArenaPreBattleUpdateUnitsActionData
{
    public List<string> unitIds = new List<string>();
    public List<string> skulls = new List<string>();
}


[Serializable]
public class ArenaPreBattleChangeRoleActionData
{
    public string userId;
    public GameMode newRole;
}