using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildingInfoTooltip : MonoBehaviour
{
    public CanvasGroup canvasGroup;

    [Header("Default Layout")] 
    public GameObject defaultLayout;
    public TextMeshProUGUI Rarity;
    public TextMeshProUGUI Productivity;

    public Image element;
    public List<Sprite> ElementList = new List<Sprite>();
    
    public RectTransform RarityBlockLayout;
    public RectTransform ProductivityLayout;

    [Header("Betting House Layout")]
    public GameObject bettingLayout;
    public CountdownTimer countdownTimer;
    
    private DateTime _bettingHouseEndTime = DateTime.MinValue;
    private bool _allowFetchBettingAPI;
    
    public GameObject currentLayout;
    
    public enum BuildingInfoTooltipLayout
    {
        Default,
        BettingHouse
    }

    public BuildingSlotController buildingSlotController;

    public bool isHidden = false;

    
    private RectTransform _rectTransform;
    
    public void Awake()
    {
        _allowFetchBettingAPI = true;
        
        canvasGroup.alpha = 0;
        _rectTransform = gameObject.GetComponent<RectTransform>();
    }
    
    // public void SetData(string rarity, string productivity, int elementIndex)
    // {
    //     Rarity.text = rarity;
    //     Productivity.text = productivity;
    //
    //     element.sprite = ElementList.ElementAt(elementIndex);
    //     
    //     LayoutRebuilder.ForceRebuildLayoutImmediate(RarityBlockLayout);
    //     LayoutRebuilder.ForceRebuildLayoutImmediate(ProductivityLayout);
    // }

    public async Task SetData(BuildingSlotController buildingSlotController, BuildingInfoTooltipLayout layout)
    {
        switch (layout)
        {
            case BuildingInfoTooltipLayout.Default:
                defaultLayout.SetActive(true);
                bettingLayout.SetActive(false);
                
                var level = await buildingSlotController.GetLevel();
                var raw = buildingSlotController?.buildingData?.Properties?.Trim();
                BuildingProperty property = null;
                if (!string.IsNullOrEmpty(raw) && raw.StartsWith("{"))
                {
                    try
                    {
                        property = JsonConvert.DeserializeObject<BuildingProperty>(raw);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"BuildingInfoTooltip: failed to parse BuildingProperty: {e.Message}");
                    }
                }
                if (property == null) break;
                var elementIndex = property.element;
                
                Rarity.text = buildingSlotController.buildingData.Rarity.ToString();
                Productivity.text = level.ToString();

                element.sprite = ElementList.ElementAt(elementIndex);
        
                LayoutRebuilder.ForceRebuildLayoutImmediate(RarityBlockLayout);
                LayoutRebuilder.ForceRebuildLayoutImmediate(ProductivityLayout);
                
                SetVisibility(true);
                
                break;
            case BuildingInfoTooltipLayout.BettingHouse:
                defaultLayout.SetActive(false);
                bettingLayout.SetActive(true);

                await SetBettingMatch();
                
                SetVisibility(true);
                break;
        }
    }
    
    private async Task SetBettingMatch()
    {
        countdownTimer.T_OnTimeOut -= OnBettingMatchTimeOut;
        
        if (
            // _bettingHouseEndTime == DateTime.MinValue
            // Common.allowFetchBettingAPI
            _allowFetchBettingAPI
            )
        {
            try
            {
                var bettingMatch = await ServerController.Instance.Rpc.GetBettingMatch(Common.gameConfig.Session);

                if (
                    bettingMatch.Item1 != null &&
                    string.IsNullOrEmpty(bettingMatch?.Item2?.Result)
                )
                {
                    _bettingHouseEndTime = DateTime.Parse(bettingMatch.Item1.EndTime);
                    SetCountDown();
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                SetVisibility(false);
            }
            finally
            {
                // Common.allowFetchBettingAPI = false;
                _allowFetchBettingAPI = false;
            }
        }
    }

    private void SetCountDown()
    {

        countdownTimer.Countdown(_bettingHouseEndTime);
                
        countdownTimer.T_OnTimeOut += OnBettingMatchTimeOut;

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
                
        isHidden = false;
    }

    public void SetVisibility(bool isActive)
    {
        print($"set visibilit {isActive}");
        gameObject.SetActive(isActive);
    }

    private void OnBettingMatchTimeOut()
    {
        StartCoroutine(IE_RefreshBettingMatch());
    }

    private IEnumerator IE_RefreshBettingMatch()
    {
        yield return new WaitForSeconds(2);
        
        Task.Run(async () =>
            {
                await buildingSlotController.CheckBettingResultStatus();
                await SetBettingMatch();
            })
       ;
    }
    
    public void FadeIn()
    {
        canvasGroup.DOFade(1,0.05f);
    }
    
    public void FadeOut()
    {
        canvasGroup.DOFade(0,0.05f).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }
}

