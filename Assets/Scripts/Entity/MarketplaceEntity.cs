using System;
using System.Collections.Generic;

[Serializable]
public class MarketplaceInfoData
{
	public UnitMPInfo[] unitMPs;
	public RuneMPInfo[] runeMPs;
	public BuildingMPInfo[] buildingMPs;
	public HerosSkinMPInfo[] herosSkinMPs;
	public GearInfo[] gears;
	public HistoryInfo[] histories;
	public EggMPInfo[] eggMPs;
	public ChestMPInfo[] chestMPs;
}

[Serializable]
public class UnitMPInfo
{
	public string id;
	public int power;
	public int level;
	public int price;
	public UnitInfo info;
	public string unitId;
	public List<string> histories;
}

[Serializable]
public class RuneMPInfo
{
	public string id;
	public int type;
	public int target;
	public int price;
	public string unitShardId;
	public string terrainShardId;
	public string unitShard;
    public string terrainShard;
	public List<string> histories;
}

[Serializable]
public class BuildingMPInfo
{
	public string id;
	public string buildingId;
	public int mineral;
	public int price;
	public List<string> histories;
}

[Serializable]
public class HerosSkinMPInfo
{
	public string id;
	public string name;
	public string desc;
	public int price;
	public string imgUri;
	public List<string> histories;
	public float size;
	public OffsetInfo offset;
	public List<DetailItemInfo> items;
}

[Serializable]
public class HistoryInfo
{
	public string id;
	public string from;
	public string txHash;
	public int price;
	public string time;
	public string desc;
}

[Serializable]
public class EggMPInfo
{
	public string id;
	public string name;
	public string desc;
	public string color;
	public int price;
	public string imgUri;
	public List<string> histories;
	public List<DetailItemInfo> items;

}

[Serializable]
public class ChestMPInfo
{
	public string id;
	public string name;
	public string desc;
	public string color;
	public int price;
	public string imgUri;
	public List<string> histories;
	public List<DetailItemInfo> items;
}


[Serializable]
public class DetailItemInfo
{
	public string name;
	public string imgUri;
}

[Serializable]
public class OffsetInfo
{
	public float x;
	public float y;
}