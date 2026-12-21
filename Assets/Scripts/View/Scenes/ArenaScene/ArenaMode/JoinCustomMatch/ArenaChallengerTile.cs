using System;
using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class ArenaChallengerTile : MonoBehaviour
{
    [Header("Info")]
    public TextMeshProUGUI usernameText;
    public PlayerAvatar playerAvatar;
    private Challenger _challengerData;
    public TextMeshProUGUI statusText;
    
    public  Action<Challenger> OnSelect = null;
    public void SetData(Challenger player)
    {
        _challengerData = player;
        usernameText.text = player.name;
        statusText.text = LanguageKeys.CommonOnline.Text();

        playerAvatar.RenderAvatar(player.avatarGame,player.avatarFrame);
        
    }

    public void onClick(){
       if(OnSelect != null) {
         OnSelect(_challengerData);
       }
    }
}
