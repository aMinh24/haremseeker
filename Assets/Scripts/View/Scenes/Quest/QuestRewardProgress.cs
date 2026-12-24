using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

public class QuestRewardProgress : MonoBehaviour
{
    public ProgressBarController progressbarController;
    public Sprite progressbarSprite;
    
    public Transform checkpointListTrans;
    public QuestRewardProgressCheckpoint RewardCheckpointPrefab;

    private int _CurrentPoint = 0;
    private int _TotalPoint = 0;

    public List<QuestRewardProgressCheckpoint> QuestRewardProgressCheckpoints;
    
    public Func<RpcAchievement,Task> ClaimQuest;

    public void Awake()
    {
        progressbarController.bgDefault = progressbarSprite;
    }
    public void SetData(List<RpcAchievement> questRewards)
    {
        print("set reward progress data");
        for (var i = 0; i < questRewards.Count; i++)
        {
            var quest = questRewards[i];
            
            var checkpointComponent = QuestRewardProgressCheckpoints.Find((checkpoint) => checkpoint.quest.Id == quest.Id);
            if (checkpointComponent != null)
            {
                checkpointComponent.SetData(quest);
            }
            else
            {
                var checkpointInstance = CreateQuestRewardCheckpoint(quest);
                QuestRewardProgressCheckpoints.Add(checkpointInstance);
            }
        }
        // TEMP
        SetProgress(questRewards);
    }

    public QuestRewardProgressCheckpoint CreateQuestRewardCheckpoint(RpcAchievement quest)
    {
        var checkpoint = Instantiate(RewardCheckpointPrefab, checkpointListTrans).GetComponent<QuestRewardProgressCheckpoint>();
        checkpoint.ClaimQuest = ClaimQuest;
        
        checkpoint.SetData(quest);

        return checkpoint;
    }

    public void SetProgress(List<RpcAchievement> questRewards)
    {
        // TEMP

        // _CurrentPoint = questRewards.First().Value;
        // print("_CurrentPoint " + _CurrentPoint);
        //
        // _TotalPoint = questRewards.Last().Target;
        //
        // var ratio = (float)_CurrentPoint / _TotalPoint;
        //
        // progressbarController.progress = ratio;
    }
    
}
