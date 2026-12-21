using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using Nakama;
using Nakama.TinyJson;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using TaskStatus = BaseTutorial.TaskStatus;

[Serializable]
public class GameStorage
{
	[JsonIgnore] public Dictionary<string, RpcResource> Resources => getResourceByCategory(ResourceCategories.Resource);
	[JsonIgnore] public Dictionary<string, RpcResource> Features => getResourceByCategory(ResourceCategories.Feature);
	[JsonIgnore] public Dictionary<string, RpcResource> MapSlots => getResourceByCategory(ResourceCategories.Map_Slot);

	[JsonIgnore]
	public Dictionary<string, RpcResource> Blueprints => getResourceByCategory(ResourceCategories.Blueprint);

	[JsonIgnore] public Dictionary<string, RpcResource> Buildings => getResourceByCategory(ResourceCategories.Building);

	[JsonIgnore]
	public Dictionary<string, RpcResource> BuildingsOnMap => getResourceByCategory(ResourceCategories.BuildingOnMap);

	[JsonIgnore] public Dictionary<string, RpcResource> Units => getResourceByCategory(ResourceCategories.Unit);
	[JsonIgnore] public Dictionary<string, RpcResource> CardRunes => getResourceByCategory(ResourceCategories.Card);
	[JsonIgnore] public List<RpcGearLevel> GearLevels = new List<RpcGearLevel>();
	[JsonIgnore] public List<RpcResourceShard> Gears = new List<RpcResourceShard>();
	[JsonIgnore] public Dictionary<string, RpcAchievements> QuestDictionary = new Dictionary<string, RpcAchievements>();
	[JsonIgnore] public List<RpcAchievement> BattlePassTierRewards = new List<RpcAchievement>();
	[JsonIgnore] public List<BattlePass> BattlePassInfo = new List<BattlePass>();

	[JsonIgnore] public List<Tutorial> Tutorials => getTutorial();
	
	[JsonIgnore] public UserProgress UserProgress => getUserProgress();

	private ServerConfig _serverConfig;
	public UnitLevelUpgradeResourceConfig unitLevelUpgradeResourceConfig;
	
	[JsonIgnore] public RpcCastle MainHall = null;

	// public Dictionary<string, BuildingProperty> Resources = new Dictionary<string, BuildingProperty>();
	public string languageCode;
	public string clientId;
	public List<UnitEquipmentData> equipments;
	public List<CardUnitInfo> cards;
	public bool syncCardToServer;

	public static int MainHallLevel = 0;

	public List<string> GameUnits
	{
		get
		{
			var list = new List<string>();

			if (Units is null) return list;

			var temp = Units.Values.Select(x => x.ResourceId).ToList();
			foreach (var s in temp)
			{
				if (list.Contains(s)) continue;
				list.Add(s);
			}

			return list;
		}
	}

	public int heroLevel;

	// Steps Order: 1 -> 3 -> 4 -> 2
	[FormerlySerializedAs("isGuideViewed")] public Dictionary<string, bool> isGuideView = new Dictionary<string, bool>()
	{
		{ "1", false },
		{ "2", false },
		{ "3", false },
		{ "4", false },
		{ "5", false },
	};
	 public Dictionary<string, bool> currentIndexRewardArena = new Dictionary<string, bool>()
	{
		{ "1", false },
		{ "2", false },
		{ "3", false },
		{ "4", false },
		{ "5", false },
	};
	public int gameGuideState = 8; // 0 hand rune; 1 rune bg; 2 hand campaign; 3 done

	private Dictionary<ResourceCategories, Dictionary<string, RpcResource>> _gameResources =
		new Dictionary<ResourceCategories, Dictionary<string, RpcResource>>();

	// Tutorial
	public int gameModeUnlockedIndex = 4;

	public bool tutorialArenaCompleted = true;
	public bool tutorialTowerCompleted = true;
	public bool tutorialWaveDefenseCompleted = true;
	public bool tutorialRougeLikeCompleted = true;

	// End Tutorial
	
	// Base Tutorial
	public BaseTutorialMissionProgressList baseTutorialMissionProgressList = new BaseTutorialMissionProgressList(
		new List<BaseTutorialMissionProgress>()
		{
			new(
				id: "NV1",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV2",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV3",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV4",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV5",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV6",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV7",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			),
			new (
				id: "NV8",
				taskStatusList: new List<TaskStatus>()
				{
					new (false),
					new (false)
				}
			)
		}
	);

	// End Base Tutorial
	
	// Building Slot 
	public Dictionary<string, DateTime> BuildingSlotUnlocked = new Dictionary<string, DateTime>(){};
	
	public bool RegisterUnlockedBuildingSlot(string slotId)
	{
		if (
			Common.gameConfig.GameStorage.BuildingSlotUnlocked.ContainsKey(slotId)
		)
			return false;
		
		Common.gameConfig.GameStorage.BuildingSlotUnlocked.Add(slotId,DateTime.Now);

		return true;
	}
	
	// End Building Slot 
	
	// Start Hero Slot Order
	public List<string> HeroSlotOrders = new List<string>() { };
	
	public void SetHeroOrder(string id, int order)
	{
		// Logger.Info("HeroSlotOrder", $"id {id} || order {order}");

		if (order <= Common.gameConfig.GameStorage.HeroSlotOrders.Count - 1)
		{
			Common.gameConfig.GameStorage.HeroSlotOrders[order] = id;
		}
		else
		{
			Common.gameConfig.GameStorage.HeroSlotOrders.Add(id);
		}
		
	}
	// End Hero Slot Order
	
