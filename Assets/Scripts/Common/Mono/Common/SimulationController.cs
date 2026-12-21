using System.Collections.Generic;
using System.Linq;

public class SimulationController
{
    public string CurrentMatchId = null;

    public List<string> UsedUnitIds = new List<string>();
    public int UnitTestCount = 0;
    public int MatchTestCount = 0;
    
    public List<string> PickUnitFromPool(int quantity = 3)
    {
        if (UsedUnitIds.Count == Common.unitInfoData.unit.Count())
        {
            UsedUnitIds.Clear();
            UnitTestCount++;
        }
        
        // Get available units from Common.unitInfoData.unit that are not in UsedUnitIds
        var availableUnits = Common.unitInfoData.unit.Where(u => !UsedUnitIds.Contains(u.id)).Select(u => u.id).ToList();
        var ids = Common.GetSampleFromList(availableUnits, 3);
        UsedUnitIds.AddRange(ids);

        return ids;
    }

    public List<string> PickCardFromPool(int quantity = 10, string id = "")

    {
        return Common.genCardList(id, quantity,
            excludedTerrainShardIds: new List<string>() { "HC-10" }).Select(i => $"{i.id}|{i.unitShard.id}|{i.terrainShard.id}").ToList();
    }
}