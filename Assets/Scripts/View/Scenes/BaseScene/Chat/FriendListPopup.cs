using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;
using System.Globalization;
using System.Threading.Tasks;
using Constants;
using NaughtyAttributes;
using TMPro;
using Task = System.Threading.Tasks.Task;
using Unity.VisualScripting;

namespace GameChat
{
    public class FriendListPopup : MonoBehaviour
    {
        public List<FriendPopupGroup> groupControllers;
        public RectTransform groupListRTF;
        public FriendPopupGroup incomingRequestGroup;
        public FriendPopupGroup friendGroup;//offline
        public FriendPopupGroup friendGroupOnline;//online
        public FriendPopupGroup frienBlockedGroup;
        public FriendPopupGroup strangerGroup;
        public ChatPopup chatPopupController;

        [Header("Form")]
        public FormController searchForm;
        public InputField searchField;

        [Header("Other")]
        public GameObject AddFriendModal;
        public GameObject Loader;
        // >>>>>>>
        private VerticalLayoutGroup _listLayout = null;
        private UserInfoData _currentInChatUser = null;
        private ContentFitterRefresh _listSizeRefresher = null;
        private bool _isTyping = false;
        //---List userInfor Data ----
        private List<UserInfoData> userOnlines;
        private List<UserInfoData> userOffines;
        private List<UserInfoData> userBlocks;
        private List<UserInfoData> userStrangers;

        [Header("TESTING")] [SerializeField] private TMP_Text textLog;
        private void Awake()
        {
             Common.gameConfig.Arena.RoomChangedNotifier += CatchJoinRoom;
            Common.gameConfig.Arena.RoomNavigationNotifier += HandleChallengeNavigation;

            _listLayout = groupListRTF.GetComponent<VerticalLayoutGroup>();
            _listSizeRefresher = groupListRTF.GetComponent<ContentFitterRefresh>();
            incomingRequestGroup.OnUpdate += OnGroupUpdate;
            friendGroup.OnUpdate += OnGroupUpdate;
            friendGroup.OnSelect += StartChat;

            friendGroupOnline.OnUpdate += OnGroupUpdate;
            friendGroupOnline.OnSelect += StartChat;
            
            frienBlockedGroup.OnUpdate += OnGroupUpdate;
            frienBlockedGroup.OnSelect += StartChat;
            
            strangerGroup.OnUpdate += OnGroupUpdate;
            strangerGroup.OnSelect += StartChat;
            
            // Hide chat popup on default
           // chatPopupController.gameObject.SetActive(false);
            chatPopupController.OnClose += HandleOnChatPopupClose;
        }

        private void CatchJoinRoom(string arg1, string arg2)
        {
            if(gameObject != null){
               ModalController.Instance.CloseModal(this.gameObject);
            }
        }

        private void HandleChallengeNavigation(bool success, GameScenes scene, object data)
        {
           if(gameObject != null){
               ModalController.Instance.CloseModal(this.gameObject);
            }
        }
        
        private async void Start()
        {
         
            //StartCoroutine(searchForm.FocusField(0));
            searchField.onValueChanged.AddListener(delegate { OnSearchInputValueChange(); });
          
            

            Common.gameConfig.Chat.OnFriendStatusChanged += RefreshFriendStatuses;
            Common.gameConfig.Chat.OnNewMessageReceived += (PingTile);
            Common.gameConfig.Chat.OnUnseenMessageReceived += (PingTileWithUsername);

            Common.gameConfig.Chat.OnIncomingRequestReceived += (HandleOnNewIncomingRequest);
            Common.gameConfig.Chat.OnOutgoingRequestAccepted += (HandleOnRequestAccepted);
            Common.gameConfig.Chat.OnIncomingRequestResolved += HandleOnResolvedIncomingRequest;
            Common.gameConfig.Chat.OnDataReloaded += HandleReloadedData;
            ChatController.InitGlobalChat();
          
            RenderGroups();
            OpenPanelGlobalChat();
            
        }
        private void OnDestroy()
        {
            incomingRequestGroup.OnUpdate -= OnGroupUpdate;
            friendGroup.OnUpdate -= OnGroupUpdate;
            friendGroup.OnSelect -= StartChat;

            frienBlockedGroup.OnUpdate -= OnGroupUpdate;
            frienBlockedGroup.OnSelect -= StartChat;
            
            strangerGroup.OnUpdate -= OnGroupUpdate;
            strangerGroup.OnSelect -= StartChat;
            
            Common.gameConfig.Chat.OnIncomingRequestReceived -= (HandleOnNewIncomingRequest);
            Common.gameConfig.Chat.OnNewMessageReceived -= (PingTile);
            Common.gameConfig.Chat.OnIncomingRequestResolved -= (HandleOnResolvedIncomingRequest);
            Common.gameConfig.Chat.OnDataReloaded -= HandleReloadedData;

             Common.gameConfig.Arena.RoomChangedNotifier -= CatchJoinRoom;

            Common.gameConfig.Arena.RoomNavigationNotifier -= HandleChallengeNavigation;

        }

