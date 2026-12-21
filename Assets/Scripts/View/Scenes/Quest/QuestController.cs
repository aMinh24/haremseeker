using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        QuestDetailController.OnQuestDurationExpired = RefreshUIOnExpired;
        QuestDetailController.OnClaim = ClaimQuest; 
        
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

        if (QuestCategory == QuestCategories.achievements)
        {
            QuestMetaController.TimeRemainingContainer.SetActive(false);
        }
        else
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
        if(enableLoader) Loader.SetActive(true);

        if (questId != null)
        {
            await QuestModalController.RefreshUI(reload,id:questId);
        }
        else
        {
            await QuestModalController.RefreshUI(reload,category:QuestCategory.ToString());
        }
        
        // await QuestModalController.RefreshUI(reload);

        _QuestDict = Common.gameConfig.GameStorage.QuestDictionary;
        // Logger.Info("quest List fetched " + JsonConvert.SerializeObject(_QuestDict));
        if (_QuestDict?.Count > 0)
        {
            OnQuestDataFetch(_QuestDict);
            
            // Logger.Info("quest List filtered " + JsonConvert.SerializeObject(_QuestDict));

        }
        if(enableLoader) Loader.SetActive(false);
        
        print("quest reloaded in " + DateTime.Now.Subtract(start).TotalSeconds);
    }

    private void OnQuestDataFetch(Dictionary<string, RpcAchievements> QuestDict)
    {
        // temp
        var start = DateTime.Now;
        var filteredQuestDict = QuestDict.Where(quest => quest.Key == QuestCategory.ToString().ToLower()).ToDictionary(i => i.Key, i => i.Value);
        if (filteredQuestDict.Count > 0)
        {
            var questList = filteredQuestDict[QuestCategory.ToString().ToLower()].Achievements.ToList();

            var isPeriodQuest = QuestManager.CheckIsPeriodQuest(QuestCategory.ToString().ToLower());
            if (isPeriodQuest)
            {
                var metaQuest = questList.Find((quest) =>
                {
                    var questProperty = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties);

                    return questProperty.IsMeta;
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
                _QuestTileList.First().Select();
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
