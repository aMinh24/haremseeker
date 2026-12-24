using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ProfileSummaryController : MonoBehaviour
{
    public Transform gameModeListTrans;

    public SpriteAtlas profileSpriteAtlas;
    
    private readonly string GameModeSummaryPrefix = "icon_game_mode_summary_";
    private enum GameModeSummaryTitle
    {
        TOWER_RANK
           , CAMPAIGN_MAP
           , ARENA_RANK
           , TOP_EXPEDITION_FUEL_USED
           , TOP_WAVES_DEFENDED
    };

    public ProfileSummaryUserInfo profileSummaryUserInfo;
    public ProfileSummaryTopUnits profileSummaryTopUnits;

    public RpcAccountStats AccountStats;
    
    private async void OnEnable()
    {
        await GetAccountStats();
        SetGameModeSummary();
    }
    
    private async Task GetAccountStats()
    {
        try
        {
            AccountStats = await ServerController.Instance.RpcClient.GetAccountStats(Common.gameConfig.Session);
            
            if (profileSummaryUserInfo != null) profileSummaryUserInfo.AccountStats = AccountStats;
            if (profileSummaryTopUnits != null) profileSummaryTopUnits.AccountStats = AccountStats;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    private void SetGameModeSummary()
    {
        if (AccountStats == null || gameModeListTrans == null) return;
        var count = Enum.GetValues(typeof(GameModeSummaryTitle)).Length;

        for (int i = 0; i < count && i < gameModeListTrans.childCount; i++)
        {
            var profileSummaryItem = gameModeListTrans.GetChild(i).GetComponent<ProfileSummaryItem>();
            if (profileSummaryItem == null) continue;

            var value = 0;
            switch ((GameModeSummaryTitle)i)
            {
                case GameModeSummaryTitle.TOWER_RANK:
                    value = AccountStats.RankInTower;
                    break;
                case GameModeSummaryTitle.ARENA_RANK:
                    value = AccountStats.RankInArena;
                    break;
                case GameModeSummaryTitle.CAMPAIGN_MAP:
                    value = AccountStats.TotalStageComplete;
                    break;
                case GameModeSummaryTitle.TOP_EXPEDITION_FUEL_USED:
                    value = AccountStats.MaxFuelRoguelike;
                    break;
                case GameModeSummaryTitle.TOP_WAVES_DEFENDED:
                    value = AccountStats.MaxWaveDefense;
                    break;

            }

            profileSummaryItem.SetData(
                Common.GetSpriteFromSpriteAtlas(profileSpriteAtlas, GameModeSummaryPrefix + (i + 1)),
                Enum.GetName(typeof(GameModeSummaryTitle), (GameModeSummaryTitle)i).Replace("_", " "),
                value,
                false
            );//TURN OFF SET DATA NAME IN CODE
        }
    }

    public void Close()
    {
       // Common.LoadScene(GameScenes.BaseScene);
        ModalController.Instance.CloseModal(this.gameObject);
    }
}
