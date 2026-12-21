using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class PlayerTile : MonoBehaviour {
    // public Image avatar;
    public PlayerAvatar playerAvatar;
    public TextMeshProUGUI playerName;
    public Action<UserInfoData> OnRemove = null;
    public Action<UserInfoData> OnRequest = null;
    public Button addButton;
    public Button cancelButton;
    public bool IsAOutgoingRequest {
        set {
            cancelButton.gameObject.SetActive(value);
            addButton.gameObject.SetActive(!value);
            cancelButton.interactable = value;
            addButton.interactable = !value;
        }
    }
    // >>>> 
    private UserInfoData _user;
    public void RenderPlayer(UserInfoData player, bool canAdd = true) {
        _user = player;
        playerAvatar.RenderAvatar(player.avatarGame,player.avatarFrame);
        // StartCoroutine(
        //     Common.RenderAvatarByIndex(player.avatarGame, avatar)
        // );
        playerName.text = player.name;
        addButton.interactable = canAdd;
    }
    public void CancelRequest() {
        cancelButton.interactable = false;
        OnRemove?.Invoke(_user);
    }
    public void SendRequest() {
        addButton.interactable = false;
        OnRequest?.Invoke(_user);
    }
}