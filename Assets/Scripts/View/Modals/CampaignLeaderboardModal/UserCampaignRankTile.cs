using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UserCampaignRankTile : MonoBehaviour
{
    [Header("Ranks")] public Image rankImg;
    public List<Sprite> rankSprites;
    public List<Sprite> bgSprites = new List<Sprite>();
    public List<Color32> rankNoTextColors;
    public List<Color32> textColors;
    
    [HideInInspector] private TextMeshProUGUI rankNoText;
    [Header("Info")] public new TextMeshProUGUI name;
    public TextMeshProUGUI easyWinCount;
    public TextMeshProUGUI normalWinCount;
    public TextMeshProUGUI hardWinCount;
    public TextMeshProUGUI totalWinCount;
    [Header("Units")] public List<Image> unitImgs;

    public bool isMyTile = false;

    private void Awake()
    {
        rankNoText = rankImg.GetComponentInChildren<TextMeshProUGUI>();
    }

    public void RenderData(PlayerCampaignModeRankingData user,string displayName, bool isMe, int rankNo = 0)
    {
        // print("userData" + JsonConvert.SerializeObject(user));
        name.text = displayName;

        totalWinCount.text = user.winCount.ToString();
        easyWinCount.text = user.easyWinCount.ToString();
        normalWinCount.text = user.normalWinCount.ToString();
        hardWinCount.text = user.hardWinCount.ToString();

        var rankSpriteIndex = Math.Clamp(rankNo, 0, 4);
        var hasSpecialIcon = rankNo >= 1 && rankNo <=3 ;
        rankNoText.gameObject.SetActive(!hasSpecialIcon);
        if (!hasSpecialIcon)
        {
            rankNoText.text = rankNo > 0 ? rankNo.ToString() : "?";
        }
        
        // Set Rank tile background
        var tileBg = GetComponent<Image>();
         if (bgSprites.Count > 0)
        {
            if (rankNo == 1)
            {
                tileBg.sprite = bgSprites[1];
            } else if (rankNo == 2 | rankNo == 3)
            {
                tileBg.sprite = bgSprites[2];
            }
            else
            {
                tileBg.sprite = bgSprites[0];
                tileBg.color = new Color(tileBg.color.r,tileBg.color.g,tileBg.color.b,0.5f);
            }
        }
        
        var isMeInt = isMe ? 1 : 0;
        // Set Rank image
        rankImg.sprite = rankSprites[rankSpriteIndex > 0 ? rankSpriteIndex-1 : 3];
        if (rankNo == 1 | rankNo == 2 | rankNo == 3)
        {
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 120f);
        } else if (Convert.ToBoolean(isMeInt) && isMyTile)
        {
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);
        }
        else
        {
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 80f);
        }
        // Set Color
        // - usernameText
        if(isMyTile){
            name.color =  textColors[0];
        } else {
            if(isMe){
             name.color = textColors[1];
            } else {
             name.color = textColors[0];
            }
        }
        // - rankNoText
        rankNoText.color = isMyTile ? rankNoTextColors[1] : rankNoTextColors[0];
        
        // - text
        totalWinCount.color = textColors[isMeInt];
        easyWinCount.color = textColors[isMeInt];
        normalWinCount.color = textColors[isMeInt];
        hardWinCount.color = textColors[isMeInt];
        RenderUnitAvatars(user.unitIds);
    }
    private void RenderUnitAvatars(List<string> unitIds) {
        for (var i = 0; i < unitIds.Count; i++)
        {
            var id = unitIds[i];
            StartCoroutine(Common.RenderUnitAvatar(id, unitImgs[i]));
        }
    }
}