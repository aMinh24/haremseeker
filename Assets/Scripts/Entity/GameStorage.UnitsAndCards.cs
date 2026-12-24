using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Contracts;
using Newtonsoft.Json;
using UnityEngine;

public partial class GameStorage
{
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
			var gameUnitCards = await ServerController.Instance.RpcClient.ListResourceOnUnit( Common.gameConfig.Session, unitResourceIds.ToArray());
		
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
			var gameUnitCards = await ServerController.Instance.RpcClient.ListResourceOnUnit( Common.gameConfig.Session, unitResourceIds.ToArray() );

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
					if(!await ServerController.Instance.RpcClient.DeleteResourceToUnit(Common.gameConfig.Session, unitUuid, card.Id)) return false;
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
				if(!await ServerController.Instance.RpcClient.AddResourceToUnit(Common.gameConfig.Session, unitUuid, newCardId)) return false;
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
		var rs = Common.gameConfig.GameStorage.TryGetGearLevel(userResourceId, GearId);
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
}
