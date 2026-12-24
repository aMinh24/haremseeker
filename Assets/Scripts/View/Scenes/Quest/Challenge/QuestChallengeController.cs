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
using Object = UnityEngine.Object;

public class QuestChallengeController : MonoBehaviour
{
    public readonly string QuestCategory = QuestCategories.challenges.ToString();

    [Header("UI")]
    public GameObject Loader;
    public Transform QuestListTrans;
    public GameObject QuestTileObject;
    public TextMeshProUGUI ResetTime;
    public List<Sprite> DifficultySprites = new List<Sprite>();

    private Dictionary<string, RpcAchievements> _QuestDict;
    private List<QuestChallengeCardController> _QuestChallengeCardList = new List<QuestChallengeCardController>();

    public QuestModalController QuestModalController;
  

    private async void OnEnable()
    {
       
        QuestModalController.SetRemainingTime(
            QuestCategoryType.Weekly.ToString().ToLower(), 
            ResetTime,
            RefreshUIOnExpired
        );
    }
    
    private async void Start()
    {
        await RefreshUI(true);
    }
    
    private async Task RefreshUIOnExpired()
    {
        await RefreshUI(true);
    }
    
    private async Task RefreshUI(bool reload = false, string questId = null)
    {
        Loader.SetActive(true);

        if (questId != null)
        {
            await QuestModalController.RefreshUI(reload, id: questId);
        }
        else
        {
            await QuestModalController.RefreshUI(reload, category: QuestCategories.challenges.ToString());
        }

        _QuestDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        // Logger.Info("quest List fetched " + JsonConvert.SerializeObject(_QuestDict));
        if (_QuestDict != null && _QuestDict.TryGetValue(QuestCategory, out var group) && group?.Achievements != null)
        {
            var achievementList = group.Achievements.Where(a => a != null).ToList();
            RenderQuests(achievementList);
            CheckQuestAvailability();
        }
        if (Loader != null) Loader.SetActive(false);
    }

    private void CheckQuestAvailability()
    {
        var MAX_QUEST = 2;
        if (CountActiveQuestChallenge() >= MAX_QUEST)
        {
            _QuestChallengeCardList.ForEach((qcCard) =>
            {
                var quest = qcCard.Quest;
                if (!quest.Challenging)
                    qcCard.State = QuestChallengeState.Disabled;
            });
        }
        
    }
    
    private int CountActiveQuestChallenge()
    {
        var activeQuestCount = 0;
        
        _QuestChallengeCardList.ForEach((qcCard) =>
        {
            var quest = qcCard.Quest;
            if (quest.Challenging) activeQuestCount += 1;
        });

        return activeQuestCount;
    }

    private void RenderQuests(List<RpcAchievement> achievements)
    {
        for (var i = 0; i < achievements.Count; i++)
        {
            var achievement = achievements[i];

            if (_QuestChallengeCardList.ElementAtOrDefault(i) != null)
            {
                if (_QuestChallengeCardList[i].Quest.Id == achievement.Id)
                    _QuestChallengeCardList[i].SetData(achievement);
            }
            else
            {
                var QuestObject = Instantiate(QuestTileObject, QuestListTrans);
                QuestObject.SetActive(true);

                var questChallengeCardController = QuestObject.GetComponent<QuestChallengeCardController>();
                
                questChallengeCardController.RenderDifficultyImage = RenderDifficultyImage;
                questChallengeCardController.OnClaim = ClaimQuest;
                questChallengeCardController.OnSelect = SelectQuest;
                questChallengeCardController.OnAbandon = ConfirmRemoveQuest;
                
                questChallengeCardController.SetData(achievement);

                _QuestChallengeCardList.Add(questChallengeCardController);
            }
        }
    }

