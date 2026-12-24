using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestRewardProgressCheckpoint : MonoBehaviour
{
    public List<Sprite> iconStates;
    
    public Image Icon;
    public TextMeshProUGUI taskpointText;

    public GameObject FlareVFX;
    
    public Button button;

    public RpcAchievement quest;
    
    private enum CheckpointState
    {
        Claimed,
        Locked,
        Unlocked,
    }
    
    private CheckpointState _state;
    
    public void SetState()
    {
        // print("quest "  + quest.Name);

        var canClaim = QuestManager.CheckCanClaim(quest);
        var isClaimed = QuestManager.CheckIsClaimed(quest);
        
        // print("canClaim "  + canClaim);
        // print("isClaimed "  + isClaimed);

        if (isClaimed)
        {
            _state = CheckpointState.Claimed;
            
        } else 
        
        if (canClaim)
        {
            _state = CheckpointState.Unlocked;
        }
        else
        {
            _state = CheckpointState.Locked;
        }

        RenderQuestReward();
    }

    private ButtonBehavior _buttonBehavior;
    
    public Func<RpcAchievement,Task> ClaimQuest;

    public void Awake()
    {
        _buttonBehavior = button.GetComponent<ButtonBehavior>();
        FlareVFX.SetActive(false);
    }

    public void Start(){
        button.onClick.AddListener(async ()=>{
            if (_state != CheckpointState.Claimed)
            {
                await ClaimQuest?.Invoke(quest);
            }
        });
    }

    public void SetData(RpcAchievement questData)
    {
        quest = questData;
        
        // Temp
        
        // taskpointText.text = quest.Target.ToString();
        taskpointText.text = "";
        SetState();
    }

    private void RenderQuestReward()
    {
        switch (_state)
        {
            case CheckpointState.Claimed:
                button.interactable = false;
                _buttonBehavior.enabled = false;
                // FlareVFX.SetActive(false);

                Icon.sprite = iconStates[1];
                break;
            case CheckpointState.Unlocked:
                button.interactable = true;
                _buttonBehavior.enabled = true;
                // FlareVFX.SetActive(true);
                
                Icon.sprite = iconStates[0];
                break;
            case CheckpointState.Locked:
                button.interactable = false;
                _buttonBehavior.enabled = false;

                Icon.sprite = iconStates[0];
                break;
        }
    }

    // public bool CheckCanClaim()
    // {
    //     return quest.Value >= quest.Target;
    // }
    //
    // public bool CheckIsClaimed()
    // {
    //     var claimDate = DateTime.Parse(quest.ClaimTime).Date;
    //
    //     var defaultDate = new DateTime().Date;
    //     
    //     return
    //         quest.Value >= quest.Target &&
    //         claimDate != defaultDate;
    // }
}