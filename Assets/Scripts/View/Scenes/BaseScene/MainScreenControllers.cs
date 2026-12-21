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
using Nakama;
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
    
    #region ACTION BUTTON IN HUD
    [Button()]
    public void GoAccountSetting()
    {
        Common.LoadScene(GameScenes.ProfileScene);
    }
    
    [Button()]
    public void OpenInventoryModel()
    {
        ModalController.Instance.OpenModal(inventoryModal);
    }
    [Button]
    public void OpenBrokkForgeModal()
    {
        ModalController.Instance.OpenModal(brokkModal);
    }
    [Button]
    public void OpenBattlePassModal()
    {
        ModalController.Instance.OpenModal(battlePassModal,showPopupAnimation:false,backdropType:ModalBackdropType.Blur);
    }
    public void OpenFriendListModal() {
        if (_openingPopup != null) {
            ModalController.Instance.CloseModal(_openingPopup);
            _openingPopup = null;
            return;
        }
        //SoundManager.Instance.PlaySfx(SfxClips.Click);
        chatBtn.needNotify = false;
        ModalController.Instance.OpenModal(
            friendListPopup,
            backdropType: ModalBackdropType.None,
            onBeforeModalSpawn: (modal) => {
                _openingPopup = modal;
            }, customX: 645,direction: ModalSlideDirection.FromLeft);
    }
    public void OpenGameSettingsModal() {
        
        ModalController.Instance.OpenModal(generalSettingModal);
    }
    public void OpenGameLeaderBoardModal() {
        ModalController.Instance.OpenModal(leaderBoardModal,showPopupAnimation:false);
    }
    public void OpenGameProfileModal() {
        ModalController.Instance.OpenModal(profileModal);
    }

    public void OpenLibraryModal()
    {
        ModalController.Instance.OpenModal(libraryModal);
    }
    public void OpenMarketPlayModal()
    {
        ModalController.Instance.OpenModal(marketPlayModal);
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
        Common.LoadScene(GameScenes.BattlePass, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Units"
            }
        } );
    }
    [Button()]
    public void GoToBettingHouse()
    {
        Common.LoadScene(GameScenes.BettingHouse, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Units"
            }
        } );
    }

    [Button()]
    public void GoToQuest()
    {
        Common.LoadScene(GameScenes.Quest, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Units"
            }
        });
    }
    
    #endregion
    
    private void Awake()
    {
        DeviceScale();
        AssignHUDButtonEvent();
        SceneLoader.OnSceneLoaded += HandleOnSceneLoaded;
        
        LoadModals();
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
       private async Task GetBettingMatch()
    {
        try
        {
            var rs = await ServerController.Instance.Rpc.GetBettingMatch(Common.gameConfig.Session);
            if (rs != null)
            {
                var BettingPlace = rs.Item2;
                var BettingMatch = rs.Item1;
                if(string.IsNullOrEmpty(BettingPlace?.Result))
                {
                  PendingInviteChat.Instance.CoutdownPrediction((int)(DateTime.Parse(BettingMatch.EndTime) - DateTime.Now).TotalSeconds);
                }
                else
                {
                 predictionBtn.needNotify = true;
                }
            }
   
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
        }
    }
    private async void Start()
    {
        QuitController.Instance.OverridingSceneController = gameObject;
        MouseMgr.Instance.setVisible(true);
        UnityThread.initUnityThread();
        var isLoggedIn = await GQLController.Instance.InitAuth();
        if (!isLoggedIn) {
            Common.LoadScene(GameScenes.Login);
            return;
        }
        
        Common.gameConfig.Chat.OnNewMessageReceived += (PingNewMessage);
        Common.gameConfig.Chat.OnIncomingRequestReceived += (PingNewRequest);
        
        PingIfAvailable();

        StartCoroutine(RecheckUI());
        

        GameStorage.AddQuestNotifyEvent(SetQuestButtonBehavior);

        Common.gameConfig.HeroLevel.OnLevelChangeNotificationReceived += HandleHeroLevelChange;

        Common.gameConfig.Achievement.OnNotificationReceived += async (data) =>
        {
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.Quest });
        };
        // Common.gameConfig.Achievement.OnNotificationReceived += HandleAchievementChange;

        ValidateGameFeature();
        if(!_tutorialSignalReceived)
            CheckGameFeatureNotifyStatus();

        PendingInviteChat.Instance.MainController = this;
        await GetBettingMatch();
        StartCoroutine(Common.loadSkeleton(
            "@Assets/Spines/Building/BangThongBaoSuKien/BangSuKien_SkeletonData.asset",
            (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset))));
        //Init Sound backGround
        SoundManager.Instance.FadeInBgVolume(0.5f);
        IAPManager.Instance.RestorePendingTransactions(); //check lại các hóa đơn đang pending
    }
   
    private void HandleOnSceneLoaded()
    {
        // Check if init scene action is open arena modal, open it
        if (Common.LoadSceneData.initSceneData?.action == SceneActions.OpenArenaModal)
        {
            ModalController.Instance.OpenModal(ArenaModeModal, shouldPreventDuplicate: true );
        }
    }
    
    private void OnDestroy()
    {
        SceneLoader.OnSceneLoaded -= HandleOnSceneLoaded;
        Common.gameConfig.Chat.OnNewMessageReceived -= PingNewMessage;
        Common.gameConfig.Chat.OnIncomingRequestReceived -= PingNewRequest;

        if (QuitController.Instance.OverridingSceneController == gameObject) {
            QuitController.Instance.OverridingSceneController = null;
        }
        GameStorage.RemoveQuestNotifyEvent(SetQuestButtonBehavior);
        
        Common.gameConfig.HeroLevel.OnLevelChangeNotificationReceived -= HandleHeroLevelChange;
        
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
        
        //release data
        ReleaseModals();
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
            objBattlePass.transform.localScale = new Vector3(1.4f,1.4f,1.4f);
            objModeGame.transform.localScale = new Vector3(1.4f,1.4f,1.4f);
        }
        else
        {
            matchWidthOrHeight = 1f;
            buildingScale = new Vector3(1f, 1f, 1f);
            npcContainerScale = new Vector3(129f, 129f, 129f);;
            
            userAvatarScale = new Vector3(1f, 1f, 1f);;
            resourcePanelScale = new Vector3(1f, 1f, 1f);;
            objBattlePass.transform.localScale = new Vector3(1,1,1);
            objModeGame.transform.localScale = new Vector3(1,1,1);
            
        }

        HUDCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = matchWidthOrHeight;
        MobileCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = matchWidthOrHeight;

        UserAvatar.transform.localScale = userAvatarScale;
        ResourcePanel.transform.localScale = resourcePanelScale;

        buildingContainer.GetComponent<RectTransform>().localScale = buildingScale;

        NPCContainer.transform.localScale = npcContainerScale;
        NPCWayContainer.transform.localScale = npcContainerScale;
    }

    private void SetBackground(bool isTablet)
    {
        bg169.SetActive(!isTablet);
        bg43.SetActive(isTablet);
    }

    private void SetScrollViewContent(bool isTablet)
    {
        var sizeDelta = Vector3.zero;
        
        if (isTablet)
        {
            sizeDelta = bg43.GetComponent<RectTransform>().sizeDelta;
        }
        else
        {
            sizeDelta = BaseBuildingCanvas.GetComponent<RectTransform>().sizeDelta;
        }
        
        ScrollViewContent.GetComponent<RectTransform>().sizeDelta = sizeDelta;
        
    }
    
    private IEnumerator RecheckUI()
    {
        while (true)
        {
            yield return new WaitForSeconds(30);
        }
    }

    private Task PingIfAvailable()
    {
        chatBtn.needNotify = ChatController.HasAnyUnseenMessages ||
                             ChatController.HasIncomingFriendRequests;
        return Task.CompletedTask;
    }

    private void SetQuestButtonBehavior(bool needNotifyQuest,bool needNotifyBattlePass)
    {   
        // Logger.Info("quest need notify", needNotify.ToString());
        questBtn.needNotify = needNotifyQuest;
        battlePassBtn.needNotify = needNotifyBattlePass;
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
        /*ProfileBtn.onClick.AddListener(()=>
        {
            OpenGameProfileModal();
        });*/
        ProfileBtn.onClickEvent.AddListener(() =>
        {
            OpenGameProfileModal();
        });
        
        
        
        
        BattlepassBtn.onClickEvent.AddListener(() =>
        {
            OpenBattlePassModal();
        });

        GameModeBtn.onClickEvent.AddListener(()=>{
            OpenGameModeModal();
        });
        
        SettingBtn.onClickEvent.AddListener(()=>
        {
            OpenGameSettingsModal();
        });
        QuestBtn.onClickEvent.AddListener(()=>
        {
            OpenQuestModal();
        });
        ChartBtn.onClickEvent.AddListener(()=>
        {
            OpenGameLeaderBoardModal();
        });
        // NewsBtn.onClick.AddListener(()=>{
        //
        // });
        PredictionBtn.onClickEvent.AddListener(()=>
        {
            GoToPrediction();
        });
        
        FriendBtn.onClickEvent.AddListener(()=>
        {
            OpenFriendListModal();
        });
        
        UnitBtn.onClickEvent.AddListener(()=>{
            GoToCardDesk(CardDeckTabType.Units);
        });
        DeskBtn.onClickEvent.AddListener(()=>
        {
            GoToCardDesk(CardDeckTabType.Runes);
        });
        GearBtn.onClickEvent.AddListener(()=>
        {
            OpenBrokkForgeModal();
        });
        BuildingBtn.onClickEvent.AddListener(()=>
        {
            GoToArtworkConstruction();
        });
        BagBtn.onClickEvent.AddListener(()=>
        {
            OpenInventoryModel();
        });
        LibraryBtn.onClickEvent.AddListener(() =>
        {
            OpenLibraryModal();
        });
        
        MarketBtn.onClickEvent.AddListener(() =>
        {
            OpenMarketPlayModal();
        });
    }
    
    public void OpenQuestModal()
    {
        ModalController.Instance.OpenModal(questModal);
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
        
        ModalController.Instance.OpenModal(
            artworkConstructionModal,
            backdropType: ModalBackdropType.Blur,
            onBeforeModalSpawn: modal =>
            {
                modal.TryGetComponent<ArtworkConstructionController>(out var modalController);
                modalController.BuildingInstanceId = rpcResource.Id;
            },
            isOverlap: false,
            isActionPopup: false,
            showPopupAnimation: true,
            canDismissByClickingBackdrop: true
        );
    }

    public void GoToPrediction()
    {
        var rpcResource =
            Common.gameConfig.GameStorage.BuildingsOnMap.Values.FirstOrDefault(building =>
                building.ResourceId == "BD-18");
        
        if (rpcResource == null) return;
        
        ModalController.Instance.OpenModal(
            bettingHouseModal,showPopupAnimation:false
        ); 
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
        Common.LoadScene(GameScenes.Leaderboard, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                NameInit = "Units"
            }
        });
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
        //Common.LoadScene(GameScenes.Mobile_ArenaModeScene);
        ModalController.Instance.OpenModal(ArenaModeModal);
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

                controller.OnCampaignBtnClick = GoToCampaignMode;
                controller.OnArenaBtnClick = GoToArenaMode;
                controller.OnTowerBtnClick = GoToTowerMode;
                controller.OnWaveDefenseBtnClick = GoToWaveDefendMode;
                controller.OnExpeditionBtnClick = GoToRougelikeMode;
            }
        );
        
        // GameModeModal.SetActive(true);
        // // close modal if has any 
        // ModalController.Instance.CloseModal();
        // // ValidateGameMode();
    }
    
    private void PingNewMessage(string roomId, ChatMessageData message, bool isLoadedFromList= false) {
        chatBtn.needNotify = true;
    }

    private void PingNewRequest(UserInfoData user) {
        chatBtn.needNotify = true;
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
        GameModeBtn.TryGetComponent<RewardNotifierController>(out var notifier);
        
        await notifier.ToggleButton(RewardNotifierController.GameModeRewardType.all);
        
        notifier.onClick = OpenGameModeModal;
    }
    
    private void HandleOnNewSignal(TutorialSignalData signalData)
    {
        print("niu signal loaded " + JsonConvert.SerializeObject(signalData));
        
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
        Logger.Info("current mission ", JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data.Progress));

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
            print("needNotifyGameObjects " + JsonConvert.SerializeObject(needNotifyGameObjects));
            print("gameFeature.gameObject.name " + gameFeature.gameObject.name);
               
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
            print("RefreshDataEvent >>>");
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
        LoadModal(FriendListPopupReference, (modal) => friendListPopup = modal);
        LoadModal(InventoryModalReference, (modal) => inventoryModal = modal);
        LoadModal(BrokkModalReference, (modal) => brokkModal = modal);
        LoadModal(BattlePassModalReference, (modal) => battlePassModal = modal);
        LoadModal(QuestModalReference, (modal) => questModal = modal);
        LoadModal(LeaderBoardModalReference, (modal) => leaderBoardModal = modal);
        LoadModal(ProfileModalReference, (modal) => profileModal = modal);
        LoadModal(LibraryModalReference, (modal) => libraryModal = modal);
        LoadModal(ArtworkConstructionModal, (modal) => artworkConstructionModal = modal);
        LoadModal(BettingHouseModal, (modal) => bettingHouseModal = modal);
        LoadModal(MarketPLayModal, (modal) => marketPlayModal = modal);
    }

    // Hàm tải từng modal và lưu vào biến
    private void LoadModal(AssetReference modalReference, System.Action<GameObject> onLoaded)
    {
        modalReference.LoadAssetAsync<GameObject>().Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                onLoaded(handle.Result);
                Debug.Log($"{modalReference.RuntimeKey} loaded successfully.");
            }
            else
            {
                Debug.LogError($"Failed to load {modalReference.RuntimeKey}.");
            }
        };
    }

    #endregion

    #region Release Modals
    // Hàm giải phóng tất cả modals khi không cần nữa (ví dụ khi scene kết thúc)
    private void ReleaseModals()
    {
        ReleaseModal(GeneralSettingModalReference);
        ReleaseModal(FriendListPopupReference);
        ReleaseModal(InventoryModalReference);
        ReleaseModal(BrokkModalReference);
        ReleaseModal(BattlePassModalReference);
        ReleaseModal(QuestModalReference);
        ReleaseModal(LeaderBoardModalReference);
        ReleaseModal(ProfileModalReference);
        ReleaseModal(LibraryModalReference);
        ReleaseModal(ArtworkConstructionModal);
        ReleaseModal(BettingHouseModal);
    }

    // Hàm giải phóng từng modal
    private void ReleaseModal(AssetReference modalReference)
    {
        if (modalReference != null)
        {
            modalReference.ReleaseAsset();       // Giải phóng tài nguyên
            Debug.Log($"{modalReference.RuntimeKey} released successfully.");
        }
    }
    

    #endregion
}