	public static string LanguageCode
	{
		get
		{
			if (Common.gameConfig is null || Common.gameConfig.GameStorage is null)
				return PlayerPrefs.GetString(PrefKeys.LanguageCode, "en");

			if (string.IsNullOrEmpty(Common.gameConfig.GameStorage.languageCode))
			{
				Common.gameConfig.GameStorage.languageCode = "en";
				PlayerPrefs.SetString(PrefKeys.LanguageCode, "e");
			}

			return Common.gameConfig.GameStorage.languageCode;
		}
	}

	public static List<string> unlockableGameUnits => new List<string>()
	{
		"U-01",
		"U-02",
		"U-03",
		"U-06",
		"U-11",
		"U-12", "U-17", "U-19", "U-50", "U-56", "U-67", "U-68",
		"U-69", "U-51", "U-14", "U-07", "U-47", "U-18", "U-52"
	};

	public delegate void RefreshResourceDelegate(List<ResourceCategories> categories);
	public delegate void ImportCardDelegate();

	private List<RefreshResourceDelegate> _refreshDelegates = new List<RefreshResourceDelegate>();
	private List<ImportCardDelegate> _importCardDelegateDelegates = new List<ImportCardDelegate>();
	
	//==========================================

	public GameStorage(bool initData = false)
	{
		if (!initData) return;
		clientId = Common.genGameId();
		equipments = new List<UnitEquipmentData>();
		cards = new List<CardUnitInfo>();
		languageCode = "en";
	}


	public static void AddRefreshEvent(RefreshResourceDelegate action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (gameStorage._refreshDelegates.Contains(action)) return;
		gameStorage._refreshDelegates.Add(action);
	}

	public static void RemoveRefreshEvent(RefreshResourceDelegate action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (!gameStorage._refreshDelegates.Contains(action)) return;
		gameStorage._refreshDelegates.Remove(action);
	}
	
	public static void AddImportCardEvent(ImportCardDelegate action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (gameStorage._importCardDelegateDelegates.Contains(action)) return;
		gameStorage._importCardDelegateDelegates.Add(action);
	}

	public static void RemoveImportCardEvent(ImportCardDelegate action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (!gameStorage._importCardDelegateDelegates.Contains(action)) return;
		gameStorage._importCardDelegateDelegates.Remove(action);
	}

	public List<Tutorial> getTutorial()
	{
		var tutorialObject = Common.LoadAdvJson<Tutorials>("Jsons/Tutorial",
			false, true);

		return tutorialObject.tutorials.ToList();
	}

	public UserProgress getUserProgress()
	{
		var userProgressObject = Common.LoadAdvJson<UserProgress>("Jsons/UserProgress",
			false, true);

		return userProgressObject;
	}
	
	private static Dictionary<string, RpcResource> getResourceByCategoryStatic (ResourceCategories category)
	{
		var gameResources = Common.gameConfig.GameStorage._gameResources;
		
		if (gameResources is null || !gameResources.ContainsKey(category)) return null;
		
		return gameResources[category];
	}
	private Dictionary<string, RpcResource> getResourceByCategory(ResourceCategories category)
	{
		if (_gameResources is null || !_gameResources.ContainsKey(category)) return null;
		return _gameResources[category];
	}

	public static async Task<bool> ReloadResourceItemById(ResourceCategories category, string userResourceId)
	{
		try
		{
			var rs = await ServerController.Instance.Rpc.ListResourceOnMap(Common.gameConfig.Session,
				new List<string>() { userResourceId });

			var rpcResources = rs.ToList();
			
			if (rpcResources.Any())
			{
				SetResourceItemByCategory(category,rpcResources.FirstOrDefault());
				return true;
			}
		}
		catch (Exception e)
		{
			Logger.Exception(e);
		}
		
		return false;
	}

	private static void SetResourceItemByCategory(ResourceCategories category, RpcResource resource)
	{
		if (resource == null) return;
		
		var resourceDict = getResourceByCategoryStatic(category);
		
		if (resourceDict.ContainsKey(resource?.Id))
		{
			resourceDict[resource.Id] = resource;
		}
			
		Common.gameConfig.GameStorage._gameResources[category] = resourceDict;
		
		var refreshDelegates =  Common.gameConfig.GameStorage._refreshDelegates;
		foreach (var item in refreshDelegates)
		{
			Common.print("refreshDelegates: "+ item);
			item.Invoke(new List<ResourceCategories>(){category});
		}
	}

	public static async Task<Dictionary<string, RpcResource>> GetResourceByCategory(ResourceCategories category)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		var _gameResources = gameStorage._gameResources;

		if (_gameResources.ContainsKey(category)) return _gameResources[category];

