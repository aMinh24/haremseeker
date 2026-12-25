using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Tablet.Modals.Components;
using Mobile.UI;
using NaughtyAttributes;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;

namespace Game.Tablet.Modals
{
    public class Tablet_CampaignStageModal : MonoBehaviour
    {
        [Button]
        private void TestAction()
        {
            GameObject unitBox = null;
            for (var i = 0; i < battleGuide.transform.childCount; i++)
            {
                var child = battleGuide.transform.GetChild(i).gameObject;
                if(!child.name.Contains("list")) continue;
                unitBox = child;
            }
            
            print(unitBox);
            
            print(unitBox.GetComponent<RectTransform>().sizeDelta);
            print(_unitAvatarsRtf.GetComponent<RectTransform>().sizeDelta);

            // unitBox.transform.localScale = _unitAvatarsRtf.transform.localScale = Vector3.one;

            var scale = 1 / battleGuide.transform.localScale.x;
            unitBox.transform.localScale = new Vector3(scale, scale, 1);

            // Common.AdjustScaleToMatch(unitBox.transform, _unitAvatarsRtf.transform, battleGuide.transform);
        }
        
        const int MAX_REWARD_TILE_COUNT = 3;
        
        [SerializeField] private GameObject _pendingOverlay;
        [SerializeField] private TextMeshProUGUI _stageName;
        [SerializeField] private GameObject _blackOverlayTpl;
        [SerializeField, ReadOnly] private GameObject _blackOverlay;

        [Header("Unit section")] 
        [SerializeField] private Tablet_UnitSelector _unitSelector;
        [SerializeField]
        private Tablet_SelectedUnitList _selectedUnitList;

        [Header("Player section")] 
        [SerializeField] private Button _btnStart;
        [SerializeField] private EndGameRewards rewardRenderer;
        
        [SerializeField] private RectTransform _unitAvatarsRtf;

        [Header("Enemy section")] 
          [SerializeField] private Mobile_DifficultySelector _difficultySelector;
        [SerializeField] private SkeletonGraphic _bossSG;
        [SerializeField] private Image _bg;
        [SerializeField] private Tablet_EnemyList _enemyList;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        private bool _isReady;

        private CampaignStageV2 _stage;
        private List<UnitConfig> _selectedUnitConfigs = new();
        private readonly Throttle _throttle = new(1);

        [Header("Tutorial")] 
        public BattleGuide battleGuide;
        public Transform unitAvatarsParentTrans;
        public Button btnExit;

        [Header("data stage mode")] public Dictionary<CampaignStageMode, bool> dicDataMode;
        private void Awake()
        {
            if (_pendingOverlay != null)
            {
                _pendingOverlay.SetActive(false);
            }else Logger.Error("Pending overlay not found");
            
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null && battleGuide != null)
            {
                Common.FixObjectScaleByCanvas(canvas, new List<GameObject>(){ battleGuide.gameObject });
            }

            if (_btnStart != null) _btnStart.interactable = false;
        }

        private void Start()
        {
            PrePickUnits();
            _btnStart.onClick.AddListener(GoToBattle);
            if (Common.gameConfig.getGuideView(5))
            {
                Destroy(battleGuide);
            }
            else
            {
                battleGuide.guideAction = BattleGuideAction;
                battleGuide.gameObject.SetActive(true);
                StartCoroutine(Common.delayCoroutine(0.25f, () =>
                {
                    battleGuide.NextAction(60);
                }));
            }
        }
        
        private void BattleGuideAction(int stepIndex)
        {
            print($"BattleGuideAction {stepIndex}");
            switch (stepIndex)
            {
                case 60:
                {
                    // battleGuide.RenderBattleGuideElement(_unitSelector.gameObject);
                    var obj = _unitSelector.transform.GetChild(0).GetChild(0).GetChild(3);
                    var arrowPos = new Vector3(obj.transform.position.x + 1f, obj.transform.position.y, 10);
                    battleGuide.SetArrowDialogPosition(arrowPos, false);
                }
                    break;
                default:
                    break;
            }
        }

