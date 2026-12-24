using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.WaveDefense.Entities;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BettingPlayer : MonoBehaviour
{
    public enum BettingPlayerState
    {
        Default,
        Selected,
        Ignored,
        ResultWin,
        ResultLoss,
    }

    public Image background;
    public Sprite bgWin;
    public Sprite bgLose;
    public Sprite bgSelected;
    public Sprite bgDefault;
    
    public TextMeshProUGUI cpPlayerTextMeshProUGUI;
    public TextMeshProUGUI namePlayerTextMeshProUGUI;
    public Color textActiveColor;
    public Color textDisabledColor;
    
    public GameObject playerInfoBody;
    public GameObject blur;

    public TextMeshProUGUI votePlayer;
    public Color votePlayerColorWin;
    public Color votePlayerColorLose;

    public Image resultBg;
    public Sprite winSprite;
    public Sprite loseSprite;

    public Transform tranformUnit;
    public GameObject prefabsUnit;

    public List<BettingUnit> BettingUnits;
    public PlayerAvatar playerAvatar;

    public RpcResponseOpponentData opponentData;

    public PlayerDetailInfoPopup playerDetailInfoPopup;

    public Button viewDetailBtn;

    public Button selectBtn;
    public Button claimBtn;

    public Action<RpcResponseOpponentData> OnViewDetailBtnClick = null;
    public Action OnPlayerSelected = null;
    public Action OnClaimBtnClick = null;

    
    private BettingPlace _bettingPlace;
    public BettingPlace BettingPlace
    {
        get
        {
            return _bettingPlace;
        }

        set
        {
            _bettingPlace = value;
            OnBettingPlaceChange();
        }
    }

    private BettingPlayerState _state;

    public BettingPlayerState State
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
    
    public BettingPlayerInfo bettingPlayerInfo;
    public IApiUser PlayerInfo;

    public void ViewDetailAction()
    {
        
        playerDetailInfoPopup.Open(opponentData);
    }

    private void Awake()
    {
        Common.setObjOpacity(playerInfoBody,0f);

        viewDetailBtn.onClick.AddListener(() =>
        {
            OnViewDetailBtnClick?.Invoke(opponentData);
        });
        
        selectBtn.onClick.AddListener(() =>
        {
            OnPlayerSelected?.Invoke();
        });

        claimBtn.onClick.AddListener(() =>
        {
            OnClaimBtnClick?.Invoke();
        });
        
        selectBtn.gameObject.SetActive(false);
        claimBtn.gameObject.SetActive(false);
    }

    public void ToggleUIVisibility(bool isActive)
    {
        var opacity = isActive ? 1f : 0f;
        
        Common.setObjOpacity(playerInfoBody,opacity);
        Common.setObjOpacity(votePlayer.gameObject,opacity);
    }
    
    public async Task SetPlayer(BettingPlayerInfo bettingPlayer, int totalBetSum, BettingPlace bettingPlace)
    {
        // ToggleUIVisibility(false);

        bettingPlayerInfo = bettingPlayer;

        var usersRs = await GetPlayerInfo(bettingPlayer.id);
        if (usersRs != null)
        {
            PlayerInfo = usersRs.Users.First();
            namePlayerTextMeshProUGUI.text = PlayerInfo.Username;
            var avatar = string.IsNullOrEmpty(PlayerInfo.AvatarUrl) ? 0 : int.Parse(PlayerInfo.AvatarUrl);

            StartCoroutine(Common.RenderAvatarByIndex(avatar, playerAvatar.avatar));
            SetBetCount(bettingPlayer.totalBet,totalBetSum);
            cpPlayerTextMeshProUGUI.text = bettingPlayer.cp.ToString();
        }
        Logger.Info("opponentData ", JsonConvert.SerializeObject(opponentData));
        if (opponentData != null)
        {
            if (BettingUnits.Count > 0)
            {
                BettingUnits.ForEach(bettingUnit =>
                {
                    Destroy(bettingUnit.gameObject);
                });

                BettingUnits.Clear();
            }

            var unitList = opponentData.Units.ToList();
            var numberOfItemsToTake = Math.Min(3, unitList.Count);

            for (int i = 0; i < numberOfItemsToTake; i++)
            {
                var unit = Instantiate(prefabsUnit, tranformUnit).GetComponent<BettingUnit>();
                unit.gameObject.SetActive(true);
                unit.rpcResource = unitList[i];
                unit.SetDataUnit();

                BettingUnits.Add(unit);
            }
        }
        
        BettingPlace = bettingPlace;

        ToggleUIVisibility(true);
    }

    public void SetBetCount(int totalBet, int totalBetSum)
    {
        var ratio = totalBetSum == 0 || totalBet == 0 ? 0f : totalBet / (double)totalBetSum * 100;
        var round = ratio % 0.5f == 0 ? Math.Ceiling(ratio) : Math.Floor(ratio);
        
        votePlayer.text = $"{round}%";
    }

    private void OnBettingPlaceChange()
    {
        Logger.Info("OnBettingPlaceChange BettingPlace ", JsonConvert.SerializeObject(BettingPlace));

        if (BettingPlace == null)
        {
            State = BettingPlayerState.Default;
            return;
        }
        
        if (!string.IsNullOrEmpty(BettingPlace.Result))
        {
            if (
                BettingPlace.Result == "win" &&
                BettingPlace.BetUserId == bettingPlayerInfo.id ||
                BettingPlace.Result == "loss" &&
                BettingPlace.BetUserId != bettingPlayerInfo.id
            )
            {
                State = BettingPlayerState.ResultWin;
            }
            else if (
                BettingPlace.Result == "loss" &&
                BettingPlace.BetUserId == bettingPlayerInfo.id ||
                BettingPlace.Result == "win" &&
                BettingPlace.BetUserId != bettingPlayerInfo.id
            )
            {
                State = BettingPlayerState.ResultLoss;
            }
            return;
        }
        
        if (BettingPlace.BetUserId == bettingPlayerInfo.id)
        {
            State = BettingPlayerState.Selected;
        }
        else
        {
            State = BettingPlayerState.Ignored;
        }
    }

    private void OnStateChange()
    {
        Logger.Info("State ", JsonConvert.SerializeObject(State.ToString()));

        claimBtn?.gameObject.SetActive(
            BettingPlace != null &&
            !string.IsNullOrEmpty(BettingPlace.Result) &&
            BettingPlace.BetUserId == bettingPlayerInfo.id
        );

        selectBtn.gameObject.SetActive(
            BettingPlace == null ||
            string.IsNullOrEmpty(BettingPlace?.Result)
        );

        switch (State)
        {
            case BettingPlayerState.Default:
                background.sprite = bgDefault;
                // blur.SetActive(false);
                selectBtn.interactable = true;
                selectBtn.enabled = true;
                
                SetResultUI(true);
                
                // selectBtn.GetComponent<ButtonBehavior>().btnText.text = "Select";
                selectBtn.GetComponent<ButtonBehavior>().btnText.text = LanguageKeys.CommonSelectBtn.Text();

                SetUIStyle(true);
                break;
            case BettingPlayerState.Selected:
                background.sprite = bgSelected;
                // blur.SetActive(false);
                selectBtn.interactable = true;
                selectBtn.enabled = false;
                // selectBtn.GetComponent<ButtonBehavior>().btnText.text = "Selected";
                selectBtn.GetComponent<ButtonBehavior>().btnText.text = LanguageKeys.BettingHouseSelectedBtn.Text();

                SetUIStyle(true);
                break;
            case BettingPlayerState.Ignored:
                background.sprite = bgDefault;
                selectBtn.interactable = false;
                // blur.SetActive(true);
                // selectBtn.GetComponent<ButtonBehavior>().btnText.text = "Select";
                selectBtn.GetComponent<ButtonBehavior>().btnText.text = LanguageKeys.CommonSelectBtn.Text();

                SetUIStyle(false);
                break;
            case BettingPlayerState.ResultWin:
                background.sprite = bgWin;

                // claimBtn.GetComponent<ButtonBehavior>().btnText.text = "Claim Reward";
                claimBtn.GetComponent<ButtonBehavior>().btnText.text = LanguageKeys.CommonClaimRewardBtn.Text();
     
                SetResultUI(true);
                
                SetUIStyle(true);
                break;
            case BettingPlayerState.ResultLoss:
                background.sprite = bgLose;

                // claimBtn.GetComponent<ButtonBehavior>().btnText.text = "Next Match";
                claimBtn.GetComponent<ButtonBehavior>().btnText.text = LanguageKeys.BettingHouseNextMatchBtn.Text();

                SetResultUI(false);
                
                SetUIStyle(false);
                break;
            default:
                break;
        }
    }

    private void SetResultUI(bool isWinning)
    {
        resultBg.sprite = isWinning ? winSprite : loseSprite;
        votePlayer.color = isWinning ? votePlayerColorWin : votePlayerColorLose;
    }

    private void SetUIStyle(bool isActive)
    {
        playerAvatar.isDisable = isActive;
        
        BettingUnits.ForEach(unit =>
        {
            unit.SetUI(isActive);
        });

        namePlayerTextMeshProUGUI.color = isActive ? textActiveColor : textDisabledColor;
    }
    
    public async Task<IApiUsers> GetPlayerInfo(string userId)
    {
        try
        {
            var rs = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, new List<string>() { userId });
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }
}
