using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;
using Color = UnityEngine.Color;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        [SerializeField, NaughtyAttributes.ReadOnly] private bool _isInBoard = false;

        [FormerlySerializedAs("_container")] [SerializeField]
        private Transform _containerTf;
        [SerializeField] private Transform _cardDeckTf;

        private BattleCell _lastClosestCell;
        private List<BattleCell> _lastHighlightCells;
        private UnitDetail _lastUnitDetail;
        private UnitCircle _lastUnitCircle;
        private readonly List<UnitCircle> _unitCircles = new List<UnitCircle>();

        [Header("Dragging config")]
        [SerializeField] private float _maxBoardRangeX = 8.5f;
        [SerializeField] private float _minBoardRangeX = -8.5f;
        [SerializeField] private float _minBoardRangeY = -2.41f;
        [SerializeField] private float _maxBoardRangeY = 3.24f;
        [SerializeField] private float _maxBoardRangeXTablet = 8.5f;
        [SerializeField] private float _minBoardRangeXTablet = -8.5f;
        [SerializeField] private float _minBoardRangeYTablet = -2.41f;
        [SerializeField] private float _maxBoardRangeYTablet = 3.24f;
        [SerializeField] private float _maxSnapableDistanceFromCellCenterPos = 1.0f;
        [SerializeField] private float _maxSnapableDistanceFromCellCenterPosTablet = 1.0f;
        [SerializeField, ReadOnly] private float _currentMaxBoardRangeX;
        [SerializeField, ReadOnly] private float _currentMinBoardRangeX;
        [SerializeField, ReadOnly] private float _currentMinBoardRangeY;
        [SerializeField, ReadOnly] private float _currentMaxBoardRangeY;
        [SerializeField, ReadOnly] private float _currentMaxSnapableDistanceFromCellCenterPos;

        private void InitDraggingConfig()
        {
            _currentMaxBoardRangeX = Common.IsTablet ? _maxBoardRangeXTablet : _maxBoardRangeX;
            _currentMaxBoardRangeY = Common.IsTablet ? _maxBoardRangeYTablet : _maxBoardRangeY;
            _currentMinBoardRangeX = Common.IsTablet ? _minBoardRangeXTablet : _minBoardRangeX;
            _currentMinBoardRangeY = Common.IsTablet ? _minBoardRangeYTablet : _minBoardRangeY;
            _currentMaxSnapableDistanceFromCellCenterPos = Common.IsTablet
                ? _maxSnapableDistanceFromCellCenterPosTablet
                : _maxSnapableDistanceFromCellCenterPos;
        }
        

        [Obsolete]
        private IEnumerator InitDemoGame()
        {
            // gameHID.isReadyButton = true;
            // gameHID.buttonClick = OnHIDClick;
            GameHud.OnActionBtnClick = TryEndAction;
            GameHud.OnDebugBtnClick = ShowMenuDebug;

            

            //generate list of selected units
            var unitIndexers = new List<InitUnitData>
            {
                //  new() {unitId = "U-51", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 10f},
               
            
                new()
                {
                    unitId = "U-76", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 0.5f
                },

                // new()
                // {
                //     unitId = "U-89", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 10f
                // },
                //   new() {unitId = "U-81", initType = UnitInitType.Default, isEnemy = false,increasedMaxHpMultipler = 10f},
                //   new() {unitId = "U-50", initType = UnitInitType.Default, isEnemy = false,increasedMaxHpMultipler = 10f},
                //   new() {unitId = "U-56", initType = UnitInitType.Default, isEnemy = false,increasedMaxHpMultipler = 10f},
                //   new() {unitId = "U-05", initType = UnitInitType.Default, isEnemy = false,increasedMaxHpMultipler = 10f},

                // new() {unitId = "U-   02", initType = UnitInitType.Default, isEnemy = false,increasedMaxHpMultipler = 2},
                //   new() {unitId = "U-56", initType = UnitInitType.Default, isEnemy = false},
                
                //   new() {unitId = "U-05", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(3, 0)},
                //new() {unitId = "U-05", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(6, 0)},
                //  new() {unitId = "M-25", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(4, 0),  increasedMaxHpMultipler = 10f},
                // new() {unitId = "M-25", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(2, 0),  increasedMaxHpMultipler = 10f},
                //ew() {unitId = "U-12", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(6, -1),  powerMultipler = 1.7f},
                new() {unitId = "U-68", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(2, 0), powerMultipler = 0.3f, increasedMaxHpMultipler = 0.5f},
                new() {unitId = "U-72", initType = UnitInitType.Default, isEnemy = true, location = new RSPoint(2, 1), powerMultipler = 0.3f, increasedMaxHpMultipler = 0.5f}
            
             
               
            };

            var initCardData = new List<Dictionary<string, string>>
            {
                /*new() { { "uid", "UC-75" }, { "tid", "HC-24" }, {"id", "id007"} },
            new() { { "uid", "UC-08" }, { "tid", "HC-74" }, {"id", "id008"} },
            new() { { "uid", "UC-71" }, { "tid", "HC-74" }, {"id", "id009"} },
            new() { { "uid", "UC-70" }, { "tid", "HC-70" }, {"id", "id0011"} },
            new() { { "uid", "UC-19" }, { "tid", "HC-70" }, {"id", "id0012"} },*/

            
                new() { { "uid", "UC-07" }, { "tid", "HC-64" }, { "id", "id011" } },
                new() { { "uid", "UC-07" }, { "tid", "HC-65" }, { "id", "id011" } },
                new() { { "uid", "UC-07" }, { "tid", "HC-76" }, { "id", "id011" } },
                new() { { "uid", "UC-07" }, { "tid", "HC-76" }, { "id", "id011" } },
                
            };


            yield return LoadGameResources(unitIndexers, initCardData);
            
            InitCells();
            InitUnits(unitIndexers);
            InitCards(initCardData, _unusedCards, _allCards);
            _prioritizedCardIds = new List<string>() { "id0017|UC-09|HC-67", "id0015|UC-05|HC-01" };
            ExternalBuffs.AddRange(new List<string>() { RougelikeRelics.DemonsGrimoire });

            HasBoss = false;
        }

        private void InitUnits(
            List<InitUnitData> initUnitData
        )
        {
            ActionLogger.Info("[INIT_UNITS]");
            var enemyInitData = initUnitData.FindAll(item => item.isEnemy);
            var initEnemyData = initUnitData.FindAll(x => x.isEnemy);
            var initAllyData = initUnitData.FindAll(x => !x.isEnemy);

            // Generating enemies
            var enemyCells = new List<BattleCell>();
            var battleCellsOnEnemySide = battleCells.FindAll(x => x.location.X > 0 && x.IsAvailable);
            Logger.Info(battleCellsOnEnemySide.Count.ToString());

            while (enemyCells.Count < initEnemyData.Count &&
                   enemyCells.Count < battleCellsOnEnemySide.Count)
            {
                var item = Common.PickFromList(battleCellsOnEnemySide);
                var preEnemyInitData = enemyInitData.ElementAtOrDefault(enemyCells.Count);
                // Assign enemy location if defined
                if (preEnemyInitData?.location != null && enemyCells.All(x =>
                    {
                        return x.location != preEnemyInitData.location;
                    }))
                {
                    item = battleCellsOnEnemySide.FirstOrDefault(
                        cell => cell.location.Equals(preEnemyInitData.location));
                }

                if (enemyCells.Contains(item) || item == null) continue;
                enemyCells.Add(item);
            }

            var finalInitEnemyData = initEnemyData.GetRange(0, enemyCells.Count);

            ActionLogger.Info($"Init ally units {string.Join(",", initAllyData.Select(u => u.unitId).ToList())}");
            ActionLogger.Info(
                $"Init enemy units: {string.Join(",", finalInitEnemyData.Select(u => u.unitId).ToList())}");

            var sortedUnitData = new List<InitUnitData>();
            sortedUnitData.AddRange(initAllyData);
            sortedUnitData.AddRange(finalInitEnemyData);

            var allyCounter = 0;
            var enemyCounter = 0;

            foreach (var initData in sortedUnitData)
            {
                //init unit circle
                var objUc = InitUnitCircle(initData.isEnemy, true);
                //init unit
                var objBu = InitBattleUnit(
                    initData,
                    objUc,
                    initData.isEnemy ? EnemyDefaultClientId : MyDefaultClientId
                );
                units.Add(objBu);

                if (initData.isEnemy) enemyCounter++;
                else allyCounter++;

                if (!initData.isEnemy) continue;
                if (Mode is not (
                    GameMode.Campaign or
                    GameMode.Demo or
                    GameMode.Tower or
                    GameMode.Tutorial or
                    GameMode.WaveDefense or
                    GameMode.RogueLike or
                    GameMode.Simulation))
                    continue;

                objBu.CurrentCell = enemyCells[enemyCounter - 1];
                enemyCells[enemyCounter - 1].Unit = objBu;
            }


        }
        
        private UnitCircle InitUnitCircle(bool isEnemy, bool shouldAddDragEvents = false)
        {
            var objUc = GameHud.CreateUnitCircle(isEnemy);
            objUc.isEnemy = isEnemy;
        
            if (shouldAddDragEvents)
            {
                objUc.OnDragStart = OnCircleClick;
                objUc.OnDragMove = OnCircleDragging;
                objUc.OnDragEnded = OnCircleDragEnd;
            }
        
            objUc.game01 = this;
            _unitCircles.Add(objUc);
        
            return objUc;
        }

        private void InitUnits(List<BattleUnitData> unitData)
        {
            if (unitData == null) return;

            var allyCounter = 0;
            var enemyCounter = 0;

            var sortedUnitData = new List<BattleUnitData>();
            sortedUnitData.AddRange(unitData.Where(u => !u.isEnemy));
            sortedUnitData.AddRange(unitData.Where(u => u.isEnemy));

            //init unit circle
            foreach (var unit in sortedUnitData)
            {
                var objBu = InitBattleUnitModel(unit.isEnemy);
                objBu.Init(unit);
                objBu.CurrentCell = battleCells.First(c => unit.location == c.location);
                var objUc = InitUnitCircle(unit.isEnemy);
                objBu.UnitCircle = objUc;
                objUc.battleUnit = objBu;
                _unitCircles.Add(objUc);
                units.Add(objBu);
                objUc.LockDrag();

                if (unit.isEnemy) enemyCounter++;
                else allyCounter++;
            }
        }

        private BattleUnit InitBattleUnit(
            InitUnitData initData,
            UnitCircle unitCircle = null,
            string clientId = ""
        )
        {
            //init unit
            var objBu = InitBattleUnitModel(initData.isEnemy);
            objBu.Init(initData);
            if (unitCircle != null)
            {
                unitCircle.circleLight.GetComponent<SkeletonAnimation>().unscaledTime = true;
                objBu.UnitCircle = unitCircle;
                unitCircle.battleUnit = objBu;
            }

            objBu.ClientId = clientId;
            objBu.PrivateId = initData.privateId;
            ActionLogger.Info($"[INIT_UNIT]->{objBu.UniqueId} {(objBu.isEnemy ? "(enemy)" : "")}");
            return objBu;
        }

        private BattleUnit InitBattleUnitModel(bool isEnemy = false)
        {
            var obj2 =
                Instantiate(battleUnit.gameObject, new Vector3(100.0f, 100.0f), Quaternion.identity) as GameObject;
            if (_containerTf != null) obj2.transform.SetParent(_containerTf);
            obj2.transform.localScale = Vector3.one;
            var objBu = obj2.GetComponentInChildren<BattleUnit>();
                /*objBu.MaxSpineSize = 512;*/ 
            objBu.game01 = this;
            if (!isEnemy)
            {
                objBu.Flip();
            }

            objBu.isEnemy = isEnemy;
            return objBu;
        }


        /// <summary>
        /// Update unit circle state, prevent dragging unit
        /// </summary>
        private void LockUnitCircle()
        {
            foreach (var item in _unitCircles)
            {
                item.Ready();
            }
        }
         public void LockDragUnitCircle()
        {
            foreach (var item in _unitCircles)
            {
                item.LockDrag();
            }
        }


        private void CleanUpDraggingUnitCircle()
        {
            if (_lastClosestCell != null) _lastClosestCell.ResetSpineColor();
            if (_lastUnitCircle == null) return;
            units[_lastUnitCircle.positionIndex].gameObject.SetActive(false);
            _lastUnitCircle.isDragged = false;
        }

        /// <summary>
        /// Handle unit circle click
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="mousePosition"></param>
        private void OnCircleClick(UnitCircle obj, Vector3 mousePosition)
        {
            SoundManager.Instance?.PlaySfx(SfxClips.UnitDragUp);

            _lastUnitCircle = obj;

            obj.battleUnit.IsDragged = false;

            if (!obj.battleUnit.gameObject.activeSelf)
                obj.battleUnit.gameObject.SetActive(true);


            if (obj.battleUnit.CurrentCell != null)
            {
                obj.battleUnit.CurrentCell.Unit = null;
                obj.battleUnit.CurrentCell = null;
            }

            obj.battleUnit.SetLayerSortingOrder("Popup", 0);
            obj.battleUnit.transform.position = mousePosition;
            obj.battleUnit.SpineAlpha = 0.5f;
            // obj.battleUnit.SetSpineColor(new UnityEngine.Color(0.17f, 0.3f, 0.16f), 0.8f);
            obj.battleUnit.SetSpineColor(Color.green, 0.3f);

            if (Mode is GameMode.Tutorial) OnCircleStartDragTutorial();
        }

        /// <summary>
        /// Handle battle unit dragging after clicking its circle
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="mousePosition"></param>
        private void OnCircleDragging(UnitCircle obj, Vector3 mousePosition)
        {
            _lastUnitCircle = obj;
            obj.battleUnit.transform.position = mousePosition;
            
            if(Mode == GameMode.Tutorial)
            {
                OnCircleDraggingTutorial(obj, mousePosition);
            }
            else
            {
                CheckBattleCellHover(mousePosition, obj.battleUnit);
            }
        }


        private void OnCircleDragEnd(UnitCircle obj)
        {
            // SoundManager.Instance.PlaySfx(SfxClips.UnitDragDown);
            _lastUnitCircle = null;
            if (_lastClosestCell == null)
            {
                obj.battleUnit.gameObject.SetActive(false);
                obj.battleUnit.IsDragged = false;
                obj.isDragged = false;
                if (Mode is GameMode.Tutorial) OnCircleEndDragTutorial(false);
                return;
            }

            _lastClosestCell.Unit = null;

            for (var i = 0; i < units.Count; i++)
            {
                if (units.Count <= i) continue;
                if (units[i].isEnemy) continue;
                if (i == obj.positionIndex) continue;
                if (units[i].CurrentCell != _lastClosestCell) continue;
                _unitCircles[i].isDragged = false;
                units[i].gameObject.SetActive(false);
                units[i].CurrentCell = null;
            }

            ShowUnitOnCell(obj.battleUnit, _lastClosestCell, true);
            obj.battleUnit.IsDragged = true;
            obj.isDragged = true;

            if (Mode is GameMode.Tutorial) OnCircleEndDragTutorial(true);
        }

        private void ShowUnitOnCell(BattleUnit unit, BattleCell cell, bool unitDrag = false, bool forceSwap = false, bool shouldRelay = true)
        {
            if (unit == null) return;
            if (cell == null) return;

            ActionLogger.Info(
                $"> Showing unit {unit.UnitConfig.unitInfo.id} ({unit.UniqueId}) on {cell.location.ToString()}");
            SoundManager.Instance?.PlaySfx(SfxClips.UnitDragDown);

            if (!unit.gameObject.activeSelf) unit.gameObject.SetActive(true);

            unit.transform.position = cell.transform.position;
            unit.CurrentCell = cell;
            unit.CurrentCell.ResetPlain();
            
            if (!unitDrag)
            {
                unit.CurrentCell.Transform(ElementType.None, shouldRelay: shouldRelay, skipDuplicate: false);
            }
            
            // Prevent showing unit on cell if it's already in board
            Debug.Log("swap showhow uni2: "+ cell.Unit+"/"+unit.IsDragged);
            var hasUnitLandedBefore = cell.Unit != null && unit.IsDragged ;
            if (!hasUnitLandedBefore || forceSwap)
            {
                Debug.Log("swap hasUnitLandedBefore");
                cell.Unit = unit;
                unit.SpineAlpha = 1.0f;
                unit.Toggle(true);
                cell.State = BattleCellState.Normal;
            }
            foreach (var status in unit.ApplyingStatusFxs.Keys.ToList())
            {
                unit.ToggleStatusFx(status, true);
            }
        }

        private BattleCell CheckBattleCellHover(Vector3 mousePosition, BattleUnit draggingUnit = null, List<BattleCell> limitCells = null)
        {
            var isDraggingUnit = draggingUnit != null;
            float closestDistance = -1;
            Transform closestSnapPoint = null;
            BattleCell closestCell = null;
            _isInBoard = (mousePosition.x > _currentMinBoardRangeX && mousePosition.x < _currentMaxBoardRangeX) &&
                             (mousePosition.y > _currentMinBoardRangeY && mousePosition.y < _currentMaxBoardRangeY);
            Logger.ConditionalInfo("(tung) -> isNearAnyCell", mousePosition.ToString(), _isInBoard);

            // Deactive previous _ Active current snapable cells
            if (!_isInBoard) ResetLastActiveCells();

            var selectedCells = limitCells ?? battleCells;
            
            foreach (var cell in selectedCells)
            {
                // 👇 Turn off light on previous cells (if is turning on)
                if (cell.IsHovering)
                {
                    cell.IsHovering = false;
                    cell.ToggleHoverLight(false);
                }
                
                if (!_isInBoard) continue;
                // 👇 Get min distance from current mouse to any cells
                var snapPoint = cell.gameObject.transform;
                var distance = Vector2.Distance(mousePosition, snapPoint.position);

                // Hover cell with closest snap point
                if (closestSnapPoint != null && !(distance < closestDistance)) continue;

                closestSnapPoint = snapPoint;
                closestDistance = distance;
                closestCell = cell;
                cell.IsHovering = true;
            }

            Logger.Info("(tung) -> closestCellPos", closestDistance + "_" + closestCell?.location.ToString());

            // Prevent dragging outside cell
            if (
                closestSnapPoint != null &&
                closestDistance <= _currentMaxSnapableDistanceFromCellCenterPos &&
                (
                    // 👇 if is in unit dragging mode _ dragging ally unit _ closest cell has no unit -> snapable 
                    (isDraggingUnit &&
                     closestCell.location.X < 0 &&
                     closestCell.Unit == null
                    ) ||
                    // 👇 if is in card dragging mode _ can place card on cell -> snapable
                    (!isDraggingUnit &&
                     closestCell?.location != _lastClosestCell?.location &&
                     CanPlaceOnCell(draggingCard, closestCell))
                )
            )
            {
                ResetLastActiveCells();
                closestCell.State = BattleCellState.Active;
                _lastClosestCell = closestCell;

                if (isDraggingUnit) return null;

                // 👇 For AOE targets
                _lastHighlightCells = GetHighlightCells(draggingCard, _lastClosestCell);
                foreach (var item in _lastHighlightCells.Where(item => item != _lastClosestCell))
                {
                    item.State = BattleCellState.Active;
                }
            }
            else if (closestDistance > _currentMaxSnapableDistanceFromCellCenterPos ||
                     _lastClosestCell?.location != closestCell?.location)
            {
                ResetBattleCellSavedState(true);
                ResetLastActiveCells();
            }

            return closestCell;

        }

        private void ResetLastActiveCells()
        {
            if (_lastClosestCell != null)
            {
                _lastClosestCell.State = BattleCellState.Normal;
            }
            _lastClosestCell = null;
            // Clear previous highlighted cell
            if ((_lastHighlightCells?.Any()) ?? false)
            {
                foreach (var item in _lastHighlightCells.Where(item => item != _lastClosestCell))
                {
                    item.State = BattleCellState.Normal;
                }
            }
            _lastHighlightCells = null;
        }

        private void ResetBattleCellSavedState(bool isForceResetAll = false)
        {
            foreach (var item in
                     from item in battleCells
                     where item.State != BattleCellState.Normal
                     where isForceResetAll || _lastClosestCell != item
                     where isForceResetAll || _lastHighlightCells == null || !_lastHighlightCells.Contains(item)
                     select item)
            {
                item.State = BattleCellState.Normal;
            }
        }

        private List<RSPointString> GetCellInitDatas()
        {
            var result = new List<RSPointString>();

            var boxData = ("0,0;0,-1;" +
                           "1,0;1,-1;" +
                           "2,1;2,0;2,-1;" +
                           "3,0;3,-1;" +
                           "4,1;4,0;4,-1;" +
                           "5,0;5,-1;" +
                           "6,1;6,0;6,-1"
                ).Split(';');


            var aroundCellKeys = new List<string>() { "-20", "-10", "10", "20", "1-1", "-1-1" };
            var cellInfo = Common.cellInfoData.cells.First(x => x.id == "H-01");

            foreach (var data in boxData)
            {
                var arr = data.Split(',');
                var x = int.Parse(arr[0].Trim());
                var y = int.Parse(arr[1].Trim());


                for (var c = 0; c < 2; c++)
                {
                    if (c == 1)
                    {
                        if (x == 0) continue;
                        else x = -x;
                    }

                    CellInfo nextCellInfo = null;

                    var arroundCells = BattleCell.GetSurroundingCells(new RSPoint(x, y), battleCells);
                    while (nextCellInfo == null || nextCellInfo.id == "H-01")
                    {
                        nextCellInfo =
                            Common.cellInfoData.cells[Common.random.Next(0, Common.cellInfoData.cells.Length)];

                        if (nextCellInfo.id == "H-01") continue;

                        var lastCellKey = "";
                        foreach (var cellKey in aroundCellKeys)
                        {
                            if (lastCellKey == "")
                            {
                                lastCellKey = cellKey;
                                continue;
                            }

                            BattleCell aroundCell1 = null, aroundCell2 = null;
                            if (arroundCells.ContainsKey(cellKey)) aroundCell1 = arroundCells[cellKey];
                            if (arroundCells.ContainsKey(lastCellKey)) aroundCell2 = arroundCells[lastCellKey];

                            if (aroundCell1 != null && aroundCell2 != null &&
                                aroundCell1.Info.element == nextCellInfo.element &&
                                aroundCell2.Info.element == nextCellInfo.element)
                            {

                                nextCellInfo = null;
                                break;
                            }

                            lastCellKey = cellKey;
                        }
                    }

                    result.Add(new RSPointString() { location = new RSPoint(x, y), content = nextCellInfo.id });
                }
            }

            return result;
        }

        private void InitCells(List<RSPointString> cellData = null)
        {
            cellData ??= GetCellInitDatas();

            var cellInfo = Common.cellInfoData.cells.First(x => x.id == "H-01");

            foreach (var oneCellData in cellData)
            {
                var location = oneCellData.location;
                var nextCellInfo = Common.cellInfoData.cells.First(ci => ci.id == oneCellData.content);
                var realLocation = Mode is GameMode.Client or GameMode.Watcher
                    ? Helper.ReversePoint(location)
                    : location;
                var cell = Helper.createBattleCell(battleCell.gameObject, realLocation, cellInfo, _containerTf);
                cell.game01 = this;
                cell.CacheCell(nextCellInfo);
                battleCells.Add(cell);
                Logger.Info(cell.transform.localScale.ToString());
            }

            //cache all battleCell3
            var cell3ids = new List<string>() { "H-03", "H-07", "H-11", "H-13" };
            var locationUp = new List<RSPoint>()
            {
                new RSPoint(0, 0), new RSPoint(2, 0), new RSPoint(1, 0)
            };

            var locationDown = new List<RSPoint>()
            {
                new RSPoint(0, 0), new RSPoint(2, 0), new RSPoint(1, -1)
            };

            foreach (var item in cell3ids)
            {
                cellInfo = Common.cellInfoData.cells.First(x => x.id == item);

                for (var i = 0; i < 2; i++)
                {
                    var cellObj = Common.duplicateObject(battleCell3.gameObject, new Vector3(100.0f, 100.0f));
                    var bcTemp3 = cellObj.GetComponent<BattleCell3>();
                    bcTemp3.game01 = this;
                    bcTemp3.Locations = i == 0 ? locationUp : locationDown;
                    bcTemp3.CacheCell(cellInfo);
                    battleCell3s.Add(bcTemp3);
                    print(cellInfo.id + ", " + bcTemp3.cellInfo.element + " - " + bcTemp3.Locations[0] + ", " +
                          bcTemp3.Locations[1] + ", " + bcTemp3.Locations[2]);
                }
            }
        }

        [Obsolete]
        private void InitCards(
            List<Dictionary<string, string>> cardData,
            List<BattleCard> unusedPool,
            List<BattleCard> pool,
            bool isEnemyCard = false)
        {
            var cards = GenerateCards(cardData, false, isEnemyCard);
            unusedPool.AddRange(cards);
            pool.AddRange(cards);
            if (!isEnemyCard)
            {
                // gameHID.cardCounter = unusedPool.Count;
                GameHud.SetCardCounter(unusedPool.Count);
            }

        }

        private List<Dictionary<string, string>> GenerateCardDict(List<string> cardList)
        {
            var rs = new List<Dictionary<string, string>>();
            foreach (var item in Common.Shuffle(cardList))
            {
                var parts = item.Split("|");
                rs.Add(new Dictionary<string, string>
                {
                    { "uid", parts[^2] },
                    { "tid", parts[^1] },
                    { "id", item }
                });
            }

            return rs;
        }

        private List<BattleCard> GenerateCards(List<Dictionary<string, string>> cardData = null,
            bool loadCardsFromUnitOnly = false, bool isEnemyCard = false)
        {
            if (cardData != null) return GenerateCards(cardData, isEnemyCard);
            return GenerateCards(loadCardsFromUnitOnly, isEnemyCard);
        }

        private List<BattleCard> GenerateCards(List<Dictionary<string, string>> cardData = null,
            bool isEnemyCard = false)
        {
            if (cardData == null) return new List<BattleCard>();
            var result = new List<BattleCard>();

            for (var i = 0; i < cardData.Count; i++)
            {
                var obj = Common.duplicateObject(battleCard.gameObject, parent: _cardDeckTf);
                var cardItem = obj.GetComponent<BattleCard>();

                cardItem.game01 = this;
                cardItem.transform.position = new Vector3(100.0f, 100.0f);
                cardItem.isEnemyCard = isEnemyCard;

                var cardDataTemp = cardData[i];
                var card = new CardInfo
                {
                    terrainShard = Common.RuneInfoData.terrainShards.First(x => x.id == cardDataTemp["tid"].ToString()),
                    unitShard = Common.RuneInfoData.unitShards.First(x => x.id == cardDataTemp["uid"].ToString()),
                    id = cardDataTemp["id"].ToString()
                };

                cardItem.cardConfig = new CardConfig(card);
                cardItem.dragStartCallback = OnCardStartDrag;
                cardItem.dragMoveCallback = OnCardDragging;
                cardItem.dragEndedCallback = OnCardEndDrag;

                result.Add(cardItem);

                cardItem.Reload();
            }

            return result;
        }

        private List<BattleCard> GenerateCards(
            bool loadCardsFromUnitOnly = false,
            bool isEnemyCard = false
        )
        {
            var unitCards = new List<CardConfig>();
            var result = new List<BattleCard>();

            if (loadCardsFromUnitOnly)
            {
                var playerUnits = units.Where(x => !x.isEnemy);
                foreach (var item in playerUnits)
                {
                    if (item.UnitConfig?.cards != null)
                        unitCards.AddRange(item.UnitConfig.cards);
                }
            }
            else
            {
                unitCards.AddRange(Common.gameConfig.AccountCards);
            }

            //   Common.gameConfig.Owner.id == "RSK249" ||Common.gameConfig.Owner.id == "RSK230"
            // if (GameConfig.IsMe("RSK249")||GameConfig.IsMe("RSK230") )
            #region Demo add new 4 rune for every account
            /*if (ServerController.IsDevServer )
            {
                var id = Common.gameConfig.Owner.id;
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-75|HC-81")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-76|HC-82")));
                 unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-77|HC-83")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-78|HC-84")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-79|HC-85")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-79|HC-86")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-80|HC-87")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-81|HC-88")));
            }*/
           
            
            
            #endregion
                
                /*
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-68|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-69|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-70|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-71|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-72|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-73|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-74|HC-72")));

                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-74|HC-68")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-73|HC-69")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-70|HC-70")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-09|HC-71")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-09|HC-72")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-09|HC-73")));
                unitCards.Add(new CardConfig(CardInfo.init($"{id}|UC-09|HC-74")));*/
            


            for (var i = 0; i < unitCards.Count; i++)
            {
                var obj = Common.duplicateObject(battleCard.gameObject, parent: _cardDeckTf);
                var cardItem = obj.GetComponent<BattleCard>();

                cardItem.game01 = this;
                cardItem.transform.position = new Vector3(100.0f, 100.0f);
                cardItem.isEnemyCard = isEnemyCard;

                cardItem.cardConfig = unitCards[i];
                cardItem.dragStartCallback = OnCardStartDrag;
                cardItem.dragMoveCallback = OnCardDragging;
                cardItem.dragEndedCallback = OnCardEndDrag;

                if (Common.HasPossibility(50))
                    result.Insert(0, cardItem);
                else
                    result.Add(cardItem);

                cardItem.Reload();
            }

            return result;
        }

        /// <summary>
        /// Spawn enemies
        /// </summary>
        private IEnumerator ShowEnemies()
        {
            foreach (var item in units.Where(item => item.isEnemy))
            {
                ShowUnitOnCell(item, item.CurrentCell);
                yield return Helper.Delay(0.3f);
            }
        }

        private void PreShowAllies()
        {
            var playerCells = new List<BattleCell>();
            var selectedCells = (from item in units
                where !item.isEnemy
                where item.CurrentCell != null
                select item.CurrentCell);
            // Get all available cells that not included in selectedCells
            var availableCells = this.battleCells.Where(x => !selectedCells.Contains(x)).ToList();

            // 👇 Get random cells for player's units (if user not dragging enough units to the board)
            while (playerCells.Count < 3)
            {
                var item = availableCells[Common.random.Next(0, availableCells.Count)];
                if (item.location.X >= 0) continue;
                if (playerCells.Contains(item)) continue;
                playerCells.Add(item);
            }
            
            
            // ?? Assign cells to player's units
            foreach (var item in units.Where(item => !item.isEnemy))
            {
                // If unit is already on cell, skip
                if (item.CurrentCell != null)
                {
                    if (item.CurrentCell.Unit == null) item.CurrentCell.Unit = item;
                    continue;
                }

                // If cell has unit, skip
                if (playerCells[0].HasValidUnit) continue;

                item.CurrentCell = playerCells[0];
                playerCells[0].Unit = item;
                playerCells.RemoveAt(0);
            }
        }

        /// <summary>
        /// Spawn ally units
        /// </summary>
        /// <returns></returns>
        private IEnumerator ShowAllies()
        {
         if(Mode == GameMode.Playback){
            foreach(var item in units.Where(item => item.CurrentCell != null))
            {
                
                item.ApplyingStatusFxs.Clear();
            }
            }
            foreach (var item in units
                         .Where(item => !item.isEnemy)
                         .Where(item => item.CurrentCell != null))
            {
               
                ShowUnitOnCell(item, item.CurrentCell);
                item.CurrentCell.ResetPlain();
                yield return Helper.Delay(0.3f);
            }
        }


        // public void ShowUnitDetail(BattleUnit obj)
        // {
        //     if (IsGamePaused) return;
        //     if (gameHID.isShowingOption) return;
        //     if (draggingCard != null) return;
        //     if (_lastUnitDetail != null && _lastUnitDetail.unit == obj) return;
        //     obj.CurrentCell.State = obj.isEnemy ? BattleCellState.Target : BattleCellState.Active;
        //     var unitTemp = Common.duplicateObject(unitDetail.gameObject).GetComponent<UnitDetail>();
        //     unitTemp.show(obj, obj.transform.position);
        //     _lastUnitDetail = unitTemp;
        // }

        // public void HideUnitDetail()
        // {
        //     if (_lastUnitDetail == null) return;
        //     
        //     var rootObjects = new List<GameObject>();
        //     var scene = SceneManager.GetActiveScene();
        //     scene.GetRootGameObjects( rootObjects );
        //     
        //     var children = new List<GameObject>();
        //     for (var i = 0; i < rootObjects.Count; i++)
        //     { 
        //         var child = rootObjects[i];
        //         if (child.name.StartsWith("UnitDetail"))
        //         {
        //             children.Add(child);
        //         }
        //     }
        //     
        //     // destroy them
        //     children.ForEach(child =>
        //     {
        //         var lastUnitDetail = child.GetComponent<UnitDetail>();
        //         lastUnitDetail.dispose();
        //         lastUnitDetail.unit.CurrentCell.State = BattleCellState.Normal;
        //     });
        //     
        //     _lastUnitDetail = null;
        // }

        [Obsolete]
        private void CleanUpBeforeActionPhase()
        {
            MouseMgr.SetCursor(0);
            GameHud.HideUnitDetail();
            // HideAllCardDetail();
            GameHud.HideCardDetail();
            if (draggingCard != null)
            {
                draggingCard.ReturnToDeck();
                draggingCard = null;
                ResetBattleCellSavedState(true);
                StartCoroutine(StakeCard(false));
            }
            else
            {
                foreach (var item in
                         _showingCards.Where(item => item.State == BattleCardState.Hover))
                {
                    item.State = BattleCardState.Normal;
                }
            }
        }


        /// <summary>
        /// Xóa toàn bộ card đang show hiện tại
        /// </summary>
        private void CleanUpShowingCards(bool isMyCard = true)
        {
            if (isMyCard)
            {

                foreach (var item in _showingCards)
                {
                    item.gameObject.SetActive(false);
                }

                _usedCards.AddRange(_showingCards);
                _showingCards.Clear();
            }
            else
            {
                foreach (var item in _showingCards2)
                {
                    item.gameObject.SetActive(false);
                }

                _usedCards2.AddRange(_showingCards2);
                _showingCards2.Clear();
            }
        }

        /// <summary>
        /// Kiểm tra cell hiện tại có thể kết hợp với các cell khác tạo thành địa hình 3 hay không
        /// </summary>
        private ReturnSet CanMergeIntoBattleCell3(BattleCell cell)
        {
            var listLocation = new List<List<int>>
            {
                new List<int> { 0, 1, 3 },
                new List<int> { 0, 3, 5 },
                new List<int> { 0, 5, 7 },
                new List<int> { 0, 7, 9 },
                new List<int> { 0, 9, 11 },
                new List<int> { 0, 11, 1 }
            };

            var result = new List<List<BattleCell>>();

            foreach (var item in listLocation)
            {
                var aoeCells = BattleCell.GetAOECells(cell.location, item, battleCells);
                if (aoeCells.Count < 3) continue;


                var counter = aoeCells.Values.Count(x =>
                {
                    // If cell have BlackIron?
                    if (x.BlackIron != null) return false;

                    if (x.VirginIdol != null) return true;

                    return x.Element == cell.Element
                           && x.Info != null
                           && x.Info.id != "H-01"
                           && !x.HasValidUnit
                           && x.Cell3 == null
                           && !x.IsLocked
                           && x.Spirit == null
                           && !x.HasSpawnedObject
                           && x.DoubleEffectTurn == 0
                           && x.PreventApplyingCardTurn == 0;
                });

                if (counter < 3) continue;
                result.Add(aoeCells.Values.ToList());
            }

            return result.Count < 1
                ? new ReturnSet(false, null)
                : new ReturnSet(true, Common.PickFromList(result));
        }

        private List<List<BattleCell>> GetAvailableBattleCell3()
        {
            var result = new List<List<BattleCell>>();
            var usedCells = new List<BattleCell>();

            foreach (var cells in
                     from cell in battleCells
                     select CanMergeIntoBattleCell3(cell)
                     into rs
                     where rs.result
                     select (List<BattleCell>)rs.data
                     into cells
                     where !usedCells.Contains(cells[0])
                     where !usedCells.Contains(cells[1])
                     where !usedCells.Contains(cells[2])
                     select cells)
            {
                usedCells.AddRange(cells);
                result.Add(cells);
            }

            return result;
        }

        /// <summary>
        /// Merge các địa hình thành lv3 nếu có thể
        /// </summary>
        private IEnumerator MergeBattleCell3()
        {
            var data = GetAvailableBattleCell3();
            if (data.Count == 0) yield break;

            yield return MergeBattleCell3(data, true);
        }

        /// <summary>
        /// Merge các địa hình được chỉ định thành địa hình lv3
        /// </summary
        private IEnumerator MergeBattleCell3(List<List<BattleCell>> data, bool isLog)
        {
            var obj = Common.duplicateObject(astronomyTowerEffect);
            obj.transform.position = new Vector3(0, 0.34f);
            Common.SetSortingLayer(obj, "Popup");
            StartCoroutine(Helper.DelayCoroutine(3, () => { Destroy(obj); }));

            StartCoroutine(MergeValidBattleCells3(0.15f, data, isLog));
            yield return Common.ShakeCamera(0.25f, 0, 8);
            yield return Common.ShakeCamera(0.5f, 0, 10);
            yield return Common.ShakeCamera(0.5f, 0, 15);
            yield return Common.ShakeCamera(0.5f, 0, 10);
            yield return Common.ShakeCamera(0.25f, 0, 6);
            yield return Common.ShakeCamera(0.25f, 0, 4);
        }

        /// <summary>
        /// Triệu hồi địa hình 3 từ các địa hình nhỏ hơn
        /// </summary>
        private IEnumerator MergeValidBattleCells3(float delay, List<List<BattleCell>> data, bool isLog = false)
        {
            yield return Helper.Delay(delay);
            var cellIdElements = new Dictionary<ElementType, string>
            {
                { ElementType.Earth, "H-03" },
                { ElementType.Water, "H-07" },
                { ElementType.Fire, "H-11" },
                { ElementType.Wind, "H-13" }
            };

            var mergeData = new List<Dictionary<string, List<RSPoint>>>();

            foreach (var cells in data)
            {
                var cellLocation = GetBattleCellLocations(cells);
                var cellInfo = Common.cellInfoData.cells.First(x => x.id == cellIdElements[cells.First().Element]);
                var cellObj = Common.duplicateObject(battleCell3.gameObject, parent: _containerTf);
                var bctemp3 = cellObj.GetComponent<BattleCell3>();

                ActionLogger.Info(
                    $"[MERGE_CELL_3] {string.Join(",", cells.Select(c => c.location.ToString()))} -> {cellInfo.id}");
                FormTerrainLevel3(cellInfo.id, cellInfo.element);

                bctemp3.game01 = this;
                bctemp3.Locations = cellLocation;
                bctemp3.CacheCell(cellInfo);
                battleCell3s.Add(bctemp3);

                mergeData.Add(new Dictionary<string, List<RSPoint>> { { cellInfo.id, cellLocation } });

                //fix bug cell is over the cell3 when transforming
                var locData = Helper.GetCell3LocationData(cellLocation);
                var isCellUp = (bool)locData["isCellUp"];
                var center = (RSPoint)locData["center"];
                var layerName = "";
                foreach (var item in cells)
                {
                    switch (isCellUp)
                    {
                        case true when item.location.Equals(center):
                        case false when !item.location.Equals(center):
                            layerName = item.LayerName;
                            break;
                    }
                }

                foreach (var item in cells)
                {
                    item.SetSortingLayer(layerName ?? "");
                }

                yield return null;
                bctemp3.Transform(cellInfo);

                //validate blocks
                foreach (var item in cells)
                {
                    yield return item.TryDestroySpawnedObject(force: true);
                    foreach (var arItem in item.GetSurroundingUnits())
                    {
                        arItem.ValidateCellBlock();
                    }
                }

                StartCoroutine(HideUnusedCell(bctemp3, cells));
            }


            if (isLog) LogCellMerge(mergeData);
        }

        private List<RSPoint> GetBattleCellLocations(List<BattleCell> cells)
        {
            return cells.Select(item => item.location).ToList();
        }


    }

}