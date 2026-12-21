using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArenaChallengerCard : MonoBehaviour
{

    [Header("Info")]
    public TextMeshProUGUI usernameText;
    public Image avatar;

    [Header("Stat")]
    public TextMeshProUGUI winCount;
    public TextMeshProUGUI lossCount;
    public TextMeshProUGUI streakCount;

    [Header("Unit set")]
    public List<Image> unitAvatars;

    public  Action<Challenger> OnSelect;
    private Challenger _challengerData;

    public void OnChallenge()
    {
        Debug.Log("It's time for dualllll");
        
        Tracker.Instance.TrackActionEvent(EventName.pvpChallengeOpponent.ToString(), new Dictionary<string, object>()
        {
            {"opponentWinCount", _challengerData.winCount},
            {"opponentLossCount", _challengerData.lossCount},
            {"opponentStreakCount", _challengerData.streakCount},
            {"opponentArenaUnitIds", string.Join(",",_challengerData.arenaUnitIds)},
            {"opponentArenaUnitResourceIds",  string.Join(",",_challengerData.arenaUnitResourceIds)},
        });
        
        if (OnSelect != null) {
            OnSelect(_challengerData);
        }

    }

    public void SetData(Challenger player)
    {
        _challengerData = player;
        usernameText.text = player.name;
        winCount.text = player.winCount.ToString();
        lossCount.text = player.lossCount.ToString();
        streakCount.text = player.streakCount.ToString();

        StartCoroutine(Common.RenderAvatarByIndex(player.avatarGame, avatar));

        for (var i = 0; i < player.arenaUnitIds.Count; i++)
        {
            StartCoroutine(Common.RenderUnitAvatar(player.arenaUnitIds[i], unitAvatars[i]));
        }
    }
}