		if (!await ReloadResourceByCategory(category)) return null;
		return _gameResources.ContainsKey(category) ? _gameResources[category] : null;
	}

	public static async Task<bool> ReloadResourceByCategory(ResourceCategories category)
	{
		switch (category)
		{
			case ResourceCategories.InitGame:
				return await ReloadResourceByCategories(new List<ResourceCategories>()
				{
					ResourceCategories.Building,
					ResourceCategories.BuildingOnMap,
					ResourceCategories.Resource,
					ResourceCategories.Feature,
					ResourceCategories.Map_Slot,
					ResourceCategories.Unit,
					ResourceCategories.Blueprint,
					ResourceCategories.GearLevel,
					ResourceCategories.Gear,
					ResourceCategories.Card,
				});
			case ResourceCategories.BaseScene:
				await Task.WhenAll(new List<Task>()
				{
					ReloadResourceByCategories(new List<ResourceCategories>()
					{
						ResourceCategories.MainHall
					}),
					ReloadResourceByCategories(new List<ResourceCategories>()
					{
						ResourceCategories.BuildingOnMap
					}),
					ReloadResourceByCategories(new List<ResourceCategories>()
					{
						ResourceCategories.Resource
					}),
					ReloadResourceByCategories(new List<ResourceCategories>()
					{
						ResourceCategories.BattlePassInfo
					}),
					ReloadResourceByCategories(new List<ResourceCategories>()
					{
						ResourceCategories.Quest
					})
				});
				
				return true;
			
				// return await ReloadResourceByCategories(new List<ResourceCategories>()
				// {
				// 	ResourceCategories.MainHall,
				// 	ResourceCategories.BuildingOnMap,
				// 	ResourceCategories.Resource,
				// 	ResourceCategories.BattlePassInfo,
				// 	ResourceCategories.Quest
				// });
			case ResourceCategories.MainHall:
				return await ReloadResourceByCategories(new List<ResourceCategories>()
				{
					ResourceCategories.MainHall,
					ResourceCategories.BuildingOnMap
				});
			case ResourceCategories.Xp:
				
				 await GQLController.Instance.ReloadOwner();
				 return await ReloadResourceByCategories(new List<ResourceCategories>()
				 {
					 ResourceCategories.Xp,
				 });
			case ResourceCategories.UserInfo:
				return await ReloadResourceByCategories(new List<ResourceCategories>()
				{
					ResourceCategories.UserInfo,
				});
			

		}

		return await ReloadResourceByCategories(new List<ResourceCategories>() { category });
	}

	public static async Task<bool> ReloadResourceByCategories(List<ResourceCategories> categories)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		var _gameResources = gameStorage._gameResources;
		var refreshDelegates = gameStorage._refreshDelegates;
		try
		{
			foreach (var oneCategory in categories)
			{
				switch (oneCategory)
				{
					case ResourceCategories.MainHall:
						await GetMyMainHal(true);
						continue;
					case ResourceCategories.GearLevel:
					{
						var rsGearLevels =
							await ServerController.Instance.Rpc.ListGearLevel(Common.gameConfig.Session, "");
						Common.gameConfig.GameStorage.GearLevels = rsGearLevels.ToList();
						continue;
					}
					case ResourceCategories.Gear:
					{
						var rsGears =
							await ServerController.Instance.Rpc.ListResourceShard(Common.gameConfig.Session, "gear");
						Common.gameConfig.GameStorage.Gears = rsGears.ToList();
						continue;
					}
					// case ResourceCategories.BattlePassTierReward:
					// {
					// 	var rsQuests =
					// 		await GetQuestListByCategory(QuestCategories.battlepass_level.ToString());
					// 	
					// 	Common.gameConfig.GameStorage.BattlePassTierRewards = rsQuests;
					// 	continue;
					// }
					case ResourceCategories.BattlePassInfo:
					{
						var rsBattlePass =
							await ServerController.Instance.Rpc.GetBattlePasses(Common.gameConfig.Session);
						
						Common.gameConfig.GameStorage.BattlePassInfo = rsBattlePass?.ToList();
						continue;
					}
					case ResourceCategories.Quest:
					{
						await ReloadQuests();
						ReloadQuestNotify();

						continue;
					}
				}

				var rs = oneCategory == ResourceCategories.BuildingOnMap
					? await ServerController.Instance.Rpc.ListResourceOnMap(Common.gameConfig.Session)
					: await ServerController.Instance.Rpc.ListResource(Common.gameConfig.Session, oneCategory.ToString().ToLower());

				var data = rs.ToDictionary(item => item.Id);
					
				_gameResources[oneCategory] = data;
			}
			Common.gameConfig.RefreshDataEvent(categories);
			foreach (var item in refreshDelegates)
			{
				item.Invoke(categories);
			}
			return true;
		}
		catch (Exception e)
		{
			Logger.Exception(e);
			return false;
		}
	}
	
	public static async Task<bool> ReloadQuests()
	{
		try
		{
			var rs = await ServerController.Instance.Rpc.ListAchievement(Common.gameConfig.Session);
			if (rs is { Count: > 0 }) Common.gameConfig.GameStorage.QuestDictionary = rs;
			return true;
		}
		catch (Exception e)
		{
			return false;
		}
	}

	// public static async Task ReloadQuestCategory(QuestCategories category)
	// {
	// 	var questCategory = await GetQuestListByCategory(category);
	// 	if (questCategory == null) return;
	// 	
	// 	Common.gameConfig.GameStorage.QuestDictionary[category.ToString()].Achievements = questCategory;
	// }

	public static BattlePass GetCurrentBattlePass(List<BattlePass> battlePassList)
	{
		if (battlePassList == null || battlePassList!.Count <= 0) return null;

		return battlePassList.Last();
	}
	
	public static async Task ReloadQuestCategory(string category)
	{
		var questCategory = await GetQuestListByCategory(category);
		if (questCategory == null) return;
		
		Common.gameConfig.GameStorage.QuestDictionary[category].Achievements = questCategory;
	}
	
	public static async Task ReloadQuestById(string id)
	{
		var questDict = await GetQuestById(id);
		if (questDict == null) return;

		var questCategory = questDict.Keys.FirstOrDefault();
		if (questCategory == null) return;
		var questValue = questDict[questCategory].Achievements.FirstOrDefault();
		
		if (questValue == null) return;
		var index = Common.gameConfig.GameStorage.QuestDictionary[questCategory].Achievements.ToList()
			.FindIndex(item => item.Id == questValue.Id);
		if (index < 0) return;
		
		var updatedQuestGroup = Common.gameConfig.GameStorage.QuestDictionary[questCategory].Achievements.Replace(index, questValue);
		Common.gameConfig.GameStorage.QuestDictionary[questCategory].Achievements = updatedQuestGroup;
		
	}

	// public static async Task<List<RpcAchievement>> GetQuestListByCategory(QuestCategories category)
	// {
	// 	try
	// 	{
	// 		var rs = await ServerController.Instance.Rpc.ListAchievement(
	// 			Common.gameConfig.Session,
	// 			category: category.ToString()
	// 		);
	//
	// 		var list = rs?.FirstOrDefault().Value;
	// 		
	// 		return list?.Achievements.ToList();
	// 		
	// 	}
	// 	catch (Exception e)
	// 	{
	// 		return null;
	// 	}
	// }
	
	public static async Task<List<RpcAchievement>> GetQuestListByCategory(string category)
	{
		try
		{
			var rs = await ServerController.Instance.Rpc.ListAchievement(
				Common.gameConfig.Session,
				category: category
			);

			var list = rs?.FirstOrDefault().Value;
			
			return list?.Achievements.ToList();
			
		}
		catch (Exception e)
		{
			return null;
		}
	}
	
	public static async Task<Dictionary<string,RpcAchievements>> GetQuestById(string id)
	{
		try
		{
			var rs = await ServerController.Instance.Rpc.ListAchievement(
				Common.gameConfig.Session,
				achievementId: id
			);
			
			return rs;
		}
		catch (Exception e)
		{
			return null;
		}
	}
	
	public static void SetLanguage(LangCodes code)
	{
		PlayerPrefs.SetString(PrefKeys.LanguageCode, code.ToString());
		if (Common.gameConfig is null || Common.gameConfig.GameStorage is null) return;
		Common.gameConfig.GameStorage.languageCode = code.ToString();
	}

	// Quest Refresh
	private List<Action<bool,bool>> questDelegateList = new List<Action<bool,bool>>(){};

	public static void AddQuestNotifyEvent(Action<bool,bool> action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (gameStorage.questDelegateList.Contains(action)) return;
		gameStorage.questDelegateList.Add(action);
	}

	public static void RemoveQuestNotifyEvent(Action<bool,bool> action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (!gameStorage.questDelegateList.Contains(action)) return;
		gameStorage.questDelegateList.Remove(action);
	}

	public static void ReloadQuestNotify()
	{
		var isClaimableQuest = QuestManager.CheckQuestsIsClaimable();
		var isClaimableBattlePass = QuestManager.CheckQuestsIsClaimable(QuestManager.QuestGroupCategoryType.BattlePass);
		foreach (var questDelegate in Common.gameConfig.GameStorage.questDelegateList)
		{
			questDelegate?.Invoke(isClaimableQuest,isClaimableBattlePass);
		}
		
	}
	public static async Task<RpcCastle> GetMyMainHal(bool refresh = false) {
		if (Common.gameConfig.GameStorage.MainHall != null && !refresh) {
			return Common.gameConfig.GameStorage.MainHall;
		};
		
		try {
			var rs = await ServerController.Instance.Rpc.GetCastle(
				Common.gameConfig.Session
			);
			if (rs != null)
			{
				Common.gameConfig.GameStorage.MainHall = rs;
			}

			return Common.gameConfig.GameStorage.MainHall;
		} catch (Exception e)
		{
			Logger.Exception(e);
			Common.gameConfig.GameStorage.MainHall = null;
			return null;
		}
	}
	private static async void CheckNewData(StorageData data){
			bool NeedSave = false;
			if(!data.data.TryGetValue("currentIndexRewardArena", out JToken rewardArena)){
				Common.gameConfig.GameStorage.currentIndexRewardArena = new Dictionary<string, bool>()
				{
					{ "1", false },
					{ "2", false },
					{ "3", false },
					{ "4", false },
					{ "5", false },
				};
				NeedSave = true;
			}
		//more data soon

		if(NeedSave) await Save();
	}
	public static async Task<bool> Load()
	{
		Logger.NotificationInfo("GameStorage - Init");
		try
		{
			var storageData = await GQLController.Instance.LoadStorage("private", "storage", Common.gameConfig.Owner.id);
			
			if (storageData == null)
			{
				await Save();
				return true;
			}
			Common.gameConfig.GameStorage = storageData.data.ToObject<GameStorage>();

			CheckNewData(storageData);
		
			if (string.IsNullOrEmpty(Common.gameConfig.GameStorage.languageCode))
				Common.gameConfig.GameStorage.languageCode = "en";  
			
			// ReimportCards();
			
			//validate game tutorial
			if (Common.gameConfig.GameStorage.gameGuideState < 4)
				Common.gameConfig.GameStorage.gameGuideState = 0;

			Logger.ValidInfo("GameStorage - Init", "DONE");
			return true;
		}
		catch (Exception e)
		{
			Logger.InvalidInfo("GameStorage", "Failed");
			Logger.Exception(e);
			throw;
		}
	}
	public static async Task<bool> Save()
	{
		await GQLController.Instance.SaveStorage("private", "storage", ToJson(), false);
		Common.print("GameStorage Save Done");
		await GQLController.Instance.SaveStorage("public", "storage", GenPublicStorage(), true);
		Common.print("PublicStorage Save Done");
		return true;
	}

	public static async Task<bool> ReimportCards()
	{
		Common.print("ReimportCards");
		
		if (Common.gameConfig.GameStorage.syncCardToServer)
		{
			return await ReimportCardFromServer();
		}
		
		//remove all card from unit config
		foreach (var item in Common.gameConfig.AccountUnits)
		{
			item.clearCards();
		}
		
		//generate list unit with blank card list
		var unitCards = new Dictionary<string, List<string>>();
		foreach (var item in Common.gameConfig.GameStorage.Units.Values)
		{
			unitCards.Add(item.Id, new List<string>());
		}

		foreach (var card in Common.gameConfig.AccountCards)
		{
			var cardResource = card.resource;
			var unitShardId = cardResource.ResourceId.Split("|")[0];
			var terrainShardId = cardResource.ResourceId.Split("|")[1];

			var cardUntInfo = Common.gameConfig.GameStorage.cards.FirstOrDefault(x => x.unitShardId == unitShardId && x.terrainShardId == terrainShardId);
			
			if(cardUntInfo is null) continue;
			if (string.IsNullOrEmpty(cardUntInfo.unitId)) continue;
			
			var unit = Common.gameConfig.AccountUnits.FirstOrDefault(x => x.unitInfo.id == cardUntInfo.unitId);
			if (unit is null) continue;

			var listCard = unitCards[unit.resource.Id];
			listCard.Add(card.resource.Id);
			
			card.addUnit(unit);
		}

		Common.print("ReimportCards from storage done");
		
		return await SyncCardToServer(unitCards);
		
		
	}

	public static async Task<bool> ReimportCardFromServer()
	{
		try
		{
			var unitResourceIds = Common.gameConfig.GameStorage.Units.Select(x => x.Value.Id);
			var gameUnitCards = await ServerController.Instance.Rpc.ListResourceOnUnit( Common.gameConfig.Session, unitResourceIds.ToArray());
		
			//clear all account cards
			Common.gameConfig.ResetAccountCard();

			//remove all card from unit config
			foreach (var item in Common.gameConfig.AccountUnits)
			{
				item.clearCards();
			}

			foreach (var unitUuid in gameUnitCards.Keys)
			{
				var unitInfo = Common.gameConfig.AccountUnits.FirstOrDefault(x => x.resource.Id == unitUuid);
				if (unitInfo is null) continue;
			
				var currentCards = gameUnitCards[unitUuid];
				foreach (var card in currentCards.Cards)
				{
					var cardInfo = Common.gameConfig.AccountCards.FirstOrDefault(x => x.resource.Id == card.Id);
					cardInfo?.addUnit(unitInfo);
				}
			}

			foreach (var item in Common.gameConfig.GameStorage._importCardDelegateDelegates)
			{
				Common.print("import card delegate: "+ item);
				item.Invoke();
			}
			
			Common.print("ReimportCards from server done");
			return true;
		}
		catch (Exception e)
		{
			Console.WriteLine(e);
			return false;
		}
	}

	//dic key (unitUuid) value (list of CardUuid)
	public static async Task<bool> SyncCardToServer(Dictionary<string, List<string>> unitCards)
	{
		try
		{
			Common.print($"SyncCardToServer {Common.objectToJson(unitCards)}");
			
			var unitResourceIds = Common.gameConfig.GameStorage.Units.Select(x => x.Value.Id);
			var gameUnitCards = await ServerController.Instance.Rpc.ListResourceOnUnit( Common.gameConfig.Session, unitResourceIds.ToArray() );

			var addCardList = new List<Dictionary<string, string>>();
		
			//remove cards first
			foreach (var unitUuid in gameUnitCards.Keys)
			{
				var newCardIds = unitCards.TryGetValue(unitUuid, out var unitCard) ? unitCard : new List<string>();
				var currentCards = gameUnitCards[unitUuid].Cards;
				
				Common.print($" unit {unitUuid}: {string.Join(",", currentCards.Select(x=>x.Id))}");

				foreach (var card in currentCards)
				{
					if(newCardIds.Contains(card.Id)) continue;
					if(!await ServerController.Instance.Rpc.DeleteResourceToUnit(Common.gameConfig.Session, unitUuid, card.Id)) return false;
				}
			
				foreach (var newCardId in newCardIds)
				{
					if(currentCards.Count(x=>x.Id == newCardId) > 0 ) continue;
					addCardList.Add(new Dictionary<string, string>(){ {unitUuid, newCardId} });
				}
				
				Common.print($" new card list: {string.Join(",", addCardList)}");
			}
		
			//add cards
			foreach (var item in addCardList)
			{
				var unitUuid = item.Keys.First();
				var newCardId = item.Values.First();
				Common.print($" adding card {newCardId} > unit {unitUuid}");
				if(!await ServerController.Instance.Rpc.AddResourceToUnit(Common.gameConfig.Session, unitUuid, newCardId)) return false;
			}

			if(!Common.gameConfig.GameStorage.syncCardToServer)
			{
				Common.gameConfig.GameStorage.syncCardToServer = true;
				await GameStorage.Save();
			}
			
			Common.print($"SyncCardToServer DONE");
			return true;
		}
		catch (Exception e)
		{
			Console.WriteLine(e);
			return false;
		}
		
	}
	
	public List<UnitConfig> GetGameUnits() {
		var list = new List<UnitConfig>();
		if (Units is null) return list;
			
		foreach (var unitResource in Units.Values)
		{
			list.Add( new UnitConfig(unitResource, Common.unitInfoData.unitEnemyTroop.First(x=>x.id == unitResource.ResourceId) ));
		}
		return list;
	}

	/// <summary>
	/// Get specific unit configs from list of resource id 
	/// </summary>
	/// <param name="userResourceIds">List of unit stored as user resource id</param>
	/// <returns>List of corresponding unit configs</returns>
	public static List<UnitConfig> GetGameUnits(List<string> userResourceIds)
	{
		try
		{
			return userResourceIds.FindAll(u => u != null).ConvertAll(
				id => Common.gameConfig.AccountUnits.First(item => id == item.resource?.Id)
			);
		}
		catch (Exception)
		{
			return new List<UnitConfig>();
		}
	}
	public static List<string> GetSkullsUnit(List<string> unitID = null){
	    try
		{
			if(unitID == null) unitID = Common.gameConfig.Arena.PlayerData.arenaUnitIds;
			 List<string> skulls = new List<string>();
			var units =  unitID.FindAll(u => u != null).ConvertAll(
				id => Common.gameConfig.AccountUnits.First(item => id == item.unitInfo.id)
			);
 			for(int i = 0; i < units.Count; i++)
              {
                skulls.Add(units[i].cardLoaded + "/" + units[i].unitInfo.liveStat2(units[i].resource.Id)["eql"]);
              }

			return skulls;
		}
		catch (Exception)
		{
			return new List<string>();
		}
	}
	
	public List<CardConfig> GetGameCards()
	{
		var list = new List<CardConfig>();

		if (CardRunes is null) return list;
		foreach (var cardResource in CardRunes.Values)
		{
			list.Add(new CardConfig(cardResource, CardInfo.init($"{cardResource.Id}|{cardResource.ResourceId}")));
		}
		return list;
	}

	/// <summary>
	/// R is talismain
	/// BP is blueprint
	/// </summary>
	/// <param name="unit"></param>
	/// <param name="gearId"></param>
	/// <returns></returns>
	public static GearUpgradeValidationResult ValidateGearUpgrade(UnitConfig unit, string gearId)
    {
        var gearResourceShard = Common.gameConfig.GameStorage.Gears.First(x => x.Id == gearId);
        var gear = Common.jsonToObject<UnitGear>(gearResourceShard.Properties);
        gear.id = gearId;
        if (gear.mainstat == "EQL") gear.mainstat = "RF";
        var gearLevel = GetEquipmentLevel2(unit.resource.Id, gearId);
        //var isMaxLevel = gearLevel >= gear.levels.Count;
        var isMaxLevel = gearLevel >= gear.max_level;
        
        // var gearUpgrade = Common.GearUpgrades.FirstOrDefault(x => x.level == gearLevel+1);
        var gearUpgradeInfo = Common.GetValueOrDefault(Common.gameConfig.ServerGearUpgradeInfo, gearLevel+1);
        var blueprintKeys = new Dictionary<string, string>()
        {
            {"weapon", "R-20"}, {"armor", "R-21"}, {"ring", "R-22"}, {"talisman", "R-23"}
        };
        
        /*Kiểm tra có bất kì universal blueprint nào ko <R-xx>
         Nếu không thì dùng <BP-xx> để nâng cấp - hiển thị*/
        var blueprintResourceId = blueprintKeys[gear.slot];
        if (GetResourceQuantity(blueprintResourceId) <= 0)
        {
	        blueprintResourceId=$"BP{gear.id}";
        }
        
        var gold = GetResourceQuantity("R-01");
        var smithingIron = GetResourceQuantity("R-11");
        var blueprint = Math.Max(GetResourceQuantity(blueprintResourceId), GetBlueprintQuantity($"BP|{gear.id}"));
        if (gearUpgradeInfo == null)
	        return new GearUpgradeValidationResult()
	        {
		        unitConfig = unit,
		        gear = gear,
		        gearUpgradeInfo = null,
		        availableGold = gold,
		        availableSmithinIron = smithingIron,
		        availableBlueprint = blueprint,
		        blueprintResourceId = blueprintResourceId,
		        level = gearLevel,
		        isMaxLevel = isMaxLevel,
		        canUpgrade = false
	        };
        
        var gearUpgrade = new GearUpgradeInfo()
        {
	        successRate = gearUpgradeInfo.Rate / 100f,
	        gold = gearUpgradeInfo.Resources.FirstOrDefault(r => r.Id == "R-01")?.Quantity ?? 0,
	        smithingIron = gearUpgradeInfo.Resources.FirstOrDefault(r =>r.Id == "R-11")?.Quantity ?? 0,
	        blueprint = gearUpgradeInfo.Blueprint
        };
        var hasEnoughGold = gearUpgrade.gold < 1 || 
                            (gold >= gearUpgrade.gold && gearUpgrade.gold > 0);
        var hasEnoughtSmithingIron = gearUpgrade.smithingIron < 1 ||
                                     (smithingIron >= gearUpgrade.smithingIron && gearUpgrade.smithingIron > 0);
        var hasEnoughBlueprint = gearUpgrade.blueprint < 1 || 
                                 (gearUpgrade.blueprint > 0 && blueprint >= gearUpgrade.blueprint);

        return new GearUpgradeValidationResult()
        {
            unitConfig = unit, 
            gear = gear,
            gearUpgradeInfo = gearUpgrade,
            availableGold = gold,
            availableSmithinIron = smithingIron,
            availableBlueprint = blueprint,
            blueprintResourceId = blueprintResourceId,
            level = gearLevel,
            isMaxLevel = isMaxLevel, 
            canUpgrade = !isMaxLevel &&
                         hasEnoughBlueprint && 
                         hasEnoughGold && 
                         hasEnoughtSmithingIron
        };
    }
	
	
	public static RewardType GetRewardTypeByResourceId(string resourceId) {
		switch(resourceId) {
			case "R-31":
				return RewardType.Rune;
			// case "R-29":
			// 	return RewardType.Unit;
			case "point":
				return RewardType.TaskPoint;
			case "xp":
				return RewardType.XP;
			default:
				return RewardType.Resource;
		}
	}
	public static string ToJson()
	{
		//store card/unit to storage
		Common.gameConfig.GameStorage.cards.Clear();
		foreach (var item in Common.gameConfig.AccountCards)
		{
			Common.gameConfig.GameStorage.cards.Add(new CardUnitInfo()
			{
				cardId = item.cardInfo.id,
				unitId = item.unit == null ? "" : item.unit.unitInfo.id
			});
		}
		var json = JsonConvert.SerializeObject(Common.gameConfig.GameStorage);

		Logger.Info("ToJson", json);
		return json;
	}

	public static void LoadFromJson(string json)
	{
		Common.gameConfig.GameStorage = JsonConvert.DeserializeObject<GameStorage>(json);
	}

	public void EarnResource(string resourceId, int quantity = 0) {
		
		var resource = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x => x.ResourceId == resourceId);

		if (resource is null) return;

		resource.Count = resource.Count + quantity;

		//TODO: use api earn resource instead

	} 
	public static int GetResourceQuantity(string resourceId) 
	{
		var resource = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x => x.ResourceId == resourceId);
		return resource?.Count ?? 0;
	}
	
	public static int GetBlueprintQuantity(string resourceId) 
	{
		var resource = Common.gameConfig.GameStorage.Blueprints.Values.FirstOrDefault(x => x.ResourceId == resourceId);
		return resource?.Count ?? 0;
	}
	
	public void UseResource(string resourceId, int quantity = 1) {
		var resource = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x => x.ResourceId == resourceId);

		if (resource is null) return;
		resource.Count = resource.Count - quantity;
	} 
	public static bool CanUnlockCard() {
		return Common.genCardList(Common.gameConfig.GameStorage.clientId,
			excludedCardIds: Common.gameConfig.AccountCards.Select(x => x.cardInfo.id).ToList()).Count > 0;
	}
	public static string UnlockRandomCard() {
		CardInfo card = null;
		var cardList = Common.genCardList(Common.gameConfig.GameStorage.clientId,
			excludedCardIds: Common.gameConfig.AccountCards.Select(x => x.cardInfo.id).ToList());
		if(cardList.Count > 0)
		{
			card = cardList[Common.random.Next(cardList.Count)];
			UnlockCard(card.id);
		}
		return card?.id;
	}
	public static string UnlockRandomUnit() {
		// Prevent getting owned units
		var excludedUnitIds = unlockableGameUnits.Where(
			id => !Common.gameConfig.GameStorage.GameUnits.Contains(id)).ToList();

		var realUnlockableUnitId = Common.GetSampleFromList(excludedUnitIds, 1).First();
		UnlockUnit(realUnlockableUnitId);
		return realUnlockableUnitId;
	}
	public static void UnlockUnit(string unitId)
	{
		if (Common.gameConfig.GameStorage.GameUnits.Contains(unitId)) return;
		Common.gameConfig.GameStorage.GameUnits.Add(unitId);
	}
	
	public static void UnlockCard(string cardId)
	{
		var arr = cardId.Split("|");
		var orgCardId = $"{Common.gameConfig.clientId}|{arr[^2]}|{arr[^1]}";
		
		if (Common.gameConfig.GameStorage.cards.Count(x => x.cardId == orgCardId) > 0) return;
		
		Logger.Info("Card unlocked", $"{cardId}");
		Common.gameConfig.GameStorage.cards.Add(new CardUnitInfo()
		{
			cardId = orgCardId,
			unitId = ""
		});

		ReimportCards();
	}
	
	public static ReturnSet UpgradeEquipment(string unitId, string equipmentId)
	{
		var item = new UnitEquipmentData() { unitId = unitId, equipmentId = equipmentId, level = 1 };
		var rs = Common.gameConfig.GameStorage.equipments.Where(x => x.equipmentId == equipmentId && x.unitId == unitId).ToList();
		if (rs.Count == 0)
		{
			Common.gameConfig.GameStorage.equipments.Add(item);
			return new ReturnSet(true, item);
		}

		item = rs.First();
		if (item.level == 15) return new ReturnSet(false, item);
		item.level++;
		return new ReturnSet(true, item);
	}


	public static int GetEquipmentLevel2(string userResourceId, string GearId)
	{
		var rs = Common.gameConfig.GameStorage.GearLevels.FirstOrDefault(x => x.GearId == GearId && x.Id == userResourceId);
		Common.print($"GetEquipmentLevel2 {GearId} {userResourceId} {rs.ToJson()}");
		return rs?.Level ?? 0;
	}
		
	public static int GetEquipmentLevel(string unitId, string equipmentId, List<UnitEquipmentData> customEquipments = null)
	{
		var equipments = customEquipments ?? Common.gameConfig.GameStorage.equipments;
		var rs = equipments.Where(x => x.equipmentId == equipmentId && x.unitId == unitId).ToList();
		if (rs.Count == 0)
		{
			// Logger.InvalidInfo("GetEquipmentLevel", "Equipment not found");
			return 0;
		}

		var item = rs.First();
		return item.level;
	}

	public static PublicStorage GetPublicStorage2()
	{
		var publicStorage = new PublicStorage
		{
			unitLiveStats = new List<UnitLiveStat>()
		};

		foreach (var unitLiveStat in from item in Common.gameConfig.AccountUnits 
		         let liveStat = item.unitInfo.liveStat2(item.resource.Id) 
		         select new UnitLiveStat
		         {
			         id = item.unitInfo.id,
			         userResourceId = item.resource?.Id,
			         hp = liveStat["hp"],
			         atk = liveStat["atk"],
			         spd = liveStat["spd"],
			         eql = liveStat["eql"],
			         star = item.resource?.Star ?? item.star,
			         privateId = item.resource?.Id ?? Common.genGameId()
		         })
		{
			publicStorage.unitLiveStats.Add(unitLiveStat);
		}

		return publicStorage;
	}
	
	public static PublicStorage GetPublicStorage2(List<string> unitIds)
	{
		var rs = new PublicStorage();
		var list = Common.gameConfig.AccountUnits;
		if (list.Count < 1  && Application.isEditor) list = Common.gameConfig.Units;
		
		foreach (var id in unitIds)
		{
			var config = list.FirstOrDefault(u => u.unitInfo.id == id);
			if (config == null) continue;
			var liveStat = config.unitInfo.liveStat2(config.resource?.Id);
			rs.unitLiveStats.Add(new UnitLiveStat
			{
				id = config.unitInfo.id,
				userResourceId = config.resource?.Id,
				hp = liveStat["hp"],
				atk = liveStat["atk"],
				spd = liveStat["spd"],
				star = config.resource?.Star ?? config.star,
				eql = liveStat["eql"],
				privateId = config.resource?.Id ?? Common.genGameId()
			});
		}

		return rs;
	}
	
	public static PublicStorage GetPublicStorage( List<UnitEquipmentData> customEquipments = null)
	{
		var publicStorage = new PublicStorage
		{
			unitLiveStats = new List<UnitLiveStat>()
		};

		foreach (var unitLiveStat in from item in Common.gameConfig.AccountUnits 
		         let liveStat = item.unitInfo.liveStat(customEquipments:customEquipments) 
		         select new UnitLiveStat
		         {
			         id = item.unitInfo.id,
			         hp = liveStat["hp"],
			         atk = liveStat["atk"],
			         spd = liveStat["spd"],
			         eql = liveStat["eql"]
		         })
		{
			publicStorage.unitLiveStats.Add(unitLiveStat);
		}

		return publicStorage;
	}
	public static string GenPublicStorage()
	{
		return JsonConvert.SerializeObject(GetPublicStorage());
	}

	public static async Task<ServerConfig> GetServerConfig()
	{
		var serverConfig = Common.gameConfig.GameStorage._serverConfig;

		if (serverConfig is not null && !(DateTime.Now.Subtract(serverConfig.lastUpdateTime).TotalHours > 1))
			return serverConfig;
		
		var stringConfig = await ServerController.Instance.Rpc.GetParameter( "game_config");
		serverConfig = string.IsNullOrEmpty(stringConfig) ? new ServerConfig() { debugMode = false, lastUpdateTime = DateTime.Now} : Common.jsonToObject<ServerConfig>(stringConfig);
		Common.gameConfig.GameStorage._serverConfig = serverConfig;

		return serverConfig;
	}

	public static async Task<UnitLevelUpgradeResourceConfig> GetUnitLevelUpgradeResource()
	{
		var serverConfig = Common.gameConfig.GameStorage.unitLevelUpgradeResourceConfig;

		if (serverConfig is not null && !(DateTime.Now.Subtract(serverConfig.lastUpdateTime).TotalHours > 1))
			return serverConfig;
		
		var stringConfig = await ServerController.Instance.Rpc.GetParameter( "unit_level_upgrade_resource");
		serverConfig = string.IsNullOrEmpty(stringConfig) ? new UnitLevelUpgradeResourceConfig() { lastUpdateTime = DateTime.Now} : Common.jsonToObject<UnitLevelUpgradeResourceConfig>(stringConfig);
		
		Common.gameConfig.GameStorage.unitLevelUpgradeResourceConfig = serverConfig;
		
		return serverConfig;
	}

	public static async Task<bool> IsInDebugMode()
	{
		if (Application.isEditor || ServerController.IsDevServer) return true;
		var serverConfig = await GetServerConfig();
		return serverConfig.debugMode &&
		       serverConfig.debugUsers.Contains(Common.gameConfig.Owner.name);
	}
	
	public static async Task<float> GetDragMergeDelay()
	{
		try
		{
			var serverConfig = await GetServerConfig();

			return serverConfig.dragMergeDelay;
		}
		catch (Exception e)
		{
			Logger.Exception(e);
		}
		return -1.0f;
	}

	//difficulty: easy, normal, hard
	public static List<string> GetEnemyIdByDifficulty(string difficulty = "easy", List<string> excludedIds = null)
	{
		List<string> rs = null;
		switch (difficulty.ToLower())
		{
			case "normal":
				rs = new List<string>() 
				{
					"M-04", 
					"M-13", 
					"M-18", 
					"M-26", 
					"M-36", 
					"M-54", 
					"M-55", 
					"M-10", 
					"M-53", 
					"M-56", 
					"M-21", 
					"M-15", 
					"M-07", 
					"M-58", 
					"M-16", 
					"M-57", 
					"M-14", 
					"M-27", 
					"M-37", 
					"M-29", 
					"M-32", 
					"M-35", 
					"M-52"
				};
				break;
			case "hard":
				rs = new List<string>()
				{ "M-48", 
					"M-12", 
					"M-23", 
					"M-09", 
					"M-01", 
					"M-51", 
					"M-39", 
					"M-19", 
					"M-59", 
					"M-33", 
					"M-03", 
					"M-49", 
					"M-20", 
					"M-34", 
					"M-38", 
					"M-05", 
					"M-17", 
					"M-08", 
					"M-50", 
					"M-24"};
				break;
			case "easy":
			default:
				rs = new List<string>() { "M-28",
					"M-44",
					"M-47",
					"M-40",
					"M-31",
					"M-11",
					"M-46",
					"M-06",
					"M-02",
					"M-25",
					"M-43",
					"M-30",
					"M-41",
					"M-22",
					"M-42",
					"M-45"};
				break;
		}
		return rs.Except(excludedIds ?? new List<string>()).ToList();
	}
	
	
}


[Serializable]
public class UnitEquipmentData
{
	public string unitId;
	public string equipmentId;
	public int level;
}

[Serializable]
public class CardUnitInfo
{
	public string cardId;
	public string unitId;
	[JsonIgnore]
	public string unitShardId => cardId.Split("|")[1];
	[JsonIgnore]
	public string terrainShardId => cardId.Split("|")[2];
}


[Serializable]
public class UnitLiveStat
{
	public string privateId = Common.genGameId();
	public string id;
	public string userResourceId;
	public int atk;
	public int hp;
	public int spd;
	public int eql;
	public int star;
}

[Serializable]
public class PublicStorage
{
	public List<UnitLiveStat> unitLiveStats = new List<UnitLiveStat>() ;
}
