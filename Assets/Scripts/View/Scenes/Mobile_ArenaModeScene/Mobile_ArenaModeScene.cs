using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game;
using UnityEngine;
using HaremSeeker.Contracts;

namespace Mobile.UI
{
    public class Mobile_ArenaModeScene : MonoBehaviour
    {
        public enum SectionType {
            JoinCustom,
            CreateCustom,
            MatchMaking,
        }
        
        public GameObject Loader;
        [SerializeField] public UnitSelector _unitSelector;

        [Header("Modal")]
        //[SerializeField] private GameObject _spawner;

        [Header("Panel controllers")]
        [SerializeField] private ArenaChallengePanel _challengePanelController;

        [Header("Tabs")] 
        [SerializeField] private HeaderController _tabController;
        [SerializeField] private Mobile_CreateCustomMatchSection _customMatchSectionController;
        [SerializeField] private Mobile_RandomMatchSection _randomMatchSectionController;
        [SerializeField] private Mobile_JoinCustomMatchSection _joinMatchSectionController;
        
        // >>>>>>>>>>>>>>>>>>>.
        public bool HasEnoughUnitSelected => SelectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
        [HideInInspector] public List<UnitConfig> SelectedUnitConfigs = new(); 
        private readonly Throttle _throttle = new(1);
        public string DefaultCustomMatchName
        {
            get
            {
                if (!ArenaController.IsInCustomMatch) return Common.gameConfig.Owner.name;
                return ArenaController.DefaultCustomMatchName;
            }
        }
 
        public void Exit()
        {
            if(ArenaController.IsInCustomMatch){
               _throttle.Run(() =>
                  {
                TryExit();
                });
                return;
            }
            if(_randomMatchSectionController.IsMatching){
                     ModalController.Instance.ShowConfirm( LanguageKeys.ArenaDialogExitRoomTitle.Text(),  LanguageKeys.ArenaJoinRandomMatchDialogCancelFindMatchMsg.Text(),
                    okText: LanguageKeys.CommonYesBtn.Text(),
                    cancelText: LanguageKeys.CommonNoBtn.Text(),
                    onOk:  () => {
                        ModalController.Instance.CloseModal();
                         _throttle.Run(() =>
                          {
                              TryExit();
                          });
                    }
                );
                return;
            }
            _throttle.Run(() =>
            {
                TryExit();
            });
        }

        public async void TryExit(Action onExitted = null)
        {
            Loader?.SetActive(true);
            await CleanUp();
           // Common.LoadScene(GameScenes.BaseScene, onAfterLoad: onExitted);
              
            ModalController.Instance.CloseAllAlert();
            ModalController.Instance.CloseModal(onModalClosed:onExitted);
        }
        
        private async Task CleanUp()
        {
            if (ArenaController.IsInCustomMatch)
            {
                await ChatController.LeaveRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true);
            }
            await Common.gameConfig.Arena.CleanUpAfterChallenge();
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
        
        public void OpenTab(SectionType type){
            _tabController.SelectTabByIndex((int)type);
        }
        
        
        private void Start()
        {
            Loader.SetActive(true);
            // Default action
            PrePickUnits();
            
            // Init arena UI for user/challenger
            // Jump to current custom match
            if (ArenaController.IsInCustomMatch)
            { 
               _tabController.SelectTabByIndex((int)SectionType.CreateCustom);
            }
  
            Loader.SetActive(false);
            OpenTutorialModal();
            Common.gameConfig.Arena.RoomChangedNotifier += HandleOnRoomChanged;
            Common.gameConfig.Arena.RoomNavigationNotifier += HandleOnRoomNavigation;
        }

        private void OnDestroy()
        {
            Common.gameConfig.Arena.RoomChangedNotifier -= HandleOnRoomChanged;
            Common.gameConfig.Arena.RoomNavigationNotifier -= HandleOnRoomNavigation;
        }

        private void HandleOnRoomChanged(string prevMatchId, string currentMatchId)
        {
            if (!ArenaController.IsInCustomMatch) return;
            Logger.Info("room changed -> tab index = " + _tabController.SelectedIndex);
            if ( _tabController.SelectedIndex != (int)SectionType.CreateCustom)
            {
                Logger.Info("not in tab");
                _tabController.SelectTabByIndex((int)SectionType.CreateCustom, true);
            }
            else
            {
                Logger.Info("is in tab");
                _customMatchSectionController.HandleOnRoomChanged(prevMatchId, currentMatchId);
            }
        }
        
        private void PrePickUnits()
        {
            if (Common.gameConfig.Arena.HasEnoughUnitSelected)
            {
                SelectedUnitConfigs = GameStorage.GetGameUnits(Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds);
            }
        
         //   _randomMatchSectionController.RenderUnitSpines(false);
            _unitSelector.Render(SelectedUnitConfigs);
            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            _unitSelector.OnSelectedUnitChanged = HandleOnSelectedUnitChanged;
        }
        
