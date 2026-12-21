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


        private void OnSkeletonLoaded(string asset, string data, SkeletonDataAsset skeletonDataAsset)
        {
            _originalSkeletonDataAsset = skeletonDataAsset;
            _baseSA = new SpineAnimator(skeletonDataAsset, this.transform, this.MaxSpineSize, true)
            {
                skeletonAnimation =
                {
                    name = "BattleUnitSpine"
                }
            };
            _baseSA.SetAnimation("idle");
            _baseSA.setSkin(0);
            RefreshLayerSortingOrder();
            _baseSA.Reload();
            SpineInitialized = true;

            if (UnitConfig.unitInfo.id == "M-11") GameResources.Instance.GetFxPrefab(GameResourceFx.turtleEffect).SetActive(true);

            ResetSpineColor();
        }

        public void CleanUpSkillFx(bool shouldRelay = true)
        {
            Logger.Info("CleanUpSkillFx", UnitConfig.unitInfo.id);
            if (shouldRelay) game01.LogClearSkillFx(this);
            if (_skillEffectObject == null) return;
            Destroy(_skillEffectObject);
            _skillEffectObject = null;
        }

        private void RefreshLayerSortingOrder(string defaultLayerName = "Popup")
        {
            if (_baseSA == null) return;
            if (CurrentCell is null)
            {
                layerName = defaultLayerName;
                _baseSA.SetLayerSortingOrder(layerName, 0);
            }
            else
            {
                var isOddColumn = CurrentCell.location.X % 2 == 0;
                layerName = "Unit";
                layerName = isOddColumn switch
                {
                    true when CurrentCell.location.Y == 1 => "UnitT2",
                    true when CurrentCell.location.Y == -1 => "UnitB2",
                    false when CurrentCell.location.Y == 0 => "UnitT1",
                    _ => layerName
                };
                if (!isOddColumn && CurrentCell.location.Y == -1) layerName = "UnitB1";
                SetLayerSortingOrder(layerName, 0);
                 foreach(var e in _hangingFxObject.Values){
                    Common.SetSortingLayer(e, layerName, "10", null);
                }
                if(_skillEffectObject != null){
                     Common.SetSortingLayer(_skillEffectObject, layerName);
                }
            }
        }

        public void SetLayerSortingOrder(string layerName, int sortingOrder)
        {
            if (_baseSA == null) return;
            _baseSA.SetLayerSortingOrder(layerName, sortingOrder);

            var fxPrefabs = new List<GameResourceFx>()
            {
                GameResourceFx.waterEffect,
                GameResourceFx.turtleEffect,
                GameResourceFx.bearIceEffect,
                GameResourceFx.bearIceEffect2,
            };

            foreach (var fx in fxPrefabs)
            {
                var obj = GameResources.Instance.GetFxPrefab(fx);
                if(obj is null) continue; 
                if(fx == GameResourceFx.turtleEffect) Common.SetSortingLayer(obj, layerName, -1);
                else Common.SetSortingLayer(obj, layerName);
            }
        }

        public void SetRenderLayer(string layerName)
        {
            if (_baseSA == null) return;
            Common.setRenderLayer(gameObject, layerName);
        }

        public IEnumerator ToggleFadingAnimation(
            bool isFadeOut = true,
            SpineAnimatorFadeCompleteDelegate fadeCallback = null,
            Color? color = null,
            float duration = 0.5f)
        {
            if (_baseSA == null) yield break;
            yield return _baseSA.SetAnimateColor(isFadeOut, fadeCallback, color, duration);
        }

        public void SetSpineColor(Color color, float opacity)
        {
            _baseSA?.setFillColor(color, opacity);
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


        public void Flip(int side = 0)
        {
            var scale = transform.localScale;
            switch (side)
            {
                case > 0:
                    scale.x = (scale.x > 0 ? 1 : -1) * scale.x;
                    break;
                case < 0:
                    scale.x = (scale.x > 0 ? -1 : 1) * scale.x;
                    break;
                default:
                    scale.x *= -1;
                    break;
            }

            transform.localScale = scale;

            if (_skillEffectObject is not null)
                _skillEffectObject.transform.localScale =
                    new Vector3(transform.localScale.x < 0 ? -0.85f : 0.85f, 0.85f, 0.85f);

            textAnim.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(textAnim.transform.localScale.x),
                    textAnim.transform.localScale.y, textAnim.transform.localScale.z);
            textAnimCritical.transform.localScale = new Vector3(
                (transform.localScale.x < 0 ? -1 : 1) * Math.Abs(textAnimCritical.transform.localScale.x),
                textAnimCritical.transform.localScale.y, textAnimCritical.transform.localScale.z);
            _debugHp.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(_debugHp.transform.localScale.x),
                    _debugHp.transform.localScale.y, _debugHp.transform.localScale.z);
            _debugBlock.transform.localScale =
                new Vector3((transform.localScale.x < 0 ? -1 : 1) * Math.Abs(_debugHp.transform.localScale.x),
                    _debugHp.transform.localScale.y, _debugHp.transform.localScale.z);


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

        public IEnumerator ProcessStatusFxAnimation(SkeletonDataAsset skeletonDA)
        {
            
            // Logger.ConditionalInfo(skeletonDA, isTrue: skeletonDA == null);
            if (skeletonDA == null)
            {
                yield return game01.Helper.Delay(0.3f);
                yield break;
            }

            yield return Common.initEffectSpine(
                skeletonDA,
                transform,
                delayDestroy: 2,
                layerName: layerName.Replace("Unit", "Rune"),
                sortingOrder: 2,
                offsetY:0.5f,
                scale: new Vector3(isEnemy ? 1 : -1, 1, 1));

        }

        public void TogglePause(bool isPause)
        {
            if (IsDead) return;
            if (_baseSA == null) return;
            if (isPause) _baseSA.StopAnimation();
            else _baseSA.ResumeAnimation();
        }

        /// <summary>
        /// Toggle trạng thái hành động cho unit (khi đến lượt/khi kết thúc lượt)
        /// </summary>
        public void ToggleForAction(bool isAttacker, bool isStart)
        {
            if (CurrentCell == null) return;
            CurrentCell.ToggleForAction(isAttacker, isStart);
        }

        private List<BattleUnit> GetSurroundingUnits()
        {
            return CurrentCell == null
                ? new List<BattleUnit>()
                : CurrentCell.GetSurroundingUnits();
        }

        private List<BattleCell> GetSurroundingCells(int level = -1)
        {
            return CurrentCell == null
                ? new List<BattleCell>()
                : CurrentCell.GetSurroundingCells(level);
        }

        //========================

        public UnitLiveData LiveData(bool validateLiveHp = false)
        {
            var liveData = new UnitLiveData();
            var note = "";

            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Isolation))
            {
                foreach (var cell in GetSurroundingCells())
                {
                    // Nếu một Unit đứng sát cạnh hai Tô-tem, thì Unit đó chỉ được tính là gắn với Tô-tem xuất hiện trước,
                    // chứ không gắn với Tô-tem xuất hiện sau.
                    if (cell.WolfTotem is not null && Links.Any(c => c.location == cell.location))
                    {
                        liveData.TerrainBLK += cell.WolfTotem.block;
                    }

                    ;

                    if (cell.HasValidUnit || cell.Element == ElementType.None || cell.IsLocked) continue;
                    if (HasElementProof) continue;

                    //if using statusFx berserk -> not add affect By terrain element
                    var data = ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Berserk)
                        ? cell.GetUnitAffectsByElement(this, true)
                        : cell.GetUnitAffectsByElement(this);

                    if (data == null) continue;

                    liveData.ATK += data.atk;
                    liveData.MaxHP += data.maxHp;
                    liveData.SPD += data.spd;
                    liveData.RecoverHP += data.recoverHp;
                    liveData.TerrainBLK += data.blk;
                    liveData.DMG += data.dmg;
                    note += "\n" + data.note;
                }
            }

            var value = 0;
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);

                foreach (var status in applyingStatusKeys
                             .Where(status => ApplyingStatusFxs.ContainsKey(status))
                             .Where(status => !TryImmune(status, false)))
                {
                    switch (status)
                    {
                        case UnitStatusFXs.DarkFlame:
                            value = Common.round(ATK * 0.5f);
                            liveData.ATK += value;
                            note += "\n DarkFlame ATK +" + value;
                            break;
                        case UnitStatusFXs.Berserk:
                            value = Common.round(ATK * 0.6f);
                            liveData.ATK += value;
                            note += "\n Berserk ATK +" + value;
                            break;
                        case UnitStatusFXs.Warcry:
                            value = Common.round(HP * 0.2f);
                            liveData.MaxHP += value;
                            note += "\n Warcry MaxHP +" + value;
                            break;
                        case UnitStatusFXs.Slow:
                            value = Common.round(SPD * 0.3f);
                            liveData.SPD -= value;
                            note += "\n Slow SPD -" + value;
                            break;
                        case UnitStatusFXs.Haste:
                            value = Common.round(SPD * 0.3f);
                            liveData.SPD += value;
                            note += "\n Haste SPD +" + value;
                            break;

                        case UnitStatusFXs.Steel:
                            value = Common.round(ATK * 0.3f);
                            liveData.ATK += value;
                            note += "\n Steel ATK +" + value;
                            break;
                        case UnitStatusFXs.Disarm:
                            value = Common.round(ATK * 0.3f);
                            liveData.ATK -= value;
                            note += "\n Disarm ATK -" + value;
                            break;

                        case UnitStatusFXs.Weak:
                            value = Common.round(HP * 0.2f);
                            //liveData.MaxHP -= value;
                            note += "\n Weak MaxHP -" + value;
                            break;
                        case UnitStatusFXs.Isolation:
                            value = Common.round(SPD * 0.4f);
                            liveData.SPD -= value;
                            note += "\n Isolation SPD -" + value;
                            break;
                        case UnitStatusFXs.Frostbite:
                            LiveBLK = 0;
                            liveData.TerrainBLK = 0;
                            note += "\n Frostbite TerrainBLK=" + value;
                            break;
                        case UnitStatusFXs.Critical:
                        {
                            var applyingData = ApplyingStatusFxs[status];
                            liveData.CRI = applyingData.value;
                        }
                            break;
                    }
                }
            }

            if (validateLiveHp && LiveHP > HP + liveData.MaxHP) {
                LiveHP = HP + liveData.MaxHP;
            }
            if (_trailblazerPercentage > 0)
            {
                print(
                    $"Trailblazer increase atk {_trailblazerUnitCount}unit {_trailblazerPercentage}% {liveData.ATK}ATK");
                liveData.ATK += Common.round(liveData.ATK * ((float)_trailblazerPercentage / 100.0f));
                print($"==> {liveData.ATK}ATK");
            }

            var bonusHp = liveData.MaxHP;
            var bonusSpd = liveData.SPD;
            var bonusAtk = liveData.ATK;

            liveData.OriginalATK = ATK;
            liveData.OriginalHP = HP;
            liveData.OriginalSPD = SPD;
            liveData.LiveHP = LiveHP;
            liveData.LiveBLK = LiveBLK;
            liveData.MaxBLK = liveData.TerrainBLK;
            liveData.note = note;

            // Bonus stats
            foreach (var stat in BonusStat.Values)
            {
                switch (stat.type)
                {
                    case BonusType.Set:
                    {
                        liveData.OriginalATK = stat.Atk;
                        liveData.OriginalHP = stat.MaxHP;
                        liveData.OriginalSPD = stat.Spd;
                        break;
                    }
                    default:
                    {
                        bonusAtk += stat.Atk;
                        bonusHp += stat.MaxHP;
                        bonusSpd += stat.Spd;
                        break;
                    }
                }
            }

            liveData.ATK = Math.Clamp(liveData.OriginalATK + bonusAtk, 0, Math.Abs(liveData.OriginalATK + bonusAtk));
            liveData.MaxHP = Math.Clamp(liveData.OriginalHP + bonusHp, 0, Math.Abs(liveData.OriginalHP + bonusHp));
            liveData.SPD = Math.Clamp(liveData.OriginalSPD + bonusSpd, 0, Math.Abs(liveData.OriginalSPD + bonusSpd));
            liveData.PercentHP = (float)liveData.LiveHP / (float)liveData.MaxHP;
            return liveData;
        }


        private ReturnSet IsThunderRodCoverDamage(int dmg, BattleUnit enemy)
        {
            if (enemy == null) return new ReturnSet(false);

            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) return new ReturnSet(false);

            var result = (from item
                    in pillarCells
                select item.ThunderRod
                into pillar
                where pillar.HP > 0
                select pillar.IsDamageToDie(dmg)).ToList();

            return new ReturnSet(result.Count > 0, result);
        }

        private ReturnSet IsDarkEffigyCoverDamage(int dmg, BattleUnit enemy)
        {
            if (enemy == null) return new ReturnSet(false);
            var darkEffigyCells = Links.FindAll(cell => cell.DarkEffigy != null);
            if (darkEffigyCells.Count < 1) return new ReturnSet(false);
            var result = (from item
                    in darkEffigyCells
                          select item.DarkEffigy into darkEffigy
                          where !darkEffigy.Died
                          select darkEffigy).ToList();
            return new ReturnSet(result.Count() > 0, result);
        }

        /// <summary>
        /// Tính toán hành động gây dmg cho unit
        /// </summary>
        public RSCheckDamageDie CalculateDamageToDie(
            int dmg,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool ignoreElementBonus = false,
            bool forceCrit = false,
            bool forceMiss = false,
            bool ignoreBlock = false,
            bool forceNormalAtk = false
        )
        {

            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible))
            {
                game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][INVINCIBLE][Triggered]");
                return new RSCheckDamageDie(false, 0, LiveBLK, false, false);
            }

            var data = LiveData();
            var damageValue = Math.Abs(dmg);
            if (FirstDamage == null)
            {
                damageValue -= Common.round(game01.GetBuffFloatValue(RougelikeRelics.SacredTiara, this, damageValue));
            }

            //adjust damage by attacker element
            damageValue = ignoreElementBonus
                ? damageValue
                : CalculateDamageByAttackerElement(damageValue, attacker);
            var baseDamageValue = damageValue;

            //adjust damage by cover status
            if (damageReason == DamageReason.PhysicalAttack && attacker is not null)
            {
                var coverRs = TryCover(false);
                if (coverRs.result) damageValue += (int)coverRs.data;
            }

            //adjust damage by terrain DMG
            if (attacker != null && data.DMG > 0)
            {
                damageValue += Common.round(data.DMG * damageValue / 100.0f);
            }

            //evade and crit
            var shouldEvade = !forceNormalAtk && attacker is not null && attacker.CanEvade(this);
            var shouldCrit = !forceNormalAtk && attacker is not null && attacker.CanCrit(this);

            Logger.Info("Should crit = " + shouldCrit);
            Logger.Info("Should evade = " + shouldEvade);

            // Only miss when *forceCrit is false
            if ((shouldEvade || forceMiss) && !forceCrit)
            {
                shouldEvade = true;
                damageValue = 0;
                shouldCrit = false;
            }
            // Only crit when hit not miss or *forceCrit is true
            else if (shouldCrit || forceCrit)
            {
                shouldCrit = true;
                shouldEvade = false;
                damageValue = GetCritDmgValue(damageValue);
            }

            if (!shouldEvade)
            {
                damageValue -= Common.round(game01.GetBuffFloatValue(RougelikeRelics.SparrowUrn, this));
                damageValue =
                    Common.round(damageValue * (1 + game01.GetBuffFloatValue(RougelikeRelics.DominionArk, attacker)));
            }

            //calculation with BLOCK
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}] Dmg received after blocked = {damageValue} - {LiveBLK}");
            var finalLiveBLK = LiveBLK;
            if (!ignoreBlock && finalLiveBLK > 0)
            {
                finalLiveBLK -= damageValue;
                if (finalLiveBLK <= 0)
                {
                    damageValue = finalLiveBLK < 0 ? -finalLiveBLK : 0;
                    finalLiveBLK = 0;
                }
                else
                {
                    damageValue = 0;
                }
            }

            //check die or not
            var shouldDie = LiveHP <= damageValue;

            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][DMG_RESULT] {baseDamageValue} -> {damageValue}");
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}] Block left = {finalLiveBLK}");

            return new RSCheckDamageDie(
                shouldDie,
                damageValue,
                finalLiveBLK,
                shouldEvade,
                shouldCrit,
                baseDamageValue);
        }

        private int GetCritDmgValue(int damageHP = 0)
        {
            return Common.round(damageHP * 1.5f);
        }


        public IEnumerator DamageAnim(
            List<Dictionary<int, float>> dmgs,
            bool showDamage = true,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool playSound = true,
            bool isDie = false,
            bool isEvaded = false,
            float delay = 0f,
            bool showText = true,
            bool isTriggerAttack = false,
            int? overrideDamageSound = null
        )
        {
            foreach (var item in dmgs)
            {
                var damage = item.Keys.First();
                delay = item.Values.First();

                if (damage >= 0)
                {
                    yield return ShowDamageEffect(
                        showDamageEffect: showDamage,
                        damageReason: damageReason,
                        playSound: playSound,
                        overrideDamageSound: overrideDamageSound
                    );
                    _baseSA.SetAnimation("damage", false);

                    if (!isDie) _baseSA.addAnimation("idle", true);
                    var isShaking = isEvaded ? true : false;
                    if (showText)
                    {
                        var hpText = isEvaded ? "MISS" : $"-{damage}";
                        var fontSize = isEvaded ? 40 : (dmgs.Count == 1 ? 60 : 55);
                        UnityThread.executeCoroutine(ShowText(
                            hpText,
                            randomPosition: true,
                            fontSize: fontSize,
                            isNum: hpText != "MISS",
                            isShaking: isShaking,
                            color: !isTriggerAttack ? Color.red : Color.gray
                        ));
                    }
                }

                if (delay > 0)
                {
                    if (game01?.Helper != null) yield return game01.Helper.Delay(delay);
                    else if (Application.isEditor)
                    {
                        yield return new WaitForSeconds(delay);
                    }
                }
            }
        }


        public IEnumerator DamageProcess(
            int damage,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isDie = false,
            bool isEvaded = false,
            bool showDamageFx = true,
            int baseDamage = 0,
            bool isCritical = false,
            BattleUnit attacker = null,
            bool isTriggerAttack = false)
        {
            if (isEvaded && !this.isEnemy) game01.Evade(baseDamage, attacker);
            if (isCritical && this.isEnemy) game01.Crit(damage, attacker);

            yield return DamageAnim(
                new List<Dictionary<int, float>> { new Dictionary<int, float> { { damage, 0 } } },
                damageReason: damageReason,
                isDie: isDie,
                isEvaded: isEvaded,
                showDamage: showDamageFx,
                isTriggerAttack: isTriggerAttack);

            // LastReceivedDamageValue = damage;
            // LiveHP -= damage;
            // if (LiveHP <= 0 || isDie)
            // {
            //     LiveHP = 0;
            //     ProcessSkillFx(null);
            // }

            RefreshHpCircleBar();
        }

        public IEnumerator Damage(
            int dmg,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isTriggerAttack = false,
            RSCheckDamageDie customDamageData = null,
            bool forceCrit = false,
            bool forceMiss = false,
            bool critWithoutAdditionalDmg = false)
        {
            if (_baseSA == null || IsDead)
            {
                Logger.Info("Damage", "Unit died! No damage data available");
                yield break;
            }

            yield return DamageBegin(dmg, 
                attacker, 
                damageReason, 
                isTriggerAttack,
                customDamageData: customDamageData,
                forceCrit: forceCrit, 
                forceMiss: forceMiss,
                critWithoutAdditionalDmg: critWithoutAdditionalDmg);
            yield return DamageEnd();

        }

        private int CalculateDamageByAttackerElement(int dmg, BattleUnit attacker)
        {
            if (attacker is null || Element == attacker.Element) return dmg;
            switch ((int)attacker.Element + "" + (int)Element)
            {
                case "12": // Earth - Water
                case "23": // Water - Fire
                case "34": // FIre - WInd
                case "41": // Wind - Earth
                    return Common.round(dmg * 1.2f);
                case "21": // Water - Earth
                case "32": // Fire - Water
                case "43": // Wind - Fire
                case "14": // Earth- Wind
                    return Common.round(dmg * 0.8f);
                default:
                    return dmg;
            }
        }

        private IEnumerator DamagePillarBegin(int dmg, BattleUnit attackUnit)
        {
            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) yield break;

            foreach (var item in pillarCells)
            {
                var pillar = item.ThunderRod;
                if (pillar.HP <= 0) continue;

                var rs = pillar.IsDamageToDie(dmg);
                game01?.LogThunderRodDamage(pillar, rs.damageHp, rs.isDie);
                if (pillarCells.IndexOf(item) == pillarCells.Count - 1)
                    yield return pillar.DamageBegin(dmg, this, attackUnit);
                else StartCoroutine(pillar.DamageBegin(dmg, this, attackUnit));
            }
        }


        private IEnumerator DamagePillarEnd(BattleUnit attackUnit)
        {
            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) yield break;

            Logger.Info("(THUNDER ROD) broken!");

            foreach (var item in pillarCells)
            {
                var pillar = item.ThunderRod;
                if (pillarCells.IndexOf(item) == pillarCells.Count - 1) yield return pillar.DamageEnd(this, attackUnit);
                else StartCoroutine(pillar.DamageEnd(this, attackUnit));
            }
        }

        /// <summary>
        /// Thực hiện hành động gây dmg cho unit, kèm theo FX
        /// <para/> log? true
        /// </summary>

        public IEnumerator DamageBegin(
            int damageValue,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isTriggerAttack = false,
            bool showDamageFx = true,
            RSCheckDamageDie customDamageData = null,
            bool forceCrit = false,
            bool forceMiss = false,
            bool forceNormalAtk = false,
            bool isAttackAction = false,
            bool critWithoutAdditionalDmg = false
        )
        {
            if (_baseSA == null || IsDead) yield break;

            game01?.ActionLogger.Info(
                message:
                $"[{this.UnitConfig.unitInfo.id}][DMG]{(attacker != null ? $"(by {attacker.UnitConfig.unitInfo.id})" : "")}{(isTriggerAttack ? "[TRIGGERED]" : "")}");
            if (Protector != null)
            {
                StartCoroutine(Protector.ProtectAction());
                yield return Protector.Damage(
                    damageValue,
                    null,
                    damageReason,
                    isTriggerAttack: true,
                    forceCrit: forceCrit,
                    forceMiss: forceMiss);
                yield break;
            }

            var damageData = customDamageData;

            switch (isTriggerAttack)
            {
                // Tất cả Unit đồng minh mang trạng thái này sẽ được kết nối vào một chiếc vòng. 
                // Mỗi khi Unit mang trạng thái này nhận sát thương hay hồi phục, 
                // lượng sát thương hoặc hồi phục đó sẽ được chia đều cho tất cả những Unit cùng phe có mang trạng thái
                case false when ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection):
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    damageData.isTriggerAttack = false;
                    damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;

                    if (damageData.isEvaded) break;

                    var connectingUnits = GetHpConnectingUnits();
                    game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][HP_CONNECTION] Triggered");
                    var baseDamage = Common.round(damageData.damageHp * 1f / connectingUnits.Count);
                    yield return Spread(connectingUnits, damageData.damageHp, (unit, spreadValue) =>
                        unit.Damage(
                            Common.round(spreadValue),
                            null,
                            damageReason,
                            isTriggerAttack: true, 
                            forceCrit: false, 
                            forceMiss: false,
                            critWithoutAdditionalDmg: damageData.isCritical), true
                    );
                    damageData.damageHp = baseDamage;
                    break;
                }
                // Spread on first damage
                case false when Links.Count > 0 && GetVoodooDolls().Count > 0:
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    damageData.isTriggerAttack = false;
                    damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;

                    if (damageData.isEvaded) break;
                    
                    Debug.Log($"@dnntung ({UniqueId} <- {attacker?.UniqueId}) : Voodoo: " + damageData.damageHp + " - " + damageData.isCritical + " - " + damageData.isEvaded);
                    
                    // Spread by VoodooDoll
                    foreach (var link in GetVoodooDolls())
                    {
                        var baseDamage = link.GetSpreadValue(this, damageData.damageHp);
                        yield return link.Spread(this, damageData.damageHp, (unit, spreadValue) =>
                            {
                                return unit.Damage(
                                    Common.round(spreadValue),
                                    null,
                                    damageReason,
                                    isTriggerAttack: true, 
                                    forceCrit: false,
                                    forceMiss: false,
                                    critWithoutAdditionalDmg: damageData.isCritical);
                            }, true
                        );
                        damageData.damageHp = baseDamage;
                         if(LiveHP <= baseDamage){
                            damageData.isDead = true;
                        }
                        else{
                            damageData.isDead = false;
                        }
                    }
                    break;
                }
                default:
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    
                    break;
                }
            }
            
            Debug.Log($"@dnntung ({UniqueId} <- {attacker?.UniqueId}) : default: " + damageData.damageHp + " - " + damageData.isCritical + " - " + damageData.isEvaded);

            LiveBLK = damageData.liveBlk;
            damageData.isTriggerAttack = isTriggerAttack;
            damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;
            

            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][EVADED]", damageData.isEvaded);
            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][CRIT]", damageData.isCritical);


            // Covered by Star Fx
            if ((damageReason != DamageReason.WaterTerrain &&
                 damageReason != DamageReason.Poison &&
                 damageReason != DamageReason.Astronomy) &&
                attacker is not null
               )
            {
                TryCover(true);
            }

            // Covered by totem
            var rsPillar = IsThunderRodCoverDamage(damageData.damageHp, this);
            if (rsPillar.result)
            {
                game01?.ActionLogger.Info("> [TRIGGERED][THUNDER_ROD]");
                StartCoroutine(DamagePillarBegin(damageData.damageHp, attacker));
                damageData.damageHp = 0;
                damageData.isDead = false;
            }

            int dmgData = 0;
            CellDarkEffigy cellDarkEffigyTmp = null;
            // Cover by Dark Effigy
            if ((damageData.isDead || damageData.damageHp >= LiveHP) && !IsSubUnit)
            {
                var rsDarkEffigy = IsDarkEffigyCoverDamage(damageData.damageHp, this);
                if (rsDarkEffigy.result)
                {
                    cellDarkEffigyTmp = ((List<CellDarkEffigy>)rsDarkEffigy.data)[0];
                    if (!cellDarkEffigyTmp.Died)
                    {
                        cellDarkEffigyTmp.Died = true;
                        dmgData = damageData.damageHp;
                        damageData.damageHp = LiveHP - 1;
                        damageData.isDead = false;
                    }
                }
            }
            game01?.LogUnitDamages(new List<RSUnitDamageData>()
            {
                RSUnitDamageData.Init(UniqueId, damageData, attacker)
            }, damageReason);

            // Update stats
            if (_firstDamage == null) _firstDamage = damageData;
            if (_firstDamageInTurn == null) _firstDamageInTurn = damageData;
            _lastDamage = damageData;
            _lastDamageInTurn = damageData;

            if (isAttackAction)
            {
                if (_firstHit == null) _firstHit = damageData;
                if (_firstHitInTurn == null) _firstHitInTurn = damageData;
                _lastHit = damageData;
                _lastHitInTurn = damageData;
            }
            
            LastReceivedDamageValue = damageData.damageHp;
            LiveHP = Math.Max(LiveHP - damageData.damageHp, 0);

            // Run attack scene
            yield return DamageProcess(
                damageData.damageHp,
                damageReason,
                damageData.isDead,
                damageData.isEvaded,
                baseDamage: damageData.baseDamageHp,
                isCritical: damageData.isCritical);
            if (cellDarkEffigyTmp!=null)
            {
                StartCoroutine(cellDarkEffigyTmp.CoverUnitFromDeath(dmgData, this, attacker));
            }
            if (damageData.isCritical)
            {
                yield return ApplyStatusFx(
                    UnitStatusFXs.Staggered,
                    1,
                    attacker,
                    showTitle: false,
                    isTriggerAttack: isTriggerAttack);
            }

            // totem final action (out of turn)
            if (rsPillar.result) yield return DamagePillarEnd(attacker);

            // reflected by status fx
            if (isTriggerAttack) yield break;

            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Reflect) || attacker is null) yield break;
            var reflectDamage = Common.round(damageData.damageHp * 0.3f);
            Logger.Info("(REFLECT) status triggered", reflectDamage.ToString());
            yield return attacker.Damage(reflectDamage, this, damageReason, isTriggerAttack: true);
            Logger.Info("(END)");
        }

        private IEnumerator Spread(
            List<BattleUnit> linkingUnits,
            float totalSpreadingValue = 0f,
            Func<BattleUnit, float, IEnumerator> spreadingAction = null,
            bool skipMainUnit = false,
            float delay = 0.2f
        )
        {
            var mainUnit = this;
            if (spreadingAction == null) yield break;
            game01?.ActionLogger.Info(
                $">> [{mainUnit.UnitConfig.unitInfo.id}][SPREAD] To {string.Join(",", linkingUnits.Select(u => u.UnitConfig.unitInfo.id))}");
            var unitById = new Dictionary<string, BattleUnit>();
            linkingUnits.ForEach(item =>
            {
                if (item.UniqueId == mainUnit.UniqueId) return;
                if (!unitById.ContainsKey(item.UniqueId))
                {
                    unitById.Add(item.UniqueId, item);
                }
            });

            // Always trigger main unit first
            if (!skipMainUnit)
            {
                yield return spreadingAction(mainUnit, totalSpreadingValue / linkingUnits.Count);
            }

            yield return game01.Helper.Delay(delay);
            foreach (var item in unitById.Values)
            {
                yield return spreadingAction(item, totalSpreadingValue / linkingUnits.Count);
                yield return game01.Helper.Delay(delay);
            }
        }


        public IEnumerator DamageEnd()
        {
            if (_deathType != null) yield break;
            yield return new WaitUntil(() => !_isFinalizingDamage);
            _isFinalizingDamage = true;
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Mudbinding));
            if (LiveHP <= 0)
            {
                var hasNotDied = false;
                yield return Die();
                yield return TryRevive(() => hasNotDied = true);

                if (!hasNotDied)
                {
                    game01.LogConfirmDeath(this);
                    ConfirmDeath();
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Trailblazer));
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.LastWords));
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Siren));

                    yield return game01.TriggerBuffAction(RougelikeRelics.StormSkull, this);
                }
            }
            else
            {
                TryWakeUpFromSleep();
                yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.CloseEncounters));
                yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.ToxicMist));

            }

            _isFinalizingDamage = false;
        }

        public void ValidateLinks()
        {
            foreach (var cell in Links.ToList())
            {
                cell.WolfTotem?.Validate();
                cell.WatchTower?.Validate();
                cell.VoodooDoll?.Validate();
                cell.HellFetish?.Validate();
                cell.FireDjinn?.Validate();
            }
        }

        public IEnumerator ForceDie()
        {
            LiveHP = 0;
            yield return Die();
            ConfirmDeath();
        }

        public void ConfirmDeath()
        {
            _deathType = UnitDeathType.Full;
            // Remove protecting target
            if (ProtectingTarget != null)
            {
                ProtectingTarget.Protector = null;
                ProtectingTarget = null;
            }

            if (this.isEnemy)
                game01?.Kill(
                    this);
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}({UniqueId} | {this.isEnemy})][DEAD!]");
            if (CurrentCell != null)
            {
                CurrentCell.ToggleForAction(false, false, false);
                CurrentCell.ToggleHoverLight(false);
                CurrentCell.Unit = null;
                this.CurrentCell = null;
            }

            // Prevent destroy unit so that it can be sum up later
            this.gameObject.SetActive(false);
        }

        public IEnumerator Die()
        {
            if (_deathType != null) yield break;
            // yield return game01.Helper.Delay(0.25f);
            Logger.NotificationInfo($"{UnitConfig.unitInfo.id} Dead!");

            RefreshHpCircleBar();
            RemoveStatusFxs(ApplyingStatusFxs.Keys.Where(fx => fx != UnitStatusFXs.Silence).ToList());
            StartCoroutine(ClearStackingFx());
            StartCoroutine(ClearActionFx());
            yield return game01.Helper.Delay(0.2f);

            //remove unused rune on unit
            if (CurrentCell?.Rune is not null)
            {
                CurrentCell.ToggleForAction(false, false);

                //remove action step
                game01?.RemoveUnitRune(CurrentCell.Rune.Card);
                yield return CurrentCell.Rune.ConsumeRune();
                CurrentCell.Rune = null;
            }

            if (game01 != null) yield return game01.ShowDyingDialogue(this);
            yield return ProcessDyingAnimation();
            _deathType = UnitDeathType.Half;
        }

        private IEnumerator ShowDamageEffect(
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool playSound = true,
            bool showDamageEffect = true,
            int? overrideDamageSound = null)
        {
            var offsetY = 0.65f;
            var scaleXDirection = gameObject.transform.localScale.x > 0 ? 1 : -1;
            switch (damageReason)
            {
                case DamageReason.EldursEyes:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.EldursEyeFx));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                }
                case DamageReason.Spray:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.SprayFx));
                        
                    }

                    if (playSound)
                    {
                        StartCoroutine(Common.delayCoroutine(0.08f, () =>
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        }));
                        // Repeat sound 3 times
                        for (var i = 0; i < 3; i++)
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.SprayDown);
                            if (game01 != null) yield return game01.Helper.Delay(0.1f);
                        }
                    }
                    // if (game01 != null) yield return game01.Helper.Delay(0.2f);
                    // else yield return new WaitForSeconds(0.2f);

                    break;
                }
                case DamageReason.LightOut:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0.36f;
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.LightOutFx, offsetY: offsetY, onAfterSpawn: (obj) =>{
                             _fxObj.Add(obj);
                        }));
                        yield return game01.Helper.Delay(0.7f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                        yield return game01.Helper.Delay(0.3f);
                       
                    }

                    break;
                }
                case DamageReason.T_01_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-01");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }

                    yield return game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                    break;
                }
                case DamageReason.T_02_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-02");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }
                    yield return game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);

                    


                    break;
                }
                case DamageReason.T_03_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-03");
                        StartCoroutine(ShowGameObjectFx(fx[2]));
                    }
                    yield return game01 is null ? new WaitForSeconds(0.6f) : game01.Helper.Delay(0.6f);
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);
                    
                    

                    break;
                }
                case DamageReason.T_04_Atk:
                {
                    if (showDamageEffect)
                    {
                        offsetY = 0;
                        var fx = GetSubUnitFx("T-04");
                        StartCoroutine(ShowGameObjectFx( fx[2] ));
                    }

                    yield return game01.Helper.Delay(0.6f);
                    
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                    break;
                }
                case DamageReason.T_10_Atk:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0;
                            var fx = GetSubUnitFx("T-10");
                            StartCoroutine(ShowGameObjectFx(fx[2]));
                        }

                        yield return game01.Helper.Delay(0.6f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                        break;
                    }
                case DamageReason.T_11_Atk:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0;
                            var fx = GetSubUnitFx("T-11");
                            StartCoroutine(ShowGameObjectFx(fx[2]));
                        }

                        yield return game01.Helper.Delay(0.6f);
                        if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);


                        break;
                    }
                case DamageReason.Poison:
                    offsetY = 0;
                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);

                    break;
                case DamageReason.QuickPoison:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(game01.Helper.DelayCoroutine(0.1f,
                            () => { StartCoroutine(ShowGameObjectFx(GameResourceFx.QuickPoison)); }));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);
                    break;
                case DamageReason.WaterTerrain:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.waterEffect));
                        StartCoroutine(game01.Helper.DelayCoroutine(0.1f, () =>
                            StartCoroutine(ShowGameObjectFx(GameResourceFx.WaterDamage))
                        ));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WaterImpact);
                    yield return game01.Helper.Delay(0.18f);

                    break;
                case DamageReason.Turtle:
                    //removed reason
                    break;
                case DamageReason.BearIce:
                case DamageReason.BearIce2:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(damageReason == DamageReason.BearIce
                            ? GameResourceFx.bearIceEffect
                            : GameResourceFx.bearIceEffect2));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.BearIceDamage);

                    break;
                case DamageReason.FireBall:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.fireBallEffect, scale: new Vector3(0.4f, 0.4f, 1)));
                        yield return game01.Helper.Delay(0.5f);
                        // yield return game01.ShakeCamera(0.2f, withStoneRain: false, maxAmplitude: 7);
                        StartCoroutine(game01.ShakeCamera(0.1f, withStoneRain: false, maxAmplitude: 15));
                        // yield return game01.Helper.Delay(0.35f);

                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                    break;
                case DamageReason.WindDamage:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.tornadoEffect));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WindSwoosh);

                    break;
                case DamageReason.FireDamage:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.fireEffect));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WandererFireDamage);
                    break;
                case DamageReason.QuickThunderFlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.thunderRodEffect));
                    }

                    if (playSound)
                    {
                        yield return game01.Helper.Delay(0.1f);
                        SoundManager.Instance.PlaySfx(SfxClips.LightningBolt);
                    }

                    break;
                case DamageReason.ThunderRod:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.thunderRodEffect));
                    }

                    if (playSound)
                    {
                        yield return game01.Helper.Delay(0.1f);
                        SoundManager.Instance.PlaySfx(SfxClips.LightningBolt);
                    }

                    break;
                case DamageReason.PoisonedBlock:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.poisonousEffect, 5f));
                        yield return game01.Helper.Delay(1.1f);
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.Poison);

                    break;
                case DamageReason.U_67_Skill2:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_67_Skill2));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                case DamageReason.U_67_Skill3:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_67_Skill3));
                        yield return game01.Helper.Delay(0.3f);
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.ArrowHit);

                    break;
                case DamageReason.SlashAtk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_11_Skill2, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        ), shouldFlip: false));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.U_11_Cell_Skill2);

                    break;
                case DamageReason.CrawlAtk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.U_19_NormalAtk, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        )));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.U_19_Cell_NormalAtk);

                    break;
                case DamageReason.M_06_Atk:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.M_06_NormalAtk, scale: new Vector3(
                            scaleXDirection,
                            1f,
                            1f
                        )));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.M_06_Cell_NormalAtk);
                    break;
                case DamageReason.FireTornado:
                  
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.FireTornado, offsetY: 0.14f));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);
                    break;
                case DamageReason.RedBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.RedBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.WhiteBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WhiteBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.YellowBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.YellowBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.PhoenixExplodeCell);
                        yield return game01.Helper.Delay(0.3f);
                         
                    }
                    break;
                case DamageReason.GreenBlash:
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.GreenBlash));
                    }

                    if (playSound)
                    {
                        SoundManager.Instance.PlaySfx(SfxClips.Poison);
                        yield return game01.Helper.Delay(0.3f);
                    }
                    break;
                case DamageReason.WindSkillFX:
                    
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WindSkillFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.WandererFireDamage);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.FireSwoosh:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.FireSwoosh));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);

                    yield return game01.Helper.Delay(0.3f);
                    break;
                case DamageReason.JungleTieUpFX:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.JungleTieUpFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.NaturalGrowth);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.WhirlwindFX:
                    offsetY = 0;
                    if (showDamageEffect)
                    {
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.WhirlwindFX));
                    }

                    if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireTornado);

                    yield return game01.Helper.Delay(0.6f);
                    break;
                case DamageReason.PowerBash:
                    {
                        if (showDamageEffect)
                        {
                            offsetY = 0.36f;
                            StartCoroutine(ShowGameObjectFx(GameResourceFx.PowerBashFX, offsetY: offsetY,layerName:"RuneB2",sortingOrder:"10", onAfterSpawn: (obj) => {
                                _fxObj.Add(obj);
                            }));
                           
                            yield return game01.Helper.Delay(0.6f);
                            if (playSound) SoundManager.Instance.PlaySfx(SfxClips.FireBallDrop);
                        }

                        break;
                    }
                default:
                    if (playSound)
                    {
                        if (overrideDamageSound != null)
                        {
                            SoundManager.Instance.PlaySfx((SfxClips)overrideDamageSound.Value);
                        }
                        else
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.Damage);
                        }
                    }
                    break;
            }

            // Run spine fx if not prefab
            var damageSDA = GameResources.Instance.GetDamageEffectDataAsset(damageReason);
            if (damageSDA is null || !showDamageEffect) yield break;
            
            Logger.Info("ShowDamageEffect", "Showing spine dmg fx" + damageReason);
            StartCoroutine(Common.initEffectSpine(
                damageSDA,
                parentTransform: transform,
                layerName: layerName,
                sortingOrder: 100,
                offsetY: offsetY
            ));
        }



        public IEnumerator Recover(
            int hp,
            bool allowExceedMaxHp = false,
            bool showFx = true,
            bool playSound = true,
            bool isReviveAction = false,
            bool shouldRelay = true,
            bool shouldNotSpread = false)
        {
            //check applying status berserk -> can't recover HP
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Berserk)) yield break;

            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][HEAL] {hp}", shouldNotSpread,
                $"triggered", true);

            if (LiveHP <= 0 && !isReviveAction) yield break; //if HP<0 and not Revive => not recover

            // Prevent multiple revival
            if (!shouldNotSpread && !isReviveAction)
            {
                if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection))
                {
                    var connectingUnits = GetHpConnectingUnits();
                    yield return Spread(
                        connectingUnits,
                        hp,
                        (unit, spreadedValue) => unit.Recover(
                            (int)spreadedValue,
                            allowExceedMaxHp,
                            showFx,
                            playSound,
                            false,
                            true,
                            shouldNotSpread: true)
                    );
                    yield break;
                }

                if (HasLink)
                {
                    // Spread by VoodooDoll
                    var voodooDolls = GetVoodooDolls();
                    if (voodooDolls.Count > 0)
                    {
                        foreach (var link in voodooDolls)
                        {
                            yield return link.Spread(this, hp, (unit, spreadedValue) => unit.Recover(
                                (int)spreadedValue,
                                allowExceedMaxHp,
                                showFx,
                                playSound,
                                false,
                                true,
                                shouldNotSpread: true));
                        }

                        ;
                        yield break;
                    }

                    var Tridents = GetTridents();
                    if (Tridents.Count > 0)
                    {
                        Debug.Log("Recover:" + name + " > damage:" + hp);
                        StartCoroutine(Damage(hp, null));

                        yield break;
                    }
                }
            }
         
            var canRevive = isReviveAction && IsDead && !IsFullyDead;
            if (shouldRelay) game01?.LogUnitRecover(UniqueId, hp, allowExceedMaxHp, showFx, playSound, canRevive);
            yield return ProcessRecoveringAnimation(hp, allowExceedMaxHp, showFx, playSound, canRevive);

            if (IsDead) yield break;

            // POST HEAL
            //Kiểm tra xem xung quanh unit có cái bear trap nào không ? nếu có thì sẽ chạy trigger bấy nhiêu lần
            var trapCells = _currentCell.GetSurroundingCells().Where(c => c.BearTrap != null).ToList();
            if (trapCells.Count() > 0)
            {
                for (int i = 0; i < trapCells.Count(); i++)
                {
                    StartCoroutine(trapCells[i].BearTrap.ActionTrap(shouldRelay));
                }
            }
            
            
        }

        private IEnumerator ProcessRevivingAnimation(bool hasReviveAnimation = false)
        {
            // UnityThread.executeCoroutine(showInfoText("Revival", Common.hexColor("0AAB00"), isShaking: false, isNum: false));
            StartCoroutine(ToggleFadingAnimation(false));
            StartCoroutine(Common.initEffectObject(GameResources.Instance.GetFxPrefab(GameResourceFx.revivalPrefab), transform, layerName: layerName,
                delayDestroy: 2.75f, offsetY: 0.15f));

            if (hasReviveAnimation)
            {
                _baseSA.SetAnimation("revival", false);
                _baseSA.addAnimation("idle");
            }
            else
            {
                _baseSA.SetAnimation("idle");
            }

            yield return null;
        }

        public IEnumerator ProcessRecoveringAnimation(
            int hp,
            bool allowExceedMaxHp = false,
            bool showFx = true,
            bool playSound = true,
            bool isRevival = false)
        {


            var isWolf = UnitConfig.unitInfo.id == "U-19";
            if (isRevival)
            {
                _deathType = null;
                yield return ( ProcessRevivingAnimation(isWolf));
            }

         
            if (IsFullyDead) yield break;
            var liveDt = LiveData();
            LiveHP += hp;
            if (!allowExceedMaxHp) LiveHP = Math.Clamp(LiveHP, 0, liveDt.MaxHP);
            StartCoroutine(game01.Helper.DelayCoroutine(0.5f,
                () =>
                {
                    UnityThread.executeCoroutine(ShowText("+" + hp, Common.hexColor("0AAB00"), isShaking: false,
                        isNum: true));
                }));
      
            if (showFx)
            {
                var delay = 1f;
                var soundFx = SfxClips.Healing;
                switch (isRevival)
                {
                    case true:
                        delay = 1.8f;
                        soundFx = SfxClips.Revival;
                        break;
                    // if (fxPrefab != null) StartCoroutine(showObjectEffect(fxPrefab, 5f));
                    // else
                    case false:
                        StartCoroutine(ProcessStatusFxAnimation( GameResources.Instance.GetEffectDataAsset("UC-06") ));
                        break;
                }

                if (playSound) SoundManager.Instance.PlaySfx(soundFx);
                yield return game01.Helper.Delay(delay);
            }
        
            RefreshHpCircleBar();
        }

        public IEnumerator ShowText(
            string text,
            Color? color = null,
            bool randomPosition = false,
            float fontSize = 50,
            bool isShaking = true,
            bool isNum = false,
            bool shouldRelay = false)
        {
            if (shouldRelay)
            {
                game01.LogUnitActionText(this.UniqueId, text, color,
                    randomPosition, fontSize, isShaking, isNum);
            }

            var offset = Vector3.zero;
            if (randomPosition)
            {
                offset = new Vector3(
                    Common.random.Next(50) - Common.random.Next(50),
                    Common.random.Next(50) - Common.random.Next(50));
            }

            if (color.Equals(Color.green)) color = Common.hexColor("0AAB00");

            yield return textAnim.ShowText(
                text, fontSize,
                positionOffset: offset,
                isShaking: isShaking,
                isNum: isNum,
                color: color ?? Color.red);
        }

        public IEnumerator ShowCriticalText(
            string text,
            Color? color = null,
            float fontSize = 80,
            bool isShaking = true)
        {
            yield return textAnimCritical.ShowText(text, fontSize: fontSize, isShaking: isShaking, color: color);
        }

        public void ApplyCounterAttack(int dmg)
        {
            if (IsDead) return;
            _shouldCounterAttack = true;
            _counteredAttackDmg = dmg;
        }

        //Khoa turn off
        /*private bool CanApplyStatusFx(UnitStatusFXs statucfansFx)
    {
        var validatableStatus = new List<UnitStatusFXs>() { UnitStatusFXs.Sleep, UnitStatusFXs.Confused };
        var hasAnyValidatableStatus = ApplyingStatusFxs.Keys.Count(status => validatableStatus.Contains(status)) > 0;

        var hasHellFetishLink = GetHellFetishes().Count > 0;
        Logger.ConditionalInfo("hasHellFetishLink", isTrue: hasHellFetishLink);
        return !(hasHellFetishLink) && !(hasAnyValidatableStatus && validatableStatus.Contains(statucfansFx));
    }*/

        private List<BattleUnit> GetHpConnectingUnits(bool includeCurrentUnit = false)
        {
            return !ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection)
                ? new List<BattleUnit>()
                : GetUnits(false, except: includeCurrentUnit ? this : null).FindAll(item =>
                    item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection));
        }

        private List<CellVoodooDoll> GetVoodooDolls()
        {
            if (!HasLink) return new List<CellVoodooDoll>();
            var roots = Links
                .FindAll(item => item.VoodooDoll != null)
                .Select(item => item.VoodooDoll)
                .ToList();
            return roots;
        }

        private List<CellTrident> GetTridents()
        {
            if (!HasLink) return new List<CellTrident>();
            var roots = Links
                .FindAll(item => item.Trident != null)
                .Select(item => item.Trident)
                .ToList();
            return roots;
        }

        private List<CellDevaStatue> GetDevaStatue()
        {
            if (!HasLink) return new List<CellDevaStatue>();
            var roots = Links
                .FindAll(item => item.DevaStatue != null)
                .Select(item => item.DevaStatue)
                .ToList();
            return roots;
        }

        private List<CellDarkEffigy> GetDarkEffigy()
        {
            if (!HasLink) return new List<CellDarkEffigy>();
            var roots = Links
                .FindAll(item => item.DarkEffigy != null)
                .Select(item => item.DarkEffigy)
                .ToList();
            return roots;
        }


        private List<CellHellFetish> GetHellFetishes()
        {
            if (!HasLink) return new List<CellHellFetish>();
            var roots = Links
                .FindAll(item => item.HellFetish != null)
                .Select(item => item.HellFetish)
                .ToList();
            return roots;
        }

        public IEnumerator ApplyPoisonBomb(
            int totalTurns,
            BattleUnit owner,
            int value = 0,
            float atk = 0.0f,
            bool showTitle = true,
            bool shouldRelay = true)
        {
            if (shouldRelay) game01?.LogUnitApplyPoisonBomb(UniqueId, null, 3, showTitle: true);

            yield return ProcessPoisonBombAnimation();

            yield return ApplyStatusFx(
                UnitStatusFXs.Poison,
                totalTurns,
                owner,
                value,
                atk,
                showTitle,
                shouldRelay: shouldRelay);
        }

        public IEnumerator ProcessPoisonBombAnimation()
        {
            StartCoroutine(SpawnPoisonBomb());
            yield return game01.Helper.Delay(1f);
        }



        public struct StructStatusFX
        {
            public UnitStatusFXs statusFx;
            public int totalTurns;
            public BattleUnit owner;
            public int value;
            public float atk;
            public bool showTitle;
            public bool isAffected;
            public bool shouldRelay;

            public StructStatusFX(
                BattleCell cell,
                UnitStatusFXs statusFx,
                int totalTurns,
                BattleUnit owner,
                int value = 0,
                float atk = 0.0f,
                bool showTitle = true,
                bool isAffected = false,
                bool shouldRelay = true
            )
            {
                this.statusFx = statusFx;
                this.totalTurns = totalTurns;
                this.owner = owner;
                this.value = value;
                this.atk = atk;
                this.showTitle = showTitle;
                this.isAffected = isAffected;
                this.shouldRelay = shouldRelay;
            }
        }

        /// <summary>
        /// Checking Conditions to can applyStatus
        /// </summary>
        /// <param name="statusFxData"></param>
        /// <param name="statusFx"></param>
        /// <returns></returns>
        private bool CanApplyStatus(UnitStatus statusFxData, UnitStatusFXs statusFx, int totalTurns)
        {
            var hasHellFetishLink = GetHellFetishes().Count > 0;
            //if unit have any buff and use status berserk
            if (statusFxData.buff && ApplyingStatusFxs.ContainsKey((UnitStatusFXs.Berserk))) return false;

            //check status Invincible -> can't get any DEBUFF
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible))
            {
                /* HellFetish : Không nhận bất kì buff hoặc debuff bên khu vực triệu hồi*/
                if (statusFxData.buff && !hasHellFetishLink) return true;
                else return false;
            }                                                                    
            var validatableStatus = new List<UnitStatusFXs>() { UnitStatusFXs.Sleep, UnitStatusFXs.Confused };
            var hasAnyValidatableStatus =
                ApplyingStatusFxs.Keys.Count(status => validatableStatus.Contains(status)) > 0;
          
            Logger.ConditionalInfo("hasHellFetishLink", isTrue: hasHellFetishLink);
            
            //nếu đang có hellFetish
            //và unit đang mang status SLEEP HOẶC CONFUSED 
            //và status SẼ add vào là SLEEP HOẶC CONFUSED 
            //=> return FALSE
            if (hasHellFetishLink || (hasAnyValidatableStatus && validatableStatus.Contains(statusFx)))
                return false;


            if (totalTurns == 0) return false;
            return true;
        }

        /// <summary>
        /// Kích hoạt status fx lên 1 unit
        /// </summary>
        public IEnumerator ApplyStatusFx(
            UnitStatusFXs statusFx,
            int totalTurns,
            BattleUnit owner,
            int value = 0,
            float atk = 0.0f,
            bool showTitle = true,
            bool isTriggerAttack = false,
            bool forceApplyStatus=false,
            bool shouldRelay = true
        )
        { 
            if (IsDead || LiveHP <= 0) yield break;
            // Prevent adding debuff on immuned units
            Logger.Info($"[{UniqueId}] Try applying {statusFx.ToString()} on {this.UnitConfig.unitInfo.id} ({totalTurns}, {value})");
            if (TryImmune(statusFx)) yield break;
            
            var statusFxData = Common.unitInfoData.status.First(x => x.type == statusFx);
            if (!statusFxData.buff)
            {
                totalTurns =
                    Math.Max(
                        totalTurns - Common.round(game01.GetBuffFloatValue(RougelikeRelics.FlameGrimoire, this)),
                        0);
            }

            var canApplyStatus = forceApplyStatus == true ? true : CanApplyStatus(statusFxData, statusFx, totalTurns);
            Logger.ConditionalInfo(
                $"[{UniqueId}] Can Apply Status {statusFx.ToString()} on {this.UnitConfig.unitInfo.id} ({totalTurns}, {value})", isTrue: canApplyStatus);
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.NonAbsorbent),
                onTriggered: (rs) => { canApplyStatus = false; }, canTrigger: !statusFxData.buff);
            if (!canApplyStatus) yield break;

            if (statusFxData.buff)
            {
                //logic of HC-73, check have any status buff in unit -> active damage to surrounding unit 
                var trapCells = _currentCell.GetSurroundingCells().Where(c => c.BearTrap != null && !c.BearTrap.IsUsing).ToList();
                if (trapCells.Count() > 0)
                {
                    for (int i = 0; i < trapCells.Count(); i++) StartCoroutine(trapCells[i].BearTrap.ActionTrap(shouldRelay));
                }
            }
          



            if (!isTriggerAttack && HasLink)
            {
                // Spread by VoodooDoll
                var voodooDolls = GetVoodooDolls();
                if (voodooDolls.Count > 0)
                {
                    foreach (var link in voodooDolls)
                    {
                        yield return link.Spread(
                            this,
                            0,
                            (unit, spreadedValue) =>
                                unit.ApplyStatusFx(
                                    statusFx,
                                    totalTurns,
                                    owner,
                                    value,
                                    atk,
                                    showTitle,
                                    isTriggerAttack: true));
                    }
                    yield break;
                }
            }
            
            var ownerId = owner is null ? UniqueId : owner.UniqueId;
            var data = new RSBattleUnitApplyingStatus()
            {
                isBuff = statusFxData.buff,
                turn = totalTurns,
                value = value,
                atk = atk,
                ownerId = ownerId
            };

            // Stacking fx (if possible)
            // otherwise get the most turn 
            bool IsOwnedFx = false;
            if (ApplyingStatusFxs.ContainsKey(statusFx))
            {
                IsOwnedFx = true;
                data = ApplyingStatusFxs[statusFx];
                var hasInfiniteTurn = data.turn < 0;

                // Prevent adding/setting on infinite turn (-1)
                if (statusFxData.stackable)
                {
                    data.value += value;
                    data.atk += atk;
                    data.turn += (hasInfiniteTurn ? 0 : totalTurns);
                }
                else
                {
                    data.value = value;
                    data.atk = atk;
                    data.turn = (hasInfiniteTurn ? data.turn : Math.Max(totalTurns, data.turn));
                }

            }
            else
            {
                ApplyingStatusFxs.Add(statusFx, data);
            }

            game01?.ActionLogger.Info(
                $"> [{UniqueId}][STATUS_FX_APPLIED] {statusFx.ToString()} (turn = {data.turn}, value = {data.value}, ATK = {data.atk})");

            if (shouldRelay)
            {
                yield return TrySpecialBehavior(statusFxData);
                if(statusFx == UnitStatusFXs.Block && IsOwnedFx){
                   data.value = value;
                }
                game01.LogUnitApplyStatusFx(
                    UniqueId,
                    statusFx,
                    data,
                    showTitle);
            }


            Logger.Info("Applying status fxs (UPDATED)", JsonConvert.SerializeObject(ApplyingStatusFxs));
            yield return ProcessApplyingStatusFx(statusFx, data, showTitle, value);
            OnStatusFxChanged?.Invoke(statusFx);
        }

        private IEnumerator TrySpecialBehavior(object validateData)
        {
            switch (UnitConfig.unitInfo.id)
            {
                case "M-49":
                {
                    // - Mỗi khi nhận trạng thái Debuff (không tính trạng thái Stun khi bị đánh trí mạng), Enemy tăng thêm 3 @Critical .
                    var statusFxData = (UnitStatus)validateData;
                    if (statusFxData.buff || statusFxData.id == "F-43") yield break;
                    yield return ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 3);
                    break;
                }
            }
        }

        public IEnumerator ProcessApplyingStatusFx(
            UnitStatusFXs statusFx,
            RSBattleUnitApplyingStatus data,
            bool showTitle = true,
            int addingValue = 0
        )
        {
            lock (ApplyingStatusFxs)
            {
                ApplyingStatusFxs[statusFx] = data;
            }

            if (UnitCircle != null) UnitCircle.ToggleStatus(statusFx, true);
            var text = statusFx.ToString();

            switch (statusFx)
            {
                case UnitStatusFXs.Weak:
                {
                    if(game01.Mode == GameMode.Client || game01.Mode == GameMode.Playback) break;
                    if(ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Weak) && MaxHp < _initMaxHP) break;
                    if(_initMaxHP == 0) _initMaxHP = MaxHp; 
                       HP -= Common.round(MaxHp * 0.2f);
                      if(LiveHP > HP){
                      _hpRecoverAfterWeak = (LiveHP - HP);
                       LiveHP = HP;
                      }
                    break;
                }
                case UnitStatusFXs.Frostbite:
                    LiveBLK = 0;
                    RefreshHpCircleBar();
                    break;
                case UnitStatusFXs.Block:
                    text = $"+{addingValue} Block";
                    yield return ShowBlockFx();
                    LiveBLK = Math.Max(LiveBLK + addingValue, 0);
                    // RefreshHpCircleBar();
                    break;
                case UnitStatusFXs.Critical:
                    text = $"+{addingValue} Critical";
                    break;
                case UnitStatusFXs.Slow:
                {
                    ShowSlowFx();
                    break;
                }
                default:
                {

                    ToggleStatusFx(statusFx, true);
                    break;
                }
            }

            var status = Common.unitInfoData.status.First(x => x.type == statusFx);
            var textColor = status.buff ? Common.hexColor("FFA500") : Common.hexColor("9300FF");

            // Apply status fx prefab
            if (statusFx != UnitStatusFXs.Staggered && statusFx!=UnitStatusFXs.Block)
            {
                var displayFx = status.buff ? GameResourceFx.QuickBuff : GameResourceFx.QuickDebuff;
                SoundManager.Instance.PlaySfx(SfxClips.QuickBuff);
                StartCoroutine(ShowGameObjectFx(displayFx, sortingOrder: "10"));
            }

            if (!showTitle) yield break;
            StartCoroutine(ShowText(text, color: textColor, isShaking: false, fontSize: 36));
            yield return game01.Helper.Delay(0.6f);
        }


        private IEnumerator SpawnPoisonBomb()
        {
            yield return DamageAnim(new List<Dictionary<int, float>>()
                {
                    new() { { 0, 0 } }
                },
                damageReason: DamageReason.PoisonedBlock,
                showDamage: true,
                showText: false,
                playSound: true);
            TogglePoisonFx();
        }

        private void TogglePoisonFx(bool isShown = true)
        {
            _baseSA?.setFillShader();
            _baseSA?.setMaterialColor("_FillColor", isShown ? Common.hexColor("#440db6") : Color.white);
            _baseSA?.setMaterialFloat("_FillAlpha", 0);

            GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab).SetActive(isShown);
            if (isShown) Common.SetSortingLayer(GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab), layerName, 10);
            StartCoroutine(TogglePoisonBlinkingAnimation(true));
        }

        [Button]
        private void TestBlinkingPoison()
        {
            _shouldBlinking = !_shouldBlinking;
            StartCoroutine(TogglePoisonBlinkingAnimation(true, true));
        }

        private bool _shouldBlinking = true;
        private IEnumerator TogglePoisonBlinkingAnimation(bool isShow, bool force = false)
        {
            while (_shouldBlinking || !isShow)
            {
                var poisonAnim = new AnimateHelper(1.0f, isShow ? 0 : 0.5f, isShow ? 0.5f : 0);
                var poisonColor = Common.hexColor("#440db6");
                while (poisonAnim.update())
                {
                    _baseSA.setFillColor(poisonColor, poisonAnim.value);
                    yield return null;
                }
                
                _baseSA.setFillColor(poisonColor, poisonAnim.endValue);

                if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Poison) && !force)
                {
                    Logger.Info("ProcessPoisonBlinkingAnimation", "No poison anymore");
                    _baseSA.setFillColor(Color.white, 0);
                    GameResources.Instance.GetFxPrefab(GameResourceFx.poisonEffectPrefab).SetActive(false);
                    yield break;
                }

                isShow = !isShow;
            }
        }


        public IEnumerator StartInitPhase()
        {
            // Logger.Info($"INIT ACTION PHASE (unit {unitConfig.unitInfo.runeId}) >>>>>>>>>>>>>>>>>");

            ValidateCellBlock();
            GetSkills();
            RefreshHpCircleBar();

            // Trigger init status fxs
            foreach (var (statusFx, data) in InitStatusFxs)
            {
                yield return ApplyStatusFx(statusFx, data.turn, null, data.value);
            }

            InitStatusFxs.Clear();

            //Trigger passive skills at startup
            var passiveSkill = GetUnitSkills().FirstOrDefault(x => x.OnlyTriggerOnInit && !x.active);
            yield return TriggerPassiveSkillAction(passiveSkill);
        }

        public IEnumerator StartPassiveSkillAction()
        {
            if (IsDead) yield break;
            // Trigger passive skills
            var unitSkills = GetUnitSkills()
                .FindAll(x => !x.active && !x.OnlyTriggerOnCondition && !x.OnlyTriggerOnInit);
            foreach (var skill in unitSkills)
            {
                yield return TriggerPassiveSkillAction(skill);
            }
        }

        //apply block here
        public IEnumerator ApplyBlock()
        {
            var liveDt = LiveData();
            if (liveDt.MaxBLK > 0)
            {
                game01.ActionLogger.Info($"[{UniqueId}]{liveDt.MaxBLK} Block applied");
                yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, liveDt.MaxBLK);
                RefreshHpCircleBar();
            }
        }

        //list have status FX to at the start of the next turn's Action Phase (logic of U-65)
        public List<StructStatusFX> applyStatusFxsNextTurn = new List<StructStatusFX>();

        /// <summary>
        /// UC-65: Ở đầu Action Phase của lượt tiếp theo (không phải lượt hiện tại), Unit nhận @Steel ((pA) lượt) và @Regen ((pB) lượt)
        /// </summary>
        /// <returns></returns>
        private IEnumerator TryInjection()
        {
            //logic of U-65,check at the start of the next turn have any status need run
            if (applyStatusFxsNextTurn.Count > 0)
            {
                foreach (var statusFX in applyStatusFxsNextTurn)
                {
                    yield return ApplyStatusFx(statusFX.statusFx, statusFX.totalTurns,
                        statusFX.owner);
                }

                applyStatusFxsNextTurn.Clear();
            }
        }

        public IEnumerator StartActionPhase()
        {
            if (IsDead) yield break;
            _isEndPhaseExecuting = false;

            yield return TryInjection();
            // ResetImmune();
            ResetCover();

            yield return PhaseInitDefaultAction();
            // if (game01.IsInFirstActionPhase) yield break;

            lock (ApplyingStatusFxs)
            {
                foreach (var status in ApplyingStatusFxs.Keys.ToList()
                             .Where(status => !TryImmune(status, false)))
                {
                    switch (status)
                    {

                        case UnitStatusFXs.Combust:
                        {
                            var value = Common.round(HP * 5 / 100);
                            yield return Damage(value, null);
                            yield return Attack();
                        }
                            break;
                        case UnitStatusFXs.DarkFlame:
                        {
                            // Tăng 50% ATK cho Unit, đồng thời Unit cũng mất đi 10% MaxHP tại Action Phase mỗi lượt.
                            yield return Damage(Common.round(LiveData().MaxHP * 0.1f), null, DamageReason.None);
                            break;
                        }
                        case UnitStatusFXs.Wounded:
                        {
                            var value = Common.round(LiveData().MaxHP * 10 / 100);
                            yield return Damage(value, null);
                        }
                            break;
                    }
                }
            }

        }


        public IEnumerator EndActionPhase()
        {
            if (game01 is null) yield break;
            if (IsFullyDead)
            {
                // cleanup dead unit (if no other unit are on that cell)
                if (CurrentCell != null && CurrentCell.Unit?.UniqueId == UniqueId)
                {
                    CurrentCell.Unit = null;
                }

                yield break;
            }

            // Force die if unit is dead but buggy somehow???
            if (IsDead && !IsFullyDead)
            {
                yield return ForceDie();
                yield break;
            }
            //check not execute endphase two times
            if (_isEndPhaseExecuting) yield break;
            _isEndPhaseExecuting = true;

            var liveDt = LiveData(true);
            Logger.Info("End action phase", JsonConvert.SerializeObject(liveDt));

            lock (ApplyingStatusFxs)
            {
                foreach (var status in ApplyingStatusFxs.Keys.ToList())
                {
                    var data = ApplyingStatusFxs.GetValueOrDefault(status);
                    if (data == null) continue;
                    var owner = game01.units.FirstOrDefault(x => x.UniqueId == data.ownerId);

                    // Special status behaviors
                    switch (status)
                    {
                        case UnitStatusFXs.Regen:
                        {
                            var value = Common.round(HP * 0.05f);
                            // game01.LogUnitRecover(UniqueId, value);
                            yield return Recover(value);
                        }
                            break;
                        case UnitStatusFXs.Poison:
                            if (TryImmune(status)) continue;
                            var poisonDmg = Common.round(liveDt.MaxHP * 0.15f);
                            var damageReason = DamageReason.Poison;
                            yield return Damage(poisonDmg, null, damageReason);
                            yield return game01.Helper.Delay(0.15f);
                            break;
                        case UnitStatusFXs.BodySwap:
                            if (data.turn == 1)
                            {
                                yield return ProcessBodySwap(owner);
                            }

                            break;
                    }

                }
            }

            // Heal for T-04
            if (UnitConfig.unitInfo.id == "T-04" && HasSubUnitElementalBonus)
            {
                yield return Recover(Common.round(LiveData().MaxHP * 0.15f));
            }

            Dictionary<string, string> altarDict = new Dictionary<string, string>
            {
                {"T-06","T-10" },
                {"T-07","T-11" },
                {"T-08","T-12" },
                {"T-09","T-13" },
            };

            if (altarDict.ContainsKey(UnitConfig.unitInfo.id))
            {
                var curCell = CurrentCell;
                yield return ForceDie();
                game01.LogConfirmDeath(this);
                yield return game01.Helper.Delay(0.2f);               
                yield return game01.SpawnTroop(curCell, altarDict[UnitConfig.unitInfo.id], isEnemy,FxSummon:false);
                yield break;
            }

            switch (liveDt.RecoverHP)
            {
                //recover hp
                case > 0:
                    // game01.LogUnitRecover(UniqueId, liveDt.RecoverHP);
                    yield return Recover(liveDt.RecoverHP);
                    break;
                //water terrain damage
                case < 0:
                {
                    var damageHp = Math.Abs(LiveData().RecoverHP);
                    yield return Damage(damageHp, null, DamageReason.WaterTerrain);
                    yield return game01.Helper.Delay(0.2f);
                    break;
                }
            }
        }

        public void PostEndActionPhase()
        {
            TryResetBlockHP();
            TryRemoveStatusFxs();

            //reset counter attack
            _shouldCounterAttack = false;
            _counteredAttackDmg = 0;
            
            //reset shardId
            ApplyingUnitShard = null;

            //remove unit skill effect
            ProcessSkillFx(null, shouldRelay: true);

            // Reset protector
            Protector = null;
            CleanUpStatsOnEndTurn();
        }


        public void RemoveStatusFxs(
            List<UnitStatusFXs> removeableStatuses,
            bool shouldRelay = true)
        {
            if (!removeableStatuses.Any()) return;
            if (shouldRelay) game01.LogUnitRemoveStatus(this, removeableStatuses);
            foreach (var statusFx in removeableStatuses)
            {
                if(statusFx == UnitStatusFXs.Weak && shouldRelay){
                HP = _initMaxHP;
                if(_hpRecoverAfterWeak > 0 && !IsDead){
                LiveHP += _hpRecoverAfterWeak;
                _hpRecoverAfterWeak = 0;
                }
                }
                game01.ActionLogger.Info($"[INFO][REMOVING status {statusFx.ToString()}]");
                
                lock (ApplyingStatusFxs)
                {
                    ApplyingStatusFxs.ForceRemove(statusFx);
                    if (statusFx == UnitStatusFXs.Block)
                    {
                        LiveBLK = 0;
                    }
                }

               
                ToggleStatusFx(statusFx, false);
                if (UnitCircle != null) UnitCircle.ToggleStatus(statusFx, false);
            }
        }

        public void ToggleStatusFxs(bool isShown = true)
        {
            foreach (var unitStatusFX in ApplyingStatusFxs.Keys.ToList())
            {
                ToggleStatusFx(unitStatusFX, isShown);
            }
        }

        public void ToggleStatusFx(UnitStatusFXs status, bool isShown)
        {
            switch (status)
            {
                case UnitStatusFXs.Poison:
                    TogglePoisonFx(isShown);
                    break;
                case UnitStatusFXs.DarkFlame:
                {
                  
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use

                        //comment code because don't have FX darkFlame
                        /*StartCoroutine(ShowGameObjectFx(DarkFlameFx, isLooped: true, onInitialized: (objectFx) =>
                    {
                        _hangingFxObject.Add(status, objectFx);
                    }));*/
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.HpConnection:
                {
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.HpConnectionFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.Confused:
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.ConfusingFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); },
                            offsetY: UnitConfig.unitInfo.height * 1.5f));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                case UnitStatusFXs.Staggered:
                    ToggleStatusFxSpine(StatusEffectAssetType.Staggered, isShown);
                    break;
                case UnitStatusFXs.Isolation:
                {
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.IsolationFx, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                }
                case UnitStatusFXs.Invincible:
                    if (isShown && !_hangingFxObject.ContainsKey(status))
                    {
                        // Apply fx and save object to dict for future use
                        StartCoroutine(ShowGameObjectFx(GameResourceFx.shieldEffectPrefab, isLooped: true,
                            onInitialized: (objectFx) => { _hangingFxObject.Add(status, objectFx); }));
                    }
                    else if (!isShown)
                    {
                        // DestroyInGame hanging fx
                        if (!_hangingFxObject.ContainsKey(status)) return;
                        Destroy(_hangingFxObject[status]);
                    }

                    break;
                case UnitStatusFXs.Sleep:
                    ToggleStatusFxSpine(StatusEffectAssetType.Sleep, isShown);
                    break;
            }

            if (!isShown) _hangingFxObject.ForceRemove(status);
        }

        public void TryRemoveStatusFxs()
        {
            var removeableStatuses = new List<UnitStatusFXs>();
          //  Logger.Info("TryRemoveStatusFxs:", UnitConfig.unitInfo.id);
            foreach (var statusFx in ApplyingStatusFxs.Keys.ToList())
            {
                var data = ApplyingStatusFxs[statusFx];
                Logger.Info("TryRemoveStatusFxs loop:", UnitConfig.unitInfo.id+"/"+data.turn+"/"+data.value);
                if (data.turn <= -1) continue;
                if (data.value == 0 && data.turn == 0) removeableStatuses.Add(statusFx);
                else data.turn -= 1;
                game01.ActionLogger.Info($"[INFO][{statusFx.ToString()}] turn left = {data.turn}");
                if (data.turn == 0){
removeableStatuses.Add(statusFx);
                } 
                if (UnitCircle != null) UnitCircle.RefreshStats(statusFx, data);
            }

            RemoveStatusFxs(removeableStatuses);
        }

        public void TryResetBlockHP() //reset block when end turn && block < 1
        {
            //if unit using status barricaded -> break
            if (ApplyingStatusFxs.ContainsKey((UnitStatusFXs.Barricaded))) return;

            var liveDt = LiveData();
            var maxBlockDecreased = liveDt.LiveBLK;
            var rr44Value = Common.round(game01.GetBuffFloatValue(RougelikeRelics.ShieldInsignia, this));
            if (rr44Value != 0) maxBlockDecreased = rr44Value;
            LiveBLK = Math.Max(liveDt.LiveBLK - maxBlockDecreased, 0);
        }


        private IEnumerator ProcessBodySwap(BattleUnit enemy)
        {
            ToggleForAction(true, true);
            enemy.ToggleForAction(false, true);
            var liveData = this.LiveData();
            var enemyLiveData = enemy.LiveData();
            ATK = enemyLiveData.OriginalATK;
            SPD = enemyLiveData.OriginalSPD;
            HP = enemyLiveData.OriginalHP;
            LiveHP = Common.round(this.LiveData().MaxHP * enemyLiveData.PercentHP);
            yield return ShowText("Swap Body");

            enemy.ATK = liveData.OriginalATK;
            enemy.SPD = liveData.OriginalSPD;
            enemy.HP = liveData.OriginalHP;
            enemy.LiveHP = Common.round(enemy.LiveData().MaxHP * liveData.PercentHP);
            enemy.ToggleForAction(false, false);
            ToggleForAction(true, false);
        }

        public IEnumerator PhaseInitDefaultAction()
        {
            // Trigger buff/debuff
            if (Element == ElementType.Earth && !isEnemy)
                yield return game01.TriggerBuffAction(WaveDefenseBuff.TriggerEarthUnit30BlockEachTurn, this);
            if (isEnemy)
                yield return game01.TriggerDebuffAction(WaveDefenseDebuff.AddAllEnemy20BlockEachTurn, this);
            if (UnitConfig.unitInfo.action == ActionType.Protector)
                yield return SetProtectTarget();
        }

        /// <summary>
        /// Chọn ra một Unit đồng minh có %HP thấp nhất làm mục tiêu bảo vệ, và nhận thay mọi sát thương mà Unit đó nhận được trong lượt này. 
        /// Sát thương có tính quan hệ tứ hành.
        /// </summary>
        private IEnumerator SetProtectTarget()
        {

            var availableUnits = game01.GetAllyUnits(this, isAliveOnly: true, false, false, false)
                .Where(u => u.UniqueId != this.UniqueId).ToList();
            var protectableTarget = Common.Min(availableUnits, x => x.LiveHP);

            yield return protectableTarget.SetProtector(this);
            yield return null;
        }


        public IEnumerator ProtectAction(bool shouldRelay = true
        )
        {
            if (ProtectingTarget == null) yield break;
            if (shouldRelay) game01.LogProtectTarget(ProtectTargetActionType.Action, this, ProtectingTarget);

            game01?.ActionLogger.Info(
                $"[{this.UnitConfig.unitInfo.id}][PROTECTED] {ProtectingTarget.UnitConfig.unitInfo.id}");
            yield return ProtectingTarget.ShowText("Protected", Color.gray);
            yield return null;
        }

        /// <summary>
        /// Thực hiện hành động trước khi thực hiện tấn công mặc định
        /// </summary>

        public IEnumerator PreDefaultAction()
        {
            var preDefaultPassiveSkills = new List<UnitSkillType>()
            {
                UnitSkillType.Wondersmithing
            };
            foreach (var skill in preDefaultPassiveSkills
                         .Select(this.GetUnitSkill)
                         .Where(skill => skill != null))
            {
                yield return TriggerPassiveSkillAction(skill);
                yield break;
            }
        }


        /// <summary>
        /// Thực hiện hành động của Unit, bao gồm:
        /// - Đánh thường
        /// - Đòn đánh sử dụng Rune
        /// - Đòn đánh sử dụng Active skill (bằng cách sử dụng Rune)
        /// </summary>
        
        public IEnumerator DefaultAction()
        {
            // ? Currently not being used yet
            // yield return defaultActionBomb();


            if (IsDead) yield break;
            /*[Update logic 16/12/24]*/
            if (IsConfusing &&ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover) ) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Sleep)) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Staggered)) yield break;
            if (!string.IsNullOrEmpty(ApplyingUnitShard?.id))
            {
                Logger.Info("Triggering applying shard action", JsonConvert.SerializeObject(ApplyingUnitShard));

                var enemy = GetRandomUnit(!IsConfusing, except: this);
                var unitData = LiveData();
                switch (ApplyingUnitShard.id)
                {
                    case "UC-03":
                    {
                        // Unit mục tiêu thực hiện Hành động mặc định hai lần.
                        yield return Attack();
                        yield return Attack();
                    }
                        break;
                    case "UC-04":
                    {
                        // Tấn công với sát thương bằng (pA)% MaxHP của Unit này.
                        var value = Common.round(unitData.MaxHP * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> maxHP ({unitData.MaxHP}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(dmg: value);
                        break;
                    }
                    case "UC-11":
                    {
                        // Tấn công với sát thương bằng (pA)% ATK nhân với với mỗi ô Địa hình xung quanh Unit mục tiêu mà có cùng @Hệ Tứ hành với Unit mục tiêu đó.
                        // Nếu không có ô Địa hình hợp lệ nào, gây (pB) DMG.
                        // Nếu nằm kề 2 ô của Địa hình lớn thì sẽ tính là 2 ô.
                        if (enemy == null) yield break;
                        var totalCells = enemy.GetSurroundingCells().Count(x =>
                            (x.Cell3 != null && x.Cell3.Element == enemy.Element) ||
                            x.Element == enemy.Element);
                        var dmg = Common.round((unitData.ATK * ApplyingUnitShard.pA / 100f) * totalCells);
                        if (totalCells < 1) dmg = ApplyingUnitShard.pB;

                        if (totalCells < 1)
                        {
                            game01.ActionLogger.Info(
                                $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> pB ({ApplyingUnitShard.pB}) = {dmg}");
                        }
                        else
                            game01.ActionLogger.Info(
                                $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> totalCells ({totalCells}) * {unitData.ATK} * pA ({ApplyingUnitShard.pA / 100f}) = {dmg}");

                        yield return Attack(enemy, dmg);
                        break;
                    }
                    case "UC-14":
                    {
                        // Tấn công một mục tiêu ngẫu nhiên với DMG = (pA)% ATK, và chuyển hóa (pB)% DMG thành HP hồi phục cho bản thân.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(enemy, value);

                        var healingAmount = Common.round(enemy.LastReceivedDamageValue * ApplyingUnitShard.pB / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Heal) -> prevDmg ({enemy.LastReceivedDamageValue}) * pB ({ApplyingUnitShard.pB / 100f})  = {healingAmount}");
                        yield return Recover(healingAmount);
                    }
                        break;
                    case "UC-20":
                    {
                        // Tấn công 3 lần, mỗi lần lên một đối thủ ngẫu nhiên (check riêng biệt), với DMG = (pA)% ATK.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        yield return Attack(dmg: value);
                        yield return Attack(dmg: value);
                        yield return Attack(dmg: value);
                    }
                        break;
                    case "UC-21":
                    {
                        // Hy sinh lượng HP tương đương (pA)% Base MaxHP để tấn công gây sát thương DMG = (pB)% ATK.
                        var sacrificedHpAmount = Common.round(unitData.OriginalHP * ApplyingUnitShard.pA / 100f);
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pB / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Lose HP) -> baseHp ({unitData.OriginalHP}) * pA ({ApplyingUnitShard.pA / 100f})  = {sacrificedHpAmount}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pB ({ApplyingUnitShard.pB / 100f})  = {value}");

                        yield return Damage(sacrificedHpAmount, null);
                        yield return Attack(dmg: value);
                    }
                        break;
                    case "UC-24":
                    {
                        // Với mỗi trạng thái Debuff độc nhất (unique) mà Unit có,
                        // tấn công một lần lên một đối thủ ngẫu nhiên với DMG = (pA)% ATK.
                        var debuffStatuses = (from item in ApplyingStatusFxs.Keys
                            let unitStatus = Common.unitInfoData.status.First(x => x.type == item)
                            where !unitStatus.buff
                            select item).ToList();

                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        for (var i = 0; i < debuffStatuses.Count; i++)
                        {
                            yield return Attack(dmg: value);
                        }

                        break;
                    }
                    case "UC-26":
                    {
                        if (enemy == null) break;

                        // Unit tấn công gây sát thương DMG = (pA)% ATK, 
                        // sau đó nhận (pB) @Block về bản thân.
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Apply BLOCK) -> pB ({ApplyingUnitShard.pB})");

                        yield return Attack(enemy, value);
                        yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, ApplyingUnitShard.pB);
                        break;
                    }
                    case "UC-27":
                    {
                        // Unit tấn công hai lần lên một mục tiêu,
                        // lần đầu với sát thương DMG = (pA)% ATK mỗi lần.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(enemy, value);
                        yield return Attack(enemy, value);
                    }
                        break;
                    case "UC-29":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương DMG = (pA)% ATK và bỏ qua quan hệ Tứ hành giữa Unit và mục tiêu.
                        var value = Common.round(LiveData().ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        yield return Attack(enemy, value, ignoreElementBonus: true);
                        break;
                    }
                    case "UC-33":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương tương đương DMG = (pA)% ATK * ( [số lượng Enemy còn sống] / [số lượng Ally còn sống] ).
                        var aliveEnemyCount = game01.GetEnemyUnits(this, isAliveOnly: true).Count;
                        var aliveAllyCount = game01.GetAllyUnits(this, isAliveOnly: true).Count;
                        var atkPercentage = (1f * aliveEnemyCount / (aliveAllyCount == 0 ? 1 : aliveAllyCount)) *
                            ApplyingUnitShard.pA / 100f;
                        var value = Common.round(unitData.ATK * atkPercentage);

                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> {unitData.ATK} * pA ({ApplyingUnitShard.pA / 100f}) * (aliveEnemy ({aliveEnemyCount}) / aliveUnit ({aliveAllyCount})) = {value}");
                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-41":
                    {
                        if (enemy == null) break;
                        //Unit tấn công gây sát thương DMG = (pA)% ATK * số lượt hiện tại của trận đấu.
                        var value = Common.round(LiveData().ATK * game01.CurrentTurn * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f}) * currentTurn ({game01.CurrentTurn})  = {value}");

                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-44":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương DMG = (pA)% ATK. 
                        // Với mỗi (pB)% HP mà Unit đã mất, sát thương sẽ được tăng lên (pC)% DMG.
                        var atkPercentage = ApplyingUnitShard.pA / 100f;
                        var baseAtkPercentage = atkPercentage;
                        var hpPercentageLeft = unitData.LiveHP * 1f / unitData.MaxHP;
                        var hpPercentageLost = 1 - hpPercentageLeft;
                        var hpPercentageDivider = ApplyingUnitShard.pB / 100f;
                        atkPercentage += (hpPercentageLost / hpPercentageDivider) * ApplyingUnitShard.pC / 100f;
                        var value = Common.round(unitData.ATK * atkPercentage);

                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> baseIncreased%ATK={baseAtkPercentage}, %HpLost({hpPercentageLost}, count={hpPercentageDivider}) -> {atkPercentage}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * increased%ATK ({atkPercentage}) = {value}");

                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-81":
                        {
                            var atkPercentage = ApplyingUnitShard.pA / 100f;
                            var countTerrain = GetSurroundingCells().Where(c => c.Element == Element).Count();
                            var value = Common.round(unitData.ATK * atkPercentage * countTerrain);
                            yield return Attack(enemy, value>1?value:1);
                            break;
                        }
                    case "UC-09":
                    case "UC-07":
                    case "UC-05":
                        yield return SkillAction(UnitAttackAction);
                        break;

                }

                ApplyingUnitShard = null;
                yield break;
            }

            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Daze)) yield break;

            // Check action type then execute corresponding action
            switch (UnitConfig.unitInfo.action)
            {
                case ActionType.Heal:
                    yield return TryHeal();
                    break;
                case ActionType.CounterAttack:
                case ActionType.Idle: //do nothing
                case ActionType.Protector:
                    break;
                case ActionType.Special:
                    yield return SpecialAttack();
                    break;
                case ActionType.BasicAtk:
                default:
                    yield return Attack();
                    break;
            }
        }

        private IEnumerator TryHeal()
        {
            switch (UnitConfig.unitInfo.id)
            {
                case "T-05":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Attack));
                        yield return new WaitForSeconds(0.32f);
                        int amountHealToSurround = LiveData().ATK;
                        var surroundTarget = GetSurroundingUnits().Where(u => GetUnits(isEnemyOnly: IsConfusing, except: this).Contains(u));              
                        foreach (var target in surroundTarget)
                        {                           
                            yield return target.Recover(amountHealToSurround);
                        }
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Idle));
                        break;
                    }
                case "T-13":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Attack));
                        var allies = GetUnits(false, except: this);
                        var lowestHpAlly = allies.OrderBy(u => (double)u.LiveHP/u.MaxHp ).FirstOrDefault();
                        if(lowestHpAlly == null) break;
                        int amountHealToSurround = LiveData().ATK;
                        yield return lowestHpAlly.Recover(amountHealToSurround);
                        yield return game01.Helper.Delay(0.3f);
                        foreach (var u in allies)
                        {
                            yield return u.ClearDebuffs();
                        }
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Idle));
                        break;
                    }
                default:
                    yield return ShowBattleAction(HealAction(), AttackActionType.Buff);
                    break;
            }
        }

        private IEnumerator SpecialAttack()
        {
            Logger.NotificationInfo($"({UniqueId}) Special attack!");
            switch (UnitConfig.unitInfo.id)
            {
                case "M-12":
                    var chanceRates = new List<int>() { 100, 50, 20 };
                    var aoeAttackValue = Common.round(LiveData().ATK * 0.7f);
                    var healAmount = Common.round(LiveHP * 0.6f);
                    var recoveringTarget = this;
                    if (IsConfusing)
                    {
                        chanceRates = new List<int>() { 0, -1, 100 };
                        recoveringTarget = GetRandomUnit();
                    }

                    var actionsWithChance = new Dictionary<int, IEnumerator>
                    {
                        // 50% Đánh thường với 100% dmg
                        { chanceRates[0], Attack() },
                        // 30% Đánh AOE với 70% dmg
                        {
                            chanceRates[1], Attack(dmg: aoeAttackValue, customAttackIndex: (int)AttackActionType.Skill2)
                        },
                        // Heal 60% HP hiện tại
                        {
                            chanceRates[2],
                            ShowBattleAction(recoveringTarget.Recover(healAmount), AttackActionType.Buff)
                        }
                    };
                    yield return ProcessActionByChance(actionsWithChance);
                    break;
                case "M-49":
                {
                    // Đến lượt, thực hiện 3 đòn tấn công độc lập liên tiếp, mỗi đòn DMG = 100% ATK.
                    yield return Attack();
                    yield return Attack();
                    yield return Attack();
                    break;
                }
                case "T-10":
                {
                    game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                    var allies = GetUnits(false, except:this);
                    foreach (var ally in allies)
                    {
                        yield return ally.ApplyStatusFx(UnitStatusFXs.Steel, 2, null);
                    }
                        yield return game01.Helper.Delay(0.4f);
                        yield return Attack();
                        break;
                }
                case "T-11":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        var surroundUnits = GetSurroundingUnits();
                        yield return game01.Helper.Delay(1f);
                        yield return Attack(surroundUnits);
                        break;
                    }
                case "T-12":
                    {
                        yield return ApplyStatusFx(UnitStatusFXs.Cover, 2, null);
                        yield return ApplyStatusFx(UnitStatusFXs.Barricaded,2, null);
                        yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, value: 30);
                        break;
                    }
                case "T-06":
                    {
                        break;
                    }
            }
        }

        private IEnumerator ProcessActionByChance(Dictionary<int, IEnumerator> actionsWithChance)
        {
            // Roll
            var rolledPercentage = Common.random.Next(0, 101);
            Logger.Info("ProcessActionByChance", $"Rolled percentage={rolledPercentage}");

            // Validate and perform corresponding action
            // Sort chance by ascending order
            var sortedKeys = actionsWithChance.Keys.ToList();
            sortedKeys.Sort();
            foreach (var checkpoint in sortedKeys.Where(checkpoint => rolledPercentage <= checkpoint))
            {
                Logger.Info("ProcessActionByChance", $"Action with percentage={checkpoint} triggered");
                yield return actionsWithChance[checkpoint];
                // Exit
                yield break;
            }

            // Trigger last action if no action triggered (default action)
            Logger.Warning("ProcessActionByChance", $"Trigger default action");
            yield return actionsWithChance[sortedKeys[^1]];
        }


        private IEnumerator HealAction()
        {
            // StartCoroutine(Common.initEffectObject(healingFxPrefab, transform, LayerName: LayerName, sortingOrder: "100"));
            game01.LogTriggerEvent(RSGameSocketTriggerEventType.HealingBuff);
            SoundManager.Instance.PlaySfx(SfxClips.HealingAll);
            // yield return game01.Helper.Delay(0.3f);

            var units = new List<BattleUnit>() { GetUnitByPercentHP(IsConfusing) };
            var liveData = this.LiveData();
            foreach (var item in units)
            {
                if (item == null) continue;
                var value = liveData.ATK;
                StartCoroutine(item.Recover(value, playSound: false));
                yield return game01.Helper.Delay(0.5f);
            }

            yield return game01.Helper.Delay(0.5f);
        }

        private BattleUnit GetRandomUnit(bool isEnemy = true, bool isAlive = true, BattleUnit except = null)
        {
            var list = GetUnits(isEnemy, isAlive, except ? except : this);
            if (list.Count == 0) return null;

            var item = list[Common.random.Next(0, list.Count)];
            return item;
        }

        [Button]
        public void testGetRandomUnit()
        {
            Debug.Log(GetRandomUnit(false,true,this).UnitConfig.unitInfo.id);
        }

        private IEnumerator ShowBattleAction(IEnumerator onComplete = null,
            AttackActionType attackActionType = AttackActionType.Normal)
        {
            game01.LogUnitBattle(UniqueId, new List<string>(), (int)attackActionType, null);
            // yield return game01.PlayVideoBattle(this, null, attackIndex: (int) attackActionType, null);

            yield return this.ToggleBattleAction(null, (int)attackActionType, null);
            yield return game01.Helper.Delay(0.07f);
            
            if (onComplete != null)
            {
                yield return onComplete;
            }

            // Turn off cell highlighter
            game01?.PostVideoBattle();
        }

        public IEnumerator Attack(
            List<BattleUnit> targets,
            int dmg = -1,
            bool isTriggerAttack = false,
            int? customAttackIndex = null,
            bool ignoreElementBonus = false,
            bool isCounterAttack=false)
        {
            if (game01 is null) yield break;
            if (IsDead) yield break;
            if (dmg < 1)
            {
                var liveDt = LiveData();
                dmg = liveDt.ATK;
            }

            if (!targets.Any()) yield break;
            
            print($"{UnitConfig.unitInfo.id} attack {string.Join(",", targets.Select(x=>x.UnitConfig.unitInfo.id))}");

            _lastAttack = null;
            var damage = dmg;
            _hasTargetPreAttackActionTriggered = false;
            var attackIndex = isTriggerAttack switch
            {
                false when UnitAttackAction == UnitAttackAction.RuneAction1 => (int)AttackActionType.Skill1,
                false when UnitAttackAction == UnitAttackAction.RuneAction2 => (int)AttackActionType.Skill2,
                false when UnitAttackAction == UnitAttackAction.RuneAction3 => (int)AttackActionType.Skill3,
                _ => customAttackIndex ?? (int)AttackActionType.Normal
            };

            // Pre attack actions
            yield return PreAttackAction(targets, damage, attackIndex, isTriggerAttack, ignoreElementBonus);

            if (!_hasTargetPreAttackActionTriggered)
            {
                // Trigger default action if pre attack action is not triggered
                yield return AttackAction(targets, damage, attackIndex, isTriggerAttack, ignoreElementBonus,isCounterAttack);
            }

            // Post attack actions
            yield return PostAttackAction(targets, targets.Count > 1,attackIndex,isCounterAttack);

            if (isTriggerAttack) yield break;
            
            

            foreach (var counterableTarget in _lastAttack?.Keys.ToList() ?? new List<BattleUnit>())
            {
                yield return counterableTarget.CounterAttackAction(this);
            }
        }

        public IEnumerator Attack(
            BattleUnit target = null,
            int dmg = -1,
            bool isTriggerAttack = false,
            int? customAttackIndex = null,
            bool ignoreElementBonus = false,
            bool isCounterAttack= false
        )
        {
            var isMultipleAttack = UnitConfig.unitInfo.attackType == AttackType.Aoe;
            if (!isMultipleAttack && target is { IsDead: true }) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Staggered)) yield break;

            var attackIndex = isTriggerAttack switch
            {
                false when UnitAttackAction == UnitAttackAction.RuneAction1 => (int)AttackActionType.Skill1,
                false when UnitAttackAction == UnitAttackAction.RuneAction2 => (int)AttackActionType.Skill2,
                false when UnitAttackAction == UnitAttackAction.RuneAction3 => (int)AttackActionType.Skill3,
                _ => customAttackIndex ?? (int)AttackActionType.Normal
            };

            switch (UnitConfig.unitInfo.id)
            {
                // ATTACK MULTI UNITS ============
                case "M-12" when attackIndex == (int)AttackActionType.Skill2:
                case "U-67" when attackIndex == (int)AttackActionType.Skill3:
                    isMultipleAttack = true;
                    break;
            }

            isMultipleAttack = isMultipleAttack && target == null;
            var targetUnits = isMultipleAttack
                ? GetUnits(!IsConfusing, except: this)
                : new List<BattleUnit>()
                {
                    target
                    ?? GetRandomUnit(!IsConfusing, except: this)
                };
            if (!targetUnits.All(x => x is not null)) yield break;
            
            yield return Attack(targetUnits, dmg, isTriggerAttack, customAttackIndex, ignoreElementBonus,isCounterAttack);

        }


        public IEnumerator CounterAttackAction(BattleUnit target)
        {
            var canCounterAttack = _shouldCounterAttack || new List<ActionType>
            {
                ActionType.Idle,
                ActionType.CounterAttack
            }.Contains(UnitConfig.unitInfo.action);
            if (!canCounterAttack) yield break;
            if (target.IsDead) yield break;
            if(ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover) && !target.isEnemy) yield break; //nếu đang mang trong mình cover và bị đánh thì sẽ không đánh lại (dùng cho case đánh chính mình đối với ngựa tank)
            _counteredAttackDmg = UnitConfig.unitInfo.action switch
            {
                // Override counter attack dmg on default action types
                ActionType.CounterAttack => target.LiveData().ATK,
                ActionType.Idle => Common.round(target.LiveData().ATK * 0.3f),
                _ => _counteredAttackDmg
            };
            yield return Attack(target, _counteredAttackDmg, true);
            yield return game01.Helper.Delay(0.2f);
        }


        private IEnumerator PreAttackAction(List<BattleUnit> targets, int damage, int attackIndex, bool isTriggerAttack,
            bool ignoreElementBonus)
        {
            var target = targets.First();
            var passiveSkillTypes = new List<UnitSkillType>()
            {
                UnitSkillType.SplitFlesh
            };
            foreach (var skillType in passiveSkillTypes)
            {
                var skill = target.GetUnitSkill(skillType);
                if (skill == null) continue;
                switch (skillType)
                {
                    case (UnitSkillType.SplitFlesh):
                    {
                        yield return target.TriggerPassiveSkillAction(skill,
                            (data) => { _hasTargetPreAttackActionTriggered = true; });
                        if (!_hasTargetPreAttackActionTriggered) break;
                        yield return AttackAction(targets, 1, attackIndex, true, true);
                        break;
                    }
                    default:
                        _hasTargetPreAttackActionTriggered = true;
                        break;
                }

                break;
            }

            // Try getting coverable unit
            //for ally cover single attack
            if (targets.Count == 1)
            {
                var coveringUnit = targets[0].GetCoverableUnit(this);
                if (coveringUnit != null)
                {
                    Logger.Info("Attack", "Covering single attack");
                    targets.Clear();
                    targets.Add(coveringUnit);
                }
            }
        }


        private IEnumerator PostAttackAction(List<BattleUnit> targets,
            bool isMultipleAttack = false,int attackIndex=0,bool isCounterAttack=false)
        {
            var actor = this;
            foreach (var target in targets)
            {
                var targetPassiveSkills = new Dictionary<UnitSkillType, bool>()
                {
                    { UnitSkillType.Endure, !isMultipleAttack },
                    { UnitSkillType.HardenedFlesh, !target.IsDead },
                    { UnitSkillType.CeramicArmor, !target.IsDead && !isCounterAttack}, //Khi bị đánh lại bằng damage phản đòn -> ko kích hoạt passive phản đòn của CeramicArmor
                    { UnitSkillType.Foliage, !target.IsDead },
                    { UnitSkillType.EyesForEyes, !target.IsDead && !isCounterAttack }, //Khi bị đánh lại bằng damage phản đòn -> ko kích hoạt passive phản đòn của EyesForEyes
                    { UnitSkillType.EarthbornBlood, !target.IsDead && attackIndex>0   },
                    {
                        UnitSkillType.HealingSalt, !target.IsDead
                                                   && (_lastAttack?.Any((attackData) =>
                                                           attackData.Key.UniqueId == target.UniqueId
                                                           // Same time -> same attack
                                                           && attackData.Value.createdAt ==
                                                           target.FirstHitInTurn?.createdAt)
                                                       ?? false)
                    }
                };
                var actorPassiveSkills = new Dictionary<UnitSkillType, bool>()
                {
                    { UnitSkillType.ChainOfDeath, target.IsDead },
                    { UnitSkillType.Mudshot, !target.IsDead },
                    { UnitSkillType.PoisonBite, !target.IsDead },
                    { UnitSkillType.TrackingBug, !target.IsDead },
                    { UnitSkillType.SleepingPill, !target.IsDead },
                    { UnitSkillType.DulledSenses, !target.IsDead },
                    { UnitSkillType.PoisonTouch, !target.IsDead},
                    { UnitSkillType.Phalanx, !target.IsDead},
                    {
                        UnitSkillType.SharpKnives, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                   ?? false
                    },
                    {
                        UnitSkillType.TroubledWater, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                     ?? false
                    },
                    {
                        UnitSkillType.Whistle, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                               ?? false
                    },
                    {
                        UnitSkillType.Transparency, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                    ?? false
                    },
                    {
                        UnitSkillType.Photosynthesis, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                      ?? false
                    },
                    {
                        UnitSkillType.DarkWarp, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                ?? false
                    },
                };

                Logger.Info("Try triggering on actor side");
                // Trigger on actor side
                foreach (var skillData in actorPassiveSkills)
                {
          
                    var skill = actor.GetUnitSkill(skillData.Key);
                    if (skill == null) continue;
                    yield return actor.TriggerPassiveSkillAction(skill, canTrigger: skillData.Value, targets: targets);
                }

                Logger.Info("Try triggering on target side");
                // Trigger on target side
                foreach (var skillData in targetPassiveSkills)
                {
                    
                    var skill = target.GetUnitSkill(skillData.Key);
                    if (skill == null) continue;
                    yield return target.TriggerPassiveSkillAction(skill, canTrigger: skillData.Value,
                        targets: new List<BattleUnit>(){this});
                }

            

              
                
                yield return TriggerAttackEffect(target);
            }
        }

        private IEnumerator TriggerAttackEffect(BattleUnit target)
        {
            var effects = new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>();
            switch (target.UnitConfig.unitInfo.id)
            {
                default:
                {
                    var attackEffectsByChances =
                        new Dictionary<string, Dictionary<RSGameSocketActionUnitApplyStatusFx, int>>()
                        {
                            // - Mỗi đòn đánh có 25% khả năng gây trạng thái @Confused (1 lượt)
                            {
                                "M-13", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        25
                                    }
                                }
                            },
                            {
                                "M-16", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 50% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-25", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 50% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-30", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Sleep (3 lượt)
                            {
                                "M-22", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Sleep, turn = 3 },
                                        40
                                    }
                                }
                            },
                            {
                                "M-23", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Disarm, turn = 2 },
                                        40
                                    }
                                }
                            },
                            {
                                "M-35", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            {
                                "M-36", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            {
                                "M-38", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        20
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 25% khả năng gây trạng thái @Confused (1 lượt)
                            //update 11/10/2024 xóa bỏ hiệu ứng confuse của M40 https://app.clickup.com/t/86cvz4pnr
                            /*{
                                "M-40", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        25
                                    }
                                }
                            },*/
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-41", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 30% khả năng gây trạng thái @Sleep (2 lượt)
                            {
                                "M-43", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Sleep, turn = 2 },
                                        30
                                    }
                                }
                            },
                            // Mỗi đòn đánh có 50% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-53", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            //Mỗi đòn đánh có 40% khả năng gây trạng thái @Confused (1 lượt)
                            {
                                "M-54", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Poison (2 lượt)
                            {
                                "M-56", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 2 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Disarm (1 lượt)
                            {
                                "M-50", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Disarm, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // -Mỗi đòn đánh có 50% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-59", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 15% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-49", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        15
                                    }
                                }
                            },

                        };

                    effects = attackEffectsByChances.GetValueOrDefault(UnitConfig.unitInfo.id);
                    break;
                }
            }


            if (effects != null)
            {
                foreach (var item in effects)
                {
                    foreach (var (dmgTarget, attackData) in _lastAttack)
                    {
                        if (attackData.isEvaded) continue;
                        yield return ApplyStatusFxsByChance(dmgTarget, item.Value,
                            new List<RSGameSocketActionUnitApplyStatusFx>() { item.Key });
                    }
                }
            }

            yield return null;
        }


        private IEnumerator AttackAction(
            List<BattleUnit> targets,
            int damage,
            int attackIndex,
            bool isTriggerAttack,
            bool ignoreElementBonus = false,
            bool isCounterAttack=false)
        {
            targets = targets.FindAll(u => u is not null);
            var damageData = new Dictionary<BattleUnit, RSCheckDamageDie>();
            var pillarDmgValues = new Dictionary<BattleUnit, int>();

            var damageHp = damage;
            var forceCrit = game01.GetBuffBoolValue(RougelikeRelics.DiabloicGrail, this);
            var forceMiss = false;

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.BlizzardCoat),
                (data) => { damageHp += data.ToInt(); });
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.ScubaDiving),
                (data) => { damageHp += data.ToInt(); });


            foreach (var item in targets)
            {
                var damageDie = item.CalculateDamageToDie(
                    damageHp,
                    this,
                    ignoreElementBonus: ignoreElementBonus,
                    forceNormalAtk: ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Dull),
                    forceCrit: forceCrit,
                    forceMiss: forceMiss);
                pillarDmgValues.Add(item, damageDie.damageHp);

                var rsPillar = item.IsThunderRodCoverDamage(damageDie.damageHp, this);
                if (rsPillar.result)
                {
                    damageDie.damageHp = 0;
                    damageDie.isDead = false;
                }

                damageData.Add(item, damageDie);
            }

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.GreatTree),
                (data) =>
                {
                    damageData.Clear();
                    var damageHpByUnitIds =
                        JsonConvert.DeserializeObject<Dictionary<string, int>>(JsonConvert.SerializeObject(data));
                    foreach (var (unitId, dmg) in damageHpByUnitIds)
                    {
                        var enemy = targets.First(u => u.UniqueId == unitId);
                        var damageDie = enemy.CalculateDamageToDie(
                            damageHp,
                            this,
                            ignoreElementBonus: ignoreElementBonus,
                            forceNormalAtk: ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Dull),
                            forceCrit: forceCrit,
                            forceMiss: forceMiss);
                        pillarDmgValues.ForceAdd(enemy, damageDie.damageHp, true);

                        var rsPillar = enemy.IsThunderRodCoverDamage(damageDie.damageHp, this);
                        if (rsPillar.result)
                        {
                            damageDie.damageHp = 0;
                            damageDie.isDead = false;
                        }

                        damageData.Add(enemy, damageDie);
                    }
                },
                targets: targets,
                data: new Dictionary<string, object>()
                {
                    { "ignore_element_bonus", ignoreElementBonus },
                    { "damage_hp", damageHp }
                });

            game01.LogUnitBattle(UniqueId, targets.Select(x => x.UniqueId).ToList(), attackIndex,
                damageData.Values.First());
            yield return ToggleBattleAction(targets, attackIndex, damageData.Values.First());
               

            var damageReason = GetDamageReason((AttackActionType)attackIndex);

            for (var i = 0; i < targets.Count; i++)
            {
                var item = targets[i];
                var damageDie = damageData[item];
                var damageValue = pillarDmgValues[item];
                damageDie.damageHp = damageValue;

                /*use for case :When attacked, Unit with this status will launch
            a counterattack on its attacker with DMG = 100% ATK. AND IF THIS IS A ATTACK COUNTER -> NOT RIPOSTE*/
                if (item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Riposte) && damageDie.damageHp != 0 && !isCounterAttack)
                {
                    yield return Damage(item.UnitConfig.unitInfo.atk, null);
                    item.TryRiposte();
                }

                if (UnitConfig.unitInfo.id == "U-67")
                {
                    if (i == 0)
                        yield return item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded));
                    else
                        StartCoroutine(game01.Helper.DelayCoroutine(0.15f * (i - 1), () =>
                        {
                            StartCoroutine(item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                                customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded)));
                        }));
                }
                else
                {
                    if (i == targets.Count - 1)
                        yield return item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded));
                    else
                        StartCoroutine(item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded)));
                }
            }

            foreach (var item in targets)
            {
                yield return item.DamageEnd();
            }

            if (!GameConfig.ShouldSkipVisual) yield return ToggleBattleAction(targets);

            game01.HasFirstAllyAttackTriggered =
                game01.HasFirstAllyAttackTriggered || (!this.isEnemy && !this.IsSubUnit);
            game01.HasFirstEnemyAttackTriggered =
                game01.HasFirstEnemyAttackTriggered || (this.isEnemy && !this.IsSubUnit);
            game01.HasFirstAllyAttackTriggeredInTurn =
                game01.HasFirstAllyAttackTriggeredInTurn || (!this.isEnemy && !this.IsSubUnit);
            game01.HasFirstEnemyAttackTriggeredInTurn =
                game01.HasFirstEnemyAttackTriggeredInTurn || (this.isEnemy && !this.IsSubUnit);

            // Validate > Delay for dying animation
            if (damageData.Count(x => x.Value.isDead) > 0)
            {
                yield return game01.Helper.Delay(0.25f);
            }

            // Update stats
            if (!(_firstAttack?.Any() ?? false)) _firstAttack = damageData;
            if (!(_firstAttackInTurn?.Any() ?? false)) _firstAttackInTurn = damageData;
            _lastAttack = damageData;
            _lastAttackInTurn = damageData;

        }

        public static DamageReason GetDamageReason(AttackActionType actionType, string unitId, bool shouldLoadExternal = false)
        {
            var gameBattleDamageData = GameResources.Instance.getGameBattleDamageData(shouldLoadExternal);

            if (!gameBattleDamageData.TryGetValue(unitId, out var attackConfigs))
                return DamageReason.PhysicalAttack;
            
            var config = attackConfigs.Find(ac => ac.attackType == actionType);

            return config?.damageReason ?? DamageReason.PhysicalAttack;
        }
        
        private DamageReason GetDamageReason(AttackActionType actionType)
        {
            return GetDamageReason(actionType, UnitConfig.unitInfo.id);
        }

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

        public IEnumerator ToggleBattleAction(List<BattleUnit> targets, int attackIndex, RSCheckDamageDie damageData)
        {
            if (GameConfig.ShouldSkipVisual)
                yield break;
            
            if (this.IsSubUnit)
            {
                if (firstActionBattle.ContainsKey(this.UnitConfig.unitInfo.id))
                {
                    yield return SetSubUnitAction(firstActionBattle[this.UnitConfig.unitInfo.id]);
                }
                yield break;
            }
            Debug.Log("ToggleBattleAction:" + UnitConfig.unitInfo.id);
            yield return HandleToggleBattleAction(targets, attackIndex,damageData);
          
            
        }
        /// <summary>
        /// Handle các trường hợp đặc biệt để thi triển process animation HOẶC  PlayVideoBattle
        /// <param name="targets"></param>
        /// <param name="attackIndex"></param>
        /// <param name="damageData"></param>
        /// <returns></returns>
        public IEnumerator HandleToggleBattleAction(List<BattleUnit> targets, int attackIndex, RSCheckDamageDie damageData)
        {
            #region Handle process hoạt ảnh các skill unit 
            if (game01?.Helper.config.EXCEPTION_SKILL.Any(pair => pair.UnitID == UnitConfig.unitInfo.id && pair.AttackIndex == attackIndex)==true)
            {
                yield return PreProcess(targets);
               
                var skillData = GetSkillDataSafe(attackIndex);
              
                if (skillData != null && skillData.active)
                {
                    CleanUpSkillFx(false);
                }
                
                yield return new WaitForSeconds(0.1f);
                yield return PostProcess();
                var keyValuePair = (UnitConfig.unitInfo.id, attackIndex);
                Logger.Info("HandleExceptionSkill :", $"{"In Process"+UnitConfig.unitInfo.id+"/"+ attackIndex}" );
                yield return HandleCaseUnitSkillException(keyValuePair,attackIndex);
                yield break;
            }

            #endregion
            
            yield return game01.PlayVideoBattle(this, targets, attackIndex, damageData);
        }

        public IEnumerator  HandleCaseUnitSkillException((string UnitID, int AttackIndex) keyValuePair, int attackIndex)
        {
                SfxClips audioClip;
                switch (keyValuePair)
                {
                    case ("U-76", 4): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.04f, 1.23f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    } //bạch tuột buff
                    case ("U-76", 3): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.26f, 1.66f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                      
                        ProcessAttackAnimation(true, attackIndex);
                        
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.3f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.6f);
                        SoundManager.Instance.PlaySfx((SfxClips)28 ,0.9f);
                        
                        yield return new WaitForSeconds(0.4f);
                        StartCoroutine(game01.ShakeCamera(0.8f, withStoneRain: false, maxAmplitude: 15));
                        yield return new WaitForSeconds(0.7f);
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    } //bạch tuột chết 
                    case ("U-68", 4): // ông già
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-1.136f, 1.138f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U68_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                      
                        if(objectEffect!=null)Destroy(objectEffect,2.3f);
                        break;
                    }
                    case ("U-76", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.02f, 1.03f);
                        GameObject objectEffect = null;
                        SoundManager.Instance.PlaySfx((SfxClips)64, 1.1f);
                        StartCoroutine(IE_ProcessAttackAnimation(true, attackIndex,preDelay:0f));
                        
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U76_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            1,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });

                        
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.7f));
                        }
                        yield return new WaitForSeconds(0.19f);
                        break;
                    }
                    case ("U-79", 2): // nightfall ranger
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.01f, 1.29f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U79_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)7, 0.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        break;
                    }
                    case ("U-72", 2): // 4 tay
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.186f, 1.634f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1f));
                        }
                        break;
                    }
                    case ("U-82", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0.02f, 1.24f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U82_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:0.9f));
                        }
                        break;
                    }
                    case ("U-52", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.041f, 1.24f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U52_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)43, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.2f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:0.9f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    } 
                    case ("U-52", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0, 1.63f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U52_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)11, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)16, 0.5f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.8f));
                        }
                        yield return new WaitForSeconds(1f);
                        break;
                    }
                    case ("U-05", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0.09f, 1.674f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U05_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(1f);
                        break;
                    }
                    case ("U-18", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U18_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.45f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(2.5f);
                        break;
                    }
                    case ("U-18", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.639f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U18_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.4f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.7f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 1f);
                        SoundManager.Instance.PlaySfx((SfxClips)40, 1.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(1.9f);
                        break;
                    }
                    case ("U-51", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U51_Skill1,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)45, 0.25f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:2f));
                        }
                        yield return new WaitForSeconds(1.8f);
                        break;
                    } //cần rechkec skill
                    case ("U-51", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.17f, 1.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)27, 1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(1.5f);
                        break;
                    } 
                    case ("U-71", 1):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.546f, 1.735f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U71_Buff,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.3f);
                        ProcessAttackAnimation(true, 4);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.15f);
                        break;
                    }
                    case ("U-71", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.87f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U72_U71_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.3f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-81", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.8f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U81_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)40, 0.85f);
                        SoundManager.Instance.PlaySfx((SfxClips)30, 0f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-86", 2):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-0.21f, 1.27f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U86_Skill2,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)66, 0.2f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-47", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-1.237f, 1.45f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U47_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)27, 0f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-73", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.559f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U73_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 0.7f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 1.2f);
                        SoundManager.Instance.PlaySfx((SfxClips)20, 1.7f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-74", 3): 
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 0.8f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U74_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)64, 0.4f);
                        SoundManager.Instance.PlaySfx((SfxClips)29, 1.1f);
                        SoundManager.Instance.PlaySfx((SfxClips)30, 0.4f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-83", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(-2f, 1.5f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U83_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    case ("U-84", 3):
                    {
                        string sortingLayer = GetLayerNameCell(CurrentCell);
                        Vector2 localPositionOffset = new Vector2(0f, 1.25f);
                        GameObject objectEffect = null;
                        yield return SpawnBattleEffect(
                            GameBattleEffect.U84_Skill3,
                            transform,
                            this.isEnemy,
                            localPositionOffset,
                            sortingLayer,
                            0,
                            (objEffect) =>
                            {
                                if (objEffect != null)
                                {
                                    objectEffect = objEffect;
                                }
                            });
                        SoundManager.Instance.PlaySfx((SfxClips)52, 0.1f);
                        ProcessAttackAnimation(true, attackIndex);
                        // Animate and destroy the effect
                        if (objectEffect != null)
                        {
                            StartCoroutine(ProcessAnimateObject(objectEffect,preDelay:1.5f));
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                    default:
                    Debug.LogError($"No matching logic for UnitID: {UnitConfig.unitInfo.id}, AttackIndex: {attackIndex}");
                    break;
                }
        }
        private IEnumerator ProcessAnimateObject(GameObject objectEffect,float fromOpacity=1f,float endOpacity=0f,float duration=0.5f,float destroyTimer=1f,float preDelay=1f)
        {
            yield return new WaitForSeconds(preDelay);
            yield return  Common.AnimateOpacityObject(objectEffect, fromOpacity, endOpacity, duration);
            Destroy(objectEffect, destroyTimer);
        }
        
        /// <summary>
        /// Set các tham số hiện UI unit tấn công và bị tấn công ở cell
        /// </summary>
        /// <param name="targets"></param>
        /// <returns></returns>
        private IEnumerator PreProcess(List<BattleUnit> targets)
        {
            Logger.Info("HandleExceptionSkillBuff :", "Pre Process");

            game01._currentGameBattleUnits = new Dictionary<string, object>
            {
                { "attackUnit", this },
                { "targetUnits", targets ?? new List<BattleUnit>() }
            };

            yield return game01.processBattleUnit(true);
        }
        /// <summary>
        /// Reset UI unit tấn công và bị tấn công ở cell
        /// </summary>
        /// <returns></returns>
        private IEnumerator PostProcess()
        {
            Logger.Info("HandleExceptionSkillBuff :", "Post Process");
            game01.PostVideoBattle();
            yield return null;
        }
        private IEnumerator SpawnBattleEffect(
            GameBattleEffect effectType,
            Transform parentTransform,
            bool isEnemy,
            Vector2 localPositionOffset,
            string sortingLayer,
            int sortingOrder,
            Action<GameObject> onComplete)
        {
            // Retrieve the prefab asynchronously
            GameObject prefabObj = null;
            yield return Common.Run<GameObject>(GameResources.Instance.RetrieveGameBattleEffect(effectType), (output) => prefabObj = output);

            if (prefabObj == null)
            {
                Debug.LogError($"Failed to retrieve battle effect: {effectType}");
                onComplete?.Invoke(null); // Invoke callback with null
                yield break;
            }

            Debug.Log("RetrieveGameBattleEffect: " + prefabObj.name);

            // Duplicate the object and configure its properties
            var objEffect = Common.duplicateObject(prefabObj);

            if (objEffect == null)
            {
                Debug.LogError("Failed to duplicate prefab object.");
                onComplete?.Invoke(null); 
                yield break;
            }

            Common.setSortingLayerOffset(objEffect, sortingLayer, sortingOrder);
            objEffect.transform.SetParent(parentTransform);

            // Rotate if the object belongs to an enemy
            if (isEnemy)
            {
                objEffect.transform.rotation = Quaternion.Euler(0, 180.0f, 0.0f);
            }

            // Set local position with offset
            objEffect.transform.localPosition = localPositionOffset;

            // Invoke callback with the created object
            onComplete?.Invoke(objEffect);
        }
        private UnitSkill GetSkillDataSafe(int attackIndex)
        {
            if (attackIndex < 0 || attackIndex > UnitConfig.unitInfo.skills.Count)
                return null;
            var skillId = UnitConfig.unitInfo.skills[attackIndex-1];
            return Common.unitInfoData.unitSkills.FirstOrDefault(x => x.id == skillId);
        }
        
        
        public IEnumerator ToggleBattleAction(List<BattleUnit> targets)
        {
            // Clean up arrows (indicators)
            this.ToggleForAction(true, false);
            foreach (var u in targets)
            {
                u.ToggleForAction(false, false);
            }

            if (this.IsSubUnit)
            {
                if (secondActionBattle.ContainsKey(this.UnitConfig.unitInfo.id))
                {
                    yield return SetSubUnitAction(secondActionBattle[this.UnitConfig.unitInfo.id]);
                }
                yield return SetSubUnitAction(UnitActionFx.Idle);
                yield break;
            }

            game01.PostVideoBattle();
        }

        



      

        // DEPRECATED (use Trigger<...>SkillAction() instead) 
        // private ReturnSet CheckSkillForAttack(UnitSkillType type)
        // {
        //     var rs = CheckUnitSkill(type);
        //     var atk = 0;
        //     
        //     if (!rs.result) return new ReturnSet(rs.result, atk);
        //
        //     var unitSkill = (UnitSkill)rs.data;
        //     atk = Common.round( LiveData().ATK * ((float)unitSkill.pA1 / 100.0f) );
        //     return new ReturnSet(rs.result, atk);
        // }


        public IEnumerator ShowGameObjectFx(GameResourceFx gameResourceFx,
            float waitDelay = 2.0f,
            float offsetY = 0,
            float offsetX = 0,
            Vector3? scale = null,
            string layerName = null,
            string sortingOrder = null,
            bool isLooped = false,
            Action<GameObject> onInitialized = null,
            Action<GameObject> onAfterSpawn = null,
            float fadeInDuration = 0.2f,
            float fadeOutDuration = 0.2f,
            bool shouldFlip = true)
        {
            var obj = GameResources.Instance.GetFxPrefab(gameResourceFx);

            if (obj is null)
            {
                yield return Common.Run<GameObject>( GameResources.Instance.RetrieveFxPrefab(gameResourceFx) , (output) => obj = output);
            }

            yield return ShowGameObjectFx(obj, waitDelay, offsetY, offsetX, scale, layerName, sortingOrder, isLooped, onInitialized,onAfterSpawn, fadeInDuration, fadeOutDuration, shouldFlip);
        }
        public IEnumerator ShowGameObjectFx(
            GameObject obj,
            float waitDelay = 2.0f,
            float offsetY = 0,
            float offsetX = 0,
            Vector3? scale = null,
            string layerName = null,
            string sortingOrder = null,
            bool isLooped = false,
            Action<GameObject> onInitialized = null,
            Action<GameObject> onafterSpawn = null,
            float fadeInDuration = 0.2f,
            float fadeOutDuration = 0.2f,
            bool shouldFlip = true)
        {
            var finalScale = (scale ?? new Vector3(1, 1, 1));
            if (shouldFlip) finalScale.x *= isEnemy ? 1 : -1;
            yield return Common.initEffectObject(
                obj,
                this.transform,
                delayDestroy: waitDelay,
                layerName: layerName ?? this.layerName,
                sortingOrder: sortingOrder,
                scale: finalScale,
                isLooped: isLooped,
                offsetX: offsetX,
                offsetY: offsetY,
                onInitialized: onInitialized, // Only run if looped, 
                onAfterSpawn: onafterSpawn,
                fadeInDuration: fadeInDuration,
                fadeOutDuration: fadeOutDuration
            );

            // obj.SetActive(true);
            // yield return game01.Helper.Delay(waitDelay);
            // obj.SetActive(false);
        }

        /// <summary>
        /// Lấy danh sách unit theo yêu cầu 
        /// <para/> - Nếu isEnemyOnly = true => Chỉ lấy attacker
        /// <para/> - Ngược lại chỉ lấy ally 
        /// </summary>
        private List<BattleUnit> GetUnits(
            bool isEnemyOnly = true,
            bool isAliveOnly = true,
            BattleUnit except = null)
        {
            // var rs = new List<BattleUnit>();
            // if (game01 == null) return rs;
            //
            // // Switch all target to opposite side (teammate -> enemies and vice versa...)
            // // if (applyingStatus.ContainsKey(UnitStatusFXs.Confused)) {
            // //     isEnemyOnly = !isEnemyOnly;
            // //     exceptUnit = this;
            // // }
            //
            // foreach (var item in game01.units)
            // {
            //     var isAlly = isEnemy == item.isEnemy || (!isEnemy && !item.isEnemy);
            //     switch (isEnemyOnly)
            //     {
            //         case true when isAlly:
            //         case false when !isAlly:
            //             continue;
            //     }
            //
            //     if (isAliveOnly && item.IsDead) continue;
            //     if (except?.UniqueId == item.UniqueId) continue;
            //     rs.Add(item);
            // }
            //
            // return rs;
            if (isEnemyOnly)
            {
                return game01.GetEnemyUnits(this, isAliveOnly);
            }

            return game01.GetAllyUnits(
                this,
                isAliveOnly,
                includeCurrentSelf: except?.UniqueId != this.UniqueId);
        }

        private BattleUnit GetUnitByPercentHP(bool isEnemyOnly = true, BattleUnit except = null,
            bool getLowestPercentHP = true)
        {
            var units = GetUnits(isEnemyOnly, except: except);
            var unitHpData = new Dictionary<float, List<BattleUnit>>();

            foreach (var item in units)
            {
                if (except == item) continue;
                var liveData = item.LiveData();
                if (!unitHpData.ContainsKey(liveData.PercentHP))
                    unitHpData.Add(liveData.PercentHP, new List<BattleUnit>());
                var listUnit = unitHpData[liveData.PercentHP];
                listUnit.Add(item);
            }

            var keys = unitHpData.Keys.ToList();
            if (keys.Count < 1) return null;

            keys.Sort();
            var selectedKey = getLowestPercentHP ? keys[0] : keys[^1];
            var selectedUnits = unitHpData[selectedKey];
            return selectedUnits[Common.random.Next(selectedUnits.Count)];
        }

        private BattleUnit GetUnitBySpeed(bool isEnemyOnly = true, BattleUnit exceptUnit = null,
            bool getHighestSpeed = true)
        {
            var units = GetUnits(isEnemyOnly);
            BattleUnit selectedUnit = null;
            UnitLiveData selectedLiveData = null;
            foreach (var item in units)
            {
                if (exceptUnit == item) continue;
                var tempLiveData = item.LiveData();
                if (selectedUnit == null
                    || ((tempLiveData.SPD > selectedLiveData.SPD && getHighestSpeed)
                        || (tempLiveData.SPD < selectedLiveData.SPD && !getHighestSpeed)))
                {
                    selectedUnit = item;
                    selectedLiveData = tempLiveData;
                }
            }

            return selectedUnit;
        }

        public void PlaceCardBombTrigger(BattleCard card, BattleCell triggerCell, UnitSkillType unitSkillType)
        {
            if (_plantedBomb == null || _plantedBomb.Count == 0) return;
            if (!_plantedBomb.ContainsKey(unitSkillType)) return;
            var data = _plantedBomb[unitSkillType];
            if (!data.ContainsKey(triggerCell)) return;
            data[triggerCell] = true;
            _plantedBomb[unitSkillType] = data;
        }


        public IEnumerator ProcessDyingAnimation(bool forceProcessAnimate=true)
        {
            if (forceProcessAnimate)
            {
                switch (UnitConfig.unitInfo.id)
                {
                    case "U-76":
                        ProcessAttackAnimation(true, 3);
                        var keyValuePair = ("U-76", 3);
                        yield return HandleCaseUnitSkillException(keyValuePair, 3);
                        yield return game01.Helper.Delay(1f);
                        break;

                    // Bạn có thể thêm các case khác nếu cần
                    default:
                        // Xử lý trường hợp mặc định nếu cần
                        break;
                }
            }

           
            yield return game01.Helper.Delay(0.15f);
            SoundManager.Instance.PlaySfx(SfxClips.UnitDead);
            StartCoroutine(Common.initEffectSpine(GameResources.Instance.lightEffectDataAsset, transform,
                scale: new Vector3(0.13f, 0.13f, 0.13f)));
            yield return ToggleFadingAnimation(true, duration: 0.3f);

            var turtleEffect = GameResources.Instance.GetFxPrefab(GameResourceFx.turtleEffect);
            turtleEffect?.SetActive(false);
   
        }



        // private IEnumerator FixSpineColorAfterDead()
        // {
        //     yield return game01.Helper.Delay(0.6f);
        //     ResetSpineColor();
        // }

        public void ResetSpineColor()
        {
            if (_baseSA == null) return;
            _baseSA.setMaterialFloat("_FillAlpha", 0);
            _baseSA.setMaterialColor("_FillColor", Color.white, false);
        }

        public void Toggle(bool isShown, float duration = 0.3f)
        {
            if (isShown)
            {
                SetSpineColor(Color.white, 0);
                StartCoroutine(
                    Common.initEffectSpine(GameResources.Instance.lightEffectDataAsset, transform, new Vector3(0.13f, 0.13f, 0.13f)));
                // StartCoroutine(ToggleFadingAnimation(true, duration: duration));
                StartCoroutine(Common.AnimateOpacityObject(this.gameObject, 0, 1, duration));
                return;
            }

            StartCoroutine(Common.AnimateOpacityObject(this.gameObject, 1, 0, duration));
        }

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

        //call after cell changed
        public void ValidateCellBlock()
        {
            var data = LiveData();


            if (_lastTerrainBLK >= 0 && data.TerrainBLK != _lastTerrainBLK)
            {
                var value = data.TerrainBLK - _lastTerrainBLK;

                print("TERRAIN BLOCK CHANGE FROM " + LiveBLK);

                LiveBLK += value;
                if (LiveBLK < 0) LiveBLK = 0;

                // RefreshHpCircleBar();
                print("TERRAIN BLOCK CHANGE TO " + LiveBLK);
            }

            _lastTerrainBLK = data.TerrainBLK;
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

        public void ProcessAttackAnimation(bool backToIdle = true, int attackIndex = 0)
        {
            if (_baseSA == null) return;
            string animationName = null;
            switch ((AttackActionType)attackIndex)
            {
                case (AttackActionType.Skill1):
                    animationName = "attack1";
                    break;
                case (AttackActionType.Skill2):
                    animationName = "attack2";
                    break;
                case (AttackActionType.Skill3):
                    animationName = "attack3";
                    break;
                case (AttackActionType.Buff):
                    animationName = "buff";
                    break;
                default:
                    animationName = "attack";
                    break;
            }

            _baseSA.SetAnimation(animationName, false);
            if (backToIdle) _baseSA.addAnimation("idle", true);
        }

        public void LogProcessUnitAninmation(bool backToIdle = true, int attackIndex = 0, bool shouldRelay=true)
        {
            ProcessAttackAnimation(backToIdle,attackIndex);
            if(shouldRelay) game01?.LogUnitAnimation(this.UniqueId,attackIndex);
        }

        public IEnumerator IE_ProcessAttackAnimation(bool backToIdle = true, int attackIndex = 0, float preDelay = 0f)
        {
            yield return new WaitForSeconds(preDelay);
            ProcessAttackAnimation(backToIdle,attackIndex);
        }

        public BattleUnitData ExportData()
        {
            return new BattleUnitData()
            {
                clientId = ClientId,
                privateId = PrivateId,
                uniqueId = UniqueId,
                id = UnitConfig?.unitInfo?.id,
                hp = HP,
                atk = ATK,
                spd = SPD,
                eql = EQL,
                liveBlk = LiveBLK,
                liveHp = LiveHP,
                location = CurrentCell?.location ?? RSPoint.Empty,
                applyingStatus = ApplyingStatusFxs,
                isEnemy = isEnemy,
                deathType = _deathType
            };
        }




        public void ImportData(BattleUnitData data)
        {
            Logger.Info("Importing unit data", JsonConvert.SerializeObject(data));
            PrivateId = data.privateId;
            ClientId = data.clientId;
            HP = data.hp;
            ATK = data.atk;
            SPD = data.spd;
            EQL = data.eql;
            LiveHP = data.liveHp;
            LiveBLK = data.liveBlk;
            _deathType = data.deathType;

            ApplyingStatusFxs.Clear();
            ApplyingStatusFxs.AddRange(data.applyingStatus);

            UnitCircle?.ReloadAllStatus();

        }

        /// <summary>
        /// Áp dụng các rune kích hoạt Active Skill tương ứng (Skill 1,2,3)
        /// </summary>
        public void ApplySkillRune(BattleCard card = null)
        {
            var failed = false;
            UnitAttackAction = card?.cardConfig?.cardInfo?.unitShard.id switch
            {
                "UC-07" => UnitAttackAction.RuneAction2,
                "UC-09" => UnitAttackAction.RuneAction3,
                "UC-05" => UnitAttackAction.RuneAction1,
                _ => UnitAttackAction.DefaultAction
            };

            var unitSkill = GetSelectedUnitSkill();
            Logger.Info(UnitAttackAction.ToString(), JsonConvert.SerializeObject(unitSkill));

            if (!(unitSkill?.active ?? false))
            {
                failed = true;
            }

            ProcessSkillFx(card?.cardConfig?.cardInfo?.unitShard?.id, failed, true);
        }

        public void ProcessSkillFx(
            string cardId = null,
            bool failed = true,
            bool shouldRelay = false)
        {
            if (shouldRelay) game01.LogUnitApplySkillRuneFx(this.UniqueId, cardId, failed);
            if (string.IsNullOrEmpty(cardId))
            {
                UnitAttackAction = UnitAttackAction.DefaultAction;
               CleanUpSkillFx(shouldRelay);
                return;
            }

            UnitAttackAction = cardId switch
            {
                "UC-07" => UnitAttackAction.RuneAction2,
                "UC-09" => UnitAttackAction.RuneAction3,
                "UC-05" => UnitAttackAction.RuneAction1,
                _ => UnitAttackAction.DefaultAction
            };

            if (UnitAttackAction != UnitAttackAction.DefaultAction && failed)
            {
                StartCoroutine(ShowText("FAIL RUNE", Color.red));
                // Reset unit attack action
                ApplyingUnitShard = null;
                UnitAttackAction = UnitAttackAction.DefaultAction;
                return;
            }

            GameObject skillFxGO = null;
            switch (UnitAttackAction)
            {
                case UnitAttackAction.RuneAction1:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect1Prefab);
                    break;
                case UnitAttackAction.RuneAction2:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect2Prefab);
                    break;
                case UnitAttackAction.RuneAction3:
                    skillFxGO = GameResources.Instance.GetFxPrefab(GameResourceFx.skillEffect3Prefab);
                    break;
                default:
                    return;
            }

            if (_skillEffectObject is not null)
            {
                Destroy(_skillEffectObject);
                _skillEffectObject = null;
            }

            if (skillFxGO == null) return;
            _skillEffectObject = Common.duplicateObject(skillFxGO, parent: transform);
        
            // Flip the fx if needed
            _skillEffectObject.transform.localScale = new Vector3(
                isEnemy ? 1 : -1,
                1, 1
            );
            Common.SetSortingLayer(_skillEffectObject, layerName);
        }


        public void TryWakeUpFromSleep()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Sleep)) return;
            RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Sleep });
        }

        private void ToggleStatusFxSpine(
            StatusEffectAssetType type,
            bool isShown = true,
            string animationName = null,
            bool shouldLoop = true)
        {
            switch (isShown)
            {
                case false when _hangingFxSA.ContainsKey(type):
                    foreach (var animator in _hangingFxSA[type])
                    {
                        animator.Destroy();
                    }

                    _hangingFxSA.Remove(type);
                    break;
                case true when !(_hangingFxSA.GetValueOrDefault(type)?.Any() ?? false):
                {
                    var skeletonDA = GameResources.Instance.statusEffectDataAssets[(int)type];
                    var animator = new SpineAnimator(skeletonDA, this.transform);
                    animator.setupDefault(shouldLoop, animationName);
                    StartCoroutine(Common.AnimateOpacityObject(animator.skeletonAnimation.gameObject, 0, 1, 0.3f));
                    animator.SetLayerSortingOrder(layerName.Replace("Unit", "Rune"), 2);

                    if (!_hangingFxSA.ContainsKey(type))
                    {
                        _hangingFxSA.Add(type, new List<SpineAnimator>() { animator });
                    }
                    else
                    {
                        _hangingFxSA[type].Add(animator);
                    }

                    break;
                }
            }
        }

        private bool TryRiposte()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Riposte)) return false;
            ApplyingStatusFxs[UnitStatusFXs.Riposte].value -= 1;
            OnStatusFxChanged?.Invoke(UnitStatusFXs.Riposte);

            if (ApplyingStatusFxs[UnitStatusFXs.Riposte].value < 1)
            {
                RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Riposte });
            }
            return true;
        }

        private bool TryImmune(UnitStatusFXs statusFx, bool shouldTrigger = true)
        {
            // Với mỗi đơn vị của Effect này, vô hiệu hóa một hiệu ứng Debuff độc nhất mà đáng lẽ Unit phải nhận được, sau đó trừ đi một đơn vị của Effect này.
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Immune)) return false;
            if (ApplyingStatusFxs[UnitStatusFXs.Immune].value < 1) return false;

            var unitStatus = Common.unitInfoData.status.First(x => x.type == statusFx);
            if (unitStatus.buff) return false;

            if (shouldTrigger)
            {
                ApplyingStatusFxs[UnitStatusFXs.Immune].value -= 1;
                OnStatusFxChanged?.Invoke(UnitStatusFXs.Immune);
                if (ApplyingStatusFxs[UnitStatusFXs.Immune].value < 1)
                {
                    RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Immune });
                }
            }

            return true;
        }

        //KHOA TURN OFF
        /*private bool CanBeInvincible(UnitStatusFXs statusFx)
    {
        //check if invincible -> not take nothing exception "buff"
        if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible)) return false;

        var unitStatus = Common.unitInfoData.status.First(x => x.type == statusFx);
        if (unitStatus.buff) return false;
        return true;
    }*/

        private ReturnSet TryCover(bool isRealCover)
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)) return new ReturnSet(false);

            var data = ApplyingStatusFxs[UnitStatusFXs.Cover];
            var coverDamage = data.coverDamage;
            if (isRealCover) data.coverDamage = 0;
            
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][COVER] Triggered -> {coverDamage}");
            return new ReturnSet(true, coverDamage);
        }

        private void ResetCover()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)) return;
            var data = ApplyingStatusFxs[UnitStatusFXs.Cover];
            data.coverDamage = 0;
        }

        /// <summary>
        /// Get a unit that will cover the attack from the attacking unit
        /// </summary>
        /// <param name="attackingUnit"></param>
        /// <returns></returns>
        private BattleUnit GetCoverableUnit(BattleUnit attackingUnit)
        {
            var allyUnits = GetUnits(false, true, this);
            return allyUnits.FirstOrDefault(u => u.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover));
            // foreach (var item in allyUnits.Where(item => item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)))
            // {
            //     // 👇 ???
            //     if (attackingUnit.UniqueId != item.UniqueId) return new ReturnSet(true, item);
            // }
            // return new ReturnSet(false);
        }

        public void RefreshHpCircleBar()
        {
            Logger.Info("Refreshing hp circle bar");
           
            try
            {
                UnitCircle.SetHp(LiveData());
            }
            catch (Exception e)
            { 
                Debug.LogWarning("Excepttion UnitCircle "+e.Message);
            }
        }


        public IEnumerator ClearDebuffs(bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogUnitClearDebuff(this.UniqueId);
            // StartCoroutine(Common.initEffectObject(clearAllBuffPrefab, transform, LayerName: LayerName, sortingOrder: "100", delayDestroy: 2));
            // StartCoroutine(showSpineEffect(StatusEffectAssetType.ClearAllBuff, delayDestroy: 5f));
            StartCoroutine(ShowGameObjectFx(GameResourceFx.ClearDebuffFx));
            SoundManager.Instance.PlaySfx(SfxClips.Purify);


            StartCoroutine(game01.Helper.DelayCoroutine(0.2f,
                () =>
                {
                    UnityThread.executeCoroutine(ShowText("Purified", Common.hexColor("009CFF"), isShaking: false));
                }));
            lock (ApplyingStatusFxs)
            {
                var removeDebuff = GetDebuffStatusFxs();
                RemoveStatusFxs(removeDebuff);
            }

            yield return game01.Helper.Delay(0.25f);
        }

        public IEnumerator ClearBuffs(bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogUnitClearBuff(this.UniqueId);
            lock (ApplyingStatusFxs)
            {
                var removeBuff = GetBuffStatusFxs();
                RemoveStatusFxs(removeBuff);
                
            }

            yield return game01.Helper.Delay(0.25f);
        }

        private List<UnitStatusFXs> GetDebuffStatusFxs()
        {
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);

                var result = new List<UnitStatusFXs>();

                foreach (var item in applyingStatusKeys)
                {
                    if (!ApplyingStatusFxs.ContainsKey(item)) continue;
                    var unitStatus = Common.unitInfoData.status.First(x => x.type == item);
                    if (unitStatus.buff) continue;
                    result.Add(item);
                }

                return result;
            }
        }

        private List<UnitStatusFXs> GetBuffStatusFxs()
        {
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);
                var result = new List<UnitStatusFXs>();

                foreach (var item in applyingStatusKeys)
                {
                    if (!ApplyingStatusFxs.ContainsKey(item)) continue;
                    var unitStatus = Common.unitInfoData.status.First(x => x.type == item);
                    if (!unitStatus.buff) continue;
                    result.Add(item);
                }
                return result;
            }
        }

        private bool checkIsEnemyAttacker(BattleUnit target)
        {
            if (game01.Mode is GameMode.Client or GameMode.Host or GameMode.Watcher or GameMode.Tower)
            {
                return false;
            }

            return isEnemy && !target.isEnemy;
        }

        private bool checkIsUnitAttacker(BattleUnit target)
        {
            if (game01.Mode is GameMode.Client or GameMode.Host or GameMode.Watcher or GameMode.Tower)
            {
                return false;
            }

            return !isEnemy && target.isEnemy;
        }

        private bool CanCrit(BattleUnit target)
        {
            if (!target.isEnemy && game01.HasExternalBuff(RougelikeRelics.DemonsGrimoire)) return false;

            var attackLiveData = this.LiveData();
            var targetLiveData = target.LiveData();
            var flatCritUp = (float)attackLiveData.CRI;
            var aiMod = checkIsEnemyAttacker(target) ? 0.66f : 1.0f;

            var rate = ((((float)attackLiveData.SPD / (float)targetLiveData.SPD) * 7.5f) + flatCritUp) * aiMod;

            print(
                $"Critical: {UniqueId} {attackLiveData.CRI} | {attackLiveData.SPD} > {targetLiveData.SPD} ==> {rate}");

            rate = Math.Clamp(Common.round(rate), 0, 100);
            var rolledValue = Common.random.Next(101);
            var canCrit = rolledValue <= rate;

            print($" ==> Critical: {rolledValue} vs {rate} -> {canCrit}");
            return canCrit;
        }

        private bool CanEvade(BattleUnit target)
        {
            //Unit khi mang trạng thái này sẽ không thể né tránh bất cứ đòn tấn công nào
            if (target.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Marked)) return false;

            var attackLiveData = this.LiveData();
            var targetLiveData = target.LiveData();
            var flatEvadeUp = (float)targetLiveData.EVADE;
            var aiMod = checkIsUnitAttacker(target) ? 0.66f : 1.0f;

            var rate = ((((float)targetLiveData.SPD / (float)attackLiveData.SPD) * 7.5f) + flatEvadeUp) * aiMod;
            var valueAfterAdj = Common.round(rate) + CalculateAdjRateEvade(target);
            rate = Math.Clamp(valueAfterAdj, 0, 100);

            //check rateRandom in range rate (in pool) -> canEvade = true -> atk target MISS
            var canEvade = Common.random.Next(101) <= rate;

            print($"Evade: {attackLiveData.SPD} > {targetLiveData.SPD} ==> {rate} => {canEvade}");
            return canEvade;
        }

        /// <summary>
        /// func use for case adjuste pool rate miss in function "CanEvade" (look like F-47)
        /// </summary>
        /// <returns></returns>
        private int CalculateAdjRateEvade(BattleUnit target)
        {
            int result = 0;
            if (target.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Evasion))
            {
                return result = target.ApplyingStatusFxs[UnitStatusFXs.Evasion].value;
            }

            return result;
        }


        public bool CanBlockAllSpiritEffect()
        {
            return CheckUnitSkill(UnitSkillType.MagicBarrier).result;
        }

        private IEnumerator TryRevive(Action onRevived = null)
        {
            Logger.ValidInfo("Start TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [IsFullyDead:{IsFullyDead}]");
            if (IsFullyDead) yield break;
            var liveData = this.LiveData();
            var isRevived = false;

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.LoyalSerf),
                (data) => { isRevived = true; }, !_revivedReasons.Contains(UnitSkillType.LoyalSerf.ToString()));

            if (!isRevived && !_revivedReasons.Contains(RougelikeRelics.FrozenFossil) &&
                game01.HasExternalBuff(RougelikeRelics.FrozenFossil))
            {
                var healAmount =
                    Common.round(liveData.MaxHP * game01.GetBuffFloatValue(RougelikeRelics.FrozenFossil, this));
                _revivedReasons.Add(RougelikeRelics.FrozenFossil);
                if(healAmount<=0) yield break; 
                game01?.ActionLogger.Info(
                    $"> [{UnitConfig.unitInfo.id}][REVIVED] (relic, recovered hp = {healAmount})");
                yield return Recover(healAmount, isReviveAction: true);
                isRevived = true;
                
                Logger.ValidInfo("Doing TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [healAmount:{healAmount}]/ [healAmount:{healAmount}]");
            }
            Logger.ValidInfo("End TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [isRevived:{isRevived}]");
            if (!isRevived) yield break;

            RemoveStatusFxs(ApplyingStatusFxs.Keys.ToList());
            onRevived?.Invoke();
        }
        public string GetLayerNameCell(BattleCell currentCell)
        {
            // Kiểm tra xem cột hiện tại là chẵn hay lẻ
            bool isOddColumn = currentCell.location.X % 2 == 0;

            // Xác định tên lớp dựa trên điều kiện
            return isOddColumn switch
            {
                true when currentCell.location.Y == 1 => "UnitT2",
                true when currentCell.location.Y == -1 => "UnitB2",
                false when currentCell.location.Y == 0 => "UnitT1",
                _ => !isOddColumn && currentCell.location.Y == -1 ? "UnitB1" : "Unit"
            };
        }

        // private IEnumerator TriggerTrailBlazer(Action onApplied = null)
        // {
        //     if (game01 is null) yield break;
        //     foreach (var unit in game01.units.Where(x => x.isEnemy == isEnemy && !x.IsDead))
        //     {
        //         if(game01 is null) continue;
        //         if (!CheckUnitSkill(UnitSkillType.Trailblazer).result) continue;

        //         var totalAlly = game01.units.Count(x => x.isEnemy == isEnemy && !x.IsDead);
        //         if( totalAlly > 3 || totalAlly < 1 || totalAlly == _trailblazerUnitCount) continue;
        //         _trailblazerUnitCount = totalAlly;

        //         if (totalAlly == 3)
        //         {
        //             _trailblazerPercentage = 0;
        //             continue;
        //         }

        //         var unitSkill = Common.unitInfoData.unitSkills.FirstOrDefault(x => x.type == UnitSkillType.Trailblazer);
        //         _trailblazerPercentage = totalAlly == 2 ? unitSkill.pA1 : unitSkill.pB1;
        //         game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][TRIGGERED] Trail Blazer skill ({_trailblazerUnitCount} -> {_trailblazerPercentage}%)");
        //     }
        //     onApplied?.Invoke();
        // }


        public void ShowSlowFx()
        {
            StartCoroutine(ShowGameObjectFx(GameResourceFx.slowEffectPrefab));
        }

        public IEnumerator ShowBlockFx()
        {
            StartCoroutine(Common.delayCoroutine(0.2f, () =>
            {
                SoundManager.Instance.PlaySfx(SfxClips.Healing);

            }));
            StartCoroutine(ShowGameObjectFx(GameResourceFx.BuffShieldFx, 1.2f));
            // yield return game01.Helper.Delay(0.5f);
            yield return null;
        }

        // public IEnumerator ShowStackingStatusFx(StackableStatusActionType action, StackableStatusType status, bool shouldRelay = true) {
        //     if (shouldRelay) game01.LogStackingStatus(
        //         this, 
        //         action, 
        //         status,
        //         StackableStatuses[status]); 
        //     
        //     switch (action) {
        //         case StackableStatusActionType.Push: {
        //             switch (status)  {
        //                 case StackableStatusType.HealingOrb: {
        //                     yield return ShowText("+1 Healing orb", Color.green, shouldRelay: shouldRelay);
        //                     ToggleStatusFx(
        //                         StatusEffectAssetType.StackableHealingOrb,
        //                         animationName: $"{StackableStatuses[StackableStatusType.HealingOrb].currentCount} idle",
        //                         shouldLoop: true, isOn: true);
        //                     yield return game01.Helper.Delay(0.2f);
        //                     break;
        //                 }
        //                 case StackableStatusType.Fury: {
        //                     yield return ShowText("+1 Fury", Color.red, shouldRelay: shouldRelay);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //         case StackableStatusActionType.Set:
        //         {
        //             switch (status)  {
        //                 case StackableStatusType.Fury: {
        //                     yield return ShowText($"+{StackableStatuses[StackableStatusType.Fury].currentCount} Fury", Color.red, shouldRelay: shouldRelay);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //         case StackableStatusActionType.Pop:
        //         {
        //             switch (status)
        //             {
        //                 case StackableStatusType.HealingOrb:
        //                 {
        //                     // var text = $"-{StackableStatuses[StackableStatusType.HealingOrb].currentCount} Healing orbs";
        //                     // game01.logUnitActionText(this.UniqueId, text, Color.green);
        //                     // yield return ShowText(text, Color.green);
        //
        //                     ToggleStatusFx(
        //                         StatusEffectAssetType.StackableHealingOrb,
        //                         animationName: $"light ball heal", shouldLoop: false, isOn: true);
        //                     for (var i = 0; i < StackableStatuses[StackableStatusType.HealingOrb].currentCount; i++)
        //                     {
        //                         ToggleStatusFx(
        //                             StatusEffectAssetType.StackableHealingOrb,
        //                             index: i,
        //                             animationName: $"{(i + 1)} ball heal", shouldLoop: false);
        //                     }
        //                     
        //                     yield return game01.Helper.Delay(1f);
        //                     ToggleStatusFx(StatusEffectAssetType.StackableHealingOrb, isOn: false);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //     }
        // }


        private async void InitDebugInfo()
        {
            var showDebug = ServerController.IsDevServer;
            
            if(showDebug && ServerController.Instance!=null)
            {
                var serverConfig = await GameStorage.GetServerConfig();
                print("InitDebugInfo " + Common.objectToJson(serverConfig));
               // showDebug = serverConfig.debugMode && serverConfig.showUnitInfo;
            }
            
            _debugHp.gameObject.SetActive(showDebug);
            _debugBlock.gameObject.SetActive(showDebug);
            print("InitDebugInfo >> " + showDebug);
        }
    }
}

