using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Game.Core;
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
        [SerializeField] private TMPro.TextMeshProUGUI combatLogText;
        [SerializeField] private UnityEngine.UI.Button speedButton;
        [SerializeField] private TMPro.TextMeshProUGUI speedLabel;
        [SerializeField] private UnityEngine.UI.Button cutsceneButton;
        [SerializeField] private TMPro.TextMeshProUGUI cutsceneLabel;
        [SerializeField] private UnityEngine.UI.Button perfButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button endTurnButton;

        [Header("Deploy Bar")]
        [SerializeField] private GameObject deployBarRoot;
        [SerializeField] private TMPro.TextMeshProUGUI deployHintText;
        [SerializeField] private UnityEngine.UI.Button readyButton;
        [SerializeField] private UnityEngine.UI.Button resetDeployButton;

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
        [SerializeField] private UnityEngine.UI.Image[] enemyBadgeHighlights = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyHpTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyIntentTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private UnityEngine.UI.Image[] enemyIntentIcons = new UnityEngine.UI.Image[3];
        [SerializeField] private GameObject[] enemyBlockRoots = new GameObject[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyBlockTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] enemyStatusTexts = new TMPro.TextMeshProUGUI[3];

        [Header("Ally HUDs (3)")]
        [SerializeField] private RectTransform[] allyBadgeRects = new RectTransform[3];
        [SerializeField] private UnityEngine.UI.Button[] allyBadgeButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private UnityEngine.UI.Image[] allyBadgeHighlights = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] allyHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyHpTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private GameObject[] allyBlockRoots = new GameObject[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyBlockTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] allyStatusTexts = new TMPro.TextMeshProUGUI[3];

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
        private BattleSession _session;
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
        private RectTransform _screenRootRect;
        private float _lastLayoutWidth = -1f;

        // Drag state
        private DualCardView _draggingCard;
        private int _draggingSlotIndex = -1;
        private Transform _draggingOriginalParent;
        private readonly HashSet<HexCoord> _validDragCoords = new HashSet<HexCoord>();
        private readonly Dictionary<HexCoord, CardPlayResult> _validDragResults = new Dictionary<HexCoord, CardPlayResult>();
        private HexCoord? _hoveredCoord;
        private bool _hoveredValid;

        public BattleSession Session => _session;
        public bool IsDeployPhase => _isDeployPhase;
        public bool IsResultShown => _isResultShown;
        public IReadOnlyList<DeploymentSlot> PendingDeployments => _deploySlots;
        public IReadOnlyList<CardInstanceSnapshot> TrackedDrawPile => _trackedDrawPile;
        public IReadOnlyList<CardInstanceSnapshot> TrackedDiscardPile => _trackedDiscardPile;
        public bool IsPileModalOpen => pileModalRoot != null && pileModalRoot.activeSelf;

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
            BindBtn(deckButton, () => OpenPileViewer(true));
            BindBtn(discardButton, () => OpenPileViewer(false));
            BindBtn(pileCloseButton, ClosePileViewer);
            BindBtn(cardDetailCloseButton, CloseCardDetail);
            BindBtn(speedButton, OnToggleSpeed);
            BindBtn(cutsceneButton, OnToggleCutscene);
            BindBtn(perfButton, () => _nav?.TogglePerfHud());
            BindBtn(settingsButton, () => _nav?.OpenSettingsModal());

            if (allyBadgeButtons != null)
            {
                for (int i = 0; i < allyBadgeButtons.Length; i++)
                {
                    int idx = i;
                    if (allyBadgeButtons[i] != null)
                    {
                        allyBadgeButtons[i].onClick.RemoveAllListeners();
                        allyBadgeButtons[i].onClick.AddListener(() => OnAllyBadgeClicked(idx));
                    }
                }
            }

            if (pileModalRoot != null) pileModalRoot.SetActive(false);
            if (cardDetailRoot != null) cardDetailRoot.SetActive(false);
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);
            if (logPillGroup != null) { logPillGroup.alpha = 0f; logPillGroup.gameObject.SetActive(false); }
            _screenRootRect = transform as RectTransform;
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.25f);
            EnterDeployPhase();
        }

        public void Hide()
        {
            CancelActiveDrag();
            ClosePileViewer();
            CloseCardDetail();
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

            if (!_isDeployPhase) return;
            if (IsPileModalOpen || (cardDetailRoot != null && cardDetailRoot.activeSelf)) return;

            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Camera cam = Camera.main;
                if (cam == null || _rig == null) return;
                Vector2 screenPos = pointer.position.ReadValue();
                Ray ray = cam.ScreenPointToRay(screenPos);
                if (_rig.TryGetCoordAtRay(ray, out HexCoord coord, out string hitUnitId))
                {
                    HandleDeployBoardClick(coord, hitUnitId);
                }
            }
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
            float minX = -halfW + 115f;
            float maxX = halfW - 115f;
            float enemyMinY = 60f;
            float enemyMaxY = halfH - 168f;
            float allyMinY = -halfH + 435f;
            float allyMaxY = -40f;

            // Project Enemy badges cleanly above enemy heads
            EnemyDeploymentSlot[] defEnemies = EnemyCatalog.CreateQuickMatchSlots();
            var eTargets = new Vector2[3];
            var eActive = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                string uid = null;
                if (_session != null && _lastSnapshot != null && i < _lastSnapshot.Enemies.Count)
                {
                    if (!_lastSnapshot.Enemies[i].IsAlive) continue;
                    uid = _lastSnapshot.Enemies[i].UnitId;
                }
                else if (_isDeployPhase && i < defEnemies.Length)
                {
                    uid = defEnemies[i].EnemyId;
                }

                if (string.IsNullOrEmpty(uid) || enemyBadgeRects == null || i >= enemyBadgeRects.Length || enemyBadgeRects[i] == null) continue;
                if (_rig.TryGetUnitWorldAnchors(uid, out _, out Vector3 headWorld))
                {
                    Vector3 sp = cam.WorldToScreenPoint(headWorld + new Vector3(0f, 0.72f, 0f));
                    if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_screenRootRect, sp, null, out Vector2 local))
                    {
                        eTargets[i] = new Vector2(Mathf.Clamp(local.x, minX, maxX), Mathf.Clamp(local.y, enemyMinY, enemyMaxY));
                        eActive[i] = true;
                    }
                }
            }
            ResolveBadgeOverlap(eTargets, eActive, 210f, 92f);
            for (int i = 0; i < 3; i++)
                if (eActive[i] && enemyBadgeRects[i] != null)
                    enemyBadgeRects[i].anchoredPosition = new Vector2(eTargets[i].x, Mathf.Clamp(eTargets[i].y, enemyMinY, enemyMaxY));

            // Project Ally badges cleanly below hero feet
            var aTargets = new Vector2[3];
            var aActive = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                string uid = null;
                if (_session != null && _lastSnapshot != null && i < _lastSnapshot.Allies.Count)
                {
                    uid = _lastSnapshot.Allies[i].UnitId;
                }
                else if (_isDeployPhase && _deploySlots != null && i < _deploySlots.Length)
                {
                    uid = _deploySlots[i].HeroId;
                }
                if (string.IsNullOrEmpty(uid) || allyBadgeRects == null || i >= allyBadgeRects.Length || allyBadgeRects[i] == null) continue;
                if (_rig.TryGetUnitWorldAnchors(uid, out Vector3 feetWorld, out _))
                {
                    Vector3 sp = cam.WorldToScreenPoint(feetWorld + new Vector3(0f, -0.02f, -0.40f));
                    if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_screenRootRect, sp, null, out Vector2 local))
                    {
                        aTargets[i] = new Vector2(Mathf.Clamp(local.x, minX, maxX), Mathf.Clamp(local.y, allyMinY, allyMaxY));
                        aActive[i] = true;
                    }
                }
            }
            ResolveBadgeOverlap(aTargets, aActive, 210f, 58f);
            for (int i = 0; i < 3; i++)
                if (aActive[i] && allyBadgeRects[i] != null)
                    allyBadgeRects[i].anchoredPosition = new Vector2(aTargets[i].x, Mathf.Clamp(aTargets[i].y, allyMinY, allyMaxY));
        }

        private static void ResolveBadgeOverlap(Vector2[] pts, bool[] active, float minDx, float minDy)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < pts.Length; i++)
                {
                    if (!active[i]) continue;
                    for (int j = i + 1; j < pts.Length; j++)
                    {
                        if (!active[j]) continue;
                        float dx = pts[j].x - pts[i].x;
                        float dy = pts[j].y - pts[i].y;
                        if (Mathf.Abs(dx) < minDx && Mathf.Abs(dy) < minDy)
                        {
                            float pushY = (dy >= 0f ? 1f : -1f) * (minDy - Mathf.Abs(dy)) * 0.52f;
                            pts[i].y -= pushY;
                            pts[j].y += pushY;
                        }
                    }
                }
            }
        }

        public void EnterDeployPhase()
        {
            _session = null;
            _lastSnapshot = null;
            _isDeployPhase = true;
            _isResultShown = false;
            _cardsPlayedCount = 0;
            _allDeckInstances.Clear();
            _trackedDrawPile.Clear();
            _trackedDiscardPile.Clear();
            _processedLogCount = 0;
            ClosePileViewer();
            if (dragPreviewRoot != null) dragPreviewRoot.SetActive(false);

            _deploySlots = BattleConfig.CreateDefaultAllySlots();
            _selectedDeployHeroId = _deploySlots[0].HeroId;

            if (deployBarRoot != null) deployBarRoot.SetActive(true);
            if (endTurnButton != null)
            {
                endTurnButton.interactable = false;
                endTurnButton.gameObject.SetActive(false);
            }

            ApplyDeployVisuals();
            SetLog("DEPLOY: Tap a Hero badge or tile, then an Ally hex to move. Tap READY!");
        }

        public void ResetDeployPositions()
        {
            if (!_isDeployPhase) return;
            _deploySlots = BattleConfig.CreateDefaultAllySlots();
            _selectedDeployHeroId = _deploySlots[0].HeroId;
            ApplyDeployVisuals();
            SetLog("Formation reset to default.");
        }

        public void ConfirmDeployAndStart()
        {
            if (!_isDeployPhase) return;
            _isDeployPhase = false;
            if (deployBarRoot != null) deployBarRoot.SetActive(false);
            if (endTurnButton != null)
            {
                endTurnButton.gameObject.SetActive(true);
                endTurnButton.interactable = true;
            }

            _seedCounter++;
            IReadOnlyList<DualPurposeCardDefinition> deckDefs = BuildSessionDeck();
            BattleConfig config = BattleConfig.CreateQuickMatch(
                seed: _seedCounter,
                customAllyDeployments: _deploySlots,
                customEnemyDeployments: EnemyCatalog.CreateQuickMatchSlots(),
                customDeck: deckDefs);

            _session = new BattleSession(config);
            _session.LogsAppended += OnSessionLogsAppended;

            // Index initial card instances matching BattleSession deterministic ID format CI_{i+1:D3}_{CardId}
            _allDeckInstances.Clear();
            _trackedDrawPile.Clear();
            _trackedDiscardPile.Clear();
            for (int i = 0; i < deckDefs.Count; i++)
            {
                DualPurposeCardDefinition def = deckDefs[i];
                string instId = $"CI_{i + 1:D3}_{def.CardId}";
                var snap = new CardInstanceSnapshot(new CardInstance(instId, def));
                _allDeckInstances[instId] = snap;
                _trackedDrawPile.Add(snap);
            }

            _processedLogCount = 0;
            ProcessNewLogs(_session.LogEntries);
            _lastSnapshot = _session.GetSnapshot();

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
        }

        private void ApplyDeployVisuals()
        {
            _rig?.SetDeployPreview(_deploySlots);

            HexCoord? selectedCoord = null;
            for (int i = 0; i < _deploySlots.Length; i++)
            {
                if (string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal))
                    selectedCoord = _deploySlots[i].Coord;
            }
            _rig?.SetHexHighlights(null, null, false, selectedCoord, null);

            if (turnPillText != null) turnPillText.text = "DEPLOY  •  PREP";
            if (towerText != null) towerText.text = "TOWER: 3";
            if (energyText != null) energyText.text = "3/3";
            if (deckCountText != null) deckCountText.text = "12";
            if (discardCountText != null) discardCountText.text = "0";
            if (deployHintText != null)
            {
                string hName = !string.IsNullOrEmpty(_selectedDeployHeroId) && HeroCatalog.ById.TryGetValue(_selectedDeployHeroId, out var h)
                    ? h.Name : "Hero";
                deployHintText.text = $"DEPLOY {hName.ToUpperInvariant()}  •  Tap Ally hex or READY";
            }

            // Show pre-battle preview HP/Block for Allies and Enemies cleanly
            var allyLookup = HeroCatalog.ById;
            for (int i = 0; i < 3; i++)
            {
                if (i < _deploySlots.Length && allyLookup.TryGetValue(_deploySlots[i].HeroId, out HeroDefinition h))
                {
                    if (allyHpFills[i] != null) allyHpFills[i].fillAmount = 1f;
                    if (allyHpTexts[i] != null) allyHpTexts[i].text = $"{h.MaxHp}/{h.MaxHp}";
                    if (allyBlockRoots[i] != null) allyBlockRoots[i].SetActive(h.StartingBlock > 0);
                    if (allyBlockTexts[i] != null) allyBlockTexts[i].text = h.StartingBlock.ToString();
                    if (allyStatusTexts[i] != null)
                        allyStatusTexts[i].text = string.Empty;
                    if (allyBadgeHighlights[i] != null)
                        allyBadgeHighlights[i].gameObject.SetActive(string.Equals(_deploySlots[i].HeroId, _selectedDeployHeroId, StringComparison.Ordinal));
                }
            }

            EnemyDeploymentSlot[] enemySlots = EnemyCatalog.CreateQuickMatchSlots();
            var enemyLookup = EnemyCatalog.ById;
            for (int i = 0; i < 3; i++)
            {
                if (enemyHudRoots[i] != null) enemyHudRoots[i].SetActive(true);
                if (i < enemySlots.Length && enemyLookup.TryGetValue(enemySlots[i].EnemyId, out EnemyDefinition e))
                {
                    if (enemyHpFills[i] != null) enemyHpFills[i].fillAmount = 1f;
                    if (enemyHpTexts[i] != null) enemyHpTexts[i].text = $"{e.MaxHp}/{e.MaxHp}";
                    if (enemyBlockRoots[i] != null) enemyBlockRoots[i].SetActive(false);
                    if (enemyIntentTexts[i] != null) enemyIntentTexts[i].text = $"ATK {e.Atk}";
                    if (enemyIntentIcons[i] != null)
                    {
                        Sprite icon = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get("ico_intent_atk") : null;
                        enemyIntentIcons[i].sprite = icon;
                        enemyIntentIcons[i].color = icon != null ? Color.white : UIPalette.DangerRed;
                    }
                    if (enemyStatusTexts[i] != null) enemyStatusTexts[i].text = string.Empty;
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
            }
            _processedLogCount = entries.Count;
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
            if (_session == null || _isDeployPhase || _isResultShown) return;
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
            if (_session == null || _isDeployPhase || _isResultShown) return false;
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
            if (_isDeployPhase || _session == null || _isResultShown || view == null || view.Snapshot == null) return;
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
                for (int i = 0; i < _lastSnapshot.Allies.Count; i++)
                    if (_lastSnapshot.Allies[i].IsAlive) { _rig?.PlayUnitActionPulse(_lastSnapshot.Allies[i].UnitId); break; }
                if (result.GeneratedLogs != null)
                {
                    for (int i = 0; i < result.GeneratedLogs.Count; i++)
                    {
                        if (result.GeneratedLogs[i].Action == BattleLogAction.DamageDealt && !string.IsNullOrEmpty(result.GeneratedLogs[i].TargetId))
                            _rig?.PlayUnitHitShake(result.GeneratedLogs[i].TargetId);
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
            if (_isDeployPhase || _session == null || _isResultShown) return;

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
            IReadOnlyList<BattleLogEntry> logs = _session.LogEntries;
            for (int i = 0; i < logs.Count; i++)
            {
                if (logs[i].Action == BattleLogAction.DamageDealt) totalDmg += logs[i].Value;
                else if (logs[i].Action == BattleLogAction.UnitHealed) totalHeal += logs[i].Value;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Turns: {snap.Turn}  •  Cards: {_cardsPlayedCount}");
            sb.AppendLine($"Damage: {totalDmg}  •  Heal: {totalHeal}");
            for (int i = 0; i < snap.Allies.Count; i++)
            {
                BattleUnitSnapshot a = snap.Allies[i];
                if (i > 0) sb.Append("  •  ");
                sb.Append($"{a.Name} {a.LiveHp}/{a.MaxHp}");
            }

            _nav?.ShowOutcomeModal(_session.Outcome, snap.Turn, _cardsPlayedCount, sb.ToString().TrimEnd());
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
            if (towerText != null) towerText.text = $"TOWER: {snap.TurnsUntilTowerTick}";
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

                if (enemyStatusTexts[i] != null)
                    enemyStatusTexts[i].text = FormatStatuses(e.Statuses);

                if (intentByEnemy.TryGetValue(e.UnitId, out EnemyIntentSnapshot intent))
                {
                    if (enemyIntentTexts[i] != null)
                    {
                        if (intent.IsStunned) enemyIntentTexts[i].text = "STUN";
                        else if (intent.Damage > 0 && intent.Block > 0) enemyIntentTexts[i].text = $"ATK {intent.Damage} +{intent.Block}B";
                        else if (intent.Damage > 0) enemyIntentTexts[i].text = intent.IsAoe ? $"AOE {intent.Damage}" : $"ATK {intent.Damage}";
                        else if (intent.Block > 0) enemyIntentTexts[i].text = $"BLK +{intent.Block}";
                        else enemyIntentTexts[i].text = intent.Kind.ToString().ToUpperInvariant();
                    }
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

            for (int i = 0; i < 3; i++)
            {
                bool hasAlly = snap.Allies != null && i < snap.Allies.Count;
                BattleUnitSnapshot a = hasAlly ? snap.Allies[i] : null;
                if (a == null) continue;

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

                if (allyStatusTexts[i] != null)
                    allyStatusTexts[i].text = FormatStatuses(a.Statuses);
            }

            RefreshHandCards(snap, animate);
        }

        private void RefreshHandCards(BattleStateSnapshot snap, bool animate)
        {
            if (_screenRootRect == null) _screenRootRect = transform as RectTransform;
            float canvasW = _screenRootRect != null ? _screenRootRect.rect.width : 1080f;
            _lastLayoutWidth = canvasW;
            bool wide = canvasW >= 980f;

            // Responsive fan on 156x236 raw-clean cards: zero overlap with Energy/Draw on left or EndTurn/Disc on right at both 9:16 & 9:20.
            float pitch = wide ? 166f : 148f;
            float scale = wide ? 1.00f : 0.90f;
            float[] ys = wide ? new[] { 20f, 28f, 28f, 20f } : new[] { 28f, 36f, 36f, 28f };
            float[] rots = { 1.8f, 0.6f, -0.6f, -1.8f };

            for (int i = 0; i < handCards.Length; i++)
            {
                DualCardView view = handCards[i];
                if (view == null) continue;
                bool hasCard = snap != null && snap.Hand != null && i < snap.Hand.Count;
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
                float posX = (i - 1.5f) * pitch;
                view.SetFanPose(new Vector2(posX, ys[i]), rots[i], scale, animate);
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

        private static string FormatStatuses(IReadOnlyList<StatusSnapshot> statuses)
        {
            if (statuses == null || statuses.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < statuses.Count; i++)
            {
                if (statuses[i].Type == BattleStatusType.Block) continue; // Block has its own Shield badge!
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(statuses[i].Type.ToString().ToUpperInvariant());
                if (statuses[i].RemainingTurns > 0) sb.Append(' ').Append(statuses[i].RemainingTurns);
            }
            return sb.ToString();
        }

        private void OnToggleSpeed()
        {
            _speedIdx = (_speedIdx + 1) % 2;
            Time.timeScale = _speedIdx == 0 ? 1f : 2f;
            if (speedLabel != null) speedLabel.text = _speedIdx == 0 ? "x1" : "x2";
            SetLog($"Battle Speed {(int)Time.timeScale}x");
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
