using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChallengerInfo : MonoBehaviour {
    [Header("Info")]
    public TextMeshProUGUI usernameText;
    public PlayerAvatar playerAvatar;

    [Header("Stat")]
    public TextMeshProUGUI winCount;
    public TextMeshProUGUI lossCount;
    public TextMeshProUGUI streakCount;

    [Header("Unit set")]
    public List<Image> unitAvatars;

    private void RenderText(TextMeshProUGUI text, string value) {
        if (text == null) return;
        text.text = value;
    }

    public void RenderInfo(Challenger challengerData) {
        RenderText(usernameText, challengerData.name);
        RenderText(winCount, challengerData.winCount.ToString());
        RenderText(lossCount, challengerData.lossCount.ToString());
        RenderText(streakCount, challengerData.streakCount.ToString());

        playerAvatar.RenderAvatar(challengerData.avatarGame,challengerData.avatarFrame);
        
        for (var i = 0; i < challengerData.arenaUnitIds.Count; i++)
        {
            var id = challengerData.arenaUnitIds[i];
            StartCoroutine(Common.RenderUnitAvatar(id, unitAvatars[i]));
        }
    }
}