        private async void RenderRewards(CampaignStageMode mode = CampaignStageMode.Easy,bool isPlayed=false)
        {
            var modeByCampaignMode = new Dictionary<CampaignStageMode, string>()
            {
                { CampaignStageMode.Easy, "easy" },
                { CampaignStageMode.Normal, "normal" },
                { CampaignStageMode.Hard, "hard" },
            };
            try
            {
                var rs = await ServerController.Instance?.RpcClient.CampaignReward(
                    Common.gameConfig.Session,
                    Common.gameConfig.Campaign.CurrentMap.id,
                    _stage.id, modeByCampaignMode[mode], false);
                if (isPlayed) rs = null; //kiểm tra neu mode đã chơi rồi thì không cân render reward
              
                rewardRenderer.Clear();
                rewardRenderer.SetRewards(rs, MAX_REWARD_TILE_COUNT);
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
            
        }

        private void HandleOnDiffChange(CampaignStageMode mode)
        {
            Common.gameConfig.Campaign.PlayerData.currentPlayingMode = mode;

            #region Check mode of stage have been played
            bool isPLayed = false; 
            if(dicDataMode!=null)
                dicDataMode.TryGetValue(mode, out  isPLayed);

            #endregion
            RenderRewards(mode,isPLayed);
          
        }

        public void SetupStage(CampaignStageV2 stage,Dictionary<CampaignStageMode, bool> _dicDataMode)
        {
            dicDataMode = _dicDataMode;
            _difficultySelector.OnModeChange = HandleOnDiffChange;
            _stage = stage;
            _stageName.text = _stage.LocaleDisplayData.name;
            _difficultySelector.SelectMode(Common.gameConfig.Campaign.PlayerData.currentPlayingMode);
            // RenderRewards();
            _enemyList.Render(_stage.enemyIds.Select(i => Common.gameConfig.Units.FirstOrDefault(u => u.unitInfo.id == i).unitInfo).ToList());
            var highlightedEnemyId = stage.bossId ?? stage.enemyIds[0];
            if (string.IsNullOrEmpty(highlightedEnemyId)) highlightedEnemyId = stage.enemyIds[0];
            RenderHighlightedEnemy(highlightedEnemyId);
        }
        
        private void RenderHighlightedEnemy(string enemyId)
        {
            var highlightedEnemy = Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == enemyId);
            if (highlightedEnemy == null) return;
            SetBossBgByElemental((int)highlightedEnemy.unitInfo.element);
            RenderEnemySpine(enemyId);
        }

