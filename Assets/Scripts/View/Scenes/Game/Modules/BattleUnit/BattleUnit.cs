using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Color = UnityEngine.Color;

namespace Game
{
    

    public partial class BattleUnit : MonoBehaviour
    {
        private int _hpRecoverAfterWeak;
        public TextAnimatorMgr textAnim;
        public TextAnimatorMgr textAnimCritical;
        private GameObject _skillEffectObject;

        
        [Header("Debug only")] 
        public bool IsDragged = false;
        [SerializeField]
        private TextMeshProUGUI _debugHp;

        [SerializeField] private TextMeshProUGUI _debugBlock;

        [SerializeField, ReadOnly] public int ATK = 1;

        [SerializeField, ReadOnly]
        public Dictionary<BonusReason, UnitBonusStatData> BonusStat = new Dictionary<BonusReason, UnitBonusStatData>();

        [SerializeField, ReadOnly] public int HP = 1;
        private int _initMaxHP;
        [SerializeField, ReadOnly] private int _liveHP = 1;
        

        public int LiveHP
        {
            get => _liveHP;
            set
            {
                _liveHP = value;
                _debugHp.text = _liveHP.ToString();
                
                RefreshHpCircleBar();   
            }
        }

        [SerializeField, ReadOnly] public int _liveBLK = 0;

