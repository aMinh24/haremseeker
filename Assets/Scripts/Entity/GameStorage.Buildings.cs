using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

public partial class GameStorage
{
	public bool RegisterUnlockedBuildingSlot(string slotId)
	{
		if (
			Common.gameConfig.GameStorage.BuildingSlotUnlocked.ContainsKey(slotId)
		)
			return false;
		
		Common.gameConfig.GameStorage.BuildingSlotUnlocked.Add(slotId,DateTime.Now);

		return true;
	}
	public static async Task<RpcCastle> GetMyMainHal(bool refresh = false) {
		if (Common.gameConfig.GameStorage.MainHall != null && !refresh) {
			return Common.gameConfig.GameStorage.MainHall;
		};
		
		try {
			var rs = await ServerController.Instance.RpcClient.GetCastle(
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
}
