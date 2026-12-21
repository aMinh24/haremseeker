using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

[Serializable]
public class BattleRoomInforData
{
    public string id = null;
    public string server = null;
    public UserInfoData blueTeam = null;
    public UserInfoData redTeam = null;
}

[Serializable]
public class BattleRoomActionWsData
{
    public string id = null;
    public string ws = null;
}

[Serializable]
public class BattleRoomActionWs
{
    public BattleRoomActionWsData data = null;
    public BattleRoomActionOwnerUser ownerUser = null;
}

[Serializable]
public class BattleRoomActionOwnerUser
{
    public string id = null;
    public string uid = null;
    public string email = null;
    public string name = null;
    public string avatar = null;
    public bool isActive = true;
    public bool isOnline = true;
    public bool isLocked = false;
    public bool isVerified = true;
    public string createdAt = null;
    public string updatedAt = null;
}


[Serializable]
public class BattleRoomAction
{
    public string id = null;
    public BattleRoomActionWs ws = null;
}

[Serializable]
public class ResultInforData
{
    public List<BattleRoomInforData> battleRooms = null;
    public BattleRoomInforData createBattleRoom = null;
    public BattleRoomInforData wsNewBattleRoom = null;
    public BattleRoomInforData joinBattleRoom = null;
    public BattleRoomInforData leaveBattleRoom = null;
    public BattleRoomInforData wsJoinBattleRoom = null;
    public BattleRoomAction createBattleRoomAction = null;
    public BattleRoomAction wsNewBattleRoomAction = null;

}


[Serializable]
public class ResultData
{
    public ResultInforData data = null;
    public List<ErrorMessage> errors = null;
}


[Serializable]
public class BattleRoomJoinerChange
{
    public string id;
    public UserInfoData blueTeam = null;
    public UserInfoData redTeam = null;
}

public class BattleRoomActionChange
{
    public string id;
    public JObject ws;
}