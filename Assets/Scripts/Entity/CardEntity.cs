using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Serialization;

[Serializable]
public class RuneShardData
{
	public UnitShard[] unitShards;
	public TerrainShard[] terrainShards;
}

[Serializable]
public class RuneEffectDescription
{
	public RuneEffect[] terrainEffects;
}

[Serializable]
public class EnemyDescriptions
{
	public UnitInfo[] enemy;
}

public class DisplayData
{
	public string name = "N/A";
	public string desc = "N/A";
	public string story = "N/A";
	public string confirmMsg = null;
	public List<string> dieScripts=null;
}


[Serializable]
public class UnitShard
{
	public string id;
	public string name;
	public int star;
	public string desc = "???";
	[JsonProperty("desc_es")] public string descEs = "???";
	[JsonProperty("desc_fr")] public string descFr = "???";
	[JsonProperty("desc_ru")] public string descRu = "???";
	[JsonProperty("desc_vi")] public string descVi = "???";
	[JsonProperty("desc_zh")] public string descZh = "???";
	public bool targetEnemy;
	public bool activationAttack;
	public string icon = "Runes/rune_null.png";
	public string note = "";
	public List<RuneShardAITag> aiTags;
	public int pA = 0;
	public int pB = 0;
	public int pC = 0;
	[JsonIgnore] public List<UnitStatus> statusDetails = new List<UnitStatus>();

	public Dictionary<string, DisplayData> LocaleData = new();
	[JsonProperty("name_es")] public string nameEs;
	[JsonProperty("name_fr")] public string nameFr;
	[JsonProperty("name_ru")] public string nameRu;
	[JsonProperty("name_vi")] public string nameVi;
	[JsonProperty("name_zh")] public string nameZh;

	public DisplayData LocaleDisplayData
	{
		get
		{
			if (GameSettingsController.Instance?.gameSettings?.langCode == null)
			{
				LocaleData.ForceAdd("en",new DisplayData{name = "abc",desc = "abc",story = "abc"});
				return LocaleData["en"];
			}

			var langCode = GameSettingsController.Instance.gameSettings.langCode;
			return LocaleData.TryGetValue(langCode, out var value) ? value : LocaleData["en"];
		}
	}

}




[Serializable]
public class TerrainShard
{
	public string id;
	public string name;
	public int star;
	public int priority;
	public int action;
	public string desc = "???";
	[JsonProperty("desc_es")] public string descEs = "???";
	[JsonProperty("desc_fr")] public string descFr = "???";
	[JsonProperty("desc_ru")] public string descRu = "???";
	[JsonProperty("desc_vi")] public string descVi = "???";
	[JsonProperty("desc_zh")] public string descZh = "???";
	public string icon = "Runes/rune_null.png";
	public string note = "";
	public int pA = 0;
	public int pB = 0;
	public int pC = 0;
	public List<RuneShardAITag> aiTags;
	[JsonIgnore] public List<UnitStatus> statusDetails = new List<UnitStatus>();
	
	public Dictionary<string, DisplayData> LocaleData = new();
	[JsonProperty("name_es")] public string nameEs;
	[JsonProperty("name_fr")] public string nameFr;
	[JsonProperty("name_ru")] public string nameRu;
	[JsonProperty("name_vi")] public string nameVi;
	[JsonProperty("name_zh")] public string nameZh;

	public DisplayData LocaleDisplayData
	{
		get
		{
			try
			{
				var langCode = GameSettingsController.Instance.gameSettings.langCode;
				return LocaleData.TryGetValue(langCode, out var value) ? value : LocaleData["en"];
			}
			catch (Exception e)
			{
				return new DisplayData();
			}
		}
	}
}

[Serializable]
public class RuneEffect
{
	public string id;
	public string name;
	public string desc = "???";
	[JsonProperty("desc_vi")] public string descVi = "???";
	[JsonProperty("desc_fr")] public string descFr = "???";
	[JsonProperty("desc_es")] public string descEs = "???";
	[JsonProperty("desc_ru")] public string descRu = "???";
	[JsonProperty("desc_zh")] public string descZh = "???";
	public Dictionary<string, DisplayData> LocaleData = new();
	[JsonProperty("name_vi")] public string nameVi;
	[JsonProperty("name_fr")] public string nameFr;
	[JsonProperty("name_es")] public string nameEs;
	[JsonProperty("name_ru")] public string nameRu;
	[JsonProperty("name_zh")] public string nameZh;

