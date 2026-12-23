using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DG.Tweening;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;
using Color = UnityEngine.Color;
using NaughtyAttributes;
using UnityEngine.EventSystems;


namespace Game
{
    public class BattleCell : MonoBehaviour
    {

        [Header("Animation")] public bool IsRunningAnimation;
        public SkeletonAnimation baseSkeletonAnimation;
        public SpriteRenderer cellLight;
        public SelectedSlotHighLight slotHighLight;
        
        private CellInfo _backupCell;
        
        
        private SpineAnimator _cellSA, _baseSA, _lightSA;
        [ReadOnly] public RSPoint location = new RSPoint(0, 0);
        [HideInInspector] public Game01 game01;

        public ElementType Element
        {
            get
            {
                // If the current cell is linked in any cell3
                if (Cell3 != null)
                {
                    return Cell3.Element;
                }

                return _info?.element ?? ElementType.None;
            }
        }

        private BattleUnit _unit;

        public BattleUnit Unit
        {
            get => _unit;
            set
            {
                _unit = value;
                //Case : Tránh cell ở unit đang đứng nếu bị null -> sẽ dùng lại infor backup trươc đó
                //Và turn<=0 chỉ hoạt động case ở giai đoạn command phase (xếp tươn lên địa hình)
                if(value == null && _backupCell != null && game01.CurrentTurn<=0){
                
                    _info = _backupCell;                
                }
                GetComponent<CapsuleCollider2D>().enabled = Unit != null;
            }
        }

        private CellRune _rune;
        private CellRune _runeSecond;
        public CellRune RuneSecond
        {
            get => _runeSecond;
            set
            {
                _runeSecond = value;
            //    GetComponent<CapsuleCollider2D>().enabled = Unit != null;
            }
        }
        public CellRune Rune
        {
            get => _rune;
            set
            {
                _rune = value;
                GetComponent<CapsuleCollider2D>().enabled = Unit != null;
            }
        }

        private BattleSpirit _spirit;

        public BattleSpirit Spirit
        {
            get => _spirit;
            set
            {
                _spirit = value;
                GetComponent<CapsuleCollider2D>().enabled = Unit != null;
            }
        }

        private CellInfo _info;

        public CellInfo Info
        {
            get => _info;
            set
            {
                
                _info = value;
                if (_info == null) return;
                if(value.id != "H-01"){
                _backupCell = value;
                }
                var cellInfoData = GetSpineInitData(_info);
                var baseSkin = cellInfoData["baseSkin"];
                var cellSkin = cellInfoData["cellSkin"];
                var skeletonIndex = int.Parse(cellInfoData["skeletonIndex"]);
                Logger.Info("Info | skeletonIndex", skeletonIndex.ToString());
                Logger.Info("Info | newCellInfoId", _info.id.ToString());


                LayerName = cellInfoData["LayerName"];

                _baseSA ??= new SpineAnimator(baseSkeletonAnimation);


                if (!_isCached) _baseSA.setSkin(baseSkin);
                _baseSA.SetLayerSortingOrder(LayerName, 0);
                _baseSA.StopAnimation();
                _baseSA.Reload();



                if (skeletonIndex >= 0)
                {
                    var elementType = (ElementType)(skeletonIndex + 1);
                    _cellSA = new SpineAnimator(GameResources.Instance.GetCellSkeleton(elementType), this.transform);
                    _cellSA.setSkin(cellSkin);

                    if (_isCached)
                    {
                        _cellSA.StopAnimation();
                    }
                    else
                    {
                        _cellSA.SetAnimation(1, false);
                        _cellSA.addAnimation(0);
                    }

                    _cellSA.SetLayerSortingOrder(_isCached ? "Hidden" : LayerName, 1);
                    _cellSA.Reload();
                }
                else if (_cellSA != null)
                {
                    Logger.Info("Destroying cell SA");
                    _cellSA.Destroy();
                    _cellSA = null;
                }


                var myCollider = GetComponent<CapsuleCollider2D>();
                myCollider.isTrigger = true;
                myCollider.isTrigger = false;
                myCollider.isTrigger = true;

                State = BattleCellState.Normal;
            }
        }

        [FormerlySerializedAs("LayerName")] [HideInInspector]
        public string LayerName;

        private BattleCellState _state;

        public BattleCellState State
        {
            get => _state;
            set
            {
                _state = value;
                switch (value)
                {
                    case BattleCellState.Active:
                        SetSpineTintColor(Common.hexColor("CCFFDD"), Common.hexColor("18CB58"));
                        break;
                    case BattleCellState.Red:
                        SetSpineFillColor(Color.red, 0.5f);
                        break;
                    case BattleCellState.Target:
                        SetSpineTintColor(Common.hexColor("FDFDFD"), Common.hexColor("F12848"));
                        break;
                    case BattleCellState.Disable:
                        SetSpineTintColor(Common.hexColor("6C6C6C"), Common.hexColor("242424"));
                        break;
                    case BattleCellState.Normal:
                        ResetSpineColor();
                        break;
                }
            }
        }

        public int PreventApplyingCardTurn { get; private set; }

        public delegate void MouseClickDelegate(BattleCell obj);

        public MouseClickDelegate OnMouseClick;
        private bool _isCached;
        public bool IsLocked { get; private set; }

        [HideInInspector] public BattleCell3 Cell3;


        private readonly Dictionary<BattleUnit, UnitSkillType>
            _plainBombs = new Dictionary<BattleUnit, UnitSkillType>();

        private SpineAnimator _lockerSA;
        

        private BattleArrow _indicator; // Arrow indicator
        public bool HasValidUnit => Unit != null && !Unit.IsDead;
        public bool HasValidUnitNotSubUnit => HasValidUnit && !Unit.IsSubUnit;
        public bool CanApplyTerrainShard => IsAvailable && VirginIdol == null;

        public bool IsAvailable => IsAvailableCell();



