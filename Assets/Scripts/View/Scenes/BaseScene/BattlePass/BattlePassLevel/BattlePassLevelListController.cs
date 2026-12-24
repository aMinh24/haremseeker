using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BattlePassLevelListController : MonoBehaviour
{
    public QuestCategories QuestCategory;
    public Transform ListTrans;
    public GameObject BattlePassTierPrefab;

    public ProgressBarController progressBarController;

    private Dictionary<string, BattlePassLevelGroupController> _BattlePassLevelGroupList = new Dictionary<string, BattlePassLevelGroupController>();

    public ContentFitterRefresh ContentFitterRefresh;

    public GameObject Loader;

    public BattlePassController BattlePassController;

    public Slider ScrollViewSlider;
    
    public List<BattlePassLevel> BattlePassLevelList;
    
    public BattlePass BattlePass;

    public RpcAchievement NeedReloadedItem = null;

    private bool _progressBarInitSetup = false;

    private bool _init;

    private int _currentLevel;

    private void Awake()
    {
        progressBarController.SetFx(false);
        // ScrollViewSlider.value = 0;
    }
    
    public async Task Reload(bool refresh = false, bool init = false)
    {
        Logger.Info("BP Reload", $"BPLevelListController | is init {init}");
        Loader.SetActive(init);
        await RefreshUI(refresh, init);
    }

    private async Task RefreshUI(bool refresh, bool init)
    {
        // var delaytime = Mathf.RoundToInt(ModalController.ModalAnimationDuration * 1000);
        // await Task.Delay(delaytime);
        
        // var questList = await BattlePassController.GetQuests(refresh);
        // // var duration = DateTime.Now.Subtract(startTime).TotalMilliseconds.ToInt();
        // // if(duration < 500) await Task.Delay(500-duration);
        //
        // var filteredQuests = questList?[QuestCategory.ToString()];
        // if (filteredQuests is null) return;
        //
        // var filteredQuestList = filteredQuests.Achievements.ToList();
        
        if (refresh)
        {
            await BattlePassController.ReloadQuest(true,QuestCategory.ToString());
            // await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.BattlePassTierReward });
        }
        
        var filteredQuestList = Common.gameConfig.GameStorage.QuestDictionary?[QuestCategory.ToString()].Achievements?.ToList();

        _init = init;
        if (_init)
        {
            RenderBattlePassLevelGroups(filteredQuestList);
        } else
        if (NeedReloadedItem != null && _BattlePassLevelGroupList?.Count > 0)
        {
            RenderBattlePassLevelGroup(filteredQuestList);
        }
        else
        {
            RenderBattlePassLevelGroups(filteredQuestList);
        }

        _currentLevel = BattlePassController.BattlePass.Level;
    }

    private void RenderBattlePassLevelGroups(List<RpcAchievement> battlePassLevelList)
    {
        var properties = JsonConvert.DeserializeObject<BattlePassProperties>(BattlePassController.BattlePass.Properties);

        var maxLevel = properties.MaxLevel;
        
        Logger.Info("_init", _init.ToString());
        var firstIndex = _init ? 1 : _currentLevel + 1;
        Logger.Info("BP refresh", $"Group + first index {firstIndex}");
        
        var lastIndex = _init ? maxLevel : BattlePassController.BattlePass.Level;
        Logger.Info("BP refresh", $"Group + last index {lastIndex}");
        
        // var firstIndex = 1;
        // var lastIndex = maxLevel;
        
        var battlePassLevels = new Dictionary<string, List<RpcAchievement>>();
        foreach (var item in battlePassLevelList)
        {
            var property = JsonConvert.DeserializeObject<BattlePassLevelProperties>(item.Properties);
            
            if (!battlePassLevels.ContainsKey(property.Level))
            {
                battlePassLevels.Add(property.Level, new List<RpcAchievement>(){item});    
            }
            else
            {
                battlePassLevels[property.Level].Add(item);
            }
        }

        // if (_init)
        // {
        //     StartCoroutine(IE_RenderLevelBlocks(battlePassLevels));
        // }
        // else
        // {
        //     RenderLevelBlocks(battlePassLevels, firstIndex, lastIndex);
        // }
        
        RenderLevelBlocks(battlePassLevels, firstIndex, lastIndex);

        Logger.Info("battlePassLevels", JsonConvert.SerializeObject(battlePassLevels));
    }

    private void RenderLevelBlocks(Dictionary<string, List<RpcAchievement>> battlePassLevels ,int firstIndex, int lastIndex)
    {
        for (var i = firstIndex; i <= lastIndex; i++)
        {
            var levelIndex = i.ToString();
            var battlePassLevelPair = battlePassLevels[levelIndex];
           
            var battlePassRewardLevel = new BattlePassLevel(
                levelIndex,
                battlePassLevelPair
            );

            if (_BattlePassLevelGroupList.TryGetValue(levelIndex, out var existed))
            {
                existed.BattlePass = BattlePass;
                existed.SetData(battlePassRewardLevel);
            }
            else
            {
                var battlePassLevelGroup = Instantiate(BattlePassTierPrefab, ListTrans).GetComponent<BattlePassLevelGroupController>();
            
                battlePassLevelGroup.BattlePass = BattlePass;
                battlePassLevelGroup.BattlePassController = BattlePassController;
                battlePassLevelGroup.SetData(battlePassRewardLevel);
                
                _BattlePassLevelGroupList.Add(levelIndex, battlePassLevelGroup);
            }
        }

        ContentFitterRefresh.RefreshContentFitters();
        
        Loader.SetActive(false);

        _init = false;
        SetProgressBar();
    }
    
    // private IEnumerator IE_RenderLevelBlocks(Dictionary<string, List<RpcAchievement>> battlePassLevels, int itemsPerTurn = 10)
    // {
    //     var firstIndex = 1;
    //     var lastIndex = itemsPerTurn;
    //     
    //     for (var turn = 1; turn <= battlePassLevels.Count / itemsPerTurn; turn++)
    //     {
    //         for (var i = firstIndex; i <= lastIndex * turn; i++)
    //         {
    //             var levelIndex = i.ToString();
    //             var battlePassLevelPair = battlePassLevels[levelIndex];
    //    
    //             var battlePassRewardLevel = new BattlePassLevel(
    //                 levelIndex,
    //                 battlePassLevelPair
    //             );
    //
    //             var battlePassLevelGroup = Instantiate(BattlePassTierPrefab, ListTrans).GetComponent<BattlePassLevelGroupController>();
    //     
    //             battlePassLevelGroup.BattlePass = BattlePass;
    //             battlePassLevelGroup.BattlePassController = BattlePassController;
    //             battlePassLevelGroup.SetData(battlePassRewardLevel);
    //         
    //             _BattlePassLevelGroupList.Add(levelIndex, battlePassLevelGroup);
    //             ContentFitterRefresh.RefreshContentFitters(); 
    //
    //         }
    //
    //         if (turn == 1)
    //         {
    //             Loader.SetActive(false);
    //             break;
    //         }
    //         
    //         firstIndex = turn * lastIndex + 1;
    //         yield return new WaitForSeconds(10f);
    //     }
    //     
    //     _init = false;
    //     SetProgressBar();
    // }
    // private IEnumerator IE_RenderLevelBlocks(Dictionary<string, List<RpcAchievement>> battlePassLevels, int itemsPerTurn = 10)
    // {
    //     var firstIndex = 1;
    //     var lastIndex = 30 ;
    //
    //     yield return new WaitForSeconds(ModalController.ModalAnimationDuration);
    //     
    //     for (var i = firstIndex; i <= lastIndex; i++)
    //     {
    //         var levelIndex = i.ToString();
    //         var battlePassLevelPair = battlePassLevels[levelIndex];
    //    
    //         var battlePassRewardLevel = new BattlePassLevel(
    //             levelIndex,
    //             battlePassLevelPair
    //         );
    //
    //         var battlePassLevelGroup = Instantiate(BattlePassTierPrefab, ListTrans).GetComponent<BattlePassLevelGroupController>();
    //     
    //         battlePassLevelGroup.BattlePass = BattlePass;
    //         battlePassLevelGroup.BattlePassController = BattlePassController;
    //         battlePassLevelGroup.SetData(battlePassRewardLevel);
    //         
    //         _BattlePassLevelGroupList.Add(levelIndex, battlePassLevelGroup);
    //         
    //         ContentFitterRefresh.RefreshContentFitters(); 
    //     }
    //     
    //     _init = false;
    //     SetProgressBar();
    // }
    private void RenderBattlePassLevelGroup(List<RpcAchievement> battlePassLevelList)
    {
        print("RenderBattlePassLevelGroup");
        
        var properties = JsonConvert.DeserializeObject<BattlePassProperties>(BattlePassController.BattlePass.Properties);

        var newData = battlePassLevelList.Find((bp) => bp.Id == NeedReloadedItem.Id);
        if (newData != null)
        {
            var bpLevelProperties = JsonConvert.DeserializeObject<BattlePassLevelProperties>(newData.Properties);
            
            if (_BattlePassLevelGroupList.TryGetValue(bpLevelProperties.Level, out var existed))
            {
                existed.BattlePassController = BattlePassController;
                existed.UpdateLevelBlockData(newData);
            }
        }

        Loader.SetActive(false);
        NeedReloadedItem = null;

        SetProgressBar();
    }
    
    private void SetProgressBar()
    {
        if (!gameObject.activeInHierarchy) return;
        
        if (!_progressBarInitSetup)
        {
            progressBarController.gameObject.SetActive(true);
            SetProgressbarWidth(gameObject.GetComponent<RectTransform>().sizeDelta.x);
        }

        SetProgress();
    }

    private void SetProgressbarWidth(float width)
    {
        var progressbarTransform = progressBarController.gameObject.gameObject.GetComponent<RectTransform>();
        var widthWithOffset = width + 20f;
        
        // Common.SetRectTransformRight(progressbarTransform,widthWithOffset);
        // Common.SetRectTransformLeft(progressbarTransform,-20f);

        progressbarTransform.offsetMax = new Vector2(widthWithOffset, progressbarTransform.offsetMax.y);
        
        _progressBarInitSetup = true;
    }
    
    public void SetProgress()
    {
        var properties = JsonConvert.DeserializeObject<BattlePassProperties>(BattlePass.Properties);

    
        var current = 
            BattlePass.Level * BattlePassController.BattlePassMaxXPPerLevel 
            - (BattlePassController.BattlePassMaxXPPerLevel / 2) 
            + BattlePassController.GetBattlePassXPQuantity()
            + 85f;

        var total = BattlePassController.BattlePassMaxXPPerLevel * properties.MaxLevel;
        
        progressBarController.SetProgress((float)current / total);

    }
}
