using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class WaveDefenseRewardTierBlock : MonoBehaviour, IPointerExitHandler, IPointerDownHandler
{
    public Func<RpcAchievement, Func<Task>> OnClaim = null;

    public enum WaveDefenseRewardState
    {
        Locked,
        CanClaim,
        Claimed
    }

    public Image Background;
    
    public Sprite DefaultBg;
    public Sprite DefaultBgSelected;
    
    public Sprite ActiveBg;
    public Sprite ActiveBgSelected;

    public TextMeshProUGUI name;
    
    public GameObject rewardHolder;
    public Image rewardImage;
    public TextMeshProUGUI rewardAmount;

    public GameObject Backdrop;
    public GameObject CheckMark;
    public GameObject highlightFx;
    
    private Button _button;

    public RpcAchievement Quest;
    [Header("RewardPopup")]
    public Transform parentPopUpRewardTrans;
    public GameObject popUpRewardPrefabs=null;
    private RewardTooltip _popup = null;

    private WaveDefenseRewardState _state;
    public WaveDefenseRewardState State
    {
        get
        {
            return _state;
        }

        set
        {
            _state = value;
            OnStateChange();
        }
    }
    
    private bool _isSelected;
    public bool isSelected
    {
        get
        {
            return _isSelected;
        }

        set
        {
            _isSelected = value;
            OnSelected();
        }
    }
    
    private bool _init = true;
    
    [HideInInspector]
    public int index;
    [HideInInspector]
    public WaveDefenseReward waveDefenseReward;

    private void Awake()
    {
        _button = gameObject.GetComponent<Button>();
        _button.interactable = false;
    }
    
    public void SetData(RpcAchievement achievement)
    {
        Quest = achievement;
        RenderUI();
    }

    private void RenderUI()
    {
        if (_init)
        {
            _button.AddComponent<ButtonBehavior>();
            
            rewardHolder.SetActive(true);
            
            if (Quest == null || string.IsNullOrEmpty(Quest.Rewards) || !Quest.Rewards.Any()) return;
            
            if (name != null) name.text = (index + 1).ToString();
            
            var rewards = JsonConvert.DeserializeObject<List<Reward>>(Quest.Rewards);
            if (rewards == null || rewards.Count == 0) return;
            var reward = rewards.First();

            if (rewardImage != null) StartCoroutine(RenderRewardIcon(reward.Id));
            if (rewardAmount != null) rewardAmount.text = reward.Quantity.ToString();

            _init = false;
        }
        
        SetState(Quest);
    }

    private IEnumerator RenderRewardIcon(string rewardId)
    {
        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, rewardImage));

        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 1f);
    }

    private void SetState(RpcAchievement achievement)
    {
        var tempState = WaveDefenseRewardState.Locked;

        if (QuestManager.CheckIsClaimed(achievement))
        {
            tempState = WaveDefenseRewardState.Claimed;
        }
        else if (QuestManager.CheckCanClaim(achievement))
        {
            tempState = WaveDefenseRewardState.CanClaim;
        }

        State = tempState;
    }

    private void OnStateChange()
    {
        switch (State)
        {
            case WaveDefenseRewardState.Locked:
                Backdrop.SetActive(true);
                
                highlightFx.SetActive(false);

                _button.interactable = false;
                
                SetBackground();
                break;
            case WaveDefenseRewardState.CanClaim:
                Backdrop.SetActive(false);

                highlightFx.SetActive(true);

                _button.interactable = true;
                _button.onClick.AddListener(async () =>
                {
                    SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                    await ClaimQuest(Quest, OnAfterClaim);
                });
                SetBackground();

                break;

            case WaveDefenseRewardState.Claimed:
                Backdrop.SetActive(true);
                CheckMark.SetActive(true);
                
                highlightFx.SetActive(false);

                _button.interactable = false;
                
                SetBackground();

                break;
        }
    }

    private async Task OnAfterClaim()
    {
        waveDefenseReward.waveDefenseRewardTierList.NeedReloadedItem = this;
    }

    private void OnSelected()
    {
        SetBackground();
    }

    private void SetBackground()
    {
        if (
            State == WaveDefenseRewardState.Claimed ||
            State == WaveDefenseRewardState.CanClaim
        )
        {
            if (isSelected)
            {
                Background.sprite = ActiveBgSelected;
            }
            else
            {
                Background.sprite = ActiveBg;
            }
        }
        else
        {
            if (isSelected)
            {
                Background.sprite = DefaultBgSelected;
            }
            else
            {
                Background.sprite = DefaultBg;
            } 
        }
    }
    //ban mobile ko co click hienpopup
    /*public void OnPointerEnter(PointerEventData eventData)
    {
        _popup = Instantiate(popUpRewardPrefabs, parentPopUpRewardTrans).GetComponent<RewardTooltip>();
        _popup.gameObject.SetActive(true);
        
        var localPosition = parentPopUpRewardTrans.gameObject.transform.localPosition;
        _popup.transform.localPosition = new Vector3(
            localPosition.x,
            localPosition.y + 155);
        
        var canvas = _popup.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "Subscene";
        canvas.sortingOrder = 1;
        
        var rewards = JsonConvert.DeserializeObject<List<Reward>>(Quest.Rewards);
        var reward = rewards.First();

        var rewardName = Common.GetResourceName(reward.Id);
        
        _popup.SetData(rewardName, reward.Quantity.ToString(),  reward.Id);
    }*/
    
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_popup != null)
        {
            Destroy(_popup.gameObject);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // waveDefenseReward.selectedReward = this;
    }
    
    public async Task ClaimQuest(RpcAchievement quest, Func<Task> onAfterClaim)
    {
        try
        {
            var claimQuestRes =
                await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, quest?.Id);
            print("claimed " + JsonConvert.SerializeObject(claimQuestRes.ToList()));

            // Display REWARDS
            // var rewardList = claimQuestRes.ToList();
            //
            // Logger.Info("claimRsList", JsonConvert.SerializeObject(rewardList));
            //
            // List<ObtainableItem> obtainableItemList = new List<ObtainableItem>();
            //
            // foreach (var reward in rewardList)
            // {
            //     var rewardType = GameStorage.GetRewardTypeByResourceId(reward.ResourceId);
            //     print("rewardType " + rewardType);
            //     switch (rewardType)
            //     {
            //         case RewardType.Resource:
            //         case RewardType.Rune:
            //         case RewardType.Unit:
            //             var obtainableItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(obtainableItem);
            //             break;
            //         case RewardType.TaskPoint:
            //             // await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var PointItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(PointItem);
            //             break;
            //         case RewardType.XP:
            //             // to do: API add custom XP
            //             await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var XpItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(XpItem);
            //             break;
            //     }
            // }
            //
            // if (obtainableItemList.Any())
            // {
            //     var itemsOrItem = (obtainableItemList.Count() > 1 ? "items" : "item");
            //     var title = LanguageKeys.CommonObtainNew.Text().Replace("[ITEMS]", itemsOrItem);
            //
            //     ModalController.Instance.ShowObtainableItems(
            //         obtainableItemList,
            //         ObtainableItemType.Resource,
            //         title
            //     );
            // }

            // END Display REWARDS
        }
        catch (Exception e)
        {
            Logger.Info($"Exception: claim battle pass level quest ID {quest.Id} ");
            Logger.Exception(e);
        }
        finally
        {
            
            if (onAfterClaim != null)
            {
                await onAfterClaim?.Invoke();
            }

            await Task.WhenAll(
                waveDefenseReward.Reload(true),
                GameStorage.ReloadResourceByCategory(ResourceCategories.Resource),
                GameStorage.ReloadResourceByCategory(ResourceCategories.Quest)
            );
        }
    }
    
}