    private void RenderDifficultyImage(Image image, RpcAchievement quest , TextMeshProUGUI difficultyText)
    {
        AchievementProperty questProperty = null;
        if (quest != null && !string.IsNullOrEmpty(quest.Properties) && quest.Properties.TrimStart().StartsWith("{"))
        {
            try { questProperty = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties); } catch { }
        }
        List<String> listDifficultyText= new List<String>
        {
            LanguageKeys.LeaderBoardEasyColumn.Text(),
            LanguageKeys.LeaderBoardNormalColumn.Text(),
            LanguageKeys.LeaderBoardHardColumn.Text()
        
        };
        var difficulty = 0;
        var diffStr = questProperty?.Difficulty ?? string.Empty;
        foreach (QuestChallengeDifficulty diff in Enum.GetValues(typeof(QuestChallengeDifficulty)))
        {

            if (string.Equals(diff.ToString(), diffStr, StringComparison.OrdinalIgnoreCase))
            {
              
                difficulty = (int)diff;
               
            }
        }
        difficulty = Math.Clamp(difficulty, 0, listDifficultyText.Count - 1);
        if (difficultyText != null) difficultyText.text = listDifficultyText[difficulty];
        if (image != null && DifficultySprites != null && difficulty < DifficultySprites.Count)
        {
            image.sprite = DifficultySprites[difficulty];
        }

    }
    
    public async Task SelectQuest(RpcAchievement quest)
    {
        try
        {
            var addQuestRes = await ServerController.Instance.RpcClient.AddChallenge(Common.gameConfig.Session, quest?.Id);
            if (addQuestRes)
            {
                await RefreshUI(true);
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public async Task ConfirmRemoveQuest(RpcAchievement quest)
    {
        AchievementProperty questProperty = null;
        if (quest != null && !string.IsNullOrEmpty(quest.Properties) && quest.Properties.TrimStart().StartsWith("{"))
        {
            try { questProperty = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties); } catch { }
        }

        var abandonCost = questProperty?.AbandonCost?.FirstOrDefault();

        try
        {
            // ModalController.Instance.ShowConfirm(
            //     title: LanguageKeys.CommonNotice.Text(),
            //     message: LanguageKeys.QuestChallengesDialogExitAbandonMsg.Text(),
            //     okText: LanguageKeys.CommonAbandonBtn.Text(),
            //     onOk: async () =>
            //     {
            //         var rs  = await RemoveQuest(quest);
            //         if (rs)
            //         {
            //             ModalController.Instance.CloseModal();
            //         }
            //     },
            //     cancelText: LanguageKeys.CommonContinueBtn.Text()
            //
            //     );
            
            ModalController.Instance.ShowQuestChallengeAbandonConfirm(
                title: LanguageKeys.CommonNotice.Text(),
                message: LanguageKeys.QuestChallengesDialogExitAbandonMsg.Text(),
                okText: "<size=32px>"+LanguageKeys.CommonAbandonBtn.Text(),
                onOk: async () =>
                {
                    var rs  = await RemoveQuest(quest);
                    if (rs)
                    {
                        ModalController.Instance.CloseModal();
                    }
                },
                cancelText: LanguageKeys.CommonContinueBtn.Text(),
                resourceId: abandonCost?.Id,
                resourceAmount: abandonCost?.Quantity ?? 0
            );
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    public async Task<bool> RemoveQuest(RpcAchievement quest)
    {
        try
        {
            var addQuestRes = await ServerController.Instance.RpcClient.DeleteChallenge(Common.gameConfig.Session, quest?.Id);
            if (addQuestRes)
            {
                await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
                await RefreshUI(true);
            }

            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return false;
    }
    
    public async Task ClaimQuest(RpcAchievement quest,Action onBeforeClaim  = null, Action onAfterClaim = null)
    {
        await QuestModalController.ClaimQuest(
            quest,
            async () =>
            {
                onAfterClaim?.Invoke();
                await OnQuestClaim();
            }, 
            onBeforeClaim
        );
    }
    
    public async Task OnQuestClaim()
    {
        await RefreshUI(true);
    }
}