        public bool IsAvailableCell(bool isIgnoreRune = false)
        {
            if (!Application.isEditor)
            {
                Logger.Info("IsAvailable (should TRUE)", $"HasValidUnit = {HasValidUnit}");
                Logger.Info("IsAvailable (should < 1)", $"DoubleEffectTurn = {DoubleEffectTurn}");
                Logger.Info("IsAvailable (should TRUE)", $"notHasBattleCell3 = {Cell3 == null}");
                Logger.Info("IsAvailable (should TRUE)", $"notHascellRune = {Rune == null}");
                Logger.Info("IsAvailable (should FALSE)", $"HasSpawnedObject = {HasSpawnedObject}");
                Logger.Info("IsAvailable (should FALSE)", $"IsLocked = {IsLocked}");
                Logger.Info("IsAvailable (should = 0)", $"PreventApplyingCardTurn = {PreventApplyingCardTurn}");
                Logger.Info("IsAvailable (should TRUE)", $"notHasBattleSpirit = {Spirit == null}");
            }

            return !HasValidUnit &&
                   DoubleEffectTurn < 1 &&
                   Cell3 is null &&
                   (isIgnoreRune || (!isIgnoreRune && Rune is null)) &&
                   !HasSpawnedObject &&
                   !IsLocked &&
                   PreventApplyingCardTurn < 1 &&
                   Spirit is null;
        }

        public int DoubleEffectTurn { get; private set; }


        
        private Dictionary<string, GameObject> _showingFxs = new();


       

        // >>>>>>>>>
        [HideInInspector] public CellWolfTotem WolfTotem;
        [HideInInspector] public CellThunderRod ThunderRod;
        [HideInInspector] public CellWatchTower WatchTower;
        [HideInInspector] public CellVirginIdol VirginIdol;
        [HideInInspector] public CellVoodooDoll VoodooDoll;
        [HideInInspector] public CellFireDjinn FireDjinn;
        [HideInInspector] public CellHellFetish HellFetish;
        [HideInInspector] public CellWaterMine WaterMine;
        [HideInInspector] public CellAntenna Antenna;
        [HideInInspector] public CellBearTrap BearTrap;
        [HideInInspector] public CellBlackIron BlackIron;
        [HideInInspector] public CellTrident Trident;
        [HideInInspector] public CellDevaStatue DevaStatue;
        [HideInInspector] public CellTerrainBot TerrainBot;
        [HideInInspector] public CellDarkEffigy DarkEffigy;
        public bool HasSpawnedObject =>
            WolfTotem != null ||
            ThunderRod != null ||
            WatchTower != null ||
            VirginIdol != null ||
            VoodooDoll != null ||
            FireDjinn != null ||
            HellFetish != null ||

            WaterMine != null ||
            DevaStatue != null ||
            Trident != null ||
            BlackIron != null ||
            BearTrap != null ||
            Antenna != null ||
            TerrainBot != null ||
            DarkEffigy != null ||
            PreventApplyingCardTurn > 0;

        public bool HasEnemyProps =>
            (WatchTower?.IsEnemyProps ?? false) ||
            (VirginIdol?.IsEnemyProps ?? false) ||
            (VoodooDoll?.IsEnemyProps ?? false) ||
            (FireDjinn?.IsEnemyProps ?? false) ||
            (HellFetish?.IsEnemyProps ?? false) ||
            (WolfTotem?.IsEnemyProps ?? false) ||
            (ThunderRod?.IsEnemyProps ?? false) ||

            (WaterMine?.IsEnemyProps ?? false) ||
            (DevaStatue?.IsEnemyProps ?? false) ||
            (Trident?.IsEnemyProps ?? false) ||
            (BlackIron?.IsEnemyProps ?? false) ||
            (BearTrap?.IsEnemyProps ?? false) ||
            (Antenna?.IsEnemyProps ?? false) ||
            (TerrainBot?.IsEnemyProps ?? false) ||
            (DarkEffigy?.IsEnemyProps ?? false) ||
            (Spirit?.IsEnemy ?? false);


        [HideInInspector] public bool IsHovering = false;


        //========================================

        private void Awake()
        {
            _showingFxs = new Dictionary<string, GameObject>();
        }


        private void OnMouseOver()
        {
            if (game01 == null) return;
            if (game01.GameState != GameState.CommandPhase) return;
            if (Unit == null || Unit.IsDead) return;

            // MouseMgr.SetCursor(1);
            // game01.ShowUnitDetail(Unit);
        }

        // private void OnMouseExit()
        // {
        //     if (game01 == null) return;
        //     if (game01.GameState != GameState.CommandPhase) return;
        //     if (Unit == null || Unit.IsDead) return;
        //
        //     // MouseMgr.SetCursor(0);
        //     // game01.HideUnitDetail();
        //     if (Common.IsTablet) return;
        //     game01.GameHud.HideUnitDetail();
        // }

        private void OnMouseDown()
        {
            // if (OnMouseClick != null) OnMouseClick(this);
            if (game01 == null) return;
            if (game01.GameState != GameState.CommandPhase) return;
            if (game01.GameState == GameState.UnInteractable) return;
            if (Unit == null || Unit.IsDead) return;

            // MouseMgr.SetCursor(1);
            // game01.ShowUnitDetail(Unit);
            game01.GameHud.ShowUnitDetail(Unit);
        }


        public void CacheCell(CellInfo info)
        {
            _isCached = true;
            if (_lightSA == null)
            {
                _lightSA = new SpineAnimator(GameResources.Instance.lightSkeletonDataAsset, this.transform);
                _lightSA.SetLayerSortingOrder("Hidden", 10);
                _lightSA.setSkin(0);
                _lightSA.Reload();
            }
            Info = info;
        }

        public void ClearCellCachedData()
        {
            if (_isCached)
            {
                _lightSA.Destroy();
                _lightSA = null;

                if (_cellSA != null)
                {
                    _cellSA.Destroy();
                    _cellSA = null;
                }

            }

            _isCached = false;
        }

        /// <summary>
        /// Biến đổi địa hình thành địa hình với nguyên tố tương ứng,
        /// cũng như cấp độ tương ứng
        /// <para/> *log? true
        /// <param name="level">Level cần biến đổi (0 -> Biến đổi random level)</param>
        /// </summary>
        public void Transform(ElementType element, int level = 1, bool shouldRelay = true, bool skipDuplicate = false)
        {
            const int MIN_LEVEL = 1;
            const int MAX_LEVEL = 2;
            if (level > MAX_LEVEL) return;
            var cellIdByElements = new Dictionary<ElementType, List<string>>()
            {
                { ElementType.None, new List<string> { "H-01" } },
                { ElementType.Earth, new List<string> { "H-02", "H-03" } },
                { ElementType.Water, new List<string> { "H-06", "H-07" } },
                { ElementType.Fire, new List<string> { "H-10", "H-11" } },
                { ElementType.Wind, new List<string> { "H-12", "H-13" } }
            };

            if (level < 1) level = Common.random.Next(MIN_LEVEL, MAX_LEVEL);
            var cellId = Common.GetValueOrDefault(cellIdByElements, element)[level - 1];
            var cellInfo = Common.cellInfoData.cells.FirstOrDefault(item => item.id == cellId);
            if (cellInfo == null) return;

            if (shouldRelay) {
                game01.LogCellTransform(location, cellInfo.id);
            }
            Transform(cellInfo, skipDuplicate: skipDuplicate);
        }

