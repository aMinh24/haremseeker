using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

public enum InventoryType
{
    All,
    Building,
    Resource,
}

public enum TimeUnitType
{
    Hour,
    Minute,
    Second
}

public enum TimeDisplayFormat
{
    Number,
    Text,
}

public class BuildingController: MonoBehaviour
{
    public static BuildingController Instance
    {
        get;
        private set;
    }
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);

        UnityThread.initUnityThread();
    }
    
    public async Task<bool> ClaimResource(RpcResource buildingData)
    {
        var isSuccess = false;
        try
        {
            var rs = await ServerController.Instance.RpcClient.CollectResources(
                Common.gameConfig.Session,
                buildingData.Id
            );
            if (rs)
            {
                Logger.Info("Resource claimed success !");
                isSuccess = true;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            isSuccess = false;
        }
        
        return isSuccess; 
    }
    
    public async Task<List<RpcResource>> GetResourceByCategory(InventoryType category = InventoryType.All)
    {
        try
        {
            var resources = await ServerController.Instance.RpcClient.ListResource(Common.gameConfig.Session);
			
            if (resources != null && resources.Any())
            {
                if (category == InventoryType.All)
                {
                    return resources.ToList();
                }
                
                var filteredRs = resources.ToList().Where(rs => rs.Category == category.ToString().ToLower());
                return filteredRs.ToList() ?? null;
            }
        }
        catch (Exception e)
        {
           Logger.Info("Inventory fetch ERROR", e.ToString());
        }

        return null;
    }
    
    public int GetProductionRate(string harvestTimeSpan, TimeUnitType outputTimeUnit = TimeUnitType.Second)
    {
        var hourKey = TimeUnitType.Hour.ToString().ToLower();
        var minuteKey = TimeUnitType.Minute.ToString().ToLower();
        var secondKey = TimeUnitType.Second.ToString().ToLower();
        
        var timeBySecond = new Dictionary<string, int>()
        {
            {hourKey,3600},
            {minuteKey,60},
            {secondKey,1},
        };
        
        var timeSpanElements = harvestTimeSpan.Split("*");
        // get timespan unit
        var timespanValue = timeSpanElements[0];
        var timespanUnit = timeSpanElements[1];
        var timeSpanUnitInSecond = timeBySecond[timespanUnit.ToLower()];
        
        // calculate
        if (timeBySecond.TryGetValue(timespanUnit.ToLower(), out timeSpanUnitInSecond))
        {
            var timeInSecond = int.Parse(timespanValue) * timeSpanUnitInSecond;
            
            switch (outputTimeUnit)
            {
                case TimeUnitType.Hour:
                    return timeBySecond[hourKey] / timeInSecond;
                case TimeUnitType.Minute:
                    return timeBySecond[minuteKey] / timeInSecond;
                case TimeUnitType.Second:
                    default:
                    return timeInSecond;
            }
        }
        return 0;
    }
    
    public string GetTotalRemainingTime(int timeInSec, TimeDisplayFormat timeDisplayFormat = TimeDisplayFormat.Number, bool displaySecond = true)
    {
        // var timeSpanObject = TimeSpan.FromSeconds(timeInSec);
        // Logger.Info("new date", timeSpanObject.ToString());
        
        var day = timeInSec / (3600 * 24);
        var hour = (timeInSec - day * 3600 * 24) / 3600;
        var minute = (timeInSec - day * 3600 * 24 - hour * 3600 ) / 60;
        var second = (timeInSec - day * 3600 * 24 - hour * 3600 - minute * 60) ;

        var hourText = hour < 10 ? hour.ToString().PadLeft(2,'0') : hour.ToString();
        var minuteText = minute < 10 ? minute.ToString().PadLeft(2,'0') : minute.ToString();
        
        var secondText = "";
        if (displaySecond)
        {
            secondText = second < 10 ? second.ToString().PadLeft(2,'0') : second.ToString();
        } 

        var timeText = "";
        var displayDay = day > 0;

        switch (timeDisplayFormat)
        {
            case TimeDisplayFormat.Number:
                timeText = $"{(displayDay ? day + "d:" : "")}" + $"{hourText}h {minuteText}m {secondText}s";
                timeText = timeText.Trim().Replace(" ", ":");
                break;
            case TimeDisplayFormat.Text:
                var baseTimeText = $"{(displayDay ? day.ToString("D2") + " " : "")}" + $"{hourText} {minuteText} {secondText}";

                var timePostfix = "d: h: m s";
                if (!displayDay)
                {
                    timePostfix = "h: m s";
                } 
                if (!displaySecond)
                {
                    timePostfix = timePostfix.Replace("s", "");
                }

                var timeTextEls = baseTimeText.Split(" ");
                var timePostfixEls = timePostfix.Split(" ");
                
                for (int i = 0; i < timeTextEls.Length; i++)
                {
                    var whitespace = timePostfixEls[i] == "d" ? " " : "";
                    
                    timeText += $"{timeTextEls[i]}{timePostfixEls[i]}";
                }

                timeText = timeText.Trim();
                
                break;
        }
        
        return timeText;
    }
}