        public int LiveBLK
        {
            get => _liveBLK;
            set
            {
                _liveBLK = value;
                Logger.Info("Block changed!");
                _debugBlock.text = _liveBLK.ToString();

                if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Block))
                {
                    ApplyingStatusFxs[UnitStatusFXs.Block].value = _liveBLK;
                    if (ApplyingStatusFxs[UnitStatusFXs.Block].value <= 0)
                    {
                        RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Block }, false);
                    }
                    else
                    {
                        UnitCircle?.RefreshStats(UnitStatusFXs.Block, ApplyingStatusFxs[UnitStatusFXs.Block]);
                    }
                }

                RefreshHpCircleBar();
            }
        }

        [SerializeField, ReadOnly] public int SPD = 1;
        [SerializeField, ReadOnly] public int EQL = 1;
        public ElementType Element => UnitConfig is null ? ElementType.None : UnitConfig.unitInfo.element;
        [SerializeField, ReadOnly] public int MaxSpineSize = 0;
        public int MaxHp => HP;
        [SerializeField, ReadOnly] public bool isEnemy = false;

        [SerializeField, ReadOnly] public string ClientId = "";
        [SerializeField, ReadOnly] public string PrivateId = "";
        public string UniqueId => ClientId + "|" + PrivateId + "|" + (UnitConfig?.unitInfo.id ?? "");
        private UnitStackableFxAssetsManager _stackableFxAssetGetter;


        public Action<UnitStatusFXs> OnStatusFxChanged = null;

        private UnitAttackAction UnitAttackAction { get; set; }
        private BattleCell _currentCell;
        private bool _isFinalizingDamage;

        public BattleCell CurrentCell
        {
            get => _currentCell;
            set
            {
                _currentCell = value;
                RefreshLayerSortingOrder();
            }
        }

        private bool _shouldCounterAttack { get; set; }
        private int _counteredAttackDmg { get; set; }
        private SpineAnimator _baseSA, _effectSA, _statusSA;
        public bool SpineInitialized { get; private set; }

        public UnitConfig UnitConfig { get; private set; }
        private SkeletonDataAsset _originalSkeletonDataAsset { get; set; }

        private readonly Dictionary<StatusEffectAssetType, List<SpineAnimator>> _hangingFxSA =
            new Dictionary<StatusEffectAssetType, List<SpineAnimator>>();

        private readonly Dictionary<UnitStatusFXs, GameObject> _hangingFxObject =
            new Dictionary<UnitStatusFXs, GameObject>();

        private readonly Dictionary<UnitActionFx, GameObject> _hangingActionFxObject =
            new Dictionary<UnitActionFx, GameObject>();


        // Stats
        [Header("[DEBUG]")] [SerializeField, ReadOnly]
        private bool _hasTargetPreAttackActionTriggered = false;

        public float SpineAlpha
        {
            get
            {
                if (_baseSA == null) return -1;
                return _baseSA.alpha;
            }
            set
            {
                if (_baseSA == null) return;
                _baseSA.alpha = value;
            }
        }

        public int LastReceivedDamageValue { get; private set; }

        public readonly Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus> ApplyingStatusFxs =
            new Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus>();

        public readonly Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus> InitStatusFxs =
            new Dictionary<UnitStatusFXs, RSBattleUnitApplyingStatus>();

        [HideInInspector] public Game01 game01;
        [HideInInspector] public string layerName;
        private Dictionary<UnitSkillType, Dictionary<BattleCell, bool>> _plantedBomb;
         public UnitCircle UnitCircle;
        [HideInInspector] public UnitShard ApplyingUnitShard = null;


        private bool _isEndPhaseExecuting = false;
        private int _lastTerrainBLK = -1;

        public bool IsConfusing => ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Confused);

        private List<string> _revivedReasons = new List<string>();
        private int _trailblazerUnitCount = 3;
        private int _trailblazerPercentage = 0;
        
        [SerializeField, ReadOnly] public List<BattleCell> Links = new List<BattleCell>();
        public bool HasLink => Links.Count > 0;

        // Sub unit
        [SerializeField, ReadOnly] public bool IsSubUnit = false;
        [SerializeField, ReadOnly] public bool HasSubUnitElementalBonus = false;
        public BattleUnit Protector { get; private set; }
        public BattleUnit ProtectingTarget { get; private set; }
        public readonly Dictionary<RSPoint, string> ElementProofFactorIdByLocation = new Dictionary<RSPoint, string>();
        public bool HasElementProof => ElementProofFactorIdByLocation.Any();
        
        private List<GameObject> _fxObj = new List<GameObject>();
        [Button]
        public void TestAnimFx()
        {
            StartCoroutine(DamageAnim(
                new List<Dictionary<int, float>> { new Dictionary<int, float> { { 0, 0 } } },
                true,
                damageReason: DamageReason.RedBlash
            ));
        }

        private bool _shouldBlinking = true;

        //list have status FX to at the start of the next turn's Action Phase (logic of U-65)
        public List<StructStatusFX> applyStatusFxsNextTurn = new List<StructStatusFX>();

        Dictionary<string, UnitActionFx> firstActionBattle = new()
        {
            { "T-01", UnitActionFx.Out },
            { "T-02", UnitActionFx.Out },
            { "T-03", UnitActionFx.Out },
            { "T-04", UnitActionFx.Out },
            { "T-05", UnitActionFx.Attack },
            { "T-10", UnitActionFx.Attack },
            { "T-11", UnitActionFx.Attack },
            { "T-13", UnitActionFx.Attack }
        };
        Dictionary<string, UnitActionFx> secondActionBattle = new()
        {
            { "T-01", UnitActionFx.In },
            { "T-02", UnitActionFx.In },
            { "T-03", UnitActionFx.In },
            { "T-04", UnitActionFx.In },
        };

        /// <summary>
        /// Init unit stat (config, initFx)...
        /// </summary>
        /// <param name="initUnitData"></param>
        /// <exception cref="ArgumentException"></exception>
        public void Init(InitUnitData initUnitData)
        {

            UnitConfig = initUnitData.unitConfig
                         ?? Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == initUnitData.unitId)
                         ?? throw new ArgumentException($"UnitId [{initUnitData.unitId}] not found!!!");
            InitStatusFxs.Clear();
            InitStatusFxs.AddRange(initUnitData.initStatusFxs);
            _counteredAttackDmg = 0;

            //update star from custom storage
            if (initUnitData.customStorage is not null)
            {
                if (UnitConfig.resource is not null)
                {
                    var currentLiveStat = initUnitData.customStorage?.unitLiveStats?.FirstOrDefault(x =>
                        x?.userResourceId == UnitConfig.resource.Id);
                    if (currentLiveStat != null) UnitConfig.star = currentLiveStat.star;
                }
                else
                {
                    var currentLiveStat = initUnitData.customStorage?.unitLiveStats?.FirstOrDefault(x =>
                        x?.id == UnitConfig.unitInfo.id);
                    if (currentLiveStat != null) UnitConfig.star = currentLiveStat.star;
                }
            }

            var liveStat = initUnitData.initType switch
            {
                UnitInitType.PvpGuest => UnitConfig?.resource is not null
                    ? UnitConfig.unitInfo.liveStat2(UnitConfig.resource.Id, initUnitData.customStorage)
                    : UnitConfig.unitInfo.liveStat(initUnitData.customStorage),
                _ => UnitConfig?.resource is not null
                    ? UnitConfig.unitInfo.liveStat2(UnitConfig.resource.Id, initUnitData.customStorage)
                    : UnitConfig.unitInfo.liveStat(initUnitData.customStorage)
            };
            ATK = liveStat["atk"];
            HP = liveStat["hp"];
            SPD = liveStat["spd"];
            EQL = liveStat["eql"];
            const int MIN_ATK = 1;
            const int MIN_HP = 1;
            const int MIN_SPD = 0;

            var newATK = Math.Max(
                Common.round(ATK * initUnitData.powerMultipler)
                + Common.round(ATK * initUnitData.increasedAtkMultipler),
                MIN_ATK);
            var newHP = Math.Max(
                Common.round(HP * initUnitData.powerMultipler)
                + Common.round(HP * initUnitData.increasedMaxHpMultipler),
                MIN_HP);
            var newSPD = Math.Max(
                SPD + Common.round(SPD * initUnitData.increasedSpdMultiplier),
                MIN_SPD);
            LiveHP = Common.round((initUnitData.customHpPercentage != null
                ? initUnitData.customHpPercentage.Value
                : 1) * newHP);

            game01?.ActionLogger.Info(
                $"[{UnitConfig.unitInfo.id}][INIT_UNIT] (x{initUnitData.powerMultipler}) (ATK = {liveStat["atk"]} -> {newATK}, SPD = {liveStat["spd"]} -> {newSPD}), MAX_HP = {liveStat["hp"]} -> {newHP}, CURRENT_HP = {LiveHP}");

            ATK = newATK;
            SPD = newSPD;
            HP = newHP;

            if (_baseSA != null)
            {
                _baseSA.Destroy();
                _baseSA = null;
            }

            StartCoroutine(Common.loadSkeleton(UnitConfig.unitInfo.skeletonAssetUri, OnSkeletonLoaded));
            if (!Common.gameConfig.OriginalStatInPvP ||
                initUnitData.initType is not (UnitInitType.PvpGuest or UnitInitType.PvpHost)) return;
            liveStat = UnitConfig.unitInfo.liveStat2(null);
            ATK = liveStat["atk"];
            HP = liveStat["hp"];
            SPD = liveStat["spd"];
            EQL = liveStat["eql"];

        }
