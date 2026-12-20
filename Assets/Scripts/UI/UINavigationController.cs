using System.Collections.Generic;
using Game.Core;
using Game.Core.Replay;
using HaremSeeker.View3D;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Master UI router coordinating UI-01..UI-10, shared bottom dock, 3D backdrop rig, and mock run state.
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

        private readonly List<CardDef> _runDeck = new List<CardDef>();
        private readonly float[] _heroHpRatios = { 1f, 0.86f, 0.92f };
        private readonly LastMatchReplayStore _replayStore = new LastMatchReplayStore();
        private int _currentFloor = 2;
        private bool _isRunBattleActive;

        public UIAtlasRefs Atlas => atlas;
        public int CurrentFloor => _currentFloor;
        public int DeckCount => _runDeck.Count;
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
            _runDeck.Clear();
            _runDeck.AddRange(DemoUIDataCatalog.Cards);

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

            // Hide all screens cleanly
            if (screen != UIScreenId.UI01_Title) titleScreen?.Hide();
            if (screen != UIScreenId.UI02_Lobby) lobbyScreen?.Hide();
            if (screen != UIScreenId.UI03_Squad) squadScreen?.Hide();
            if (screen != UIScreenId.UI04_HeroDetail) heroDetailScreen?.Hide();
            if (screen != UIScreenId.UI05_Deck) deckScreen?.Hide();
            if (screen != UIScreenId.UI06_SkyMap) skyMapScreen?.Hide();
            if (screen != UIScreenId.UI08_Battle) battleHud?.Hide();

            // Backdrop rig mode
            if (screen == UIScreenId.UI02_Lobby) backdropRig?.ShowLobby();
            else if (screen == UIScreenId.UI08_Battle) backdropRig?.ShowBattle();
            else backdropRig?.ShowBackdropSky();

            // Show bottom dock only on meta-hub screens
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
            if (idx < 0 || idx >= _heroHpRatios.Length) return 1f;
            return _heroHpRatios[idx];
        }

        public void HealSquad(float amount)
        {
            for (int i = 0; i < _heroHpRatios.Length; i++)
                _heroHpRatios[i] = Mathf.Clamp01(_heroHpRatios[i] + amount);
            skyMapScreen?.RefreshMap();
        }

        public void AddCardToDeck(CardDef card)
        {
            if (card != null) _runDeck.Add(card);
            lobbyScreen?.RefreshProgress();
            skyMapScreen?.RefreshMap();
        }

        public void RemoveCardFromDeck()
        {
            if (_runDeck.Count > 6) _runDeck.RemoveAt(_runDeck.Count - 1);
            lobbyScreen?.RefreshProgress();
            skyMapScreen?.RefreshMap();
        }
    }
}
