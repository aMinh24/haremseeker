using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Modals;
using Mobile.UI.Roguelike.Modals;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
 
namespace Game.Rougelike.UI
{
    public class RougelikeMapRenderer : MonoBehaviour
    {
        [SerializeField, ReadOnly] public RougelikeMapSceneController SceneController;
        [SerializeField] private RougelikeMapCell _cellTemplate;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _containerRTF;
        [SerializeField] private DraggableMap _draggableMap;

        [FormerlySerializedAs("_minHeight")]
        [Header("Config")] 
        [SerializeField, ReadOnly] private int _minRow = 8;
        [SerializeField, ReadOnly] private int _minColumn = 17;
        [SerializeField, ReadOnly] private bool _shouldShowLighting = true;

        [Header("Modals")]
        [SerializeField] private GameObject _bonfireModalTemplate;
        [SerializeField] private GameObject _lootModalTemplate;
        [SerializeField] private GameObject _treasureModalTemplate;
        [SerializeField] private GameObject _shopModalTemplate;
        [SerializeField] private GameObject _quizModalTemplate;
        [SerializeField] private GameObject _battleModalTemplate;
        [SerializeField] private GameObject _gateModalTemplate;
        [SerializeField] private GameObject _trapModalTemplate;

        private MapData _miniMapCellMapData;
        private Vector2 _cellSize;
        private bool _loaded = false;
        private readonly Dictionary<MapPos, RougelikeMapCell> _cells = new Dictionary<MapPos, RougelikeMapCell>();
        public event Action<MapPos, MapPos> OnNewMapRequested = null;
        public bool IsPreloaded { get; private set; } = false;


        public MapData MiniMapCellMapData
        {
            get => _miniMapCellMapData;
            set
            {
                Logger.Info(JsonConvert.SerializeObject(value));
                _miniMapCellMapData = value;
                ClearCells();
                Render();
            }
        }
        
        [Button]
        public async void GetTrap(string trapId)
        {
            if (string.IsNullOrEmpty(trapId))
            {
                ModalController.Instance?.ShowAlert("No trap id found!");
                return;
            }
            Common.gameConfig.Rougelike.PlayerData.applyingTraps.Add(trapId);
            await Common.gameConfig.Rougelike.ProcessTrap(trapId);
            
            // ModalController.Instance?.ShowAlert("Uida", $"Its a trap! ({trapId})");
            ModalController.Instance?.OpenModal(_trapModalTemplate, modal =>
            {
                modal.GetComponent<RougelikeTrapModal>().ItemId = trapId;
            });
        }

        [Button()]
        public void ToggleLighting()
        {
            _shouldShowLighting = !_shouldShowLighting;
            UpdateLighting(!_shouldShowLighting, _shouldShowLighting);
        }

        private void Awake()
        {
            if (_canvas == null) _canvas = GetComponentInChildren<Canvas>();
            if (_draggableMap == null) _draggableMap = GetComponentInChildren<DraggableMap>();
        }

        private IEnumerator Start()
        {
            // Pre-load all cells
            // var loadedBlocks = new List<string>();
            // foreach (var cellImgs in GameConfig.RougelikeMapBlockNamesByTypes.Values)
            // {
            //     foreach (var src in cellImgs)
            //     {
            //         loadedBlocks.Add(src);
            //         StartCoroutine(Common.RenderRougelikeBlock(src, cb: () =>
            //         {
            //             loadedBlocks.Remove(src);
            //         }));
            //     }
            // }
            //
            // yield return new WaitUntil(() => loadedBlocks.Count < 1);
            IsPreloaded = true;
            yield return null;
        }

        private void UpdateCellData()
        {
            foreach (var s in _miniMapCellMapData.cells)
            {
                
                var cell = _cells.GetValueOrDefault(s.Key);
                if (cell == null) continue;

                cell.Data = s.Value;
            }
        }

