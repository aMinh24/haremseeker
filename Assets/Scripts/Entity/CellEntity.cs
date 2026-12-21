using System;
using Newtonsoft.Json;

[Serializable]
public class CellInfoData
{
	public CellInfo[] cells;
}

[Serializable]
public class CellInfo
{
	public string id;
	public string name;
	
	[JsonProperty("support_element")]
	public ElementType element;
	
	[JsonProperty("conflict_element")]
	public ElementType conflictElement;
	
	public int level;
	
	[JsonProperty("support_effect1")]
	public CellInfoUnitEffectData supportEffect1;
	
	[JsonProperty("support_effect2")]
	public CellInfoUnitEffectData supportEffect2;
	
	[JsonProperty("support_effect3")]
	public CellInfoUnitEffectData supportEffect3;
	
	[JsonProperty("support_effect4")]
	public CellInfoUnitEffectData supportEffect4;
	
	[JsonProperty("support_effect5")]
	public CellInfoUnitEffectData supportEffect5;
	
	[JsonProperty("conflict_effect")]
	public CellInfoUnitEffectData conflictEffect;
}

[Serializable]
public class CellInfoUnitEffectData
{
	public CellEffectType action;
	public int value;
	public bool percent;
}

[Serializable]
public class TerrainUnitEffect
{
	public int atk;
	public int maxHp;
	public int spd;
	public int recoverHp;
	public int blk;
	public int dmg;
	public string note;
}