        private void RenderEnemySpine(string enemyId)
        {
            var config = Common.gameConfig.Units.FirstOrDefault(item => item.unitInfo.id == enemyId);
            if (config == null) return;
            StartCoroutine(Common.loadSkeleton(
                config.unitInfo.skeletonAssetUri,
                (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset))));
        }

        private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
        {
            _bossSG.gameObject.SetActive(true);
            // _bossSG.transform.localPosition = new Vector3(
            //     _bossSG.transform.localPosition.x,
            //     _bossSG.transform.localPosition.y + _spineOffsetY, 
            //     0);
            // _bossSG.transform.localScale = new Vector3(_spineScale * -1, _spineScale, _spineScale);
            // _bossSG.transform.localPosition = new Vector3(_bossSG.transform.localPosition.x + _bossSpineOffset.x,
            //     _bossSG.transform.localPosition.y + _bossSpineOffset.y);
            _bossSG.skeletonDataAsset = asset;
            _bossSG.raycastTarget = false;
            _bossSG.Initialize(true);

            if (_bossSG.IsValid)
            {
                // Set animation
                _bossSG.AnimationState.SetAnimation(0, "idle", true);

                // Set skin and ensure the attachments are used.
                _bossSG.Skeleton.SetSkin("default");
                _bossSG.Skeleton.SetSlotsToSetupPose();
                _bossSG.Update(0f);
            }

            yield return null;
        }

        private void SetBossBgByElemental(int index)
        {
            string spriteLocalPath = null;
            switch (index)
            {
                case 1:
                    spriteLocalPath = "Campaign/BossBG/bgr.battle-tho.png";
                    break;
                case 2:
                    spriteLocalPath = "Campaign/BossBG/bgr.battle-thuy.png";
                    break;
                case 3:
                    spriteLocalPath = "Campaign/BossBG/bgr.battle-hoa.png";
                    break;
                case 4:
                    spriteLocalPath = "Campaign/BossBG/bgr.battle-phong.png";
                    break;
            }

            if (spriteLocalPath == null) return;
            StartCoroutine(Common.loadSprite(spriteLocalPath, (image, data, sprite) =>
            {
                _bg.gameObject.SetActive(true);
                _bg.sprite = sprite;
                _bg.color = Color.white;
            }));
        }

        public void Exit()
        {
            ModalController.Instance.CloseModal();
        }

        private void PrePickUnits()
        {
            var availableUnits = Common.gameConfig.Campaign.Units;
            if (availableUnits.Count >= 3)
            {
                _isReady = true;
                _selectedUnitConfigs = GameStorage.GetGameUnits(availableUnits.Select(x => x.resource?.Id).ToList());
            }
            else
            {
                _isReady = false;
            }

            _selectedUnitList.RenderSlot(GameConfig.MAX_UNIT_SELECTION, _selectedUnitConfigs.Select(x => x.unitInfo.id).ToList());
            _unitSelector.CanSelect = true;

            _unitSelector.Render(_selectedUnitConfigs.GetRange(0, Math.Min(3, _selectedUnitConfigs.Count)));
            _unitSelector.CanSelect = _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION;
            _unitSelector.OnCardChanged = HandleCardSelect;
            _selectedUnitList.OnDeselect = HandleCardDeselect;
            
            _btnStart.interactable = _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
            // cardList.IsDisabled = hasCampaignUnit;
        }

        private void HandleCardDeselect(string unitId)
        {
            var config = _selectedUnitConfigs.FirstOrDefault(u => u.unitInfo.id == unitId);
            if (config == null) return;
            HandleCardSelect(config, false);
        }

        private void HandleCardSelect(UnitConfig config, bool isSelected)
        {
            var hasChanged = false;
            Logger.Info("HandleCardSelect",
                $"{config.unitInfo.id} | {isSelected.ToString()} | {_selectedUnitConfigs.Count}");
            switch (isSelected)
            {
                case true when _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION:
                    Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitConfigs.Add(config);
                    hasChanged = true;
                    break;
                case false when _selectedUnitConfigs.Count <= GameConfig.MAX_UNIT_SELECTION:
                    Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
                    var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == config.unitInfo.id);
                    if (index > -1)
                    {
                        _selectedUnitConfigs.RemoveAt(index);
                    }

                    hasChanged = true;
                    break;
                default:
                    Logger.InvalidInfo("HandleCardSelect", "Cannot add more card!");
                    break;
            }

            _unitSelector.CanSelect = _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION;
            _btnStart.interactable = _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION;
            
            //for battle guide show select unit at first time
            if (!Common.gameConfig.getGuideView(5))
            {
                if (_selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION)
                {
                    if(battleGuide.stepIndex != 61) battleGuide.NextAction(61);
                }
                else
                {
                    if(battleGuide.stepIndex != 60) battleGuide.NextAction(60);
                }
            }
            
            _isReady = _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION; 
            
            if (hasChanged)
            {
                _unitSelector.SelectUnits(_selectedUnitConfigs);
                _selectedUnitList.RenderSlot(GameConfig.MAX_UNIT_SELECTION, _selectedUnitConfigs.Select(i => i.unitInfo.id).ToList());
            }
        }

        public void GoToBattle()
        {
            if (!_isReady)
                return;

            _pendingOverlay.SetActive(true);
            _throttle.Run(async () =>
            {
                //for battle guide show select unit at first time
                if (!Common.gameConfig.getGuideView(5))
                {
                    Common.gameConfig.GameStorage.isGuideView = new Dictionary<string, bool>()
                    {
                        {"1", true},
                        {"2", true},
                        {"3", true},
                        {"4", true},
                        {"5", true},
                    };
                    
                    GameStorage.Save();
                    
                    print("save GuideView done");
                }
                
                _blackOverlay = Instantiate(_blackOverlayTpl, transform.root);
                var blackSceneRect = _blackOverlay.GetComponent<RectTransform>();
                var blackSceneCanvas = _blackOverlay.GetComponent<Canvas>();
                blackSceneCanvas.sortingLayerName = "RewardSubscenes";
                var transform1 = blackSceneRect.transform;
                var localPos = transform1.localPosition;
                transform1.localPosition = new Vector3(localPos.x, localPos.y, -1);

                Common.gameConfig.PlayingMode = GameMode.Campaign;
                await SetupBeforeBattle();

                StartCoroutine(IE_NextScene());
                SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
            });
        }

        private async Task<bool> SetupBeforeBattle()
        {
            Common.gameConfig.Campaign.Units = _selectedUnitConfigs;
            Common.gameConfig.Campaign.PlayerData.unitHpPercentages = new List<float> { 1f, 1f, 1f };
            await Common.gameConfig.Campaign.SavePlayerRecentMap();
            return true;
        }

        private IEnumerator IE_NextScene()
        {
            var stageDataInMode = _stage.mode[Common.gameConfig.Campaign.PlayerData.currentPlayingMode];
            // var img = _blackOverlay.transform.GetComponent<TranslucentImage>();
            // Tween tw = img.DOColor(Color.black, 1f);
            // yield return tw.WaitForCompletion();

            yield return new WaitForSeconds(0.1f);

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Campaign,
                    map = (InGameMap)_stage.mapIndex,
                    campaignStageData = new RSInitCampaignData
                    {
                        myUnits = Common.gameConfig.Campaign.Units,
                        enemyUnits = Common.gameConfig.Campaign.Enemies,
                        increasedPower = stageDataInMode.powerMultiplier,
                        cards = stageDataInMode.cards,
                        type = (RSInitCampaignModeType)Common.gameConfig.Campaign.PlayerData.currentPlayingMode
                    }
                }
            }, true, forceClearPersistentAddressable: true);
        }
        
        private void LockExitBtn(bool isLocked = true)
        {
            btnExit.interactable = !isLocked;
        }
    }
}