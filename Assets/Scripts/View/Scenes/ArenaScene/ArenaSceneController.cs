using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Linq;
using Game;
using NaughtyAttributes;
using HaremSeeker.Contracts;

public class ArenaSceneController : MonoBehaviour
{
    
    [Button]
    private async void TestAction()
    {
        // print("hello " + ArenaController.IsInCustomMatch);
        //
        // print( String.Join(",", Common.gameConfig.Arena.OpponentPlayerData.arenaUnitIds) );
        
        // Common.LoadScene(GameScenes.ArenaMode);
        // await reloadCustomMatchData(matchId);
        
        // Common.gameConfig.Arena.reloadCustomMatchData(Common.gameConfig.Arena.CurrentMatchId);
        
        // print($"helo {Common.gameConfig.Arena.lastJointMatch}");

        // var matches = await ServerController.Instance.RpcClient.ListMatch(Common.gameConfig.Session, "");
        // // var matches = await ServerController.Instance.RpcClient.ListRsMatchPlayed(Common.gameConfig.Session);
        // var item = matches.First();
        // print( item.Label.Value );

    }
    
    public GameObject MatchingBtn;
    public GameObject Loader;
    public UnitCardList cardList;
    public ArenaSpineList spineList;

    [Header("Modal")]
    public GameObject Spawner;
    public GameObject LeaderboardModalPrefab;

    [Header("Panel controllers")]
    public GameObject ArenaUnitSelectPanelController;
    public ArenaChallengePanel ArenaChallengePanelController;

    [Header("Tabs")]
    public ArenaTabsController arenaTabsController;
    public CreateCustomMatchController customMatchController;
    public ArenaJoinRandomMatchController randomMatchController;
    public event Action<List<string>> OnUnitSelectionChange;
    
    // >>>>>>>>>>>>>>>>>>>.
    private bool _canStartMatching;
    public bool HasEnoughUnitSelected => _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
    private List<UnitConfig> _selectedUnitConfigs; 
    private Button _matchingBtn;
    private bool _isLoaded = false;
    private readonly Throttle _throttle = new Throttle(1);

    private void Awake()
    {
        _matchingBtn = MatchingBtn.GetComponent<Button>();
        _selectedUnitConfigs = new List<UnitConfig>();
        arenaTabsController.OnSwitchTab += HandleOnSwitchTabSection;
        ToggleMatchUI(false);
    }
    
