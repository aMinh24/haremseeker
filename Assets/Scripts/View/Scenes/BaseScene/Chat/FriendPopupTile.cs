using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

namespace GameChat
{
    public class FriendPopupTile : MonoBehaviour
    {
        [Header("Avatar")]
        public PlayerAvatar playerAvatar;
        // public Image avatar;
        public Image statusIcon;
        public Sprite statusOnlineIcon;
        public Sprite statusOfflineIcon;
        [Header("Info")]
        public TextMeshProUGUI username;
        public TextMeshProUGUI status;
        public Color statusOnlineColor;
        public Color statusOfflineColor;
        public Image alertIcon;
        [Header("Frame")]
        public Image frame;
        public Sprite defaultFrame;
        public Sprite activeFrame;
        public Action<UserInfoData> OnSelect = null;
        public UserInfoData user;
        public Button btnChallenge;
        private Coroutine _timer;


        // >>>>> 
        private bool _isChatting = false;
        public bool isChatting
        {
            get => _isChatting;
            set
            {
                _isChatting = value;
                frame.sprite = _isChatting ? activeFrame : defaultFrame;
            }
        }

        private void Awake()
        {
            frame = GetComponent<Image>();
        }
        public void RenderFriend(UserInfoData user)
        {
            this.user = user;
            // StartCoroutine(Common.RenderAvatarByIndex(user.avatarGame, avatar));
            playerAvatar.RenderAvatar(user.avatarGame, user.avatarFrame);
            username.text = user.name;

            RenderStatus(user.isOnline);
            if(btnChallenge != null){
            btnChallenge.interactable = false;
            StartCoroutine(WaitForExpire());
            }
            if (ChatController.HasUnseenMessage(user.id)) Ping();
        }
        IEnumerator WaitForExpire(){
            yield return new WaitUntil(()=> !Common.gameConfig.Arena.PendingFriendlyMatches.ContainsKey(user.id));
            btnChallenge.interactable = true;       
        }
        public void RenderStatus(bool isOnline)
        {
            if (status == null) return;
            //            status.text = isOnline ? "Online" : "Offline";
            status.text = isOnline ? LanguageKeys.CommonOnline.Text() : LanguageKeys.CommonOffline.Text();

            status.color = isOnline ? statusOnlineColor : statusOfflineColor;
            statusIcon.sprite = isOnline ? statusOnlineIcon : statusOfflineIcon;
        }
        public async void AcceptFriendRequest()
        {

            await Common.gameConfig.Chat.AcceptFriendRequest(user);
        }
        public async void DeclineFriendRequest()
        {
            await Common.gameConfig.Chat.RemoveFriendRequest(user);
        }
        public void Select()
        {
            OnSelect?.Invoke(user);
            ChatController.Seen(user.id);
            alertIcon.gameObject.SetActive(false);
        }
        public void Ping()
        {
            alertIcon.gameObject.SetActive(true);
        }

        public async void AbortChallenge()
        {
            await Common.gameConfig.Arena.CleanUpAfterChallenge(true, user.id);
        }

        public async void Challenge()
        {
            // old: maxGuestCount = 0, password = Common.GetUniqueId() , to make private match
            var rs = await Common.gameConfig.Arena.CreateFriendlyMatch(user.id, new ArenaCustomMatchCreateData()
            {
                name = Common.gameConfig.Owner.name,
                maxGuestCount = 50,
                password = null
            });
            if (rs == null) return;
            ChatController.SendChallenge(user.id, rs.MatchId, rs.password);

            PendingInviteChat.Instance.CountDownPending(user.id, OnStart: () =>
             {
                 if (btnChallenge != null)
                 {
                     btnChallenge.interactable = false;
                 }
             }, OnEnd: () =>
             {
                
                 if (btnChallenge != null)
                 {
                     btnChallenge.interactable = true;
                 }
             });
        }

    }
}