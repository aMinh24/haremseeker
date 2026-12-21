using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
//using UniSoftwareKeyboardArea;
using UnityEngine;
using UnityEngine.UI;

namespace GameChat
{
    public class ChatPopup : MonoBehaviour {
      
        
        [Header("Template")]
        public GameObject myBubbleTemplate;
        public GameObject userBubbleTemplate;
        public GameObject blockedTemplate;
    
        [Header("Boolean")]
        [SerializeField] private bool isBlocked;
         public bool isGlobalChat;
         private bool firstInitGlobalChat = false;
        [Header("Messages")]
        public ScrollRect scrollRect;
        public RectTransform listRTF;
        
        [Header("Form")]
        public Button sendBtn;
        public TMP_InputField messageInput;
        public FormController form;
        public TMP_Text textHeader;
        public Button btnAddFriend;
        [Header("Other")]
        public GameObject Loader;
        private string _previousIdUser;
        private ContentFitterRefresh _layoutRefresher = null;
        public RectTransform listContainerRTF;
        private ContentFitterRefresh _sizeRefresher = null;
        private TouchScreenKeyboard keyboard;
        private UserInfoData _userCurrentChat;
        private bool isDestroyed = false;
        [SerializeField] private GameObject navigationInGlobalChat;
        //Action
        public event Action OnClose = null;
        public event Action OnBeforeMessageShow = null;
        
        [Header("Feature in setting")]
        [SerializeField]  private GameObject _panelSetting;
        private bool tooglePanelSetting = true;
        [SerializeField] private GameObject _objBlock;
        [SerializeField] private GameObject _objUnBlock;
        [SerializeField]
        private ShowSelectionController PanelSelection;
        
        [Header("Debug")] 
        [SerializeField, ReadOnly]
        private string _currentRoomId = null;
        
        private void Awake() {
            _layoutRefresher = listRTF.GetComponent<ContentFitterRefresh>();
            if (form == null) form = GetComponent<FormController>();
            _sizeRefresher = listContainerRTF.GetComponent<ContentFitterRefresh>();
            sendBtn.interactable  = false;
            navigationInGlobalChat.SetActive(false);
        }

        private void OnEnable()
        {
            messageInput.onTouchScreenKeyboardStatusChanged.AddListener(HandleKeyboardStatusChange);
        }
        private async void Start()
        {
            form.OnSubmit = SendMessage;
        }

        private bool _firstPushKeyBoard=true;
        
        private void Update()
        {
            if (messageInput.isFocused)
            {
                if (_firstPushKeyBoard)
                {
                    MoveScrollRectY(40*(Common.gameConfig.OriginalResolution.height)/100);
                    _firstPushKeyBoard = false;
                }
            }else if (!messageInput.isFocused)
            {
                if (!_firstPushKeyBoard)
                {
                    MoveScrollRectY(0);
                    _firstPushKeyBoard = true;
                }
                
            }
        }
        //WARNING: FUNCT "SoftwareKeyboardArea" ACCESS OS TO GET INFORMATION KEYBOARD
        // BUG CRITICAL : WHEN USE THIS CAN CRASH GAME WHEN TYPING IN CHAT  
        /*private IEnumerator OnInputFieldSelect()
        {
            yield return new WaitForSeconds(0.5f);
            float heightKeyBoard = SoftwareKeyboardArea.GetHeight(true);
            scrollRect.transform.localPosition = new Vector2(scrollRect.transform.localPosition.x,heightKeyBoard);
            Debug.Log("User keyboard1."+heightKeyBoard);
            _firstPushKeyBoard = false;
        }*/
        private void HandleKeyboardStatusChange(TouchScreenKeyboard.Status status)
        {
            switch (status)
            {
                case TouchScreenKeyboard.Status.Visible:
                    MoveScrollRectY(0);
                    _firstPushKeyBoard = true;
                    Debug.Log("User finished Visible.");
                    break;
                case TouchScreenKeyboard.Status.Done:
                    Debug.Log("User finished input.");
                    SendMessage();
                    MoveScrollRectY(0);
                    _firstPushKeyBoard = true;
                    break;
                case TouchScreenKeyboard.Status.Canceled:
                    Debug.Log("User canceled input.");
                    MoveScrollRectY(0);
                    _firstPushKeyBoard = true;
                    break;
                default:
                    Debug.Log("Keyboard status changed: " + status);
                    MoveScrollRectY(0);
                    _firstPushKeyBoard = true;
                    break;
            }
        }

        
        public async void StartChat(string roomId, bool shouldGetOldMessages = true)
        {
            Loader.SetActive(true);
            if (isDestroyed) return;
            var chatData = Common.gameConfig.Chat.GetChannel(roomId);

            if (isGlobalChat)
            {
                navigationInGlobalChat.SetActive(true);
                textHeader.text = LanguageKeys.ChatSocialTitle.Text();
            }
            else
            { 
                navigationInGlobalChat.SetActive(false);
                textHeader.text = _userCurrentChat != null ? _userCurrentChat.name : "Person";
            }
            if (chatData == null) {
                Close();
                return;
            }

            _currentRoomId = roomId;
            Logger.Info("Start chatting in " + roomId);
            try
            {
                // Clear message in prev session
                ClearList();
                if (shouldGetOldMessages)
                {
                    var messages = await ChatController.GetMessages(roomId);
                    if (roomId == "GLOBAL_CHAT" && firstInitGlobalChat==false)
                    {
                        firstInitGlobalChat = true;
                        await Task.Delay(1000);
                    }
                    for (var index = 0; index < messages.Count; index++)
                    {
                        var isLast = messages.Count - 1 <= index;
                        RenderMessage(messages[index], isLast);
                    }
                    changeStateBlockedUI();
                }
                // Reassigning event
                Common.gameConfig.Chat.OnNewMessageReceived -= HandleNewMessage;
                Common.gameConfig.Chat.OnNewMessageReceived += HandleNewMessage;

                Loader.SetActive(false);
                sendBtn.interactable = true;
            }
            catch (Exception e)
            {
                Loader.SetActive(false);
                Logger.Exception(e);
            }
        }
        
