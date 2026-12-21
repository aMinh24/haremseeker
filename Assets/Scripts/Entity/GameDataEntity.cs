using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Constants;
using Game;
using Game.Rougelike.Entities;
using JetBrains.Annotations;
using Nakama;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Serialization;


[Serializable]
public class UnitConfig
{
	public UnitInfo unitInfo;
	public int star;
	public List<CardConfig> cards;
	public RpcResource resource;

	public UnitConfig(UnitInfo _unitInfo)
	{
		star = 1;
        unitInfo = _unitInfo;
        cards = new List<CardConfig>();
    }
	
	public UnitConfig(RpcResource resource, UnitInfo _unitInfo)
	{
		unitInfo = _unitInfo;
		cards = new List<CardConfig>();
		star = resource.Star;
		this.resource = resource;
	}
    
    public int cardLoaded
    {
        get
        {
            int totalCardLoad = 0;
            foreach (var item in cards)
            {
                totalCardLoad += item.cardInfo.cardLoad;
            }
            return totalCardLoad;
        }
    }

    public void addCard(CardConfig card)
    {
        if (cards.Contains(card)) return;
        cards.Add(card);
        card.addUnit(this);
    }

    public void removeCard(CardConfig card)
    {
        if (cards.IndexOf(card) >= 0)
        {
            cards.RemoveAt(cards.IndexOf(card));
            card.removeUnit();
        }
    }

    public void clearCards()
    {
        List<CardConfig> temp = new List<CardConfig>();
        temp.AddRange(cards);
        cards.Clear();

        foreach (var item in temp)
        {
            item.removeUnit();
        }
    }
}

[Serializable]
public class CardConfig
{
    public CardConfig(CardInfo _cardInfo)
    {
        cardInfo = _cardInfo;
    }

    public string GetCombinedId()
    {
	    return $"{cardInfo.id}|{cardInfo.unitShard.id}|{cardInfo.terrainShard.id}";
    }
    
    public CardConfig(RpcResource resource, CardInfo _cardInfo)
    {
	    cardInfo = _cardInfo;
	    this.resource = resource;
    }

    public CardInfo cardInfo;
    private UnitConfig _unit;
    public UnitConfig unit => _unit;
    public RpcResource resource;
    

    public void removeUnit()
    {
        if (unit is null) return;
        var tempUnit = unit;
        _unit = null;
        tempUnit.removeCard(this);
    }

    public void addUnit(UnitConfig unit)
    {
        if (unit.Equals(this.unit)) return;
        _unit = unit;
        unit.addCard(this);
    }
}

[Serializable]
public class GearUpgradeConfig
{
    public GearUpgradeConfig(GearUpgrade _upgradeInfo)
    {
        upgradeInfo = _upgradeInfo;
    }
    public GearUpgrade upgradeInfo;

}

[Serializable]
public class BuildingConfig
{
    public BuildingConfig(BuildingInfo _buildingInfo)
    {
        buildingInfo = _buildingInfo;
    }
    public BuildingInfo buildingInfo;

}

[Serializable]
public class UnitMPConfig
{
    public UnitMPConfig(UnitMPInfo _unitMPInfo)
    {
        unitMPInfo = _unitMPInfo;
    }
    public UnitMPInfo unitMPInfo;
}

[Serializable]
public class RuneMPConfig
{
    public RuneMPConfig(RuneMPInfo _runeMPInfo)
    {
        runeMPInfo = _runeMPInfo;
    }
    public RuneMPInfo runeMPInfo;
}

[Serializable]
public class BuildingMPConfig
{
    public BuildingMPConfig(BuildingMPInfo _buildingMPInfo)
    {
        buildingMPInfo = _buildingMPInfo;
    }
    public BuildingMPInfo buildingMPInfo;
}

[Serializable]
public class HerosSkinMPConfig
{
    public HerosSkinMPConfig(HerosSkinMPInfo _herosSkinMPInfo)
    {
        herosSkinMPInfo = _herosSkinMPInfo;
    }
    public HerosSkinMPInfo herosSkinMPInfo;
}

[Serializable]
public class EggMPConfig
{
    public EggMPConfig(EggMPInfo _eggMPInfo)
    {
        eggMPInfo = _eggMPInfo;
    }
    public EggMPInfo eggMPInfo;
}

[Serializable]
public class ChestMPConfig
{
    public ChestMPConfig(ChestMPInfo _chestMPInfo)
    {
        chestMPInfo = _chestMPInfo;
    }
    public ChestMPInfo chestMPInfo;
}

//=======================

[Serializable]
public class GameDatas
{
	public List<GameDataItem> items;
}

[Serializable]
public class GameDataItem
{
	public string id = null;
	public string key = null;
	public JObject json;
	public string userId = null;
	public DateTime createdAt;
	public DateTime updatedAt;
}