	public DisplayData LocaleDisplayData
	{
		get
		{
			var langCode = GameSettingsController.Instance.gameSettings.langCode;
			return LocaleData.TryGetValue(langCode, out var value) ? value : LocaleData["en"];
		}
	}
}

[Serializable]
public class EnemyDescription
{

}

public class CardInfo
{
	public string id;
	public int cardLoad;
	public UnitShard unitShard;
	public TerrainShard terrainShard;

	public static CardInfo init(string clientId, UnitShard unitShard, TerrainShard terrainShard)
	{
		var card = new CardInfo();
		card.cardLoad = unitShard.star + terrainShard.star;
		card.unitShard = unitShard;
		card.terrainShard = terrainShard;
		card.id = $"{clientId}|{unitShard.id}|{terrainShard.id}";
		return card;
	}

	public static CardInfo init(string cardId)
	{
		var arr = cardId.Split("|");
		var unitShardId = arr[1];
		var terrainShardId = arr[2];

		var unitShard = Common.RuneInfoData.unitShards.FirstOrDefault(x => x.id == unitShardId);
		var terrainShard = Common.RuneInfoData.terrainShards.FirstOrDefault(x => x.id == terrainShardId);
		
		if (unitShard is null || terrainShard is null) return null;

		var card = new CardInfo();
		card.cardLoad = unitShard.star + terrainShard.star;
		card.unitShard = unitShard;
		card.terrainShard = terrainShard;
		card.id = cardId;
		return card;
	}
}
public enum CombatLogicParamType {
	TerrainCount,
	UnitCount,
	BuffCount,
	DebuffCount,
	StatusCount,
	PHpLostCount,
	TurnCount
}
public enum CombatLogicType {
	Target,
	Attack,
	Apply,
	Hurt,
	Heal,
	OnTurn,
	OnHit,
	OnHP,
	OnKill,
	OnSummon,
	OnEffect,
	OnAttack ,
	ZeroBuff,
	ZeroDebuff,
	Remove
}
public interface CombatLogicBlock {
	public CombatLogicType Type {get; }
}
public class CombatLogic {
	public static readonly Dictionary<string, ElementType> elements = new Dictionary<string, ElementType>() {
		{"fire", ElementType.Fire},
		{"water", ElementType.Water},
		{"earth", ElementType.Earth},
		{"wind", ElementType.Wind}
	};
	public static readonly Dictionary<string, CombatStat> stats = new Dictionary<string, CombatStat>() {
		{"atk", CombatStat.Atk},
		{"hp", CombatStat.Hp},
		{"spd", CombatStat.Spd},
		{"crit", CombatStat.Crit},
		{"eva", CombatStat.Eva},
	};
	public CombatLogicType Type;
	public List<string> Params = new List<string>();
	public static List<int> String2NumArray(string text) {
		var rs = new List<int>();
		foreach(var item in text.TrimStart('[').TrimEnd(']').Split(',')) {
			var number = 0;
			if (int.TryParse(item, out number)) {
				rs.Add(number);
			}else {
				rs.Add(0);
			}
		}
		return rs;
	} 
	public static List<string> String2StringArray(string text) {
		return text.TrimStart('[').TrimEnd(']').Split(',').Select(item => item.Trim()).ToList();
	} 
}
public enum CombatTargetSide {
	Ally,
	Enemy
}
public enum CombatTarget {
	One,
	Other,
	OneNext,
	OneNextAll,
	AllNone,
	AllOne,
}
public enum CombatConditionalStat {
	// No,
	HpHi,
	HpLo,
	AtkHi,
	AtkLo,
	SpdHi,
	SpdLo,
	CritHi,
	CritLo
}
public class CombatTargetLogicBlock: CombatLogicBlock {
	private static readonly Dictionary<string, CombatTargetSide> combatTargetSides = new Dictionary<string, CombatTargetSide>() {
		{"Ally", CombatTargetSide.Ally},
		{"Enemy", CombatTargetSide.Enemy}
	};

