using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace GameChat
{


    public class AddFriendModalController : MonoBehaviour
    {
        public PlayerTile playerTileTemplate;
        public RectTransform playerPendingRequestListRTF;
        public GameObject playerPendingRequestSection;
        public RectTransform recentPlayersListRTF;
        public GameObject searchedPlayerSection;
        public RectTransform searchedPlayersListRTF;
        public RectTransform listContainerRTF;
        [Header("Form")]
        public FormController addFriendForm;
        public InputField usernameInput;
        [Header("Other")]
        public GameObject Loader;
        // >>>>>>
        private ContentFitterRefresh _sizeRefresher = null;

        private void Awake()
        {
            _sizeRefresher = listContainerRTF.GetComponent<ContentFitterRefresh>();
           // addFriendForm.OnSubmit = AddFriend;
          // addFriendForm.OnSubmit = SearchFriend;
            Loader.SetActive(true);
            addFriendForm.error.gameObject.SetActive(false);
        }

        private async void Start()
        {
            await RenderPlayerOutgoingRequest();
            await RenderRecentPlayers();
            Common.gameConfig.Chat.OnOutgoingRequestAccepted += (HandleOnRequestAccepted);
            Common.gameConfig.Chat.OnDataReloaded += HandleReloadedData;
            Loader.SetActive(false);
        }

        private void OnDestroy()
        {
            Common.gameConfig.Chat.OnOutgoingRequestAccepted -= HandleOnRequestAccepted;
            Common.gameConfig.Chat.OnDataReloaded -= HandleReloadedData;
        }

        private async void HandleReloadedData(List<ChatController.ReloadableDataType> reloadedDataTypes)
        {
            if (!reloadedDataTypes.Contains(ChatController.ReloadableDataType.OutcomingRequests)) return;
            await RenderPlayerOutgoingRequest();
            await RenderRecentPlayers();
        }

        private async void HandleOnRequestAccepted(UserInfoData user) {
            await RenderPlayerOutgoingRequest();
            await RenderRecentPlayers();
        }

        private async Task RenderPlayerOutgoingRequest()
        {
            var myReq = await ChatController.GetOutgoingRequests();
            if (!ChatController.HasOutcomingFriendRequests) {
                playerPendingRequestSection?.SetActive(false);
                return;
            }
            playerPendingRequestSection?.SetActive(true);
            
            var childComponents = playerPendingRequestListRTF.GetComponentsInChildren<Transform>();
            foreach (var t in childComponents)
            {
                if (t==playerPendingRequestListRTF) continue;
                Destroy(t.gameObject);
            }

            myReq.ForEach(item => {
                RenderPlayer(item, playerPendingRequestListRTF);
            });
            StartCoroutine(RefreshLayout());
        }

        private IEnumerator RefreshLayout(){
            yield return new WaitForEndOfFrame();
            _sizeRefresher.RefreshContentFitters();
        }

        private async Task RenderRecentPlayers()
        {
            
            var myReq = await Common.gameConfig.Chat.GetRecentPlayers();

            // Clear list items
            var childComponents = recentPlayersListRTF.GetComponentsInChildren<Transform>();
            foreach (var t in childComponents)
            {
                if (t==recentPlayersListRTF) continue;
                Destroy(t.gameObject);
            }

            myReq.ForEach(async item => {
                if (item == null) return;
                var canAdd = 
                    (await ChatController.GetFriends()).All(friend => item.id != friend.id) && 
                    (await ChatController.GetOutgoingRequests()).All(friend => item.id != friend.id);
                RenderPlayer(item, recentPlayersListRTF, false, canAdd);
            });
            StartCoroutine(RefreshLayout());
            
        }

        private void RenderPlayer(UserInfoData player, Transform list,
            bool isAOutgoingRequest = true,
            bool canAdd = true
        )
        {
            // Prevent creating more tile if player has already been friend
            if (!canAdd) return;
            var playerTile = Instantiate(playerTileTemplate, list);
            playerTile.gameObject.SetActive(true);
            playerTile.OnRemove = RemoveRequest;
            playerTile.OnRequest = SendRequest;
            playerTile.IsAOutgoingRequest = isAOutgoingRequest;
            playerTile.RenderPlayer(player, canAdd);
        }
        
        public void Close() {
            ModalController.Instance.CloseModal();
        }
  
        /// <summary>
        /// API "ListUserBySearch" filter by DisplayName, UserName, gmail
        /// </summary>
        public async void SearchFriend()
        {
            var username = usernameInput.text.Trim().ToLower();
            try
            {
                searchedPlayerSection?.SetActive(false);
                addFriendForm.error.gameObject.SetActive(false);
                var childComponents = searchedPlayersListRTF.GetComponentsInChildren<Transform>();
                foreach (var t in childComponents)
                {
                    if (t == searchedPlayersListRTF) continue;
                    Destroy(t.gameObject);
                }

                if (string.IsNullOrEmpty(username))
                {
                    addFriendForm.ShowError(LanguageKeys.ChatAddFriendInvalidUsernameMsg.Text());
                    return;
                }

                var rsUserIE = await ServerController.Instance.RpcClient.ListUserBySearch(
                    Common.gameConfig.Session,
                    username
                );

                if (!rsUserIE.Any())
                {
                    Logger.InvalidInfo("AddFriend", "Invalid username");
                    addFriendForm.ShowError("Not have any user: " + username);
                    return;
                }

                var rs = await ServerController.Instance.Client.GetUsersAsync(
                    Common.gameConfig.Session,
                    rsUserIE
                );

                if (!rs.Users.Any())
                {
                    Logger.InvalidInfo("AddFriend", "Invalid username");
                    addFriendForm.ShowError("Not have any user: " + username);

                    return;
                }

                Debug.Log("Search friend by name :" + rs.Users.Count());

                searchedPlayerSection?.SetActive(true);

                foreach (var item in rs.Users)
                {
                    var userData = UserInfoData.FromIApiUser(item);
                    if(userData.id==Common.gameConfig.Owner.id) continue;
                    RenderPlayer(userData, searchedPlayersListRTF, isAOutgoingRequest: false);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("SOMETHING WRONG IN FILTER USER:"+e);
            }
            StartCoroutine(RefreshLayout());
        }
        
        
        
        // public async void AddFriend() {
        //     var username = usernameInput.text;
        //     if (string.IsNullOrEmpty(username)) return;
        //     addFriendForm.submitButton.interactable = false;
        //
        //     var rs = await Common.gameConfig.Chat.AddFriend(username);
        //     switch (rs)
        //     {
        //         case -1:
        //             addFriendForm.ShowError(LanguageKeys.ChatAddFriendInvalidUsernameMsg.Text());
        //             // addFriendForm.ShowError("Invalid username/user not found!");
        //             break;
        //         case 0:
        //             addFriendForm.ShowMessage( LanguageKeys.ChatAddFriendBecomeFriendsMsg.Text().Replace("[username]", username));
        //             //addFriendForm.ShowMessage($"You and {username} has already been Friends");
        //             // Rerender list
        //             await RenderPlayerOutgoingRequest(); 
        //             await RenderRecentPlayers();
        //             break;
        //         default:
        //             addFriendForm.ShowMessage(LanguageKeys.ChatAddFriendSuccessfulMsg.Text().Replace("[username]", username));
        //             // addFriendForm.ShowMessage($"Friend request sent to {username}");
        //             // Rerender list
        //             await RenderPlayerOutgoingRequest(); 
        //             await RenderRecentPlayers();
        //             usernameInput.text= "";
        //             break;
        //     }
        //     addFriendForm.submitButton.interactable = true;
        // }

        private async void SendRequest(UserInfoData user) {
            Loader.SetActive(true);
            //addFriendForm.submitButton.interactable = false;
            var rs = await Common.gameConfig.Chat.AddFriend(user);

            if (rs != -1) {
                await RenderPlayerOutgoingRequest(); 
                await RenderRecentPlayers();
            }
           // addFriendForm.submitButton.interactable = true;
            Loader.SetActive(false);
        }

        private async void RemoveRequest(UserInfoData user) {
            Loader.SetActive(true);
            await ChatController.CancelMyFriendRequest(user);

            addFriendForm.error.gameObject.SetActive(false);

            await RenderPlayerOutgoingRequest();
            await RenderRecentPlayers();
            Loader.SetActive(false);
        }
    }
}