    private async Task CleanUpCurrentScene()
    {
        if (Common.gameConfig.Arena.IsMatching)
        {
            await StopJoiningRandomMatchAsync();
        }
        if (ArenaController.IsInCustomMatch)
        {
            await ChatController.LeaveRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true);
        }
        await Common.gameConfig.Arena.CleanUpAfterChallenge();
    }

    private async void HandleOnSwitchTabSection(int tabIndex) {
        if (Common.gameConfig.Arena.IsMatching) {
            ModalController.Instance.ShowConfirm( LanguageKeys.ArenaDialogExitRoomTitle.Text(),  LanguageKeys.ArenaJoinRandomMatchDialogCancelFindMatchMsg.Text(),
                okText: LanguageKeys.CommonYesBtn.Text(),
                cancelText: LanguageKeys.CommonNoBtn.Text(),
                onOk: async () => {
                    ModalController.Instance.CloseModal();
                    Loader.SetActive(true);
                    await CleanUpCurrentScene();
                    arenaTabsController.SelectTab(tabIndex);
                    Loader.SetActive(false);
                }
            );
            return;
        }
        if (ArenaController.IsInCustomMatch) { 
              ModalController.Instance.CloseModal();
                    Loader.SetActive(true);
                    await CleanUpCurrentScene();
                    arenaTabsController.SelectTab(tabIndex);
                    Loader.SetActive(false);
            return;
        }
        arenaTabsController.SelectTab(tabIndex);

    }
    private void Start()
    {
        Logger.Info("ArenaInit");
        Loader.SetActive(true);
        InitArenaData();
        
        // Init arena UI for user/challenger
        // Jump to current custom match
        if (ArenaController.IsInCustomMatch)
        { 
           arenaTabsController.SelectTab((int)ArenaScreenType.CreateCustom);
           Loader.SetActive(false);
        }

        OpenTutorialModal();
    }

    private void OpenTutorialModal()
    {
        if (!Common.gameConfig.GameStorage.tutorialArenaCompleted)
        {
            ModalController.Instance.OpenGameModeTutorial(
                "The Arena",
                "The Arena is a real-time PvP mode in which you can challenge other players and strive for victory. You can also create and join custom matches to play with your friends. Additionally, the Arena features a ranking Leaderboard that showcases and pays tribute to the top fighters on the server.",
                0,
                OnGameModeTutorialClick
            );
        }
    }
    
    private void OnGameModeTutorialClick()
    {
        Common.gameConfig.GameStorage.tutorialArenaCompleted = true;
        GameStorage.Save();
        
        ModalController.Instance.CloseModal();
    }

    private void Update()
    {
        if (MatchingBtn != null)  _matchingBtn.interactable = HasEnoughUnitSelected;
    }

    private void PrePickUnitCards()
    {
        if (Common.gameConfig.Arena.HasEnoughUnitSelected)
        {
            _selectedUnitConfigs = GameStorage.GetGameUnits(Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds);
        }

        spineList.OnUnitRemoved = OnDeselectUnitSpine;
        RenderUnitSpines(false);

        cardList.RenderUnits(_selectedUnitConfigs);
        cardList.CanSelect = !HasEnoughUnitSelected;
        cardList.OnCardChanged = OnCardSelect;
    }
    private void InitArenaData()
    {
        Loader.SetActive(true);
        PrePickUnitCards();
        _isLoaded = true;
        Loader.SetActive(false);
    }

    private async void OnCardSelect(UnitConfig config, bool isSelected)
    {
        var hasChanged = false;
        Logger.Info("HandleCardSelect", $"{config.unitInfo.id} | {isSelected.ToString()} | {_selectedUnitConfigs.Count}");
        if (isSelected && !HasEnoughUnitSelected)
        {
            Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
            _selectedUnitConfigs.Add(config);
            hasChanged = true;
        }
        else if (!isSelected && _selectedUnitConfigs.Count <= 3)
        {
            Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
            var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == config.unitInfo.id);
            if (index > -1)
            {
                _selectedUnitConfigs.RemoveAt(index);
            }
            hasChanged = true;
        }
        else
        {
            Logger.InvalidInfo("HandleCardSelect", "Cannot add more card!");
        }

        cardList.CanSelect = !HasEnoughUnitSelected;
        if (hasChanged)
        {
            Logger.Info("Unit selection changed! Re-rendering");
            OnUnitSelectionChange?.Invoke(_selectedUnitConfigs.Select(x => x.unitInfo.id).ToList());
        }

        if (HasEnoughUnitSelected) {
            var unitConfigList = Tracker.Utility.GetUnitConfigListTrack(_selectedUnitConfigs);
            Tracker.Instance.TrackActionEvent(EventName.pvpArenaUnitsReady.ToString(), new Dictionary<string, object>()
            {
                {
                    "units",unitConfigList
                },
            });

            await SaveUnitSet(_selectedUnitConfigs);
        }
    }
    
    public void RenderUnitSpines(bool shouldWaitTillLoaded = true) 
    {
        if (shouldWaitTillLoaded && !_isLoaded) return;
        spineList.Render(_selectedUnitConfigs);
    }

    private void OnDeselectUnitSpine(UnitConfig unitConfig)
    {
        if (randomMatchController.IsMatching) return;
        _selectedUnitConfigs.Remove(unitConfig);
        spineList.Render(_selectedUnitConfigs);
        cardList.SelectUnits(_selectedUnitConfigs);
        cardList.CanSelect = !HasEnoughUnitSelected;    
    }
    public async void OnChallengerSelected(Challenger challenger, string password = null)
    {
        // Spawner.SetActive(false);
        // Loader.SetActive(true);

        var reqCreated = await Common.gameConfig.Arena.CreateChallengeRequest(challenger, password);
        if (reqCreated)
        {
            customMatchController.WaitForGuest(
                HandleOnCancelRequest,
                HandleOnCancelRequest,
                HandleOnCancelledByPlayer
            );
        }
        // Loader.SetActive(false);
    }

    public async Task<bool> CreateCustomMatch(string password = null)
    {
        if (ArenaController.IsInCustomMatch) return false;
        return await Common.gameConfig.Arena.CreateAndJoinArenaMatch(new ArenaCustomMatchCreateData()
        {
            password = password
        });
    }

    private async Task SaveUnitSet(List<UnitConfig> units)
    {
        // Loader.SetActive(true);
        if (await Common.gameConfig.Arena.SavePlayerData(
                units
            ))
        {
            Common.gameConfig.Arena.WatchIncomingRequest();
        }
        // Loader.SetActive(false);
    }

    public async void Back()
    {
        _throttle.Run(async () =>
        {
            Loader.SetActive(true);
            await CleanUpCurrentScene();
            Common.LoadScene(GameScenes.BaseScene);
        });
    }

    private async void HandleOnCancelRequest()
    {
        if (Common.gameConfig.Arena.HasChallengeResolved) return;
        await Common.gameConfig.Arena.CleanUpAfterChallenge(false);
        ToggleMatchUI(false); 
        Spawner.SetActive(true);
    }

    private void ToggleMatchUI(bool isInMatch = true)
    {
        ArenaChallengePanelController.gameObject.SetActive(isInMatch);
        ArenaUnitSelectPanelController.gameObject.SetActive(!isInMatch);
        QuitController.Instance.OverridingSceneController = isInMatch ? ArenaChallengePanelController.gameObject : null;
    }

    private async void HandleOnCancelledByPlayer()
    {
        await Common.gameConfig.Arena.CleanUpAfterChallenge(false);
        Spawner.SetActive(true);
        ToggleMatchUI(false);
    }

    private async void GoToBattle()
    {
        await Common.gameConfig.Arena.StartArenaChallenge();
    }
    public void ShowLeaderboard()
    {
        _throttle.Run(() =>
        {
            ModalController.Instance.OpenModal(LeaderboardModalPrefab);
        });
    }

    private async void HandleMatched(bool isReady = true) {
        Loader.SetActive(true);

        ToggleMatchUI();
        
        ArenaChallengePanelController.LoadPlayer1();
        await Common.gameConfig.Arena.InitBattle(isReady);
        ArenaChallengePanelController.OnStartBattle = GoToBattle;
        if (isReady) {
            Logger.ValidInfo("HandleMatched", "Ready!");
            ArenaChallengePanelController.LoadPlayer2();
            ArenaChallengePanelController.Ready();
        }else {
            Logger.InvalidInfo("HandleMatched","Wait for both players Ready");
            ArenaChallengePanelController.WaitForPlayer2(
                HandleOnCancelRequest,
                HandleOnCancelRequest,
                HandleOnCancelledByPlayer, 
                false
            );
        }

        Loader.SetActive(false);
    }

    private async void HandleUnexpectedLeavingPlayer(IMatchPresenceEvent e, GameMode? role) {
        if (!e.Leaves.Any()) return;
        if (GameConfig.IsMe(e.Leaves.First().UserId)) return;
        // if (isWatcherAction) return;

        Loader.SetActive(true);
        ToggleMatchUI(false);
        if (ArenaController.IsInRandomMatch) {
            StopJoiningRandomMatch();
        }
        await Common.gameConfig.Arena.CleanUpAfterChallenge();
        ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), "Error start match!");
    }
    public void StartJoiningRandomMatch() { 
        _throttle.Run(async () =>
        {
            Loader.SetActive(true);
            cardList.IsLocked = true;
            try {
                randomMatchController.StartMatchMaking(); 
                Common.gameConfig.Arena.MatchingSuccessNotifier += HandleMatched;
                await Common.gameConfig.Arena.CreateMatchmakingTicket();
                Loader.SetActive(false); 
            }catch(Exception e) { 
                Logger.Exception(e);
                StopJoiningRandomMatch();
            }    
        });
        
    }
  
    public async void StopJoiningRandomMatch() {  
        Loader.SetActive(true);
        await StopJoiningRandomMatchAsync();
        Loader.SetActive(false);
    }

    private async Task StopJoiningRandomMatchAsync() {
        cardList.IsLocked = false;
        await Common.gameConfig.Arena.CancelMatchmakingTicket();
        randomMatchController.CancelMatchMaking();
    }
    
}