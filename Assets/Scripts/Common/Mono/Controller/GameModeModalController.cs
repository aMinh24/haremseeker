using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using dnntung.Tutorial;
using HaremSeeker.Core.Messaging;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

public class GameModeModalController : MonoBehaviour
{
    public Action OnCampaignBtnClick;
    public Action OnArenaBtnClick;
    public Action OnTowerBtnClick;
    public Action<int> OnWaveDefenseBtnClick;
    public Action OnExpeditionBtnClick;

    [Header("UI")]
    public HorizontalLayoutGroup listLayout;
    public Button CampaignBtn;
    public Button ArenaBtn;
    public Button TowerBtn;
    public Button WaveDefenseBtn;
    public Button ExpeditionBtn;
    
    public Button CloseBtn;
    
    [Header("Data")] 
    private Vector3 _buttonScale;
    
    [Header("GameFeature")] 
    public List<GameFeature> GameFeatures = new List<GameFeature>();
    
    [Header("NeedNotifyFeature")] 
    public List<GameFeature> GameFeaturesNeedNotify = new List<GameFeature>();

    private void Awake()
    {
        CampaignBtn.onClick.AddListener(()=>
        {
            // CloseModal();
            OnCampaignBtnClick?.Invoke();});
        ArenaBtn.onClick.AddListener(() =>
        {
            // CloseModal();
            OnArenaBtnClick?.Invoke();
        });
        TowerBtn.onClick.AddListener(() =>
        {
            // CloseModal();
            OnTowerBtnClick?.Invoke();
        });
        WaveDefenseBtn.onClick.AddListener(() =>
        {
            // CloseModal();
            OnWaveDefenseBtnClick?.Invoke(0);
        });
        ExpeditionBtn.onClick.AddListener(() =>
        {
            // CloseModal();
            OnExpeditionBtnClick?.Invoke();
        });

        DeviceScale();
        
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, GameModeModalController>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
    }

    private ISubscription _refreshSub;
    
    private void Start()
    {
        Animate();
        ValidateGameFeature();
        CheckGameFeatureNotifyStatus();
        CheckGameRewardStatus();
    }
    
    private void DeviceScale()
    {
        if(Common.IsTablet)
        {
            var parent = gameObject.transform.parent.gameObject;
            var canvas = parent.GetComponent<Canvas>();
            // Common.FixObjectScaleByCanvas(canvas,
            //     new List<GameObject>()
            //     {
            //         CampaignBtn.gameObject, ArenaBtn.gameObject, TowerBtn.gameObject, WaveDefenseBtn.gameObject,
            //         ExpeditionBtn.gameObject
            //     });
            
            listLayout.spacing = 32f;
            _buttonScale = new Vector3(0.9f, 0.9f, 0.9f);
        }
        else
        {
            listLayout.spacing = 113f;
            _buttonScale = new Vector3(1f, 1f, 1f);
        }
        
        SetButtonScale(_buttonScale);
    }
    
    #region Animation

    private readonly List<Tween> _itemTweens = new List<Tween>();

    private void KillItemTweens()
    {
        for (int i = 0; i < _itemTweens.Count; i++)
        {
            if (_itemTweens[i] != null && _itemTweens[i].IsActive())
            {
                _itemTweens[i].Kill(false);
            }
        }
        _itemTweens.Clear();
    }

    private void Animate()
    {
        KillItemTweens();
        if (listLayout == null) return;
        foreach (Transform child in listLayout.transform)
        {
            RectTransform rt = child.GetComponent<RectTransform>();
            if (rt != null) rt.localScale = new Vector3(0f, 0f, 1f);
        }
        
        StartCoroutine(IE_ItemListsAnimDisplay(0.02f, 0.045f, _buttonScale,0.3f, true));
        
    }
    
    public IEnumerator IE_ItemListsAnimDisplay(float delayStart, float delayDisplay, Vector3 doScale, float animDuration, bool isEnableBlur = false)
    {
        yield return new WaitForSeconds(delayStart);
        if (this == null || listLayout == null) yield break;
        foreach (Transform child in listLayout.transform)
        {
            if (this == null || child == null) yield break;
            var itemRTF = child.GetComponent<RectTransform>();
            if (itemRTF == null) continue;
            itemRTF.DOKill(false);
            
            Tween tween = itemRTF.DOScale(doScale, animDuration)
                .SetEase(Ease.OutBack)
                .SetTarget(itemRTF);
            _itemTweens.Add(tween);

            yield return new WaitForSeconds(delayDisplay);
        }
    }
    
    #endregion

    private void SetButtonScale(Vector3 scale)
    {
        CampaignBtn.transform.localScale = scale;
        ArenaBtn.transform.localScale = scale;
        TowerBtn.transform.localScale = scale;
        WaveDefenseBtn.transform.localScale = scale;
        ExpeditionBtn.transform.localScale = scale;
        
        CloseBtn.transform.localScale = scale;
    }
    
    public void ValidateGameFeature()
    {
        try
        {
            foreach (var gameFeature in GameFeatures)
            {
                var isUnlocked = Common.gameConfig.GameStorage.Features.Values.Any(featureResource =>
                    featureResource.ResourceId == gameFeature.Id);

                if (Common.gameConfig.GameFeatureUnlockList.Contains(gameFeature.Id))
                {
                    Common.gameConfig.UnlockGameFeature(gameFeature);
                }
                else
                {
                    gameFeature.SetLocker(isUnlocked);
                }
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    
    private void CheckGameFeatureNotifyStatus()
    {
        Logger.Info("current mission ", JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data.Progress));

        var progress = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(progress =>
            progress.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);

        if (progress == null) return;
        
        var mission = Common.BaseTutorialMissionContentData.Mission
            .FirstOrDefault(m => m.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
        
        var currentTaskIndex = progress.GetUnFinishedTaskIndex();
        var task = mission?.CurrentLang.Tasks.ElementAtOrDefault(currentTaskIndex);

        // Reset if current task null
        if (
            task == null
        )
        {
            ValidateGameFeatureNotify(new List<string>(){""});
            return;
        }
        
        ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);
    }

    public void ValidateGameFeatureNotify(List<string> needNotifyGameObjects)
    {
        GameFeaturesNeedNotify.ForEach(gameFeature =>
        {
            print("needNotifyGameObjects " + needNotifyGameObjects);
            print("gameFeature.gameObject.name " + gameFeature.gameObject.name);
               
            gameFeature.SetNotifier(needNotifyGameObjects.Contains(gameFeature.gameObject.name));
        });
    }
    
    public async Task CheckGameRewardStatus()
    {
        TowerBtn.TryGetComponent<RewardNotifierController>(out var tNotifier);
        await tNotifier.ToggleButton(RewardNotifierController.GameModeRewardType.tower_reward);
        
        WaveDefenseBtn.TryGetComponent<RewardNotifierController>(out var wNotifier);
        await wNotifier.ToggleButton(RewardNotifierController.GameModeRewardType.wave_defense);

        wNotifier.onClick = () =>
        {
            OnWaveDefenseBtnClick?.Invoke(1);
        };
    }
    
    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    { 
        if (categories == null) return;
        if (categories.Contains(ResourceCategories.Feature))
        {
            print("RefreshDataEvent >>>");
            ValidateGameFeature();
        }
        
        if (categories.Contains(ResourceCategories.Quest))
        {
            CheckGameRewardStatus();
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        KillItemTweens();
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        KillItemTweens();
        _refreshSub?.Dispose();
        _refreshSub = null;
    }

    public void CloseModal()
    {
        if (ModalController.Instance != null)
        {
            ModalController.Instance.CloseModal(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
