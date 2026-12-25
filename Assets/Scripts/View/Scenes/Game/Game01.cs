using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using dnntung.Tutorial;
using Game.Managers;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        [HideInInspector]public bool IsInitAll;
        [SerializeField] private GameLoading _loading;
        [HideInInspector] public GameHelper Helper;

        [Header("Managers")] [SerializeField] public GameOverlay GameOverlay;
        [SerializeField] public GameTheme GameTheme;
        [SerializeField] public GameHudManager GameHud;

        [Header("Entities")] public bool IsTesting;
        public BattleCell battleCell;
        public BattleCell3 battleCell3;
        public GameObject battleUnit;

        public UnitCircle unitCircle;

        // public UnitDetail unitDetail;
        public BattleCard battleCard;
        public GameObject battleSpirit;

        // public CardDetail cardDetail;
        public CellRune cellRune;

        // public GameHID gameHID;
        public GameObject astronomyTower;
        public DemoChat demoChat;
        public GameEndScene gameEndScene;
        public GameEndScene ActiveGameEndScene { get; private set; }
        public GameDebugMenu debugMenuPrefab;
        public GameBattle gameBattle;
        public Camera BattleCamera;
        
        [Header("Fxs")] public GameObject astronomyTowerEffect;
        public GameObject astronomyTowerEffect2;
        public GameObject astronomyTowerEffect3;
        public GameObject astronomyLight;
        public GameObject sandStoneFallingDownEffect;
        public CardVersus cardVersusPrefab;
        public GameObject teleportInPrefab;
        public GameObject teleportOutPrefab;
        public SkeletonDataAsset explodeDA;
        public SkeletonDataAsset damageDA;
        public GameObject explodeEffect;
        public GameObject bladeRainEffect;
        public GameObject fairyBreath;

        private readonly List<BattleCard> _usedCards = new List<BattleCard>();
        private readonly List<BattleCard> _unusedCards = new List<BattleCard>();
        public readonly List<BattleCard> _allCards = new List<BattleCard>();
        private readonly List<BattleCard> _showingCards = new List<BattleCard>();
        [ReadOnly] public List<BattleUnit> units = new List<BattleUnit>();
        private readonly Dictionary<BattleCard, BattleCell> _actionSteps = new Dictionary<BattleCard, BattleCell>();

        [Header("[DEBUG] Game")] [SerializeField, ReadOnly]
        public List<BattleCell> battleCells = new List<BattleCell>();

        [SerializeField, ReadOnly] public List<BattleCell3> battleCell3s = new List<BattleCell3>();
        private GameState? _prevGameState;
        [SerializeField, ReadOnly] public GameState GameState = GameState.Ready;
        [SerializeField, ReadOnly] public GamePhases CurrentPhase = GamePhases.BeforeInitPhase;
        [SerializeField, ReadOnly] private int _waitTime = 30;
        [SerializeField, ReadOnly] private int _currentTurn = 0;

        public int CurrentTurn
        {
            get => _currentTurn;
            set
            {
                _currentTurn = value;
                GameHud.SetTurn(_currentTurn);
            }
        }

        // private InGameMap CurrentMap;
        //

        public bool IsOverplaying => CurrentTurn >= Helper.config.MAX_TURN_DRAW;
        public bool ShouldAlertOverplaying => !IsOverplaying && CurrentTurn >= Helper.config.MAX_TURN_DRAW_ALERT;
        public GameMode Mode { get; private set; } = GameMode.None;
        public bool CanControlGameFlow => (Mode != GameMode.Client && Mode != GameMode.Watcher);
        public bool HasBoss { get; private set; } = false;
        public bool IsShowingBoss { get; private set; } = false;
        public GameBattleType GameBattleType { get; private set; } = GameBattleType.Default;
        public bool IsBossBattle => GameBattleType == GameBattleType.Boss;
        public bool isGameOver { get; private set; }

        public bool IsInFirstActionPhase => CurrentTurn <= 1;
        public bool IsGamePaused { get; private set; }
        public string gameId { get; private set; }

        private string MyDefaultClientId
        {
            get
            {

                switch (Mode)
                {
                    case GameMode.RogueLike when IsTesting:
                        return "Adventurer";
                    case GameMode.Host:
                    case GameMode.Watcher:
                    case GameMode.Client:
                    case GameMode.Simulation:
                    case GameMode.Playback:
                        return Player1?.id ?? "Player 1";
                    case GameMode.WaveDefense:
                    {
                        if (Common.gameConfig.Owner?.id == null)
                        {
                            return "Defender";
                        }

                        return Common.gameConfig.Owner.id;
                    }
                    default:
                        if (Common.LoadSceneData?.initGameData == null && IsTesting)
                            return "Player 1";
                        return Common.gameConfig.Owner?.id ?? "Player 1";
                }
            }
        }

        private string EnemyDefaultClientId
        {
            get
            {
                switch (Mode)
                {
                    case (GameMode.WaveDefense):
                    case (GameMode.Campaign):
                        return "Bot";
                    case (GameMode.Tower):
                        return Common.LoadSceneData?.initGameData?.towerData?.enemyTowerData?.id ?? "Bot";
                    case GameMode.Host:
                    case GameMode.Watcher:
                    case GameMode.Client:
                    case GameMode.Simulation:
                    case GameMode.Playback:
                        return Player2?.id ?? "Player2";
                    default:
                        return "Player2";
                }
            }
        }

        // public List<GameObject> backgroundEffects;
        //==========

        private void Awake()
        {
            var tutorialHandler = GetComponent<TutorialSignalHandler>();
            if (tutorialHandler != null)
            {
                tutorialHandler.enabled = false;
            }
            
            Common.gameConfig.IsInBattle = true;
            gameId = Common.gameConfig.clientId + "|" + Common.genGameId();
#if UNITY_EDITOR
            IsTesting = true;
#endif

        }

        [Obsolete]
        private IEnumerator Start()
        {
            if (QuitController.Instance != null)
            {
                QuitController.Instance.OverridingSceneController = gameObject;
            }
            Helper = new GameHelper();
            UnityThread.initUnityThread();
            Debug.Log("[Game01] Start step: ToggleLoadingOverlay(true)");
            yield return ToggleLoadingOverlay(true);

            Mode = GameMode.Demo;
            if (Common.LoadSceneData != null
                && Common.LoadSceneData.initGameData != null)
            {
                Mode = (GameMode)Common.LoadSceneData.initGameData.gameMode;
            }
            
            //reset all config to default
            Common.gameConfig.Debug = Application.isEditor;
            Common.gameConfig.AutoTest = false;
            

            _waitTime = Helper.GetCommandPhaseDelay(Mode);
            Debug.Log($"[Game01] Start step: Init HUD/Overlay (Mode={Mode})");
            GameHud.Init(this, Helper);
            GameOverlay.Init(this, Helper);
            Debug.Log("[Game01] Start step: InitMap");
            yield return InitMap();
            InitLogData();
            InitLogger();
            InitDebugTools();
            InitConfigs();
            Debug.Log($"[Game01] Start step: Init mode {Mode}");
            ActionLogger.Info($"[INIT_GAME] {Mode} (map {GameTheme.CurrentMap})");
            ShouldRecordGame = !(new List<GameMode>()
            {
                GameMode.Playback,
                GameMode.Campaign,
                GameMode.WaveDefense,
                GameMode.RogueLike
            }.Contains(Mode));

            switch (Mode)
            {
                case GameMode.Playback:
                {
                    Player1 = Common.LoadSceneData?.initGameData?.playbackData?.player1 ?? new Challenger() { id = "Player 1", name = "Player 1" };
                    Player2 = Common.LoadSceneData?.initGameData?.playbackData?.player2 ?? new Challenger() { id = "Player 2", name = "Player 2" };

                    GameHud.RenderPlayers(Player1, Player2);
                    yield return InitPlaybackGame(Common.LoadSceneData?.initGameData?.playbackData?.gameData);
                    break;
                }
                case GameMode.Host:
                case GameMode.Client:
                case GameMode.Watcher:
                {
                    Tracker.Instance?.TrackPVPArenaBattleEvent(EventName.pvpStartMatch.ToString(), Common.gameConfig.Arena, Mode, gameId);
                    Player1 = Common.LoadSceneData?.initGameData?.arenaData?.player1 ?? new Challenger() { id = "Player 1", name = "Player 1" };
                    Player2 = Common.LoadSceneData?.initGameData?.arenaData?.player2 ?? new Challenger() { id = "Player 2", name = "Player 2" };
                    GameHud.RenderPlayers(Player1, Player2);
                    yield return InitArenaGame();
                    MarkInitAll();
                    yield return ToggleLoadingOverlay(false);
                    yield break;
                }

                case GameMode.Tower:
                {
                    Player1 = Challenger.FromUserInfoData(Common.gameConfig.Owner) ?? new Challenger() { id = MyDefaultClientId, name = "Player 1" };
                    var opponent = Common.LoadSceneData?.initGameData?.towerData?.enemyTowerData;
                    Player2 = opponent != null
                        ? new Challenger() { id = opponent.id, name = opponent.name, avatarGame = opponent.avatarGame }
                        : new Challenger() { id = "Bot", name = "Bot" };
                    GameHud.RenderPlayers(Player1, Player2);
                    yield return InitGameTowerCampaign();
                    break;
                }
                case GameMode.Campaign:
                {
                    Player1 = Challenger.FromUserInfoData(Common.gameConfig.Owner) ?? new Challenger() { id = MyDefaultClientId, name = "Player 1" };
                    GameHud.RenderPlayers(Player1);
                    yield return InitGameTowerCampaign();
                    break;
                }
                case GameMode.Tutorial:
                {
                    
                    Player1 = Challenger.FromUserInfoData(Common.gameConfig.Owner) ?? new Challenger() { id = MyDefaultClientId, name = "Player 1" };

                    GameHud.RenderPlayers(Player1);
                    yield return InitGameTutorial();
                    
                    if(GameSettingsController.Instance is not null && GameSettingsController.Instance.gameSettings is not null)
                        GameSettingsController.Instance.gameSettings.IsfirstLogin = false;
                    break;
                }
                case GameMode.WaveDefense:
                {
                    Player1 = Challenger.FromUserInfoData(Common.gameConfig.Owner) ?? new Challenger() { id = MyDefaultClientId, name = "Defender" };

                    GameHud.RenderPlayers(Player1);
                    yield return InitWaveDefenseGame();
                    
                    break;
                }
                case GameMode.RogueLike:
                {
                    Player1 = Challenger.FromUserInfoData(Common.gameConfig.Owner) ?? new Challenger() { id = MyDefaultClientId, name = "Adventurer" };

                    GameHud.RenderPlayers(Player1);
                    yield return InitRougelikeGame();
                    break;
                }
                case GameMode.Simulation:
                {
                    if (Common.LoadSceneData?.initGameData?.simulationData?.pipeline == "debug")
                    {
                       // Application.targetFrameRate = 10;
                        Time.timeScale = 2;
                    }
                    else
                    {
                        //Application.targetFrameRate = 30;
                        Time.timeScale = 1;
                    }
                    
                    Player1 = Common.LoadSceneData?.initGameData?.simulationData?.player1 ?? new Challenger() { id = "Player 1", name = "Player 1" };
                    Player2 = Common.LoadSceneData?.initGameData?.simulationData?.player2
                              ?? new Challenger() { id = "Player 2", name = "ChickenSir69" };

                    GameHud.RenderPlayers(Player1, Player2);
                    yield return InitSimulationGame();
                    break;
                }
                case GameMode.Demo:
                default:
                {
                    Player1 = new Challenger() { name = "Player1" };
                    GameHud.RenderPlayers(Player1);
                    yield return InitDemoGame();
                    break;
                }
            }

            GameTheme.Init(Helper);
            if (Mode != GameMode.Tutorial && battleGuide != null) Destroy(battleGuide);

            GetCardData();
            GetUnitData();

            //clear all battleCell3
            foreach (var item in battleCell3s) item.DestroyInGame();
            battleCell3s.Clear();

            switch (Mode)
            {
                case GameMode.Simulation:
                {

                    if (Common.LoadSceneData?.initGameData?.simulationData?.pipeline == "debug")
                    {
                        GameConfig.ShouldSkipVisual = true;                        
                    }
                    else
                    {
                        GameConfig.ShouldSkipVisual = false;
                    }
                    yield return ToggleLoadingOverlay(false);
                    Common.gameConfig.AutoTest = true;
                    break;
                }
                default:
                {
                    GameConfig.ShouldSkipVisual = false;
                    yield return Helper.Delay(0.5f);
                    yield return ToggleLoadingOverlay(false);

                    switch (Mode)
                    {
                        case GameMode.Playback:
                            MarkInitAll();
                            TryEndAction(GamePhases.BeforeInitPhase);
                            yield break;
                        case GameMode.Tutorial:
                            MarkInitAll();
                            InitGameTutorialEnd();
                            yield break;
                        case GameMode.Watcher:
                            MarkInitAll();
                            yield break;
                    }

                    break;

                }
            }

            //if Mode is host or client set timer else set to infinity time
            Debug.Log("[Game01] Start step: SetPhase(BeforeInitPhase)");
            yield return SetPhase(GamePhases.BeforeInitPhase);
            MarkInitAll();
            Debug.Log($"[Game01] Start step: IsInitAll=true (units={units?.Count ?? 0}, unusedCards={_unusedCards?.Count ?? 0})");
            if (Common.gameConfig.AutoTest)
            {
                GameHud.TryTriggerActionBtn(GamePhases.BeforeInitPhase);
            }
        }

        private void MarkInitAll()
        {
            IsInitAll = true;
            GameResources.Instance?.StartDeferredPreload();
        }


        private IEnumerator InitMap()
        {
            switch (Mode)
            {
                case GameMode.Simulation:
                {
                    yield return InitSimulationMap();
                    break;
                }
                case GameMode.Tutorial:
                {
                    yield return GameTheme.Set(InGameMap.Water1);
                    break;
                }
                case GameMode.WaveDefense:
                {
                    yield return InitWaveDefenseMap();
                    break;
                }
                case GameMode.RogueLike:
                {
                    yield return InitRougelikeMap();
                    break;
                }
                default:
                {
                    yield return GameTheme.Set(InGameMap.Earth1);
                    break;
                }
            }
        }
        /*private IEnumerator InitMap() //Random map
        {
            try
            {
                var maps = System.Enum.GetValues(typeof(InGameMap));
                var randomMap = (InGameMap)maps.GetValue(Random.Range(0, maps.Length));
                yield return GameTheme.Set(randomMap);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error initializing map: {ex.Message}\n{ex.StackTrace}");
                yield return GameTheme.Set(InGameMap.Earth1);
            }
        }*/



        // Update is called once per frame
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8) && !CanTriggerDebugButton)
            {
                ToggleDebugMenu();
            }

            if (isGameOver) return;

            // DEPRECATED: Use debug command instead
            // if (Application.isEditor)
            // {
            //     if (Input.GetKeyDown(KeyCode.T))
            //     {
            //         Common.gameConfig.AutoTest = !Common.gameConfig.AutoTest;
            //         print("AUTO TEST: " + Common.gameConfig.AutoTest);
            //     }
            // }

            var gameConfig = Common.gameConfig;
            if (gameConfig != null && gameConfig.AutoTest)
            {
                TryAutoPlaceCards();
            }
            if (IsSettingSpeed)
            {
                TryUpdateSpeed();
            }
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (Common.gameConfig.getGuideView(1))
            {
                CleanUpDraggingUnitCircle();
                CleanUpBeforeActionPhase();
                // 🤔🤔
                // GameHud.EscButton();
            }
            else
            {
                // battleGuide?.NextAction();
            }

        }


        //==========

        // void OnHIDClick(bool isReadyButton, bool isTimeout)
        // {
        //     
        //     Tracker.TrackActionEvent("Game HID Button Click", new Dictionary<string, object>()
        //     {
        //         {"isReadyButton",isReadyButton},
        //         {"isTimeout",isTimeout}
        //     });
        //
        //     SoundManager.Instance.PlaySfx(SfxClips.Click);
        //     if (isReadyButton)
        //     {
        //         StartCoroutine(InitFirstCommandPhase());
        //         return;
        //     }
        //     
        //     if (GameState != GameState.CommandPhase && !isTimeout) return;
        //     StartActionPhase();
        //
        // }

        /// <summary>
        /// Try end player action on action btn click
        /// </summary>
        private void TryEndAction(GamePhases phase)
        {

            SoundManager.Instance?.PlaySfx(SfxClips.Click);

            // Tracker.TrackActionEvent("Game HID Button Click", new Dictionary<string, object>()
            // {
            //     {"isReadyButton",isReadyButton},
            //     {"isTimeout",isTimeout}
            // });

            if (isGameOver) return;

            switch (phase)
            {
                case GamePhases.BeforeInitPhase:
                {
                    GameHud.StopTimer(false);
                    GameHud.SetPlayerUI(GameHudManager.PlayerUiType.Ready);
                    StartCoroutine(InitFirstCommandPhase());
                    return;
                }
                default:
                {
                    GameHud.StopTimer(false);
                    GameHud.SetPlayerUI(GameHudManager.PlayerUiType.EndTurn);
                    StartActionPhase();
                    return;
                }
            }
        }

    

        public void ShowAstronomyTower(bool isShow, float duration = 0)
        {
            // if (duration == 0)
            // {
            //     astronomyTower.transform.position = new Vector3(astronomyTower.transform.position.x, astronomyTower.transform.position.y, isShow ? 0 : 2);
            // }
            // else astronomyTower.transform.DOMoveZ(isShow ? 0 : 2, duration);
        }


        public void ShowAstronomyLight(float volume, float duration = 0, float delay = 0)
        {
            StartCoroutine(ShowAstronomyLightAnim(volume, duration, delay));
        }

        private IEnumerator ShowAstronomyLightAnim(float volume, float duration = 0, float delay = 0)
        {
            if (delay > 0) yield return Helper.Delay(delay);

            if (duration > 0)
            {

                float remain = 0;
                var startVol = GetAstronomyLightVolume();
                var remainVol = volume - startVol;

                while (remain >= duration)
                {
                    remain += Time.deltaTime;
                    var value = ((remain / duration) * remainVol) + startVol;
                    GetAstronomyLightVolume(value);
                    yield return null;
                }
            }

            GetAstronomyLightVolume(volume);
        }


        private float GetAstronomyLightVolume(float volume = -1)
        {
            if (astronomyLight == null) return 0f;
            var intensities = new List<float> { 1, 0.5f, 0.8f, 0.8f };
            float totalVolume = 0, maxVolume = 0;

            for (var i = 0; i < astronomyLight.transform.childCount && i < intensities.Count; i++)
            {
                var lightObj = astronomyLight.transform.GetChild(i).gameObject.GetComponent<Light>();
                if (lightObj == null) continue;
                if (volume >= 0) lightObj.intensity = intensities[i] * volume;
                totalVolume += lightObj.intensity;
                maxVolume += intensities[i];
            }

            return maxVolume > 0f ? totalVolume / maxVolume : 0f;
        }

        private IEnumerator ToggleLoadingOverlay(bool isShow)
        {
            if (isShow)
            {
                ShowAstronomyTower(false);
                ShowAstronomyLight(0);

                SoundManager.Instance?.StopBgMusic();
                MouseMgr.SetVisible(false);
                // gameHID.game01 = this;
                MouseMgr.SetCursor(0);

                yield return GameOverlay.ToggleLoading(true);

                var delay = 0.5f;
#if UNITY_EDITOR
                delay = 0.1f;
#endif
                yield return Helper.Delay(delay);
            }
            else
            {
                yield return GameOverlay.ToggleLoading(false);
                var delay = 1.5f;
#if UNITY_EDITOR
                delay = 0.1f;
#endif
                yield return Helper.Delay(delay);


                SoundManager.Instance?.PlayBgMusic(BgAudios.Game);
                GameOverlay.ToggleBlur(true, duration: 0);


                delay = 0.5f;
#if UNITY_EDITOR
                delay = 0.1f;
#endif

                yield return Helper.Delay(delay);

                ShowAstronomyTower(true);

                delay = 1.0f;
#if UNITY_EDITOR
                delay = 0.1f;
#endif


                ShowAstronomyLight(1, duration: delay);
                GameOverlay.ToggleBlur(false, duration: delay);

                yield return Helper.Delay(delay);
                MouseMgr.SetVisible(true);
            }

        }

        private void ShowBlurScene(bool isShow)
        {
            if (isShow)
            {
                GameOverlay.ToggleBlur(true, duration: 0.25f);
                ShowAstronomyTower(false);
            }
            else
            {
                GameOverlay.ToggleBlur(false);
                ShowAstronomyTower(true);
            }
        }

        public void TogglePause(bool isPaused)
        {
            if (Mode is not (
                GameMode.Campaign
                or GameMode.Demo
                or GameMode.Playback
                or GameMode.Tutorial
                or GameMode.WaveDefense
                or GameMode.RogueLike
                or GameMode.Simulation)) return;

            IsGamePaused = isPaused;
            if (Mode is GameMode.Simulation) return;
            if (IsGamePaused)
            {
                ActionLogger.Info("[GAME PAUSED]");
                Time.timeScale = 0;
            }
            else
            {
                ActionLogger.Info("[GAME CONTINUED]");
                Time.timeScale = 1;
            }
        }

        public IEnumerator CheckGamePaused()
        {
            while (IsGamePaused)
            {
                yield return null;
            }
        }

        public List<BattleUnit> GetAllyUnits(bool isAliveOnly = false, bool isDeadOnly = false,
            bool includeSubUnits = true)
        {
            return units.FindAll(item =>
            {
                var available = false;
                if (isAliveOnly && isDeadOnly) available = true;
                else if (isAliveOnly && !item.IsDead) available = true;
                else if (isDeadOnly && item.IsFullyDead) available = true;

                if (!includeSubUnits && item.IsSubUnit) available = false;
                return !item.isEnemy && available;
            });
        }

        public List<BattleUnit> GetAllyUnits(BattleUnit unit, bool isAliveOnly = false, bool isDeadOnly = false,
            bool includeSubUnits = true, bool includeCurrentSelf = true)
        {
            return units.FindAll(item =>
            {
                var available = false;
                if (isAliveOnly && isDeadOnly) available = true;
                else if (isAliveOnly && !item.IsDead) available = true;
                else if (isDeadOnly && item.IsFullyDead) available = true;

                if (!includeSubUnits && item.IsSubUnit) available = false;
                if (!includeCurrentSelf && item.UniqueId == unit.UniqueId) available = false;

                return item.isEnemy == unit.isEnemy && available;
            });
        }

        public List<BattleUnit> GetEnemyUnits(BattleUnit unit, bool isAliveOnly = false, bool isDeadOnly = false,
            bool includeSubUnits = true)
        {
            return units.FindAll(item =>
            {
                var available = false;
                if (isAliveOnly && isDeadOnly) available = true;
                else if (isAliveOnly && !item.IsDead) available = true;
                else if (isDeadOnly && item.IsFullyDead) available = true;

                if (!includeSubUnits && item.IsSubUnit) available = false;
                return item.isEnemy != unit.isEnemy && available;
            });
        }

        public List<BattleUnit> GetEnemyUnits(bool isAliveOnly = false, bool isDeadOnly = false,
            bool includeSubUnits = true)
        {
            return units.FindAll(item =>
            {
                var available = false;
                if (isAliveOnly && isDeadOnly) available = true;
                else if (isAliveOnly && !item.IsDead) available = true;
                else if (isDeadOnly && item.IsFullyDead) available = true;

                if (!includeSubUnits && item.IsSubUnit) available = false;
                return item.isEnemy && available;
            });
        }

        public List<BattleCell> GetEnemyCells(bool isAvailableOnly = false)
        {
            return isAvailableOnly
                ? battleCells.FindAll(x => x.IsAvailable && x.location.X > 0)
                : battleCells.FindAll(x => x.location.X > 0);
        }

        public IEnumerator SetPhase(GamePhases phase, bool shouldRunAction = true)
        {
            CurrentPhase = phase;
            switch (phase)
            {
                case GamePhases.BeforeInitPhase:
                case GamePhases.InitPhase:
                {
                    break;
                }
                default:
                {
                    SoundManager.Instance?.PlaySfx(phase == GamePhases.CommandPhase
                        ? SfxClips.CommandPhase
                        : SfxClips.ActionPhase);
                    yield return GameOverlay.SetPhase(phase, turn: CurrentTurn, shouldDisableOverlayCamera: !isGameOver);
                    break;
                }
            }

            if (shouldRunAction) GameHud.SetPhaseAction(phase);
            yield return null;
        }

        private void InitConfigs() {
            InitDraggingConfig();
        }
        
        
        public void SetGameState(GameState state, bool shouldSavePrev = false)
        {
            if (state == GameState) return;
            if (shouldSavePrev) _prevGameState = GameState;
            GameState = state;
        }

        public void ResetGameState()
        {
            if (_prevGameState == null) return;
            SetGameState(_prevGameState.Value);
        }


        private static IEnumerator LoadGameResources(List<BattleUnitData> battleUnitData, List<Dictionary<string, string>> initCardData)
        {
            var initUnitData = battleUnitData.Select(x=> new InitUnitData(){unitId = x.id} ).ToList();
            yield return LoadGameResources(initUnitData, initCardData);
        }
        private static IEnumerator LoadGameResources(List<InitUnitData> initUnitData, List<Dictionary<string, string>> initCardData)
        {
            var unitIds = initUnitData.Select(x => x.unitConfig != null ? x.unitConfig.unitInfo.id : x.unitId).ToList();
            var unitShardIds = new List<string>();
            var terrainShardIds = new List<string>();
            foreach (var item in initCardData)
            {
                unitShardIds.Add(item["uid"]);
                terrainShardIds.Add(item["tid"]);
            }
            
            if (GameResources.Instance == null)
            {
                Debug.LogWarning("[Game01] GameResources.Instance is null; skipping preload.");
                yield break;
            }
            yield return GameResources.Instance.LoadGameResources(unitIds, unitShardIds, terrainShardIds);

            const float timeoutSeconds = 30f;
            var elapsed = 0f;
            while (GameResources.Instance != null && (GameResources.Instance.IsLoading || !GameResources.Instance.IsLoaded))
            {
                if (elapsed >= timeoutSeconds)
                {
                    Debug.LogWarning($"[Game01] Timed out after {timeoutSeconds:0.0}s waiting for GameResources (IsLoading={GameResources.Instance.IsLoading}, IsLoaded={GameResources.Instance.IsLoaded}). Continuing.");
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        [Obsolete]
        public bool TryPlayFirstValidCardForTest()
        {
            if (isGameOver || GameState != GameState.CommandPhase || isPlacing) return false;
            if (_showingCards == null || _showingCards.Count == 0 || battleCells == null || battleCells.Count == 0) return false;

            var candidateCells = battleCells
                .Where(c => c != null && c.gameObject.activeInHierarchy && c.Rune == null)
                .OrderByDescending(c => c.HasValidUnitNotSubUnit)
                .ToList();

            foreach (var card in _showingCards.ToList())
            {
                if (card == null || card.isUsed || !card.gameObject.activeInHierarchy) continue;

                foreach (var cell in candidateCells)
                {
                    if (!CanPlaceOnCell(card, cell, card.isEnemyCard)) continue;
                    _lastClosestCell = cell;
                    OnCardEndDrag(card, Vector3.zero, true);
                    return true;
                }
            }

            return false;
        }

        public void TriggerEndTurnForTest()
        {
            if (isGameOver) return;

            if (CurrentPhase == GamePhases.BeforeInitPhase)
            {
                LockDragUnitCircle();
                TryEndAction(GamePhases.BeforeInitPhase);
                return;
            }

            if (GameState == GameState.CommandPhase && !IsInActionPhase)
            {
                TryEndAction(GamePhases.CommandPhase);
            }
        }

        public string GetBattleSnapshotJson()
        {
            var snapshot = new
            {
                isInitAll = IsInitAll,
                isGameOver = isGameOver,
                currentTurn = CurrentTurn,
                currentPhase = CurrentPhase.ToString(),
                gameState = GameState.ToString(),
                mode = Mode.ToString(),
                unitCount = units?.Count ?? 0,
                allyUnits = units == null ? 0 : GetAllyUnits(isAliveOnly: true, includeSubUnits: true).Count,
                enemyUnits = units == null ? 0 : GetEnemyUnits(isAliveOnly: true, includeSubUnits: true).Count,
                handCardCount = _showingCards?.Count ?? 0,
                unusedCardCount = _unusedCards?.Count ?? 0,
                usedCardCount = _usedCards?.Count ?? 0,
                enemyHandCardCount = _showingCards2?.Count ?? 0,
                enemyPlacedCardCount = _gamePlacedCard?.Count(c => c != null && c.isEnemyCard) ?? 0,
                actionStepCount = _actionSteps?.Count ?? 0,
                isInActionPhase = IsInActionPhase,
                isOpponentReady = _isOpponentReady,
                hasActiveDialogue = _currentDialog != null && _currentDialog.gameObject.activeInHierarchy,
                isReadyForInput = IsInitAll && !isGameOver && (CurrentPhase == GamePhases.BeforeInitPhase || (GameState == GameState.CommandPhase && !IsInActionPhase && !isPlacing)),
                gameEndActive = ActiveGameEndScene != null && ActiveGameEndScene.gameObject.activeInHierarchy,
                gameEndBoxVisible = ActiveGameEndScene != null &&
                                    ((ActiveGameEndScene.victoryBox != null && ActiveGameEndScene.victoryBox.activeInHierarchy) ||
                                     (ActiveGameEndScene.deafeatBox != null && ActiveGameEndScene.deafeatBox.activeInHierarchy)),
                gameEndResult = ActiveGameEndScene?.Result ?? string.Empty,
                blockedNetworkCount = NetworkGuard.Default.BlockedCount
            };

            return JsonConvert.SerializeObject(snapshot);
        }
    }
}
