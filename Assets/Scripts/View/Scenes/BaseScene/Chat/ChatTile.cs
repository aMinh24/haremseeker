using System;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GameChat
{
    public class ChatTile : MonoBehaviour {
    public PlayerAvatar playerAvatar;
    // public Image avatar;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI message;

    public Action<UserInfoData> OnSelect = null;
    public UserInfoData user;
    public void RenderMessage(ChatMessageData data, bool isMyMessage = false) {
        if (!isMyMessage) {
            RenderSender(data.user);
            user = data.user;
        }
        message.text = data.content.content;
        message.autoSizeTextContainer = true;

        var messageSize = message.GetComponent<RectTransform>().sizeDelta;
        var chars = message.text.ToCharArray().Count();

        if (chars > 35)
        {
            message.autoSizeTextContainer = false;
        }
    }
    public void RenderSender(UserInfoData user) {
        // StartCoroutine(Common.RenderAvatarByIndex(user.avatarGame, avatar));
        if(playerAvatar.gameObject.activeSelf) playerAvatar.RenderAvatar(user.avatarGame,user.avatarFrame);
        nameText.text = user.name;
    }

    public void Select()
    {
        Debug.Log("Select:"+user.name+" in friend chat");
        OnSelect?.Invoke(user);
    }

    public void FormatChat(bool isSingle=true)
    {
        try
        {
            if (isSingle)
            {
               
                playerAvatar.gameObject.SetActive(false);
                nameText.gameObject.SetActive(false);
                var horizontal = GetComponent<HorizontalLayoutGroup>();
                horizontal.padding.left = 180;
            }
        }
        catch (Exception e)
        {
          Debug.LogWarning("Missing something in CHAT TITLE");
        }
       
    }
}
}
