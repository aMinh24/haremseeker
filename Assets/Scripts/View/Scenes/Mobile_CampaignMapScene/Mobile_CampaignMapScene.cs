using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game;
using Game.Tablet.Modals;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_CampaignMapScene : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            Common.gameConfig.GameStorage.isGuideView = new Dictionary<string, bool>()
            {
                {"1", true},
                {"2", false},
                {"3", false},
                {"4", false},
            };
            
            // battleGuide.NextAction(42);
            Common.LoadScene(GameScenes.BaseScene);
        }
        
        [Header("Modals")]
        [SerializeField] private GameObject _campaignStageDetailModalTemplate;

        [Header("UI")] 
        [SerializeField] private GameObject Loader;
        [SerializeField] private TextMeshProUGUI _mapName;
        [SerializeField] private Button _navBtnPrev;
        [SerializeField] private Button _navBtnNext;
        [SerializeField] private Button _btnReset;
        [SerializeField] private Button _btnExit;
    
        [Header("Map")] 
        [SerializeField] private Image _mapOverlay;
        [SerializeField] private float _fadeInDuration = 0.5f;
        [SerializeField] CampaignMapSelector _mapSelector;
        [SerializeField, ReadOnly]private GameObject _currentMapGO;
        [SerializeField] List<GameObject> _mapObjects;
        [SerializeField] private ScrollRect _mapScrollRect;
        [SerializeField] Transform _mapContainerTf;
        [SerializeField] private GameObject _stagePointer;
        [SerializeField] private StageDetailTooltip _stageTooltip;
        [SerializeField] private float _pointerOffsetY = 0.5f;
        [SerializeField] private float _tooltipOffsetY = 1.2f;
        [SerializeField] private Material _stageDisabledMaterial;
        [SerializeField, ReadOnly] private List<CampaignStageController> _stages;
        
        [Header("Debug only!!!")]
        [SerializeField, ReadOnly] private string _currentMapId = null;
        [SerializeField, ReadOnly] private bool _mapLoaded = false;
        private List<CampaignStageInfo> _playedStages;
        
        [SerializeField] private BattleGuide battleGuide;
        
        [Header("Canvas")] 
        public Canvas MobileCanvas;
        
        private void Awake()
        {
            _stagePointer.SetActive(false);
            DeviceScale();
        }
        
        private void DeviceScale()
        {
            var matchWidthOrHeight = 1f;

            if (
                Common.IsTablet
            )
            {
                matchWidthOrHeight = 0f;
            }
            else
            {
                matchWidthOrHeight = 1f;
            }

            MobileCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = matchWidthOrHeight;
        }
        
        private void Start()
        {
            
            Common.gameConfig.Campaign.PlayingStage = null;
            Loader.SetActive(false);
            
            _mapSelector.RenderMaps();
            _mapSelector.OnMapIdChange = ChangeMap;
            RenderMap();
            
            // ModalController.Instance?.OpenModal(_campaignStageDetailModalTemplate, modal =>
            // {
            //     var controller = modal.GetComponent<Mobile_CampaignStageModal>();
            //     controller.SetupStage(Common.campaignData.mapsV2.First().stages.First());
            // });
            
        }

        private void InitBattleGuide()
        {
            if (battleGuide != null) Destroy(battleGuide);
            
            // if (
            //     Common.gameConfig.getGuideView(4)
            // )
            // {
            //     Destroy(battleGuide);
            // }
            // else
            // {
            //     battleGuide.guideAction = BattleGuideAction;
            //     battleGuide.gameObject.SetActive(true);
            //     StartCoroutine(Common.delayCoroutine(0.25f, () =>
            //     {
            //         battleGuide.NextAction(42);
            //     }));
            // }
        }
        
        private void BattleGuideAction(int stepIndex)
        {
            print($"BattleGuideAction {stepIndex}");
            switch (stepIndex)
            {
                case 42:
                    LockMapStageSwitcher();
                    LockExitBtn();
                    battleGuide.RenderBattleGuideElement(_stages.First().gameObject );

                    break;
                default:
                    break;
            }
        }
        
        private void ChangeMap(string mapId)
        {
            if (_currentMapId == mapId) return;
            Logger.Info("ChangeMap -> mapId", mapId);
            Loader.SetActive(true);
            _currentMapId = mapId;
            RenderMap();
            Loader.SetActive(false);
        }
        
        private void Update()
        {
            if (!_mapLoaded) return;
            RepositionPointer();
            ValidateMapNavBtnAppearance();
            if (_btnReset != null && Common.gameConfig?.Campaign?.PlayerData != null)
            {
                var resetBtn = _btnReset.GetComponent<Button>();
                if (resetBtn != null) resetBtn.interactable = Common.gameConfig.Campaign.PlayerData.currentStageIndex > -1;
            }

        }
        private void ValidateMapNavBtnAppearance()
        {
            if (_mapScrollRect == null) return;
            _navBtnNext.gameObject.SetActive(!_mapScrollRect.IsAtEnd());
            _navBtnPrev.gameObject.SetActive(!_mapScrollRect.IsAtStart());
        }
        
        public void Exit()
        {
            Common.LoadScene(GameScenes.BaseScene,showLoading:false);  
        }

        private void RenderMap()
        {
            // Get user's current map on load
            if (string.IsNullOrEmpty(_currentMapId)) {
                _currentMapId = CampaignController.CurrentMapId;
            }
            Logger.Info("RenderMap -> _currentMapId", _currentMapId);
            
            _mapSelector.ActiveMap(_currentMapId);
            StartCoroutine(IE_AnimateOverlay(async () =>
            {
                await InitMapStages();
                await GetMyStages();

                InitBattleGuide();
                
            }));
        }
        
        private async Task<bool> InitMapStages()
        {
            Logger.Info("InitMapStages -> _currentMapId", _currentMapId);
            // Get map data
            var map = Common.gameConfig.Campaign.GetMap(_currentMapId);
            if (map == null)
            {
                ModalController.Instance.ShowAlert("Error", "Something wrong!", () =>
                {
                    UnityThread.executeInUpdate(Exit);
                });
                return false;
            }

            _mapName.text = map.LocaleDisplayData?.name ?? map.id;
            var currentStageIndex = 0;
            var selectedMapObject = _mapObjects?.Find((go) => go != null && go.name == $"{map.id}_MOBILE");
            if (selectedMapObject == null)
            {
                Logger.Error($"Missing campaign map object: {map.id}_MOBILE");
                return false;
            }
            var generatedMapGO = Instantiate(selectedMapObject, _mapContainerTf);
            if (_mapScrollRect != null) _mapScrollRect.content = generatedMapGO.GetComponent<RectTransform>();

            var generatedStageControllers = generatedMapGO.transform.GetComponentsInChildren<CampaignStageController>();
            var availableStageControllers = new List<CampaignStageController>();

            for (var i = 0; i < generatedStageControllers.Length && i < (map.stages?.Count ?? 0); i++)
            {
                var isLastRound = (i == (generatedStageControllers.Count() - 1));
                // if (!generatedStageControllers[i].isActive) continue;
                // Add hover fx
                var hoverBehavior = generatedStageControllers[i].gameObject.AddComponent<ButtonBehavior>();
                // Get generatedStageControllers
                generatedStageControllers[i].OnSelect = HandleStageOnSelect;
                // generatedStageControllers[i].OnEnter = !isLastRound ? HandleOnStageHover : null;
                // generatedStageControllers[i].OnExit = (stage) => _stageTooltip.Hide();
                generatedStageControllers[i].stage = map.stages[currentStageIndex];
                generatedStageControllers[i].stageIndex = currentStageIndex;
                generatedStageControllers[i].disabledMaterial = _stageDisabledMaterial;
                generatedStageControllers[i].isLastRound = isLastRound;
                
                availableStageControllers.Add(generatedStageControllers[i]);
                currentStageIndex++;
            }
        
            _stages = new List<CampaignStageController>(availableStageControllers);
        
            // Replace current map object and Destroy prev one
            if (_currentMapGO != null) {
                Destroy(_currentMapGO);
            }
            _currentMapGO = generatedMapGO;
            return true;
        }
        
        private async Task<bool> GetMyStages()
        {
            // Wait for owner info
            // await GQLController.Instance.GetArenaData();
            // Get map stages
           
            _playedStages = await Common.gameConfig.Campaign.GetPlayedStages();
            RenderStages(_playedStages);
            _mapLoaded = true;

            var isAtCurrentMap = _currentMapId ==CampaignController.CurrentMapId;
            Logger.ConditionalInfo("GetMyStages -> isAtCurrentMap", isTrue: isAtCurrentMap);
            _stagePointer.SetActive(isAtCurrentMap);
            RepositionPointer();
            return true;
        }
        
        public void GoToStartOfMap()
        {
            _mapScrollRect.ScrollToStart();
        }
        public void GoToEndOfMap()
        {
            _mapScrollRect.ScrollToEnd();
        }
        
        private void RepositionPointer()
        {
            if (!_stagePointer.activeSelf) return;
            
            var currentStageIndex = Common.gameConfig.Campaign.PlayerData.currentStageIndex + 1;
            if (currentStageIndex > -1 && currentStageIndex < _stages.Count)
            {
                _stagePointer.SetActive(true);
                var currentStage = _stages[currentStageIndex];
                var stagePos = currentStage.gameObject.transform.position;
                _stagePointer.transform.position = new Vector3(stagePos.x, stagePos.y + _pointerOffsetY, stagePos.z);
            }
            else if (_stagePointer.activeSelf)
            {
                _stagePointer.SetActive(false);
            }
        }
        
        private void RenderStages(List<CampaignStageInfo> playedStages)
        {
            if (_stages == null || _stages.Count == 0) return;
            playedStages ??= new List<CampaignStageInfo>();
            playedStages.ForEach(stage =>
            {
                if (stage == null) return;
                var renderedStage = _stages.Find(controller => controller?.stage != null && controller.stage.id == stage.id);
                if (renderedStage == null) return;
                renderedStage.isActive = true;
                // Display rank
                if (stage.playedData?.dataByMode != null && stage.playedData.dataByMode.Any())
                {
                    // Render played mode
                    renderedStage.SetPlayedModes(new Dictionary<CampaignStageMode, bool> {
                        {CampaignStageMode.Easy, Common.GetValueOrDefault(stage.playedData.dataByMode, CampaignStageMode.Easy) != null},
                        {CampaignStageMode.Normal, Common.GetValueOrDefault(stage.playedData.dataByMode, CampaignStageMode.Normal) != null},
                        {CampaignStageMode.Hard, Common.GetValueOrDefault(stage.playedData.dataByMode, CampaignStageMode.Hard) != null},
                    });
                }
            });
            
            // Disable unplayable/unranked stages
            var shouldActiveNext = _currentMapId == CampaignController.CurrentMapId;
            Logger.ConditionalInfo("RenderStages -> shouldActiveNext", isTrue:shouldActiveNext);
            var playedIndex = playedStages.Count;
            var step = shouldActiveNext ? 1 : 0;
            
            _stages[Math.Clamp(playedIndex, 0, _stages.Count - 1)].isActive = true;
            
            for (var index = playedIndex + step; index < _stages.Count; index++)
            {
                _stages[index].isActive = false;
            }
        }
        
        private IEnumerator IE_AnimateOverlay(Action onBeforeFadeOut = null, Action onCompleted = null, float fadeOutDelay = 0f)
        {
            if (_mapOverlay != null)
            {
                _mapOverlay.raycastTarget = true;
                // Fade in
                yield return _mapOverlay.DOFade(1, _fadeInDuration).WaitForCompletion();
            }
            yield return null;

            _mapLoaded = false;
            onBeforeFadeOut?.Invoke();
            yield return new WaitUntil(() => _mapLoaded);
            yield return new WaitForSeconds(fadeOutDelay);
            
            // Fade out
            if (_mapOverlay != null)
            {
                _mapOverlay.DOFade(0, _fadeInDuration);
                _mapOverlay.raycastTarget = false;
            }
            
            onCompleted?.Invoke();
            Logger.Info("Map playable!");

        }
        
        private void HandleOnStageHover(CampaignStageV2 stage, CampaignStageController controller)
        {
            var stagePos = controller.gameObject.transform.position;
            _stageTooltip.ShowStageInfo(stage, new Vector2(stagePos.x, stagePos.y + _tooltipOffsetY));
        }
        
        private void HandleStageOnSelect(string stageId)
        {
            var stage = Common.gameConfig.Campaign.CurrentMap.stages.First(item => item.id == stageId);
        
            UnitConfig stageBoss = null;
            List<UnitConfig> stageEnemies = new List<UnitConfig>();

            stage.enemyIds.ForEach(id =>
            {
                var config = Common.gameConfig.Units.First(config =>
                {
                    return config.unitInfo.id == id;
                });
                stageEnemies.Add(config);
            });

            stageBoss = Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == stage.bossId);

            Common.gameConfig.Campaign.Enemies = stageEnemies;
            Common.gameConfig.Campaign.Boss = stageBoss;
            var selectedStage= Common.gameConfig.Campaign.CurrentMap.stages.First(item => item.id == stageId);
            Common.gameConfig.Campaign.PlayingStage = _playedStages.FirstOrDefault(item => item.id == stageId) ?? new CampaignStageInfo(selectedStage);

            #region Set next diffcult map 

            CampaignStageInfo currentInfor = _playedStages.FirstOrDefault(item => item.id == stageId);
            Dictionary<CampaignStageMode, bool> _dicDataMode = new Dictionary<CampaignStageMode, bool>
            {
                { CampaignStageMode.Easy, Common.GetValueOrDefault(currentInfor?.playedData.dataByMode, CampaignStageMode.Easy) != null },
                { CampaignStageMode.Normal, Common.GetValueOrDefault(currentInfor?.playedData.dataByMode, CampaignStageMode.Normal) != null },
                { CampaignStageMode.Hard, Common.GetValueOrDefault(currentInfor?.playedData.dataByMode, CampaignStageMode.Hard) != null },
            };
            
            var modePair = _dicDataMode.FirstOrDefault(pair => !pair.Value);
            Common.gameConfig.Campaign.PlayerData.currentPlayingMode = _dicDataMode.Any(pair => !pair.Value)
                ? modePair.Key
                : CampaignStageMode.Easy;

            #endregion
            
            ModalController.Instance?.OpenModal(_campaignStageDetailModalTemplate, modal =>
            {
                if (modal == null) return;
                modal.transform.localScale *= 1.2f;
                var controller = modal.GetComponent<Tablet_CampaignStageModal>();
                if (battleGuide != null)
                {
                    LockExitBtn(false);
                    Destroy(battleGuide.gameObject);
                }
                if (controller != null) controller.SetupStage(stage, _dicDataMode);
            }, showPopupAnimation: false);
        }

        private void LockMapStageSwitcher()
        {
            foreach (Transform child in _mapSelector.gameObject.transform)
            {
                if (child.transform.GetSiblingIndex() != 1)
                {
                    child.GetComponent<Button>().enabled = false;
                    child.GetComponent<Image>().enabled = false;
                }
            }
        }

        private void LockExitBtn(bool isLocked = true)
        {
            _btnExit.interactable = !isLocked;
        }
    }
}