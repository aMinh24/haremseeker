using System;
using System.Collections.Generic;
using System.Linq;

//[Serializable]
//public class ListOfBuildingDB
//{
//	public BuildingInfo[] mineries;
//	public BuildingInfo[] factorys;
//	public BuildingInfo[] features;
//	public ResourceDB[] resources;
//}

[Serializable]
public class BuildingInfoData
{
	public List<BuildingInfo> buildings;
	public List<ResourceDB> resources;
}

[Serializable]
public class BuildingInfo
{
	public string id;
	public string name;
	public int type;
	public float size;
	public bool defaultStatus;
	public int defaultPos;
	public int level;
	public int resourse;
	public int baseStat;
	public int classify;
	public float controller;
	public float curve;
	public float rDiff;
	public int element;
	public int input;
	public int output;
	public string desc;
	public string icon;
	public List<ResourceDB> resources;
	public BuildingCoordinates coordinates;
	public BuildingProcess processInfo;
	public string skeletonAssetUri;
	public string imgUri;
	public List<BuildingProduct> products;
}

[Serializable]
public class ResourceDB
{
	public string id;
	public string name;
	public int type;
	public int tag;
	public string desc;
	public int quantity;
}

[Serializable]
public class BuildingCoordinates
{
	public float x;
	public float y;
}

[Serializable]
public class BuildingProcess
{
	public int level;
	public string element;
	public string productionRate;
	public List<BuidingProcessInfo> processList;
}

[Serializable]
public class BuidingProcessInfo
{
	public float percent;
	public string text;
	public string icon;

}

[Serializable]
public class BuildingProduct
{
	public string id;
	public string name = "Unknown";
	public int productionTime; // in sec
	public bool autoClaim = false;
	public List<ProductInputResource> resources;
	public static BuildingProduct FromProductRecipe(string id, ProductRecipe recipe) {
		var resource = Common.gameConfig.ServerResources.FirstOrDefault(item => item.Id == id);
		if (resource == null) return null;

		var rs = new BuildingProduct {
			id = resource.Id, 
			name = resource.Name
		};
		var defaultRecipe = recipe.input["default"];
		if (defaultRecipe == null) return null;
		
		var resources = defaultRecipe.resources;
		rs.resources = resources;
		rs.productionTime = GetProductionTimeInSec(defaultRecipe.duration);
		rs.autoClaim = recipe.autoClaim;
		return rs;
	}

	private static int GetProductionTimeInSec(string calculation) {
		var rs = 1;
		var calculationInputs =  calculation.Split("*");
		foreach(var item in calculationInputs) {
			switch(item) {
				case "hour":
					rs*=3600;
					break;
				case "minute":
					rs*=60;
					break;
				default:
					try {
						rs*=int.Parse(item);
					} catch (Exception)
                    {
						rs*=1;
					}
                    break;
			}
		}
		return rs;
	}
}

[Serializable]
public class BuildingProductProgress {
	public string taskResourceId;

	public string acquiredResourceId;
	public int acquiredResourceQuantity;
	public bool isFailProduce;
	
	public DateTime startTime; 
	public DateTime endTime;
	
	public int slotPosition = -1;
}

[Serializable]
public class SpeedUpResource {
	public string id;
	public int quantity = 1;
}