        /// <summary>
        /// Nâng ô địa hình hiện tại lên 1 cấp (nếu có thể)
        ///</summary>
        public void LevelUp(bool shouldRelay = true)
        {
            var transformData = new Dictionary<string, string>()
            {
                { "H-02", "H-03" },
                { "H-06", "H-07" },
                { "H-10", "H-11" },
                { "H-12", "H-13" },
                { "H-03", "" },
                { "H-07", "" },
                { "H-11", "" },
                { "H-13", "" },
                { "H-01", "" }
            };

            var cellId = transformData[Info.id];
            if (cellId == "")
            {
                Logger.InvalidInfo("LevelUpCell", "Cell cannot be updatable" + Info.id + "|" + Info.name);
            }

            Transform(this.Element, this.Info.level + 1, shouldRelay: shouldRelay);
        }

        /// <summary>
        /// Biến đổi địa hình dựa trên config tương ứng
        /// </summary>
        public void Transform(CellInfo info, bool animate = true, bool skipDuplicate = false)
        {
            if (info == null) return;
            
            if (Info.id == info.id && skipDuplicate) return;

            if (this.Info?.id != info.id)
                game01?.ActionLogger.Info($"[{location.ToString()}][Transform] {this.Info?.id ?? "???"} -> {info.id}");
            StartCoroutine(IE_Transform(info, animate));
        }

        private IEnumerator IE_Transform(CellInfo info, bool animate = true)
        {
            SoundManager.Instance.PlaySfx(SfxClips.TerrainTransform);
            Logger.Info($"Transforming to {info.id}");
            var cellInfoData = GetSpineInitData(info);
            var sortinglayerName = cellInfoData["LayerName"];
            var baseSkin = cellInfoData["baseSkin"];

            if (animate)
            {
                if (_lightSA == null)
                {
                    _lightSA = new SpineAnimator(GameResources.Instance.lightSkeletonDataAsset, this.transform);
                    _lightSA.SetLayerSortingOrder(sortinglayerName, 10);
                    _lightSA.SetAnimation(0, false);
                    _lightSA.setSkin(0);
                    _lightSA.Reload();
                }
                else
                {
                    _lightSA.SetLayerSortingOrder(sortinglayerName, 10);
                    _lightSA.SetAnimation(0, false);
                }
            }

            if (_cellSA != null && !_isCached) StartCoroutine(_cellSA.SetAnimateColor(duration: 0.3f));
            if (animate) yield return game01.Helper.Delay(0.3f);
            if (_cellSA != null && !_isCached)
            {
                _cellSA.Destroy();
                if (Logger.EnableVerboseLogs) print("Destroying");
            }
            // if (_cellSA != null) _cellSA.DestroyInGame();

            if (_isCached)
            {
                if (Logger.EnableVerboseLogs) print("Changing info (cached)");

                _baseSA.setSkin(baseSkin);
                _baseSA.SetLayerSortingOrder(LayerName, 0);

                _cellSA.SetAnimation(1, false);
                _cellSA.addAnimation(0);
                _cellSA.SetLayerSortingOrder(LayerName, 1);
            }
            else
            {
                if (Logger.EnableVerboseLogs) print("Changing info");
                Info = info;
                
            }



            _isCached = false;
        }

        public void SetSortingLayer(string layerName)
        {
            this.LayerName = layerName;
            _baseSA?.SetLayerSortingOrder(layerName, 0);
            _cellSA?.SetLayerSortingOrder(layerName, 1);
        }


        public List<BattleUnit> GetSurroundingUnits(bool aliveOnly = true, bool isEnemyOnly = false)
        {
            return (from item in GetSurroundingCells()
                where item.Unit != null && 
                      item.HasValidUnit && (
                          (isEnemyOnly && item.Unit.isEnemy) ||
                          !isEnemyOnly)
                select item.Unit).ToList();
        }

        /// <summary>
        /// Danh sách ô xung quanh với level được chỉ định (nếu có)
        /// </summary>
        public List<BattleCell> GetSurroundingCells(
            int level = -1,
            bool hasUnitOnly = false,
            List<ElementType> excludeElements = null,
            bool isAvailableOnly = false,
            bool includePlain = false
        )
        {
            if (game01 == null) return new List<BattleCell>();
            var cells = GetSurroundingCells(location, game01.battleCells).Values.ToList();

            if (isAvailableOnly)
            {
                cells = cells.FindAll(x => x.IsAvailable);
            }

            if (excludeElements != null)
            {
                cells = cells.FindAll(x => !excludeElements.Contains(x.Element));
            }

            if (hasUnitOnly)
            {
                cells = cells.FindAll(x => x.HasValidUnit);
            }

            if (level > -1)
            {
                cells = cells.FindAll(x => x.Info.level == level || (includePlain && x.Info.id == "H-01"));
            }

            return cells;
        }

        /// <summary>
        /// Tính toán hiệu ứng bất lợi/có lợi của unit dựa trên element của nó và element của các địa hình xung qunah
        /// </summary>

