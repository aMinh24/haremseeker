using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Rougelike.UI
{

    
    [Serializable]
    public class RougelikeMapCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField, ReadOnly] private string id = null;
        [SerializeField, ReadOnly] private MapCellData _data;

        [Header("Node objects")] 
        [SerializeField] private Transform _objWrapperTf;
        [SerializeField] private Image _objImg;
        [SerializeField, ReadOnly] private GameObject _obj;
        [SerializeField, ReadOnly] private string objPrefabType = null;
        [SerializeField, ReadOnly] private float _objScale = 130;
        [SerializeField] private bool _shouldShowNodeColor;

        [SerializeField] private Sprite _objBonfire;
        [SerializeField] private Sprite _objEvent;
        [SerializeField] private Sprite _objLocker;
        [SerializeField] private Sprite _objPortal;
        [SerializeField] private Sprite _objShop;
        [SerializeField] private Sprite _objTreasure;
        [SerializeField] private Sprite _objLoot;
        
        [Header("Node spine")]
        [SerializeField] private SkeletonGraphic _unitSG;
        [SerializeField] private Canvas _unitSGCanvas; 

        [FormerlySerializedAs("_icon")] 
        [Header("Node bubble icon")] 
        [SerializeField] private Image _iconImg;
        [SerializeField] private Transform _iconFloatingWrapperTf;
        [SerializeField] private float _iconFloatingOffset = 0.5f;

        [SerializeField] private Canvas _iconCanvas;
        [SerializeField] private Sprite _iconAlert;
        [SerializeField] private Sprite _iconBattle;

        [Header("Node layers")] 
        [SerializeField] private Button _btn;
        [FormerlySerializedAs("_img")] [SerializeField] private Image _plate;
        [SerializeField] private SpriteRenderer _obstacleRenderer;
        [SerializeField] private Image _darkOverlay;
        [SerializeField] private Canvas _darkOverlayCanvas;
        [SerializeField] private Image _plateParticle;
        [SerializeField] private Image _floatingObjImg;
        [SerializeField] private Canvas _floatingObjCanvas;
        [SerializeField] private Transform _clickFxWrapper;
        private SortingGroup _objLayer = null;

        [Header("Object position")] 
        [SerializeField] private Vector2 _pos1x1 = new Vector2();
        [SerializeField] private Vector2 _pos1x2 = new Vector2();
        [SerializeField] private Vector2 _pos2x1 = new Vector2();
        [SerializeField] private Vector2 _pos2x2 = new Vector2();

        [Header("Special object position")] [SerializeField]
        private Vector2 _bossPlate = new Vector2();
        [SerializeField] private float _bossPlateScale = 1;
        [SerializeField] private Vector2 _bossSpineOffset = new Vector2();
        
        [Header("others")]
        [SerializeField] private Material _grayscaleMaterial;

        private MapPos _pos;
        public Func<MapPos, MapCellData, Task<bool>> OnSelected = null;

        private MapCellLightingLevel _lightingLevel;
        public MapCellLightingLevel LightingLevel
        {
            get => _lightingLevel;
            set
            {
                _lightingLevel = value;
                var overlayColor = new Color(
                    _darkOverlay.color.r,
                    _darkOverlay.color.g,
                    _darkOverlay.color.b
                );
                var shouldPreventClick = false;
                var shouldAnimateSpine = false;
                var shouldShowFloatingObj = false;
                var shouldShowIcon = false;
                switch (value)
                {
                    case MapCellLightingLevel.Half:
                    {
                        shouldShowFloatingObj = true;
                        _shouldShowFxOnClick = true;
                        overlayColor.a = 0.5f;
                        break;
                    }
                    case MapCellLightingLevel.Full:
                    {
                        overlayColor.a = 0;
                        shouldAnimateSpine = true;
                        shouldPreventClick = true;
                        shouldShowIcon = true;
                        
                        if (_data != null && _data.type == MapCellType.EngageNode &&
                            _data.engageData?.type is MapEngageCellType.Boss or MapEngageCellType.Enemy &&
                            _unitSGCanvas != null)
                        {
                            _unitSGCanvas.sortingOrder += 2;
                        }
                        break;
                    }
                    case MapCellLightingLevel.None:
                    {
                        overlayColor.a = 1;
                        shouldPreventClick = true;
                        break;
                    }
                }

                // Refresh spine states
                ToggleSpinePlayingState(_hasSpine && shouldAnimateSpine);
                _unitSG.gameObject.SetActive(_hasSpine && shouldAnimateSpine && !_isEntered); 
                _iconImg.gameObject.SetActive(_hasIcon && shouldShowIcon && !_isEntered);
                
                if (Common.gameConfig.Rougelike.CanInteract(_data))
                {
                    shouldPreventClick = _isEntered;
                }

                _darkOverlay.raycastTarget = shouldPreventClick;
                _darkOverlay.color = overlayColor;
            }
        }

        [Header("[TESTING]")]
        [SerializeField, ReadOnly]private bool _rendered = false;
        [SerializeField, ReadOnly]private bool _hasObj = false;
        [SerializeField, ReadOnly]private bool _hasIcon = false;
        [SerializeField, ReadOnly] private bool _shouldShowFxOnClick = false;
        [SerializeField, ReadOnly]private bool _isEntered = false;
        [SerializeField, ReadOnly]private bool _hasSpine = false;
        [SerializeField, ReadOnly]private bool _hasFloatingObj = false;
        [SerializeField] private float _height = 1f;
        
        public MapPos Pos
        {
            get => _pos;
            set => _pos = value;
        }
        public MapCellData Data
        {
            get => _data;
            set
            {
                _data = value;
                _isEntered = _isEntered || Common.gameConfig.Rougelike.IsEntered(_pos,  true, _data);
                if (string.IsNullOrEmpty(id))
                {
                    id = _data.id;
                }
                
                Render(_rendered);
                if (!_rendered)
                {
                    _rendered = true;
                }
            }
        }

        public void Render(bool isReRendering = false)
        {
            if (id != _data.id) return;
            var shouldShowObj = !_isEntered;
            var shouldFadeObj = false;
            var icon = _iconAlert;
            var shouldShowSpine = false;
            var plateColor = Color.white;
            string newObjPrefabType = null;

            if (!isReRendering)
            {
                // Setting layers
                _obstacleRenderer ??= GetComponentInChildren<SpriteRenderer>();
                _obstacleRenderer.sortingOrder = 1 + _pos.y * 2 + _pos.x;
                _darkOverlayCanvas ??= _darkOverlay.GetComponent<Canvas>();
                _darkOverlayCanvas.sortingOrder = 3 + _pos.y * 2 + _pos.x;
                _unitSGCanvas ??= _unitSG.GetComponentInChildren<Canvas>();
                _unitSGCanvas.sortingOrder = _pos.y * 2 + _pos.x;
                _iconCanvas ??= _iconImg.GetComponentInChildren<Canvas>();
                _iconCanvas.sortingOrder = 4 + _pos.y * 2 + _pos.x;
                _floatingObjCanvas ??= _floatingObjImg.GetComponentInChildren<Canvas>();
                _floatingObjCanvas.sortingOrder = 4 + _pos.y * 2 + _pos.x;
                _objLayer ??= _objImg.GetComponent<SortingGroup>();
                _objLayer.sortingOrder = 1 + _pos.y + _pos.x;
                
                // Hide floating object on load
                _floatingObjImg.gameObject.SetActive(false);

                // Render plate
                _plate ??= GetComponentInChildren<Image>();
                var plateName = (_data?.isUncommonPlateAsset ?? false
                    ? Common.gameConfig.Rougelike.CurrentMapAsset.plate.uncommon
                    : Common.gameConfig.Rougelike.CurrentMapAsset.plate.common).ElementAtOrDefault(_data!.plateAssetIndex);
                 StartCoroutine(Common.RenderRoguelikeBlock(string.Join("/", new List<string>()
                 {
                     Common.gameConfig.Rougelike.CurrentMapAsset.rootPath,
                     Common.gameConfig.Rougelike.CurrentMapAsset.customPlatePath != null
                         ? Common.gameConfig.Rougelike.CurrentMapAsset.customPlatePath
                         : GameConfig.Roguelike.DEFAULT_PLATE_PATH,
                     plateName
                 }), _plate));
                 
                 // Render plate particle
                 var plateParticleName = (_data?.isUncommonAsset ?? false
                     ? Common.gameConfig.Rougelike.CurrentMapAsset.particle?.uncommon
                     : Common.gameConfig.Rougelike.CurrentMapAsset.particle?.common)?.ElementAtOrDefault(_data!.assetIndex);
                 var shouldRenderParticle = !string.IsNullOrEmpty(plateParticleName);
                 _plateParticle.gameObject.SetActive(shouldRenderParticle);
                 if (shouldRenderParticle)
                 {
                     StartCoroutine(Common.RenderRoguelikeBlock(string.Join("/", new List<string>()
                     {
                         Common.gameConfig.Rougelike.CurrentMapAsset.rootPath,
                         Common.gameConfig.Rougelike.CurrentMapAsset.customParticlePath != null
                             ? Common.gameConfig.Rougelike.CurrentMapAsset.customParticlePath
                             : GameConfig.Roguelike.DEFAULT_PARTICLE_PATH,
                         plateParticleName
                     }), _plateParticle));
                 }
            }
            switch (_data?.type)
            {
                case MapCellType.Path:
                {
                    // _plate.color = Color.cyan;
                    _hasFloatingObj = true;
                    break;
                }
                case MapCellType.Wall:
                {
                    _obstacleRenderer.transform.localPosition = _pos1x1;
                    string blockName = Common.gameConfig.Rougelike.CurrentMapAsset.wall.custom
                        ?.GetValueOrDefault(_data.customAssetType)
                        ?.ElementAtOrDefault(_data.assetIndex);
                    if (string.IsNullOrEmpty(blockName))
                    {
                        blockName = (_data?.isUncommonAsset ?? false
                            ? Common.gameConfig.Rougelike.CurrentMapAsset.wall?.uncommon
                            : Common.gameConfig.Rougelike.CurrentMapAsset.wall?.common)?.ElementAtOrDefault(_data!.assetIndex);
                    }
                    if (!isReRendering && !string.IsNullOrEmpty(blockName)) 
                        StartCoroutine(Common.RenderRoguelikeBlock(string.Join("/", new List<string>()
                        {
                            Common.gameConfig.Rougelike.CurrentMapAsset.rootPath,
                            Common.gameConfig.Rougelike.CurrentMapAsset.customWallPath != null
                                ? Common.gameConfig.Rougelike.CurrentMapAsset.customWallPath
                                : GameConfig.Roguelike.DEFAULT_WALL_PATH,
                            blockName
                        }), _obstacleRenderer));
                    _btn.interactable = false;
                    // _img.color = Color.blue;
                    break;
                }
                case MapCellType.EventNode
                    when _data.eventData?.type == MapEventCellType.Bonfire:
                {
                    plateColor= Color.yellow;
                    _hasIcon = true;
                    _hasObj = true;
                    _objImg.sprite = _objBonfire;
                    newObjPrefabType = "bonfire";
                    shouldFadeObj = true;
                    break;
                }
                case MapCellType.EventNode
                    when _data.eventData?.type == MapEventCellType.Treasure:
                {
                    plateColor= Color.yellow;
                    _hasIcon = true;
                    newObjPrefabType = "treasure";
                    _objImg.sprite = _objTreasure;
                    _hasObj = true;
                    shouldFadeObj = true;
                    break;
                }
                case MapCellType.EventNode
                    when _data.eventData?.type == MapEventCellType.Shop:
                {
                    plateColor= Color.yellow;
                    _hasIcon = true;
                    newObjPrefabType = "shop";
                    _objImg.sprite = _objShop;
                    shouldFadeObj = true;
                    
                    _hasObj = true;
                    Logger.Info("validate cell", Common.gameConfig.Rougelike.IsEntered(_pos, true, _data).ToString());
                    Logger.ConditionalInfo("Should show object", isTrue: _hasObj && !_isEntered);
                    break;
                }
                case MapCellType.EventNode 
                    when _data.eventData?.type == MapEventCellType.Story:
                {
                    plateColor = Color.yellow;
                    _hasIcon = true;
                    newObjPrefabType = "story";
                    _objImg.sprite = _objEvent;
                    _hasObj = true;
                    shouldFadeObj = true;
                    break;
                }
                case MapCellType.EventNode:
                {
                    plateColor = Color.yellow;
                    break;
                }
                case MapCellType.EngageNode 
                    when _data.engageData?.type == MapEngageCellType.Loot:
                {
                    plateColor = Color.green;
                    _objImg.sprite = _objLoot;
                    _hasIcon = true;
                    _hasObj = true;
                    shouldFadeObj = true;
                    break;
                }
                case MapCellType.EngageNode 
                    when _data.engageData?.type == MapEngageCellType.Trap:
                {
                    _hasFloatingObj = true;
                    plateColor = Color.magenta;
                    break;
                }
                case MapCellType.EntranceNode:
                {
                    var color = Color.cyan;
                    color.a = 0.2f;
                    plateColor =color;
                    break;
                }
                case MapCellType.EngageNode 
                    when _data.engageData?.type == MapEngageCellType.Gate:
                {
                    plateColor = Color.red;
                    shouldShowObj = true;
                    newObjPrefabType = _isEntered ? "gate_unlocked" : "gate_locked";
                    _objImg.sprite = _isEntered
                        ? _objPortal
                        : _objLocker;
                    _hasObj = true;
                    break;
                }
                case MapCellType.EngageNode
                    when _data.engageData?.type is MapEngageCellType.Boss or MapEngageCellType.Enemy:
                {

                    if (isReRendering)
                    {
                        break;
                    }
                    
                    _hasIcon = true;
                    icon = _iconBattle;
                    plateColor = Color.red;
                    _hasSpine = true;
                    if (!_isEntered)
                    {
                        var standingUnitId = _data.engageData?.boss?.id 
                                             ?? _data.engageData?.generatedUnits?.FirstOrDefault()?.id 
                                             ?? _data.engageData?.standingUnitId;
                        if (!string.IsNullOrEmpty(standingUnitId))
                        {
                            RenderEnemySpine(standingUnitId);
                        }
                    }
                    break;
                }
                case MapCellType.Obstacle:
                {
                    if (isReRendering) break;
                    if (_data.obstacleData?.linkedPos != null || _data.obstacleData?.type == null)
                    {
                        break;
                    }

                    var obstacleType = _data.obstacleData?.type ?? MapTerrainCellType.Size1x1;
                    string defaultPath = null;
                    MapBlockAssetData mapBlockAssetData = null;
                    switch (obstacleType)
                    {
                        case (MapTerrainCellType.Size1x1):
                        {
                            mapBlockAssetData = Common.gameConfig.Rougelike.CurrentMapAsset.b1x1;
                            defaultPath =
                                Common.gameConfig.Rougelike.CurrentMapAsset.custom1x1Path != null
                                    ? Common.gameConfig.Rougelike.CurrentMapAsset.custom1x1Path
                                    : GameConfig.Roguelike.DEFAULT_1X1_PATH;
                            _obstacleRenderer.transform.localPosition = _pos1x1;
                            break;
                        }
                        case (MapTerrainCellType.Size1x2):
                        {
                            mapBlockAssetData = Common.gameConfig.Rougelike.CurrentMapAsset.b1x2;
                            defaultPath =
                                Common.gameConfig.Rougelike.CurrentMapAsset.custom1x2Path != null
                                    ? Common.gameConfig.Rougelike.CurrentMapAsset.custom1x2Path
                                    : GameConfig.Roguelike.DEFAULT_1X2_PATH;
                            _obstacleRenderer.transform.localPosition = _pos1x2;
                            break;
                        }
                        case (MapTerrainCellType.Size2x1):
                        {
                            mapBlockAssetData = Common.gameConfig.Rougelike.CurrentMapAsset.b2x1;
                            defaultPath =
                                Common.gameConfig.Rougelike.CurrentMapAsset.custom2x1Path != null
                                    ? Common.gameConfig.Rougelike.CurrentMapAsset.custom2x1Path
                                    : GameConfig.Roguelike.DEFAULT_2X1_PATH;
                            _obstacleRenderer.transform.localPosition = _pos2x1;
                            break;
                        }
                        case (MapTerrainCellType.Size2x2):
                        {
                            mapBlockAssetData = Common.gameConfig.Rougelike.CurrentMapAsset.b2x2;
                            defaultPath =
                                Common.gameConfig.Rougelike.CurrentMapAsset.custom2x2Path != null
                                    ? Common.gameConfig.Rougelike.CurrentMapAsset.custom2x2Path
                                    : GameConfig.Roguelike.DEFAULT_2X2_PATH;
                            _obstacleRenderer.transform.localPosition = _pos2x2;
                            break;
                        }
                    }

                    var blockName = (_data.isUncommonAsset
                        ? mapBlockAssetData?.uncommon
                        : mapBlockAssetData?.common)?.ElementAtOrDefault(_data!.assetIndex);
                    if (!string.IsNullOrEmpty(blockName))
                    {
                        StartCoroutine(Common.RenderRoguelikeBlock(string.Join("/", new List<string>()
                        {
                            Common.gameConfig.Rougelike.CurrentMapAsset.rootPath,
                            defaultPath!,
                            blockName
                        }), _obstacleRenderer));
                    }
                    _btn.interactable = false;
                    break;
                }
                default:
                {
                    if (isReRendering) break;
                    _btn.interactable = false;
                    break;
                }
            }

            _unitSG.gameObject.SetActive(shouldShowSpine);
            if (_hasIcon && !isReRendering)
            {
                _iconImg.sprite = icon;
            }
            
            _objImg.gameObject.SetActive(_hasObj && shouldShowObj);

            Action fadeAction = () =>
            {
                if (shouldFadeObj && _lightingLevel is MapCellLightingLevel.Full or MapCellLightingLevel.None && _isEntered)
                {
                    _objImg.gameObject.SetActive(true);
                    _objImg.color = Color.white;
                    if (_grayscaleMaterial != null)
                    {
                        _objImg.material = _grayscaleMaterial;
                        _objImg.material.SetFloat("_GrayscaleAmount", 1);
                    }
                    _objImg.gameObject.SetActive(_hasObj && shouldFadeObj);

                    if (_objImg.transform.childCount > 0)
                    {
                        _objImg.transform.GetChild(0).gameObject.SetActive(false);
                    }
                
                    Common.setObjOpacity(_objImg.gameObject, 0.5f);
                }
            };

            var shouldHideStaticObj = _objImg.gameObject.activeSelf && newObjPrefabType != null;
            _objImg.color = shouldHideStaticObj ? new Color(255, 255, 255, 0) : Color.white;
            var shouldReplaceObj = newObjPrefabType != objPrefabType;
            objPrefabType = newObjPrefabType;
            if ( newObjPrefabType != null)
            {
                Logger.Info("Spawning object", newObjPrefabType);
                StartCoroutine(SpawnObject(GameConfig.Roguelike.PrefabNamesByTypes.GetValueOrDefault(objPrefabType)
                    ?.FirstOrDefault(), _objImg.transform, obj =>
                {
                    obj.transform.localScale = Vector3.one * _objScale;

                    fadeAction.Invoke();

                }, shouldReplaceObj));
            }
            if (_shouldShowNodeColor) _plate.color = plateColor;
            
            
            fadeAction.Invoke();
        }

        public async void Enter()
        {
            Logger.ConditionalInfo($"Entering cell {Pos?.ToString()}", isTrue:_isEntered);
            if (OnSelected == null) return;
            var enterRs = await OnSelected.Invoke(_pos, _data);
            if (!_isEntered && enterRs)
            {
                _floatingObjImg.gameObject.SetActive(false);
                if (_shouldShowFxOnClick) StartCoroutine(SpawnFx());
            }
        }

        [Button]
        private void TestAction()
        {
            
        }
        

        [Button]
        private IEnumerator SpawnFx()
        {
            GameObject spawnedFx = null;
            yield return Common.SpawnPrefab(
                GameConfig.Roguelike.PREFAB_ROOT_PATH + "/" + GameConfig.Roguelike.PrefabNamesByTypes.GetValueOrDefault("explosion_fx")?.FirstOrDefault(), 
                null, 
                fxGO =>
            {
                spawnedFx = Instantiate(fxGO);
                spawnedFx.transform.position = _clickFxWrapper.position;
                Common.setSortingLayerOffset(spawnedFx, "Base", 0);
            });
            yield return new WaitForSeconds(2);
            
            if (spawnedFx == null) yield break;
            Destroy(spawnedFx);
        }

        
        
        private IEnumerator SpawnObject(string objName, Transform parent, Action<GameObject> onSpawned = null, bool shouldRemovePrevObj = true)
        {
            if (objName == null) yield break;
            if (_obj != null && !shouldRemovePrevObj)
            {
                yield break;
            }

            if (_obj != null) DestroyImmediate(_obj);
            yield return Common.SpawnPrefab(GameConfig.Roguelike.PREFAB_ROOT_PATH + "/" + objName, parent, spawnedFx =>
            {
                _obj = spawnedFx;
                onSpawned?.Invoke(_obj);
            });
        }

        private void Update()
        {
            if (!Application.isEditor) return;
            
            // Update on variable adjustment
            _iconFloatingWrapperTf.localPosition = new Vector3(
                _iconFloatingWrapperTf.localPosition.x,
                _iconFloatingOffset * _height,
                _iconFloatingWrapperTf.localPosition.z);
        }

        private void RenderEnemySpine(string id, bool isBoss = false)
        {
            var config = Common.gameConfig.Units.FirstOrDefault(u => u.unitInfo.id == id);
            if (config == null) return;

            _height = config.unitInfo.rougelikeHeight + 0.2f;
            StartCoroutine(Common.loadSkeleton(
                config.unitInfo.skeletonAssetUri,
                (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset, isBoss))));
        }
        
        private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, bool isBoss = false)
        {
            // load skeleton
            _unitSG.gameObject.SetActive(true);
            // _unitSG.transform.localPosition = new Vector3(
            //     _unitSG.transform.localPosition.x,
            //     _unitSG.transform.localPosition.y + _spineOffsetY, 
            //     0);
            // _unitSG.transform.localScale = new Vector3(_spineScale * -1, _spineScale, _spineScale);
            // _unitSG.transform.localPosition = new Vector3(_unitSG.transform.localPosition.x + _bossSpineOffset.x,
            //     _unitSG.transform.localPosition.y + _bossSpineOffset.y);
            _unitSG.skeletonDataAsset = asset;
            _unitSG.raycastTarget = false;
            _unitSG.Initialize(true);

            if (_unitSG.IsValid)
            {
                // Set animation
                _unitSG.AnimationState.SetAnimation(0, "idle", true);

                // Set skin and ensure the attachments are used.
                _unitSG.Skeleton.SetSkin("default");
                _unitSG.Skeleton.SetSlotsToSetupPose();
                _unitSG.Update(0f);
            }
            ToggleSpinePlayingState(_lightingLevel == MapCellLightingLevel.Full);
            _unitSG.gameObject.SetActive(_lightingLevel == MapCellLightingLevel.Full);
            yield return null;
        }

        private void ToggleSpinePlayingState(bool newState)
        {
            if (_unitSG?.AnimationState == null) return;
            _unitSG.AnimationState.TimeScale = newState ?  1f : 0;
        }

        private bool _isAnimating = false;
        [Button]
        private void ToggleSpineAnimation()
        {
            ToggleSpinePlayingState(!_isAnimating);
            _isAnimating = !_isAnimating;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _floatingObjImg.gameObject.SetActive(_hasFloatingObj && _lightingLevel == MapCellLightingLevel.Half);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _floatingObjImg.gameObject.SetActive(false);
        }
    }
}