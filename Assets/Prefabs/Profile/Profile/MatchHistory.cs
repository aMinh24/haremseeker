using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.WaveDefense.Entities;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class MatchHistory : MonoBehaviour
{
    public bool win;
    public Image background;
    public Sprite bgWin;
    public Sprite bgLose;
    
    public Image statusImg;
    public Sprite WinSprite;
    public Sprite DefeatSprite;
    public string CreateTime;
    public TextMeshProUGUI timeRemaining;
    public Button playBtn;

    public List<ProfileUser> profileUsers;
    private RsMatch _match;
    public string playerId1;
    public string playerId2;
    // public MatchHistoryEntity MatchHistoryEntity;
    public Action<RsMatch,RpcUserInfo,RpcUserInfo> OnStartMatchReplay = null;

    public void Awake()
    {
        playBtn.onClick.AddListener(OnPlayBtnClick);
       // SetPlayBtnActive(true);
    }

    private void OnPlayBtnClick()
    {
        OnStartMatchReplay?.Invoke(_match,profileUsers[0].PlayerInfo,profileUsers[1].PlayerInfo);
    }

    public void SetPlayBtnActive(bool isActive)
    {
        playBtn.gameObject.SetActive(isActive);
    }
    
    public void SetData(RsMatch match)
    {
        this._match = match;
        background.sprite = win ? bgWin : bgLose;
        statusImg.sprite = win ? WinSprite : DefeatSprite;
        string dateTimeString = CreateTime;
        DateTime specificTime = Common.ParseToLocalTime(dateTimeString);
        // print("dateTimeString " + dateTimeString);
        //
        // print("specificTime " + specificTime);
        DateTime currentTime = DateTime.Now;
        TimeSpan timeDifference = currentTime - specificTime;

        string formattedTimeAgo = FormatTimeAgo(timeDifference);
        timeRemaining.text = formattedTimeAgo;
        profileUsers[0].isEnemy = false;
        profileUsers[0].SetDataUser(playerId1);
     
        profileUsers[1].isEnemy = true;
        profileUsers[1].SetDataUser(playerId2);
      
    }
    static string FormatTimeAgo(TimeSpan timeDifference)
    {
        int hours = (int)timeDifference.TotalHours;
        int minutes = (int)timeDifference.TotalMinutes % 60;
        string formattedTimeAgo = LanguageKeys.TimeRemainHistory.Text(new object[]{hours , minutes});
        return formattedTimeAgo;
    }
    
    
}
