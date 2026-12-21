using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;

public partial class GameStorage
{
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
		Common.gameConfig.GameStorage.RebuildLookupCaches();
		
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
			gameStorage.RebuildLookupCaches();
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
	/// <summary>
	/// R is talismain
	/// BP is blueprint
	/// </summary>
	/// <param name="unit"></param>
	/// <param name="gearId"></param>
	/// <returns></returns>
	public static GearUpgradeValidationResult ValidateGearUpgrade(UnitConfig unit, string gearId)
    {
        var gearResourceShard = Common.gameConfig.GameStorage.TryGetGearById(gearId)
            ?? throw new InvalidOperationException($"Gear with ID {gearId} not found.");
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
	internal RpcResource TryGetResourceByResourceId(string resourceId)
	{
		if (resourceId == null) return null;
		EnsureResourceCache();
		if (_resourceByResourceIdCache != null && _resourceByResourceIdCache.TryGetValue(resourceId, out var resource))
		{
			if (resource != null && resource.ResourceId == resourceId) return resource;
			RebuildLookupCaches();
			if (_resourceByResourceIdCache != null && _resourceByResourceIdCache.TryGetValue(resourceId, out resource))
				return resource;
		}
		return null;
	}

	internal RpcResource TryGetBlueprintByResourceId(string resourceId)
	{
		if (resourceId == null) return null;
		EnsureBlueprintCache();
		if (_blueprintByResourceIdCache != null && _blueprintByResourceIdCache.TryGetValue(resourceId, out var resource))
		{
			if (resource != null && resource.ResourceId == resourceId) return resource;
			RebuildLookupCaches();
			if (_blueprintByResourceIdCache != null && _blueprintByResourceIdCache.TryGetValue(resourceId, out resource))
				return resource;
		}
		return null;
	}

	internal RpcResourceShard TryGetGearById(string gearId)
	{
		if (gearId == null) return null;
		EnsureGearCache();
		return _gearByIdCache != null && _gearByIdCache.TryGetValue(gearId, out var gear) ? gear : null;
	}

	internal RpcGearLevel TryGetGearLevel(string userResourceId, string gearId)
	{
		EnsureGearLevelCache();
		return _gearLevelByKeyCache != null && _gearLevelByKeyCache.TryGetValue((userResourceId, gearId), out var gearLevel) ? gearLevel : null;
	}

	public void EarnResource(string resourceId, int quantity = 0) {
		
		var resource = Common.gameConfig.GameStorage.TryGetResourceByResourceId(resourceId);

		if (resource is null) return;

		resource.Count = resource.Count + quantity;

		//TODO: use api earn resource instead

	} 
	public static int GetResourceQuantity(string resourceId) 
	{
		var resource = Common.gameConfig.GameStorage.TryGetResourceByResourceId(resourceId);
		return resource?.Count ?? 0;
	}
	
	public static int GetBlueprintQuantity(string resourceId) 
	{
		var resource = Common.gameConfig.GameStorage.TryGetBlueprintByResourceId(resourceId);
		return resource?.Count ?? 0;
	}
	
	public void UseResource(string resourceId, int quantity = 1) {
		var resource = Common.gameConfig.GameStorage.TryGetResourceByResourceId(resourceId);

		if (resource is null) return;
		resource.Count = resource.Count - quantity;
	} 
}
