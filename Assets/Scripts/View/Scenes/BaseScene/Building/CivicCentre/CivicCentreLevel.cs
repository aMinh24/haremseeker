using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using HaremSeeker.Offline;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PolyAndCode.UI;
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
        _recyclableScrollRect.DataSource = this;
        _recyclableScrollRect.SelfInitialize = false;
        
       var canvasLoader =  Loader.GetComponent<Canvas>();
       canvasLoader.sortingLayerName = "Modals";
       canvasLoader.overrideSorting = true;
       canvasLoader.sortingOrder = 10;
       
       _itemRTF = rewardListTrans.GetComponent<RectTransform>();
       Loader.SetActive(true);
    }
    private async void Start()
    {
        await GetRewardList();
        _dataLength = RewardList.Values.First().Achievements.Count();
        await GetHero();
        SetDataCurrentLevel();  
        _recyclableScrollRect.horizontalScrollbar = null;
        _recyclableScrollRect.Initialize(this);
        int currentLvl = Common.gameConfig.Owner.wallet.level;
        if(currentLvl>5)_recyclableScrollRect.JumpToCell(currentLvl-2);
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
        groupLevelHero.SetActive(true);
        levelHero.text = rpcHero.Level.ToString();
        int value = Common.gameConfig.Owner.wallet.xp;
        progressBarController.SetProgress((float) value  / rpcHero.NextXp);
        progressBarController.labelText = $"{Math.Min(value, rpcHero.NextXp)}/{rpcHero.NextXp}";
        print($"Cur: Level : {Common.gameConfig.Owner.wallet.level} "); 
        print($"Cur: exp : {Common.gameConfig.Owner.wallet.xp} next-xp: {rpcHero.NextXp} ");     
    }
    
    private async Task<Dictionary<string, RpcAchievements>> FetchListHeroLevel()
    {
        try
        {
            var rs = await ServerController.Instance.Rpc.ListHeroLevelAchievement(Common.gameConfig.Session);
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
            var rs = await ServerController.Instance.Rpc.GetHero(Common.gameConfig.Session);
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
        Loader.SetActive(false);
    }
    #endregion
    
}
