using System;
using System.Collections.Generic;
using Newtonsoft.Json;

[Serializable]
public class GearInfo
{
	public string id;
	public string name;
	public int type;
	public int level;
	public int atk;
	public int hp;
	public int spd;
	public List<DescListInfo> descList;
	public GearImgInfo img;
	
	public Dictionary<string, DisplayData> LocaleData = new();
	
	public DisplayData LocaleDisplayData => LocaleData[GameSettingsController.Instance.gameSettings.langCode];

	
}

[Serializable]
public class DescListInfo
{
	public string content;
}

[Serializable]
public class GearImgInfo
{
	public string uri;
	public float rotate;
}

[Serializable]
public class GearUpgradeInfo
{
	[JsonProperty("R-01")]
	public int gold = 0;
	[JsonProperty("R-11")]
	public int smithingIron = 0;
	public int blueprint = 0;
	public int level;
	[JsonProperty("success_rate")] 
	public float successRate = 1;
	[JsonProperty("unlock_sub_stat_1")]
	public bool unlockSubStat1;
	[JsonProperty("unlock_sub_stat_2")]
	public bool unlockSubStat2;
}
