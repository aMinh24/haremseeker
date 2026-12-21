using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UserRankTile : MonoBehaviour
{
    [Header("Ranks")] public Image rankImg;
    public List<Sprite> rankSprites;
    public List<Sprite> bgSprites = new List<Sprite>();
    public List<Color32> rankNoTextColors;
    public List<Color32> textColors;

    [SerializeField] private TextMeshProUGUI rankNoText;
    [Header("Info")] public new TextMeshProUGUI name;
    public TextMeshProUGUI totalWinCount;
    public TextMeshProUGUI winCount;
    public TextMeshProUGUI lossCount;
    public TextMeshProUGUI maxStreakCount;
    [Header("Units")] public List<Image> unitImgs;

    public bool isMyTile = false;
    // 0: their color
    // 1: my color

    private void Awake()
    {
        rankNoText = rankImg.GetComponentInChildren<TextMeshProUGUI>();
       
    }

    public void RenderData(string userName, int userWinCount, int userLossCount, int userStreakCount,
        IList<string> userArenaUnitIds, bool isMe, int rankNo = 0)
    {
        // Set text
        name.text = userName;
        totalWinCount.text = userWinCount.ToString();
        winCount.text = userWinCount.ToString();
        lossCount.text = userLossCount.ToString();
        maxStreakCount.text = userStreakCount.ToString();
        
        var rankSpriteIndex = Math.Clamp(rankNo, 0, 4);
        var hasSpecialIcon = rankNo >= 1 && rankNo <=3 ;
       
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
        totalWinCount.color = textColors[isMeInt];
        winCount.color = textColors[isMeInt];
        lossCount.color = textColors[isMeInt];
        maxStreakCount.color = textColors[isMeInt];
        
        
        StartCoroutine(RenderUnitAvatars(userArenaUnitIds.ToList()));
    }
    public void RenderData(Challenger user,bool isMe, int rankNo = 0)
    {
        RenderData(user.name, user.winCount, user.lossCount, user.streakCount, user.arenaUnitIds, isMe, rankNo);
    }
    
    
    private IEnumerator RenderUnitAvatars(List<string> arenaUnitIds) {
        for (var i = 0; i < arenaUnitIds.Count; i++)
        {
            var id = arenaUnitIds[i];
            var path = "avatar/units/" + id + ".png";
            yield return Common.loadSprite(path, (image, data, sprite) =>
            {
                unitImgs[i].sprite = sprite;
            });
        }
    }
}