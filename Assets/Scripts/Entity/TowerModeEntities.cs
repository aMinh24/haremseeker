using System.Collections.Generic;
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

[Serializable]
public class PlayerTowerModeData : UserInfoData
{
    public int power = 0;
    public int rank = -1;
    public List<string> unitIds = new List<string>();
    public List<string> unitResourceIds = new List<string>();
    public static PlayerTowerModeData FromRPCTowerClimb(RpcTowerClimb playerTowerData)
    {
        try
        {
            Logger.Info(playerTowerData.Metadata);
            var rs = JsonConvert.DeserializeObject<PlayerTowerModeData>(playerTowerData.Metadata);
            rs.id = playerTowerData.UserId;
            rs.rank = (int)playerTowerData.Rank;
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return null;
        }
    } 
    
    public static PlayerTowerModeData FromUserInfoData(UserInfoData user)
    {
        return new PlayerTowerModeData()
        {
            id = user.id,
            name = user.name,
            avatarGame = user.avatarGame
        };
    }

    public static PlayerTowerModeData FromJson(JObject jsonObj)
    {
        return jsonObj.ToObject<PlayerTowerModeData>();
    }
}