        //boolean onDebuff=true dùng cho case: không cho unit nhận thuận địa mà vẫn nhận hiệu ứng xấu từ địa hình
        public TerrainUnitEffect GetUnitAffectsByElement(BattleUnit oneUnit, bool onlyDebuff = false)
        {
            var result = new TerrainUnitEffect();


            var multipleTimes = DoubleEffectTurn > 0 ? 2 : 1;

            var tempCellInfo = Cell3 is null ? Info : Cell3.cellInfo;

            result.note = (Cell3 is null ? "" : "*")
                          + tempCellInfo.id + "|"
                          + tempCellInfo.name + "|"
                          + (ElementType)tempCellInfo.element + "|"
                          + location.X + "," + location.Y;

            CellInfoUnitEffectData unitEffect = null;

            // print($"{oneUnit.UnitConfig.unitInfo.element} {tempCellInfo.element} {tempCellInfo.conflictElement}");

            if (oneUnit.UnitConfig.unitInfo.element == tempCellInfo.element && !onlyDebuff)
            {
                unitEffect = Math.Clamp(oneUnit.UnitConfig.star, 1, 5) switch
                {
                    1 => tempCellInfo.supportEffect1,
                    2 => tempCellInfo.supportEffect2,
                    3 => tempCellInfo.supportEffect3,
                    4 => tempCellInfo.supportEffect4,
                    5 => tempCellInfo.supportEffect5,
                    _ => null
                };
                // print($"support element {Common.objectToJson(unitEffect)}");
            }
            else if (oneUnit.UnitConfig.unitInfo.element == tempCellInfo.conflictElement)
            {
                unitEffect = tempCellInfo.conflictEffect;
                // print($"conflict element {Common.objectToJson(unitEffect)}");
            }

            if (unitEffect is null) return result;


            var value = unitEffect.value;
            switch (unitEffect.action)
            {
                case CellEffectType.Attack:
                    if (unitEffect.percent) value = Common.round(unitEffect.value * oneUnit.ATK / 100.0f);
                    result.atk += value * multipleTimes;
                    result.note += $" > ATK {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes);
                    break;
                case CellEffectType.Speed:

                    if (unitEffect.percent) value = Common.round(unitEffect.value * oneUnit.SPD / 100.0f);
                    if (Logger.EnableVerboseLogs) print($"{unitEffect.value} {oneUnit.SPD} ==> {unitEffect.value * oneUnit.SPD / 100.0f}");
                    result.spd += value * multipleTimes;
                    result.note += $" > SPD {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes);
                    break;
                case CellEffectType.MaxHp:
                    if (unitEffect.percent) value = Common.round(unitEffect.value * oneUnit.MaxHp / 100.0f);
                    result.maxHp += value * multipleTimes;
                    result.note += $" > MaxHP {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes);
                    break;
                case CellEffectType.HpEarnAtActionPhase:
                    if (unitEffect.percent) value = Common.round(unitEffect.value * oneUnit.LiveHP / 100.0f);
                    result.recoverHp += value * multipleTimes;
                    result.note += $" > RecoverHP {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes);
                    break;
                case CellEffectType.BlockAddDefenceAtActionPhase:
                    result.blk += value * multipleTimes;
                    result.note += $" > BLK {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes);
                    break;
                case CellEffectType.DamageWhileBeingAttacked:
                    result.dmg += value * multipleTimes;
                    result.note += $" > DMG {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (value * multipleTimes) + "%";
                    break;
                case CellEffectType.HpLoseAtActionPhase:
                    if (unitEffect.percent) value = Common.round(unitEffect.value * oneUnit.LiveHP / 100.0f);
                    result.recoverHp += -value * multipleTimes;
                    result.note += $" > RecoverHP {unitEffect.value}{(unitEffect.percent ? "%" : "")} => " +
                                   (-value * multipleTimes);
                    break;
                case CellEffectType.None:
                default:
                    break;
            }

            return result;
        }

        ///<summary>
        /// Trigger cell actions trước khi end action phase
        ///</summary>

        public IEnumerator EndActionPhase()
        {
            if (!IsLocked) State = BattleCellState.Normal;
            yield return TryDestroySpawnedObject();

            if (DoubleEffectTurn <= 0) yield break;

            DoubleEffectTurn--;
            if (DoubleEffectTurn < 1)
            {
                RemoveDoubleEffect();
            }

            yield return game01.Helper.Delay(0.4f);
        }

        public IEnumerator TryDestroySpawnedObject(bool force = false)
        {
            if (!this.gameObject.activeSelf) yield break;
            if (PreventApplyingCardTurn < 1)
            {
                yield return StopPreventCardCasting(force);
            }

            if (ThunderRod is not null && force)
            {
                yield return ThunderRod.DestroyThunderRod();
                yield break;
            }

            if (WolfTotem is not null)
            {
                game01.LogCellHideWolfTotem(this);
                yield return ApplyWolfTotem(false);
                yield break;
            }

            if (WatchTower != null)
            {
                yield return WatchTower.Trigger(
                    ApplyWatchTower(false),
                    forceOutOfTurn: force);
                yield break;

            }

            if (VoodooDoll != null)
            {
                yield return VoodooDoll.Trigger(
                    ApplyVoodooDoll(false),
                    forceOutOfTurn: force);
                yield break;

            }

            if (HellFetish != null)
            {
                yield return HellFetish.Trigger(
                    ApplyHellFetish(false),
                    forceOutOfTurn: force);
                yield break;

            }

            if (FireDjinn != null)
            {
                yield return FireDjinn.Trigger(
                    ApplyFireDjinn(false),
                    forceOutOfTurn: force);
                yield break;
            }

            if (VirginIdol != null)
            {
                yield return VirginIdol.Trigger(
                    ApplyVirginIdol(false),
                    forceOutOfTurn: force);
                yield break;
            }

            if (Antenna != null)
            {
                StartCoroutine(Antenna.Trigger(
                    ApplyAntenna(false),
                    forceOutOfTurn: force));
                yield break;
            }

            if (BlackIron != null)
            {
                StartCoroutine(BlackIron.Trigger(
                    ApplyBlackIron(false),
                    forceOutOfTurn: force));
                yield break;
            }

            if (Trident != null)
            {
                StartCoroutine(Trident.Trigger(
                    ApplyTrident(false),
                    forceOutOfTurn: force));
                yield break;
            }

            if (DevaStatue != null)
            {
                StartCoroutine(DevaStatue.Trigger(
                    ApplyDevaStatue(false),
                    forceOutOfTurn: force));
                yield break;
            }
            if (BearTrap != null)
            {
                StartCoroutine(BearTrap.Trigger(
                    ApplyBearTrap(false),
                    forceOutOfTurn: force
                    ));
                yield break;
            }
            if (TerrainBot != null)
            {
                StartCoroutine(TerrainBot.Trigger(
                    ApplyTerrainBot(false),
                    forceOutOfTurn: force
                    ));
                yield break;
            }
            if (DarkEffigy != null)
            {
                StartCoroutine(DarkEffigy.Trigger(
                    ApplyDarkEffigy(false),
                    forceOutOfTurn: force
                    ));
                yield break;
            }
            //use for case : HC-68 -> next wave in waveDefence -> clear this
            if (force)
            {
                if (WaterMine != null)
                {
                    StartCoroutine(WaterMine.Trigger(
                        forceOutOfTurn: true
                    ));
                    yield break;
                }
            }
            yield break;
        }

