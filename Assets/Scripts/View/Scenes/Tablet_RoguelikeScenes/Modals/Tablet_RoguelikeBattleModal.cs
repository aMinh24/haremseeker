using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Tablet.Modals.Components;
using Mobile.UI;
using NaughtyAttributes;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tablet_RoguelikeBattleModal : MonoBehaviour
{
     const int MAX_REWARD_TILE_COUNT = 3;
     private const int MIN_UNIT_SELECTION = 1;

        [SerializeField] private GameObject _pendingOverlay;
        [SerializeField] private TextMeshProUGUI _stageName;
        [SerializeField] private GameObject _blackOverlayTpl;
        [SerializeField, ReadOnly] private GameObject _blackOverlay;
        public Button btnExit;
        
        [Header("Reward section")]
        [ReadOnly] public bool ShowReward = true;
        [SerializeField] private Transform _rewardTf;

        [Header("Unit section")] 
        [SerializeField] private Tablet_RoguelikeUnitSelector _unitSelector;
        [SerializeField] private Tablet_SelectedUnitList _selectedUnitList;

        [Header("Player section")] 
        [SerializeField] private Button _btnStart;
        [SerializeField] private EndGameRewards rewardRenderer;
        [SerializeField] private RectTransform _unitAvatarsRtf;

        [Header("Enemy section")] 
        [SerializeField] private SkeletonGraphic _bossSG;
        [SerializeField] private Image _bg;
        [SerializeField] private Tablet_EnemyList _enemyList;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        private bool _isReady;

        private List<UnitConfig> _selectedUnitConfigs = new();
        private readonly Throttle _throttle = new(1);
        public List<UnitInitData> EnemiesInitInfo = new();
        public UnitInitData BossInitData = null;
        
        private List<UnitConfig> GetUnitConfigs(List<string> ids)
        {
            return ids.Select(GetUnitConfig)
                .Where(config => config != null)
                .ToList();
        }

        private UnitConfig GetUnitConfig(string id)
        {
            return Common.gameConfig.Units
                .FirstOrDefault(u => u.unitInfo.id == id);
        }

        private UnitInitData GetUnitInitConfig(UnitInitData info)
        {
            info.config = GetUnitConfig(info.id);
            return info;
        }
        
        public List<UnitInitData> GetUnitInitConfigs(List<UnitInitData> infos)
        {
            var rs = new List<UnitInitData>();
            foreach (var info in infos)
            {
                info.config = GetUnitConfig(info.id);
                rs.Add(info);
            }

            return rs;
        }

        private void Awake()
        {
            if (_pendingOverlay != null)
            {
                _pendingOverlay.SetActive(false);
            }else Logger.Error("Pending overlay not found");
            
            
        //    var parent = gameObject.transform.parent.parent.gameObject;

            _btnStart.interactable = false;
        }

        private void Start()
        {
            _btnStart.onClick.AddListener(GoToBattle);
        }

        public void InitBattle()
        {
            if (EnemiesInitInfo == null || EnemiesInitInfo.Count == 0)
            {
                Logger.Error("SetupBattle", "No enemies to setup");
                return;
            }
            
            // TODO (@dnntung): Render rewards
            if (_rewardTf != null) _rewardTf.gameObject.SetActive(ShowReward);
            
            // (@dnntung): Render enemies            
            _enemyList.Render(EnemiesInitInfo.Select(i => Common.gameConfig.Units.FirstOrDefault(u => u.unitInfo.id == i.id).unitInfo).ToList());
            var highlightedEnemyId = BossInitData?.id ?? EnemiesInitInfo.First().id;
            RenderHighlightedEnemy(highlightedEnemyId);
            
            // TODO (@dnntung): render unit selector
            _unitSelector.Render(
                selectableUnitConfigs: GetUnitConfigs(Common.gameConfig.Rougelike.PlayerData.unitSpecs.Select(u => u.id)
                    .ToList()),
                unitHps: Common.gameConfig.Rougelike.PlayerData.unitHps);
            PrePickUnits();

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
            _isReady = false;
            _selectedUnitList.RenderSlot(GameConfig.MAX_UNIT_SELECTION, _selectedUnitConfigs.Select(x => x.unitInfo.id).ToList());
            _unitSelector.CanSelect = true;

            // _unitSelector.Render(_selectedUnitConfigs.GetRange(0, Math.Min(3, _selectedUnitConfigs.Count)));
            _unitSelector.CanSelect = _selectedUnitConfigs.Count < GameConfig.MAX_UNIT_SELECTION;
            _unitSelector.OnCardChanged = HandleCardSelect;
            _selectedUnitList.OnDeselect = HandleCardDeselect;
            
            _btnStart.interactable = _selectedUnitConfigs.Count >= MIN_UNIT_SELECTION;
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
            _btnStart.interactable = _selectedUnitConfigs.Count >= MIN_UNIT_SELECTION;
            _isReady = _selectedUnitConfigs.Count >= MIN_UNIT_SELECTION; 
            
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
                _blackOverlay = Instantiate(_blackOverlayTpl, transform.root);
                var blackSceneRect = _blackOverlay.GetComponent<RectTransform>();
                var blackSceneCanvas = _blackOverlay.GetComponent<Canvas>();
                blackSceneCanvas.sortingLayerName = "RewardSubscenes";
                var transform1 = blackSceneRect.transform;
                var localPos = transform1.localPosition;
                transform1.localPosition = new Vector3(localPos.x, localPos.y, -1);

                // Save data
                Common.gameConfig.Rougelike.PlayerData.selectedUnitIds.Clear();
                Common.gameConfig.Rougelike.PlayerData.selectedUnitIds.AddRange(_selectedUnitConfigs.Select(u => u.unitInfo.id));
                Common.gameConfig.PlayingMode = GameMode.RogueLike;
                

                StartCoroutine(IE_NextScene(await  GetBattleInitData()));
                SoundManager.Instance.PlaySfx(SfxClips.ClickMain);
            });
        }
        
          private async Task<RSInitGameData> GetBattleInitData()
        {
            var battleInitData =
                new RSInitGameData()
                {
                    gameMode = GameMode.RogueLike,
                    map = InGameMap.Dungeon,
                    rougelikeData = new RSInitRougelikeData()
                    {
                        buffs = Common.gameConfig.Rougelike.GetIngameBuffs(),
                        debuffs = Common.gameConfig.Rougelike.GetIngameDebuffs(),
                        myRuneIds = Common.gameConfig.Rougelike.PlayerData.runes.Select(r => r.id).ToList(),
                        enemyRuneIds = Common.genCardList("BOT",
                                GameConfig.MAX_WAVE_DEFENSE_CARD_POOL_COUNT,
                                excludedUnitShardIds: new List<string>()
                                    { "UC-42", "UC-05", "UC-07", "UC-09", "UC-52" },
                                excludedTerrainShardIds: new List<string>()
                                    { "HC-24", "HC-64", "HC-65", "HC-66", "HC-67", "HC-10" }
                            )
                            .Select(c => c.id)
                            .ToList()
                    },
                    prioritizedCardIds = Common.gameConfig.Rougelike.PlayerData.runes
                        .Where(r => r.turnShowable != -1)
                        .Select(r => r.id)
                        .ToList()
                };

            // Process relics
            await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.SpiritboundSkull, UsageType.OnTrigger);
            await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.ParadiseCrown, UsageType.OnTrigger);

            var isBossFight = BossInitData != null;
            if (isBossFight)
            {
                await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.StrongRope, UsageType.OnTrigger);
                await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.VenomHand, UsageType.OnTrigger);
            }

            var units = GetUnitInitConfigs(await Common.gameConfig.Rougelike.GetUnitsInitInfo());
            battleInitData.rougelikeData.myUnits = units;

            // Getting final enemies (including buff/debuff stats)
            var finalEnemiesInitInfo = new List<UnitInitData>();
            battleInitData.rougelikeData.initStatusFxs = await Common.gameConfig.Rougelike.GetQueueStatusFxInitData();

            foreach (var unitInitData in EnemiesInitInfo)
            {
                finalEnemiesInitInfo.Add(
                    await Common.gameConfig.Rougelike.GetUnitAdjustedInitInfo(unitInitData, true, false, isBossFight));
            }

            battleInitData.rougelikeData.enemyUnits = GetUnitInitConfigs(finalEnemiesInitInfo);
            if (isBossFight) battleInitData.rougelikeData.boss =
                GetUnitInitConfig(
                    await Common.gameConfig.Rougelike.GetUnitAdjustedInitInfo(BossInitData, true, true, true));

            await Common.gameConfig.Rougelike.UseRelicTurn(RougelikeRelics.CageOfSouls);
            await Common.gameConfig.Rougelike.SavePlayerData();
            return battleInitData;
        }

        private IEnumerator IE_NextScene(RSInitGameData battleInitData)
        {
            yield return new WaitForSeconds(0.1f);
            
            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = battleInitData
            }, shouldCleanUpAddressable:true, forceClearPersistentAddressable: true);
        }
        
        private void LockExitBtn(bool isLocked = true)
        {
            btnExit.interactable = !isLocked;
        }
}
