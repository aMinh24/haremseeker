using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Game.Core;
using Game.Core.Replay;
using Game.Core.Run;
using HaremSeeker.View3D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-08 Battle HUD wired directly to Game.Core.BattleSession:
    /// Pre-battle Deploy & Ready -> Live Drag-Drop Card Targeting (Unit or Hex) with Preview & Cancel ->
    /// Draw/Discard Pile Viewer -> Real Turn/Intent/Status/Tower Loop -> UI-09 Result Modal.
    /// </summary>
    public class BattleHudController : MonoBehaviour
    {
        [Header("Top & Status")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMPro.TextMeshProUGUI turnPillText;
        [SerializeField] private TMPro.TextMeshProUGUI towerText;
        [SerializeField] private UnityEngine.UI.Button towerButton;
        [SerializeField] private TMPro.TextMeshProUGUI combatLogText;
        [SerializeField] private UnityEngine.UI.Button speedButton;
        [SerializeField] private TMPro.TextMeshProUGUI speedLabel;
        [SerializeField] private UnityEngine.UI.Button skipButton;
        [SerializeField] private UnityEngine.UI.Button cutsceneButton;
        [SerializeField] private TMPro.TextMeshProUGUI cutsceneLabel;
        [SerializeField] private UnityEngine.UI.Button perfButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button endTurnButton;
        [SerializeField] private CanvasGroup skillBannerGroup;
        [SerializeField] private TMPro.TextMeshProUGUI skillBannerText;

        [Header("Deploy & Replay Bars")]
        [SerializeField] private GameObject deployBarRoot;
        [SerializeField] private TMPro.TextMeshProUGUI deployHintText;
        [SerializeField] private UnityEngine.UI.Button readyButton;
        [SerializeField] private UnityEngine.UI.Button resetDeployButton;
        [SerializeField] private UnityEngine.UI.Button swapHeroButton;
        [SerializeField] private GameObject replayBarRoot;
        [SerializeField] private TMPro.TextMeshProUGUI replayStatusText;
        [SerializeField] private UnityEngine.UI.Button replayStepButton;
        [SerializeField] private UnityEngine.UI.Button replayAutoButton;
        [SerializeField] private TMPro.TextMeshProUGUI replayAutoLabel;
        [SerializeField] private UnityEngine.UI.Button replayToEndButton;
        [SerializeField] private UnityEngine.UI.Button replayRestartButton;
        [SerializeField] private UnityEngine.UI.Button replayExitButton;

        [Header("Deck & Energy")]
        [SerializeField] private TMPro.TextMeshProUGUI energyText;
        [SerializeField] private UnityEngine.UI.Image energyOrb;
        [SerializeField] private UnityEngine.UI.Button deckButton;
        [SerializeField] private TMPro.TextMeshProUGUI deckCountText;
        [SerializeField] private UnityEngine.UI.Button discardButton;
        [SerializeField] private TMPro.TextMeshProUGUI discardCountText;
        [SerializeField] private RectTransform bottomDockRect;
        [SerializeField] private GameObject dragPreviewRoot;
        [SerializeField] private TMPro.TextMeshProUGUI dragPreviewText;
        [SerializeField] private UnityEngine.UI.Image dragPreviewBg;
        [SerializeField] private DualCardView[] handCards = new DualCardView[4];

        [Header("Enemy HUDs (3)")]
        [SerializeField] private GameObject[] enemyHudRoots = new GameObject[3];
        [SerializeField] private RectTransform[] enemyBadgeRects = new RectTransform[3];
        [SerializeField] private UnityEngine.UI.Button[] enemyBadgeButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyBadgeHighlights = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyHpTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyIntentTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyIntentIcons = new UnityEngine.UI.Image[3];
        [SerializeField] private GameObject[] enemyBlockRoots = new GameObject[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyBlockTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private GameObject[] enemyStatusRoots = new GameObject[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyStatusTexts = new TMPro.TextMeshProUGUI[3];

        [Header("Ally HUDs (4: 3 Heroes + 1 SubUnit)")]
        [SerializeField] private GameObject[] allyHudRoots = new GameObject[4];
        [SerializeField] private RectTransform[] allyBadgeRects = new RectTransform[4];
        [SerializeField] private UnityEngine.UI.Button[] allyBadgeButtons = new UnityEngine.UI.Button[4];
        [SerializeField] private UnityEngine.UI.Image[] allyBadgeHighlights = new UnityEngine.UI.Image[4];
        [SerializeField] private UnityEngine.UI.Image[] allyHpFills = new UnityEngine.UI.Image[4];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyHpTexts = new TMPro.TextMeshProUGUI[4];
        [SerializeField] private GameObject[] allyBlockRoots = new GameObject[4];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyBlockTexts = new TMPro.TextMeshProUGUI[4];
        [SerializeField] private GameObject[] allyStatusRoots = new GameObject[4];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyStatusTexts = new TMPro.TextMeshProUGUI[4];

        [Header("Inspect Tooltip")]
        [SerializeField] private BattleInspectTooltip inspectTooltip;

        [Header("Pile Viewer & Card Detail Modals")]
        [SerializeField] private GameObject pileModalRoot;
        [SerializeField] private TMPro.TextMeshProUGUI pileTitleText;
        [SerializeField] private TMPro.TextMeshProUGUI pileEmptyText;
        [SerializeField] private UnityEngine.UI.Button pileCloseButton;
        [SerializeField] private RectTransform pileGridContent;
        [SerializeField] private DualCardView[] pileCardPool = new DualCardView[12];
        [SerializeField] private GameObject cardDetailRoot;
        [SerializeField] private DualCardView cardDetailView;
        [SerializeField] private UnityEngine.UI.Button cardDetailCloseButton;
        [SerializeField] private TMPro.TextMeshProUGUI cardDetailUhName;
        [SerializeField] private TMPro.TextMeshProUGUI cardDetailUhDesc;
        [SerializeField] private TMPro.TextMeshProUGUI cardDetailThName;
        [SerializeField] private TMPro.TextMeshProUGUI cardDetailThDesc;
        [SerializeField] private CanvasGroup logPillGroup;

        private UINavigationController _nav;
        private GrayboxBackdropRig _rig;
        private IBattleSession _session;
        private RecordedBattleSession _recordedSession;
        private BattleReplayPlayer _replayPlayer;
        private BattleReplayPlayer _pendingReplayPlayer;
        private bool _isReplayMode;
        private bool _replayAutoPlay;
        private float _replayAutoTimer;
        private BattleStateSnapshot _lastSnapshot;
        private DeploymentSlot[] _deploySlots = new DeploymentSlot[3];
        private string _selectedDeployHeroId;
        private bool _isDeployPhase = true;
        private bool _isResultShown;
        private int _cardsPlayedCount;
        private int _speedIdx;
        private bool _cutsceneOn = true;
        private ulong _seedCounter = 20261220UL;

        // Track Draw & Discard cards matching BattleSession deterministic state
        private readonly Dictionary<string, CardInstanceSnapshot> _allDeckInstances = new Dictionary<string, CardInstanceSnapshot>(StringComparer.Ordinal);
        private readonly List<CardInstanceSnapshot> _trackedDrawPile = new List<CardInstanceSnapshot>();
        private readonly List<CardInstanceSnapshot> _trackedDiscardPile = new List<CardInstanceSnapshot>();
        private int _processedLogCount;
        private float _logHideTimer;
        private float _skillBannerTimer;
        private RectTransform _screenRootRect;
        private float _lastLayoutWidth = -1f;
        private IReadOnlyList<DualPurposeCardDefinition> _overrideDeck;
        private RunEncounterDefinition _deployEncounter;
        private bool _boardPointerDown;
        private float _boardPointerDownTime;
        private bool _boardHoldFired;
        private Vector2 _boardPointerDownPos;

        // Drag state
        private DualCardView _draggingCard;
        private int _draggingSlotIndex = -1;
        private Transform _draggingOriginalParent;
        private readonly HashSet<HexCoord> _validDragCoords = new HashSet<HexCoord>();
        private readonly Dictionary<HexCoord, CardPlayResult> _validDragResults = new Dictionary<HexCoord, CardPlayResult>();
        private HexCoord? _hoveredCoord;
        private bool _hoveredValid;

        public BattleSession Session => _recordedSession != null
            ? _recordedSession.InnerSession as BattleSession
            : _session as BattleSession;
        public IBattleSession ActiveSession => _session;
        public RecordedBattleSession RecordedSession => _recordedSession;
        public BattleReplayPlayer ReplayPlayer => _replayPlayer;
        public bool IsReplayMode => _isReplayMode;
        public bool IsReplayAutoPlaying => _replayAutoPlay;
        public int SpeedMultiplier => _speedIdx == 0 ? 1 : 2;
        public float CurrentSpeedScale => _speedIdx == 0 ? 1f : 2f;
        public bool IsCutsceneEnabled => _cutsceneOn;
        public bool IsDeployPhase => _isDeployPhase;
        public bool IsResultShown => _isResultShown;
        public IReadOnlyList<DeploymentSlot> PendingDeployments => _deploySlots;
        public IReadOnlyList<CardInstanceSnapshot> TrackedDrawPile => _trackedDrawPile;
        public IReadOnlyList<CardInstanceSnapshot> TrackedDiscardPile => _trackedDiscardPile;
        public bool IsPileModalOpen => pileModalRoot != null && pileModalRoot.activeSelf;
        public bool IsInspectTooltipOpen => inspectTooltip != null && inspectTooltip.IsOpen;

        public void WireHs05Refs(
            UnityEngine.UI.Button twrBtn,
            UnityEngine.UI.Button swpHeroBtn,
            CanvasGroup sklBannerGrp,
            TMPro.TextMeshProUGUI sklBannerTxt,
            UnityEngine.UI.Button[] eBtns,
            GameObject[] eStatRoots,
            GameObject[] aRoots,
            GameObject[] aStatRoots,
            BattleInspectTooltip tooltip)
        {
            towerButton = twrBtn;
            swapHeroButton = swpHeroBtn;
            skillBannerGroup = sklBannerGrp;
            skillBannerText = sklBannerTxt;
            enemyBadgeButtons = eBtns;
            enemyStatusRoots = eStatRoots;
            allyHudRoots = aRoots;
            allyStatusRoots = aStatRoots;
            inspectTooltip = tooltip;
        }

        public void WireHs06Refs(
            UnityEngine.UI.Button skpBtn,
            GameObject repBarRoot,
            TMPro.TextMeshProUGUI repStatusTxt,
            UnityEngine.UI.Button repStepBtn,
            UnityEngine.UI.Button repAutoBtn,
            TMPro.TextMeshProUGUI repAutoLbl,
            UnityEngine.UI.Button repEndBtn,
            UnityEngine.UI.Button repRestartBtn,
            UnityEngine.UI.Button repExitBtn)
        {
            skipButton = skpBtn;
            replayBarRoot = repBarRoot;
            replayStatusText = repStatusTxt;
            replayStepButton = repStepBtn;
            replayAutoButton = repAutoBtn;
            replayAutoLabel = repAutoLbl;
            replayToEndButton = repEndBtn;
            replayRestartButton = repRestartBtn;
            replayExitButton = repExitBtn;
        }

        public void WireRefs(
            CanvasGroup cg, TMPro.TextMeshProUGUI turnPill, TMPro.TextMeshProUGUI towerTxt, TMPro.TextMeshProUGUI logTxt,
            UnityEngine.UI.Button spdBtn, TMPro.TextMeshProUGUI spdLbl,
            UnityEngine.UI.Button csBtn, TMPro.TextMeshProUGUI csLbl,
            UnityEngine.UI.Button pBtn, UnityEngine.UI.Button sBtn, UnityEngine.UI.Button endBtn,
            GameObject depBar, TMPro.TextMeshProUGUI depHint, UnityEngine.UI.Button readyBtn, UnityEngine.UI.Button resetDepBtn,
            TMPro.TextMeshProUGUI eTxt, UnityEngine.UI.Image eOrb,
            UnityEngine.UI.Button dBtn, TMPro.TextMeshProUGUI dCnt, UnityEngine.UI.Button discBtn, TMPro.TextMeshProUGUI discCnt,
            RectTransform dockRt, GameObject dragPrevRoot, TMPro.TextMeshProUGUI dragPrevTxt, UnityEngine.UI.Image dragPrevBg,
            DualCardView[] cards,
            GameObject[] eRoots, RectTransform[] eRects, UnityEngine.UI.Image[] eHighs,
            UnityEngine.UI.Image[] eFills, TMPro.TextMeshProUGUI[] eHpTxts, TMPro.TextMeshProUGUI[] eIntTxts, UnityEngine.UI.Image[] eIntIcons,
            GameObject[] eBlkRoots, TMPro.TextMeshProUGUI[] eBlkTxts, TMPro.TextMeshProUGUI[] eStatTxts,
            RectTransform[] aRects, UnityEngine.UI.Button[] aBtns, UnityEngine.UI.Image[] aHighs,
            UnityEngine.UI.Image[] aFills, TMPro.TextMeshProUGUI[] aHpTxts,
            GameObject[] aBlkRoots, TMPro.TextMeshProUGUI[] aBlkTxts, TMPro.TextMeshProUGUI[] aStatTxts,
            GameObject pModalRoot, TMPro.TextMeshProUGUI pTitle, TMPro.TextMeshProUGUI pEmpty,
            UnityEngine.UI.Button pCloseBtn, RectTransform pGrid, DualCardView[] pPool,
            GameObject cDetRoot = null, DualCardView cDetView = null, UnityEngine.UI.Button cDetClose = null,
            CanvasGroup logGrp = null,
            TMPro.TextMeshProUGUI detUhName = null, TMPro.TextMeshProUGUI detUhDesc = null,
            TMPro.TextMeshProUGUI detThName = null, TMPro.TextMeshProUGUI detThDesc = null)
        {
            canvasGroup = cg;
            turnPillText = turnPill;
            towerText = towerTxt;
            combatLogText = logTxt;
            speedButton = spdBtn;
            speedLabel = spdLbl;
            cutsceneButton = csBtn;
            cutsceneLabel = csLbl;
            perfButton = pBtn;
            settingsButton = sBtn;
            endTurnButton = endBtn;

            deployBarRoot = depBar;
            deployHintText = depHint;
            readyButton = readyBtn;
            resetDeployButton = resetDepBtn;

            energyText = eTxt;
            energyOrb = eOrb;
            deckButton = dBtn;
            deckCountText = dCnt;
            discardButton = discBtn;
            discardCountText = discCnt;
            bottomDockRect = dockRt;
            dragPreviewRoot = dragPrevRoot;
            dragPreviewText = dragPrevTxt;
            dragPreviewBg = dragPrevBg;
            handCards = cards;

            enemyHudRoots = eRoots;
            enemyBadgeRects = eRects;
            enemyBadgeHighlights = eHighs;
            enemyHpFills = eFills;
            enemyHpTexts = eHpTxts;
            enemyIntentTexts = eIntTxts;
            enemyIntentIcons = eIntIcons;
            enemyBlockRoots = eBlkRoots;
            enemyBlockTexts = eBlkTxts;
            enemyStatusTexts = eStatTxts;

            allyBadgeRects = aRects;
            allyBadgeButtons = aBtns;
            allyBadgeHighlights = aHighs;
            allyHpFills = aFills;
            allyHpTexts = aHpTxts;
            allyBlockRoots = aBlkRoots;
            allyBlockTexts = aBlkTxts;
            allyStatusTexts = aStatTxts;

            pileModalRoot = pModalRoot;
            pileTitleText = pTitle;
            pileEmptyText = pEmpty;
            pileCloseButton = pCloseBtn;
            pileGridContent = pGrid;
            pileCardPool = pPool;
            cardDetailRoot = cDetRoot;
            cardDetailView = cDetView;
            cardDetailCloseButton = cDetClose;
            cardDetailUhName = detUhName;
            cardDetailUhDesc = detUhDesc;
            cardDetailThName = detThName;
            cardDetailThDesc = detThDesc;
            logPillGroup = logGrp;
        }

        public void Initialize(UINavigationController nav, GrayboxBackdropRig rig)
        {
            DOTween.SetTweensCapacity(1280, 256);
            _nav = nav;
            _rig = rig;
            BindBtn(endTurnButton, OnEndTurn);
            BindBtn(readyButton, ConfirmDeployAndStart);
            BindBtn(resetDeployButton, ResetDeployPositions);
            BindBtn(swapHeroButton, SwapSelectedDeployHero);
            BindBtn(towerButton, InspectTower);
            BindBtn(deckButton, () => OpenPileViewer(true));
            BindBtn(discardButton, () => OpenPileViewer(false));
            BindBtn(pileCloseButton, ClosePileViewer);
            BindBtn(cardDetailCloseButton, CloseCardDetail);
            BindBtn(speedButton, OnToggleSpeed);
            BindBtn(skipButton, OnSkip);
            BindBtn(cutsceneButton, OnToggleCutscene);
            BindBtn(perfButton, () => _nav?.TogglePerfHud());
            BindBtn(settingsButton, () => _nav?.OpenSettingsModal());
            BindBtn(replayStepButton, () => StepReplayForward());
            BindBtn(replayAutoButton, ToggleReplayAutoPlay);
            BindBtn(replayToEndButton, () => PlayReplayToEnd());
            BindBtn(replayRestartButton, RestartReplay);
            BindBtn(replayExitButton, ExitReplay);

            if (allyBadgeButtons != null)
            {
                for (int i = 0; i < allyBadgeButtons.Length; i++)
                {
                    int idx = i;
                    if (allyBadgeButtons[i] != null)
                    {
                        allyBadgeButtons[i].onClick.RemoveAllListeners();
                        allyBadgeButtons[i].onClick.AddListener(() => OnAllyBadgeClicked(idx));
                        var pt = allyBadgeButtons[i].GetComponent<BattleBadgePointerTarget>();
                        if (pt != null) pt.Bind(() => InspectAllySlot(idx));
                    }
                }
            }

            if (enemyBadgeButtons != null)
            {
                for (int i = 0; i < enemyBadgeButtons.Length; i++)
                {
                    int idx = i;
                    if (enemyBadgeButtons[i] != null)
                    {
                        enemyBadgeButtons[i].onClick.RemoveAllListeners();
                        enemyBadgeButtons[i].onClick.AddListener(() => InspectEnemySlot(idx));
                        var pt = enemyBadgeButtons[i].GetComponent<BattleBadgePointerTarget>();
                        if (pt != null) pt.Bind(() => InspectEnemySlot(idx));
                    }
                }
            }

            inspectTooltip?.Initialize();
            if (replayBarRoot != null) replayBarRoot.SetActive(false);
            if (pileModalRoot != null) pileModalRoot.SetActive(false);
            if (cardDetailRoot != null) cardDetailRoot.SetActive(false);
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);
            if (logPillGroup != null) { logPillGroup.alpha = 0f; logPillGroup.gameObject.SetActive(false); }
            if (skillBannerGroup != null) { skillBannerGroup.alpha = 0f; skillBannerGroup.gameObject.SetActive(false); }
            _screenRootRect = transform as RectTransform;
        }

        public void PrepareReplay(BattleReplayPlayer player)
        {
            _pendingReplayPlayer = player;
        }

        public void ClearPendingReplay()
        {
            _pendingReplayPlayer = null;
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.25f);
            if (_pendingReplayPlayer != null)
            {
                BattleReplayPlayer player = _pendingReplayPlayer;
                _pendingReplayPlayer = null;
                EnterReplayMode(player);
            }
            else
            {
                EnterDeployPhase();
            }
        }

        public void Hide()
        {
            _replayAutoPlay = false;
            CancelActiveDrag();
            ClosePileViewer();
            CloseCardDetail();
            CloseInspectTooltip();
            UITweenHelper.FadeOutPanel(canvasGroup, 0.16f);
        }

        private void Update()
        {
            if (canvasGroup == null || !canvasGroup.gameObject.activeInHierarchy || canvasGroup.alpha < 0.5f) return;

            if (_logHideTimer > 0f && logPillGroup != null && logPillGroup.gameObject.activeSelf)
            {
                _logHideTimer -= Time.unscaledDeltaTime;
                if (_logHideTimer <= 0f)
                {
                    logPillGroup.DOFade(0f, 0.25f).SetUpdate(true).OnComplete(() =>
                    {
                        if (logPillGroup != null) logPillGroup.gameObject.SetActive(false);
                    });
                }
            }

            if (_skillBannerTimer > 0f && skillBannerGroup != null && skillBannerGroup.gameObject.activeSelf)
            {
                _skillBannerTimer -= Time.unscaledDeltaTime;
                if (_skillBannerTimer <= 0f)
                {
                    skillBannerGroup.DOFade(0f, 0.25f).SetUpdate(true).OnComplete(() =>
                    {
                        if (skillBannerGroup != null) skillBannerGroup.gameObject.SetActive(false);
                    });
                }
            }

            if (IsPileModalOpen || IsInspectTooltipOpen || (cardDetailRoot != null && cardDetailRoot.activeSelf))
                return;

            if (_isReplayMode && _replayAutoPlay && !_isResultShown)
            {
                bool settingsPaused = _nav != null && _nav.Overlays != null && _nav.Overlays.IsSettingsOpen;
                if (!settingsPaused)
                {
                    _replayAutoTimer += Time.unscaledDeltaTime * CurrentSpeedScale;
                    if (_replayAutoTimer >= 0.7f)
                    {
                        _replayAutoTimer = 0f;
                        StepReplayForward();
                    }
                }
            }

            if (_draggingCard != null) return;

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                _boardPointerDown = true;
                _boardHoldFired = false;
                _boardPointerDownTime = Time.unscaledTime;
                _boardPointerDownPos = pointer.position.ReadValue();

                if (_isDeployPhase)
                {
                    _boardPointerDown = false;
                    TryRayBoardHit(_boardPointerDownPos, true);
                }
            }
            else if (_boardPointerDown && !_isDeployPhase)
            {
                Vector2 curPos = pointer.position.ReadValue();
                if ((curPos - _boardPointerDownPos).sqrMagnitude > 400f)
                {
                    _boardPointerDown = false;
                }
                else if (pointer.press.isPressed && !_boardHoldFired && Time.unscaledTime - _boardPointerDownTime >= 0.34f)
                {
                    _boardHoldFired = true;
                    _boardPointerDown = false;
                    TryRayBoardHit(curPos, false);
                }
                else if (pointer.press.wasReleasedThisFrame)
                {
                    _boardPointerDown = false;
                    if (!_boardHoldFired)
                        TryRayBoardHit(curPos, false);
                }
            }
        }

        private void TryRayBoardHit(Vector2 screenPos, bool deployMode)
        {
            Camera cam = Camera.main;
            if (cam == null || _rig == null) return;
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (!_rig.TryGetBoardRayHit(ray, out HexCoord coord, out string hitUnitId, out bool hitTower))
                return;

            if (hitTower)
            {
                InspectTower();
                return;
            }

            if (deployMode)
            {
                if (!string.IsNullOrEmpty(hitUnitId) && !hitUnitId.StartsWith("HERO_", StringComparison.Ordinal))
                {
                    InspectEnemyUnit(hitUnitId);
                    return;
                }
                HandleDeployBoardClick(coord, hitUnitId);
                return;
            }

            if (!string.IsNullOrEmpty(hitUnitId))
                InspectUnit(hitUnitId);
            else
                InspectHex(coord);
        }

        private void LateUpdate()
        {
            if (canvasGroup == null || !canvasGroup.gameObject.activeInHierarchy || canvasGroup.alpha < 0.5f) return;
            if (_screenRootRect == null) _screenRootRect = transform as RectTransform;
            if (_screenRootRect != null && !_isDeployPhase && _lastSnapshot != null &&
                _lastLayoutWidth > 0f && Mathf.Abs(_screenRootRect.rect.width - _lastLayoutWidth) > 2f)
            {
                RefreshHandCards(_lastSnapshot, false);
            }
            UpdateFloatingUnitBadges();
        }

        private void UpdateFloatingUnitBadges()
        {
            Camera cam = Camera.main;
            if (cam == null || _rig == null) return;
            if (_screenRootRect == null) _screenRootRect = transform as RectTransform;
            if (_screenRootRect == null) return;

            Rect r = _screenRootRect.rect;
            float halfW = r.width * 0.5f;
            float halfH = r.height * 0.5f;
            float minX = -halfW + 132f;
            float maxX = halfW - 132f;
            float enemyMinY = 60f;
            float enemyMaxY = halfH - 168f;
            float allyMinY = -halfH + 478f;
            float allyMaxY = -42f;

            // Project Enemy badges cleanly above enemy heads
            IReadOnlyList<EnemyDeploymentSlot> defEnemies = GetDeployEnemySlots();
            var eTargets = new Vector2[3];
            var eTops = new float[3];
            var eBots = new float[3];
            var eActive = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                string uid = null;
                bool hasStatus = false;
                if (_session != null && _lastSnapshot != null && i < _lastSnapshot.Enemies.Count)
                {
                    if (!_lastSnapshot.Enemies[i].IsAlive) continue;
                    uid = _lastSnapshot.Enemies[i].UnitId;
                    hasStatus = !string.IsNullOrEmpty(FormatStatuses(_lastSnapshot.Enemies[i].Statuses));
                }
                else if (_isDeployPhase && i < defEnemies.Count)
                {
                    uid = defEnemies[i].EnemyId;
                }

                if (string.IsNullOrEmpty(uid) || enemyBadgeRects == null || i >= enemyBadgeRects.Length || enemyBadgeRects[i] == null) continue;
                if (_rig.TryGetUnitWorldAnchors(uid, out _, out Vector3 headWorld))
                {
                    Vector3 sp = cam.WorldToScreenPoint(headWorld + new Vector3(0f, 0.72f, 0f));
                    if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_screenRootRect, sp, null, out Vector2 local))
                    {
                        eTops[i] = 66f;
                        eBots[i] = hasStatus ? -64f : -24f;
                        eTargets[i] = new Vector2(Mathf.Clamp(local.x, minX, maxX), Mathf.Clamp(local.y, enemyMinY - eBots[i], enemyMaxY - eTops[i]));
                        eActive[i] = true;
                    }
                }
            }
            ResolveBadgeOverlap(eTargets, eTops, eBots, eActive, 268f, 10f, enemyMinY, enemyMaxY, minX, maxX);
            for (int i = 0; i < 3; i++)
                if (eActive[i] && enemyBadgeRects[i] != null)
                    enemyBadgeRects[i].anchoredPosition = eTargets[i];

            // Project Ally badges cleanly below hero feet (up to 4: 3 main Heroes + 1 optional SubUnit)
            int allyCap = allyBadgeRects != null ? Mathf.Min(4, allyBadgeRects.Length) : 0;
            var aTargets = new Vector2[allyCap];
            var aTops = new float[allyCap];
            var aBots = new float[allyCap];
            var aActive = new bool[allyCap];
            for (int i = 0; i < allyCap; i++)
            {
                string uid = null;
                bool hasStatus = false;
                if (_session != null && _lastSnapshot != null && i < _lastSnapshot.Allies.Count)
                {
                    if (i >= 3 && !_lastSnapshot.Allies[i].IsAlive) continue;
                    uid = _lastSnapshot.Allies[i].UnitId;
                    hasStatus = _lastSnapshot.Allies[i].IsAlive && !string.IsNullOrEmpty(FormatStatuses(_lastSnapshot.Allies[i].Statuses));
                }
                else if (_isDeployPhase && _deploySlots != null && i < _deploySlots.Length)
                {
                    uid = _deploySlots[i].HeroId;
                }
                if (string.IsNullOrEmpty(uid) || allyBadgeRects[i] == null) continue;
                if (_rig.TryGetUnitWorldAnchors(uid, out Vector3 feetWorld, out _))
                {
                    Vector3 sp = cam.WorldToScreenPoint(feetWorld + new Vector3(0f, -0.02f, -0.40f));
                    if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_screenRootRect, sp, null, out Vector2 local))
                    {
                        aTops[i] = 46f;
                        aBots[i] = hasStatus ? -42f : 0f;
                        aTargets[i] = new Vector2(Mathf.Clamp(local.x, minX, maxX), Mathf.Clamp(local.y, allyMinY - aBots[i], allyMaxY - aTops[i]));
                        aActive[i] = true;
                    }
                }
            }
            ResolveBadgeOverlap(aTargets, aTops, aBots, aActive, 268f, 12f, allyMinY, allyMaxY, minX, maxX);
            for (int i = 0; i < allyCap; i++)
                if (aActive[i] && allyBadgeRects[i] != null)
                    allyBadgeRects[i].anchoredPosition = aTargets[i];
        }

        private static void ResolveBadgeOverlap(
            Vector2[] pts, float[] tops, float[] bots, bool[] active,
            float minDx, float padY, float minY, float maxY, float minX, float maxX)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                for (int i = 0; i < pts.Length; i++)
                {
                    if (!active[i]) continue;
                    for (int j = i + 1; j < pts.Length; j++)
                    {
                        if (!active[j]) continue;
                        float dx = pts[j].x - pts[i].x;
                        if (Mathf.Abs(dx) >= minDx) continue;

                        float topI = pts[i].y + tops[i];
                        float botI = pts[i].y + bots[i];
                        float topJ = pts[j].y + tops[j];
                        float botJ = pts[j].y + bots[j];
                        float overlapY = Mathf.Min(topI, topJ) - Mathf.Max(botI, botJ) + padY;
                        if (overlapY <= 0f) continue;

                        bool jAbove = pts[j].y >= pts[i].y;
                        float halfPush = overlapY * 0.55f;
                        if (jAbove)
                        {
                            pts[i].y -= halfPush;
                            pts[j].y += halfPush;
                        }
                        else
                        {
                            pts[i].y += halfPush;
                            pts[j].y -= halfPush;
                        }

                        // Clamp and push the un-clamped partner if one hit a wall
                        pts[i].y = Mathf.Clamp(pts[i].y, minY - bots[i], maxY - tops[i]);
                        pts[j].y = Mathf.Clamp(pts[j].y, minY - bots[j], maxY - tops[j]);

                        float overlapAfter = Mathf.Min(pts[i].y + tops[i], pts[j].y + tops[j]) - Mathf.Max(pts[i].y + bots[i], pts[j].y + bots[j]) + padY;
                        if (overlapAfter > 0.5f)
                        {
                            float pushX = (dx >= 0f ? 1f : -1f) * (minDx - Mathf.Abs(dx)) * 0.55f;
                            pts[i].x = Mathf.Clamp(pts[i].x - pushX, minX, maxX);
                            pts[j].x = Mathf.Clamp(pts[j].x + pushX, minX, maxX);
                        }
                    }
                }
            }
        }

        private void DetachActiveSessionLogs()
        {
            if (_session != null)
            {
                _session.LogsAppended -= OnSessionLogsAppended;
            }
        }

        private void InitializeTrackedDeckPiles(IReadOnlyList<DualPurposeCardDefinition> deckDefs)
        {
            _allDeckInstances.Clear();
            _trackedDrawPile.Clear();
            _trackedDiscardPile.Clear();
            if (deckDefs == null) return;

            for (int i = 0; i < deckDefs.Count; i++)
            {
                DualPurposeCardDefinition def = deckDefs[i];
                if (def == null) continue;
                string instId = $"CI_{i + 1:D3}_{def.CardId}";
                var snap = new CardInstanceSnapshot(new CardInstance(instId, def));
                _allDeckInstances[instId] = snap;
                _trackedDrawPile.Add(snap);
            }
        }

        private IReadOnlyList<EnemyDeploymentSlot> GetDeployEnemySlots()
        {
            if (_deployEncounter != null && _deployEncounter.EnemyDeployments != null && _deployEncounter.EnemyDeployments.Count > 0)
                return _deployEncounter.EnemyDeployments;
            return EnemyCatalog.CreateQuickMatchSlots();
        }

        private IReadOnlyDictionary<string, EnemyDefinition> GetActiveEnemyCatalog()
        {
            if (_deployEncounter != null && _deployEncounter.EnemyCatalog != null)
                return _deployEncounter.EnemyCatalog;
            return EnemyCatalog.ById;
        }

        public void EnterDeployPhase()
        {
            DetachActiveSessionLogs();
            _session = null;
            _recordedSession = null;
            _replayPlayer = null;
            _isReplayMode = false;
            _replayAutoPlay = false;
            _replayAutoTimer = 0f;
            _lastSnapshot = null;
            _isDeployPhase = true;
            _isResultShown = false;
            _cardsPlayedCount = 0;
            _allDeckInstances.Clear();
            _trackedDrawPile.Clear();
            _trackedDiscardPile.Clear();
            _processedLogCount = 0;
            ClosePileViewer();
            CloseInspectTooltip();
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);
            if (replayBarRoot != null) replayBarRoot.SetActive(false);
            if (skillBannerGroup != null) { skillBannerGroup.alpha = 0f; skillBannerGroup.gameObject.SetActive(false); }

            bool isRun = _nav != null && _nav.IsRunBattleActive && _nav.RunController != null;
            _deployEncounter = null;
            if (isRun)
            {
                RunStateSnapshot runSnap = _nav.RunController.GetSnapshot();
                if (runSnap != null && runSnap.ActiveNodeIndex >= 0 && runSnap.ActiveNodeIndex < runSnap.Nodes.Count)
                    _deployEncounter = runSnap.Nodes[runSnap.ActiveNodeIndex].Encounter;

                if (runSnap != null && runSnap.Squad != null && runSnap.Squad.Count > 0)
                {
                    _deploySlots = new DeploymentSlot[runSnap.Squad.Count];
                    _selectedDeployHeroId = runSnap.Squad[0].HeroId;
                    for (int i = 0; i < runSnap.Squad.Count; i++)
                    {
                        _deploySlots[i] = new DeploymentSlot(runSnap.Squad[i].HeroId, runSnap.Squad[i].DeploymentCoord);
                        if (runSnap.Squad[i].IsAlive && !HeroCatalog.ById.ContainsKey(_selectedDeployHeroId))
                            _selectedDeployHeroId = runSnap.Squad[i].HeroId;
                    }
                    for (int i = 0; i < runSnap.Squad.Count; i++)
                    {
                        if (runSnap.Squad[i].IsAlive) { _selectedDeployHeroId = runSnap.Squad[i].HeroId; break; }
                    }
                }
                else
                {
                    _deploySlots = BattleConfig.CreateDefaultAllySlots();
                    _selectedDeployHeroId = _deploySlots[0].HeroId;
                }
            }
            else
            {
                _deploySlots = _nav != null ? _nav.GetActiveSquadDeployments() : BattleConfig.CreateDefaultAllySlots();
                if (_deploySlots == null || _deploySlots.Length == 0)
                    _deploySlots = BattleConfig.CreateDefaultAllySlots();
                _selectedDeployHeroId = _deploySlots[0].HeroId;
            }

            if (swapHeroButton != null) swapHeroButton.gameObject.SetActive(!isRun);
            if (deployBarRoot != null) deployBarRoot.SetActive(true);
            if (endTurnButton != null)
            {
                endTurnButton.interactable = false;
                endTurnButton.gameObject.SetActive(false);
            }
            Time.timeScale = CurrentSpeedScale;

            ApplyDeployVisuals();
            if (isRun && _deployEncounter != null)
                SetLog($"RUN NODE {_deployEncounter.NodeIndex + 1}: {_deployEncounter.Title} — READY!");
            else
                SetLog("DEPLOY: Tap Hero, Swap (6), or Hex -> READY!");
        }

        public void SetOverrideDeck(IReadOnlyList<DualPurposeCardDefinition> customDeck)
        {
            _overrideDeck = customDeck;
        }

        public void SwapSelectedDeployHero()
        {
            if (!_isDeployPhase || _deploySlots == null || _deploySlots.Length == 0) return;
            int slotIdx = -1;
            for (int i = 0; i < _deploySlots.Length; i++)
            {
                if (string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal))
                {
                    slotIdx = i;
                    break;
                }
            }
            if (slotIdx < 0) slotIdx = 0;

            var all = HeroCatalog.All;
            int curCatalogIdx = -1;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Id, _deploySlots[slotIdx].HeroId, StringComparison.Ordinal))
                {
                    curCatalogIdx = i;
                    break;
                }
            }

            for (int step = 1; step <= all.Count; step++)
            {
                HeroDefinition candidate = all[(curCatalogIdx + step) % all.Count];
                bool inUse = false;
                for (int s = 0; s < _deploySlots.Length; s++)
                {
                    if (s != slotIdx && string.Equals(_deploySlots[s].HeroId, candidate.Id, StringComparison.Ordinal))
                    {
                        inUse = true;
                        break;
                    }
                }
                if (!inUse)
                {
                    TrySetDeployHero(slotIdx, candidate.Id);
                    return;
                }
            }
        }

        public bool TrySetDeployHero(int slotIndex, string heroId)
        {
            if (!_isDeployPhase || _deploySlots == null || slotIndex < 0 || slotIndex >= _deploySlots.Length) return false;
            if (!HeroCatalog.TryGetById(heroId, out HeroDefinition hero)) return false;

            for (int s = 0; s < _deploySlots.Length; s++)
            {
                if (s != slotIndex && string.Equals(_deploySlots[s].HeroId, heroId, StringComparison.Ordinal))
                    return false;
            }

            _deploySlots[slotIndex] = new DeploymentSlot(hero.Id, _deploySlots[slotIndex].Coord);
            _selectedDeployHeroId = hero.Id;
            ApplyDeployVisuals();
            SetLog($"Swapped slot {slotIndex + 1} to {hero.Name} ({hero.Role}, {hero.Element}).");
            return true;
        }

        public void ResetDeployPositions()
        {
            if (!_isDeployPhase) return;
            bool isRun = _nav != null && _nav.IsRunBattleActive && _nav.RunController != null;
            if (isRun)
            {
                RunStateSnapshot runSnap = _nav.RunController.GetSnapshot();
                if (runSnap != null && runSnap.Squad != null && runSnap.Squad.Count > 0)
                {
                    _deploySlots = new DeploymentSlot[runSnap.Squad.Count];
                    for (int i = 0; i < runSnap.Squad.Count; i++)
                        _deploySlots[i] = new DeploymentSlot(runSnap.Squad[i].HeroId, runSnap.Squad[i].DeploymentCoord);
                }
            }
            else
            {
                _deploySlots = _nav != null ? _nav.GetActiveSquadDeployments() : BattleConfig.CreateDefaultAllySlots();
                if (_deploySlots == null || _deploySlots.Length == 0)
                    _deploySlots = BattleConfig.CreateDefaultAllySlots();
            }
            _selectedDeployHeroId = _deploySlots[0].HeroId;
            ApplyDeployVisuals();
            SetLog("Formation reset to default.");
        }

        public void ConfirmDeployAndStart()
        {
            if (!_isDeployPhase || _isReplayMode) return;
            _isDeployPhase = false;
            if (deployBarRoot != null) deployBarRoot.SetActive(false);
            if (replayBarRoot != null) replayBarRoot.SetActive(false);
            if (endTurnButton != null)
            {
                endTurnButton.gameObject.SetActive(true);
                endTurnButton.interactable = true;
            }

            _seedCounter++;
            bool isRun = _nav != null && _nav.IsRunBattleActive && _nav.RunController != null;
            BattleConfig config;
            IReadOnlyList<DualPurposeCardDefinition> deckDefs;
            ReplayBattleMode mode = ReplayBattleMode.QuickMatch;
            ReplayRunContext runContext = null;

            if (isRun)
            {
                IRunController run = _nav.RunController;
                config = run.CreateActiveBattleConfig();
                if (config != null)
                {
                    config.AllyDeployments = _deploySlots;
                    if (_overrideDeck != null && _overrideDeck.Count > 0)
                        config.DeckCards = _overrideDeck;
                    deckDefs = config.DeckCards;

                    RunStateSnapshot runSnap = run.GetSnapshot();
                    if (runSnap != null && runSnap.ActiveNodeIndex >= 0 && runSnap.ActiveNodeIndex < runSnap.Nodes.Count)
                    {
                        RunNodeType nt = runSnap.Nodes[runSnap.ActiveNodeIndex].NodeType;
                        mode = nt == RunNodeType.BossCombat ? ReplayBattleMode.RunBossCombat
                            : (nt == RunNodeType.EliteCombat ? ReplayBattleMode.RunEliteCombat : ReplayBattleMode.RunCombat);
                    }
                    else
                    {
                        mode = ReplayBattleMode.RunCombat;
                    }
                    runContext = ReplayInitialConfig.FromRun(run, config).RunContext;
                }
                else
                {
                    deckDefs = BuildSessionDeck();
                    config = BattleConfig.CreateQuickMatch(_seedCounter, _deploySlots, EnemyCatalog.CreateQuickMatchSlots(), deckDefs);
                }
            }
            else
            {
                deckDefs = BuildSessionDeck();
                config = BattleConfig.CreateQuickMatch(
                    seed: _seedCounter,
                    customAllyDeployments: _deploySlots,
                    customEnemyDeployments: EnemyCatalog.CreateQuickMatchSlots(),
                    customDeck: deckDefs);
            }

            DetachActiveSessionLogs();
            _recordedSession = RecordedBattleSession.Create(config, mode, runContext, $"MATCH_{_seedCounter}", true);
            _session = _recordedSession;
            _session.LogsAppended += OnSessionLogsAppended;

            InitializeTrackedDeckPiles(deckDefs);

            _processedLogCount = 0;
            ProcessNewLogs(_session.LogEntries);
            _lastSnapshot = _session.GetSnapshot();
            Time.timeScale = CurrentSpeedScale;

            _rig?.SetHexHighlights(null, null, false, null, _lastSnapshot);
            _rig?.SyncBattleState(_lastSnapshot);
            RefreshBattleHud(_lastSnapshot, true);
            SetLog("Battle started! Drag a card onto a Hero, Enemy, or Hex.");
        }

        public bool TrySelectDeployHero(string heroId)
        {
            if (!_isDeployPhase || string.IsNullOrEmpty(heroId)) return false;
            for (int i = 0; i < _deploySlots.Length; i++)
            {
                if (string.Equals(_deploySlots[i].HeroId, heroId, StringComparison.Ordinal))
                {
                    _selectedDeployHeroId = heroId;
                    ApplyDeployVisuals();
                    SetLog($"Selected {HeroCatalog.ById[heroId].Name} — tap an Ally hex to move or swap.");
                    return true;
                }
            }
            return false;
        }

        public bool TryMoveSelectedHeroToHex(HexCoord targetCoord)
        {
            if (!_isDeployPhase || !targetCoord.IsAllySide || !HexBoard.CreateDemo20Board().IsValidCoord(targetCoord))
                return false;

            int srcIdx = -1;
            int dstIdx = -1;
            for (int i = 0; i < _deploySlots.Length; i++)
            {
                if (string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal)) srcIdx = i;
                if (_deploySlots[i].Coord.Equals(targetCoord)) dstIdx = i;
            }
            if (srcIdx < 0) return false;

            if (dstIdx >= 0 && dstIdx != srcIdx)
            {
                HexCoord oldCoord = _deploySlots[srcIdx].Coord;
                _deploySlots[srcIdx] = new DeploymentSlot(_deploySlots[srcIdx].HeroId, targetCoord);
                _deploySlots[dstIdx] = new DeploymentSlot(_deploySlots[dstIdx].HeroId, oldCoord);
                SetLog($"Swapped {_deploySlots[srcIdx].HeroId} and {_deploySlots[dstIdx].HeroId}.");
            }
            else if (dstIdx < 0)
            {
                _deploySlots[srcIdx] = new DeploymentSlot(_deploySlots[srcIdx].HeroId, targetCoord);
                SetLog($"Moved {HeroCatalog.ById[_selectedDeployHeroId].Name} to ({targetCoord.X}, {targetCoord.Y}).");
            }

            ApplyDeployVisuals();
            return true;
        }

        private void HandleDeployBoardClick(HexCoord coord, string hitUnitId)
        {
            if (!string.IsNullOrEmpty(hitUnitId))
            {
                for (int i = 0; i < _deploySlots.Length; i++)
                {
                    if (string.Equals(_deploySlots[i].HeroId, hitUnitId, StringComparison.Ordinal))
                    {
                        if (!string.Equals(_selectedDeployHeroId, hitUnitId, StringComparison.Ordinal))
                        {
                            TrySelectDeployHero(hitUnitId);
                            return;
                        }
                    }
                }
            }

            if (coord.IsAllySide)
            {
                TryMoveSelectedHeroToHex(coord);
            }
            else
            {
                SetLog("Cannot deploy onto Enemy side — choose an Ally (blue) hex.");
            }
        }

        private void OnAllyBadgeClicked(int idx)
        {
            if (_isDeployPhase && idx >= 0 && idx < _deploySlots.Length)
            {
                TrySelectDeployHero(_deploySlots[idx].HeroId);
            }
            else if (!_isDeployPhase)
            {
                InspectAllySlot(idx);
            }
        }

        public void InspectAllySlot(int idx)
        {
            if (_draggingCard != null || inspectTooltip == null) return;
            if (_isDeployPhase)
            {
                if (_deploySlots != null && idx >= 0 && idx < _deploySlots.Length &&
                    HeroCatalog.TryGetById(_deploySlots[idx].HeroId, out HeroDefinition hero))
                {
                    inspectTooltip.ShowDeployHero(hero, _deploySlots[idx].Coord);
                }
                return;
            }

            if (_lastSnapshot != null && _lastSnapshot.Allies != null && idx >= 0 && idx < _lastSnapshot.Allies.Count)
            {
                InspectUnit(_lastSnapshot.Allies[idx].UnitId);
            }
        }

        public void InspectEnemySlot(int idx)
        {
            if (_draggingCard != null || inspectTooltip == null) return;
            if (_isDeployPhase)
            {
                IReadOnlyList<EnemyDeploymentSlot> defEnemies = GetDeployEnemySlots();
                if (idx >= 0 && idx < defEnemies.Count) InspectEnemyUnit(defEnemies[idx].EnemyId);
                return;
            }
            if (_lastSnapshot != null && _lastSnapshot.Enemies != null && idx >= 0 && idx < _lastSnapshot.Enemies.Count)
            {
                InspectUnit(_lastSnapshot.Enemies[idx].UnitId);
            }
        }

        private void InspectEnemyUnit(string enemyId)
        {
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog = GetActiveEnemyCatalog();
            if (inspectTooltip == null || !enemyCatalog.TryGetValue(enemyId, out EnemyDefinition def)) return;
            IReadOnlyList<EnemyDeploymentSlot> defEnemies = GetDeployEnemySlots();
            HexCoord coord = new HexCoord(1, 0);
            for (int i = 0; i < defEnemies.Count; i++)
                if (string.Equals(defEnemies[i].EnemyId, enemyId, StringComparison.Ordinal)) { coord = defEnemies[i].Coord; break; }

            var previewUnit = new BattleUnitSnapshot(
                def.Id, def.Id, def.Name, def.Role, BattleSide.Enemy, def.Element, def.Stars, def.IsBoss,
                coord, def.MaxHp, def.MaxHp, def.StartingBlock, def.Atk, def.Atk, def.Spd, def.Spd, true,
                Array.Empty<StatusSnapshot>());
            EnemyIntentStep step0 = def.IntentPattern[0];
            var previewIntent = new EnemyIntentSnapshot(
                def.Id, def.Name, coord, step0.Kind, step0.Damage, step0.Block,
                step0.StatusType, step0.StatusTurns, step0.IsAoe, null, false, step0.StatusValue);
            inspectTooltip.ShowUnit(previewUnit, null, previewIntent, null);
        }

        public void InspectUnit(string unitId)
        {
            if (inspectTooltip == null || string.IsNullOrEmpty(unitId)) return;
            if (_isDeployPhase)
            {
                if (HeroCatalog.TryGetById(unitId, out HeroDefinition hDef))
                {
                    for (int i = 0; i < _deploySlots.Length; i++)
                        if (string.Equals(_deploySlots[i].HeroId, unitId, StringComparison.Ordinal))
                        { inspectTooltip.ShowDeployHero(hDef, _deploySlots[i].Coord); return; }
                }
                InspectEnemyUnit(unitId);
                return;
            }
            if (_lastSnapshot == null) return;

            BattleUnitSnapshot unit = FindUnitSnapshot(unitId);
            if (unit == null) return;
            BattleCellSnapshot cell = FindCellSnapshot(unit.Coord);
            EnemyIntentSnapshot intent = null;
            if (unit.Side == BattleSide.Enemy && _lastSnapshot.EnemyIntents != null)
            {
                for (int i = 0; i < _lastSnapshot.EnemyIntents.Count; i++)
                {
                    if (string.Equals(_lastSnapshot.EnemyIntents[i].EnemyUnitId, unit.UnitId, StringComparison.Ordinal))
                    {
                        intent = _lastSnapshot.EnemyIntents[i];
                        break;
                    }
                }
            }
            HeroCatalog.TryGetById(unit.DefinitionId, out HeroDefinition heroDef);
            inspectTooltip.ShowUnit(unit, cell, intent, heroDef);
        }

        public void InspectHex(HexCoord coord)
        {
            if (inspectTooltip == null || _lastSnapshot == null) return;
            BattleCellSnapshot cell = FindCellSnapshot(coord);
            if (cell == null) return;
            BattleUnitSnapshot occupant = !string.IsNullOrEmpty(cell.OccupantUnitId) ? FindUnitSnapshot(cell.OccupantUnitId) : null;
            inspectTooltip.ShowHex(cell, occupant);
        }

        public void InspectTower()
        {
            if (inspectTooltip == null) return;
            int defaultInterval = _deployEncounter != null ? _deployEncounter.EnvTowerIntervalTurns : BattleConfig.DefaultEnvTowerIntervalTurns;
            int turns = _lastSnapshot != null ? _lastSnapshot.TurnsUntilTowerTick : defaultInterval;
            inspectTooltip.ShowTower(turns);
        }

        public void CloseInspectTooltip()
        {
            inspectTooltip?.Hide();
        }

        private BattleUnitSnapshot FindUnitSnapshot(string unitId)
        {
            if (_lastSnapshot == null || string.IsNullOrEmpty(unitId)) return null;
            for (int i = 0; i < _lastSnapshot.Allies.Count; i++)
                if (string.Equals(_lastSnapshot.Allies[i].UnitId, unitId, StringComparison.Ordinal)) return _lastSnapshot.Allies[i];
            for (int i = 0; i < _lastSnapshot.Enemies.Count; i++)
                if (string.Equals(_lastSnapshot.Enemies[i].UnitId, unitId, StringComparison.Ordinal)) return _lastSnapshot.Enemies[i];
            return null;
        }

        private BattleCellSnapshot FindCellSnapshot(HexCoord coord)
        {
            if (_lastSnapshot == null || _lastSnapshot.Cells == null) return null;
            for (int i = 0; i < _lastSnapshot.Cells.Count; i++)
                if (_lastSnapshot.Cells[i].Coord.Equals(coord)) return _lastSnapshot.Cells[i];
            return null;
        }

        private void ApplyDeployVisuals()
        {
            IReadOnlyList<EnemyDeploymentSlot> enemySlots = GetDeployEnemySlots();
            _rig?.SetDeployPreview(_deploySlots, enemySlots);

            HexCoord? selectedCoord = null;
            for (int i = 0; i < _deploySlots.Length; i++)
            {
                if (string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal))
                    selectedCoord = _deploySlots[i].Coord;
            }
            _rig?.SetHexHighlights(null, null, false, selectedCoord, null);

            bool isRun = _nav != null && _nav.IsRunBattleActive && _nav.RunController != null;
            RunStateSnapshot runSnap = isRun ? _nav.RunController.GetSnapshot() : null;
            int deckCount = runSnap != null ? runSnap.Deck.Count : BuildSessionDeck().Count;
            int towerInterval = _deployEncounter != null ? _deployEncounter.EnvTowerIntervalTurns : BattleConfig.DefaultEnvTowerIntervalTurns;

            if (turnPillText != null)
            {
                turnPillText.text = _deployEncounter != null
                    ? $"NODE {_deployEncounter.NodeIndex + 1}  •  DEPLOY"
                    : "DEPLOY  •  PREP";
            }
            if (towerText != null) towerText.text = $"TOWER: {towerInterval}";
            if (energyText != null) energyText.text = "3/3";
            if (deckCountText != null) deckCountText.text = deckCount.ToString();
            if (discardCountText != null) discardCountText.text = "0";
            if (deployHintText != null)
            {
                string hName = !string.IsNullOrEmpty(_selectedDeployHeroId) && HeroCatalog.ById.TryGetValue(_selectedDeployHeroId, out var h)
                    ? h.Name : "Hero";
                string pwrTag = runSnap != null && runSnap.AcquiredPowers.Count > 0
                    ? $"  •  {runSnap.AcquiredPowers.Count} PWR"
                    : string.Empty;
                deployHintText.text = $"DEPLOY {hName.ToUpperInvariant()}{pwrTag}  •  Tap Ally hex or READY";
            }

            // Show pre-battle preview HP/Block for Allies and Enemies cleanly
            var allyLookup = HeroCatalog.ById;
            for (int i = 0; i < 4; i++)
            {
                bool activeSlot = i < _deploySlots.Length;
                if (allyHudRoots != null && i < allyHudRoots.Length && allyHudRoots[i] != null)
                    allyHudRoots[i].SetActive(activeSlot);
                if (!activeSlot) continue;

                if (allyLookup.TryGetValue(_deploySlots[i].HeroId, out HeroDefinition h))
                {
                    int curHp = h.MaxHp;
                    int maxHp = h.MaxHp;
                    if (runSnap != null && i < runSnap.Squad.Count && string.Equals(runSnap.Squad[i].HeroId, h.Id, StringComparison.Ordinal))
                    {
                        curHp = runSnap.Squad[i].CurrentHp;
                        maxHp = runSnap.Squad[i].MaxHp;
                    }
                    bool alive = curHp > 0;
                    if (allyHpFills[i] != null) allyHpFills[i].fillAmount = alive ? Mathf.Clamp01((float)curHp / Mathf.Max(1, maxHp)) : 0f;
                    if (allyHpTexts[i] != null) allyHpTexts[i].text = alive ? $"{curHp}/{maxHp}" : "KO";
                    if (allyBlockRoots[i] != null) allyBlockRoots[i].SetActive(alive && h.StartingBlock > 0);
                    if (allyBlockTexts[i] != null) allyBlockTexts[i].text = h.StartingBlock.ToString();
                    if (allyStatusTexts[i] != null) allyStatusTexts[i].text = string.Empty;
                    if (allyStatusRoots != null && i < allyStatusRoots.Length && allyStatusRoots[i] != null)
                        allyStatusRoots[i].SetActive(false);
                    if (allyBadgeHighlights[i] != null)
                        allyBadgeHighlights[i].gameObject.SetActive(alive && string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal));
                }
            }

            IReadOnlyDictionary<string, EnemyDefinition> enemyLookup = GetActiveEnemyCatalog();
            for (int i = 0; i < 3; i++)
            {
                bool hasEnemy = i < enemySlots.Count;
                if (enemyHudRoots[i] != null) enemyHudRoots[i].SetActive(hasEnemy);
                if (hasEnemy && enemyLookup.TryGetValue(enemySlots[i].EnemyId, out EnemyDefinition e))
                {
                    if (enemyHpFills[i] != null) enemyHpFills[i].fillAmount = 1f;
                    if (enemyHpTexts[i] != null) enemyHpTexts[i].text = $"{e.MaxHp}/{e.MaxHp}";
                    if (enemyBlockRoots[i] != null) enemyBlockRoots[i].SetActive(e.StartingBlock > 0);
                    if (enemyBlockTexts[i] != null) enemyBlockTexts[i].text = e.StartingBlock.ToString();
                    EnemyIntentStep step0 = e.IntentPattern[0];
                    if (enemyIntentTexts[i] != null) enemyIntentTexts[i].text = FormatIntentStep(step0);
                    if (enemyIntentIcons[i] != null)
                    {
                        Sprite icon = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get("ico_intent_atk") : null;
                        enemyIntentIcons[i].sprite = icon;
                        enemyIntentIcons[i].color = icon != null ? Color.white : (step0.Damage > 0 ? UIPalette.DangerRed : UIPalette.BlockCyan);
                    }
                    if (enemyStatusTexts[i] != null) enemyStatusTexts[i].text = string.Empty;
                    if (enemyStatusRoots != null && i < enemyStatusRoots.Length && enemyStatusRoots[i] != null)
                        enemyStatusRoots[i].SetActive(false);
                    if (enemyBadgeHighlights[i] != null) enemyBadgeHighlights[i].gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < handCards.Length; i++)
            {
                if (handCards[i] != null) handCards[i].gameObject.SetActive(false);
            }
        }

        private IReadOnlyList<DualPurposeCardDefinition> BuildSessionDeck()
        {
            if (_overrideDeck != null && _overrideDeck.Count > 0)
                return _overrideDeck;

            var list = new List<DualPurposeCardDefinition>(CardCatalog.DefaultCards.Count);
            for (int i = 0; i < CardCatalog.DefaultCards.Count; i++)
            {
                list.Add(CardCatalog.DefaultCards[i]);
            }
            return list;
        }

        private void OnSessionLogsAppended(IReadOnlyList<BattleLogEntry> newLogs)
        {
            ProcessNewLogs(newLogs);
        }

        private void ProcessNewLogs(IReadOnlyList<BattleLogEntry> entries)
        {
            if (entries == null) return;
            var towerCoords = new List<HexCoord>();
            for (int i = _processedLogCount; i < entries.Count; i++)
            {
                BattleLogEntry e = entries[i];
                if (e.Action == BattleLogAction.DeckReshuffled)
                {
                    _trackedDrawPile.AddRange(_trackedDiscardPile);
                    _trackedDiscardPile.Clear();
                }
                else if (e.Action == BattleLogAction.CardDrawn && !string.IsNullOrEmpty(e.TargetId))
                {
                    RemoveCardFromList(_trackedDrawPile, e.TargetId);
                }
                else if (e.Action == BattleLogAction.TowerTriggered)
                {
                    ShowSkillBanner("ENV_TOWER PULSE  •  2 Hexes Activated!");
                }
                else if (e.Action == BattleLogAction.TerrainChanged && string.Equals(e.ActorId, "ENV_TOWER", StringComparison.Ordinal) && e.TargetCoord.HasValue)
                {
                    towerCoords.Add(e.TargetCoord.Value);
                }
                else if (e.Action == BattleLogAction.TrapDetonated)
                {
                    ShowSkillBanner($"BOMB TRAP DETONATED  •  {e.Value} AoE DMG!");
                }
                else if (e.Action == BattleLogAction.SubUnitSummoned)
                {
                    ShowSkillBanner($"SUMMONED {e.Detail.ToUpperInvariant()}!");
                }
                else if (e.Action == BattleLogAction.PassiveTriggered && !string.IsNullOrEmpty(e.Detail))
                {
                    if (!string.Equals(e.ActorId, "POWER", StringComparison.Ordinal))
                        _rig?.PlayUnitActionPulse(e.ActorId);
                    if (_cutsceneOn)
                    {
                        string prefix = string.Equals(e.ActorId, "POWER", StringComparison.Ordinal) ? "POWER" : "PASSIVE";
                        ShowSkillBanner($"{prefix}: {e.Detail}");
                    }
                }
            }
            if (towerCoords.Count > 0 || (entries.Count > _processedLogCount && HasTowerTrigger(entries, _processedLogCount)))
                _rig?.PlayTowerTriggerPulse(towerCoords);

            _processedLogCount = entries.Count;
        }

        private static bool HasTowerTrigger(IReadOnlyList<BattleLogEntry> entries, int startIdx)
        {
            for (int i = startIdx; i < entries.Count; i++)
                if (entries[i].Action == BattleLogAction.TowerTriggered) return true;
            return false;
        }

        private void ShowSkillBanner(string msg)
        {
            if (skillBannerGroup == null || skillBannerText == null || string.IsNullOrEmpty(msg)) return;
            skillBannerText.text = msg;
            skillBannerGroup.DOKill();
            skillBannerGroup.gameObject.SetActive(true);
            skillBannerGroup.alpha = 1f;
            _skillBannerTimer = 2.2f;
        }

        private static bool RemoveCardFromList(List<CardInstanceSnapshot> list, string instanceId)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].InstanceId, instanceId, StringComparison.Ordinal))
                {
                    list.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // DRAG-AND-DROP CARD TARGETING + PREVIEW + CANCEL
        // ------------------------------------------------------------------
        public void BeginCardDragPreview(int handSlotIndex)
        {
            if (_session == null || _isDeployPhase || _isReplayMode || _isResultShown) return;
            if (handCards == null || handSlotIndex < 0 || handSlotIndex >= handCards.Length) return;
            DualCardView view = handCards[handSlotIndex];
            if (view == null || view.Snapshot == null) return;

            _draggingCard = view;
            _draggingSlotIndex = handSlotIndex;
            ComputeValidTargetsForCard(view.Snapshot);
            _rig?.SetHexHighlights(_validDragCoords, null, false, null, _lastSnapshot);
            HighlightValidTargetBadges(view.Snapshot, true);
            ShowDragPreviewBanner(view.Snapshot, null, false, "Drag onto target Hero, Enemy, or Hex (release in tray to cancel)");
        }

        public bool TryPlayCardDirect(int handSlotIndex, HexCoord targetCoord, out CardPlayResult result)
        {
            result = null;
            if (_session == null || _isDeployPhase || _isReplayMode || _isResultShown) return false;
            if (handCards == null || handSlotIndex < 0 || handSlotIndex >= handCards.Length) return false;
            DualCardView view = handCards[handSlotIndex];
            if (view == null || view.Snapshot == null) return false;

            CardInstanceSnapshot snapCard = view.Snapshot;
            result = _session.PlayCard(snapCard.InstanceId, targetCoord);
            HandlePlayResult(snapCard, result);
            return result.Success;
        }

        private void OnCardBeginDrag(DualCardView view, PointerEventData eventData)
        {
            if (_isDeployPhase || _isReplayMode || _session == null || _isResultShown || view == null || view.Snapshot == null) return;
            if (_session.Energy < view.Snapshot.EnergyCost)
            {
                SetLog($"Not enough Energy for {view.Snapshot.Title} (need {view.Snapshot.EnergyCost}, have {_session.Energy}).");
                view.RootRect.DOKill();
                view.RootRect.DOPunchPosition(Vector3.right * 12f, 0.2f, 8, 0.5f).SetUpdate(true);
                return;
            }

            _draggingCard = view;
            _draggingSlotIndex = Array.IndexOf(handCards, view);
            _draggingOriginalParent = view.transform.parent;
            view.transform.SetAsLastSibling();
            view.SetDragRaycast(false);
            view.SetLift(true);

            ComputeValidTargetsForCard(view.Snapshot);
            _rig?.SetHexHighlights(_validDragCoords, null, false, null, _lastSnapshot);
            HighlightValidTargetBadges(view.Snapshot, true);
            UpdateDragHover(eventData);
        }

        private void OnCardDrag(DualCardView view, PointerEventData eventData)
        {
            if (_draggingCard != view || _session == null) return;
            MoveDraggedCardToPointer(view, eventData);
            UpdateDragHover(eventData);
        }

        private void OnCardEndDrag(DualCardView view, PointerEventData eventData)
        {
            if (_draggingCard != view)
            {
                ClearDragVisuals(true);
                return;
            }

            view.SetDragRaycast(true);
            CardInstanceSnapshot draggedSnap = view.Snapshot;
            HexCoord? dropCoord = _hoveredCoord;
            bool canCommit = _hoveredValid && dropCoord.HasValue && draggedSnap != null && !IsPointerInCancelZone(eventData);

            ClearDragVisuals(!canCommit);

            if (!canCommit)
            {
                if (IsPointerInCancelZone(eventData))
                    SetLog("Card cancelled.");
                else
                    SetLog("Invalid target — card cancelled.");
                if (_lastSnapshot != null) RefreshHandCards(_lastSnapshot, true);
                return;
            }

            CardPlayResult result = _session.PlayCard(draggedSnap.InstanceId, dropCoord.Value);
            HandlePlayResult(draggedSnap, result);
        }

        private void OnCardHover(DualCardView view, bool entered)
        {
            if (_draggingCard != null || _isDeployPhase || view == null) return;
            view.SetLift(entered);
        }

        private void HandlePlayResult(CardInstanceSnapshot card, CardPlayResult result)
        {
            if (result == null) return;
            if (!result.Success)
            {
                SetLog(result.Message);
                if (_lastSnapshot != null) RefreshHandCards(_lastSnapshot, true);
                return;
            }

            _cardsPlayedCount++;
            if (!card.Definition.BurnOnResolve)
            {
                _trackedDiscardPile.Add(card);
            }

            _lastSnapshot = _session.GetSnapshot();
            _rig?.SyncBattleState(_lastSnapshot);
            _rig?.SetHexHighlights(null, null, false, null, _lastSnapshot);

            if (result.PlayedHalf == CardHalfType.Unit && _lastSnapshot != null)
            {
                // Pulse the actual casting/target Hero and any damaged Enemy
                string pulsedUnit = null;
                if (result.GeneratedLogs != null)
                {
                    for (int i = 0; i < result.GeneratedLogs.Count; i++)
                    {
                        BattleLogEntry log = result.GeneratedLogs[i];
                        if (log.Action == BattleLogAction.DamageDealt && !string.IsNullOrEmpty(log.TargetId))
                            _rig?.PlayUnitHitShake(log.TargetId);
                        if (pulsedUnit == null && !string.IsNullOrEmpty(log.ActorId) &&
                            (log.ActorId.StartsWith("HERO_", StringComparison.Ordinal) || log.ActorId.StartsWith("SUB_", StringComparison.Ordinal)))
                        {
                            pulsedUnit = log.ActorId;
                        }
                    }
                }
                if (pulsedUnit == null)
                {
                    for (int i = 0; i < _lastSnapshot.Allies.Count; i++)
                        if (_lastSnapshot.Allies[i].IsAlive) { pulsedUnit = _lastSnapshot.Allies[i].UnitId; break; }
                }
                if (!string.IsNullOrEmpty(pulsedUnit))
                    _rig?.PlayUnitActionPulse(pulsedUnit);

                if (card.Definition.UnitHalf != null &&
                    (card.Definition.UnitHalf.TriggersStarSkill || card.Definition.UnitHalf.TriggersSunSkill))
                {
                    BattleUnitSnapshot caster = FindUnitSnapshot(pulsedUnit);
                    string casterName = caster != null ? caster.Name.ToUpperInvariant() : "HERO";
                    if (caster != null && HeroCatalog.TryGetById(caster.DefinitionId, out HeroDefinition hDef))
                    {
                        HeroSkillDefinition sk = card.Definition.UnitHalf.TriggersSunSkill ? hDef.SunSkill : hDef.StarSkill;
                        string prefix = card.Definition.UnitHalf.TriggersSunSkill ? "ULTIMATE" : "STAR SKILL";
                        if (sk != null) ShowSkillBanner($"{prefix}: {casterName}  •  {sk.Name.ToUpperInvariant()}!");
                    }
                }
            }

            string halfLabel = result.PlayedHalf == CardHalfType.Unit
                ? card.Definition.UnitHalf.Name
                : card.Definition.TerrainHalf.Name;
            SetLog($"Played {card.Title} ({halfLabel})  [-{result.EnergySpent} Energy]");

            RefreshBattleHud(_lastSnapshot, true);
            CheckMatchOutcome();
        }

        private void ComputeValidTargetsForCard(CardInstanceSnapshot card)
        {
            _validDragCoords.Clear();
            _validDragResults.Clear();
            if (_session == null || card == null || _lastSnapshot == null) return;

            for (int i = 0; i < _lastSnapshot.Cells.Count; i++)
            {
                HexCoord coord = _lastSnapshot.Cells[i].Coord;
                CardPlayResult check = _session.CanPlayCard(new CardPlayRequest(card.InstanceId, coord));
                if (check.Success)
                {
                    _validDragCoords.Add(coord);
                    _validDragResults[coord] = check;
                }
            }
        }

        private void UpdateDragHover(PointerEventData eventData)
        {
            _hoveredCoord = null;
            _hoveredValid = false;

            if (_draggingCard == null || _session == null) return;
            CardInstanceSnapshot card = _draggingCard.Snapshot;

            if (IsPointerInCancelZone(eventData))
            {
                _rig?.SetHexHighlights(_validDragCoords, null, false, null, _lastSnapshot);
                ShowDragPreviewBanner(card, null, false, "Release here to cancel");
                return;
            }

            // 1. Check Enemy / Ally HUD Badges directly (easy portrait-thumb targeting!)
            Camera uiCam = eventData.pressEventCamera;
            if (_lastSnapshot != null)
            {
                for (int i = 0; i < enemyBadgeRects.Length && i < _lastSnapshot.Enemies.Count; i++)
                {
                    if (enemyHudRoots[i] != null && enemyHudRoots[i].activeSelf && enemyBadgeRects[i] != null &&
                        RectTransformUtility.RectangleContainsScreenPoint(enemyBadgeRects[i], eventData.position, uiCam))
                    {
                        BattleUnitSnapshot u = _lastSnapshot.Enemies[i];
                        if (u.IsAlive)
                        {
                            _hoveredCoord = u.Coord;
                            _hoveredValid = _validDragResults.ContainsKey(u.Coord);
                            _rig?.SetHexHighlights(_validDragCoords, _hoveredCoord, _hoveredValid, null, _lastSnapshot);
                            ShowDragPreviewBanner(card, u.Coord, _hoveredValid, FormatTargetPreview(card, u.Coord, u.Name, _hoveredValid));
                            return;
                        }
                    }
                }

                for (int i = 0; i < allyBadgeRects.Length && i < _lastSnapshot.Allies.Count; i++)
                {
                    if (allyBadgeRects[i] != null &&
                        RectTransformUtility.RectangleContainsScreenPoint(allyBadgeRects[i], eventData.position, uiCam))
                    {
                        BattleUnitSnapshot u = _lastSnapshot.Allies[i];
                        if (u.IsAlive)
                        {
                            _hoveredCoord = u.Coord;
                            _hoveredValid = _validDragResults.ContainsKey(u.Coord);
                            _rig?.SetHexHighlights(_validDragCoords, _hoveredCoord, _hoveredValid, null, _lastSnapshot);
                            ShowDragPreviewBanner(card, u.Coord, _hoveredValid, FormatTargetPreview(card, u.Coord, u.Name, _hoveredValid));
                            return;
                        }
                    }
                }
            }

            // 2. Raycast 3D hexes & units
            Camera mainCam = Camera.main;
            if (mainCam != null && _rig != null)
            {
                Ray ray = mainCam.ScreenPointToRay(eventData.position);
                if (_rig.TryGetCoordAtRay(ray, out HexCoord rayCoord, out string hitUnitId))
                {
                    _hoveredCoord = rayCoord;
                    _hoveredValid = _validDragResults.ContainsKey(rayCoord);
                    string unitName = FindUnitNameAtCoord(rayCoord, hitUnitId);
                    _rig.SetHexHighlights(_validDragCoords, _hoveredCoord, _hoveredValid, null, _lastSnapshot);
                    ShowDragPreviewBanner(card, rayCoord, _hoveredValid, FormatTargetPreview(card, rayCoord, unitName, _hoveredValid));
                    return;
                }
            }

            _rig?.SetHexHighlights(_validDragCoords, null, false, null, _lastSnapshot);
            ShowDragPreviewBanner(card, null, false, "Drop onto highlighted Unit or Hex (or release to Cancel)");
        }

        private string FindUnitNameAtCoord(HexCoord coord, string fallbackId)
        {
            if (_lastSnapshot != null)
            {
                for (int i = 0; i < _lastSnapshot.Allies.Count; i++)
                    if (_lastSnapshot.Allies[i].IsAlive && _lastSnapshot.Allies[i].Coord.Equals(coord))
                        return _lastSnapshot.Allies[i].Name;
                for (int i = 0; i < _lastSnapshot.Enemies.Count; i++)
                    if (_lastSnapshot.Enemies[i].IsAlive && _lastSnapshot.Enemies[i].Coord.Equals(coord))
                        return _lastSnapshot.Enemies[i].Name;
            }
            return fallbackId;
        }

        private string FormatTargetPreview(CardInstanceSnapshot card, HexCoord coord, string targetName, bool valid)
        {
            if (!valid)
            {
                CardPlayResult fail = _session.CanPlayCard(new CardPlayRequest(card.InstanceId, coord));
                return $"INVALID: {fail.Message}";
            }
            CardPlayResult ok = _validDragResults[coord];
            if (ok.PlayedHalf == CardHalfType.Unit)
            {
                string label = string.IsNullOrEmpty(targetName) ? $"({coord.X},{coord.Y})" : targetName;
                return $"UNIT HALF: {card.Definition.UnitHalf.Name} -> {label}";
            }
            return $"TERRAIN HALF: {card.Definition.TerrainHalf.Name} @ ({coord.X},{coord.Y})";
        }

        private void MoveDraggedCardToPointer(DualCardView view, PointerEventData eventData)
        {
            RectTransform parentRt = view.RootRect.parent as RectTransform;
            if (parentRt == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                view.RootRect.DOKill();
                view.RootRect.anchoredPosition = localPt;
                view.RootRect.localEulerAngles = Vector3.zero;
                view.RootRect.localScale = Vector3.one * 0.92f;
            }
        }

        private bool IsPointerInCancelZone(PointerEventData eventData)
        {
            if (bottomDockRect == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(bottomDockRect, eventData.position, eventData.pressEventCamera);
        }

        private void ShowDragPreviewBanner(CardInstanceSnapshot card, HexCoord? coord, bool valid, string text)
        {
            if (dragPreviewRoot == null) return;
            dragPreviewRoot.SetActive(true);
            if (dragPreviewText != null) dragPreviewText.text = text;
            if (dragPreviewBg != null)
            {
                dragPreviewBg.color = valid
                    ? new Color(0.10f, 0.36f, 0.44f, 0.94f)
                    : (coord.HasValue ? new Color(0.45f, 0.14f, 0.18f, 0.94f) : new Color(0.08f, 0.14f, 0.28f, 0.92f));
            }
        }

        private void HighlightValidTargetBadges(CardInstanceSnapshot card, bool active)
        {
            if (_lastSnapshot == null) return;
            for (int i = 0; i < enemyBadgeHighlights.Length; i++)
            {
                bool on = active && i < _lastSnapshot.Enemies.Count && _lastSnapshot.Enemies[i].IsAlive &&
                          _validDragCoords.Contains(_lastSnapshot.Enemies[i].Coord);
                if (enemyBadgeHighlights[i] != null) enemyBadgeHighlights[i].gameObject.SetActive(on);
            }
            for (int i = 0; i < allyBadgeHighlights.Length; i++)
            {
                bool on = active && i < _lastSnapshot.Allies.Count && _lastSnapshot.Allies[i].IsAlive &&
                          _validDragCoords.Contains(_lastSnapshot.Allies[i].Coord);
                if (allyBadgeHighlights[i] != null) allyBadgeHighlights[i].gameObject.SetActive(on);
            }
        }

        private void ClearDragVisuals(bool returnCard)
        {
            if (_draggingCard != null)
            {
                _draggingCard.SetDragRaycast(true);
                if (returnCard) _draggingCard.SetLift(false);
            }
            _draggingCard = null;
            _draggingSlotIndex = -1;
            _hoveredCoord = null;
            _hoveredValid = false;
            _validDragCoords.Clear();
            _validDragResults.Clear();
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);
            HighlightValidTargetBadges(null, false);
            _rig?.SetHexHighlights(null, null, false, null, _lastSnapshot);
        }

        private void CancelActiveDrag()
        {
            ClearDragVisuals(true);
        }

        // ------------------------------------------------------------------
        // END TURN & OUTCOME
        // ------------------------------------------------------------------
        public void OnEndTurn()
        {
            if (_isDeployPhase || _isReplayMode || _session == null || _isResultShown) return;

            // Capture hand cards before EndTurn discards un-retained ones
            BattleStateSnapshot beforeEnd = _session.GetSnapshot();
            var preHand = new List<CardInstanceSnapshot>(beforeEnd.Hand);

            EndTurnResult endRes = _session.EndTurn();
            if (!endRes.Success)
            {
                SetLog(endRes.Message);
                return;
            }

            // Unretained cards in preHand went into discard BEFORE BeginPlayerTurn drew for new turn
            // Re-sync cleanly by scanning LogEntries against _allDeckInstances
            for (int i = 0; i < preHand.Count; i++)
            {
                if (!preHand[i].IsRetained)
                    _trackedDiscardPile.Add(preHand[i]);
            }
            // Note: ProcessNewLogs already ran via LogsAppended during EndTurn; if a reshuffle happened AFTER EndTurn discard,
            // wait: LogsAppended fires for EndTurn's FlushLogs as ONE batch! That batch has DeckReshuffled AFTER preHand discarded!
            // Reconcile cleanly so Draw + Discard counts match Session snapshot 100%!
            ReconcilePilesWithSnapshot(_session.GetSnapshot());

            _lastSnapshot = _session.GetSnapshot();
            _rig?.SyncBattleState(_lastSnapshot);

            for (int i = 0; i < _lastSnapshot.Enemies.Count; i++)
            {
                if (_lastSnapshot.Enemies[i].IsAlive) _rig?.PlayUnitActionPulse(_lastSnapshot.Enemies[i].UnitId);
            }

            RefreshBattleHud(_lastSnapshot, true);
            SetLog($"Turn {_lastSnapshot.Turn} started — Enemies acted, drew {_lastSnapshot.Hand.Count} cards.");
            CheckMatchOutcome();
        }

        private void ReconcilePilesWithSnapshot(BattleStateSnapshot snap)
        {
            if (snap == null) return;
            // Any card currently in Hand cannot be in Draw or Discard
            var inHand = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snap.Hand.Count; i++) inHand.Add(snap.Hand[i].InstanceId);

            for (int i = _trackedDrawPile.Count - 1; i >= 0; i--)
                if (inHand.Contains(_trackedDrawPile[i].InstanceId)) _trackedDrawPile.RemoveAt(i);
            for (int i = _trackedDiscardPile.Count - 1; i >= 0; i--)
                if (inHand.Contains(_trackedDiscardPile[i].InstanceId)) _trackedDiscardPile.RemoveAt(i);

            // Deduplicate and verify exact core counts
            if (_trackedDrawPile.Count != snap.DrawPileCount || _trackedDiscardPile.Count != snap.DiscardPileCount)
            {
                var account = new HashSet<string>(inHand, StringComparer.Ordinal);
                var cleanedDiscard = new List<CardInstanceSnapshot>();
                for (int i = 0; i < _trackedDiscardPile.Count; i++)
                {
                    if (account.Add(_trackedDiscardPile[i].InstanceId) && cleanedDiscard.Count < snap.DiscardPileCount)
                        cleanedDiscard.Add(_trackedDiscardPile[i]);
                }
                _trackedDiscardPile.Clear();
                _trackedDiscardPile.AddRange(cleanedDiscard);

                _trackedDrawPile.Clear();
                foreach (var kv in _allDeckInstances)
                {
                    if (!account.Contains(kv.Key) && _trackedDrawPile.Count < snap.DrawPileCount)
                    {
                        _trackedDrawPile.Add(kv.Value);
                    }
                }
            }
        }

        public void ForfeitBattle()
        {
            if (_isDeployPhase || _isReplayMode || _session == null || _isResultShown) return;
            CancelActiveDrag();
            ClosePileViewer();
            CloseCardDetail();
            CloseInspectTooltip();

            EndTurnResult res = _session.Forfeit();
            if (!res.Success)
            {
                SetLog(res.Message);
                return;
            }

            _lastSnapshot = _session.GetSnapshot();
            _rig?.SyncBattleState(_lastSnapshot);
            RefreshBattleHud(_lastSnapshot, false);
            SetLog("Match forfeited.");
            CheckMatchOutcome();
        }

        public void OnSkip()
        {
            if (_isReplayMode)
            {
                PlayReplayToEnd();
                return;
            }

            SkipActiveAnimations();
        }

        public void SkipActiveAnimations()
        {
            DOTween.Kill(transform, true);
            if (_rig != null)
            {
                DOTween.Kill(_rig.transform, true);
            }
            if (skillBannerGroup != null)
            {
                skillBannerGroup.DOKill();
                skillBannerGroup.alpha = 0f;
                skillBannerGroup.gameObject.SetActive(false);
                _skillBannerTimer = 0f;
            }

            if (_lastSnapshot != null)
            {
                _rig?.SyncBattleState(_lastSnapshot);
                RefreshBattleHud(_lastSnapshot, false);
            }
            SetLog("Animations skipped.");
        }

        public void EnterReplayMode(BattleReplayPlayer player)
        {
            if (player == null || !player.IsValidLog || player.Session == null) return;

            DetachActiveSessionLogs();
            CancelActiveDrag();
            ClosePileViewer();
            CloseCardDetail();
            CloseInspectTooltip();

            _isReplayMode = true;
            _isDeployPhase = false;
            _isResultShown = false;
            _replayAutoPlay = false;
            _replayAutoTimer = 0f;
            _replayPlayer = player;
            _recordedSession = null;
            _session = player.Session;
            _session.LogsAppended += OnSessionLogsAppended;

            if (deployBarRoot != null) deployBarRoot.SetActive(false);
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);
            if (endTurnButton != null)
            {
                endTurnButton.interactable = false;
                endTurnButton.gameObject.SetActive(false);
            }
            if (replayBarRoot != null) replayBarRoot.SetActive(true);

            InitializeTrackedDeckPiles(player.Log?.InitialConfig?.DeckCards);
            _cardsPlayedCount = 0;
            _processedLogCount = 0;
            ProcessNewLogs(_session.LogEntries);
            _lastSnapshot = _session.GetSnapshot();
            Time.timeScale = CurrentSpeedScale;

            _rig?.SetHexHighlights(null, null, false, null, _lastSnapshot);
            _rig?.SyncBattleState(_lastSnapshot);
            RefreshBattleHud(_lastSnapshot, false);
            RefreshReplayUi($"STEP 0/{player.TotalActionCount}  •  TURN {_lastSnapshot.Turn}  •  READY");
            SetLog($"Replay loaded ({player.TotalActionCount} steps).");
        }

        public bool StepReplayForward()
        {
            if (!_isReplayMode || _replayPlayer == null) return false;
            if (!_replayPlayer.HasMoreSteps)
            {
                _replayAutoPlay = false;
                CompleteReplayPlayback();
                return false;
            }

            int nextIdx = _replayPlayer.CurrentActionIndex;
            ReplayActionRecord nextAction = _replayPlayer.Log != null && _replayPlayer.Log.Actions != null && nextIdx < _replayPlayer.Log.Actions.Count
                ? _replayPlayer.Log.Actions[nextIdx]
                : null;

            ReplayStepResult step = _replayPlayer.StepForward();
            if (!step.Success)
            {
                _replayAutoPlay = false;
                RefreshReplayUi($"REPLAY ERROR: {step.FailureReason}");
                SetLog(step.Message);
                return false;
            }

            if (nextAction != null && nextAction.CommandType == ReplayCommandType.PlayCard)
            {
                _cardsPlayedCount++;
            }

            ReconcilePilesWithSnapshot(_session.GetSnapshot());
            _lastSnapshot = _session.GetSnapshot();
            _rig?.SyncBattleState(_lastSnapshot);
            RefreshBattleHud(_lastSnapshot, true);

            string cmdLabel = nextAction != null ? FormatReplayCommand(nextAction) : step.ExecutedCommand?.ToString();
            RefreshReplayUi($"STEP {_replayPlayer.CurrentActionIndex}/{_replayPlayer.TotalActionCount}  •  TURN {_lastSnapshot.Turn}  •  {cmdLabel}");
            SetLog($"Replay step {_replayPlayer.CurrentActionIndex}/{_replayPlayer.TotalActionCount}: {cmdLabel}");

            if (!_replayPlayer.HasMoreSteps || _session.Outcome != BattleOutcome.Ongoing)
            {
                _replayAutoPlay = false;
                CompleteReplayPlayback();
            }
            return true;
        }

        public void ToggleReplayAutoPlay()
        {
            if (!_isReplayMode || _replayPlayer == null) return;
            if (!_replayPlayer.HasMoreSteps)
            {
                _replayAutoPlay = false;
                RefreshReplayUi($"COMPLETE  •  {_replayPlayer.TotalActionCount}/{_replayPlayer.TotalActionCount}");
                return;
            }

            _replayAutoPlay = !_replayAutoPlay;
            _replayAutoTimer = 0f;
            RefreshReplayUi(_replayAutoPlay
                ? $"AUTOPLAY {_replayPlayer.CurrentActionIndex}/{_replayPlayer.TotalActionCount}  •  TURN {_replayPlayer.CurrentTurn}"
                : $"PAUSED {_replayPlayer.CurrentActionIndex}/{_replayPlayer.TotalActionCount}  •  TURN {_replayPlayer.CurrentTurn}");
        }

        public ReplayVerificationResult PlayReplayToEnd()
        {
            if (!_isReplayMode || _replayPlayer == null) return null;
            _replayAutoPlay = false;

            ReplayVerificationResult result = _replayPlayer.PlayAll();
            _cardsPlayedCount = CountRecordedCardPlays(_replayPlayer.Log);
            ReconcilePilesWithSnapshot(_session.GetSnapshot());
            _lastSnapshot = _session.GetSnapshot();
            _rig?.SyncBattleState(_lastSnapshot);
            RefreshBattleHud(_lastSnapshot, false);

            if (!result.Success)
            {
                RefreshReplayUi($"REPLAY FAILED: {result.FailureReason}");
                SetLog(result.Message);
                return result;
            }

            RefreshReplayUi($"VERIFIED {result.StepsExecuted}/{result.TotalSteps}  •  {result.ActualOutcome.ToString().ToUpperInvariant()}");
            CompleteReplayPlayback();
            return result;
        }

        public void RestartReplay()
        {
            if (!_isReplayMode || _replayPlayer == null) return;
            _replayAutoPlay = false;
            _nav?.ResultModal?.Close();
            DetachActiveSessionLogs();
            _replayPlayer.Reset();
            EnterReplayMode(_replayPlayer);
        }

        public void ExitReplay()
        {
            _replayAutoPlay = false;
            _isReplayMode = false;
            _replayPlayer = null;
            DetachActiveSessionLogs();
            _session = null;
            if (replayBarRoot != null) replayBarRoot.SetActive(false);
            _nav?.ShowScreen(UIScreenId.UI02_Lobby);
        }

        private void CompleteReplayPlayback()
        {
            RefreshReplayUi($"COMPLETE {_replayPlayer.CurrentActionIndex}/{_replayPlayer.TotalActionCount}  •  {_session.Outcome.ToString().ToUpperInvariant()}");
            CheckMatchOutcome();
        }

        private void RefreshReplayUi(string statusText)
        {
            if (replayStatusText != null && !string.IsNullOrEmpty(statusText))
            {
                replayStatusText.text = statusText;
            }
            if (replayAutoLabel != null)
            {
                replayAutoLabel.text = _replayAutoPlay ? "PAUSE" : "AUTO";
            }
            bool canStep = _replayPlayer != null && _replayPlayer.HasMoreSteps;
            if (replayStepButton != null) replayStepButton.interactable = canStep;
            if (replayToEndButton != null) replayToEndButton.interactable = canStep;
        }

        private static string FormatReplayCommand(ReplayActionRecord action)
        {
            if (action == null) return string.Empty;
            switch (action.CommandType)
            {
                case ReplayCommandType.PlayCard:
                    string half = action.PlayedHalf == CardHalfType.Terrain ? "TH" : "UH";
                    string card = string.IsNullOrEmpty(action.CardId) ? action.CardInstanceId : action.CardId;
                    return $"{card} ({half})";
                case ReplayCommandType.EndTurn:
                    return "END TURN";
                case ReplayCommandType.Forfeit:
                    return "FORFEIT";
                default:
                    return action.CommandType.ToString().ToUpperInvariant();
            }
        }

        private static int CountRecordedCardPlays(BattleReplayLog log)
        {
            if (log == null || log.Actions == null) return 0;
            int count = 0;
            for (int i = 0; i < log.Actions.Count; i++)
            {
                if (log.Actions[i] != null && log.Actions[i].CommandType == ReplayCommandType.PlayCard) count++;
            }
            return count;
        }

        private void CheckMatchOutcome()
        {
            if (_session == null || _isResultShown) return;
            if (_session.Outcome == BattleOutcome.Ongoing) return;

            _isResultShown = true;
            if (endTurnButton != null) endTurnButton.interactable = false;
            CloseCardDetail();
            ClosePileViewer();
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);

            BattleStateSnapshot snap = _session.GetSnapshot();
            int totalDmg = 0;
            int totalHeal = 0;
            bool forfeited = false;
            IReadOnlyList<BattleLogEntry> logs = _session.LogEntries;
            for (int i = 0; i < logs.Count; i++)
            {
                if (logs[i].Action == BattleLogAction.DamageDealt) totalDmg += logs[i].Value;
                else if (logs[i].Action == BattleLogAction.UnitHealed) totalHeal += logs[i].Value;
                else if (logs[i].Action == BattleLogAction.BattleEnded &&
                         string.Equals(logs[i].Detail, "Defeat:Forfeit", StringComparison.Ordinal))
                {
                    forfeited = true;
                }
            }

            int enemiesKo = 0;
            int enemiesTotal = snap.Enemies != null ? snap.Enemies.Count : 0;
            if (snap.Enemies != null)
            {
                for (int i = 0; i < snap.Enemies.Count; i++)
                {
                    if (!snap.Enemies[i].IsAlive) enemiesKo++;
                }
            }

            if (!_isReplayMode && _recordedSession != null)
            {
                _nav?.SaveLastMatchReplay(_recordedSession.BuildReplayLog());
            }

            int cardsCount = _isReplayMode && _replayPlayer != null
                ? CountRecordedCardPlays(_replayPlayer.Log)
                : _cardsPlayedCount;

            if (!_isReplayMode && _nav != null && _nav.IsRunBattleActive && _nav.RunController != null)
            {
                _nav.SubmitRunBattleOutcome(snap, totalDmg, totalHeal);
            }

            var sb = new StringBuilder();
            string modePrefix = _isReplayMode ? "[REPLAY] " : (forfeited ? "[FORFEIT] " : string.Empty);
            sb.AppendLine($"{modePrefix}Turns: {snap.Turn}  •  Cards: {cardsCount}  •  KO: {enemiesKo}/{enemiesTotal}");
            sb.AppendLine($"Damage: {totalDmg}  •  Heal: {totalHeal}");
            for (int i = 0; i < snap.Allies.Count; i++)
            {
                BattleUnitSnapshot a = snap.Allies[i];
                if (i > 0) sb.Append("  •  ");
                sb.Append($"{a.Name} {a.LiveHp}/{a.MaxHp}");
            }

            if (!_isReplayMode && _nav != null && _nav.IsRunBattleActive && _nav.RunController != null &&
                _nav.RunController.Summary != null)
            {
                RunSummary rs = _nav.RunController.Summary;
                sb.AppendLine();
                sb.Append($"Run: {rs.NodesCleared}/{rs.TotalNodes} Nodes  •  Powers {rs.AcquiredPowerIds.Count}  •  Deck {rs.FinalDeckCount}");
            }

            _nav?.ShowOutcomeModal(_session.Outcome, snap.Turn, cardsCount, sb.ToString().TrimEnd());
        }

        // ------------------------------------------------------------------
        // DRAW / DISCARD PILE VIEWER MODAL
        // ------------------------------------------------------------------
        public void OpenPileViewer(bool drawPile)
        {
            if (pileModalRoot == null) return;
            ReconcilePilesWithSnapshot(_lastSnapshot);

            List<CardInstanceSnapshot> source = drawPile ? _trackedDrawPile : _trackedDiscardPile;
            var displayList = new List<CardInstanceSnapshot>(source);
            if (drawPile)
            {
                displayList.Sort((a, b) => string.Compare(a.CardId, b.CardId, StringComparison.Ordinal));
            }
            else
            {
                displayList.Reverse(); // Most recently discarded first
            }

            if (pileTitleText != null)
            {
                string title = drawPile ? "DRAW PILE" : "DISCARD PILE";
                int count = _lastSnapshot != null
                    ? (drawPile ? _lastSnapshot.DrawPileCount : _lastSnapshot.DiscardPileCount)
                    : (_isDeployPhase && drawPile ? 12 : displayList.Count);
                pileTitleText.text = $"{title} ({count})";
            }

            if (_isDeployPhase && drawPile && displayList.Count == 0)
            {
                IReadOnlyList<DualPurposeCardDefinition> defs = BuildSessionDeck();
                for (int i = 0; i < defs.Count; i++)
                    displayList.Add(new CardInstanceSnapshot(new CardInstance($"PREVIEW_{i}", defs[i])));
            }

            if (pileEmptyText != null) pileEmptyText.gameObject.SetActive(displayList.Count == 0);

            if (pileCardPool != null)
            {
                for (int i = 0; i < pileCardPool.Length; i++)
                {
                    DualCardView cv = pileCardPool[i];
                    if (cv == null) continue;
                    bool show = i < displayList.Count;
                    cv.gameObject.SetActive(show);
                    if (show)
                    {
                        CardInstanceSnapshot item = displayList[i];
                        cv.BindSnapshot(item, _nav != null ? _nav.Atlas : null, null, null, null, null, true, OpenCardDetail);
                        cv.SetForceShowTitle(true);
                        cv.SetInteractable(true);
                    }
                }
            }

            pileModalRoot.SetActive(true);
        }

        public void ClosePileViewer()
        {
            if (pileModalRoot != null) pileModalRoot.SetActive(false);
        }

        // ------------------------------------------------------------------
        // HUD REFRESH
        // ------------------------------------------------------------------
        private void RefreshBattleHud(BattleStateSnapshot snap, bool animate)
        {
            if (snap == null) return;

            if (turnPillText != null)
            {
                string phaseName = snap.Phase == BattlePhase.PlayerTurn ? "PLAYER"
                    : snap.Phase == BattlePhase.EnemyTurn ? "ENEMY"
                    : snap.Phase.ToString().ToUpperInvariant();
                turnPillText.text = $"TURN {snap.Turn}  •  {phaseName}";
            }
            if (towerText != null)
                towerText.text = snap.TurnsUntilTowerTick <= 0 ? "TOWER: NOW" : $"TOWER: {snap.TurnsUntilTowerTick}";
            if (energyText != null) energyText.text = $"{snap.Energy}/{snap.MaxEnergy}";
            if (deckCountText != null) deckCountText.text = snap.DrawPileCount.ToString();
            if (discardCountText != null) discardCountText.text = snap.DiscardPileCount.ToString();

            var intentByEnemy = new Dictionary<string, EnemyIntentSnapshot>(StringComparer.Ordinal);
            if (snap.EnemyIntents != null)
            {
                for (int i = 0; i < snap.EnemyIntents.Count; i++)
                    intentByEnemy[snap.EnemyIntents[i].EnemyUnitId] = snap.EnemyIntents[i];
            }

            for (int i = 0; i < 3; i++)
            {
                bool hasEnemy = snap.Enemies != null && i < snap.Enemies.Count;
                BattleUnitSnapshot e = hasEnemy ? snap.Enemies[i] : null;
                bool alive = e != null && e.IsAlive;
                if (enemyHudRoots[i] != null) enemyHudRoots[i].SetActive(alive);
                if (!alive) continue;

                float ratio = Mathf.Clamp01((float)e.LiveHp / Mathf.Max(1, e.MaxHp));
                if (enemyHpFills[i] != null)
                {
                    if (animate) UITweenHelper.AnimateFill(enemyHpFills[i], ratio, 0.24f);
                    else enemyHpFills[i].fillAmount = ratio;
                }
                if (enemyHpTexts[i] != null)
                    enemyHpTexts[i].text = $"{e.LiveHp}/{e.MaxHp}";

                if (enemyBlockRoots[i] != null) enemyBlockRoots[i].SetActive(e.Block > 0);
                if (enemyBlockTexts[i] != null) enemyBlockTexts[i].text = e.Block.ToString();

                string enemyStat = FormatStatuses(e.Statuses);
                if (enemyStatusTexts[i] != null) enemyStatusTexts[i].text = enemyStat;
                if (enemyStatusRoots != null && i < enemyStatusRoots.Length && enemyStatusRoots[i] != null)
                    enemyStatusRoots[i].SetActive(!string.IsNullOrEmpty(enemyStat));

                if (intentByEnemy.TryGetValue(e.UnitId, out EnemyIntentSnapshot intent))
                {
                    if (enemyIntentTexts[i] != null)
                        enemyIntentTexts[i].text = FormatEnemyIntent(intent);
                    if (enemyIntentIcons[i] != null)
                    {
                        string iconKey = intent.Damage > 0 ? "ico_intent_atk" : "ico_intent_blk";
                        Sprite icon = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(iconKey) : null;
                        enemyIntentIcons[i].sprite = icon;
                        enemyIntentIcons[i].color = icon != null
                            ? Color.white
                            : (intent.IsStunned ? UIPalette.ElemVoid : (intent.Damage > 0 ? UIPalette.DangerRed : UIPalette.BlockCyan));
                    }
                }
            }

            int allyBadgeCap = allyHpFills != null ? allyHpFills.Length : 0;
            for (int i = 0; i < allyBadgeCap; i++)
            {
                bool hasAlly = snap.Allies != null && i < snap.Allies.Count;
                BattleUnitSnapshot a = hasAlly ? snap.Allies[i] : null;
                bool showSlot = a != null && (i < 3 || a.IsAlive);
                if (allyHudRoots != null && i < allyHudRoots.Length && allyHudRoots[i] != null)
                    allyHudRoots[i].SetActive(showSlot);
                if (!showSlot) continue;

                float ratio = a.IsAlive ? Mathf.Clamp01((float)a.LiveHp / Mathf.Max(1, a.MaxHp)) : 0f;
                if (allyHpFills[i] != null)
                {
                    if (animate) UITweenHelper.AnimateFill(allyHpFills[i], ratio, 0.24f);
                    else allyHpFills[i].fillAmount = ratio;
                }
                if (allyHpTexts[i] != null)
                    allyHpTexts[i].text = a.IsAlive
                        ? $"{a.LiveHp}/{a.MaxHp}"
                        : "KO";

                if (allyBlockRoots[i] != null) allyBlockRoots[i].SetActive(a.IsAlive && a.Block > 0);
                if (allyBlockTexts[i] != null) allyBlockTexts[i].text = a.Block.ToString();

                string allyStat = a.IsAlive ? FormatStatuses(a.Statuses) : string.Empty;
                if (allyStatusTexts[i] != null) allyStatusTexts[i].text = allyStat;
                if (allyStatusRoots != null && i < allyStatusRoots.Length && allyStatusRoots[i] != null)
                    allyStatusRoots[i].SetActive(!string.IsNullOrEmpty(allyStat));
            }

            RefreshHandCards(snap, animate);
        }

        private void RefreshHandCards(BattleStateSnapshot snap, bool animate)
        {
            if (_screenRootRect == null) _screenRootRect = transform as RectTransform;
            float canvasW = _screenRootRect != null ? _screenRootRect.rect.width : 1080f;
            _lastLayoutWidth = canvasW;
            bool wide = canvasW >= 980f;

            int visibleCount = !_isReplayMode && snap != null && snap.Hand != null
                ? Mathf.Min(handCards.Length, snap.Hand.Count)
                : 0;

            // Responsive hand row (4 cards or 5 cards via PWR_QUICK_DRAW) fitting both 9:16 1080px and 9:20 966px cleanly.
            bool fiveCards = visibleCount >= 5;
            float pitch = fiveCards ? (wide ? 202f : 186f) : (wide ? 250f : 232f);
            float scale = fiveCards ? (wide ? 0.88f : 0.80f) : (wide ? 1.00f : 0.94f);
            float centerOffset = (Mathf.Max(4, visibleCount) - 1) * 0.5f;

            for (int i = 0; i < handCards.Length; i++)
            {
                DualCardView view = handCards[i];
                if (view == null) continue;
                bool hasCard = i < visibleCount;
                view.gameObject.SetActive(hasCard);
                if (!hasCard) continue;

                CardInstanceSnapshot c = snap.Hand[i];
                view.BindSnapshot(c, _nav != null ? _nav.Atlas : null, OnCardBeginDrag, OnCardDrag, OnCardEndDrag, OnCardHover, true);
                if (view.GetComponent<UnityEngine.UI.Button>() is var btn && btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    CardInstanceSnapshot clickedSnap = c;
                    btn.onClick.AddListener(() => OpenCardDetail(clickedSnap));
                }
                view.SetInteractable(snap.Energy >= c.EnergyCost && snap.Outcome == BattleOutcome.Ongoing);
                float posX = (i - centerOffset) * pitch;
                float distNorm = (i - centerOffset);
                float yPos = -56f - Mathf.Abs(distNorm) * 4.5f;
                float rotZ = -distNorm * 0.75f;
                view.SetFanPose(new Vector2(posX, yPos), rotZ, scale, animate);
            }
        }

        public void OpenCardDetail(CardInstanceSnapshot cardSnap)
        {
            if (cardSnap == null || _draggingCard != null || cardDetailRoot == null || cardDetailView == null) return;
            cardDetailView.BindSnapshot(cardSnap, _nav != null ? _nav.Atlas : null, null, null, null, null, true);
            cardDetailView.SetForceShowTitle(true);
            cardDetailView.SetInteractable(true);

            DualPurposeCardDefinition def = cardSnap.Definition;
            if (cardDetailUhName != null)
                cardDetailUhName.text = def?.UnitHalf != null ? $"UNIT HALF  •  {def.UnitHalf.Name}" : "UNIT HALF";
            if (cardDetailUhDesc != null)
                cardDetailUhDesc.text = def?.UnitHalf != null ? def.UnitHalf.Description : "";
            if (cardDetailThName != null)
                cardDetailThName.text = def?.TerrainHalf != null ? $"TERRAIN HALF  •  {def.TerrainHalf.Name}" : "TERRAIN HALF";
            if (cardDetailThDesc != null)
                cardDetailThDesc.text = def?.TerrainHalf != null ? def.TerrainHalf.Description : "";

            cardDetailRoot.SetActive(true);
        }

        public void CloseCardDetail()
        {
            if (cardDetailRoot != null) cardDetailRoot.SetActive(false);
        }

        private static string ShortUnitName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (string.Equals(name, "Shadow Knight", StringComparison.OrdinalIgnoreCase)) return "KNIGHT";
            if (string.Equals(name, "Rune Golem", StringComparison.OrdinalIgnoreCase)) return "GOLEM";
            if (string.Equals(name, "Void Wisp", StringComparison.OrdinalIgnoreCase)) return "WISP";
            return name.ToUpperInvariant();
        }

        private static string FormatEnemyIntent(EnemyIntentSnapshot intent)
        {
            if (intent.IsStunned) return "STUN";
            string deb = intent.StatusToApply.HasValue ? $" +{ShortIntentStatus(intent.StatusToApply.Value)}" : string.Empty;
            if (intent.Damage > 0 && intent.Block > 0) return $"ATK {intent.Damage} +{intent.Block}B{deb}";
            if (intent.Damage > 0) return (intent.IsAoe ? $"AOE {intent.Damage}" : $"ATK {intent.Damage}") + deb;
            if (intent.Block > 0) return $"BLK +{intent.Block}{deb}";
            if (intent.StatusToApply.HasValue) return $"BUFF +{ShortIntentStatus(intent.StatusToApply.Value)}";
            return intent.Kind.ToString().ToUpperInvariant();
        }

        private static string FormatIntentStep(EnemyIntentStep step)
        {
            if (step == null) return "ATK";
            string deb = step.StatusType.HasValue ? $" +{ShortIntentStatus(step.StatusType.Value)}" : string.Empty;
            if (step.Damage > 0 && step.Block > 0) return $"ATK {step.Damage} +{step.Block}B{deb}";
            if (step.Damage > 0) return (step.IsAoe ? $"AOE {step.Damage}" : $"ATK {step.Damage}") + deb;
            if (step.Block > 0) return $"BLK +{step.Block}{deb}";
            if (step.StatusType.HasValue) return $"BUFF +{ShortIntentStatus(step.StatusType.Value)}";
            return step.Kind.ToString().ToUpperInvariant();
        }

        private static string ShortIntentStatus(BattleStatusType t)
        {
            switch (t)
            {
                case BattleStatusType.Poison: return "PSN";
                case BattleStatusType.Weak:   return "WK";
                case BattleStatusType.Slow:   return "SLW";
                case BattleStatusType.Daze:   return "DAZ";
                case BattleStatusType.Warcry: return "ATK";
                default:                      return BattleInspectTooltip.FormatShortStatusCode(t);
            }
        }

        private static string FormatStatuses(IReadOnlyList<StatusSnapshot> statuses)
        {
            if (statuses == null || statuses.Count == 0) return string.Empty;
            var parts = new List<string>();
            for (int i = 0; i < statuses.Count; i++)
            {
                if (statuses[i].Type == BattleStatusType.Block) continue; // Block has its own Shield badge!
                string code = BattleInspectTooltip.FormatShortStatusCode(statuses[i].Type);
                parts.Add(statuses[i].RemainingTurns > 0 ? $"{code} {statuses[i].RemainingTurns}" : code);
            }
            if (parts.Count == 0) return string.Empty;
            if (parts.Count <= 2) return string.Join(" · ", parts);
            return $"{parts[0]} · {parts[1]} +{parts.Count - 2}";
        }

        private void OnToggleSpeed()
        {
            _speedIdx = (_speedIdx + 1) % 2;
            bool paused = _nav != null && _nav.Overlays != null && _nav.Overlays.IsSettingsOpen;
            if (!paused)
            {
                Time.timeScale = CurrentSpeedScale;
            }
            if (speedLabel != null) speedLabel.text = _speedIdx == 0 ? "x1" : "x2";
            SetLog($"Battle Speed {SpeedMultiplier}x");
        }

        private void OnToggleCutscene()
        {
            _cutsceneOn = !_cutsceneOn;
            if (cutsceneLabel != null) cutsceneLabel.text = _cutsceneOn ? "FX ON" : "FX OFF";
        }

        private void SetLog(string msg)
        {
            if (combatLogText != null) combatLogText.text = msg;
            if (logPillGroup != null)
            {
                logPillGroup.DOKill();
                logPillGroup.gameObject.SetActive(!string.IsNullOrEmpty(msg));
                logPillGroup.alpha = 1f;
                _logHideTimer = 2.0f;
            }
        }

        private void OnDestroy()
        {
            DetachActiveSessionLogs();
            Time.timeScale = 1f;
        }

        private static void BindBtn(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                UITweenHelper.PunchButton(btn.transform, 0.08f, 0.15f);
                action?.Invoke();
            });
        }
    }
}
