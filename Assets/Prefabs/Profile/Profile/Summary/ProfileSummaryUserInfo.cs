using System;
using System.Collections;
using System.Collections.Generic;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using HaremSeeker.Contracts;

public class ProfileSummaryUserInfo : MonoBehaviour
{
    public PlayerAvatarLevel playerAvatarLevel;
    public TextMeshProUGUI playerName;

    public Transform summaryListTrans;
    public GameObject summaryRowPrefab;
    public GameObject summaryItemPrefab;

    public SpriteAtlas profileSpriteAtlas;

    private readonly string UserSummaryPrefix = "icon_user_summary_";

    [Header("Data")] 
    private List<ProfileSummaryItem> _profileSummaryItemList = new List<ProfileSummaryItem>();

    private RpcAccountStats _AccountStats;
    public RpcAccountStats AccountStats
    {
        get
        {
            return _AccountStats;
        }

        set
        {
            _AccountStats = value;
            if (gameObject.activeSelf && value != null)
            {
                SetUserSummary();
            }
        }
    }

    private enum UserSummaryTitle
    {
        Runes,
        Heros,
        Buildings,
        Days,
        Matches
    }

    public void OnEnable()
    {
        SetUserInfo();
        if(AccountStats != null)
            SetUserSummary();
    }

    public void SetUserInfo()
    {
        if (playerAvatarLevel?.playerAvatar != null && Common.gameConfig?.Owner != null)
        {
            playerAvatarLevel.playerAvatar.RenderAvatar(
                Common.gameConfig.Owner.avatarGame,
                Common.gameConfig.Owner.avatarFrame);
        }
        
        if (playerAvatarLevel != null) playerAvatarLevel.level = Common.gameConfig?.Owner?.wallet?.level ?? 0;

        if (playerName != null) playerName.text = Common.gameConfig?.Owner?.name ?? OfflineAuthProvider.DefaultDisplayName;
    }
    
    public void SetUserSummary()
    {
        Transform rowTrans = transform;
        var count = Enum.GetValues(typeof(UserSummaryTitle)).Length;
        
        for (int i = 0; i < count; i++)
        {
            if (_profileSummaryItemList?.Count < count)
            {
                if (i == 0 || i % 3 == 0)
                {
                    rowTrans = CreateSummaryRow();
                }

                var profileSummaryItem = Instantiate(summaryItemPrefab, rowTrans).GetComponent<ProfileSummaryItem>();
                _profileSummaryItemList.Add(profileSummaryItem);
            }
            
            var value = 0;
            string nameTitle = "";
            switch ((UserSummaryTitle)i)
            {
                case UserSummaryTitle.Runes:
                    value = AccountStats?.TotalRune ?? 0;
                    nameTitle = LanguageKeys.RoguelikeShopRunes.Text();
                    break;
                case UserSummaryTitle.Heros:
                    value = AccountStats?.TotalUnit  ?? 0;
                    nameTitle = LanguageKeys.LeaderBoardUnitsColumn.Text();
                    break;
                case UserSummaryTitle.Buildings:
                    value = AccountStats?.TotalBuilding  ?? 0;
                    nameTitle = LanguageKeys.CivicCentreBuildingTitle.Text();
                    break;
                case UserSummaryTitle.Days:
                    value = AccountStats?.TotalDaysUp  ?? 0;
                    nameTitle = LanguageKeys.QuestDayTitle.Text();
                    break;
                case UserSummaryTitle.Matches:
                    value = AccountStats?.TotalMatchComplete ?? 0;
                    nameTitle = LanguageKeys.ArenaMatchTitle.Text();
                    break;

            }
            
            
            
            _profileSummaryItemList[i].SetData(
                Common.GetSpriteFromSpriteAtlas(profileSpriteAtlas, UserSummaryPrefix + (i + 1)),
                nameTitle,
                value
            );
        }
    }

    private Transform CreateSummaryRow()
    {
        var row = Instantiate(summaryRowPrefab, summaryListTrans);
        row.SetActive(true);

        return row.transform;
    }

}