        private void UpdateLighting(bool forceShowLighting = false, bool shouldHideAllCell = false)
        {
            if (forceShowLighting)
            {
                foreach (var c in _cells.Values)
                {
                    c.LightingLevel = MapCellLightingLevel.Full;
                }
                return;
            }

            if (shouldHideAllCell)
            {
                foreach (var c in _cells.Values)
                {
                    c.LightingLevel = MapCellLightingLevel.None;
                }
            }
            foreach (var s in _miniMapCellMapData.lighting)
            {
                var cell = _cells.GetValueOrDefault(s.Key);
                if (cell == null) continue;

                cell.LightingLevel = _shouldShowLighting ? s.Value : MapCellLightingLevel.Full;
            }
        }

        private void ClearCells()
        {
            foreach (var cell in _cells.Values)
            {
                Destroy(cell.gameObject);
            }
            _cells.Clear();
        }

        private void Render()
        {
            
            // Get cell size
            _cellSize = _containerRTF.GetComponent<GridLayoutGroup>().cellSize;

            _containerRTF.sizeDelta = new Vector2(
                _cellSize.x * _miniMapCellMapData.size.column + 1, 
                _cellSize.y * _miniMapCellMapData.size.row + 1);
            _containerRTF.anchoredPosition = new Vector2(
                _containerRTF.anchoredPosition.x, 
                _containerRTF.anchoredPosition.x + (-1 * _cellSize.y * _miniMapCellMapData.size.row));

            // Render cells
            for (var i = 0; i < _miniMapCellMapData.size.row; i++)
            {
                for (var j = 0; j < _miniMapCellMapData.size.column; j++)
                {
                    var cell = InitCell(j, i);
                    if (cell.Data.type == MapCellType.Obstacle)
                    {
                        ExpandCell(cell);
                    }
                }
            }
            // Render shadow
            UpdateLighting();
            if (!_loaded) _draggableMap.UpdateOriginPos();
            else _draggableMap.Reset();

            Common.gameConfig.Rougelike.OnMapProgressChanged -= HandleOnMapProgressChanged;
            Common.gameConfig.Rougelike.OnMapProgressChanged += HandleOnMapProgressChanged;

            _loaded = true;
        }

        public void ContinueStory()
        {
            if (RougelikeController.IsInStory)
            {
                ModalController.Instance?.OpenModal(
                    _quizModalTemplate);
            }
        }

        private void OnDestroy()
        {
            Common.gameConfig.Rougelike.OnMapProgressChanged -= HandleOnMapProgressChanged;

        }

        private RougelikeMapCell InitCell(int x, int y, MapCellData data = null)
        {
            var cellPos = new MapPos() { x = x, y = y };
            if (_cells.ContainsKey(cellPos)) return null;
                
            var cell = Instantiate(_cellTemplate, _containerRTF.transform);
            cell.gameObject.name = $"{x}_{y}";
            cell.gameObject.SetActive(true);
            cell.OnSelected = ProcessNode;
            cell.Pos = cellPos;
            var assigningData = data ??
                                _miniMapCellMapData.cells.GetValueOrDefault(cellPos) ??
                                new MapCellData()
                                {
                                    type = MapCellType.Obstacle,
                                };
            assigningData.id = Common.gameConfig.Rougelike.GetCellId(cellPos);
            cell.Data = assigningData;
            cell.LightingLevel = MapCellLightingLevel.None;
            _cells.Add(cellPos, cell);
            
            return cell;
        }

