using System.Collections.Generic;
using HaremSeeker.Offline;
using Newtonsoft.Json;

public class ResourceQuantity
{
    public string Id;
    public int Quantity;
}

public class BattlePassProperties
{
    [JsonProperty("buy_level")]
    public IEnumerable<ResourceQuantity> BuyLevel;
    [JsonProperty("max_level")]
    public int MaxLevel;
    [JsonProperty("unlock_premium")]
    public IEnumerable<ResourceQuantity> UnlockPremium;
    [JsonProperty("unlock_premium_plus")]
    public IEnumerable<ResourceQuantity> UnlockPremiumPlus;
    [JsonProperty("unlock_premium_plus_reward")]
    public IEnumerable<ResourceQuantity> UnlockPremiumPlusReward;
}

public class BattlePassLevel
{
    public string Level;
    public IEnumerable<RpcAchievement> Achievements;

    public BattlePassLevel(string inpLevel, List<RpcAchievement> inpAchievements)
    {
        Level = inpLevel;
        Achievements = inpAchievements;
    }
}

public class BattlePassLevelProperties
{
    public string Level;
    public bool IsPremium;
}