[Serializable]
public class GameDataInfoData
{
	public string id = null;
	public string key = null;
	public JArray json;
	public string userId = null;
	public DateTime createdAt;
	public DateTime updatedAt;
}

[Serializable]
public class UserAssetInfoData
{
	public int id;
	public string imgUri = null;
}

[Serializable]
public class AvatarInfoData : UserAssetInfoData
{
	// public int id;
	// public string imgUri = null;
}

[Serializable]
public class AvatarFrameInfoData : AvatarInfoData
{
	
}


[Serializable]
public class GameResultData
{
	public PaginationData pagination = null;
	public JObject items = null;
}


[Serializable]
public class PaginationData
{
	public int totalItems = 0;
	public int totalPages = 0;
	public int currentPage = 0;
	public int itemsPerPage = 0;
}

//===========================






[Serializable]
public class RSLoadSceneData
{
	// Ingame data only
	public RSInitGameData initGameData;
	// Login data only
	public RSInitLoginData initLoginData;
	// For other data on init scene
	public RSInitSceneData initSceneData;
	// For video player scene
	public RSInitVideoScene initVideoData;
}

[Serializable]
public class RSInitSceneData
{
	public string NameInit;
	// For scene action after load
	public string btnName;
	public SceneActions action;
}

[Serializable]
public class RSInitVideoScene
{
	public string videoAddress;
	public GameScenes nextScene;
}

[Serializable]
public class RSInitLoginData
{
	public bool tokenExpired;
	public bool duplicateSession;
}

[Serializable]
public class RSVersionConfig
{
	public string version;
	public string force;
	public string recommend;
	[JsonProperty("update_log")] public string updateLog;
	public RSVersionConfigDownload download;
}

[Serializable]
public class RSVersionConfigDownload
{
	public RSVersionConfigDownloadUrl mac;
	public RSVersionConfigDownloadUrl win;
	public string web;
	public string ios;
	public string android;
	public string steam;
}

[Serializable]
public class RSVersionConfigDownloadUrl
{
	public string url;
	public string checksum;
}

[Serializable]
public class RSCheckVersionResult
{
	public string message;
	public bool forceUpdate;
	public bool newVersionAvailable;
	public RSVersionConfig versionConfig;
}

//==================

[Serializable]
public class ServerConfig
{
	[JsonProperty("debug_mode")]
	public bool debugMode;
	
	[JsonProperty("debug_users")]
	public List<string> debugUsers;
	
	[JsonProperty("drag_merge_delay")]
	public float dragMergeDelay;
	
	[JsonProperty("firebase_enabled")]
	public bool firebaseEnabled;
	
	[JsonProperty("firebase_analytics")]
	public ServerPlatformSetting firebaseAnalytics;
	
	[JsonProperty("appflyers_analytics")]
	public ServerPlatformSetting appflyersAnalytics;
	
	[JsonProperty("firebase_crashlytics")]
	public ServerPlatformSetting firebaseCrashlytics;
	
	[JsonProperty("unity_analytics")]
	public ServerPlatformSetting unityAnalytics;
	

	[JsonProperty("unit_info")]
	public bool showUnitInfo;
	
	[JsonIgnore] 
	public DateTime lastUpdateTime;
}

[Serializable]
public class UnitLevelUpgradeResourceConfig
{
	[JsonProperty("unit_level_upgrade_resource")]
	public IEnumerable<UnitLevelUpgradeResource> unitLevelUpgradeResource;
	[JsonIgnore] 
	public DateTime lastUpdateTime;
}

public class UnitLevelUpgradeResource
{
	[JsonProperty("level")] public string level;
	[JsonProperty("resources")] public IEnumerable<ProductInputResource> resources;
}

[Serializable]
public class ServerPlatformSetting
{
	[JsonProperty("enabled")]
	public bool enabled;
	
	[JsonProperty("macos_enabled")]
	public bool macOSEnabled;
	
	[JsonProperty("windows_enabled")]
	public bool windowsEnabled;
	
	[JsonProperty("ios_enabled")]
	public bool iOSEnabled;
	
	[JsonProperty("android_enabled")]
	public bool androidEnabled;
}


[Serializable]
public class ServerConfigInitBuilding
{
	[JsonProperty("slot")]
	public string slot;
	
	[JsonProperty("building_id")]
	public string buildingId;
}


[Serializable]
public class BattleGuideData
{
	[JsonProperty("init_cells")]
	public Dictionary<string, string> initCells;
	
	public Dictionary<string, BattleGuideTranscriptData> transcript;
}

[Serializable]
public class BattleGuideTranscriptData
{
	public string animation;
	public Dictionary<string, string> content;
}