using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;


public class CampaignMapSelector : MonoBehaviour
{
    public Button mapBtnPrefab;
    public Action<string> OnMapIdChange = null;
    [HideInInspector] public List<Button> mapBtns = new List<Button>();
    private readonly Throttle _throttle = new Throttle(0.3f);
    // List<String> 

    public void RenderMaps()
    {

        for (int index = 0; index < Common.campaignData.mapsV2.Count; index++)
        {
            var map = Common.campaignData.mapsV2[index];
            var mapId = map.id;

            var btn = Instantiate(mapBtnPrefab, transform);
            btn.gameObject.SetActive(true);
            btn.GetComponent<CampaignMapSwitchButtonController>().onClick = () => ChangeMap(mapId);

            mapBtns.Add(btn);

            if (!string.IsNullOrEmpty(map.iconSpineUri))
            {
                var btnController = btn.GetComponent<CampaignMapSwitchButtonController>();
                btnController.skeletonUri = map.iconSpineUri;
                btnController.order = index;
            }

        }
    }
    public void ActiveMap(string mapId)
    {
        var selectedMapIndex = Common.campaignData.mapsV2.FindIndex(i => i.id == mapId);
        if (selectedMapIndex < 0) return;

        Logger.ValidInfo("Active map", selectedMapIndex.ToString());
        for (var index = 0; index < mapBtns.Count; index++)
        {
            var mapBtnController = mapBtns[index].GetComponent<CampaignMapSwitchButtonController>();
            // mapBtnController.RenderSpineStyleByState(Convert.ToInt32(index != selectedMapIndex));
            mapBtnController.currentState = index == selectedMapIndex ? 2 : 0;

            if (mapBtnController.AnimatorIsReady())
            {
                mapBtnController.RenderSpineStyleByState(mapBtnController.currentState);
            }
        }
    }
    public void ChangeMap(string mapId)
    {
        _throttle.Run(() =>
        {
            OnMapIdChange?.Invoke(mapId);    
        });
    }
}