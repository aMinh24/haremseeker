using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArenaRoomPlayerInfo : MonoBehaviour
{
    [Header("UI")]
    public GameObject removeButon;
    public Sprite defaultImage;

    [Header("Info")]
    public TextMeshProUGUI usernameText;
    public GameObject hostIcon = null;
    public Image avatar;

    [Header("Stat")]
    public TextMeshProUGUI winCount;
    public TextMeshProUGUI lossCount;
    public TextMeshProUGUI streakCount;

    [Header("Unit set")]
    public List<Image> unitAvatars;
    private Challenger _playerData = null;
    public bool HasPlayerData => _playerData != null;
    private const int UNIT_SET_COUNT = 3;

    public void SetData(Challenger challengerData, bool isHost = false, bool canRemove = false)
    {
        if (challengerData == null)
        {
            ClearData();
            return;
        }
        
        _playerData = challengerData;
        usernameText.autoSizeTextContainer = true;
        usernameText.text = challengerData.name;
        hostIcon?.SetActive(isHost);
        removeButon?.SetActive(canRemove);

        winCount.text = challengerData.winCount.ToString();
        lossCount.text = challengerData.lossCount.ToString();
        streakCount.text = challengerData.streakCount.ToString();

        StartCoroutine(Common.RenderAvatarByIndex(challengerData.avatarGame, avatar));
        RenderUnitSetImages();
    }
    public void RenderUnitSetImages(List<string> unitIds = null)
    {
        var renderableIds = unitIds ?? _playerData.arenaUnitIds;
        for (var i = 0; i < UNIT_SET_COUNT; i++)
        {
            var id = renderableIds?.ElementAtOrDefault(i);
            if (id == null)
            {
                unitAvatars[i].sprite = defaultImage;
            }
            else
            {
                StartCoroutine(Common.RenderUnitAvatar(id, unitAvatars[i]));
            }
        }
    }

    public void ClearData()
    {

        usernameText.autoSizeTextContainer = false;
        usernameText.text = null;

        if (hostIcon != null)
        {
            hostIcon.SetActive(false);
        }

        winCount.text = "";
        lossCount.text = "";
        streakCount.text = "";

        if (avatar != null && avatar.sprite != null)
        {
            avatar.sprite = defaultImage;
        }

        foreach (var t in unitAvatars.Where(t => t != null && t.sprite != null))
        {
            t.sprite = defaultImage;
        }
    }

}
