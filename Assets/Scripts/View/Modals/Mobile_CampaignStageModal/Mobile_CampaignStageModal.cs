using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game;
// using LeTai.Asset.TranslucentImage;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_CampaignStageModal : MonoBehaviour
    {
        [SerializeField] private Mobile_DifficultySelector _difficultySelector;
        [SerializeField] private GameObject _pendingOverlay;
        [SerializeField] private TextMeshProUGUI _stageName;
        [SerializeField] private UnitSelector _unitSelector;
        [SerializeField] private Button _btnStart;
        [SerializeField] private GameObject _blackOverlayTemplate;
        [SerializeField, ReadOnly] private GameObject _blackOverlay;

        [Header("Player section")] [SerializeField]
        private UnitAvatar _unitAvatarTemplate;
        [SerializeField] private EndGameRewards rewardRenderer;

        [SerializeField] private RectTransform _unitAvatarsRtf;

        [Header("Enemy section")] [SerializeField]
        private SkeletonGraphic _bossSG;

        [SerializeField] private Image _bg;
        [SerializeField] private RectTransform _enemyAvatarsRtf;
        [SerializeField] private AvaEnemy _enemyAvatarTemplate;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        private bool _isReady;

        private CampaignStageV2 _stage;
        private List<UnitConfig> _selectedUnitConfigs = new();
        private List<UnitAvatar> _unitAvatars = new();
        private readonly Throttle _throttle = new(1);

        public BattleGuide battleGuide;

        public Transform unitAvatarsParentTrans;

        [Header("UI")] 
        public Button btnExit;
        
        private void Start()
        {
            if (_pendingOverlay != null) _pendingOverlay.SetActive(false);
            PrePickUnits();
            
            if (Common.gameConfig.getGuideView(4))
            {
                if (battleGuide != null) Destroy(battleGuide);
            }
            else if (battleGuide != null)
            {
                battleGuide.guideAction = BattleGuideAction;
                battleGuide.gameObject.SetActive(true);
                StartCoroutine(Common.delayCoroutine(0.25f, () =>
                {
                    if (battleGuide != null) battleGuide.NextAction(43);
                }));
            }
        }
        
        private void BattleGuideAction(int stepIndex)
        {
            print($"BattleGuideAction {stepIndex}");
            switch (stepIndex)
            {
                case 43:
                    LockExitBtn();

                    var cloneObj = Instantiate(_unitAvatarsRtf.gameObject, battleGuide.transform);
                    cloneObj.transform.position = _unitAvatarsRtf.position;

                    foreach (Transform child in cloneObj.transform)
                    {
                        child.GetComponent<Button>().onClick.AddListener(() =>
                        {
                            if (battleGuide.stepIndex == 43)
                            {
                                Destroy(cloneObj);
                                battleGuide.NextAction();
                            }
                        });
                    }
                    battleGuide.RenderBattleGuideElement(cloneObj.gameObject);
                    
                    break;
                case 44:
                    LockExitBtn();
                    break;
                case 46:
                    LockExitBtn(false);
                    Common.gameConfig.setGuideView(4, true);
                    Destroy((battleGuide.gameObject));
                    break;
                default:
                    break;
            }
        }

        private async void RenderRewards(CampaignStageMode mode = CampaignStageMode.Easy)
        {
            var modeByCampaignMode = new Dictionary<CampaignStageMode, string>()
            {
                { CampaignStageMode.Easy, "easy" },
                { CampaignStageMode.Normal, "normal" },
                { CampaignStageMode.Hard, "hard" },
            };
            const int MAX_TILE_COUNT = 3;
            var rewardIds = new List<string>();
            try
            {
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Campaign?.CurrentMap == null || _stage == null)
                {
                    return;
                }
                var rs = await ServerController.Instance.RpcClient.CampaignReward(
                    Common.gameConfig.Session,
                    Common.gameConfig.Campaign.CurrentMap.id,
                    _stage.id, modeByCampaignMode[mode], false);
                if (rewardRenderer != null)
                {
                    rewardRenderer.Clear();
                    if (rs != null) rewardRenderer.SetRewards(rs);
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                rewardIds = new List<string>();
            }
            
        }

        private void HandleOnDiffChange(CampaignStageMode mode)
        {
            Common.gameConfig.Campaign.PlayerData.currentPlayingMode = mode;
            RenderRewards(mode);
        }

        public void SetupStage(CampaignStageV2 stage)
        {
            _difficultySelector.OnModeChange = HandleOnDiffChange;
            _stage = stage;
            _stageName.text = _stage.LocaleDisplayData.name;
            _difficultySelector.SelectMode(Common.gameConfig.Campaign.PlayerData.currentPlayingMode);
            // RenderRewards();

            Logger.Info(JsonConvert.SerializeObject(_stage));
            RenderEnemies();
            var highlightedEnemyId = stage.bossId ?? stage.enemyIds[0];
            if (string.IsNullOrEmpty(highlightedEnemyId)) highlightedEnemyId = stage.enemyIds[0];
            RenderHighlightedEnemy(highlightedEnemyId);
        }

        private void RenderEnemies()
        {
            foreach (var stageEnemyId in _stage.enemyIds)
            {
                var enemy = Common.gameConfig.Units.FirstOrDefault(u => u.unitInfo.id == stageEnemyId);
                if (enemy == null) continue;
                var avatar = Instantiate(_enemyAvatarTemplate, _enemyAvatarsRtf);
                avatar.gameObject.SetActive(true);
                avatar.enemy = enemy;
            }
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

            RenderUnits();
            _unitSelector.CanSelect = true;
            // Logger.Info("PrePickUnits", Common.gameConfig.AvailableGameUnits.Count.ToString());
            List<UnitConfig> selectedUnits = null;
            try
            {
                selectedUnits = _selectedUnitConfigs.GetRange(0, 3);
            }
            catch (Exception e)
            {
                selectedUnits = null;
            }

            // Logger.Info("Selected units", JsonConvert.SerializeObject(selectedUnits));
            _unitSelector.Render(selectedUnits);
            _unitSelector.CanSelect = _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION;
            _unitSelector.OnSelectedUnitChanged = HandleCardSelect;
            // cardList.IsDisabled = hasCampaignUnit;
        }

        private void RenderUnits()
        {
            for (var index = 0; index < GameConfig.MAX_UNIT_SELECTION; index++)
            {
                var avatar = Instantiate(_unitAvatarTemplate, _unitAvatarsRtf);
                var tile = avatar.GetComponent<SelectedUnitTile>();
                avatar.gameObject.SetActive(true);
                tile.OnSelect = HandleOnSelectTile;
                _unitAvatars ??= new List<UnitAvatar>();
                _unitAvatars.Add(avatar);

                if (index >= _selectedUnitConfigs.Count)
                {
                    continue;
                }

                var config = _selectedUnitConfigs.ElementAt(index);
                avatar.unitId = config.unitInfo.id;
            }
        }

        private void HandleOnSelectTile()
        {
            Logger.Info("Unit selected");
            _unitSelector.OpenMenu();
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
            _isReady = _selectedUnitConfigs.Count >= GameConfig.MAX_UNIT_SELECTION; 
            
            if (hasChanged)
            {
                _unitSelector.SelectUnits(_selectedUnitConfigs);
                RefreshSelectedUnits();
            }
        }

        private void RefreshSelectedUnits()
        {
            for (var index = 0; index < _selectedUnitConfigs.Count; index++)
            {
                var avatar = _unitAvatars.ElementAtOrDefault(index);
                if (avatar == null) continue;
                avatar.unitId = _selectedUnitConfigs.ElementAt(index).unitInfo.id;
            }

            for (var index = _selectedUnitConfigs.Count; index < GameConfig.MAX_UNIT_SELECTION; index++)
            {
                var avatar = _unitAvatars.ElementAtOrDefault(index);
                if (avatar == null) continue;
                avatar.Reset();
            }
        }

        public void GoToBattle()
        {
            if (!_isReady)
                return;

            _pendingOverlay.SetActive(true);
            _throttle.Run(async () =>
            {
                _blackOverlay = Instantiate(_blackOverlayTemplate, transform.root);
                var blackSceneRect = _blackOverlay.GetComponent<RectTransform>();
                var blackSceneCanvas = _blackOverlay.GetComponent<Canvas>();
                blackSceneCanvas.sortingLayerName = "RewardSubscenes";
                var transform1 = blackSceneRect.transform;
                var localPos = transform1.localPosition;
                transform1.localPosition = new Vector3(localPos.x, localPos.y, -1);

                Common.gameConfig.PlayingMode = GameMode.Campaign;
                await SetupBeforeBattle();

                StartCoroutine(IE_NextScene());
                SoundManager.Instance?.PlaySfx(SfxClips.ClickMain);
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