using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PolyAndCode.UI;
using HaremSeeker.Contracts;
public class CivicCentreLevel : MonoBehaviour,IRecyclableScrollRectDataSource
{
    public GameObject Loader;
    public RpcHero rpcHero;
    public Dictionary<string, RpcAchievements> RewardList;
    public GameObject rewardPrefabs;
    public Transform rewardListTrans;
    public TextMeshProUGUI levelHero;
    public List<RewardHeroItem> rewardHeroItems;
    public ProgressBarController progressBarController;
    public GameObject groupLevelHero;
    public PageNavigation navigation;

    [SerializeField]
    RecyclableScrollRect _recyclableScrollRect;

    [SerializeField]
    private int _dataLength;
    
    private readonly Throttle _throttle = new Throttle(1);

    public int currentIndex = 1;
    private void Awake()
    {
        if (_recyclableScrollRect != null)
        {
            _recyclableScrollRect.DataSource = this;
            _recyclableScrollRect.SelfInitialize = false;
        }

        if (Loader != null)
        {
            var canvasLoader = Loader.GetComponent<Canvas>();
            if (canvasLoader != null)
            {
                canvasLoader.sortingLayerName = "Modals";
                canvasLoader.overrideSorting = true;
                canvasLoader.sortingOrder = 10;
            }
            Loader.SetActive(true);
        }

        if (rewardListTrans != null)
        {
            _itemRTF = rewardListTrans.GetComponent<RectTransform>();
        }
    }
    private async void Start()
    {
        try
        {
            await GetRewardList();
            _dataLength = (RewardList == null || RewardList.Count == 0)
                ? 0
                : RewardList.Values.FirstOrDefault()?.Achievements?.Count() ?? 0;

            await GetHero();
            SetDataCurrentLevel();

            if (_recyclableScrollRect != null)
            {
                _recyclableScrollRect.horizontalScrollbar = null;
                _recyclableScrollRect.Initialize(this);
                int currentLvl = Common.gameConfig?.Owner?.wallet?.level ?? 0;
                if (currentLvl > 5 && _dataLength > 0)
                {
                    _recyclableScrollRect.JumpToCell(Mathf.Clamp(currentLvl - 2, 0, _dataLength - 1));
                }
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        finally
        {
            if (Loader != null) Loader.SetActive(false);
        }
    }

    public int index = 0;
    public int countScrol = 1;
    public async Task GetRewardList()
    {
        RewardList = await FetchListHeroLevel();
    }
    public async Task GetHero()
    {
        rpcHero = await FetchHero();
    }

    public void SetDataCurrentLevel()
    {
        if (groupLevelHero != null) groupLevelHero.SetActive(true);

        var wallet = Common.gameConfig?.Owner?.wallet;
        var level = rpcHero != null ? rpcHero.Level : (wallet?.level ?? 0);
        if (levelHero != null) levelHero.text = level.ToString();

        var value = wallet?.xp ?? 0;
        var nextXp = rpcHero?.NextXp ?? 0;
        if (progressBarController != null)
        {
            var ratio = nextXp > 0 ? Mathf.Clamp01((float)value / nextXp) : 0f;
            progressBarController.SetProgress(ratio);
            progressBarController.labelText = nextXp > 0
                ? $"{Math.Min(value, nextXp)}/{nextXp}"
                : $"{value}/0";
        }
        print($"Cur: Level : {wallet?.level ?? 0} ");
        print($"Cur: exp : {value} next-xp: {nextXp} ");
    }
    
    private async Task<Dictionary<string, RpcAchievements>> FetchListHeroLevel()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.ListHeroLevelAchievement(Common.gameConfig.Session);
            Logger.Info("rs quest", JsonConvert.SerializeObject(rs));
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }

    private async  Task<RpcHero> FetchHero()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.GetHero(Common.gameConfig.Session);
            Logger.Info("rs quest", JsonConvert.SerializeObject(rs));
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }
    public bool IsMoving = false;
    private RectTransform _itemRTF;
    public void doMove(bool isLeft, int step = 1, bool animate = true)
    {
        if (IsMoving) return;
        IsMoving = true;

        var anchorX = _itemRTF.anchoredPosition.x + (620 * step);
        if (isLeft) anchorX = _itemRTF.anchoredPosition.x - (620 * step);

        if (!animate)
        {
            _itemRTF.anchoredPosition = new Vector2(anchorX, _itemRTF.anchoredPosition.y);
            IsMoving = false;
            return;
        }

        var tweenerCore = _itemRTF.DOAnchorPosX(anchorX, 0.1f).SetEase(Ease.Linear);
        tweenerCore.onComplete = CompleteMoving;
    } 
    public void CompleteMoving()
    {
        IsMoving = false;
    }
    
    #region DATA-SOURCE

    /// <summary>
    /// Data source method. return the list length.
    /// </summary>
    public int GetItemCount()
    {
        return RewardList?.Values?.FirstOrDefault()?.Achievements?.Count() ?? 0;
    }

    /// <summary>
    /// Data source method. Called for a cell every time it is recycled.
    /// Implement this method to do the necessary cell configuration.
    /// </summary>
    public void SetCell(ICell cell, int index)
    {
      
        var rewardItem = cell as RewardHeroItem;
        var achievements = RewardList?.Values?.FirstOrDefault()?.Achievements;
        if (rewardItem == null || achievements == null) return;
        var listAchievements = achievements.ToList();
        if (index < 0 || index >= listAchievements.Count) return;
        var achievement = listAchievements[index];
        rewardItem.slotPosition = index;
        rewardItem.Reward = achievement;
        rewardItem.SetData();
        rewardHeroItems.Add(rewardItem);
        if (QuestManager.CheckIsClaimed(achievement))
        {
            rewardItem.State = RewardHeroState.Claimed;
            // rewardItem.claimButton.SetActive(false);
            // rewardItem.iconNotice.SetActive(false);
            // rewardItem.claimButton.GetComponent<Button>().interactable = false;
            //
            // foreach (var resource in rewardItem.resourceHeroItems)
            // {
            //     resource.CheckIconActive();
            // }
        }
        if (Loader != null) Loader.SetActive(false);
    }
    #endregion
    
}
