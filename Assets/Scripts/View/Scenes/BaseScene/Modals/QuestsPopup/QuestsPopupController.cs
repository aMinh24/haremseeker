using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.UI;
using EditorCools;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

public class QuestsPopupController : MonoBehaviour
{
    public RectTransform list;
    public QuestPopupGroup groupTemplate;
    public List<QuestPopupGroup> groupComponents;

    [Header("Other")]
    public GameObject Loader;
    
    private Dictionary<string, RpcAchievements> _QuestList;

    [Header("UI")] 
    public Func<Task> OnQuestClaim;
    
    private async void Start()
    {
        await RefreshUI();
    }

    public async Task RefreshUI()
    {
        Loader.SetActive(true);
        _QuestList = await GetQuest();
        Logger.Info("quest List fetched " + JsonConvert.SerializeObject(_QuestList));
        if (_QuestList != null)
        {
            RenderGroups();
        }
        Loader.SetActive(false);
    }

    private async Task<Dictionary<string, RpcAchievements>> GetQuest()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.ListAchievement(Common.gameConfig.Session);
            Logger.Info("rs quest", JsonConvert.SerializeObject(rs));
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }

    public void RenderGroups()
    {
        // TODO: Get quest groups

        foreach (var questGroup in _QuestList)
        {                
            var groupName = questGroup.Key;
            var group = questGroup.Value;
            
            var groupComponent = groupComponents.Find((groupComponent) => groupComponent.id == questGroup.Key);
            if (groupComponent != null)
            {
                groupComponent.RenderQuests(group.Achievements.ToList(), groupName);
            }
            else
            {
                var questGroupInstance = CreateGroup(groupName,group);
                groupComponents.Add(questGroupInstance);

            }
            
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        }

        // Toggle first group
        // var firstGroup = groupComponents.First();
        // ToggleGroup(firstGroup.id, true);
        ToggleGroup("", true);
    }
    
    public QuestPopupGroup CreateGroup(string name, RpcAchievements group){
        var groupComponent = Instantiate(groupTemplate, list);

        groupComponent.gameObject.SetActive(true);
        groupComponent.id = name;
        groupComponent.onSelect = ToggleGroup;
        groupComponent.onUpdate = () =>
        {
            // Recalculate child size
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        };
        groupComponent.onBeforeClaim = HandleBeforeClaim;
        groupComponent.onAfterClaim = HandleAfterClaim;
        groupComponent.onShowRewardClaimed = ShowRewards;

        groupComponent.RefreshQuestUI = RefreshUI;
        groupComponent.RenderQuests(group.Achievements.ToList(), name);

        return groupComponent;
    }
    
    public void ToggleGroup(string id = "", bool status = false)
    {
        groupComponents.ForEach(item =>
        {
            if(id == "") {
                item.Collapse(status);
                return;
            }

            if (item.id != id)
            {
                item.Collapse(false);
                return;
            }

            item.Collapse(status);
        });
        // Recalculate child size
        LayoutRebuilder.ForceRebuildLayoutImmediate(list);
    }

    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }

    private void ShowRewards(List<ObtainableItem> showableRewards, string title = "")
    {
        Logger.Info("Show claimed");
        
        ModalController.Instance.ShowObtainableItems(
            showableRewards,
            ObtainableItemType.Resource,
            title
        );
    }
    
    public void HandleBeforeClaim()
    {
        Loader.SetActive(true);
    }
    
    private async Task HandleAfterClaim()
    {
        if (OnQuestClaim != null)
        {
            await OnQuestClaim?.Invoke();
        }
    }
}