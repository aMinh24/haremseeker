using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Constants;
using DG.Tweening;
using dnntung.Tutorial;
using Game;
using Game.Rougelike;
using GameChat;
using HaremSeeker.Offline;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
public class MainScreenControllers : MonoBehaviour
{
    [Header("Modals addressable")]
    public AssetReference GeneralSettingModalReference; // Sử dụng AssetReference
    public AssetReference FriendListPopupReference;
    public AssetReference InventoryModalReference;
    public AssetReference BrokkModalReference;
    public AssetReference BattlePassModalReference;
    public AssetReference QuestModalReference;
    public AssetReference LeaderBoardModalReference;
    public AssetReference ProfileModalReference;
    public AssetReference LibraryModalReference;
    public AssetReference ArtworkConstructionModal;
    public AssetReference BettingHouseModal;
    public AssetReference MarketPLayModal;
    // Biến lưu trữ prefab đã tải
    private GameObject generalSettingModal;
    private GameObject friendListPopup;
    private GameObject inventoryModal;
    private GameObject brokkModal;
    private GameObject battlePassModal;
    private GameObject questModal;
    private GameObject leaderBoardModal;
    private GameObject profileModal;
    private GameObject libraryModal;
    private GameObject artworkConstructionModal;
    private GameObject bettingHouseModal;
    private GameObject marketPlayModal;
    
    
    [Header("Modal GameMode")]
    public GameObject WaveDefendModal;
    public GameObject TowerModeModal;
    public GameObject RoguelikeModeModal;
    public GameObject ArenaModeModal;
  //----Another
    public GameObject GameModeModal;
    public GameObject CardDeskModal;
    
    [Header("Buttons")]
    public QuestButtonNotify questBtn;
    public BattlePassButtonNotify battlePassBtn;
    public PredictionButtonNotify predictionBtn;
    public ToolbarButton chatBtn;
    public GameObject objBattlePass;
    public GameObject objModeGame;
    
    private GameObject _openingPopup = null;

    public GameObject UserAvatar;
    public GameObject ResourcePanel;

    [Header("GameFeature")] 
    public List<GameFeature> GameFeatures = new List<GameFeature>();
    
    [Header("NeedNotifyFeature")] 
    public List<GameFeature> GameFeaturesNeedNotify = new List<GameFeature>();
    
    [Header("Canvas")] 
    public Canvas HUDCanvas;
    public Canvas MobileCanvas;
    public Canvas BaseBuildingCanvas;

    [Header("Background")]
    public GameObject bg169;
    public GameObject bg43;
    
    [Header("Building")]
    public GameObject buildingContainer;

    public SkeletonAnimation SkeleBuildingLeaderBoard;
    [Header("ScrollView")]
    public GameObject ScrollViewContent;
    
    [Header("NPC")]
    public GameObject NPCContainer;
    public GameObject NPCWayContainer;

    [Header("HUD Buttons")] 
    public ButtonBehavior ProfileBtn;
    public ButtonBehavior BattlepassBtn;

    public ButtonBehavior GameModeBtn;
    
    public ButtonBehavior SettingBtn;
    public ButtonBehavior QuestBtn;
    public ButtonBehavior ChartBtn;
    // public Button NewsBtn;
    public ButtonBehavior PredictionBtn;
    public ButtonBehavior FriendBtn;
    
    public ButtonBehavior UnitBtn;
    public ButtonBehavior DeskBtn;
    public ButtonBehavior GearBtn;
    public ButtonBehavior BuildingBtn;
    public ButtonBehavior BagBtn;
    public ButtonBehavior LibraryBtn;
    public ButtonBehavior MarketBtn;
    /*

     */
    
    #region Debug Button
    
    [Button()]
    private void OpenEggs()
    {
        ModalController.Instance?.HidePool();
        ModalController.Instance?.ShowRewards(new Dictionary<RewardType, List<string>>()
        {
            { RewardType.Unit , new List<string>() {"U-72", "U-72"}},
        }, onComplete: () =>
        {
            ModalController.Instance?.ShowPool();
        });
    }

    [Button()]
    private void OpenRunes()
    {
        ModalController.Instance?.ShowRewards(new Dictionary<RewardType, List<string>>()
        {
            { RewardType.Rune , Common.genCardList("DEMO", 5).Select(card => card.id).ToList()},
        });
    }
    
    private sealed class CachedModalEntry
    {
        public AsyncOperationHandle<GameObject> Handle;
        public GameObject Prefab;
        public readonly List<(MainScreenControllers Owner, Action<GameObject> Callback)> PendingCallbacks =
            new List<(MainScreenControllers, Action<GameObject>)>();
    }