        private void ExpandCell(RougelikeMapCell cell)
        {
            var lastCellPosByObstacleTypes = new Dictionary<MapTerrainCellType, MapPos>()
            {
                {MapTerrainCellType.Size1x1, cell.Pos},
                {MapTerrainCellType.Size1x2, new MapPos() {x = cell.Pos.x, y = cell.Pos.y + 1}},
                {MapTerrainCellType.Size2x1, new MapPos() {x = cell.Pos.x + 1, y = cell.Pos.y}},
                {MapTerrainCellType.Size2x2, new MapPos() {x = cell.Pos.x + 1, y = cell.Pos.y + 1}},
            };
            var lastCellPos = lastCellPosByObstacleTypes.GetValueOrDefault(
                cell.Data?.obstacleData?.type ?? MapTerrainCellType.Size1x1);
            // Expand x axis 
            for (var i = cell.Pos.x; i < lastCellPos.x; i++)
            {
                var expandedCell = InitCell(i, cell.Pos.y, cell.Data);
                if (expandedCell == null) continue;
                expandedCell.Data.obstacleData.linkedPos = cell.Pos;
            }
            // Expand y axis 
            for (var i = cell.Pos.y + 1; i < lastCellPos.y; i++)
            {
                var expandedCell = InitCell(cell.Pos.x, i, cell.Data);
                if (expandedCell == null) continue;
                expandedCell.Data.obstacleData.linkedPos = cell.Pos;
            }
        }
        
        private void HandleOnMapProgressChanged()
        {
            // Logger.Info("Map progress changed, re-rendering");
            UpdateCellData();
            UpdateLighting();
        }

        public void SnapToPos(MapPos pos = null)
        {
            pos ??= Common.gameConfig.Rougelike.GetMapFirstEnteredCellPos();
            var isTop = pos.y <=
                        Common.gameConfig.Rougelike.CurrentMap.size.row / 2;
            var isLeft = pos.x <=
                         Common.gameConfig.Rougelike.CurrentMap.size.column / 2;

            Logger.Info($"{pos.x} | {Common.gameConfig.Rougelike.CurrentMap.size.column / 2}");
            var snapDir = isTop switch
            {
                true when isLeft => DraggableMap.SnapDirection.TopLeft,
                true when !isLeft => DraggableMap.SnapDirection.TopRight,
                false when isLeft => DraggableMap.SnapDirection.BotLeft,
                false when !isLeft => DraggableMap.SnapDirection.BotRight,
                _ => DraggableMap.SnapDirection.TopLeft
            };
            _draggableMap.Snap(snapDir);
        }

        private async Task<bool> ProcessNode(MapPos pos, MapCellData data)
        {
            if (RougelikeController.IsProcessing) return false;
            if (!Common.gameConfig.Rougelike.IsEnlightened(pos)) return false;
            if (Common.gameConfig.Rougelike.IsEntered(pos, true,  cellData: data) && !data.canReEnter)
            {
                Logger.InvalidInfo("Can process?", $"can re-enter = {data.canReEnter}");
                return false;
            }
            Logger.ValidInfo("Can process?");
            
            RougelikeController.IsProcessing = true;
            try
            {
                await Common.gameConfig.Rougelike.EnterNode(pos);
                switch (data.type)  
                {
                    case MapCellType.EngageNode:
                    {
                        await ProcessEngageNode(pos, data.engageData);
                        break;
                    }
                    case MapCellType.EventNode:
                    {
                        await ProcessEventNode(pos, data.eventData);
                        break;
                    }
                    case MapCellType.Path:
                    {
                        if (!RougelikeController.HasTorch)
                        {
                            ModalController.Instance?.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.RougelikeNoTourch.Text());
                            break;
                        }
                        if (!await Common.gameConfig.Rougelike.Enlighten(pos, shouldUseTorch: true)) break;
                        break;
                    }
                    case MapCellType.EntranceNode:
                    {
                        await Common.gameConfig.Rougelike.Enlighten(pos, shouldValidate: false);
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
            RougelikeController.IsProcessing = false;
            return true;
        }

        private async Task<bool> ProcessEngageNode(MapPos pos, MapEngageNodeData data) 
        {
            switch (data.type)
            {
                case MapEngageCellType.Enemy:
                case MapEngageCellType.Boss:
                {
                    ProcessBattleNode(pos, data);
                    break;
                }
                case MapEngageCellType.Loot:
                {
                    ProcessLootNode(pos, data);
                    break;
                }
                case MapEngageCellType.Trap:
                {
                    ProcessTrapNode(pos, data);
                    break;
                }
                case MapEngageCellType.Gate:
                {
                    ProcessGateNode(pos, data);
                    break;
                    
                }
            }

            return true;
        }

        private async Task<bool> ProcessEventNode(MapPos pos, MapEventNodeData data)
        {
            var shouldEnter = true;
            switch (data.type)
            {
                case MapEventCellType.Bonfire:
                {
                    await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.SymbolsOfProtection, UsageType.OnTrigger);
                    await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.SancitifyingLamp,
                        UsageType.OnTrigger);
                    ProcessBonfireNode();
                    break;
                }
                case MapEventCellType.Shop:
                {
                    await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.EternityStatutte, UsageType.OnTrigger);
                    ProcessShopNode();
                    break;
                }
                case MapEventCellType.Story:
                {
                    shouldEnter = false;
                    await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.AzureSphere, UsageType.OnTrigger);
                    var rr23 = await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.LuckyCube, UsageType.OnTrigger);
                    if (rr23.data is true)
                    {
                        if (!await ProcessTreasureNode()) return false;
                        break;
                    }