        // FIX BUG: cannot load lightSkeletonDataAsset after restart match
        // private void OnDestroy()
        // {
        //     cellSkeletonDataAsset.ForEach(Resources.UnloadAsset);
        //     Resources.UnloadAsset(lightSkeletonDataAsset);
        //     Resources.UnloadAsset(castLockerSpineDs);
        //     Resources.UnloadAsset(lockerSpineDs);
        // }


        public void RemoveDoubleEffect(bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogCellHideEnergyBlock(location);
            this.DoubleEffectTurn = 0;
            foreach (var item in GetSurroundingUnits())
            {
                item.ValidateCellBlock();
            }

            StartCoroutine(ToggleEnergyFx(false));
        }

        public IEnumerator ToggleLocker(
            bool isShow,
            SkeletonDataAsset lockerSpine,
            Action onBeforeHidden = null)
        {
            switch (isShow)
            {
                case false when _lockerSA?.skeletonDataAsset == lockerSpine:
                {
                    Logger.Info("Hiding locker");
                    onBeforeHidden?.Invoke();
                    // Should place in onBeforeHidden
                    // if (shouldRelay) game01?.LogCellUnlocked(location);
                    if (_lockerSA == null) yield break;


                    //fadeOut
                    var anim2 = new AnimateHelper(0.5f, 1.0f, 0);
                    while (anim2.update())
                    {
                        _lockerSA.alpha = anim2.value;
                        yield return null;
                    }

                    _lockerSA.alpha = 0;

                    _lockerSA.Destroy();
                    _lockerSA = null;
                    yield break;
                }
                case true:
                {
                    _lockerSA = new SpineAnimator(lockerSpine, transform);
                    _lockerSA.SetLayerSortingOrder(LayerName, 10);
                    _lockerSA.SetAnimation(0, true);
                    _lockerSA.Reload();
                    _lockerSA.alpha = 0;

                    var anim = new AnimateHelper(0.5f, 0.0f, 1.0f);
                    while (anim.update())
                    {
                        _lockerSA.alpha = anim.value;
                        yield return null;
                    }

                    _lockerSA.alpha = 1.0f;
                    break;
                }
            }
        }

        public IEnumerator StartActionPhase()
        {


            if (PreventApplyingCardTurn < 1) yield break;
            PreventApplyingCardTurn--;
            yield return StopPreventCardCasting();
        }

        private IEnumerator StopPreventCardCasting(bool force = false)
        {
            if (PreventApplyingCardTurn > 1 && !force) yield break;
            PreventApplyingCardTurn = 0;
            game01.LogCellUnlocked(location);
            yield return ToggleLocker(false, GameResources.Instance.castLockerSpineDs);
        }

        /// <summary>
        /// Khoá địa hình, địa hình này sẽ không thể tương tác bởi bất kì hành động nào 
        /// trừ khi được vô hiệu trạng thái này
        /// <para>Thường được sử dụng cho các địa hình chứa unit, hoặc một số rune
        ///	vô hiệu hoá khả năng tương tác </para>
        /// </summary>
        public IEnumerator Lock()
        {
            game01?.ActionLogger.Info($"[{location.ToString()}][Lock]");
            IsLocked = true;
            // State = BattleCellState.Disable;
            yield return ToggleLocker(true, GameResources.Instance.lockerSpineDs);
        }

        public IEnumerator PreventCardCasting(int turn)
        {
            game01?.ActionLogger.Info($"[{location.ToString()}][PreventCardCasting!] (turn = {turn})");
            PreventApplyingCardTurn = turn;
            yield return ToggleLocker(true, GameResources.Instance.castLockerSpineDs);
        }


        /// <summary>
        /// Chạy fx animation khi kích hoạt rune
        /// </summary>
        public void ToggleHoverLight(bool isStart)
        {
            if (isStart)
            {
                cellLight.DOFade(1.0f, 0.5f);
            }
            else
            {
                cellLight.DOFade(0.0f, 0.5f);
            }
        }



        /// <summary>
        /// Toggle mũi tên cũng như set trạng thái cho các cell được chọn để khởi động hành động
        /// </summary>
        public void ToggleForAction(bool isAttacker, bool isStart, bool shouldShowArrow = true)
        {
            State = isStart ? (isAttacker ? BattleCellState.Active : BattleCellState.Target) : BattleCellState.Normal;

            if (isStart)
            {
                CleanUpIndicator();
                if (shouldShowArrow)
                {
                    StartCoroutine(ShowIndicator(isAttacker, 0.4f));
                }

                if (isAttacker) cellLight.DOFade(1.0f, 0.5f);
                else cellLight.DOFade(1.0f, 0.5f).SetDelay(0.1f);
            }
            else
            {
                cellLight.DOFade(0.0f, 0.5f);
                CleanUpIndicator();
            }
        }

        private IEnumerator ShowIndicator(bool isGreen = false, float duration = 0.25f, float offSetY = -3f)
        {
            var battleArrowObj = Common.duplicateObject(GameResources.Instance.arrow3D, new Vector3(0, offSetY, 4.0f), this.transform);
            battleArrowObj.AddComponent<BattleArrow>();
            _indicator = battleArrowObj.GetComponent<BattleArrow>();
            yield return _indicator.Show(isGreen, duration, offSetY);
        }

        public void CleanUpIndicator()
        {
            if (_indicator is null) return;
            StartCoroutine(_indicator.Hide());
            _indicator = null;
        }


        private void SetSpineTintColor(Color tintColor, Color blackColor)
        {
            _baseSA?.setTintColor(tintColor, blackColor);
        }

        private void SetSpineFillColor(Color color, float colorAlpha = 1.0f)
        {
            _baseSA?.setFillColor(color, colorAlpha);
        }

        public void ResetSpineColor()
        {
            _baseSA?.ResetColor();
        }

        public IEnumerator ShowGameObjectFx(GameObject obj,
            float waitDelay = 2.0f,
            float offsetY = 0,
            float offsetX = 0,
            Vector3? scale = null,
            string layerName = null,
            string sortingOrder = null,
            bool isLooped = false,
            Action<GameObject> onInitialized = null)
        {
            yield return Common.initEffectObject(
                obj,
                this.transform,
                delayDestroy: waitDelay,
                layerName: layerName ?? this.LayerName,
                sortingOrder: sortingOrder,
                scale: scale,
                isLooped: isLooped,
                offsetX: offsetX,
                offsetY: offsetY,
                onInitialized: onInitialized // Only run if looped
            );
        }