        public async void StartChat(UserInfoData user)
        {
            _userCurrentChat = user;
            Task<bool> taskCheckStatus = CheckFriendStatus(user.id, 3);
            isBlocked = await taskCheckStatus;
            StartChat(user.id);
            
            ResetStateButtonAddfriend();
        }
        
        private  void OnDestroy()
        {
            // Clean up
            _currentRoomId = null;
            isDestroyed = true;
            Common.gameConfig.Chat.OnNewMessageReceived -= (HandleNewMessage);
            OnClose?.Invoke();
        }

        private void OnDisable()
        {
            _userCurrentChat = null;
            
            btnAddFriend.onClick.RemoveAllListeners();
            btnAddFriend.gameObject.SetActive(false);
            btnAddFriend.interactable=true;
            
            Common.gameConfig.Chat.OnNewMessageReceived -= (HandleNewMessage);
            messageInput.onTouchScreenKeyboardStatusChanged.RemoveListener(HandleKeyboardStatusChange);
            OnClose?.Invoke();
        }

        private void HandleNewMessage(string roomId, ChatMessageData message, bool isLoadedFromList = false)
        {
            if (isLoadedFromList) return;
            try
            {

                if (string.IsNullOrEmpty(_currentRoomId)) return;
                if (roomId != _currentRoomId) return;
                
                OnBeforeMessageShow?.Invoke();
                RenderMessage(message, true);

            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
        }
        
        public async void SendMessage() {
          
            if (string.IsNullOrEmpty(_currentRoomId)) return;
            ChatController.Seen(_currentRoomId);

             var message = messageInput.text;
             if (string.IsNullOrEmpty(message)) return;
            // sendBtn.interactable = false;
             var userChatData = Common.gameConfig.Chat.GetChannel(_currentRoomId);
             if (!userChatData.isJoin)
             {
                 Logger.Info("Room User Count:"+userChatData.users.Count+"/"+userChatData.isJoin);
                 return;
             }
             var messageData = await Common.gameConfig.Chat.SendMessage(_currentRoomId, message);
             // Refocus
             sendBtn.interactable = true;
             //StartCoroutine(form.FocusField(0));
             if (messageData == null) return;

             // Render message to list
             RenderMessage(messageData, true);
             // Empty input
             messageInput.text = "";
        }
        private void RenderMessage(ChatMessageData message, bool shouldScrollToBottom = false)
        {
            Logger.Info("Rendering message");
            try
            {
                var isMe = GameConfig.IsMe(message.user.id);
                var chatTileGO = Instantiate(isMe ? myBubbleTemplate : userBubbleTemplate, listRTF);
                if (_previousIdUser == message.user.id) chatTileGO.GetComponent<ChatTile>().FormatChat();
                _previousIdUser = message.user.id;
                chatTileGO.SetActive(true);

                var chatTileComponent = chatTileGO.GetComponent<ChatTile>();
                chatTileComponent.RenderMessage(message, isMe);
                if (isGlobalChat) chatTileComponent.OnSelect += StartChatStranger;
                if (shouldScrollToBottom) StartCoroutine(IE_ScrollToBottom());
            }
            catch (Exception e)
            {
               Debug.LogError(e.Message);
            }
        }

        /// <summary>
        /// create and join room chat with a person stranger
        /// </summary>
        private async void StartChatStranger(UserInfoData user)
        {
            //update status online of use
            var rs =await ChatController.GetFriends(true);
            var friend = rs.FirstOrDefault(rsf => rsf.id == user.id);
            if (friend != null)
            {
                user = friend; 
            } 

            isGlobalChat = false;
            try
            {
                await ChatController.JoinRoom(user);
                StartChat(user);
            }
            catch (Exception e)
            {
                Debug.LogError("StartChatStranger Can Be Blocked");
            }
          
        }
        private IEnumerator IE_ScrollToBottom() {
            yield return new WaitForEndOfFrame();
            _layoutRefresher.RefreshContentFitters();
            scrollRect.verticalNormalizedPosition = 0f;
        }
        
        public void Close()
        {
            Debug.Log("Close PopUp Chat");
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            Loader.SetActive(true);
            sendBtn.interactable = false;
            gameObject.SetActive(false);
            _panelSetting.SetActive(false);
            isGlobalChat = false;
        }

        private void ClearList() {
            var childs = listRTF.childCount;
            for (var i = childs - 1; i > 0; i--)
            {
                var GO = listRTF.GetChild(i).gameObject;
                if (!GO.activeSelf) continue;
                Destroy(GO);
            }
        }

        public async void toogleSetting() //set event button setting in UI
        {
            
            if (!_userCurrentChat.isBlocked && !_userCurrentChat.isFriend) return; //can use feature setting in global chat
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            _panelSetting.SetActive(!isGlobalChat && tooglePanelSetting);
            tooglePanelSetting = !tooglePanelSetting;
            
        }

        public  void BlockFriend()//set event button BLOCK in UI
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            if (string.IsNullOrEmpty(_currentRoomId))   {
                throw new Exception("No room id found");
            }
            
            ModalController.Instance.ShowConfirm(
                LanguageKeys.BlockConfirm.Text(),
                LanguageKeys.BlockConfirmTitle.Text(),
                onOk: async () =>
                    {
                        await ChatController.BlockPlayer(_userCurrentChat.id);
                        toogleSetting(); // Close panel setting
                        Common.gameConfig.Chat.ReloadData();
                        isBlocked = true;
                        changeStateBlockedUI();
                        Close();
                    }, shouldCloseAfterOk: true
                );
        }

