using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class OpponentListGroup {
    public Transform transform;
    public GameObject tile;
}

public enum OpponentListGroupType
{
    General,
    Searched
}

public class ArenaOpponentListController : MonoBehaviour
{

    public List<Challenger> challengers;
    public GameObject Loader;
    public Action<Challenger> OnSelect = null;
    
    public List<OpponentListGroup> opponentListGroups;
    
    public async Task GetChallengers(OpponentListGroupType opponentListGroupType = OpponentListGroupType.General)
    {
        await SearchChallenger(null, opponentListGroupType);
    }

    public async Task SearchChallenger(string challengerName = null, OpponentListGroupType opponentListGroupType = OpponentListGroupType.General)
    {
        Loader.SetActive(true);
        challengers = await Common.gameConfig.Arena.GetArenaChallengers();
        Logger.Info("challengers",JsonConvert.SerializeObject(challengers));
        // challengers
        if (challengers == null || challengers.Count < 1)
        {
            Loader.SetActive(false);
            return;
        }

        // Clear child
        var targetListGroup = opponentListGroups[(int)opponentListGroupType];
        foreach (Transform child in targetListGroup.transform)
        {
            if(child.gameObject.activeSelf) Destroy(child.gameObject);
        }

        if (string.IsNullOrEmpty(challengerName)) challengerName = null;
        else challengerName = challengerName.Trim().ToLower();

        foreach (var item in challengers)
        {
            if(challengerName is null || item.name.ToLower().Contains(challengerName))
                RenderTile(item, opponentListGroupType);
        }
        

        Loader.SetActive(false);
    }

    private void RenderTile(Challenger challenger, OpponentListGroupType opponentListGroupType)
    {
        var targetListGroup = opponentListGroups[(int)opponentListGroupType];
        
        var tile = Instantiate(targetListGroup.tile, targetListGroup.transform);
        tile.SetActive(true);
        
        var controller = tile.GetComponent<ArenaChallengerTile>();
        controller.OnSelect = OnSelect;
        controller.SetData(challenger);
    }
}