        private Dictionary<string, string> GetSpineInitData(CellInfo value)
        {
            var baseSkin = "dongbang" + Common.random.Next(1, 6);
            var cellSkin = "";
            var skeletonIndex = -1;
            switch (value.id)
            {
                case "H-02":
                    baseSkin = "tho";
                    cellSkin = "1-" + Common.random.Next(1, 3);
                    skeletonIndex = 0;
                    break;
                case "H-03":
                    baseSkin = "tho";
                    cellSkin = "2-" + Common.random.Next(1, 4);
                    skeletonIndex = 0;
                    break;
                // case "H-04":
                // 	baseSkin = "tho";
                // 	cellSkin = "2-1";
                // 	skeletonIndex = 0;
                // 	break;
                // case "H-05":
                // 	baseSkin = "tho";
                // 	cellSkin = "2-2";
                // 	skeletonIndex = 0;
                // 	break;
                case "H-06":
                    baseSkin = "thuy";
                    cellSkin = "lv1-" + Common.random.Next(1, 3);
                    skeletonIndex = 1;
                    break;
                case "H-07":
                    baseSkin = "thuy";
                    cellSkin = "lv2-" + Common.random.Next(1, 3);
                    skeletonIndex = 1;
                    break;
                // case "H-08":
                // 	baseSkin = "thuy";
                // 	cellSkin = "2-1";
                // 	skeletonIndex = 1;
                // 	break;
                // case "H-09":
                // 	baseSkin = "thuy";
                // 	cellSkin = "2-2";
                // 	skeletonIndex = 1;
                // 	break;
                case "H-10":
                    baseSkin = "hoa";
                    cellSkin = "1-" + Common.random.Next(1, 3);
                    skeletonIndex = 2;
                    break;
                case "H-11":
                    baseSkin = "hoa";
                    cellSkin = "2-" + Common.random.Next(1, 3);
                    skeletonIndex = 2;
                    break;
                case "H-12":
                    baseSkin = "phong";
                    cellSkin = "1-" + Common.random.Next(1, 3);
                    skeletonIndex = 3;
                    break;
                case "H-13":
                    baseSkin = "phong";
                    cellSkin = "2-" + Common.random.Next(1, 3);
                    skeletonIndex = 3;
                    break;

            }

            var isOddColumn = location.X % 2 == 0;
            var sortinglayerName = "Cell";
            sortinglayerName = isOddColumn switch
            {
                true when location.Y == 1 => "CellT2",
                true when location.Y == -1 => "CellB2",
                false when location.Y == 0 => "CellT1",
                _ => sortinglayerName
            };
            if (!isOddColumn && location.Y == -1) sortinglayerName = "CellB1";

            return new Dictionary<string, string>()
            {
                { "baseSkin", baseSkin },
                { "cellSkin", cellSkin },
                { "skeletonIndex", skeletonIndex.ToString() },
                { "LayerName", sortinglayerName }
            };
        }





        public static Dictionary<string, BattleCell> GetSurroundingCells(RSPoint center, List<BattleCell> cells)
        {

            var AOECellsData = GetAOECells(center, new List<int>() { 1, 3, 5, 7, 9, 11 }, cells);
            var oaeKeys = new Dictionary<int, string>()
                { { 1, "10" }, { 3, "20" }, { 5, "1-1" }, { 7, "-1-1" }, { 9, "-20" }, { 11, "-10" } };
            var result = new Dictionary<string, BattleCell>();

            foreach (var item in AOECellsData.Keys)
            {
                var key = oaeKeys[item];
                result.Add(key, AOECellsData[item]);
            }

            return result;
        }

        public void PlaceCard(BattleCard card)
        {
            if (_plainBombs is null || _plainBombs.Count == 0) return;

            foreach (var unit in _plainBombs.Keys)
            {
                var unitSkillType = _plainBombs[unit];
                unit.PlaceCardBombTrigger(card, this, unitSkillType);
            }

        }

        public void PlacePlanBomb(BattleUnit unit, UnitSkillType unitSkillType)
        {
            if (_plainBombs.Count > 0) return;
            _plainBombs.Add(unit, unitSkillType);
        }

        public void RemovePlanBomb(BattleUnit unit)
        {
            if (_plainBombs is null || _plainBombs.Count == 0) return;
            if (_plainBombs.ContainsKey(unit)) return;
            _plainBombs.Remove(unit);
        }

        public static Dictionary<int, BattleCell> GetAOECells(RSPoint center, List<int> AOEPosList,
            List<BattleCell> cells)
        {
            var data = new Dictionary<int, RSPoint>()
            {
                { 0, new RSPoint(0, 0) },
                { 1, new RSPoint(1, 0) },
                { 3, new RSPoint(2, 0) },
                { 5, new RSPoint(1, -1) },
                { 7, new RSPoint(-1, -1) },
                { 9, new RSPoint(-2, 0) },
                { 11, new RSPoint(-1, 0) },
                { -1, new RSPoint(2, 1) },
                { -2, new RSPoint(3, 0) },
                { -3, new RSPoint(4, 0) },
                { -4, new RSPoint(3, -1) },
                { -5, new RSPoint(2, -1) },
                { -6, new RSPoint(0, -1) },
                { -7, new RSPoint(-2, -1) },
                { -8, new RSPoint(-3, -1) },
                { -9, new RSPoint(-4, 0) },
                { -10, new RSPoint(-3, 0) },
                { -11, new RSPoint(-2, 1) },
                { -12, new RSPoint(0, 1) },
            };

            var isOddColumn = center.X % 2 == 0;
            if (!isOddColumn)
            {
                data[1] = new RSPoint(1, 1);
                data[5] = new RSPoint(1, 0);
                data[7] = new RSPoint(-1, 0);
                data[11] = new RSPoint(-1, 1);
                data[-2] = new RSPoint(3, 1);
                data[-4] = new RSPoint(3, 0);
                data[-8] = new RSPoint(-3, 0);
                data[-10] = new RSPoint(-3, 1);
            }

            var result = new Dictionary<int, BattleCell>();
            foreach (var key in AOEPosList)
            {
                var point = new RSPoint(center.X + data[key].X, center.Y + data[key].Y);
                cells.Where(cells => cells.location.Equals(point));
                var cellRs = cells.Where(item => item.location.Equals(point)
                                                 && !item.IsLocked);
                if (!cellRs.Any())
                {
                    continue;
                }

                result.Add(key, cellRs.First());
            }



            return result;
        }

