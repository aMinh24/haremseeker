using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestTileController : MonoBehaviour
{
    [Header("UI")]
    public Image QuestTileBackground;
    public Sprite defaultBg;
    public Sprite activeBg;

    public GameObject LightFlareFx;
    
    public GameObject Check;
    public Image CheckIcon;
    
    public GameObject Completed;
    
    public TextMeshProUGUI QuestName;
    public TextMeshProUGUI ProgressCount;
    
    public bool isSelected = false;
    public Action<QuestTileController> onSelected = null;
    
    private Canvas _canvas;
    private Button _button;

    #region Quest data
    public RpcAchievement Quest { get; private set; }
    private const string DAILY = "daily";
    private const string CHALLENGES = "challenges";
    private const string WEEKLY = "weekly";
    private const string ACHIEVEMENTS = "achievements";
    #endregion

    public Action OnQuestStateChange = null;
    private QuestState _state;

    public QuestState State
    {
        get => _state;
        private set
        {
            _state = value;
            RenderUI();
            OnQuestStateChange?.Invoke();
        }
    }
    
    public void Awake()
    {
        _button = GetComponent<Button>();
    }
    
    public void SetData(RpcAchievement questData)
    {
        Quest = questData;
        SetState(Quest);
    }

    public void SetState(RpcAchievement quest)
    {
        var tempState = QuestState.Default;

        if (QuestManager.CheckIsClaimed(quest))
        {
            tempState = QuestState.Claimed;
        } else if (QuestManager.CheckCanClaim(quest))
        {
            tempState = QuestState.Claimable;
        }

        State = tempState;
    }

    public void RenderUI()
    {
        QuestName.text = Common.GetQuestNameAndDescByLanguage(Quest).Key;

        switch (State)
        {
            case QuestState.Default:
                Check.SetActive(false);
                Completed.SetActive(false);

                LightFlareFx.SetActive(false);
                
                ProgressCount.gameObject.SetActive(true);
                SetQuestProgress(Quest.Values);

                break;
            case QuestState.Claimable:
                Check.SetActive(true);
                Completed.SetActive(false);
                
                LightFlareFx.SetActive(true);
                
                ProgressCount.gameObject.SetActive(true);
                SetQuestProgress(Quest.Values);

                break;
            case QuestState.Claimed:
                Check.SetActive(true);
                Completed.SetActive(true);
            
                LightFlareFx.SetActive(false);
                
                SetDisableQuestColor();
                
                ProgressCount.gameObject.SetActive(false);
                break;
        }
    }
    
    private void SetQuestProgress( IEnumerable<RpcAchievementValue> Values)
    {
        if (ProgressCount == null) return;
        var progress = Values?.FirstOrDefault();
        if (progress == null)
        {
            ProgressCount.text = "0/1";
            return;
        }
        ProgressCount.text = $"{Math.Min(progress.Value, progress.Target)}/{progress.Target}";
    }

    #region User interaction
    public void SetActive(bool isActive)
    {        
        isSelected = isActive;
        OnItemsSelected(isActive);
    }
    public void Select()
    {
        onSelected?.Invoke(this);
    }
    private void OnItemsSelected(bool isActive)
    {
        if (_button != null) _button.interactable = !isActive;
        
        if (QuestTileBackground!= null && activeBg !=null && defaultBg!=null)
        {
            QuestTileBackground.sprite = isActive ? activeBg : defaultBg;
            QuestTileBackground.SetNativeSize();
        }
    }

    private void SetDisableQuestColor()
    {
        if (QuestTileBackground != null) QuestTileBackground.color = new Color32(255,255,255,153);

        if (Check != null && Check.TryGetComponent<Image>(out var checkBg)) checkBg.color = new Color32(255,255,255,153);
        if (CheckIcon != null) CheckIcon.color = new Color32(255,255,255,153);
        
    }
    #endregion User interaction
 
}