	private static readonly Dictionary<string, CombatTarget> combatTargetTargets = new Dictionary<string, CombatTarget>() {
		{"one", CombatTarget.One},
		{"other", CombatTarget.Other},
		{"one-next", CombatTarget.OneNext},
		{"one-next-all", CombatTarget.OneNextAll},
		{"all-none", CombatTarget.AllNone},
		{"all-one", CombatTarget.AllOne}
	};

	private static readonly Dictionary<string, CombatConditionalStat> combatTargetStats = new Dictionary<string, CombatConditionalStat>() {
		{"hp-hi", CombatConditionalStat.HpHi},
		{"hp-lo", CombatConditionalStat.HpHi},
		{"atk-hi", CombatConditionalStat.AtkHi},
		{"atk-lo", CombatConditionalStat.AtkLo},
		{"spd-hi", CombatConditionalStat.SpdHi},
		{"spd-lo", CombatConditionalStat.SpdLo},
		{"crit-hi", CombatConditionalStat.CritHi},
		{"crit-lo", CombatConditionalStat.CritLo},
	};

	public CombatTargetSide side;
	public CombatTarget target = CombatTarget.One;
	public CombatConditionalStat? stat =null;
	public ElementType? element = null;
	public string status = null;
	public CombatTargetLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		side = combatTargetSides[blockParams[0]];
		target = combatTargetTargets[blockParams[1]];
		stat = combatTargetStats[blockParams[2]];
		element = CombatLogic.elements[blockParams[3]];
		status = blockParams[4]; 
	}

    public CombatLogicType Type { get => CombatLogicType.Target; }
}
public class CombatCalculationBlock {

}
public enum CombatStatObject {
	Self,
	Target
}
public enum CombatStat {
	Atk,
	Hp,
	Spd,
	Crit,
	Eva
}
public class CombatAttackLogicBlock: CombatLogicBlock {
	public List<int> aoe = new List<int> {0};
	public CombatCalculationBlock num;
	public CombatStat stat = CombatStat.Atk;
    public CombatLogicType Type { get => CombatLogicType.Attack; }


	public CombatAttackLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		aoe = CombatLogic.String2NumArray(blockParams[0]);
		stat = CombatLogic.stats[blockParams[2]];
	}
}
public class CombatApplyFxLogicBlock: CombatLogicBlock {
    public CombatLogicType Type { get => CombatLogicType.Apply; }

	public List<string> statusIds = new List<string>();
	public List<int> amount = new List<int>();
	public List<int> duration = new List<int>();
	public List<int> chance = new List<int>();

	public CombatApplyFxLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		statusIds = CombatLogic.String2StringArray(blockParams[0]);
		amount = CombatLogic.String2NumArray(blockParams[1]);
		duration = CombatLogic.String2NumArray(blockParams[2]);
		chance = CombatLogic.String2NumArray(blockParams[3]);
	}
}
public class CombatHurtLogicBlock: CombatLogicBlock {
    public CombatLogicType Type { get => CombatLogicType.Hurt; }

	public int num = 0;
	public CombatHurtLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		int.TryParse(blockParams[0], out num);
	}
}
public class CombatHealLogicBlock: CombatLogicBlock {
    public CombatLogicType Type { get => CombatLogicType.Heal; }

	public CombatCalculationBlock num;
	public CombatStat stat = CombatStat.Atk;
	public CombatStatObject statObject = CombatStatObject.Self;

	private static readonly Dictionary<string, CombatStatObject> healTargets = new Dictionary<string, CombatStatObject>() {
		{"self", CombatStatObject.Self},
		{"target", CombatStatObject.Target}
	};
	public CombatHealLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		stat = CombatLogic.stats[blockParams[1]];
		statObject = healTargets[blockParams[2]];
	}
}
public class CombatRemoveFxLogicBlock: CombatLogicBlock {
    public CombatLogicType Type { get => CombatLogicType.Remove; }

	public List<string> statusIds = new List<string>();
	public List<int> turn = new List<int>();
	public List<int> stack = new List<int>();
	public CombatRemoveFxLogicBlock(
		string data
	) {
		var blockParams = data.Trim().Split(",").Select(item => item.Trim()).ToList();
		statusIds = CombatLogic.String2StringArray(blockParams[0]);
		turn = CombatLogic.String2NumArray(blockParams[1]);
		stack = CombatLogic.String2NumArray(blockParams[2]);
	}
}

