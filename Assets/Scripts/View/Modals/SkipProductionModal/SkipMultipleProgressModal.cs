using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class SkipMultipleProgressModal : MonoBehaviour
{
    private SkipProductionModal _skipProductionModal;
    private Throttle _throttle = new(1);
    
    [SerializeField] private TMP_Text _totalItemCraftingText;
    [SerializeField] private Sprite _disabledBtnSprite;

    // ticket button
    [SerializeField] private TMP_Text _ticketRequireText;
    [SerializeField] private TMP_Text _ticketOwnedText;
    [SerializeField] private Button _ticketOwnedBtn;

   
    //crystal button
    [SerializeField] private TMP_Text _crystalRequireText;
    [SerializeField] private TMP_Text _crystalOwnedText;
    [SerializeField] private Button _crystalOwnedBtn;



    [SerializeField] private TMP_Text _itemToSkipCountText;

    private Func<double> _getRemainTime;
    public bool _canSkip;
    /// <summary>
    /// For calculating how much crystal should be spent to skip the whole progress
    /// </summary>
    private readonly float _skipProgressParam = 1f;
    private int _itemToSkipCount = 1;
    private int _totalItemToSkip;
    private RpcResource _currentOwnerCrytal;
    private RpcResource _currentHourGlass;
    private int TotalItemToSkip
    {
        get => _totalItemToSkip;
        set
        {
            if (!gameObject) return;
            _totalItemToSkip = value;
            _totalItemCraftingText.text = value.ToString();
            AdjustLabelWithContentPosition(_totalItemCraftingText);
        }
    }

    private int ItemToSkipCount
    {
        get => _itemToSkipCount;
        set
        {
            _itemToSkipCount = Mathf.Clamp(value, 1, TotalItemToSkip);
            _itemToSkipCountText.text = ItemToSkipCount.ToString();
        }
    }
    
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
    }

    private Action _refreshAction;

    private int _currentRequireHourGlass = 1;
    public int CurrentRequireHourGlass
    {
        get => _currentRequireHourGlass;
        set
        {
            _currentRequireHourGlass = value;
            _ticketRequireText.text = CurrentRequireHourGlass.ToString();
            var ticket = Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x=> x.ResourceId == "R-52");
            var ownedTicket = ticket?.Count ?? 0;
            if (value > ownedTicket)
            {
                _ticketOwnedBtn.interactable = false;
            }
            else
            {
                _ticketOwnedBtn.interactable = true;
            }
            _ticketRequireText.rectTransform.sizeDelta = new Vector2(_ticketRequireText.preferredWidth, _ticketRequireText.rectTransform.sizeDelta.y);
        }
        
    }
    
    private void Awake()
    {
        Logger.Info("HoaiNam", "_skipProductionModal ??= GetComponentInParent");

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
        transform.DOKill();
        _countDownTween.Kill();
        /*if (_countDownTween != null && _countDownTween.active) 
            _countDownTween.Kill();*/
    }

    private void OnDestroy()
    {
        transform.DOKill();
        _countDownTween.Kill();
    }

    private void OnProductionComplete()
    {
        Logger.Info("HoaiNam", "OnProductionComplete");
        _canSkip = false;
        StartCoroutine(IEOnProductionComplete());
    }


    private IEnumerator IEOnProductionComplete()
    {
        yield return new WaitUntil(() => _skipProductionModal.CurrentProgress.progressBarController.Progress <= 0f);
        _canSkip = true;
    }


    public void DisplayData(Func<double> totalSecondsGetter, Func<int> quantityGetter)
    {
        _canSkip = true;
        _getRemainTime = totalSecondsGetter;
      
        RunCountdown(() =>
        {
            var totalSeconds = totalSecondsGetter.Invoke();
//            Logger.Info("HoaiNam", $"total seconds: {totalSeconds}");
            if (totalSeconds < 1 && _countDownTween != null)
            {
                var quantityLeft = quantityGetter.Invoke();
                if (quantityLeft > 0)
                {
                    DisplayData(totalSecondsGetter, quantityGetter);
                    StartCoroutine(IEPreventSkip());
                }
                else
                {
                    ModalController.Instance.CloseModal(_skipProductionModal.gameObject);
                }
                _countDownTween.Kill();
                return;
            }

            var timeSpan = TimeSpan.FromSeconds(totalSeconds);
      
            TotalItemToSkip = quantityGetter.Invoke();
            if (ItemToSkipCount > TotalItemToSkip) ItemToSkipCount = TotalItemToSkip;
            var totalTimeToSkip = (Mathf.CeilToInt((float)timeSpan.TotalSeconds / 60) +
                                   Mathf.CeilToInt((ItemToSkipCount - 1) * _skipProductionModal.productionRate / 60)) * _skipProgressParam;
            CurrentRequireCrystal = (int)totalTimeToSkip;
            CurrentRequireHourGlass = (int)_skipProgressParam * ItemToSkipCount;
            
            DisplaySkipWithResourceBtn();
           
        });
    }

    private IEnumerator IEPreventSkip()
    {
        _canSkip = false;
        yield return new WaitForSeconds(4f);
        _canSkip = true;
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
        
     
        var ownedTicket = _currentHourGlass?.Count ?? 0;
        _ticketOwnedText.text = " " + ownedTicket;
        _ticketOwnedText.rectTransform.sizeDelta = new Vector2(_ticketOwnedText.preferredWidth, _ticketOwnedText.rectTransform.sizeDelta.y);
        //Debug.Log("khoa:"+ownedTicket+"/"+CurrentRequireHourGlass);
        if (ownedTicket < CurrentRequireHourGlass || CurrentRequireHourGlass == 0)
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
    private void RunCountdown(Action onCountDown)
    {
        _refreshAction = onCountDown.Invoke;
        _countDownTween.Kill();
        _countDownTween = DOTween.Sequence()
            .AppendCallback(onCountDown.Invoke)
            .AppendInterval(0.5f)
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

    public void OnAddSkipItemClicked(int count = 1)
    {
        ItemToSkipCount += count;
        _refreshAction?.Invoke();
    }
    
    public void OnRemoveSkipItemClicked(int count = 1)
    {
        ItemToSkipCount -= count;
        _refreshAction?.Invoke();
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
        if (!_canSkip) return;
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
        if (!_canSkip) return;
        var req = PrepareRequest("R-52", false, CurrentRequireHourGlass);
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
        var secondsLeft = _getRemainTime.Invoke();
        if (secondsLeft <= 0)
        {
            Logger.Info("HoaiNam", "Time up: quit");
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
            quantity = Mathf.Min(currentSkipProgressData.quantity, ItemToSkipCount),
            position = currentSkipProgressData.position,
            resource_id = currentSkipProgressData.requireResourceId,
            amount = amount,
        };
        return res;
    }
}