        private void CancelAllInvite(){
            foreach (var (userId, matchData) in Common.gameConfig.Arena.PendingFriendlyMatches)
            {
                Common.gameConfig.Arena.CleanUpAfterChallenge2(true, userId);
            }
        }

        private async void HandleReloadedData(List<ChatController.ReloadableDataType> reloadedDataTypes)
        {
            if (!reloadedDataTypes.Intersect(new List<ChatController.ReloadableDataType>()
            {
                ChatController.ReloadableDataType.IncomingRequests,
                ChatController.ReloadableDataType.Friends
            }).Any()) return;

            RenderGroups();
        }

        private void PingTile(string roomId, ChatMessageData message = null, bool isLoadedFromList = false)
        {
            var tile = friendGroup.SavingTile.Values.FirstOrDefault(item => item.user.id == roomId);
            if (tile == null) return;

            // If new message has already from the user in the current chat, skip and mark it as seen
            var isCurrentChat = _currentInChatUser != null && tile.user.id == _currentInChatUser.id;
            if (isCurrentChat)
            {
                ChatController.Seen(message.user.id);
                return;
            };
            tile.Ping();
        }

        private void PingTileWithUsername(string username)
        {
            var tile = friendGroup.SavingTile.Values.FirstOrDefault(item => item.user.name == username);
            if (tile == null) return;
            if (_currentInChatUser != null && tile.user.id == _currentInChatUser.id) return;
            tile.Ping();
        }

        private void RefreshFriendStatuses(UserInfoData user)
        {
            RenderFriends();
        }

        private void OnSearchInputValueChange()
        {
            var searchValue = searchField.text;
            if (_isTyping)
            {
                StopCoroutine("DebouncedSearch");
            }
            _isTyping = true;
            StartCoroutine(DebouncedSearch(searchValue));

        }
        private IEnumerator DebouncedSearch(string text)
        {
            const float DELAY = 0.5f;
            yield return new WaitForSeconds(DELAY);
            RenderFriends(text); //search name friend OFF OR ONL 
            friendGroupOnline.RenderTiles(userOnlines);
            friendGroup.RenderTiles(userOffines);
            _isTyping = false;
        }

        private async void RenderFriends(string searchString = null,bool force=false)
        {
            var friendLists = (await ChatController.GetFriends(force)).FindAll(user =>
                string.IsNullOrEmpty(searchString) ||
                user.name.StartsWith(searchString, ignoreCase: true, CultureInfo.CurrentCulture));
            userOnlines = friendLists.Where(u => u.isOnline).ToList();
            userOffines = friendLists.Where(u => !u.isOnline).ToList();
        
          
        }
        private async void RenderFrBlocked(string searchString = null,bool force=false)
        {
             userBlocks = (await ChatController.GetBlockedPlayers(force)).FindAll(user =>
                string.IsNullOrEmpty(searchString) ||
                user.name.StartsWith(searchString, ignoreCase: true, CultureInfo.CurrentCulture));

            Logger.Info("RenderingFrBlocked", userBlocks.Count.ToString());
            
           
        }
        private async void RenderStrangers(string searchString = null )
        {
             userStrangers = (await ChatController.GetStrangerUsers()).FindAll(user =>
                string.IsNullOrEmpty(searchString) ||
                user.name.StartsWith(searchString, ignoreCase: true, CultureInfo.CurrentCulture));
            
        }
        private void HandleOnNewIncomingRequest(UserInfoData user)
        {
            
            RenderIncomingRequests();
        }

