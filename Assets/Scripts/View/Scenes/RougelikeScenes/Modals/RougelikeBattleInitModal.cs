using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
// using LeTai.Asset.TranslucentImage;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeBattleInitModal : MonoBehaviour
    {
        
        [Header("UI")] 
        [SerializeField] private TextMeshProUGUI _modalName;
        [SerializeField] private RougelikeUnitCardList _unitCardList;
        [SerializeField] private Button _btnStart;

        [Header("Avatars")]
        [SerializeField] private UnitAvatarSelectionList _selectionList;
        [SerializeField] private AvaEnemy _enemyAvatarTemplate;
        [SerializeField] private Transform _enemyAvatarListTF;

        [Header("Boss")] 
        [SerializeField] private ElementalSpriteRenderer _elementalBgRenderer;
        [SerializeField] private ElementalSpriteRenderer _elementalIconRenderer;
        [SerializeField] private GameObject _bossHeaderGO;
        [SerializeField] private TextMeshProUGUI _bossName;
        [SerializeField] private Image _bossElementIcon;
        [SerializeField] private Image _bossBg;
        [SerializeField] private ParticleSystem _bossFx;
        [SerializeField] private SkeletonGraphic _unitSGTemplate;
        [SerializeField] private Transform _bossTF;
        [FormerlySerializedAs("_spineSize")] [SerializeField] private float _spineScale = 2f;
        [SerializeField] private float _spineOffsetY = -32f;
        
        [Header("Rewards")]
        public bool ShowReward = true;
        [SerializeField] private Transform _rewardTf;
        
        [Header("Others")]
        [SerializeField] private GameObject _blackSceneGO;
        [SerializeField] private TextMeshProUGUI _enemyIds;        

        [FormerlySerializedAs("_bossEarthFx")]
        [Header("Colors")] 
        [SerializeField] private Color _bossEarthFxColor;
        [FormerlySerializedAs("_bossFireFx")] [SerializeField] private Color _bossFireFxColor;
        [FormerlySerializedAs("_bossWaterFx")] [SerializeField] private Color _bossWaterFxColor;
        [FormerlySerializedAs("_bossWindFx")] [SerializeField] private Color _bossWindFxColor;
        
        // >>>>>>>>>>>>>>>>>>>>
        private SkeletonGraphic _unitSG;
        private SpineAnimator _unitSA;
        private GameObject _unitGO;
        [HideInInspector] public List<UnitInitData> EnemiesInitInfo;
        [HideInInspector] public UnitInitData BossInitData;
        private List<string> _selectedUnitIds = new List<string>();
        private bool _isStarting = false;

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

        public List<UnitInitData> GetUnitConfigs(List<UnitInitData> infos)
        {
            var rs = new List<UnitInitData>();
            foreach (var info in infos)
            {
                info.config = GetUnitConfig(info.id);
                rs.Add(info);
            }

            return rs;
        }

        public void StartBattle()
        {
            StartCoroutine(IE_StartBattle());
        }

        public void Back()
        {
            ModalController.Instance?.CloseModal();
        }

        private void Awake()
        {
            _unitCardList.OnCardChanged = HandleCardSelect;
            _btnStart.interactable = false;
        }

        private void Start()
        {
            _selectionList.Render();
        }

        public void InitBattle()
        {
            _rewardTf?.gameObject.SetActive(ShowReward);

            _enemyIds.gameObject.SetActive(RougelikeController.IsInDebugMode);
            if (RougelikeController.IsInDebugMode)
            {
                _enemyIds.text = "";
                foreach (var unitInitData in EnemiesInitInfo)
                {
                    _enemyIds.text += unitInitData.id;
                    _enemyIds.text += "\n";
                }
                if (BossInitData != null) _enemyIds.text += $"(BOSS) {BossInitData.id}";
            }
            RenderEnemies();
            // RenderRewards();
            var highlightedEnemyId = BossInitData?.id ?? EnemiesInitInfo.First().id;
            RenderHighlightedEnemy(highlightedEnemyId);
            _unitCardList.RenderUnits(
                selectableUnitConfigs: GetUnitConfigs(Common.gameConfig.Rougelike.PlayerData.unitSpecs.Select(u => u.id).ToList()),
                unitHps: Common.gameConfig.Rougelike.PlayerData.unitHps);

        }

        private void RenderEnemies()
        {
            
            // Render rougelike enemies
            EnemiesInitInfo.ForEach(info =>
            {
                var enemy = Common.gameConfig.Units.First(x => x.unitInfo.id == info.id);
                var enemyAvatar = Instantiate(_enemyAvatarTemplate, _enemyAvatarListTF);
                enemyAvatar.gameObject.SetActive(true);
                enemyAvatar.transform.localScale = new Vector3(1f, 1f, 1f);
                
                // override z index
                enemyAvatar.transform.localPosition =
                    new Vector3(enemyAvatar.transform.localPosition.x, enemyAvatar.transform.localPosition.y, 0);
                enemyAvatar.enemy = enemy;
            });
        }

        private void HandleCardSelect(UnitConfig config, bool isSelected)
        {
            var hasChanged = false;
            Logger.Info("HandleCardSelect",
                $"{config.unitInfo.id} | {isSelected.ToString()} | {_selectedUnitIds.Count}");
            switch (isSelected)
            {
                case true when _selectedUnitIds.Count < GameConfig.MAX_UNIT_SELECTION:
                    Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitIds.Add(config.unitInfo.id);
                    hasChanged = true;
                    break;
                case false when _selectedUnitIds.Count <= GameConfig.MAX_UNIT_SELECTION:
                    Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
                    _selectedUnitIds.Remove(config.unitInfo.id);
                    hasChanged = true;
                    break;
                default:
                    Logger.Warning("HandleCardSelect", "Cannot add more card!");
                    break;
            }
            
            _unitCardList.CanSelect = _selectedUnitIds.Count < GameConfig.MAX_UNIT_SELECTION;
            _btnStart.interactable = _selectedUnitIds.Count > 0;
            if (hasChanged)
            {
                _selectionList.Render(_selectedUnitIds);
            }
        }

        private IEnumerator IE_StartBattle()
        {
            if (_isStarting)
                yield break;
            _isStarting = true;
            
            // var stageDataInMode = _stage.mode[Common.gameConfig.Campaign.PlayerData.currentPlayingMode];
            var blackScene = Instantiate(_blackSceneGO, transform);
            var blackSceneCanvas = blackScene.GetComponent<Canvas>();
            blackSceneCanvas.sortingLayerName = "RewardSubscenes";
            // var img = blackScene.transform.GetComponent<TranslucentImage>();
            // var tw = img.DOColor(Color.black, 1f);
            // yield return tw.WaitForCompletion();
            
            // setup rougelike data before battle
            Common.gameConfig.Rougelike.PlayerData.selectedUnitIds.Clear();
            Common.gameConfig.Rougelike.PlayerData.selectedUnitIds.AddRange(_selectedUnitIds);

            var task = GetBattleInitData();
            yield return new WaitUntil(() => task.IsCompleted);
            var battleInitData = task.Result;

            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData =battleInitData 
            }, forceClearPersistentAddressable: true);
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
                                excludedUnitShardIds: new List<string>() { "UC-42", "UC-05", "UC-07", "UC-09", "UC-52"},
                                excludedTerrainShardIds: new List<string>() { "HC-24", "HC-64", "HC-65", "HC-66", "HC-67", "HC-10"}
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
                await  Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.StrongRope, UsageType.OnTrigger);
                await  Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.VenomHand, UsageType.OnTrigger);
            }
            var units = GetUnitConfigs(await Common.gameConfig.Rougelike.GetUnitsInitInfo());
            battleInitData.rougelikeData.myUnits = units;

            // Getting final enemies (including buff/debuff stats)
            var finalEnemiesInitInfo = new List<UnitInitData>();
            battleInitData.rougelikeData.initStatusFxs =  await Common.gameConfig.Rougelike.GetQueueStatusFxInitData();
            
            foreach (var unitInitData in EnemiesInitInfo)
            {
                finalEnemiesInitInfo.Add(await Common.gameConfig.Rougelike.GetUnitAdjustedInitInfo(unitInitData, true, false, isBossFight));
            }
            // Getting boss
            if (isBossFight) {
                finalEnemiesInitInfo.Add(await Common.gameConfig.Rougelike.GetUnitAdjustedInitInfo(BossInitData, true, true, true));
            }
            battleInitData.rougelikeData.enemyUnits = GetUnitConfigs(finalEnemiesInitInfo);

            await Common.gameConfig.Rougelike.UseRelicTurn(RougelikeRelics.CageOfSouls);
            await Common.gameConfig.Rougelike.SavePlayerData();
            return battleInitData;
        }

        private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
        {
            // load skeleton
            yield return new WaitForEndOfFrame();
            _unitGO = Instantiate(_unitSGTemplate.gameObject, _bossTF);
            _unitGO.gameObject.SetActive(true);
            _unitGO.transform.localPosition = new Vector3(
                _unitGO.transform.localPosition.x,
                _unitGO.transform.localPosition.y + _spineOffsetY, 
                0);
            _unitGO.transform.localScale = new Vector3(_spineScale * -1, _spineScale, _spineScale);
            // var unitRT = _unitGO.GetComponent<RectTransform>();
            //
            // unitRT.anchoredPosition = new Vector3(0f, posY, 0f);
            
            _unitSG = _unitGO.GetComponent<SkeletonGraphic>();
            
            // _unitSA = new SpineAnimator(asset, this.transform, true);
            // _unitSA.SetAnimation("idle");
            // _unitSA.setSkin(0);
            // _unitSA.Reload();
            
            _unitSG.Initialize(true);
            _unitSG.skeletonDataAsset = asset;
            _unitSG.AnimationState.TimeScale = 1f;
            _unitSG.AnimationState.SetAnimation(0,"idle", true);
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        private void RenderHighlightedEnemy(string enemyId)
        {
            // render enemy spine
            var highlightedEnemy = Common.gameConfig.Units.First(x => x.unitInfo.id == enemyId);
            //
            // bossLv.gameObject.SetActive(false);
            // // storyText.text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Donec vitae leo sapien. Etiam iaculis at leo non elementum.";
            // // BossStoryShort.text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Donec vitae leo sapien. Etiam iaculis at leo non elementum.";
            // storyText.text = highlightedEnemy.unitInfo.story;
            // BossStoryShort.text = highlightedEnemy.unitInfo.story;
            //
            _bossHeaderGO.SetActive(highlightedEnemy.unitInfo.isBoss);
            _bossName.text = highlightedEnemy.unitInfo.LocaleDisplayData.name;
            SetElemental((int)highlightedEnemy.unitInfo.element);
            SetBossElementalBg((int)highlightedEnemy.unitInfo.element);
            if (highlightedEnemy.unitInfo.isBoss) SetBossElementalFx(highlightedEnemy.unitInfo.element);
            RenderEnemySpine(highlightedEnemy);

            // // Recalculate child size
            // LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)bossInfoTitle.transform);
        }
        


        private void SetBossElementalFx(ElementType elementType)
        {
            _bossFx.gameObject.SetActive(true);
            Color color = Color.white;
            switch (elementType)
            {
                case ElementType.Fire:
                {
                    color = _bossFireFxColor;
                    break;
                }
                case ElementType.Earth:
                {
                    color = _bossEarthFxColor;
                    break;
                }
                case ElementType.Water:
                {
                    color = _bossWaterFxColor;
                    break;
                }
                case ElementType.Wind:
                {
                    color = _bossWindFxColor;
                    break;
                }
            }

            var main = _bossFx.main;
            main.startColor = color;
        }

        private void RenderEnemySpine(UnitConfig config)
        {
            if (config == null) return;
            StartCoroutine(Common.loadSkeleton(
                config.unitInfo.skeletonAssetUri,
                (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset))));
        }

        private void SetBossElementalBg(int index)
        {
            _elementalBgRenderer.RenderElemental(_bossBg, index, () =>
            {
                _bossBg.color = Color.white;
            });
            // string spriteLocalPath = null;
            // switch (index)
            // {
            //     case 1:
            //         spriteLocalPath = "Campaign/BossBG/bgr.battle-tho.png";
            //         break;
            //     case 2:
            //         spriteLocalPath = "Campaign/BossBG/bgr.battle-thuy.png";
            //         break;
            //     case 3:
            //         spriteLocalPath = "Campaign/BossBG/bgr.battle-hoa.png";
            //         break;
            //     case 4:
            //         spriteLocalPath = "Campaign/BossBG/bgr.battle-phong.png";
            //         break;
            // }

            // if (spriteLocalPath == null) return;
            // StartCoroutine(Common.loadSprite(spriteLocalPath, (image, data, sprite) =>
            // {
            //     _bossBg.gameObject.SetActive(true);
            //     _bossBg.sprite = sprite;
            //     _bossBg.color = Color.white;
            // }));
        }

        private void SetElemental(int index)
        {
            // string spriteLocalPath = null;
            // switch (index)
            // {
            //     case 1:
            //         spriteLocalPath = "hero info/icon-earth.png";
            //         break;
            //     case 2:
            //         spriteLocalPath = "hero info/icon-water.png";
            //         break;
            //     case 3:
            //         spriteLocalPath = "hero info/icon-fire.png";
            //         break;
            //     case 4:
            //         spriteLocalPath = "hero info/icon-wind.png";
            //         break;
            // }

            // render element
            _elementalIconRenderer.RenderElemental(_bossElementIcon, index, () =>
            {
                _bossElementIcon.color = Color.white;
            });
            // StartCoroutine(Common.loadSprite(spriteLocalPath, (image, data, sprite) =>
            // {
            //     bossElementImg.gameObject.SetActive(true);
            //     bossElementImg.sprite = sprite;
            //     bossElementImg.preserveAspect = true;
            //     bossElementImg.color = Color.white;
            // }));
        }
    }
}