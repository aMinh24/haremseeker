using System;
using System.Collections.Generic;

[Serializable]
public class BattleDeskInfoData
{
	public UserHeroSlot[] heroSlots;
	public UserHeroSlotCard[] cards;
	public UserHeroSlotRune[] runes;
}

[Serializable]
public class UserHeroSlot
{
	public string id;
	public string name;
	public string avatar;
	public string skeletonData;
	public int type;
	public int element;
	public string elementUri;
	public int action;
	public bool auto;
	public int atk;
	public int hp;
	public int spd;
	public int eql;
	public string desc;
	public string icon;
	public List<String> cards;
}

[Serializable]
public class UserHeroSlotCard
{
	public string id;
	public UnitShard unitShard;
	public TerrainShard terrainShard;
}



[Serializable]
public class UserHeroSlotRune
{
	public string id;
	public string name;
	public int type;
	public int slot;
	public bool auto;
	public string desc;
	public string techDesc;
	public string icon;
}
