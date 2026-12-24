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

public class BattlePassPremiumPurchase : MonoBehaviour
{
    public Button CloseBtn;

    [Header("Info")] public TextMeshProUGUI Name;
    public TextMeshProUGUI Duration;

    [Header("Premium UI")] public TextMeshProUGUI PremiumDescription;
    public Button PremiumBtn;
    public Image PremiumBtnResourceImage;
    public TextMeshProUGUI PremiumBtnText;

    [Header("Premium Plus UI")] public TextMeshProUGUI PremiumPlusDescription;
    public Button PremiumPlusBtn;
    public Image PremiumPlusBtnResourceImage;
    public TextMeshProUGUI PremiumPlusBtnText;

    private BattlePass BattlePass;

    public Func<Task> OnPurchaseSuccessDelegate = null;

    public GameObject Loader;
    private readonly Throttle _throttle = new Throttle(1);

    public void Awake()
    {
        CloseBtn.onClick.AddListener(Close);

        PremiumBtn.onClick.AddListener(async () =>
        {
            _throttle.Run(async () =>
            {
                await PurchasePremiumHandle(
                    PurchasePremium,
                    LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(),
                    LanguageKeys.BattlepassDialogPremiumPassSuccessMsg.Text()
                );
            });
        });

        PremiumPlusBtn.onClick.AddListener(async () =>
        {
            _throttle.Run(async () =>
            {
                await PurchasePremiumHandle(
                    PurchasePremiumPlus,
                    LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(),
                    LanguageKeys.BattlepassDialogPremiumPassPlusSuccessMsg.Text()
                );
            });
        });
    }

    public void Start()
    {
        RenderBattlePassInfo();
    }

    private async Task PurchasePremiumHandle(Func<Task<bool>> optionFnc, string titleMsg, string successMessage)
    {
        // Loader.SetActive(true);
        var rs = await optionFnc?.Invoke();
        // Loader.SetActive(false);

        if (rs)
        {
            ModalController.Instance.ShowAlert(
                titleMsg,
                successMessage,
                onOk: Close
            );

            await OnPurchaseSuccessDelegate?.Invoke();

        }
        else
        {
            ModalController.Instance.ShowAlert(
                LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(),
                LanguageKeys.BattlePassPurchaseFail.Text()
            );
        }
    }

    private async Task<bool> PurchasePremium()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.UnlockBattlePassPremium(Common.gameConfig.Session, BattlePass.Id, false);

            return true;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return false;
    }

    private async Task<bool> PurchasePremiumPlus()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.UnlockBattlePassPremium(Common.gameConfig.Session, BattlePass.Id, true);

            return true;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return false;
    }
    
    public void RenderComponents(BattlePass battlePass)
    {
        BattlePass = battlePass;

        var properties = JsonConvert.DeserializeObject<BattlePassProperties>(battlePass.Properties);

        var premiumUnlockOption = properties.UnlockPremium.ToList().First();
        RenderPremiumOption(premiumUnlockOption);

        var premiumPlusUnlockOption = properties.UnlockPremiumPlus.ToList().First();
        var premiumPlusLevelBonus = properties.UnlockPremiumPlusReward.ToList().First();
        RenderPremiumPlusOption(premiumPlusLevelBonus,premiumPlusUnlockOption);
    }

    private void RenderPremiumOption(ResourceQuantity resourceQuantity)
    {
        PremiumDescription.text = LanguageKeys.BattlepassPremiumPassSubtitle.Text();
        PremiumBtnText.text = resourceQuantity.Quantity.ToString();

        StartCoroutine(RenderRewardIcon(resourceQuantity.Id, PremiumBtnResourceImage));
    }

    private void RenderPremiumPlusOption(ResourceQuantity bonusLevelResourceQuantity,ResourceQuantity resourceQuantity)
    {
        PremiumPlusDescription.text = LanguageKeys.BattlepassPremiumPassPlusSubtitle.Text().Replace("[NUMBER]", bonusLevelResourceQuantity.Quantity.ToString());
        PremiumPlusBtnText.text = resourceQuantity.Quantity.ToString();

        StartCoroutine(RenderRewardIcon(resourceQuantity.Id, PremiumPlusBtnResourceImage));
    }

    private IEnumerator RenderRewardIcon(string rewardId, Image image)
    {
        image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, image));

        image.color = new Color(image.color.r, image.color.g, image.color.b, 1f);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
    
    private void RenderBattlePassInfo()
    {
        var currentBattlePass = GameStorage.GetCurrentBattlePass(Common.gameConfig.GameStorage.BattlePassInfo);

        //Name.text = currentBattlePass.Name;
        
        if (null != null)
        {
            // SetRemainingTime();
        }
    }
    
    public void SetRemainingTime( DateTime endTime, Func<Task> OnTimeout = null)
    {
        SetTimer(endTime, OnTimeout);
        
        Duration.gameObject.SetActive(true);
    }
    
    public void SetTimer(DateTime resetDate, Func<Task> OnTimeout = null)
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

        StartCoroutine(IE_SetTimer(resetDate, OnTimeout));
    }

    private IEnumerator IE_SetTimer(DateTime resetDate, Func<Task> OnTimeout = null)
    {
        var timespan = (double)1.0f;

        while (timespan > 0.0f)
        {
            var currentTimeToSec = resetDate.Subtract(Common.gameConfig.ServerTime).TotalSeconds;
            timespan = currentTimeToSec;

            var ENABLE_SECOND_TIMESPAN_THRESHOLD = 1f * 60 * 60;
            var displaySecond = timespan < ENABLE_SECOND_TIMESPAN_THRESHOLD ? true : false;

            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeDisplayFormat.Text, displaySecond);
            Duration.text = remainingTimeText;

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
