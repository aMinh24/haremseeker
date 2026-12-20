using System.Collections.Generic;
using Game.Core;
using Game.Core.Replay;
using Game.Core.Run;
using HaremSeeker.View3D;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Master UI router coordinating UI-01..UI-10, shared bottom dock, 3D backdrop rig, and real Game.Core.Run.IRunController state.
    /// </summary>
    public class UINavigationController : MonoBehaviour
    {
        [Header("Shared References")]
        [SerializeField] private UIAtlasRefs atlas;
        [SerializeField] private GrayboxBackdropRig backdropRig;
        [SerializeField] private GameObject bottomDockRoot;
        [SerializeField] private UnityEngine.UI.Button[] dockButtons = new UnityEngine.UI.Button[4]; // Home, Squad, Deck, Heroes
        [SerializeField] private UnityEngine.UI.Image[] dockActivePills = new UnityEngine.UI.Image[4];

        [Header("Screen Controllers")]
        [SerializeField] private TitleScreenController titleScreen;
        [SerializeField] private LobbyScreenController lobbyScreen;
        [SerializeField] private SquadScreenController squadScreen;
        [SerializeField] private HeroDetailScreenController heroDetailScreen;
        [SerializeField] private DeckScreenController deckScreen;
        [SerializeField] private SkyMapScreenController skyMapScreen;
        [SerializeField] private BattleHudController battleHud;

        [Header("Overlay Modals")]
        [SerializeField] private NodeModalController nodeModal;
        [SerializeField] private ResultModalController resultModal;
        [SerializeField] private OverlayController overlays;

        private readonly LastMatchReplayStore _replayStore = new LastMatchReplayStore();
        private IRunController _runController;
        private ulong _runSeedCounter = RunConfig.DefaultSeed;
        private bool _isRunBattleActive;

        public UIAtlasRefs Atlas => atlas;
        public IRunController RunController => _runController;
        public SkyMapScreenController SkyMapScreen => skyMapScreen;
        public NodeModalController NodeModal => nodeModal;
        public int CurrentFloor
        {
            get
            {
                if (_runController == null) return 1;
                if (_runController.ActiveNodeIndex >= 0) return _runController.ActiveNodeIndex + 1;
                if (_runController.NextAvailableNodeIndex >= 0) return _runController.NextAvailableNodeIndex + 1;
                return RunControllerTotalNodes();
            }
        }
        public int DeckCount => _runController != null ? _runController.Deck.Count : CardCatalog.DefaultCards.Count;
        public bool IsRunBattleActive => _isRunBattleActive;
        public UIScreenId ActiveScreen { get; private set; } = UIScreenId.UI01_Title;
        public LastMatchReplayStore ReplayStore => _replayStore;
        public bool HasLastMatchReplay => _replayStore.HasLastMatch &&
            _replayStore.LastMatch.Actions != null &&
            _replayStore.LastMatch.Actions.Count > 0;
        public bool IsInLiveBattle => ActiveScreen == UIScreenId.UI08_Battle &&
            battleHud != null && !battleHud.IsDeployPhase && !battleHud.IsResultShown && !battleHud.IsReplayMode;
        public bool CanForfeitActiveBattle => IsInLiveBattle &&
            battleHud.ActiveSession != null && battleHud.ActiveSession.Outcome == BattleOutcome.Ongoing;
        public BattleHudController BattleHud => battleHud;
        public ResultModalController ResultModal => resultModal;
        public OverlayController Overlays => overlays;

        public float GetActiveBattleTimeScale() => battleHud != null ? battleHud.CurrentSpeedScale : 1f;

        private int RunControllerTotalNodes()
        {
            return _runController != null && _runController.Nodes != null ? _runController.Nodes.Count : 5;
        }

        public void WireRefs(
            UIAtlasRefs atlasRefs, GrayboxBackdropRig rig,
            GameObject dockRoot, UnityEngine.UI.Button[] dBtns, UnityEngine.UI.Image[] dPills,
            TitleScreenController s01, LobbyScreenController s02, SquadScreenController s03,
            HeroDetailScreenController s04, DeckScreenController s05, SkyMapScreenController s06,
            BattleHudController s08, NodeModalController m07, ResultModalController m09, OverlayController m10)
        {
            atlas = atlasRefs;
            backdropRig = rig;
            bottomDockRoot = dockRoot;
            dockButtons = dBtns;
            dockActivePills = dPills;
            titleScreen = s01; lobbyScreen = s02; squadScreen = s03;
            heroDetailScreen = s04; deckScreen = s05; skyMapScreen = s06;
            battleHud = s08; nodeModal = m07; resultModal = m09; overlays = m10;
        }

        private void Awake()
        {
            DG.Tweening.DOTween.SetTweensCapacity(1280, 256);
            _runController = new RunController(CreateRunConfig(_runSeedCounter));

            titleScreen?.Initialize(this);
            lobbyScreen?.Initialize(this);
            squadScreen?.Initialize(this);
            heroDetailScreen?.Initialize(this);
            deckScreen?.Initialize(this);
            skyMapScreen?.Initialize(this);
            battleHud?.Initialize(this, backdropRig);
            nodeModal?.Initialize(this);
            resultModal?.Initialize(this);
            overlays?.Initialize(this);

            UIScreenId[] tabTargets = {
                UIScreenId.UI02_Lobby,
                UIScreenId.UI03_Squad,
                UIScreenId.UI05_Deck,
                UIScreenId.UI04_HeroDetail
            };
            for (int i = 0; i < dockButtons.Length && i < tabTargets.Length; i++)
            {
                UIScreenId target = tabTargets[i];
                if (dockButtons[i] != null)
                {
                    dockButtons[i].onClick.RemoveAllListeners();
                    dockButtons[i].onClick.AddListener(() => ShowScreen(target));
                }
            }
        }

        private void Start()
        {
            ShowScreen(UIScreenId.UI01_Title);
        }

        public DeploymentSlot[] GetActiveSquadDeployments()
        {
            return LocalSquadStorage.LoadSavedSlots();
        }

        public bool SaveSquadDeployments(IReadOnlyList<DeploymentSlot> slots)
        {
            bool saved = LocalSquadStorage.SaveSlots(slots);
            if (!saved) return false;

            if (_runController != null && IsCurrentRunUnstarted())
            {
                _runController = new RunController(CreateRunConfig(_runSeedCounter));
            }
            RefreshRunViews();
            return true;
        }

        private RunConfig CreateRunConfig(ulong seed)
        {
            return new RunConfig
            {
                Seed = seed,
                SquadSlots = GetActiveSquadDeployments(),
                InitialDeckCards = CardCatalog.DefaultCards
            };
        }

        private bool IsCurrentRunUnstarted()
        {
            if (_runController == null) return false;
            RunStateSnapshot snap = _runController.GetSnapshot();
            if (snap == null) return false;
            return snap.NodesCleared == 0
                && _runController.ActiveNodeIndex < 0
                && _runController.PendingChoice == null
                && snap.BattlesWon == 0;
        }

        public void OpenSkyRunScreen()
        {
            if (_runController == null)
            {
                _runController = new RunController(CreateRunConfig(_runSeedCounter));
                RefreshRunViews();
            }
            else if (_runController.Status != RunStatus.InProgress)
            {
                StartNewRun();
            }
            else if (IsCurrentRunUnstarted())
            {
                _runController = new RunController(CreateRunConfig(_runSeedCounter));
                RefreshRunViews();
            }
            ShowScreen(UIScreenId.UI06_SkyMap);
        }

        public RunActionResult StartNewRun(ulong? customSeed = null)
        {
            ulong nextSeed = customSeed ?? (++_runSeedCounter);
            _runSeedCounter = nextSeed;
            _isRunBattleActive = false;
            if (_runController == null)
                _runController = new RunController(CreateRunConfig(nextSeed));

            RunActionResult res = _runController.StartNewRun(CreateRunConfig(nextSeed));
            RefreshRunViews();
            return res;
        }

        public RunActionResult AbandonActiveRun()
        {
            if (_runController == null) return null;
            _isRunBattleActive = false;
            RunActionResult res = _runController.AbandonRun();
            nodeModal?.Close();
            RefreshRunViews();
            return res;
        }

        public RunActionResult EnterRunNode(int nodeIndex)
        {
            if (_runController == null) return null;

            if (_runController.PendingChoice != null)
            {
                OpenRunPendingChoiceModal();
                return null;
            }

            if (_runController.Status != RunStatus.InProgress)
            {
                RefreshRunViews();
                return null;
            }

            // Re-entering an already active combat node (e.g. player returned to map via Pause -> Lobby)
            if (_runController.ActiveNodeIndex == nodeIndex &&
                nodeIndex >= 0 &&
                nodeIndex < _runController.Nodes.Count &&
                _runController.Nodes[nodeIndex].Status == RunNodeStatus.InProgress &&
                _runController.Nodes[nodeIndex].Encounter != null)
            {
                StartRunBattle();
                return RunActionResult.Ok(_runController.Status, enteredEncounter: _runController.Nodes[nodeIndex].Encounter);
            }

            RunActionResult res = _runController.EnterNode(nodeIndex);
            if (!res.Success)
            {
                RefreshRunViews();
                return res;
            }

            if (res.PendingChoice != null)
            {
                RefreshRunViews();
                OpenRunPendingChoiceModal();
            }
            else if (res.EnteredEncounter != null)
            {
                RefreshRunViews();
                StartRunBattle();
            }
            return res;
        }

        public void OpenRunPendingChoiceModal()
        {
            if (_runController?.PendingChoice == null) return;
            if (_runController.PendingChoice.Kind == RunChoiceKind.Camp)
                OpenNodeModal(NodeModalMode.CampChoice);
            else
                OpenNodeModal(NodeModalMode.RewardSelect);
        }

        public void OpenRunDeckModal()
        {
            OpenNodeModal(NodeModalMode.DeckInspect);
        }

        public RunActionResult ClaimRunReward(int choiceIndex)
        {
            if (_runController == null) return null;
            RunActionResult res = _runController.ClaimReward(choiceIndex);
            RefreshRunViews();
            return res;
        }

        public RunActionResult ChooseRunCampHeal()
        {
            if (_runController == null) return null;
            RunActionResult res = _runController.ChooseCampHeal();
            RefreshRunViews();
            return res;
        }

        public RunActionResult ChooseRunCampRemoveCard(string cardInstanceId)
        {
            if (_runController == null) return null;
            RunActionResult res = _runController.ChooseCampRemoveCard(cardInstanceId);
            RefreshRunViews();
            return res;
        }

        public RunActionResult SkipRunPendingChoice()
        {
            if (_runController == null) return null;
            RunActionResult res = _runController.SkipPendingChoice();
            RefreshRunViews();
            return res;
        }

        public RunActionResult SubmitRunBattleOutcome(BattleStateSnapshot finalSnap, int totalDamageDealt, int totalHealingDone)
        {
            if (_runController == null || finalSnap == null) return null;

            var outcomes = new List<RunHeroBattleOutcome>(finalSnap.Allies != null ? finalSnap.Allies.Count : 0);
            if (finalSnap.Allies != null)
            {
                for (int i = 0; i < finalSnap.Allies.Count; i++)
                {
                    BattleUnitSnapshot a = finalSnap.Allies[i];
                    if (a == null || a.IsSubUnit) continue;
                    outcomes.Add(new RunHeroBattleOutcome(a.DefinitionId, a.IsAlive ? a.LiveHp : 0));
                }
            }

            bool victory = finalSnap.Outcome == BattleOutcome.Victory;
            var runResult = new RunBattleResult(
                victory,
                outcomes,
                Mathf.Max(0, finalSnap.Turn),
                Mathf.Max(0, totalDamageDealt),
                Mathf.Max(0, totalHealingDone));

            RunActionResult res = _runController.SubmitBattleResult(runResult);
            RefreshRunViews();
            return res;
        }

        private void RefreshRunViews()
        {
            lobbyScreen?.RefreshProgress();
            skyMapScreen?.RefreshMap();
        }

        public void StartQuickMatchBattle()
        {
            battleHud?.ClearPendingReplay();
            _isRunBattleActive = false;
            ShowScreen(UIScreenId.UI08_Battle);
        }

        public void StartRunBattle()
        {
            battleHud?.ClearPendingReplay();
            _isRunBattleActive = true;
            ShowScreen(UIScreenId.UI08_Battle);
        }

        public void StartRematchBattle()
        {
            battleHud?.ClearPendingReplay();
            ShowScreen(UIScreenId.UI08_Battle);
        }

        public void SaveLastMatchReplay(BattleReplayLog replayLog)
        {
            if (replayLog != null && replayLog.Actions != null && replayLog.Actions.Count > 0)
            {
                _replayStore.SetLastMatch(replayLog);
            }
        }

        public bool StartLastMatchReplay()
        {
            if (!HasLastMatchReplay) return false;
            if (!_replayStore.TryCreatePlayer(out BattleReplayPlayer player, out ReplayVerificationResult error) || player == null)
            {
                Debug.LogWarning($"[UINavigationController] Failed to create replay player: {error?.Message}");
                return false;
            }
            battleHud?.PrepareReplay(player);
            ShowScreen(UIScreenId.UI08_Battle);
            return true;
        }

        public void ForfeitActiveBattle()
        {
            battleHud?.ForfeitBattle();
        }

        public void ShowScreen(UIScreenId screen)
        {
            if (screen != UIScreenId.UI08_Battle)
                _isRunBattleActive = false;
            ActiveScreen = screen;
            Time.timeScale = 1f;

            if (screen != UIScreenId.UI01_Title) titleScreen?.Hide();
            if (screen != UIScreenId.UI02_Lobby) lobbyScreen?.Hide();
            if (screen != UIScreenId.UI03_Squad) squadScreen?.Hide();
            if (screen != UIScreenId.UI04_HeroDetail) heroDetailScreen?.Hide();
            if (screen != UIScreenId.UI05_Deck) deckScreen?.Hide();
            if (screen != UIScreenId.UI06_SkyMap) skyMapScreen?.Hide();
            if (screen != UIScreenId.UI08_Battle) battleHud?.Hide();

            if (screen == UIScreenId.UI02_Lobby) backdropRig?.ShowLobby();
            else if (screen == UIScreenId.UI08_Battle) backdropRig?.ShowBattle();
            else backdropRig?.ShowBackdropSky();

            bool showDock = screen == UIScreenId.UI02_Lobby ||
                            screen == UIScreenId.UI03_Squad ||
                            screen == UIScreenId.UI04_HeroDetail ||
                            screen == UIScreenId.UI05_Deck;
            if (bottomDockRoot != null) bottomDockRoot.SetActive(showDock);

            int activeTab = screen == UIScreenId.UI02_Lobby ? 0 :
                            screen == UIScreenId.UI03_Squad ? 1 :
                            screen == UIScreenId.UI05_Deck ? 2 :
                            screen == UIScreenId.UI04_HeroDetail ? 3 : -1;
            for (int i = 0; i < dockActivePills.Length; i++)
                if (dockActivePills[i] != null) dockActivePills[i].gameObject.SetActive(i == activeTab);

            switch (screen)
            {
                case UIScreenId.UI01_Title:      titleScreen?.Show(); break;
                case UIScreenId.UI02_Lobby:      lobbyScreen?.Show(); break;
                case UIScreenId.UI03_Squad:      squadScreen?.Show(); break;
                case UIScreenId.UI04_HeroDetail: heroDetailScreen?.Show(); break;
                case UIScreenId.UI05_Deck:       deckScreen?.Show(); break;
                case UIScreenId.UI06_SkyMap:     skyMapScreen?.Show(); break;
                case UIScreenId.UI08_Battle:     battleHud?.Show(); break;
            }
        }

        public void OpenNodeModal(NodeModalMode mode) => nodeModal?.Open(mode);
        public void ShowResultModal(bool victory, int turns, int rewards, int cardsPlayed) => resultModal?.Open(victory, turns, rewards, cardsPlayed, _isRunBattleActive);
        public void ShowOutcomeModal(BattleOutcome outcome, int turns, int cardsPlayed, string summary) => resultModal?.OpenOutcome(outcome, turns, cardsPlayed, summary, _isRunBattleActive);
        public void OpenSettingsModal() => overlays?.OpenSettings();
        public void TogglePerfHud() => overlays?.TogglePerfHud();
        public void SetPerfHudVisible(bool visible) => overlays?.SetPerfHudVisible(visible);

        public float GetHeroHpRatio(int idx)
        {
            if (_runController == null || idx < 0 || idx >= _runController.Squad.Count) return 1f;
            RunHeroSnapshot h = _runController.Squad[idx];
            return h.IsAlive ? Mathf.Clamp01((float)h.CurrentHp / Mathf.Max(1, h.MaxHp)) : 0f;
        }
    }
}
