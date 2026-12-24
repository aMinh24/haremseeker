using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestController : MonoBehaviour
{
    [Header("User Input")]
    public QuestCategories QuestCategory = QuestCategories.daily;

    public GameObject Loader;
    private Dictionary<string, RpcAchievements> _QuestDict;

    public QuestMetaController QuestMetaController;
    public Transform QuestListTrans;
    public GameObject QuestTileObject;

    public QuestListController questListController;
    private List<QuestTileController> _QuestTileList = new List<QuestTileController>();

    public Func<Task<string>> onSceneActive = null;

    public QuestModalController QuestModalController;

    public QuestDetailController QuestDetailController;

    private readonly Throttle _throttle = new Throttle(1);

    // temp
    public bool _isFirstLoad = true;

    private void Awake()
    {
        if (QuestDetailController != null)
        {
            QuestDetailController.OnQuestDurationExpired = RefreshUIOnExpired;
            QuestDetailController.OnClaim = ClaimQuest;
        }
        
        if(QuestMetaController != null)
            QuestMetaController.OnClaim = ClaimQuest;
    }
    
    
private async void OnEnable()
    {
        RenderResetTime();
        await RefreshUI(false,true);
    }

  
    private async Task RefreshUIOnExpired()
    {
        await RefreshUI(true, true);
    }

    private void RenderResetTime()
    {
        // if (
        //     QuestCategory != QuestCategories.Daily.ToString().ToLower() ||
        //     QuestCategory != QuestCategories.Weekly.ToString().ToLower()
        // )
        // {
        //     QuestDetailController.TimeRemainingContainer.SetActive(false);
        //     return;
        // }

        if (QuestMetaController == null || QuestMetaController.TimeRemainingContainer == null) return;
        if (QuestCategory == QuestCategories.achievements)
        {
            QuestMetaController.TimeRemainingContainer.SetActive(false);
        }
        else if (QuestModalController != null)
        {

            QuestModalController.SetRemainingTime(
                QuestCategory.ToString().ToLower(), 
                QuestMetaController.ResetTime,
                RefreshUIOnExpired
            );
            QuestMetaController.TimeRemainingContainer.SetActive(true);

        }
    }
    
    private async Task RefreshUI(bool enableLoader = true, bool reload = false, string questId = null)
    {
        var start = DateTime.Now;
        if(enableLoader && Loader != null) Loader.SetActive(true);

        if (QuestModalController != null)
        {
            if (questId != null)
            {
                await QuestModalController.RefreshUI(reload,id:questId);
            }
            else
            {
                await QuestModalController.RefreshUI(reload,category:QuestCategory.ToString());
            }
        }
        
        // await QuestModalController.RefreshUI(reload);

        _QuestDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        // Logger.Info("quest List fetched " + JsonConvert.SerializeObject(_QuestDict));
        if (_QuestDict?.Count > 0)
        {
            OnQuestDataFetch(_QuestDict);
            
            // Logger.Info("quest List filtered " + JsonConvert.SerializeObject(_QuestDict));

        }
        if(enableLoader && Loader != null) Loader.SetActive(false);
        
        print("quest reloaded in " + DateTime.Now.Subtract(start).TotalSeconds);
    }

    private void OnQuestDataFetch(Dictionary<string, RpcAchievements> QuestDict)
    {
        // temp
        var start = DateTime.Now;
        var categoryKey = QuestCategory.ToString().ToLower();
        if (QuestDict != null && QuestDict.TryGetValue(categoryKey, out var group) && group?.Achievements != null)
        {
            var questList = group.Achievements.Where(q => q != null).ToList();

            var isPeriodQuest = QuestManager.CheckIsPeriodQuest(categoryKey);
            if (isPeriodQuest && QuestMetaController != null)
            {
                var metaQuest = questList.Find((quest) =>
                {
                    AchievementProperty questProperty = null;
                    if (!string.IsNullOrEmpty(quest.Properties) && quest.Properties.TrimStart().StartsWith("{"))
                    {
                        try { questProperty = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties); } catch { }
                    }
                    return questProperty?.IsMeta ?? false;
                });

                if (metaQuest is not null)
                {
                    var header = LanguageKeys.QuestHeaderCompletionRewardsTitle.Text();
                    var periodText = QuestCategory == QuestCategories.daily ? LanguageKeys.QuestDayTitle.Text() : QuestCategory == QuestCategories.weekly ? LanguageKeys.QuestWeekTitle.Text() : "";
                    var description = $"{LanguageKeys.QuestHeaderCompletionRewardsSubTitle.Text()} {periodText}";

                    QuestMetaController.gameObject.SetActive(true);

                    QuestMetaController.SetData(
                        header,
                        description,
                        metaQuest
                    );

                    // remove meta quest from quest list
                    questList = questList.Where(quest =>
                    {
                        return quest.Id != metaQuest.Id;
                    }).ToList();
                }
            }
            
            var sortedQuests = QuestManager.SortQuests(questList);
            RenderQuests(sortedQuests);
            if (_QuestTileList.Count > 0)
            {
                _QuestTileList[0].Select();
            }
        }
        
        print("quest sorted in " + DateTime.Now.Subtract(start).TotalSeconds);
    }
    
    private void RenderQuests(List<RpcAchievement> achievements)
    {
        for (var i = 0; i < achievements.Count; i++)
        {
            var achievement = achievements[i];
            
            if (_QuestTileList.ElementAtOrDefault(i) != null)
            {
                // if( _QuestTileList[i].Quest.Id == achievement.Id)
                    _QuestTileList[i].SetData(achievement);
                    questListController.UpdateList(achievement);
                    
            }
            else
            {
                var QuestObject = Instantiate(QuestTileObject, QuestListTrans);
                QuestObject.SetActive(true);
            
                var questTileController = QuestObject.GetComponent<QuestTileController>();
                questTileController.SetData(achievement);
            
                questListController.AddToList(questTileController);
            
                _QuestTileList.Add(questTileController);
            }
        }

        questListController.RefreshLayout();
    }
    
    public async Task ClaimQuest(RpcAchievement quest,Action onBeforeClaim  = null, Action onAfterClaim = null)
    {
        var start = DateTime.Now;
        
        await QuestModalController.ClaimQuest(
            quest, 
            async () =>
            {
                onAfterClaim?.Invoke();
                await RefreshUI(false,true, quest.Id);
            }, 
            onBeforeClaim
        );
        await RefreshUI(false,true);
        print("quest claimed " + DateTime.Now.Subtract(start).TotalSeconds);
    }
}
