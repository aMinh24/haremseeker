using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game;
// using LeTai.Asset.TranslucentImage;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

public class CampaignModeModal : MonoBehaviour
{

    [Button]
    private void TestAction()
    {
        foreach (var item in _selectedUnitConfigs)
        {
            print($"item {item.resource} {item.unitInfo.id} {item.cards.Count} ");
        }

        print("hello");
    }

    [Header("UI")] public TextMeshProUGUI modalName;

    public Button startBtn;

    // public ArenaModeCardGroups cardSelector;
    public UnitCardList cardList;

    [Header("Avatars")] public List<Image> avatars;
    public Sprite defaultAvatar;

    [Header("Storyboard")] public GameObject Storyboard;
    public TextMeshProUGUI storyText;
    public GameObject blackScenePrefab;
    public GameObject avaEnemyPrefab;
    public Transform avaEnemyTF;

    [Header("Modes")] public List<CampaignModeSelector> modeSelectors;

    public Sprite checkboxChecked;
    public Sprite checkboxUnchecked;

    [Header("Boss")] public GameObject BossInfo;
    public GameObject BossInfoTitle;
    public TextMeshProUGUI BossName;
    public Text BossLv;
    public TextMeshProUGUI BossStoryShort;
    public Image BossBg;
    public Image BossElementImg;
    public ParticleSystem BossFx;
    private GameObject blackScene;
    public GameObject skeletonUnitPrefab;
    public Transform unitTrans;

    [Header("Reward")] public List<Image> rewardIcons;
    public TextMeshProUGUI rewardTitle;

    // >>>>>>>>>>>>>>>>>>>>
    private SkeletonGraphic skeletonUnit;
    private SpineAnimator unitSA;
    private GameObject unitObj;
    private string animName = null;
    private string _stageId;
    private CampaignStageV2 _stage;
    private bool _canPlay;

    private bool _isReady = false;
    
    private List<UnitConfig> _selectedUnitConfigs = new List<UnitConfig>();
    
    private readonly Throttle _throttle = new Throttle(1);

    private void RenderEnemies()
    {
        _stage.enemyIds.ForEach(id =>
        {
            var enemy = Common.gameConfig?.Units?.FirstOrDefault(x => x?.unitInfo != null && x.unitInfo.id == id);
            if (enemy == null) return;
            var obj = Instantiate(avaEnemyPrefab);
            obj.transform.SetParent(avaEnemyTF);
            obj.transform.localScale = new Vector3(1f, 1f, 1f);
            obj.transform.localPosition = new Vector3(obj.transform.localPosition.x, obj.transform.localPosition.y, 0);
            var avaEnemy = obj.transform.GetComponent<AvaEnemy>();
            avaEnemy.enemy = enemy;
        });
    }

