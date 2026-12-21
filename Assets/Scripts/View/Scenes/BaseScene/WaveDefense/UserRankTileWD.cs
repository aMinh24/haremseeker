using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.WaveDefense.Entities;

public class UserRankTileWD : MonoBehaviour
{
    [Header("Ranks")] public Image rankImg;
    public List<Sprite> rankSprites;
    public List<Sprite> bgSprites = new List<Sprite>();
    public List<Color32> rankNoTextColors;
    public List<Color32> textColors;

    [HideInInspector] private TextMeshProUGUI rankNoText;
    [Header("Info")] public new TextMeshProUGUI name;
    public TextMeshProUGUI waveCleared;
    
    public bool isMyTile = false;
    // 0: their color
    // 1: my color

    private void Awake()
    {
        rankNoText = rankImg.GetComponentInChildren<TextMeshProUGUI>();
    }

    public void RenderData(PlayerWaveDefenseData user,bool isMe, int rankNo = 0)
    {
        // Set text
        name.text = user.name;
        waveCleared.text = user.maxWaveReached.ToString();
        
        var rankSpriteIndex = Math.Clamp(rankNo, 0, 4);
        var hasSpecialIcon = rankNo is >= 1 and <= 3 ;
        rankNoText.gameObject.SetActive(!hasSpecialIcon);

        // Top 3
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
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(70f, 70f);
        } else if (Convert.ToBoolean(isMeInt) && isMyTile)
        {
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(56f, 24f);
        }
        else
        {
            rankImg.GetComponent<RectTransform>().sizeDelta = new Vector2(46f, 46f);
        }
        // Set Color
        // - usernameText
        // if (!Convert.ToBoolean(isMeInt))
        // {
        // }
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
        waveCleared.color = textColors[isMeInt];
    }
}