private void OnDisable() {
    foreach(var e in _fxObj) {
        if(e != null && !e.IsDestroyed()){
            Destroy(e);
        }
    }
    _fxObj.Clear();
}
        private void OnDestroy()
        {
            // effectDataAsset.ForEach(Resources.UnloadAsset);
            //  damageEffectDataAssets.ForEach(Resources.UnloadAsset);
            //  Resources.UnloadAsset(lightEffectDataAsset);
        }

        public void Init(BattleUnitData data)
        {
            UnitConfig = Common.gameConfig.Units.First(x => x.unitInfo.id == data.id.ToString());
            StartCoroutine(Common.loadSkeleton(UnitConfig.unitInfo.skeletonAssetUri, OnSkeletonLoaded));
            foreach (var item in game01.battleCells.Where(item => item.location.Equals(data.location)))
            {
                CurrentCell = item;
                CurrentCell.Unit = this;
                break;
            }

            ImportData(data);
        }

        private void Awake()
        {
            _stackableFxAssetGetter = GetComponent<UnitStackableFxAssetsManager>();
            ApplyingUnitShard = null;

            InitDebugInfo();
        }

        private void Update()
        {
            // if (_deadAnimation == null) return;
            //
            // if (_deadAnimation.update())
            // {
            //     _baseSA.setMaterialFloat("_FillAlpha", _deadAnimation.value);
            //     if (_deadAnimation.value >= 0.5f) SpineAlpha = (1.0f - _deadAnimation.value) * 2.0f;
            //
            // }
            // else
            // {
            //     _baseSA.setMaterialFloat("_FillAlpha", 1.0f);
            //     SpineAlpha = 0;
            //     _deadAnimation = null;
            // }
            return;
        }

        // private void OnMouseOver()
        // {
        //     if (game01 == null) return;
        //     if (game01 != null && game01.GameState != GameState.CommandPhase) return;
        //     if (IsDead) return;
        //
        //     MouseMgr.SetCursor(1);
        //     game01.GameHud.ShowUnitDetail(this);
        //
        // }
        //
        // private void OnMouseExit()
        // {
        //     if (game01 == null) return;
        //     if (game01 != null && game01.GameState != GameState.CommandPhase) return;
        //     MouseMgr.SetCursor(0);
        //     game01.GameHud.HideUnitDetail();
        //
        // }

        public void DestroyInGame()
        {
            if (_baseSA != null)
            {
                _baseSA.Destroy();
                _baseSA = null;
            }

            UnitConfig = null;
            CurrentCell = null;
            _plantedBomb = null;
            UnitCircle = null;
            ApplyingStatusFxs.Clear();
            game01 = null;
        }

        public BattleUnit Duplicate(Vector3? position = null)
        {
            var obj = Common.duplicateObject(this.gameObject, position).GetComponent<BattleUnit>();
            obj.ReInvalidate(this);
            obj._baseSA.skeletonAnimation.name = "BattleUnitSpine";
            obj._baseSA.SetAnimation("idle");
            obj._baseSA.setSkin(0);
            obj.RefreshLayerSortingOrder("Battle");
            obj._baseSA.Reload();
            obj.ResetSpineColor();
            if (_currentCell != null) // spawm unit in Battle Unit
            {
                //change layer to battle -> camera battle unit can see it
                Common.setRenderLayer(obj.gameObject, "Battle");
            }
            return obj;
        }

        private void ReInvalidate(BattleUnit srcObj)
        {
            UnitConfig = srcObj.UnitConfig;
            _skillEffectObject?.SetActive(false);

            for (var i = 0; i < gameObject.transform.childCount; i++)
            {
                if (gameObject.transform.GetChild(i).gameObject.name == "BattleUnitSpine")
                {
                    Destroy(gameObject.transform.GetChild(i).gameObject);
                    this.MaxSpineSize = 0;
                    _baseSA = null;
                    _baseSA = new SpineAnimator(srcObj._originalSkeletonDataAsset, this.transform, this.MaxSpineSize);
                }
                else if (gameObject.transform.GetChild(i).gameObject.name.Contains("(Clone)"))
                {
                    gameObject.transform.GetChild(i).gameObject.SetActive(false);
                }
                else if (gameObject.transform.GetChild(i).gameObject.name.Contains("TextEffect"))
                {
                    var textEffect = gameObject.transform.GetChild(i).gameObject;
                    for (var j = 0; j < textEffect.transform.childCount; j++)
                    {
                        if (textEffect.transform.GetChild(j).gameObject.name != "Offset") continue;
                        var offsetObj = textEffect.transform.GetChild(j).gameObject;
                        for (var k = 0; k < offsetObj.transform.childCount; k++)
                        {
                            Destroy(offsetObj.transform.GetChild(k).gameObject);
                        }
                    }
                }
            }

        }

        private void InitDebugInfo()
        {
            // Hide placeholder "???" debug HP/block labels in offline/non-dev builds.
            const bool showDebug = false;
            if (_debugHp != null) _debugHp.gameObject.SetActive(showDebug);
            if (_debugBlock != null) _debugBlock.gameObject.SetActive(showDebug);
        }
    }
}
