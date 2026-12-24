using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class SkipSingleProgressModal : MonoBehaviour
{
    /// <summary>
    /// This is for calculating how much crystal should be spent to skip the whole progress
    /// </summary>
    private readonly float _skipProgressParam = 1f;

    private Throttle _throttle = new(1);
    private SkipProductionModal _skipProductionModal;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _descText;
    [SerializeField] private Sprite _disabledBtnSprite;

    // ticket button
    [SerializeField] private TMP_Text _ticketRequireText;
    [SerializeField] private TMP_Text _ticketOwnedText;
    [SerializeField] private Button _ticketOwnedBtn;

    //crystal button
    [SerializeField] private TMP_Text _crystalRequireText;
    [SerializeField] private TMP_Text _crystalOwnedText;
    [SerializeField] private Button _crystalOwnedBtn;

    
    private Func<double> _getRemainTime;
    private RpcResource _currentOwnerCrytal;
    private RpcResource _currentHourGlass;
    private int _currentRequireCrystal = 1;

    private int CurrentRequireCrystal
    {
        get => _currentRequireCrystal;
        set
        {   
            _currentRequireCrystal = value;
            _crystalRequireText.text = CurrentRequireCrystal.ToString();
            _crystalRequireText.rectTransform.sizeDelta = new Vector2(_crystalRequireText.preferredWidth, _crystalRequireText.rectTransform.sizeDelta.y);
        }
    }    private int _currentRequireHourGlass = 1;
    public int CurrentRequireHourGlass
    {
        get => _currentRequireHourGlass;
        set
        {
            _currentRequireHourGlass = value;
            _ticketRequireText.text = CurrentRequireHourGlass.ToString();
            _ticketRequireText.rectTransform.sizeDelta = new Vector2(_ticketRequireText.preferredWidth, _ticketRequireText.rectTransform.sizeDelta.y);
        }
        
    }    private void Awake()
    {
        _skipProductionModal ??= GetComponentInParent<SkipProductionModal>();
        
    }

    private void Start()
    {
        _currentOwnerCrytal = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x=> x.ResourceId == "R-02");
        _currentHourGlass = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x=> x.ResourceId == "R-52");
        DisplaySkipWithResourceBtn();
    }

    private void OnDisable()
    {
        if (_countDownTween != null && _countDownTween.active) 
            _countDownTween.Kill();
    }

    public void DisplayData(SkipProductionModal.ProductSkippingType type, Func<double> totalSecondsGetter)
    {
        _getRemainTime = totalSecondsGetter;   
        switch (type)
        {
            case SkipProductionModal.ProductSkippingType.EggHatching:
            case SkipProductionModal.ProductSkippingType.EggProducing:
            {
                _descText.text = LanguageKeys.RemainHatchingTime.Text();
                break;
            }
            case SkipProductionModal.ProductSkippingType.FrameProducing:
            {
                _descText.text = LanguageKeys.RemainProducingTime.Text();
                break;
            }
        }
        
       
        RunCountdown(totalSecondsGetter, (totalSecondsGetter) =>
        {
            var totalSeconds = totalSecondsGetter.Invoke();
            if (totalSeconds < 1  && _countDownTween != null)
            {
                _countDownTween.Kill();
                ModalController.Instance.CloseModal(_skipProductionModal.gameObject);
                return;
            }
            TimeSpan timeSpan = TimeSpan.FromSeconds(totalSeconds);
            _timerText.text = $" {timeSpan.Hours}h {timeSpan.Minutes}m {timeSpan.Seconds}s";
            AdjustLabelWithContentPosition(_timerText);
            CurrentRequireCrystal = (int)(Mathf.CeilToInt((float)timeSpan.TotalSeconds / 60) * _skipProgressParam);
            _currentRequireHourGlass = (int)_skipProgressParam;
            DisplaySkipWithResourceBtn();
        });

       
    }

    private void DisplaySkipWithResourceBtn()
    {
        
        var ownedCrystal = _currentOwnerCrytal?.Count ?? 0;
        _crystalOwnedText.text = " " + ownedCrystal;
        _crystalOwnedText.rectTransform.sizeDelta = new Vector2(_crystalOwnedText.preferredWidth, _crystalOwnedText.rectTransform.sizeDelta.y);
        if (ownedCrystal < CurrentRequireCrystal || CurrentRequireCrystal == 0)
        {
            _crystalOwnedBtn.interactable = false;
        }
        else
        {
            _crystalOwnedBtn.interactable = true;
        }

      
        AdjustLabelWithContentPosition(_crystalOwnedText);

        
       
        var ownedHourGlass = _currentHourGlass?.Count ?? 0;
        _ticketOwnedText.text = " " + ownedHourGlass;
        _ticketOwnedText.rectTransform.sizeDelta = new Vector2(_ticketOwnedText.preferredWidth, _ticketOwnedText.rectTransform.sizeDelta.y);
        if (ownedHourGlass < CurrentRequireHourGlass || CurrentRequireHourGlass == 0)
        {
            _ticketOwnedBtn.interactable = false;
        }
        else
        {
            _ticketOwnedBtn.interactable = true;
        }
        AdjustLabelWithContentPosition(_ticketOwnedText);
    }

    private Tween _countDownTween;
    private void RunCountdown(Func<double> totalSeconds, Action<Func<double>> onCountDown)
    {
        _countDownTween = DOTween.Sequence()
            .AppendCallback(() =>
            {
                onCountDown.Invoke(totalSeconds);
            })
            .AppendInterval(1f)
            .SetLoops(-1, LoopType.Restart)
            .Play();
    }


    /// <summary>
    /// Adjust position for UI with format "labelContent": "text"
    /// </summary>
    /// <param name="labelContent"></param>
    /// <param name="text"></param>
    public void AdjustLabelWithContentPosition(TMP_Text text)
    {
        var label = text.rectTransform.parent.transform as RectTransform;
        if (label is not RectTransform labelContent) 
            return;
        if (labelContent.TryGetComponent(out TMP_Text labelText))
        {
            labelContent.sizeDelta = new Vector2(labelText.preferredWidth, labelContent.sizeDelta.y);
        }

        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.sizeDelta = new Vector2(text.preferredWidth, text.rectTransform.sizeDelta.y);
        labelContent.anchoredPosition = new Vector2(-text.preferredWidth / 2, labelContent.anchoredPosition.y);
    }
    
    
    public void OnSkipBtnWithCrystalClicked()
    {
        _throttle.Run(async () =>
        {
            await SkipWithCrystal();
        });
        
    }
    
    public void OnSkipBtnWithHourGlassClicked()
    {
        _throttle.Run(async () =>
        {
            await SkipWithHourGlass();
        });
        
    }

    private async Task SkipWithCrystal()
    {
        var req = PrepareRequest("R-02");
        Logger.Info("HoaiNam", $"skip request: \n{JsonConvert.SerializeObject(req)}");
        var rs = await ServerController.Instance.RpcClient.SkipProduceJob(
            Common.gameConfig.Session,
            req.user_resource_id,
            req.slot,
            req.property,
            req.quantity,
            req.position,
            req.resource_id,
            req.amount);
        
        _skipProductionModal.ClosePopup(true);
    }

    private async Task SkipWithHourGlass()
    {
        var req = PrepareRequest("R-52", false, 1);
        Logger.Info("HoaiNam", $"skip request: \n{JsonConvert.SerializeObject(req)}");
        var rs = await ServerController.Instance.RpcClient.SkipProduceJob(
            Common.gameConfig.Session,
            req.user_resource_id,
            req.slot,
            req.property,
            req.quantity,
            req.position,
            req.resource_id,
            req.amount);
        
        _skipProductionModal.ClosePopup(true);
    }

    
    private SkipProduceJob PrepareRequest(string requiredResource, bool calcAmountByTime = true, int fixedAmount = 0)
    {
        var secondLeft = _getRemainTime.Invoke();
        if (secondLeft <= 0)
        {
            _skipProductionModal.ClosePopup();
            return null;
        }
        var crystal = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x=> x.ResourceId == requiredResource);
        if (crystal?.Count == 0)
        {
            return null;
        }
        var currentSkipProgressData = _skipProductionModal.CurrentSkipProgressData;
        currentSkipProgressData.requireResourceId = requiredResource;
        currentSkipProgressData.requireAmount = CurrentRequireCrystal;
        var amount = calcAmountByTime ? currentSkipProgressData.requireAmount : fixedAmount;
        var res = new SkipProduceJob()
        {
            user_resource_id = currentSkipProgressData.userResourceId,
            slot = currentSkipProgressData.slot,
            property = currentSkipProgressData.property,
            quantity = currentSkipProgressData.quantity,
            position = currentSkipProgressData.position,
            resource_id = currentSkipProgressData.requireResourceId,
            amount = amount,
        };
        return res;
    }
}