    private async void RenderRewards(CampaignStageMode mode = CampaignStageMode.Easy)
    {
        var modeByCampaignMode = new Dictionary<CampaignStageMode, string>()
        {
            { CampaignStageMode.Easy, "easy" },
            { CampaignStageMode.Normal, "normal" },
            { CampaignStageMode.Hard, "hard" },
        };
        var MAX_TILE_COUNT = 3;
        var currentTileCount = 1;
        var rewardIds = new List<string>();
        try
        {
            var rs = await ServerController.Instance?.RpcClient.CampaignReward(
                Common.gameConfig.Session,
                Common.gameConfig.Campaign.CurrentMap.id,
                _stage.id, modeByCampaignMode[mode], false);
            foreach (var id in rs.Keys)
            {
                if (rewardIds.Contains(id)) continue;
                rewardIds.Add(id);
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            rewardIds = new List<string>();
        }
  
        // var stageDataInMode = _stage.mode[mode];

        // Get all distinct rewards (including rewards by rank) 
        // stageDataInMode.rewards.ForEach(item =>
        // {
        //     if (rewardIds.Contains(item.Id)) return;
        //     rewardIds.Add(item.Id);
        // });
   

        // var REWARD_RANKS = new Dictionary<CampaignRank, List<RewardWithDropRate>>
        // {
        //     [CampaignRank.D] = Common.GetValueOrDefault(stageDataInMode.rewardsByRank, CampaignRank.D),
        //     [CampaignRank.C] = Common.GetValueOrDefault(stageDataInMode.rewardsByRank, CampaignRank.C),
        //     [CampaignRank.B] = Common.GetValueOrDefault(stageDataInMode.rewardsByRank, CampaignRank.B),
        //     [CampaignRank.A] = Common.GetValueOrDefault(stageDataInMode.rewardsByRank, CampaignRank.A),
        //     [CampaignRank.S] = Common.GetValueOrDefault(stageDataInMode.rewardsByRank, CampaignRank.S)
        // };
        //
        // REWARD_RANKS.Values.ToList().ForEach((rewardInRank =>
        // {
        //     if (rewardInRank == null) return;
        //
        //     rewardInRank.ForEach(item =>
        //     {
        //         if (rewardIds.Contains(item.Id)) return;
        //         rewardIds.Add(item.Id);
        //     });
        // }));

        foreach (var reward in rewardIds.TakeWhile(t => currentTileCount <= MAX_TILE_COUNT).Select(t => Common.gameConfig.Resources.FirstOrDefault(item => item.id == t)).Where(reward => reward != null))
        {
            // OLD - render icon if there is no icon yet; else display the previous one (missing logic: must check whether the reward is new or not)
            // if (rewardIcons[index].sprite == null )
            // {
            //     await RenderResourceIconInRewardTile(reward.id, rewardIcons[currentTileCount - 1]);
            // } else {
            //     rewardIcons[index].gameObject.SetActive(true);
            // }
            
            // NEW - always render icon 
            await RenderResourceIconInRewardTile(reward.id, rewardIcons[currentTileCount - 1]);
            currentTileCount++;
        }

        // Hide empty reward slot (i.e: stage with 1,2 reward items)
        if (currentTileCount > MAX_TILE_COUNT) return;
        for (var index = currentTileCount - 1; index < MAX_TILE_COUNT; index++)
        {
            rewardIcons[index].gameObject.SetActive(false);
        }
    }

    private IEnumerator RenderResourceIconInRewardTile(string rewardId, Image imgObj)
    {
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId,imgObj));
        if(imgObj.sprite != null){
            imgObj.gameObject.SetActive(true);
        }
    }

    private void Start()
    {
        Common.gameConfig.GameStorage.gameGuideState = 8;
        
        Storyboard.SetActive(false);
        PrePickUnits();
        SetMode(Common.gameConfig.Campaign.PlayerData.currentPlayingMode);
    }

    private void SetMode(CampaignStageMode mode)
    {
        Common.gameConfig.Campaign.PlayerData.currentPlayingMode = mode;
        for (var index = 0; index < modeSelectors.Count; index++)
        {
            var isActive = index == (int)mode;
            modeSelectors[index].isSelected = isActive;
        }

        rewardTitle.text = mode switch
        {
            CampaignStageMode.Easy => LanguageKeys.CampaignEasyModeReward.Text(),
            CampaignStageMode.Normal => LanguageKeys.CampaignNormalModeReward.Text(),
            CampaignStageMode.Hard => LanguageKeys.CampaignHardModeReward.Text(),
            _ => rewardTitle.text
        };

        RenderRewards(mode);
    }
    public void SetEasyMode()
    {
        SetMode(CampaignStageMode.Easy);
    }
    public void SetNormalMode()
    {
        SetMode(CampaignStageMode.Normal);
    }
    public void SetHardMode()
    {
        SetMode(CampaignStageMode.Hard);
    }

    private bool isCanStart = false;
    private void Update()
    {
        _isReady = _selectedUnitConfigs.Count == 3;
        ToggleStartBtn(_isReady);
    }
    
    private void ToggleStartBtn(bool canStart)
    {
        if (startBtn == null)
        {
            throw new Exception("No start btn found!");
        }
        if (startBtn.interactable != canStart)
        {
            startBtn.interactable = canStart;
        }
        
    }

    private void PrePickUnits()
    {
        var availableUnits = Common.gameConfig.Campaign.Units;
        if (availableUnits.Count >= 3)
        {
            _isReady = true;
            _selectedUnitConfigs = GameStorage.GetGameUnits(availableUnits.Select(x=>x.resource.Id).ToList());
            RenderUnits();
            cardList.CanSelect = true;
        }
        else
        {
            _isReady = false;
            cardList.CanSelect = true;
        }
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
        cardList.RenderUnits(selectedUnits);
        cardList.CanSelect = _selectedUnitConfigs.Count < 3;
        cardList.OnCardChanged = HandleCardSelect;
        // cardList.IsDisabled = hasCampaignUnit;
    }

    private void RenderUnits()
    {
        for (var index = 0; index < avatars.Count; index++)
        {
            if (index >= _selectedUnitConfigs.Count)
            {
                avatars[index].sprite = defaultAvatar;
                continue;
            }

            var config = _selectedUnitConfigs[index];
            StartCoroutine(Common.RenderUnitAvatar(config.unitInfo.id, avatars[index]));
        }
    }

    private void HandleCardSelect(UnitConfig config, bool isSelected)
    {
        var hasChanged = false;
        Logger.Info("HandleCardSelect", $"{config.unitInfo.id} | {isSelected.ToString()} | {_selectedUnitConfigs.Count}");
        switch (isSelected)
        {
            case true when _selectedUnitConfigs.Count < 3:
                Logger.Info("HandleCardSelect", $"Adding {config.unitInfo.LocaleDisplayData.name}");
                _selectedUnitConfigs.Add(config);
                hasChanged = true;
                break;
            case false when _selectedUnitConfigs.Count <= 3:
                Logger.Info("HandleCardSelect", $"Removing {config.unitInfo.LocaleDisplayData.name}");
                var index = _selectedUnitConfigs.FindIndex(u => u.unitInfo.id == config.unitInfo.id);
                if (index > -1)
                {
                    _selectedUnitConfigs.RemoveAt(index);
                }
                hasChanged = true;
                break;
            default:
                Logger.Warning("HandleCardSelect", "Cannot add more card!");
                break;
        }

        // Logger.Info("Selected units:");
        // foreach (var selectedUnitConfig in _selectedUnitConfigs)
        // {
        //     Logger.Info(selectedUnitConfig.unitInfo.id, selectedUnitConfig.resource.Id);
        // }
        cardList.CanSelect = _selectedUnitConfigs.Count < 3;
        if (hasChanged)
        {
            RenderUnits();
        }
    }
    public void CloseCampaignModeModal()
    {
        ModalController.Instance.CloseModal();
    }

    public async void GoToBattle()
    {
        if (!_isReady)
            return;
        
        _throttle.Run(async () =>
        {
            blackScene = Instantiate(blackScenePrefab, transform.root);
            var blackSceneRect = blackScene.GetComponent<RectTransform>();
            var blackSceneCanvas = blackScene.GetComponent<Canvas>();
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

    private IEnumerator IE_NextScene()
    {
        var stageDataInMode = _stage.mode[Common.gameConfig.Campaign.PlayerData.currentPlayingMode];
        // var img = blackScene.transform.GetComponent<TranslucentImage>();
        // Tween tw = img.DOColor(Color.black, 1f);
        // yield return tw.WaitForCompletion();

        yield return new WaitForSeconds(0.1f);

        Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
        {
            initGameData = new RSInitGameData()
            {
                gameMode = GameMode.Campaign,
                map = (InGameMap) _stage.mapIndex,
                campaignStageData = new RSInitCampaignData
                {
                    myUnits = Common.gameConfig.Campaign.Units,
                    enemyUnits = Common.gameConfig.Campaign.Enemies,
                    increasedPower = stageDataInMode.powerMultiplier,
                    cards = stageDataInMode.cards,
                    type = (RSInitCampaignModeType) Common.gameConfig.Campaign.PlayerData.currentPlayingMode
                }
            }
        }, true, forceClearPersistentAddressable: true);
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
    {
        yield return new WaitForEndOfFrame();
        unitObj = Instantiate(skeletonUnitPrefab);
        unitObj.transform.SetParent(unitTrans);
        unitObj.transform.localPosition = new Vector3(
            unitObj.transform.localPosition.x,
            unitObj.transform.localPosition.y, 0);
        const float size = 2f;
        unitObj.transform.localScale = new Vector3(size * -1, size, size);
        var unitRT = unitObj.GetComponent<RectTransform>();

        const float posY = -120f;
        unitRT.anchoredPosition = new Vector3(0f, posY, 0f);

        skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();

        unitSA = new SpineAnimator(asset, this.transform, true);
        unitSA.SetAnimation("idle");
        unitSA.setSkin(0);
        unitSA.Reload();

        skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;

        skeletonUnit.AnimationState.TimeScale = 1f;
        animName = unitSA.skeletonAnimation.AnimationState.ToString();
        skeletonUnit.AnimationState.SetAnimation(0, animName, true);
        yield return new WaitForEndOfFrame();
    }

    public void SetupStage(CampaignStageV2 stage)
    {
        _stageId = stage.id;
        _stage = stage;

        modalName.text = _stage.LocaleDisplayData.name;
        SetPlayedMode();
        RenderEnemies();
        // RenderRewards();

        Logger.Info(JsonConvert.SerializeObject(stage.enemyIds));

        var highlightedEnemyId = stage.bossId ?? stage.enemyIds[0];
        if (string.IsNullOrEmpty(highlightedEnemyId)) highlightedEnemyId = stage.enemyIds[0];
        RenderHighlightedEnemy(highlightedEnemyId);
    }

    public void SetPlayedMode()
    {
        var playedModeObj = Common.gameConfig.Campaign.PlayingStage.playedData.dataByMode;
        var playedModes = playedModeObj.Select(mode => mode.Key).ToList();
        
        for (var index = 0; index < modeSelectors.Count(); index++)
        {
            if (playedModes.Contains((CampaignStageMode)index))
            {
                modeSelectors[index].checkBox.sprite = checkboxChecked;
            }
            else
            {
                modeSelectors[index].checkBox.sprite = checkboxUnchecked;
            }
        }
    }

    private void RenderHighlightedEnemy(string enemyId)
    {
        Logger.Info(enemyId);
        var highlightedEnemy = Common.gameConfig.Units.FirstOrDefault(x => x.unitInfo.id == enemyId);
        if (highlightedEnemy == null) return;

        BossName.text = highlightedEnemy.unitInfo.LocaleDisplayData.name;
        BossLv.gameObject.SetActive(false);
        // storyText.text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Donec vitae leo sapien. Etiam iaculis at leo non elementum.";
        // BossStoryShort.text = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Donec vitae leo sapien. Etiam iaculis at leo non elementum.";
        storyText.text = highlightedEnemy.unitInfo.story;
        BossStoryShort.text = highlightedEnemy.unitInfo.story;

        SetElemental((int)highlightedEnemy.unitInfo.element);
        SetBossBgByElemental((int)highlightedEnemy.unitInfo.element);
        BossInfo.SetActive(true);
        RenderEnemySpine(enemyId);

        // Recalculate child size
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)BossInfoTitle.transform);
    }
    private void RenderEnemySpine(string enemyId)
    {
        var config = Common.gameConfig.Units.FirstOrDefault(item => item.unitInfo.id == enemyId);
        if (config == null) return;
        StartCoroutine(Common.loadSkeleton(
            config.unitInfo.skeletonAssetUri,
            (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset))));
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
            BossBg.gameObject.SetActive(true);
            BossBg.sprite = sprite;
            BossBg.color = Color.white;
        }));

    }

    private void SetElemental(int index)
    {
        string spriteLocalPath = null;
        switch (index)
        {
            case 1:
                spriteLocalPath = "hero info/icon-earth.png";
                break;
            case 2:
                spriteLocalPath = "hero info/icon-water.png";
                break;
            case 3:
                spriteLocalPath = "hero info/icon-fire.png";
                break;
            case 4:
                spriteLocalPath = "hero info/icon-wind.png";
                break;
        }

        StartCoroutine(Common.loadSprite(spriteLocalPath, (image, data, sprite) =>
        {
            BossElementImg.gameObject.SetActive(true);
            BossElementImg.sprite = sprite;
            BossElementImg.preserveAspect = true;
            BossElementImg.color = Color.white;
        }));
    }
    public void OpenStoryboard()
    {
        Storyboard.SetActive(true);
        BossInfo.SetActive(false);
    }
    public void CloseStoryboard()
    {
        Storyboard.SetActive(false);
        BossInfo.SetActive(true);
    }

    private async Task<bool> SetupBeforeBattle()
    {
        if (cardList.IsDisabled) return true;
        
        cardList.IsDisabled = true;
        Common.gameConfig.Campaign.Units = _selectedUnitConfigs;
        Common.gameConfig.Campaign.PlayerData.unitHpPercentages = new List<float> { 1f, 1f, 1f };
            
        await Common.gameConfig.Campaign.SavePlayerRecentMap();
        return true;
    }

}