                    ProcessStoryNode();
                    break;
                } 
                case MapEventCellType.Treasure:
                {
                    if (!await ProcessTreasureNode())
                    {
                        return false;
                    }
                    break;
                }
            }
            if (shouldEnter) await Common.gameConfig.Rougelike.Enlighten(pos, shouldValidate: false, shouldEnlightenAdjacentCells: false);
            return true;
        }
        
        private async Task<bool> ProcessTreasureNode()
        {
            var itemIds = await Common.gameConfig.Rougelike.GetTreasureRelics();
            StartCoroutine(IE_ShowTreasureRelics(itemIds));
            

            await Common.gameConfig.Rougelike.LeaveNode();
            return true;
        }

        private IEnumerator IE_ShowTreasureRelics(List<string> itemIds)
        {
            foreach (var itemId in itemIds)
            {
                var claimed = false;
                ModalController.Instance?.OpenModal(
                    _treasureModalTemplate,
                    null, 
                    modal =>
                    {
                        var controller = modal.GetComponent<RougelikeTreasureModal>();
                        controller.ItemId = itemId;
                        controller.OnClaimed += () =>
                        {
                            claimed = true;
                        };
                    });
                yield return new WaitUntil(() => claimed);
            }
        }

        private void ProcessStoryNode()
        {
            ModalController.Instance?.OpenModal(
                _quizModalTemplate);
        }

        private void ProcessShopNode()
        {
            ModalController.Instance?.OpenModal(
                _shopModalTemplate);
        }

        private void ProcessBonfireNode()
        {
            ModalController.Instance?.OpenModal(_bonfireModalTemplate);

        }

        private void ProcessGateNode(MapPos pos, MapEngageNodeData data)
        {
            if (!Common.gameConfig.Rougelike.IsEntered(pos, true))
            {
                ModalController.Instance?.OpenModal(_gateModalTemplate, 
                    onBeforeModalSpawn: modal =>
                    {
                        if (SceneController.IsMobile)
                        {
                            modal.GetComponent<Mobile_RoguelikeGateModal>().ItemId = data.gateId;
                        }
                        else
                        {
                            modal.GetComponent<RougelikeGateModal>().ItemId = data.gateId;
                        }
                    });
                return;
            }

            Logger.Info("Enter gate", JsonConvert.SerializeObject(data));
            OnNewMapRequested?.Invoke(data.gateDestinationMapPos, data.gateDestinationCellPos);
        }

        private async void ProcessTrapNode(MapPos pos, MapEngageNodeData data)
        {
            var trapId = await Common.gameConfig.Rougelike.GetTrap();
            await Common.gameConfig.Rougelike.ClaimTrap(trapId, false);
            Common.gameConfig.Rougelike.Enter(pos, force: true, shouldEnterSpecialNode: true);
            await Common.gameConfig.Rougelike.Enlighten(pos, shouldValidate: false);
                    
            // ModalController.Instance?.ShowAlert("Uida", $"Its a trap! ({trapId})");
            ModalController.Instance?.OpenModal(_trapModalTemplate, modal =>
            {
                if (SceneController.IsMobile)
                {
                    modal.GetComponent<Mobile_RoguelikeTrapModal>().ItemId = trapId;
                }
                else
                {
                    modal.GetComponent<RougelikeTrapModal>().ItemId = trapId;
                }
            });
        }

        private async void ProcessLootNode(MapPos pos, MapEngageNodeData data)
        {
            var rs = await Common.gameConfig.Rougelike.GetLoot(false);
            await Common.gameConfig.Rougelike.Enlighten(pos, shouldValidate: false);
                    
            ModalController.Instance?.OpenModal(
                _lootModalTemplate, 
                null,
                modal =>
                {
                    var controller = modal.GetComponent<RougelikeLootModal>();
                    controller.Data = rs;
                });
        }

        private async void ProcessBattleNode(MapPos pos, MapEngageNodeData data)
        {
            if (!Common.gameConfig.Rougelike.IsEntered(pos, true))
            {
                        
                // Skip battle if using potion
                if ((await Common.gameConfig.Rougelike.ProcessPotion(RougelikePotions.SmokeBomb,
                        UsageType.OnTrigger, true)).result) return;
                float scaleScreen = 1f;
                if (SceneController.IsMobile)
                {
                    if (Common.IsTablet)
                    {
                        scaleScreen = 1f;
                    }
                    else
                    {
                        scaleScreen = 0.88f;
                    }
                }

                ModalController.Instance?.OpenModal(
                    _battleModalTemplate,
                    null,
                    async modal =>
                    {
                        Logger.Info("Init battle", JsonConvert.SerializeObject(data.units));
                        if (SceneController.IsMobile)
                        {
                            if (Common.IsTablet)
                            {
                              
                                var controller = modal.GetComponent<Tablet_RoguelikeBattleModal>();
                                controller.EnemiesInitInfo = await Common.gameConfig.Rougelike.GetBattleEnemies();
                                foreach (var unitInitData in controller.EnemiesInitInfo)
                                {
                                    unitInitData.customHp = null;
                                }
                                controller.BossInitData = data.boss;
                                if (controller.BossInitData?.customHp != null) controller.BossInitData.customHp = null;
                                
                                controller.InitBattle();
                            }
                            else
                            {
                               
                                var controller = modal.GetComponent<Tablet_RoguelikeBattleModal>();
                               
                                controller.EnemiesInitInfo = await Common.gameConfig.Rougelike.GetBattleEnemies();
                                foreach (var unitInitData in controller.EnemiesInitInfo)
                                {
                                    unitInitData.customHp = null;
                                }
                                controller.BossInitData = data.boss;
                                if (controller.BossInitData?.customHp != null) controller.BossInitData.customHp = null;
                                
                                controller.InitBattle();
                              
                                Debug.Log("Scale Modal Mobile Battle :"+ modal.GetComponent<RectTransform>().localScale.x);
                            }
                        }
                        else
                        {
                 
                            var controller = modal.GetComponent<RougelikeBattleInitModal>();
                            controller.EnemiesInitInfo = await Common.gameConfig.Rougelike.GetBattleEnemies();
                            foreach (var unitInitData in controller.EnemiesInitInfo)
                            {
                                unitInitData.customHp = null;
                            }
                            controller.BossInitData = data.boss;
                            if (controller.BossInitData?.customHp != null) controller.BossInitData.customHp = null;
                                
                            controller.InitBattle();
                        }
                    
                    }, showPopupAnimation: false,scale:scaleScreen);
                return;
            }
            OnNewMapRequested?.Invoke(data.gateDestinationMapPos, data.gateDestinationCellPos);
        }
    }
    
    
    
   
}