        private void HandleOnResolvedIncomingRequest(UserInfoData user)
        {
            RenderGroups();
        }

        private async void RenderIncomingRequests()
        {
            // Hide group if not requests found
            
            incomingRequestGroup.gameObject.SetActive(ChatController.HasIncomingFriendRequests);
            if (!ChatController.HasIncomingFriendRequests)
            {
                return;
            }
 
            incomingRequestGroup.gameObject.SetActive(true);
            incomingRequestGroup.RenderTiles(await ChatController.GetIncomingRequests());
        }
        public void AddFriend()
        {
            ModalController.Instance.OpenModal(AddFriendModal);
        }
        public void Close()
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            ModalController.Instance.CloseModal(this.gameObject);
        }

        private void OnGroupUpdate()
        {
            // Refresh layout auto-sizer
            StartCoroutine(RefreshLayout());
        }

        private IEnumerator RefreshLayout()
        {
            yield return new WaitForEndOfFrame();
            _listSizeRefresher.RefreshContentFitters();
        }

        private async  void RenderGroups()
        {
            Loader?.SetActive(true);

            RenderIncomingRequests();
            //--init get api--
            await Task.Run(() =>
            {
                RenderFriends();
                RenderFrBlocked();
                RenderStrangers();
                Debug.Log("Render API");
                Task.Delay(1000).Wait();
            });
            //--init render--
            friendGroupOnline.RenderTiles(userOnlines);
            friendGroup.RenderTiles(userOffines);
            frienBlockedGroup.RenderTiles(userBlocks);
            strangerGroup.RenderTiles(userStrangers);
            ChatController.UnseenRoomIds.ForEach(PingTileWithUsername);
            Loader.SetActive(false);
            Debug.Log("Render chat end");
        }

        private void HandleOnChatPopupClose()
        {
            var tile = friendGroup.SavingTile.Values.FirstOrDefault(item => item?.user?.id == _currentInChatUser?.id);
            if (tile != null)
            {
                tile.isChatting = false;
            }
            _currentInChatUser = null;
        }

        private void StartChat(UserInfoData user)
        {
            if (_currentInChatUser != null)
            {
                // Prevent re-opening current chat window
                if (_currentInChatUser.id == user.id) return;
                HandleOnChatPopupClose();
            }
            chatPopupController.gameObject.SetActive(true);
            chatPopupController.StartChat(user);
            _currentInChatUser = user;
            
            var tileIndex = friendGroup.SavingTile.Values.FirstOrDefault(item =>
                item.user.id == _currentInChatUser.id);
            if (tileIndex == null) return;
            tileIndex.isChatting = true;
        }

        private void HandleOnRequestAccepted(UserInfoData newFriend)
        {
            RenderFriends();
        }

        public void OpenPanelListFriend() //set event in button navigation
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            chatPopupController.gameObject.SetActive(false);
        }
        public  void OpenPanelGlobalChat()//set event in button navigation
        {
            //SoundManager.Instance.PlaySfx(SfxClips.Click);
            chatPopupController.isGlobalChat = true;
            if (chatPopupController.gameObject.activeSelf)
            {
                chatPopupController.gameObject.SetActive(false);
              
            }  
            chatPopupController.gameObject.SetActive(true);

           
            chatPopupController.StartChat(ChatController.GLOBAL_CHAT);
        }
        
        #region DEBUG

        public async void showAllFriend() //set event in button testing
        {
            textLog.text = "";
            var friendLists = (await ChatController.GetFriends(true));
            foreach (var fr in friendLists)
            {
                textLog.text += fr.name+"\n";
            }
        }
        public async void showAllBlocked() //set event in button testing
        {
            textLog.text = "";
            var friendLists = (await ChatController.GetBlockedPlayers());
            foreach (var fr in friendLists)
            {
                textLog.text += fr.name+"\n";
            }
        }

        #endregion

       
    }
}