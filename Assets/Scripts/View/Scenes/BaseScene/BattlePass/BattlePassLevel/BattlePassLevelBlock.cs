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

public class BattlePassLevelBlock : MonoBehaviour
{
    public Func<RpcAchievement, Func<Task>> OnClaim = null;

    public enum BattlePassTierRewardState
    {
        Locked,
        CanClaim,
        Claimed
    }

    public Image Background;

    public Sprite ActiveBg;

    public GameObject rewardHolder;
    public Image rewardImage;
    public TextMeshProUGUI rewardAmount;

    public GameObject Backdrop;
    public GameObject CheckMark;

    private Button _button;

    public RpcAchievement BattlePass;
    public BattlePassLevel BattlePassLevel;
    public BattlePass battlePass;
    public Transform parentPopUpRewardTrans;
    public GameObject popUpRewardPrefabs; 
    private RewardTooltip _popup = null;

    public GameObject highlightFx;

    private BattlePassTierRewardState _state;
    public BattlePassTierRewardState State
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

    public BattlePassController BattlePassController;

    private readonly Throttle _throttle = new Throttle(1);
    
    private bool _init = true;
    
    private void Awake()
    {
        _button = gameObject.GetComponent<Button>();
        _button.interactable = false;
    }
    
    public void SetData(RpcAchievement achievement)
    {
        BattlePass = achievement;
        RenderUI();
    }

    private void RenderUI()
    {
        if (_init)
        {
            _button.AddComponent<ButtonBehavior>();

            rewardHolder.SetActive(true);

            if (!BattlePass.Rewards.Any()) return;
            var rewards = JsonConvert.DeserializeObject<List<Reward>>(BattlePass.Rewards);
            var reward = rewards.First();

            StartCoroutine(RenderRewardIcon(reward.Id));
            rewardAmount.text = reward.Quantity.ToString();

            _init = false;
        }
        
        SetState(BattlePass);
    }

    private IEnumerator RenderRewardIcon(string rewardId)
    {
        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, rewardImage));

        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 1f);
    }

    private void SetState(RpcAchievement achievement)
    {
        Logger.Info("BP Reload block data", JsonConvert.SerializeObject(achievement));

        var tempState = BattlePassTierRewardState.Locked;

        if (QuestManager.CheckIsClaimed(achievement))
        {
            tempState = BattlePassTierRewardState.Claimed;
        }
        else if (QuestManager.CheckCanClaim(achievement))
        {
            tempState = BattlePassTierRewardState.CanClaim;
        }

        State = tempState;
    }

    private void OnStateChange()
    {
        Logger.Info("BP Reload block state", JsonConvert.SerializeObject(State.ToString()));

        switch (State)
        {
            case BattlePassTierRewardState.Locked:
                Backdrop.SetActive(true);
                highlightFx.SetActive(false);
                _button.interactable = false;

                break;
            case BattlePassTierRewardState.CanClaim:
                Backdrop.SetActive(false);
                highlightFx.SetActive(true);

                _button.interactable = true;
                _button.onClick.AddListener(async () =>
                {
                    SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                    _throttle.Run(async () =>
                    {
                        await BattlePassController.ClaimQuest(BattlePass, OnClaimSuccess, OnClaimFailed);
                    });
                });
                Background.sprite = ActiveBg;
                break;

            case BattlePassTierRewardState.Claimed:
                Backdrop.SetActive(true);
                highlightFx.SetActive(false);

                _button.interactable = false;
                CheckMark.SetActive(true);

                Background.sprite = ActiveBg;
                break;
        }
    }

    private async Task OnClaimSuccess()
    {
        State = BattlePassTierRewardState.Claimed;
        BattlePassController.battlePassLevelListController.NeedReloadedItem = BattlePass;
    }
    
    private async Task OnClaimFailed()
    {
        State = BattlePassTierRewardState.CanClaim;
    }
    
    // public void OnPointerEnter(PointerEventData eventData)
    // {
    //     if (BattlePass == null)
    //         return;
    //     
    //     _popup = Instantiate(popUpRewardPrefabs, parentPopUpRewardTrans).GetComponent<RewardTooltip>();
    //     _popup.gameObject.SetActive(true);
    //     _popup.transform.localPosition = new Vector3(parentPopUpRewardTrans.gameObject.transform.localPosition.x,parentPopUpRewardTrans.gameObject.transform.localPosition.y + 140);
    //     
    //     var canvas = _popup.AddComponent<Canvas>();
    //     canvas.overrideSorting = true;
    //     canvas.sortingLayerName = "Modals";
    //     canvas.sortingOrder = 1;
    //     
    //     var rewards = JsonConvert.DeserializeObject<List<Reward>>(BattlePass.Rewards);
    //     var reward = rewards.First();
    //     var resourceName = Common.GetResourceName(reward.Id);
    //     
    //     var subtitleText = "";
    //     var property = JsonConvert.DeserializeObject<BattlePassLevelProperties>(BattlePass.Properties);
    //     
    //     if (BattlePassController.CheckHasPurchasePremium(battlePass)  == false && property.IsPremium )
    //     {
    //         subtitleText = LanguageKeys.BattlepassPremiumPassNeedBattlePass.Text();
    //     }
    //     else
    //     {
    //         subtitleText = BattlePassLevel.Level;
    //
    //     }
    //
    //     _popup.gameObject.layer = LayerMask.NameToLayer("Modal");
    //     
    //     _popup.SetData(resourceName,subtitleText ,reward.Id);
    // }
    //
    // public void OnPointerExit(PointerEventData eventData)
    // {
    //     if (BattlePass == null)
    //         return;
    //     Destroy(_popup.gameObject);
    // }
    
}