        public void Pause(bool isPause)
        {
            if (_cellSA is null) return;
            if (isPause) _cellSA.StopAnimation();
            else
            {
                _cellSA.ResumeAnimation();
                _cellSA.SetAnimation(0);
            }
        }

        ///<summary>
        /// Hiệu ứng của ô Địa hình mục tiêu được tăng gấp đôi (nghĩa là 2 lần gây hiệu ứng) trong (pA) lượt tiếp theo.
        /// </summary>

        public void ApplyDoubleEffect(int turn)
        {
            game01?.ActionLogger.Info($"> [{location.ToString()}][ApplyDoubleEffect] (turn = {turn})");
            DoubleEffectTurn += turn;
            foreach (var item in GetSurroundingUnits())
            {
                item.ValidateCellBlock();
            }

            StartCoroutine(ToggleEnergyFx(true));
        }


        public IEnumerator ApplyWolfTotem(bool isShow, BattleCard card = null)
        {
            if (isShow)
            {
                WolfTotem = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.CellWolfTotem)).GetComponent<CellWolfTotem>();
                yield return WolfTotem.InitWolfTotem(this, card);
            }
            else
            {
                yield return WolfTotem.DestroyWolfTotem();
                WolfTotem = null;
            }
        }


        public IEnumerator ApplyWatchTower(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                WatchTower = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.WatchTower)).GetComponent<CellWatchTower>();
                yield return WatchTower.InitObject(this, card, isEnemyProps, customTurn, customDmgPerHit);
            }
            else
            {
                // yield return WatchTower.DestroyObject();
                WatchTower = null;
            }
        }

        public IEnumerator ApplyWaterMine(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                //init creat prefab waterMine
                WaterMine = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.WaterMine)).GetComponent<CellWaterMine>();
                yield return WaterMine.InitObject(this, card);

            }
            else
            {
                WaterMine = null;
            }
        }

        public IEnumerator ApplyAntenna(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                Antenna = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.Antenna)).GetComponent<CellAntenna>();
                yield return Antenna.InitObject(this, card);
            }
            else
            {
                Antenna = null;
            }
        }

        public IEnumerator ApplyTrident(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                Trident = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.Trident)).GetComponent<CellTrident>();
                yield return Trident.InitObject(this, card);
            }
            else
            {
                Trident = null;
            }
        }

        public IEnumerator ApplyDevaStatue(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                DevaStatue = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.DevaStatue)).GetComponent<CellDevaStatue>();
                yield return DevaStatue.InitObject(this, card);
            }
            else
            {
                DevaStatue = null;
            }
        }

        public IEnumerator ApplyBlackIron(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                BlackIron = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.BlackIron)).GetComponent<CellBlackIron>();
                yield return BlackIron.InitObject(this, card);
            }
            else
            {
                BlackIron = null;
            }
        }

        public IEnumerator ApplyBearTrap(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                BearTrap = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.BearTrap)).GetComponent<CellBearTrap>();
                yield return BearTrap.InitObject(this, card);
            }
            else
            {
                BearTrap = null;
            }
        }

        public IEnumerator ApplyVirginIdol(bool isShow, BattleCard card = null)
        {
            if (isShow)
            {
                VirginIdol = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.VirginIdol)).GetComponent<CellVirginIdol>();
                yield return VirginIdol.InitObject(this, card);
            }
            else
            {
                // yield return VirginIdol.DestroyObject();
                VirginIdol = null;
            }
        }


        public IEnumerator ApplyVoodooDoll(bool isShow, BattleCard card = null)
        {
            if (isShow)
            {
                VoodooDoll = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.VoodooDoll)).GetComponent<CellVoodooDoll>();
                yield return VoodooDoll.InitObject(this, card);
            }
            else
            {
                // yield return VoodooDoll.DestroyObject();
                VoodooDoll = null;
            }
        }


        public IEnumerator ApplyFireDjinn(bool isShow, BattleCard card = null)
        {
            if (isShow)
            {
                FireDjinn = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.FireDjinn)).GetComponent<CellFireDjinn>();
                yield return FireDjinn.InitObject(this, card);
            }
            else
            {
                // yield return FireDjinn.DestroyObject();
                FireDjinn = null;
            }
        }


        public IEnumerator ApplyHellFetish(bool isShow, BattleCard card = null)
        {
            if (isShow)
            {
                HellFetish = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.HellFetish)).GetComponent<CellHellFetish>();
                yield return HellFetish.InitObject(this, card);
            }
            else
            {
                // yield return HellFetish.DestroyObject();
                HellFetish = null;
            }
        }


        public IEnumerator ApplyThunderRod(bool isShow, BattleCard card)
        {
            if (isShow)
            {
                ThunderRod = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.CellThunderRod)).GetComponent<CellThunderRod>();
                yield return ThunderRod.InitThunderRod(this, card);
            }
            else
            {
                yield return ThunderRod.DestroyThunderRod();
                ThunderRod = null;
            }
        }

        public IEnumerator ApplyTerrainBot(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                TerrainBot = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.TerrainBot)).GetComponent<CellTerrainBot>();
                yield return TerrainBot.InitObject(this, card);
            }
            else
            {
                TerrainBot = null;
            }
        }

        public IEnumerator ApplyDarkEffigy(
            bool isShow,
            BattleCard card = null,
            bool isEnemyProps = false,
            int customTurn = 1,
            int customDmgPerHit = 1
        )
        {
            if (isShow)
            {
                DarkEffigy = Common.duplicateObject(GameResources.Instance.GetCellSpawnable(GameResourceCellObj.DarkEffigy)).GetComponent<CellDarkEffigy>();
                yield return DarkEffigy.InitObject(this, card);
            }
            else
            {
                DarkEffigy = null;
            }
        }

        ///<summary>
        /// Chạy animation địa hình cường hoá (tăng cường hiệu ứng )
        /// </summary>
        private IEnumerator ToggleEnergyFx(bool isShow)
        {
            var FX_KEY = "ENERGY_BLOCK";
            var showableGO = isShow ? GameResources.Instance.EnergyBlock : Common.GetValueOrDefault(_showingFxs, FX_KEY);
            yield return Common.ShowParticleSystemObject(
                isShow,
                showableGO,
                transform,
                LayerName,
                onSpawned: gameObject =>
                {
                    Logger.Info(JsonConvert.SerializeObject(_showingFxs));
                    _showingFxs.ForceAdd(FX_KEY, gameObject);
                },
                onRemoved: () => _showingFxs.ForceRemove(FX_KEY));
        }


        public void ResetPlain()
        {
            ClearCellCachedData();
            if (Info.id == "H-01") return;
            Info = Common.cellInfoData.cells.First(x => x.id == "H-01");
        }


        public IEnumerator FadeToUnknown()
        {
            this.Transform(ElementType.None, shouldRelay: false);
            Rune?.FadeToUnknown();
            Unit?.Toggle(false);
            yield return game01.Helper.Delay(0.3f);
            Unit?.gameObject?.SetActive(false);

            if (WolfTotem != null)
            {
                StartCoroutine(WolfTotem?.ShowObject(false, false));
            }

            if (WatchTower != null)
            {
                StartCoroutine(WatchTower?.ShowObject(false, false));

            }

            if (VirginIdol != null)
            {
                StartCoroutine(VirginIdol?.ShowObject(false, false));

            }

            if (VoodooDoll != null)
            {
                StartCoroutine(VoodooDoll?.ShowObject(false, false));

            }

            if (FireDjinn != null)
            {
                StartCoroutine(FireDjinn?.ShowObject(false, false));

            }

            if (HellFetish != null)
            {
                StartCoroutine(HellFetish?.ShowObject(false, false));

            }
        }


        public IEnumerator FadeToKnown()
        {
            if (WolfTotem != null)
            {
                StartCoroutine(WolfTotem?.ShowObject(true));
            }

            if (WatchTower != null)
            {
                StartCoroutine(WatchTower?.ShowObject(true));

            }

            if (VirginIdol != null)
            {
                StartCoroutine(VirginIdol?.ShowObject(true));

            }

            if (VoodooDoll != null)
            {
                StartCoroutine(VoodooDoll?.ShowObject(true));

            }

            if (FireDjinn != null)
            {
                StartCoroutine(FireDjinn?.ShowObject(true));

            }

            if (HellFetish != null)
            {
                StartCoroutine(HellFetish?.ShowObject(true));

            }

            yield return null;
        }


        public void Validate()
        {
            Unit?.ValidateCellBlock();
            // Object has already been validated when moving to current cell;
            // WolfTotem?.Validate();
            // WatchTower?.Validate();
            // VoodooDoll?.Validate();
            // FireDjinn?.Validate();
            // HellFetish?.Validate();
        }

        public BattleCellExportData ExportData()
        {
            return new BattleCellExportData
            {
                unit = Unit,
                cellInfo = Info,
                cellRune = Rune,
                battleSpirit = Spirit,
                cellState = State,
                theWolfTotem = WolfTotem,
                theThunderRod = ThunderRod,
                WatchTower = WatchTower,
                VirginIdol = VirginIdol,
                VoodooDoll = VoodooDoll,
                FireDjinn = FireDjinn,
                HellFetish = HellFetish,
            };
        }


        public void ImportData(BattleCellExportData data)
        {
            Unit = data.unit;
            if (Unit != null) Unit.CurrentCell = this;
            // Info = data.Info;
            Rune = data.cellRune;
            Spirit = data.battleSpirit;
            WolfTotem = data.theWolfTotem;
            WolfTotem?.MoveToCell(this);
            ThunderRod = data.theThunderRod;
            ThunderRod?.MoveToCell(this);
            WatchTower = data.WatchTower;
            WatchTower?.MoveToCell(this);
            VirginIdol = data.VirginIdol;
            VirginIdol?.MoveToCell(this);
            VoodooDoll = data.VoodooDoll;
            VoodooDoll?.MoveToCell(this);
            FireDjinn = data.FireDjinn;
            FireDjinn?.MoveToCell(this);
            HellFetish = data.HellFetish;
            HellFetish?.MoveToCell(this);

        }
    }

    public class BattleArrow : MonoBehaviour
    {
        private bool _isHiding;

        public IEnumerator Show(bool isGreen = false, float duration = 0.25f, float offSetY = -3f)
        {
            var obj = transform.GetChild(0).transform.GetChild(0).GetComponent<MeshRenderer>();
            var anim = new AnimateHelper(duration);

            if (isGreen)
            {
                obj.materials[0].SetColor("_BaseColor", Common.hexColor("00B709"));
                obj.materials[1].SetColor("_BaseColor", Common.hexColor("085E00"));
            }

            transform.DOLocalMove(new Vector3(0, 0, 1.5f), duration).SetEase(Ease.OutCirc);

            foreach (var item in obj.materials)
            {
                if (_isHiding) yield break;
                var color = item.GetColor("_BaseColor");
                color.a = 0;
                item.SetColor("_BaseColor", color);
            }

            while (anim.update())
            {
                if (_isHiding) yield break;
                foreach (var item in obj.materials)
                {
                    if (_isHiding) yield break;
                    var color = item.GetColor("_BaseColor");
                    color.a = anim.value;
                    item.SetColor("_BaseColor", color);
                    yield return null;
                }
            }

            if (_isHiding) yield break;

            foreach (var item in obj.materials)
            {
                if (_isHiding) yield break;
                var color = item.GetColor("_BaseColor");
                color.a = anim.endValue;
                item.SetColor("_BaseColor", color);
            }
        }

        public IEnumerator Hide()
        {
            _isHiding = true;
            transform.localPosition = new Vector3(0, 0, 5);
            yield return new WaitForSeconds(0.1f);
            Destroy(this.gameObject);
        }

    }

    public class BattleCellExportData
    {
        public BattleUnit unit;
        public CellInfo cellInfo;
        public CellRune cellRune;
        public BattleSpirit battleSpirit;
        public BattleCellState cellState;
        public CellWolfTotem theWolfTotem;
        public CellThunderRod theThunderRod;
        public CellWatchTower WatchTower;
        public CellVirginIdol VirginIdol;
        public CellVoodooDoll VoodooDoll;
        public CellFireDjinn FireDjinn;
        public CellHellFetish HellFetish;
    }


}