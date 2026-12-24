using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using HaremSeeker.Core.Messaging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;
using TaskStatus = BaseTutorial.TaskStatus;

[Serializable]
public partial class GameStorage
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
	
	
	// End Building Slot 
	
	// Start Hero Slot Order
	public List<string> HeroSlotOrders = new List<string>() { };
	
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


	[Obsolete("Use GameMessenger.Global.Subscribe<ResourcesRefreshedMessage> instead.")]
	public static void AddRefreshEvent(RefreshResourceDelegate action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (gameStorage._refreshDelegates.Contains(action)) return;
		gameStorage._refreshDelegates.Add(action);
	}

	[Obsolete("Use GameMessenger.Global.Subscribe<ResourcesRefreshedMessage> instead.")]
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
	
	
	public static async Task<bool> ReloadQuests()
	{
		try
		{
			var rs = await ServerController.Instance.RpcClient.ListAchievement(Common.gameConfig.Session);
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
	// 		var rs = await ServerController.Instance.RpcClient.ListAchievement(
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
			var rs = await ServerController.Instance.RpcClient.ListAchievement(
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
			var rs = await ServerController.Instance.RpcClient.ListAchievement(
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

	[Obsolete("Use GameMessenger.Global.Subscribe<QuestNotifyMessage> instead.")]
	public static void AddQuestNotifyEvent(Action<bool,bool> action)
	{
		var gameStorage = Common.gameConfig.GameStorage;
		if (gameStorage.questDelegateList.Contains(action)) return;
		gameStorage.questDelegateList.Add(action);
	}

	[Obsolete("Use GameMessenger.Global.Subscribe<QuestNotifyMessage> instead.")]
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
		GameMessenger.Global.Publish(new QuestNotifyMessage(isClaimableQuest, isClaimableBattlePass));
		foreach (var questDelegate in Common.gameConfig.GameStorage.questDelegateList)
		{
			questDelegate?.Invoke(isClaimableQuest,isClaimableBattlePass);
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
		EnsureDomainHookRegistered();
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
		if (Logger.EnableVerboseLogs) Common.print("GameStorage Save Done");
		await GQLController.Instance.SaveStorage("public", "storage", GenPublicStorage(), true);
		if (Logger.EnableVerboseLogs) Common.print("PublicStorage Save Done");
		return true;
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

		if (Logger.EnableVerboseLogs) Logger.Info("ToJson", json);
		return json;
	}

	public static void LoadFromJson(string json)
	{
		Common.gameConfig.GameStorage = JsonConvert.DeserializeObject<GameStorage>(json);
	}


	public static async Task<ServerConfig> GetServerConfig()
	{
		var serverConfig = Common.gameConfig.GameStorage._serverConfig;

		if (serverConfig is not null && !(DateTime.Now.Subtract(serverConfig.lastUpdateTime).TotalHours > 1))
			return serverConfig;
		
		var stringConfig = await ServerController.Instance.RpcClient.GetParameter( "game_config");
		serverConfig = string.IsNullOrEmpty(stringConfig) ? new ServerConfig() { debugMode = false, lastUpdateTime = DateTime.Now} : Common.jsonToObject<ServerConfig>(stringConfig);
		Common.gameConfig.GameStorage._serverConfig = serverConfig;

		return serverConfig;
	}

	public static async Task<UnitLevelUpgradeResourceConfig> GetUnitLevelUpgradeResource()
	{
		var serverConfig = Common.gameConfig.GameStorage.unitLevelUpgradeResourceConfig;

		if (serverConfig is not null && !(DateTime.Now.Subtract(serverConfig.lastUpdateTime).TotalHours > 1))
			return serverConfig;
		
		var stringConfig = await ServerController.Instance.RpcClient.GetParameter( "unit_level_upgrade_resource");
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

	#region O(1) Lookup Caches

	private Dictionary<string, RpcResource> _resourceByResourceIdCache;
	private Dictionary<string, RpcResource> _cachedResourcesDictRef;
	private int _cachedResourcesDictCount = -1;

	private Dictionary<string, RpcResource> _blueprintByResourceIdCache;
	private Dictionary<string, RpcResource> _cachedBlueprintsDictRef;
	private int _cachedBlueprintsDictCount = -1;

	private Dictionary<string, RpcResourceShard> _gearByIdCache;
	private List<RpcResourceShard> _cachedGearsListRef;
	private int _cachedGearsListCount = -1;
	private RpcResourceShard _cachedGearsListFirst;
	private RpcResourceShard _cachedGearsListLast;

	private Dictionary<(string id, string gearId), RpcGearLevel> _gearLevelByKeyCache;
	private List<RpcGearLevel> _cachedGearLevelsListRef;
	private int _cachedGearLevelsListCount = -1;
	private RpcGearLevel _cachedGearLevelsListFirst;
	private RpcGearLevel _cachedGearLevelsListLast;

	private static Dictionary<string, RpcResource> BuildResourceByResourceIdDict(Dictionary<string, RpcResource> source)
	{
		var dict = new Dictionary<string, RpcResource>(source.Count);
		foreach (var item in source.Values)
		{
			if (item?.ResourceId == null || dict.ContainsKey(item.ResourceId)) continue;
			dict[item.ResourceId] = item;
		}
		return dict;
	}

	private static Dictionary<string, RpcResourceShard> BuildGearByIdDict(List<RpcResourceShard> source)
	{
		var dict = new Dictionary<string, RpcResourceShard>(source.Count);
		for (var i = 0; i < source.Count; i++)
		{
			var item = source[i];
			if (item?.Id == null || dict.ContainsKey(item.Id)) continue;
			dict[item.Id] = item;
		}
		return dict;
	}

	private static Dictionary<(string id, string gearId), RpcGearLevel> BuildGearLevelByKeyDict(List<RpcGearLevel> source)
	{
		var dict = new Dictionary<(string id, string gearId), RpcGearLevel>(source.Count);
		for (var i = 0; i < source.Count; i++)
		{
			var item = source[i];
			if (item == null) continue;
			var key = (item.Id, item.GearId);
			if (dict.ContainsKey(key)) continue;
			dict[key] = item;
		}
		return dict;
	}

	private void RebuildResourceCache()
	{
		var resources = getResourceByCategory(ResourceCategories.Resource);
		if (resources != null)
		{
			_resourceByResourceIdCache = BuildResourceByResourceIdDict(resources);
			_cachedResourcesDictRef = resources;
			_cachedResourcesDictCount = resources.Count;
		}
		else
		{
			_resourceByResourceIdCache = null;
			_cachedResourcesDictRef = null;
			_cachedResourcesDictCount = -1;
		}
	}

	private void RebuildBlueprintCache()
	{
		var blueprints = getResourceByCategory(ResourceCategories.Blueprint);
		if (blueprints != null)
		{
			_blueprintByResourceIdCache = BuildResourceByResourceIdDict(blueprints);
			_cachedBlueprintsDictRef = blueprints;
			_cachedBlueprintsDictCount = blueprints.Count;
		}
		else
		{
			_blueprintByResourceIdCache = null;
			_cachedBlueprintsDictRef = null;
			_cachedBlueprintsDictCount = -1;
		}
	}

	private void RebuildGearCache()
	{
		if (Gears != null)
		{
			_gearByIdCache = BuildGearByIdDict(Gears);
			_cachedGearsListRef = Gears;
			_cachedGearsListCount = Gears.Count;
			_cachedGearsListFirst = Gears.Count > 0 ? Gears[0] : null;
			_cachedGearsListLast = Gears.Count > 0 ? Gears[Gears.Count - 1] : null;
		}
		else
		{
			_gearByIdCache = null;
			_cachedGearsListRef = null;
			_cachedGearsListCount = -1;
			_cachedGearsListFirst = null;
			_cachedGearsListLast = null;
		}
	}

	private void RebuildGearLevelCache()
	{
		if (GearLevels != null)
		{
			_gearLevelByKeyCache = BuildGearLevelByKeyDict(GearLevels);
			_cachedGearLevelsListRef = GearLevels;
			_cachedGearLevelsListCount = GearLevels.Count;
			_cachedGearLevelsListFirst = GearLevels.Count > 0 ? GearLevels[0] : null;
			_cachedGearLevelsListLast = GearLevels.Count > 0 ? GearLevels[GearLevels.Count - 1] : null;
		}
		else
		{
			_gearLevelByKeyCache = null;
			_cachedGearLevelsListRef = null;
			_cachedGearLevelsListCount = -1;
			_cachedGearLevelsListFirst = null;
			_cachedGearLevelsListLast = null;
		}
	}

	public void RebuildLookupCaches()
	{
		RebuildResourceCache();
		RebuildBlueprintCache();
		RebuildGearCache();
		RebuildGearLevelCache();
	}

	internal void RebuildCachesForCategories(List<ResourceCategories> categories)
	{
		if (categories == null) return;
		var rebuildResource = false;
		var rebuildBlueprint = false;
		var rebuildGear = false;
		var rebuildGearLevel = false;
		for (var i = 0; i < categories.Count; i++)
		{
			switch (categories[i])
			{
				case ResourceCategories.Resource:
					rebuildResource = true;
					break;
				case ResourceCategories.Blueprint:
					rebuildBlueprint = true;
					break;
				case ResourceCategories.Gear:
					rebuildGear = true;
					break;
				case ResourceCategories.GearLevel:
					rebuildGearLevel = true;
					break;
			}
		}
		if (rebuildResource) RebuildResourceCache();
		if (rebuildBlueprint) RebuildBlueprintCache();
		if (rebuildGear) RebuildGearCache();
		if (rebuildGearLevel) RebuildGearLevelCache();
	}

	private void EnsureResourceCache()
	{
		var resources = getResourceByCategory(ResourceCategories.Resource);
		if (resources == null)
		{
			_resourceByResourceIdCache = null;
			_cachedResourcesDictRef = null;
			_cachedResourcesDictCount = -1;
			return;
		}
		if (_resourceByResourceIdCache == null || !ReferenceEquals(_cachedResourcesDictRef, resources) || _cachedResourcesDictCount != resources.Count)
		{
			_resourceByResourceIdCache = BuildResourceByResourceIdDict(resources);
			_cachedResourcesDictRef = resources;
			_cachedResourcesDictCount = resources.Count;
		}
	}

	private void EnsureBlueprintCache()
	{
		var blueprints = getResourceByCategory(ResourceCategories.Blueprint);
		if (blueprints == null)
		{
			_blueprintByResourceIdCache = null;
			_cachedBlueprintsDictRef = null;
			_cachedBlueprintsDictCount = -1;
			return;
		}
		if (_blueprintByResourceIdCache == null || !ReferenceEquals(_cachedBlueprintsDictRef, blueprints) || _cachedBlueprintsDictCount != blueprints.Count)
		{
			_blueprintByResourceIdCache = BuildResourceByResourceIdDict(blueprints);
			_cachedBlueprintsDictRef = blueprints;
			_cachedBlueprintsDictCount = blueprints.Count;
		}
	}

	private void EnsureGearCache()
	{
		if (Gears == null)
		{
			_gearByIdCache = null;
			_cachedGearsListRef = null;
			_cachedGearsListCount = -1;
			_cachedGearsListFirst = null;
			_cachedGearsListLast = null;
			return;
		}
		var count = Gears.Count;
		var valid = _gearByIdCache != null
			&& ReferenceEquals(_cachedGearsListRef, Gears)
			&& _cachedGearsListCount == count
			&& (count == 0 || (ReferenceEquals(_cachedGearsListFirst, Gears[0]) && ReferenceEquals(_cachedGearsListLast, Gears[count - 1])));
		if (!valid)
		{
			_gearByIdCache = BuildGearByIdDict(Gears);
			_cachedGearsListRef = Gears;
			_cachedGearsListCount = count;
			_cachedGearsListFirst = count > 0 ? Gears[0] : null;
			_cachedGearsListLast = count > 0 ? Gears[count - 1] : null;
		}
	}

	private void EnsureGearLevelCache()
	{
		if (GearLevels == null)
		{
			_gearLevelByKeyCache = null;
			_cachedGearLevelsListRef = null;
			_cachedGearLevelsListCount = -1;
			_cachedGearLevelsListFirst = null;
			_cachedGearLevelsListLast = null;
			return;
		}
		var count = GearLevels.Count;
		var valid = _gearLevelByKeyCache != null
			&& ReferenceEquals(_cachedGearLevelsListRef, GearLevels)
			&& _cachedGearLevelsListCount == count
			&& (count == 0 || (ReferenceEquals(_cachedGearLevelsListFirst, GearLevels[0]) && ReferenceEquals(_cachedGearLevelsListLast, GearLevels[count - 1])));
		if (!valid)
		{
			_gearLevelByKeyCache = BuildGearLevelByKeyDict(GearLevels);
			_cachedGearLevelsListRef = GearLevels;
			_cachedGearLevelsListCount = count;
			_cachedGearLevelsListFirst = count > 0 ? GearLevels[0] : null;
			_cachedGearLevelsListLast = count > 0 ? GearLevels[count - 1] : null;
		}
	}

	#endregion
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