        public void UnBlockFriend()//set event button UNBLOCK in UI
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            if (string.IsNullOrEmpty(_currentRoomId))
            {
                throw new Exception("No room id found");
            }
            
            ModalController.Instance.ShowConfirm(
                LanguageKeys.UnBlockConfirm.Text(),
                LanguageKeys.UnBlockConfirmTitle.Text(),
                onOk: async () =>
                {
                    await ChatController.UnblockPlayer(_userCurrentChat.id);
                        
                    toogleSetting();//close panel setting
                    isBlocked = false;
                    changeStateBlockedUI();
                    await Common.gameConfig.Chat.ReloadData();
                    Close();
                }, shouldCloseAfterOk: true
            );
            
        
        }

        public void Report()
        {
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            PanelSelection.UserReported = _userCurrentChat;
            PanelSelection.gameObject.SetActive(true);
        }
        public async Task<bool> CheckFriendStatus(string friendId,int state)
        {
            var resultBlocked = await ServerController.Instance.Client.ListFriendsAsync(Common.gameConfig.Session,state:state,limit:99);
            foreach (var f in resultBlocked.Friends)
            {
                if (f.User.Id == friendId)
                {
                    Debug.Log(friendId +" is status BLOCKED");
                    return true;
                }
            }
            return false;
        }
        
        private void changeStateBlockedUI()
        {
            //set UI button block & UnBlock
            _objBlock.SetActive(!isBlocked);
            _objUnBlock.SetActive(isBlocked);
            messageInput.gameObject.SetActive(!isBlocked);
            if (isBlocked)
            {
                //Instance text warning BLOCKED
                var textBlocked = Instantiate(blockedTemplate, listRTF);
                textBlocked.SetActive(true);
                messageInput.gameObject.SetActive(false);
            }
        }
        
        
        /// <summary>
        /// AddFriend With a Stranger person
        /// -1: null
        /// 0: The selected user has already been friend
        /// +1: Ok
        /// </summary>
        public async void AddFriend(UserInfoData user) {
            var rs = await Common.gameConfig.Chat.AddFriend(user);
           
            switch (rs)
            {
                case -1:
                    btnAddFriend.interactable = false;
                    break;
                case 0:
                    btnAddFriend.interactable = false;
                    break;
                default: // case send request success
                    btnAddFriend.interactable = false;
                    break;
            }
        }
    /// <summary>
    /// Scroll chat up when active keyboard
    /// </summary>
    /// <param name="targetY"></param>
    /// <param name="duration"></param>
        private void MoveScrollRectY(float targetY, float duration=0.4f)
        {
            Vector3 targetPosition = new Vector2(scrollRect.transform.localPosition.x, targetY);
            scrollRect.transform.DOLocalMove(targetPosition, duration);
        }

        public void ResetStateButtonAddfriend()
        {
            
            if (_userCurrentChat != null && !_userCurrentChat.isFriend && !_userCurrentChat.isBlocked)
            {
                btnAddFriend.onClick.AddListener(() =>
                {
                    AddFriend(_userCurrentChat);
                    btnAddFriend.interactable = false;
                });
                btnAddFriend.gameObject.SetActive(true);
            }
        }
    }
       
}