using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Resources = Game.Constants.Resources;

public class GameModeBadge : MonoBehaviour
{
    public enum GameModeCategory
    {
        TowerMode, WaveDefense, Rougelike
    }

    public GameModeCategory category;

    public GameObject container;
    public TextMeshProUGUI content;

    private GameFeature _gameFeature;

    private void Awake()
    {
        TryGetComponent(out _gameFeature);

        if (_gameFeature != null)
        {
            _gameFeature.OnStateChange = OnGameModeStateChange;
        }
    }
    
    private void OnGameModeStateChange(GameFeature.GameFeatureState state)
    {
        switch (state)
        {
            case GameFeature.GameFeatureState.Locked:
                container.SetActive(false);
                break;
            
            case GameFeature.GameFeatureState.Unlocked:
                container.SetActive(true);
                break;
            
            default: break;
        }
    }


    public async void Start()
    {
        if(container.activeSelf)
            await Render();
    }

    private async Task<string> GetData()
    {
        string output = "";

        try
        {
            switch (category)
            {
                case GameModeCategory.TowerMode:
                    var accountStats = await ServerController.Instance.RpcClient.GetAccountStats(Common.gameConfig.Session);
                    
                    if(accountStats?.RankInTower != null){
                        output = accountStats?.RankInTower.ToString();
                    }
                    
                    break;
                case GameModeCategory.WaveDefense:
                    // var ticket = await ServerController.Instance.RpcClient.WaveDefenseTicket(Common.gameConfig.Session);
                    // output = ticket.LastOrDefault();

                    var ticket = GameStorage.GetResourceQuantity(Resources.WaveDefenseTicket);
                    output = ticket.ToString();

                    break;
                case GameModeCategory.Rougelike:
                    var fuelTicket = GameStorage.GetResourceQuantity(Resources.LightFuel);
                    output = fuelTicket.ToString();

                    break;
                default: break;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return output;
    }

    private async Task Render()
    {
        var count = await GetData();
        content.text = count;
    }
}