        public void HandleOnDeselectUnitSpine(UnitConfig unitConfig)
        {
            if (_randomMatchSectionController.IsMatching) return;
            SelectedUnitConfigs.Remove(unitConfig);
            _unitSelector.SelectUnits(SelectedUnitConfigs);
            _unitSelector.CanSelect = !HasEnoughUnitSelected;    
            _randomMatchSectionController.RenderUnitSpines();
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
        public  void HandleOnSelectedUnitChanged(string unitID){
             var index = SelectedUnitConfigs.FindIndex(u => u.unitInfo.id == unitID);
                    if (index > -1)
                    {
                        SelectedUnitConfigs.RemoveAt(index);
                    }
                  _unitSelector.SelectUnits(SelectedUnitConfigs);
                  _unitSelector.EnableSelect();
                  _unitSelector.CanSelect = !HasEnoughUnitSelected;
        }
        private async void HandleOnSelectedUnitChanged(UnitConfig config, bool isSelected)
        {
            var hasChanged = false;
            switch (isSelected)
            {
                case true when !HasEnoughUnitSelected:
                    Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
                    SelectedUnitConfigs.Add(config);
                    hasChanged = true;
                    break;
                case false:
                {
                    Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
                    var index = SelectedUnitConfigs.FindIndex(u => u.unitInfo.id == config.unitInfo.id);
                    if (index > -1)
                    {
                        SelectedUnitConfigs.RemoveAt(index);
                    }
                    hasChanged = true;
                    break;
                }
                // default:
                //     Logger.InvalidInfo("HandleCardSelect", "Cannot add more card!");
                //     break;
            }
        
            _unitSelector.CanSelect = !HasEnoughUnitSelected;
            if (hasChanged)
            {
                Logger.Info("Unit selection changed! Re-rendering");
                _unitSelector.SelectUnits(SelectedUnitConfigs);
                // TODO: Update all section units
                if(_randomMatchSectionController.gameObject.activeInHierarchy)
                _randomMatchSectionController.RenderUnitSpines();
                if(_customMatchSectionController.gameObject.activeInHierarchy)
                _customMatchSectionController.RenderPlayerUnits();
                if(_joinMatchSectionController.gameObject.activeInHierarchy)
                _joinMatchSectionController.RenderPlayerUnits();
            }

            if (!HasEnoughUnitSelected) return;
            _unitSelector.CloseMenu();
            //_unitSelector.DisableSelect();
            var unitConfigList = Tracker.Utility.GetUnitConfigListTrack(SelectedUnitConfigs);
            Tracker.Instance.TrackActionEvent(EventName.pvpArenaUnitsReady.ToString(), new Dictionary<string, object>()
            {
                {
                    "units",unitConfigList
                },
            });
            await SaveUnitSet(SelectedUnitConfigs);
        }
        
        private async void HandleOnSwitchTab(int tabIndex) {
            Logger.ConditionalInfo("HandleOnSwitchTab", "Is matching?", Common.gameConfig.Arena.IsMatching);
            if (Common.gameConfig.Arena.IsMatching) {
                ModalController.Instance.ShowConfirm( LanguageKeys.ArenaDialogExitRoomTitle.Text(),  LanguageKeys.ArenaJoinRandomMatchDialogCancelFindMatchMsg.Text(),
                    okText: LanguageKeys.CommonYesBtn.Text(),
                    cancelText: LanguageKeys.CommonNoBtn.Text(),
                    onOk: async () => {
                        ModalController.Instance.CloseModal();
                        Loader.SetActive(true);
                        await CleanUp();
                        _randomMatchSectionController.CancelMatchMaking();
                        _tabController.SelectTabByIndex(tabIndex);
                        Loader.SetActive(false);
                    }
                );
                return;
            }
            Logger.ConditionalInfo("HandleOnSwitchTab", "Is in custom match?", ArenaController.IsInCustomMatch);
            if (ArenaController.IsInCustomMatch) { 
                        Loader.SetActive(true);
                        await CleanUp();
                        _tabController.SelectTabByIndex(tabIndex);
                        Loader.SetActive(false);
                        _customMatchSectionController.LockerIconInteraction(false);
                return;
            }
            _tabController.SelectTabByIndex(tabIndex);
        
        }

        private void HandleOnRoomNavigation(bool success, GameScenes scene, object data = null)
        {
            if (success && scene == GameScenes.Game01)
            {
                Common.LoadScene(scene, (RSLoadSceneData) data);
            }
        }

        private void Awake()
        {
            Common.gameConfig.Arena.RoomNavigationNotifier += HandleOnRoomNavigation;
            Logger.Info("Init scene");
            _tabController.CustomTabSelectHandler = HandleOnSwitchTab;
            _randomMatchSectionController.SceneController = this;
            _customMatchSectionController.SceneController = this;
            _joinMatchSectionController.SceneController = this;
            ToggleChallengePanel(false);
        }
        
        private void ToggleChallengePanel(bool shown = true)
        {
            _challengePanelController.gameObject.SetActive(shown);
            if (_randomMatchSectionController.gameObject.activeSelf) _randomMatchSectionController.gameObject.SetActive(!shown);
            QuitController.Instance.OverridingSceneController = shown 
                ? _challengePanelController.gameObject 
                : null;
        }
     
        public async void Invite(Challenger challenger)
        {
            // Spawner.SetActive(false);
            // Loader.SetActive(true);
            if (Common.gameConfig.Arena.CurrentCustomMatch.HasEnoughPlayer) {
                return;
            }
            if (await Common.gameConfig.Arena.CreateChallengeRequest(
                    challenger, 
                    Common.gameConfig.Arena.CurrentCustomMatch.password))
            {
                _customMatchSectionController.WaitForGuest(
                    HandleOnCancelRequest,
                    HandleOnCancelRequest,
                    HandleOnOpponentCancellation
                );
            }
            // Loader.SetActive(false);
        }
        //
        public async Task<bool> CreateCustomMatch(ArenaCustomMatchCreateData data)
        {
            if (ArenaController.IsInCustomMatch) return false;
            return await Common.gameConfig.Arena.CreateAndJoinArenaMatch(data);
        }
        //
        //
        //
        private async void HandleOnCancelRequest()
        {
            if (Common.gameConfig.Arena.HasChallengeResolved) return;
            await Common.gameConfig.Arena.CleanUpAfterChallenge(false);
            //_spawner.SetActive(true);
            if (!ArenaController.IsInCustomMatch)
            {
                ToggleChallengePanel(false); 
            }
        }
        //
        //
        private async void HandleOnOpponentCancellation()
        {
            await Common.gameConfig.Arena.CleanUpAfterChallenge(false);
           // _spawner.SetActive(true);
            if (!ArenaController.IsInCustomMatch)
            {
                ToggleChallengePanel(false); 
            }
        }
        //
        
        private async void GoToBattle()
        {
            await Common.gameConfig.Arena.StartArenaChallenge();
        }
        // public void ShowLeaderboard()
        // {
        //     _throttle.Run(() =>
        //     {
        //         ModalController.Instance.OpenModal(LeaderboardModalPrefab);
        //     });
        // }
        private async void HandleMatched(bool isReady = true) {
            Loader.SetActive(true);
        
            ToggleChallengePanel();
            
            _challengePanelController.LoadPlayer1();
            await Common.gameConfig.Arena.InitBattle(isReady);
            _challengePanelController.OnStartBattle = GoToBattle;
            if (isReady) {
                Logger.ValidInfo("HandleMatched", "Ready!");
                _challengePanelController.LoadPlayer2();
                _challengePanelController.Ready();
            }else {
                Logger.InvalidInfo("HandleMatched","Wait for both players Ready");
                _challengePanelController.WaitForPlayer2(
                    HandleOnCancelRequest,
                    HandleOnCancelRequest,
                    HandleOnOpponentCancellation, 
                    false
                );
            }
        
            Loader.SetActive(false);
        }
        // TODO: Random match
        private async void HandleUnexpectedLeavingPlayer(IMatchPresenceEvent e, GameMode? role)
        {
            if (!e.Leaves.Any()) return;
            if (GameConfig.IsMe(e.Leaves.First().UserId)) return;
            // if (isWatcherAction) return;

            Loader.SetActive(true);
            ToggleChallengePanel(false);
            if (ArenaController.IsInRandomMatch)
            {
                StopJoiningRandomMatch();
            }

            await Common.gameConfig.Arena.CleanUpAfterChallenge();
            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), "Error start match!");
        }

        public void StartJoiningRandomMatch()
        {
            _throttle.Run(async () =>
            {
                Loader.SetActive(true);
                _unitSelector.CanSelect = false;
                try
                {
                    _randomMatchSectionController.StartMatchMaking();
                    Common.gameConfig.Arena.MatchingSuccessNotifier += HandleMatched;
                    await Common.gameConfig.Arena.CreateMatchmakingTicket();
                    Loader.SetActive(false);
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                    StopJoiningRandomMatch();
                }
            });
        }
        
        public async void StopJoiningRandomMatch() {  
            Loader.SetActive(true);
            _unitSelector.CanSelect = true;
            await Common.gameConfig.Arena.CancelMatchmakingTicket();
            _randomMatchSectionController.CancelMatchMaking();
            Common.gameConfig.Arena.MatchingSuccessNotifier -= HandleMatched;
            Loader.SetActive(false);
        }
    }
}