using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;



public enum BlueprintType
{
    Weapon,
    Armor,
    Ring,
    Talisman
}

public class BlueprintConfig
{
    public static Dictionary<string, string> ResourceId = new Dictionary<string, string>()
    {
        {
            BlueprintType.Weapon.ToString().ToLower(), "R-20"
        },
        {
            BlueprintType.Armor.ToString().ToLower(), "R-21"
        },
        {
            BlueprintType.Ring.ToString().ToLower(), "R-22"
        },
        {
            BlueprintType.Talisman.ToString().ToLower(), "R-23"
        },
    };
}

public enum BuildingType
{
    Mining,
    Produce,
    Feature
}
public enum BuildingProductUnit
{
    reducebyminute,
    itemperhour,
}

// public class BlueprintCat

public class BuildingData
{
    public List<Building> data;
}
public class Building
{
    public float base_stat;
    public float controller;
    public float curve;
    public string description;
    public ElementType element;
    public string id;
    public List<string> input;
    public string name;
    public List<string> output;
    public float rdiff;
    public string tag;
    // public BuildingType type;
    // public BuildingProductUnit unit;
    public string type;
    public string unit;
}
// BUILDING CONFIG
public class NewBuildingConfigData
{
    public List<NewBuildingConfig> data;
}
public class NewBuildingConfig
{
    public string id;
    public  BuildingCoordinate coordinates;
    public float scale;
    public string skeletonAssetUri;
    public int layerDelta;
    public List<NewBuildingConfig> additional;
}
public class BuildingCoordinate
{
    public float x;
    public float y;
}
// END BUILDING CONFIG
public class BuildingGroup
{
    public string name;
    public List<RpcResource> buildingList;
    public BuildingGroup(string inputName, List<RpcResource> inputBuildingList)
    {
        name = inputName;
        buildingList = inputBuildingList;
    }
}
// BUILDING PROPERTY

public class BuildingProperty
{
    [JsonProperty("base_stat")]
    public int baseStat;
    public float controller;
    public float curve;
    public float rdiff;
    public int element;
    public int rarity;
    [JsonProperty("gacha_recipes")]
    public Dictionary<string, ProductRecipe> gachaRecipes;
    [JsonProperty("max_capacity")]
    public int maxCapacity;
    [JsonProperty("harvest_timespan")]
    public string harvestTimeSpan;
    // [JsonProperty("output")]
    // public List<string> outputs = new List<string>();
    [JsonProperty("product_recipes")]
    public Dictionary<string, ProductRecipe> productRecipe;
    public string tag;
    public string type;
    public string unit;
    [JsonProperty("description_vi")]
    public string description_vi;
    private string name_vi;

   
    public List<ProductRecipe> ProductRecipeToList()
    {
        return productRecipe.Values.ToList();
    }
    public float GetHarvestResourceRatio(
        Dictionary<string,ProductRecipe> productRecipeDict, 
        Dictionary<string,int> pendingResourceDict
    ){
        var currentResourceId = productRecipeDict.ElementAt(0).Key;
        var currentRecipe = Common.GetValueOrDefault(productRecipeDict, currentResourceId);
        
        // Common.print($"currentResourceId: {currentResourceId} {pendingResourceDict.ContainsKey(currentResourceId)}");
        
        if (!pendingResourceDict.ContainsKey(currentResourceId)) return 0f;
        var pendingResourceQuantity = pendingResourceDict[currentResourceId];
        Logger.Info("pendingResourceQuantity ", pendingResourceQuantity.ToString());
        Logger.Info("currentRecipe.maxCapacity ", currentRecipe.maxCapacity.ToString());

        if (currentRecipe == null || pendingResourceQuantity <= 0) return 0f;
        
        return (float)pendingResourceQuantity / currentRecipe.maxCapacity;
    }
    
}

public class GearProperty
{
    [JsonProperty("slot")]
    public string slot;
}

public class ProductRecipe
{
    public Dictionary<string,ProductInput> input;
    public List<string> output;
    [JsonProperty("max_capacity")]
    public int maxCapacity = 1;
    [JsonProperty("auto_claim")]
    public bool autoClaim = false;
}
public class ProductInput
{
    public string duration;
    public List<ProductInputResource> resources;
    [JsonProperty("success_rate")]
    public int successRate = 100;
    [JsonProperty("max_capacity")]
    public int maxCapacity = 1;
}
public class ProductInputResource
{
    public string id;
    public int quantity;

    public ProductInputResource(string _id, int _quantity)
    {
        id = _id;
        quantity = _quantity;
    }
}
public static class BuildingConst
{
    public static List<string> GarrisonedBuildings = new List<string>()
    {
        BuildingType.Mining.ToString().ToLower()
    };
}
public class BuildingResourceKeyData {
    public string resourceId;
    public int position;
    public static BuildingResourceKeyData FromString(string key) {
        var resourceIdAndPosition = key.Split('.');
        var resourceId = resourceIdAndPosition[0];
        int position = -1;
        try {
            position = int.Parse(resourceIdAndPosition[1]);
            return new BuildingResourceKeyData {
                position = position,
                resourceId = resourceId
            };
        }catch(Exception) {
            return null;
        }
    }
}

// END BUILDING PROPERTY
