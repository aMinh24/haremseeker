using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Linq;
using Game;
using HaremSeeker.Contracts;

public enum GameModeLog
{
	pvp, pve, wave, tower, rougelike
}
[Serializable]
public class GameActionHistory {

	public Dictionary<string, int> unitKills = new Dictionary<string, int>();
	public List<MatchData> matchPlayed = new List<MatchData>();
	public Dictionary<GameMode, int> wonMatchs = new Dictionary<GameMode, int> {
		{GameMode.Campaign, 0},
		{GameMode.Host, 0},
		{GameMode.Client, 0},
		{GameMode.Tower, 0},
	};
	public Dictionary<GameMode, int> lostMatchs = new Dictionary<GameMode, int> {
		{GameMode.Campaign, 0},
		{GameMode.Host, 0},
		{GameMode.Client, 0},
		{GameMode.Tower, 0},
	};
	public List<GearUpgradeData> gearUpgrades = new List<GearUpgradeData>();
	public bool isV2Validated = false;


    private bool _isLoaded = false;
 //    public async Task<bool> Load()
	// {
	// 	GameActionHistory data = null;
	// 	try
	// 	{
	// 		var storageData = await GQLController.Instance.LoadStorage("private", "actionHistory", Common.gameConfig.Owner.id);
	// 		if (storageData == null)
	// 		{
	// 			_isLoaded = false;
	// 			return false;
	// 		}
 //
	// 		data = storageData.data.ToObject<GameActionHistory>();
 //
	// 		var validatedData = ValidateV2Data(data);
	// 		if (validatedData != null) {
	// 			data = validatedData;
	// 		}
	// 		_isLoaded = true;
	// 	}
	// 	catch (Exception e)
	// 	{
 //            Logger.Exception(e);
	// 		data = new GameActionHistory();
	// 	}
	// 	unitKills = data.unitKills;
	// 	matchPlayed = data.matchPlayed;
	// 	gearUpgrades = data.gearUpgrades;
	// 	Logger.ValidInfo("GameStats - Init", "DONE");
	// 	return true;
	// }

 //    private GameActionHistory ValidateV2Data(GameActionHistory data) {
	// 	if (isV2Validated) return null;
	// 	var modes = wonMatchs.Keys.ToList();
	// 	foreach(var mode in modes) {
	// 		wonMatchs[mode] = data.matchPlayed.Where(item => item.gameMode == mode && item.result).Count();
	// 		lostMatchs[mode] = data.matchPlayed.Where(item => item.gameMode == mode && !item.result).Count();
	// 	}
	// 	data.matchPlayed.Clear();
	// 	isV2Validated = true;
	// 	return data;
	// }
 //    public async Task<bool> Save()
	// {
	// 	try
	// 	{
	// 		await GQLController.Instance.SaveStorage("private", "actionHistory", JsonConvert.SerializeObject(this), false);
 //            Logger.Info("ActionHistory/Save", "OK");
	// 		return true;
	// 	}
	// 	catch (Exception e)
	// 	{
 //            Logger.Exception(e);
 //            return false;
	// 	}
	// }
 //    public void Kill(string unitId) {
	// 	if (!unitKills.ContainsKey(unitId)) {
	// 		unitKills.Add(unitId, 0);
	// 	}
 //        unitKills[unitId] +=1;
 //    }
	// public void Upgrade(string gearId, string unitId, int toLv, bool result) {
	// 	gearUpgrades.Add(new GearUpgradeData {
	// 		id = gearId,
	// 		unitId = unitId,
	// 		toLv = toLv,
	// 		result = result
	// 	});
	// }
	public async Task Play(
		GameMode mode,
		bool result, 
		int mapIndex, 
		string mapId = null,
		string stageId = null,
		CampaignRank? rank = null,
		string opponentUserId = null,
		DateTime? startedAt = null, 
		DateTime? endedAt = null,
		string matchId = null, 
		string metadata = "{}",
		bool revalidate = true)
	{

		var logByGameMode = new Dictionary<GameMode, GameModeLog>()
		{
			{ GameMode.Campaign , GameModeLog.pve},
			{ GameMode.Client , GameModeLog.pvp},
			{ GameMode.Host , GameModeLog.pvp},
			{ GameMode.WaveDefense , GameModeLog.wave},
			{ GameMode.Tower , GameModeLog.tower},
			{GameMode.RogueLike, GameModeLog.rougelike}
		};

		var newPlayedMatch = new MatchData {
			gameMode = mode,
			rank = rank,
			stageId = stageId,
			result = result,
			mapId = mapId,
			mapIndex = mapIndex,
			userId = opponentUserId,
			startedAt = startedAt ?? DateTime.Now,
			endedAt = endedAt ?? DateTime.Now,
		};

		// Upload to db
        await ServerController.Instance.RpcClient.CreateRsMatchPlayed(
            Common.gameConfig.Session,
            new RsMatch {
				CreateTime=  newPlayedMatch.startedAt.ToString(),
				OpponentId = opponentUserId,
				MatchId = matchId,
				GameMode =  logByGameMode[newPlayedMatch.gameMode].ToString(),
				StatusCode = result ? 1 : 0,
				UserId = Common.gameConfig.Owner.id, 
				Metadata= metadata, 
				StatusMsg = result ? "WIN" : "LOSE"
            }
        );
		if (opponentUserId != null) {
			await Common.gameConfig.Chat.AddToRecentPlayer(opponentUserId);
		}
		// if (!revalidate) return;
		// if (!result) return;
		// switch(mode) {
		// 	case GameMode.Client:
		// 	case GameMode.Server:
		// 		Common.gameConfig.QuestManager.ValidateQuestsByType(QuestType.WinPVPMatch);
		// 		break;
		// 	case GameMode.Tower:
		// 		Common.gameConfig.QuestManager.ValidateQuestsByType(QuestType.WinTowerMatch);
		// 		break;
		// }
	}
}

public class QuestClaimingData {
	public string id;
	public DateTime finishedAt = DateTime.Now;
}
public class UnitKillData {
	public string id; 
	public GameMode gameMode;
	public DateTime createdAt = DateTime.Now;
}
public class GearUpgradeData {
	public string id;
	public string unitId;
	public int toLv;
	public DateTime createdAt = DateTime.Now;
	public bool result = true;
}
public class MatchData {
	public int mapIndex;
	public string mapId = null;
	public string userId = null;
	public GameMode gameMode;
	public CampaignRank? rank = null;
	public string stageId = null;
	public DateTime startedAt = DateTime.Now;
	public DateTime endedAt = DateTime.Now;
	public bool result;
}
