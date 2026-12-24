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

public class BattlePassQuestController : MonoBehaviour
{
    public QuestCategories QuestCategory;
    public GameObject Loader;

    [Header("UI")]     
    public Transform ListTrans;
    public GameObject BattlePassQuestTilePrefab;

    private List<BattlePassQuestTile> _QuestTileList = new List<BattlePassQuestTile>();

    public BattlePassController BattlePassController;

    public TextMeshProUGUI resetTime;
    public ContentFitterRefresh refeshUI;
         
    public void Awake()
    {
        SetRemainingTime(
            QuestCategory.ToString(),
            resetTime,
            async () =>
            {
                await Reload(true,true);
            }
        );
    }
    
    public async void OnEnable()
    {
        // await Reload(enableLoader: true);
    }

    public async void Start()
    {
        await Reload( true, true);
        refeshUI.RefreshContentFitters();
    }
    
    public async Task Reload(bool refresh = false, bool enableLoader = false, string id = null)
    {
        var start = DateTime.Now;
        
        if(enableLoader) Loader.SetActive(true);

        if (id == null)
        {
            await BattlePassController.ReloadQuest(refresh,category: QuestCategory.ToString());
        }
        else
        {
            await BattlePassController.ReloadQuest(refresh,id: id);
        }

        var filteredQuestList = Common.gameConfig.GameStorage.QuestDictionary?[QuestCategory.ToString()];

        if (filteredQuestList != null)
        {
            var sortedQuests = QuestManager.SortQuests(filteredQuestList.Achievements.ToList());
            RenderQuests(sortedQuests);
        }
        
        if(enableLoader) Loader.SetActive(false);

        // Loader.SetActive(false);
        Logger.Info("BP time quest fetch", DateTime.Now.Subtract(start).TotalSeconds.ToString());
    }
    
    // private async Task RefreshUI(bool refresh, string id = null)
    // {
    //     await BattlePassController.ReloadQuest(refresh, category: QuestCategory.ToString(), id);
    //
    //     var filteredQuestList = Common.gameConfig.GameStorage.QuestDictionary?[QuestCategory.ToString()];
    //
    //     if (filteredQuestList != null)
    //     {
    //         var sortedQuests = QuestManager.SortQuests(filteredQuestList.Achievements.ToList());
    //         RenderQuests(sortedQuests);
    //     }
    // }

    private void RenderQuests(List<RpcAchievement> questList)
    {
        for (var i = 0; i < questList.Count; i++)
        {
            var questData = questList[i];
            
            // if (_QuestTileList.TryGetValue(questData.Id, out var questTile))
            if (_QuestTileList.Find((questTile) => questTile.Quest.Id == questData.Id))
            {
                _QuestTileList[i].SetData(questData);
            }
            else
            {
                var battlePassQuestTile = Instantiate(BattlePassQuestTilePrefab, ListTrans);
                
                var questTileController = battlePassQuestTile.GetComponent<BattlePassQuestTile>();
                    
                questTileController.OnClaim = OnQuestClaim;
                questTileController.SetData(questData);
                    
                _QuestTileList.Add(questTileController);
            }
        }
    }

    public async Task OnQuestClaim(RpcAchievement quest, Action OnClaimSuccess,Action OnClaimFailed)
    {
        await BattlePassController.ClaimQuest(quest, async () =>
            {
                OnClaimSuccess?.Invoke();
                await Reload(true,id:quest.Id);
            },
            async () =>
            {
                OnClaimFailed?.Invoke();
            });  
    }
    
        public void SetRemainingTime(string questName, TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        if (questName.Contains(QuestCategoryType.Daily.ToString().ToLower()))
        {
            var resetDate = DateTime.Today.AddDays(1);
            SetTimer(resetDate, RemainingTimeText, OnTimeout);
        }
        else if (questName.Contains(QuestCategoryType.Weekly.ToString().ToLower()))
        {
            var lastDateOfWeek = Common.GetLastDayOfWeek(Common.gameConfig.ServerTime);

            var resetDate = lastDateOfWeek;
            SetTimer(resetDate, RemainingTimeText, OnTimeout);
        }
        RemainingTimeText.gameObject.SetActive(true);
    }

    public void SetTimer(DateTime resetDate, TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        // var REMAINING_TIME_THRESHOLD = 5 * 60; // 5 minutes

        // if (currentTimeToSec < REMAINING_TIME_THRESHOLD)
        // {
        //     StartCoroutine(IE_SetTimer((float)currentTimeToSec));
        // }
        // else
        // {
        //     var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeFormat.Text);
        //     ResetTime.text = remainingTimeText;
        // }

        StartCoroutine(IE_SetTimer(resetDate, RemainingTimeText, OnTimeout));
    }

    private IEnumerator IE_SetTimer(DateTime resetDate,  TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        var timespan = (double)1.0f;

        while (timespan > 0.0f)
        {
            var currentTimeToSec = resetDate.Subtract(Common.gameConfig.ServerTime).TotalSeconds;
            timespan = currentTimeToSec;

            var ENABLE_SECOND_TIMESPAN_THRESHOLD = 1f * 60 * 60;
            var displaySecond = timespan < ENABLE_SECOND_TIMESPAN_THRESHOLD ? true : false;

            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeDisplayFormat.Text, displaySecond);
            RemainingTimeText.text = remainingTimeText;

            yield return new WaitForSeconds(1);
        }

        if (timespan <= 0.0f)
        {
            if (OnTimeout != null)
            {
                Task.Run(() =>
                {
                    OnTimeout();
                });
            }
        }
    }
    
}
