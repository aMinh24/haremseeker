using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class ChallengerListController : MonoBehaviour
{
    public List<Challenger> challengers;
    public GameObject CardPrefab;
    public GameObject Loader;
    public Action<Challenger> OnSelect;

    private void Start()
    {
    }

    public async void GetChallengers()
    {
        Loader.SetActive(true);
        challengers = await Common.gameConfig.Arena.GetArenaChallengers();
        if (challengers == null || challengers.Count < 1)
        {
            Loader.SetActive(false);
            return;
        }

        // Clear child
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        Logger.Info("challengers",JsonConvert.SerializeObject(challengers));
        
        challengers.ForEach(item => RenderCard(item));
        Loader.SetActive(false);
    }

    private void RenderCard(Challenger challenger)
    {
        var card = Instantiate(CardPrefab, transform);
        var controller = card.GetComponent<ArenaChallengerCard>();
        controller.OnSelect = OnSelect;
        controller.SetData(challenger);
    }
}