    private static readonly Dictionary<string, CachedModalEntry> _modalCache =
        new Dictionary<string, CachedModalEntry>();
    private static bool _quitHookRegistered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetModalCacheState()
    {
        Application.quitting -= PurgeCachedModals;
        _quitHookRegistered = false;
        _modalCache.Clear();
    }

    private static void EnsureQuitHook()
    {
        if (_quitHookRegistered) return;
        _quitHookRegistered = true;
        Application.quitting += PurgeCachedModals;
    }

    #region ACTION BUTTON IN HUD
    [Button()]
    public void GoAccountSetting()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GoAccountSetting", "ProfileScene disabled offline");
    }
    
    [Button()]
    public void OpenInventoryModel()
    {
        if (inventoryModal != null)
        {
            ModalController.Instance?.OpenModal(inventoryModal);
            return;
        }
        LoadModal(InventoryModalReference, (modal) =>
        {
            inventoryModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    [Button]
    public void OpenBrokkForgeModal()
    {
        if (brokkModal != null)
        {
            ModalController.Instance?.OpenModal(brokkModal);
            return;
        }
        LoadModal(BrokkModalReference, (modal) =>
        {
            brokkModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    [Button]
    public void OpenBattlePassModal()
    {
        if (battlePassModal != null)
        {
            ModalController.Instance?.OpenModal(battlePassModal);
            return;
        }
        LoadModal(BattlePassModalReference, (modal) =>
        {
            battlePassModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    public void OpenFriendListModal() {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.OpenFriendListModal", "Friends/Chat disabled offline");
    }
    public void OpenGameSettingsModal()
    {
        if (generalSettingModal != null)
        {
            ModalController.Instance?.OpenModal(generalSettingModal);
            return;
        }
        LoadModal(GeneralSettingModalReference, (modal) =>
        {
            generalSettingModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    public void OpenGameLeaderBoardModal() {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.OpenGameLeaderBoardModal", "Leaderboard disabled offline");
    }
    public void OpenGameProfileModal()
    {
        if (profileModal != null)
        {
            ModalController.Instance?.OpenModal(profileModal);
            return;
        }
        LoadModal(ProfileModalReference, (modal) =>
        {
            profileModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }

    public void OpenLibraryModal()
    {
        if (libraryModal != null)
        {
            ModalController.Instance?.OpenModal(libraryModal);
            return;
        }
        LoadModal(LibraryModalReference, (modal) =>
        {
            libraryModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    public void OpenMarketPlayModal()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.OpenMarketPlayModal", "Marketplace/Shop disabled offline");
    }
    #endregion
    
    [Button()]
    public void GoToTowerModeMB()
    {
        Common.LoadScene(GameScenes.TowerModeMB, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Units"
            }
        });
    }
    
    // [Button()]
    // public void GoToWaveDefendMode()
    // {
    //     // ModalController.Instance.OpenModal(WaveDefendModal);
    //     Common.LoadScene(GameScenes.Mobile_WaveDefenseInitScene);
    // }
    //
    // public void GoToRougelikeMode()
    // {
    //     // ModalController.Instance?.ShowAlert("UnAvailable", "Coming soon");
    //     // return;
    //     Common.LoadScene(
    //         RougelikeController.HasPreviousSession
    //             ? GameScenes.Mobile_RoguelikeMapScene
    //             : GameScenes.Mobile_RoguelikeInitScene);
    // }
    //
    // [Button()]
    // public void GoToCampaignMode()
    // {
    //     SoundManager.Instance.PlaySfx(SfxClips.CampaignMode);
    //     Common.LoadScene(GameScenes.Mobile_CampaignMapScene);
    // }
    //
    // [Button()]
    // public void GoToArenaMode()
    // {
    //     Common.LoadScene(GameScenes.Mobile_ArenaModeScene);
    // }
    //
    // [Button()]
    // public void GoToTowerMode() {
    //     Common.LoadScene(GameScenes.Mobile_TowerModeInitScene);
    // }
    
    [Button()]
    public void GoToCardDeskRuneTab()
    {
        Common.LoadScene(GameScenes.CardDesk, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Runes"
            }
        } );
    }

    [Button()]
    public void GoToBattlePass()
    {
        OpenBattlePassModal();
    }
    [Button()]
    public void GoToBettingHouse()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GoToBettingHouse", "BettingHouse disabled offline");
    }

    [Button()]
    public void GoToQuest()
    {
        OpenQuestModal();
    }
    
    #endregion
    
    private void HideOnlineHudObjects()
    {
        if (PredictionBtn != null) PredictionBtn.gameObject.SetActive(false);
        if (predictionBtn != null) predictionBtn.gameObject.SetActive(false);
        if (FriendBtn != null) FriendBtn.gameObject.SetActive(false);
        if (chatBtn != null) chatBtn.gameObject.SetActive(false);
        if (MarketBtn != null) MarketBtn.gameObject.SetActive(false);
        if (ChartBtn != null) ChartBtn.gameObject.SetActive(false);
        if (SkeleBuildingLeaderBoard != null) SkeleBuildingLeaderBoard.gameObject.SetActive(false);
    }

    private void Awake()
    {
        HideOnlineHudObjects();
        DeviceScale();
        AssignHUDButtonEvent();
        SceneLoader.OnSceneLoaded += HandleOnSceneLoaded;
        
        GameStorage.AddRefreshEvent(RefreshDataEvent);
    }

    private bool _tutorialSignalReceived = false;
    
    private void OnEnable()
    {
        Common.gameConfig.Tutorial.OnNewSignal += HandleOnNewSignal;
    }

    private void OnDisable()
    {
        Common.gameConfig.Tutorial.OnNewSignal -= HandleOnNewSignal;
    }

    private Task GetBettingMatch()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GetBettingMatch", "BettingHouse disabled offline");
        return Task.CompletedTask;
    }

    private async void Start()
    {
        HideOnlineHudObjects();
        if (QuitController.Instance != null)
        {
            QuitController.Instance.OverridingSceneController = gameObject;
        }
        if (MouseMgr.Instance != null)
        {
            MouseMgr.Instance.setVisible(true);
        }
        UnityThread.initUnityThread();
        if (GQLController.Instance != null && !GQLController.Instance.IsUserDataLoaded)
        {
            var isLoggedIn = await GQLController.Instance.InitAuth();
            if (!isLoggedIn)
            {
                Logger.Warning("MainScreenControllers", "Offline InitAuth returned false; staying on BaseScene.");
            }
        }
        
        GameStorage.AddQuestNotifyEvent(SetQuestButtonBehavior);

        if (Common.gameConfig?.HeroLevel != null)
        {
            Common.gameConfig.HeroLevel.OnLevelChangeNotificationReceived += HandleHeroLevelChange;
        }

        ValidateGameFeature();
        if (!_tutorialSignalReceived && Common.gameConfig?.Tutorial?.Data?.Progress != null)
            CheckGameFeatureNotifyStatus();

        if (PendingInviteChat.Instance != null)
        {
            PendingInviteChat.Instance.MainController = this;
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.FadeInBgVolume(0.5f);
        }
    }
   
    private void HandleOnSceneLoaded()
    {
        if (Common.LoadSceneData?.initSceneData?.action == SceneActions.OpenArenaModal)
        {
            OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.OpenArenaModal", "Arena PvP disabled offline");
        }
    }
    
    private void OnDestroy()
    {
        SceneLoader.OnSceneLoaded -= HandleOnSceneLoaded;
        if (Common.gameConfig?.Chat != null)
        {
            Common.gameConfig.Chat.OnNewMessageReceived -= PingNewMessage;
            Common.gameConfig.Chat.OnIncomingRequestReceived -= PingNewRequest;
        }

        if (QuitController.Instance != null && QuitController.Instance.OverridingSceneController == gameObject) {
            QuitController.Instance.OverridingSceneController = null;
        }
        GameStorage.RemoveQuestNotifyEvent(SetQuestButtonBehavior);
        
        if (Common.gameConfig?.HeroLevel != null)
        {
            Common.gameConfig.HeroLevel.OnLevelChangeNotificationReceived -= HandleHeroLevelChange;
        }
        
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
        
        // Intentionally keep cached Addressables modal handles across BaseScene switches;
        // call PurgeCachedModals() explicitly or let Application.quitting release them.
    }
    

    private void DeviceScale()
    {
        SetBackground(Common.IsTablet);
        SetScrollViewContent(Common.IsTablet);
        
        var matchWidthOrHeight = 1f;
        var buildingScale = new Vector3(1f, 1f, 1f);
        
        var userAvatarScale = new Vector3(1f, 1f, 1f);
        var resourcePanelScale = new Vector3(1f, 1f, 1f);
        
        // NPC
        var npcContainerScale = new Vector3(1f, 1f, 1f);

        if (
            Common.IsTablet
        )
        {
            matchWidthOrHeight = 0f;
            buildingScale = new Vector3(0.85f, 0.85f, 0.85f);
            npcContainerScale = new Vector3(109.65f, 109.65f, 109.65f);;
            
            userAvatarScale = new Vector3(1.25f, 1.25f, 1.25f);;
            resourcePanelScale = new Vector3(1.05f, 1.05f, 1.05f);;
            if (objBattlePass != null) objBattlePass.transform.localScale = new Vector3(1.4f,1.4f,1.4f);
            if (objModeGame != null) objModeGame.transform.localScale = new Vector3(1.4f,1.4f,1.4f);
        }
        else
        {
            matchWidthOrHeight = 1f;
            buildingScale = new Vector3(1f, 1f, 1f);
            npcContainerScale = new Vector3(129f, 129f, 129f);;
            
            userAvatarScale = new Vector3(1f, 1f, 1f);;
            resourcePanelScale = new Vector3(1f, 1f, 1f);;
            if (objBattlePass != null) objBattlePass.transform.localScale = new Vector3(1,1,1);
            if (objModeGame != null) objModeGame.transform.localScale = new Vector3(1,1,1);
            
        }

        if (HUDCanvas != null && HUDCanvas.TryGetComponent<CanvasScaler>(out var hudScaler)) hudScaler.matchWidthOrHeight = matchWidthOrHeight;
        if (MobileCanvas != null && MobileCanvas.TryGetComponent<CanvasScaler>(out var mobileScaler)) mobileScaler.matchWidthOrHeight = matchWidthOrHeight;

        if (UserAvatar != null) UserAvatar.transform.localScale = userAvatarScale;
        if (ResourcePanel != null) ResourcePanel.transform.localScale = resourcePanelScale;

        if (buildingContainer != null && buildingContainer.TryGetComponent<RectTransform>(out var buildingRt)) buildingRt.localScale = buildingScale;

        if (NPCContainer != null) NPCContainer.transform.localScale = npcContainerScale;
        if (NPCWayContainer != null) NPCWayContainer.transform.localScale = npcContainerScale;
    }

    private void SetBackground(bool isTablet)
    {
        if (bg169 != null) bg169.SetActive(!isTablet);
        if (bg43 != null) bg43.SetActive(isTablet);
    }

    private void SetScrollViewContent(bool isTablet)
    {
        if (ScrollViewContent == null) return;
        var sizeDelta = Vector3.zero;
        
        if (isTablet && bg43 != null)
        {
            sizeDelta = bg43.GetComponent<RectTransform>().sizeDelta;
        }
        else if (BaseBuildingCanvas != null)
        {
            sizeDelta = BaseBuildingCanvas.GetComponent<RectTransform>().sizeDelta;
        }
        
        ScrollViewContent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        
    }
    
    private Task PingIfAvailable()
    {
        if (chatBtn != null)
        {
            chatBtn.needNotify = ChatController.HasAnyUnseenMessages ||
                                 ChatController.HasIncomingFriendRequests;
        }
        return Task.CompletedTask;
    }

    private void SetQuestButtonBehavior(bool needNotifyQuest,bool needNotifyBattlePass)
    {   
        if (questBtn != null) questBtn.needNotify = needNotifyQuest;
        if (battlePassBtn != null) battlePassBtn.needNotify = needNotifyBattlePass;
    }
    
    // Gameplay Mode
    // private void ValidateGameMode()
    // {
    //     var gameModeProgressList = Common.gameConfig.GameStorage.UserProgress.userProgress["gameModeProgress"]?.ToList();
    //     var gameModeUnlockedIndex = Common.gameConfig.GameStorage.gameModeUnlockedIndex;
    //
    //     // var unlockedGameModeList = gameModeProgressList.FindAll((gameplayMode) => gameplayMode.order <= gameModeUnlockedIndex);
    //     if (gameModeProgressList == null) return;
    //     
    //     foreach (var userProgressCondition in gameModeProgressList)
    //     {
    //         var isUnlocked = userProgressCondition.order <= gameModeUnlockedIndex;
    //         switch (userProgressCondition.gameMode.name)
    //         {
    //             case "arena":
    //                 UnlockGameMode(arenaBtn, isUnlocked);
    //                 break;
    //             case "tower":
    //                 UnlockGameMode(towerBtn, isUnlocked);
    //                 break;
    //             case "waveDefense":
    //                 UnlockGameMode(waveDefenseBtn, isUnlocked);
    //                 break;
    //             case "rougeLike":
    //                 UnlockGameMode(rougelikeBtn, isUnlocked);
    //                 break;
    //         }
    //     }
    // }
    // private void UnlockGameMode(GameObject GameModeButtonObject, bool isUnlocked)
    // {
    //     var GameModeButton = GameModeButtonObject.GetComponent<GameModeButton>();
    //     if (isUnlocked)
    //     {
    //         GameModeButton.SetState(GameModeButton.GameModeButtonState.Default);
    //     }
    //     else
    //     {
    //         GameModeButton.SetState(GameModeButton.GameModeButtonState.Locked);
    //     }
    // }
    // End Gameplay Mode
    
    private void AssignHUDButtonEvent()
    {
        if (ProfileBtn != null) ProfileBtn.onClickEvent.AddListener(() => { OpenGameProfileModal(); });
        if (BattlepassBtn != null) BattlepassBtn.onClickEvent.AddListener(() => { OpenBattlePassModal(); });
        if (GameModeBtn != null) GameModeBtn.onClickEvent.AddListener(() => { OpenGameModeModal(); });
        if (SettingBtn != null) SettingBtn.onClickEvent.AddListener(() => { OpenGameSettingsModal(); });
        if (QuestBtn != null) QuestBtn.onClickEvent.AddListener(() => { OpenQuestModal(); });
        if (ChartBtn != null) ChartBtn.onClickEvent.AddListener(() => { OpenGameLeaderBoardModal(); });
        if (PredictionBtn != null) PredictionBtn.onClickEvent.AddListener(() => { GoToPrediction(); });
        if (FriendBtn != null) FriendBtn.onClickEvent.AddListener(() => { OpenFriendListModal(); });
        if (UnitBtn != null) UnitBtn.onClickEvent.AddListener(() => { GoToCardDesk(CardDeckTabType.Units); });
        if (DeskBtn != null) DeskBtn.onClickEvent.AddListener(() => { GoToCardDesk(CardDeckTabType.Runes); });
        if (GearBtn != null) GearBtn.onClickEvent.AddListener(() => { OpenBrokkForgeModal(); });
        if (BuildingBtn != null) BuildingBtn.onClickEvent.AddListener(() => { GoToArtworkConstruction(); });
        if (BagBtn != null) BagBtn.onClickEvent.AddListener(() => { OpenInventoryModel(); });
        if (LibraryBtn != null) LibraryBtn.onClickEvent.AddListener(() => { OpenLibraryModal(); });
        if (MarketBtn != null) MarketBtn.onClickEvent.AddListener(() => { OpenMarketPlayModal(); });
    }
    
    public void OpenQuestModal()
    {
        if (questModal != null)
        {
            ModalController.Instance?.OpenModal(questModal);
            return;
        }
        LoadModal(QuestModalReference, (modal) =>
        {
            questModal = modal;
            if (modal != null) ModalController.Instance?.OpenModal(modal);
        });
    }
    

    // public void OpenMarketplace()
    // {
    //     // ModalController.Instance.OpenModal(marketplacePrefab);
    //     SoundManager.Instance.PlaySfx(SfxClips.Click);
    //     GoToUnavailableFeature();
    // }

    public void GoToArtworkConstruction()
    {
        var rpcResource =
            Common.gameConfig.GameStorage.BuildingsOnMap.Values.FirstOrDefault(building =>
                building.ResourceId == "BD-11");
        
        if (rpcResource == null) return;

        Action<GameObject> openModal = (modalPrefab) =>
        {
            if (modalPrefab == null) return;
            ModalController.Instance?.OpenModal(
                modalPrefab,
                backdropType: ModalBackdropType.Blur,
                onBeforeModalSpawn: modal =>
                {
                    if (modal.TryGetComponent<ArtworkConstructionController>(out var modalController))
                    {
                        modalController.BuildingInstanceId = rpcResource.Id;
                    }
                },
                isOverlap: false,
                isActionPopup: false,
                showPopupAnimation: true,
                canDismissByClickingBackdrop: true
            );
        };

        if (artworkConstructionModal != null)
        {
            openModal(artworkConstructionModal);
            return;
        }

        LoadModal(ArtworkConstructionModal, (modal) =>
        {
            artworkConstructionModal = modal;
            openModal(modal);
        });
    }

    public void GoToPrediction()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GoToPrediction", "BettingHouse disabled offline");
    }

    public void GoToLuckylootChamber()
	{
		// Common.LoadScene(GameScenes.CasinoScene);
	}
    
    public void GoToCardDesk(CardDeckTabType tabType)
	{
		// Common.LoadScene(GameScenes.CardDesk, new RSLoadSceneData()
		// {
		// 	initSceneData = new RSInitSceneData()
		// 	{
		// 		btnName = tabType.ToString()
		// 	}
		// } );
        
        ModalController.Instance.OpenModal(
            CardDeskModal,
            onModalSpawned: modal =>
            {
                modal.TryGetComponent<CardDesk>(out var cardDesk);
                cardDesk.initTab = tabType.ToString();
            }
        );
	}

    public void GoToUnavailableFeature()
    {
        ModalController.Instance.ShowAlert(LanguageKeys.CommonComingSoon.Text(),
            LanguageKeys.CommonFeatureNotAvailableMsg.Text());
    }

    public void GoToGeneralLeaderboard()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GoToGeneralLeaderboard", "Leaderboard disabled offline");
    }
    
    public void GoToWaveDefendMode(int tabIndex = -1)
    {
         ModalController.Instance.OpenModal(
             WaveDefendModal,
             showPopupAnimation:false,
             onBeforeModalSpawn: modal =>
             {
                 modal.TryGetComponent<TabViewModal>(out var tabController);
                 
                 if (tabIndex > -1)
                 {
                     modal.TryGetComponent<TabViewModal>(out var tabViewModal);

                     if (tabIndex <= tabViewModal.headerController.tabs.Count)
                     {
                         tabController.SelectTabByIndex(tabIndex);
                     }
                 }
             }
        );
        // Common.LoadScene(GameScenes.Mobile_WaveDefenseInitScene);
    }
    
    public void GoToRougelikeMode()
    {
        /*ModalController.Instance?.ShowAlert("UnAvailable", "Coming soon");
        return;*/
        if (RougelikeController.HasPreviousSession) Common.LoadScene(GameScenes.Mobile_RoguelikeMapScene);
        else  ModalController.Instance.OpenModal(RoguelikeModeModal);
        /*Common.LoadScene(
            RougelikeController.HasPreviousSession
                ? GameScenes.Mobile_RoguelikeMapScene
                : GameScenes.Mobile_RoguelikeInitScene);*/
    }
    
    public void GoToCampaignMode()
    {
         SoundManager.Instance.PlaySfx(SfxClips.CampaignMode);
         Common.LoadScene(GameScenes.Mobile_CampaignMapScene,showLoading:false);
    }
    
    public void GoToArenaMode()
    {
        OfflineNetworkGuard.Default.RecordBlocked("MainScreenControllers.GoToArenaMode", "Arena PvP disabled offline");
    }
    
    public void GoToTowerMode() {
       //  Common.LoadScene(GameScenes.Mobile_TowerModeInitScene);
       ModalController.Instance.OpenModal(TowerModeModal,showPopupAnimation:false);
    }
    
    public void OpenGameModeModal()
    {
        ModalController.Instance.OpenModal(
            GameModeModal,
            showPopupAnimation: false,
            backdropType:ModalBackdropType.None,
            onModalSpawned: modal =>
            {
                modal.TryGetComponent(out  GameModeModalController controller);
                if (!controller) return;

                if (controller.ArenaBtn != null)
                {
                    controller.ArenaBtn.interactable = false;
                    controller.ArenaBtn.gameObject.SetActive(false);
                }
                controller.OnCampaignBtnClick = GoToCampaignMode;
                controller.OnArenaBtnClick = GoToArenaMode;
                controller.OnTowerBtnClick = GoToTowerMode;
                controller.OnWaveDefenseBtnClick = GoToWaveDefendMode;
                controller.OnExpeditionBtnClick = GoToRougelikeMode;
            }
        );
    }
    
    private void PingNewMessage(string roomId, ChatMessageData message, bool isLoadedFromList= false) {
        if (chatBtn != null) chatBtn.needNotify = true;
    }

    private void PingNewRequest(UserInfoData user) {
        if (chatBtn != null) chatBtn.needNotify = true;
    }
    
    public void CheckHeroLevel()
    {
        // only perform in base scene
        if (Common.SceneLoader.IsInOtherScene(GameScenes.BaseScene))
        {
            return;
        }
        
        if (
            Common.gameConfig.GameStorage.heroLevel != Common.gameConfig.Owner.wallet.level &&
            Common.gameConfig.Owner.wallet.level > 1
            )
        {
            HandleHeroLevelChange();
        }
    }
    
    private void HandleHeroLevelChange()
    {
        ModalController.Instance.OpenLevelUpModal(
            Common.gameConfig.Owner.wallet.level
        );
             
        Common.gameConfig.GameStorage.heroLevel = Common.gameConfig.Owner.wallet.level;
        
        Task.WhenAll(
             GameStorage.Save(),
             GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.MainHall,ResourceCategories.BuildingOnMap })
        );
    }
    
    public void ValidateGameFeature()
    {
        try
        {
            foreach (var gameFeature in GameFeatures)
            {
                if (gameFeature == null || !gameFeature.gameObject.activeInHierarchy) continue;
                var isUnlocked = Common.gameConfig.GameStorage.Features.Values.Any(featureResource =>
                    featureResource.ResourceId == gameFeature.Id);
                // print("liste " + JsonConvert.SerializeObject(Common.gameConfig.GameFeatureUnlockList));
                if (Common.gameConfig.GameFeatureUnlockList.Contains(gameFeature.Id))
                {
                    Common.gameConfig.UnlockGameFeature(gameFeature);
                }
                else
                {
                    gameFeature.SetLocker(isUnlocked);
                }
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public async Task CheckGameRewardStatus()
    {
        if (GameModeBtn == null) return;
        GameModeBtn.TryGetComponent<RewardNotifierController>(out var notifier);
        if (notifier == null) return;
        
        await notifier.ToggleButton(RewardNotifierController.GameModeRewardType.all);
        
        notifier.onClick = OpenGameModeModal;
    }
    
    private void HandleOnNewSignal(TutorialSignalData signalData)
    {
        if (Logger.EnableVerboseLogs)
        {
            print("niu signal loaded " + JsonConvert.SerializeObject(signalData));
        }
        
        // Reset
        ValidateGameFeatureNotify(new List<string>(){""});

        if (
            signalData.Signal.Equals(TutorialSignal.TutorialStarted)
        ) return;

        if (signalData?.Data == null) return;

        var mission = Common.BaseTutorialMissionContentData.Mission
        .FirstOrDefault(m => m.Id == signalData.Data.MissionId);
        
        var currentTaskIndex = signalData.Data.TaskIndex;
        if (signalData.Signal.Equals(TutorialSignal.TaskCompleted))
        {
            currentTaskIndex++;
        }
        
        var task = mission?.CurrentLang.Tasks.ElementAtOrDefault(currentTaskIndex);

        // Reset if current task null
        if (task == null)
        {
            ValidateGameFeatureNotify(new List<string>(){""});
            return;
        }

        switch (signalData.Signal)
        {
            case TutorialSignal.AchievementCompleted:
                ValidateGameFeatureNotify(new List<string>(){""});
                
                break;
            case TutorialSignal.AchievementClaimable:
                ValidateGameFeatureNotify(new List<string>(){""});
                
                break;
            case TutorialSignal.MissionUpdated:
                ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);

                break;
            case TutorialSignal.TaskCompleted:
                ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);

                break;
        }

        _tutorialSignalReceived = true;
    }

    private void CheckGameFeatureNotifyStatus()
    {
        if (Logger.EnableVerboseLogs)
        {
            Logger.Info("current mission ", JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data.Progress));
        }

        var progress = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(progress =>
            progress.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);

        if (progress == null) return;
        
        var mission = Common.BaseTutorialMissionContentData.Mission
            .FirstOrDefault(m => m.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
        
        var currentTaskIndex = progress.GetUnFinishedTaskIndex();
        var task = mission?.CurrentLang.Tasks.ElementAtOrDefault(currentTaskIndex);

        // Reset if current task null
        if (
            task == null
        )
        {
            ValidateGameFeatureNotify(new List<string>(){""});
            return;
        }
        
        ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);
    }
    
    public void ValidateGameFeatureNotify(List<string> needNotifyGameObjects)
    {
        GameFeaturesNeedNotify.ForEach(gameFeature =>
        {
            if (gameFeature == null || !gameFeature.gameObject.activeInHierarchy) return;
            if (Logger.EnableVerboseLogs)
            {
                print("needNotifyGameObjects " + JsonConvert.SerializeObject(needNotifyGameObjects));
                print("gameFeature.gameObject.name " + gameFeature.gameObject.name);
            }
               
            gameFeature.SetNotifier(needNotifyGameObjects.Contains(gameFeature.gameObject.name));
        });
    }

    public void ValidateGameRewardNotify()
    {
        
    }
    
    private void RefreshDataEvent(List<ResourceCategories> categories)
    { 
        if (categories.Contains(ResourceCategories.Feature))
        {
            if (Logger.EnableVerboseLogs) print("RefreshDataEvent >>>");
            ValidateGameFeature();
        }

        if (categories.Contains(ResourceCategories.Quest))
        {
            CheckGameRewardStatus();
        }
    }
    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
    {
        yield return new WaitForSeconds(0.01f);
        if (SkeleBuildingLeaderBoard == null || asset == null) yield break;
       
        SkeleBuildingLeaderBoard.skeletonDataAsset = asset;
        SkeleBuildingLeaderBoard.Initialize(true);
        SkeleBuildingLeaderBoard.AnimationState.TimeScale = 1f;
        SkeleBuildingLeaderBoard.AnimationState.SetAnimation(0, "animation", true);
        yield return new WaitForEndOfFrame();
    }

    #region DEBUG FUNCTION
    [Button]
    public async void Add50XP()
    {
        AddCustomXp(UpdateXPKeys.Demo50XP);
    }
    private async void AddCustomXp(string action)
    {
    //    if (!ServerController.IsDevServer) return;
        await ServerController.Instance.Rpc.UpdateXp(Common.gameConfig.Session, action, new Dictionary<string, object>());
        await GQLController.Instance.GetOwner();
        
        await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);
    }

    #endregion
    
    #region Init load prefab from addressable

    private void LoadModals()
    {
        LoadModal(GeneralSettingModalReference, (modal) => generalSettingModal = modal);
        LoadModal(InventoryModalReference, (modal) => inventoryModal = modal);
        LoadModal(BrokkModalReference, (modal) => brokkModal = modal);
        LoadModal(BattlePassModalReference, (modal) => battlePassModal = modal);
        LoadModal(QuestModalReference, (modal) => questModal = modal);
        LoadModal(ProfileModalReference, (modal) => profileModal = modal);
        LoadModal(LibraryModalReference, (modal) => libraryModal = modal);
        LoadModal(ArtworkConstructionModal, (modal) => artworkConstructionModal = modal);
    }

    // Hàm tải từng modal và cache xuyên suốt các lần chuyển scene
    private void LoadModal(AssetReference modalReference, System.Action<GameObject> onLoaded)
    {
        if (modalReference == null || !modalReference.RuntimeKeyIsValid()) return;
        EnsureQuitHook();

        if (modalReference.IsValid() && modalReference.OperationHandle.IsValid())
        {
            var existingHandle = modalReference.OperationHandle;
            if (existingHandle.IsDone && existingHandle.Status == AsyncOperationStatus.Succeeded &&
                existingHandle.Result is GameObject existingPrefab)
            {
                onLoaded?.Invoke(existingPrefab);
                return;
            }
        }

        var key = modalReference.RuntimeKey.ToString();
        if (_modalCache.TryGetValue(key, out var entry))
        {
            if (entry.Handle.IsValid())
            {
                if (entry.Handle.IsDone)
                {
                    if (entry.Handle.Status == AsyncOperationStatus.Succeeded && entry.Prefab != null)
                    {
                        onLoaded?.Invoke(entry.Prefab);
                        return;
                    }

                    Addressables.Release(entry.Handle);
                    _modalCache.Remove(key);
                }
                else
                {
                    if (onLoaded != null) entry.PendingCallbacks.Add((this, onLoaded));
                    return;
                }
            }
            else
            {
                _modalCache.Remove(key);
            }
        }

        var newEntry = new CachedModalEntry();
        if (onLoaded != null) newEntry.PendingCallbacks.Add((this, onLoaded));
        _modalCache[key] = newEntry;

        var handle = Addressables.LoadAssetAsync<GameObject>(modalReference.RuntimeKey);
        newEntry.Handle = handle;
        handle.Completed += (completedHandle) => OnModalLoadCompleted(key, newEntry, completedHandle);
    }

    private static void OnModalLoadCompleted(
        string key,
        CachedModalEntry entry,
        AsyncOperationHandle<GameObject> handle)
    {
        if (!_modalCache.TryGetValue(key, out var current) || !ReferenceEquals(current, entry))
        {
            if (handle.IsValid()) Addressables.Release(handle);
            return;
        }

        if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
        {
            entry.Prefab = handle.Result;
            var callbacks = entry.PendingCallbacks.Count > 0
                ? new List<(MainScreenControllers Owner, Action<GameObject> Callback)>(entry.PendingCallbacks)
                : null;
            entry.PendingCallbacks.Clear();

            if (callbacks != null)
            {
                for (var i = 0; i < callbacks.Count; i++)
                {
                    var item = callbacks[i];
                    if (item.Owner != null && item.Callback != null)
                    {
                        item.Callback(entry.Prefab);
                    }
                }
            }
            if (Logger.EnableVerboseLogs) Debug.Log($"{key} loaded successfully.");
        }
        else
        {
            entry.PendingCallbacks.Clear();
            if (handle.IsValid()) Addressables.Release(handle);
            _modalCache.Remove(key);
            Debug.LogWarning($"Failed to load {key}.");
        }
    }

    #endregion

    #region Release Modals
    // Hàm giải phóng tất cả modals đã cache (chỉ gọi khi thoát game hoặc purge chủ động)
    public static void PurgeCachedModals()
    {
        foreach (var entry in _modalCache.Values)
        {
            if (entry == null) continue;
            entry.PendingCallbacks.Clear();
            entry.Prefab = null;
            if (entry.Handle.IsValid())
            {
                Addressables.Release(entry.Handle);
            }
        }
        _modalCache.Clear();
    }

    private void ReleaseModals()
    {
        PurgeCachedModals();
    }

    // Hàm giải phóng từng modal
    private void ReleaseModal(AssetReference modalReference)
    {
        if (modalReference == null || !modalReference.RuntimeKeyIsValid()) return;
        var key = modalReference.RuntimeKey.ToString();
        if (_modalCache.TryGetValue(key, out var entry))
        {
            entry.PendingCallbacks.Clear();
            entry.Prefab = null;
            if (entry.Handle.IsValid())
            {
                Addressables.Release(entry.Handle);
            }
            _modalCache.Remove(key);
            if (Logger.EnableVerboseLogs) Debug.Log($"{key} released successfully.");
        }
        else if (modalReference.IsValid())
        {
            modalReference.ReleaseAsset();
            if (Logger.EnableVerboseLogs) Debug.Log($"{key} released successfully.");
        }
    }
    

    #endregion
}
