using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;


public class RefinedFrameSection : MonoBehaviour
{
   
    public BuildingProduct buildingProduct;

    // Biến sử dụng cho doubleClick 
    private bool _isClicking = false;
    private float _clickTimeThreshold = 0.3f;
    private float _lastClickTime = 0f;

    private Coroutine countdownCoroutine; // Biến lưu trữ coroutine đang chạy
    public RefinedWorkshopItem refinedWorkshop;
    private bool isSelected = false;
    public string selectedImg;
    
    public string completeID; 
    
    private bool _onMove = false;
    private int _positionIndex = 0;
    public RectTransform rectTransform;

    private Coroutine currentCoroutine;
    private float initialWidth;
    private float widthHolder = 285;
    private float widthInner = 0f;

    public int totalSeconds = 0; //thời gian chạy trong 1 resource
    private int multipliedTotalSeconds = 0;
    private float elapsedTimeCountdown = 0f;

    [Header("Begin Production")]
    public GameObject imgAddProduction;
    public GameObject shadow;
    public GameObject imgProduction;
    public Image imgStone;
    public GameObject productQuantity;
    public GameObject imgSubResource1;
    public TextMeshProUGUI textSubResource1;
    public GameObject imgSubResource2;
    public TextMeshProUGUI textSubResource2;
    public GameObject beginBtn;

        
    [Header("Init Production")]
    
    public TextMeshProUGUI timeProduction;
    public ProducingProgress producingProgress;
    [Header("Selected Production")]
    // public GameObject producingBtn;
    [Header("Selected Production")]
    public GameObject groupClaimBtn;
    public bool hasActionBegun = false;
    // private void Awake()
    // {
    //     imgStone = imgProduction.GetComponent<Image>();
    // }
    public bool isSelecting = false;

    public enum AssignStone
    {
        Blank,
        Selecting,
        Selected,
        Complete
 
    }
    
    public AssignStone currentState;

    [Header("Data")]
    public RpcResourceOnTask  resourceTask;
    public void setState(AssignStone assignStone)
    {
        print("set State " + currentState + " in pos " + _positionIndex);

        currentState = assignStone;
        switch (currentState)
        {
            case AssignStone.Blank:
                imgAddProduction.SetActive(true);
                DisableSelectingItem();
                producingProgress.gameObject.SetActive(false);

                // producingBtn.SetActive(false);
                break;
            case AssignStone.Selecting:
               // ActiveSelectingItem();
                break;
            case AssignStone.Selected:
             print("selected !" + _positionIndex);
                imgAddProduction.SetActive(false);
                imgProduction.SetActive(true);
                shadow.SetActive(true);
                productQuantity.SetActive(false);
                beginBtn.SetActive(false);
             //   producingBtn.SetActive(true);

                producingProgress.gameObject.SetActive(true);

                producingProgress.onComplete = () =>
                {
                    setState(AssignStone.Complete);
                };
                producingProgress.productTaskData = resourceTask;

                break;
            case AssignStone.Complete:
                imgAddProduction.SetActive(false);
                // ResetProgress();
             //   producingBtn.SetActive(false);
                shadow.SetActive(true);
                imgProduction.SetActive(true);
                // loadingProducing.SetActive(false);
                producingProgress.gameObject.SetActive(false);
                groupClaimBtn.SetActive(true); 

                break;
        }
    }

    public bool IsState(AssignStone state)
    {
        return currentState == state;
    }
    public void SelectingStone(RefinedWorkshopItem refinedWorkshopItem)
    {
        buildingProduct =  refinedWorkshopItem.buildingProductItem;
       // SetdataFromResource(refinedWorkshopItem);
       
       SetDataResource(refinedWorkshopItem);
       ActiveSelectingItem();
    }
    
    public void SetdataFromResource(RefinedWorkshopItem refinedWorkshopItem)
    {
        selectedImg = refinedWorkshopItem.buildingProductItem.id; 
        
        buildingProduct.id =  selectedImg  ;
        print($"id image {buildingProduct.id}");
        StartCoroutine(Common.RenderResourceIcon(  buildingProduct.id, imgStone));
        SetDataResource(refinedWorkshopItem);
    }
    
    public void SetImageResource(string id)
    {
          StartCoroutine(Common.RenderResourceIcon( id, imgStone));
    }
  
    public void SetDataResource(RefinedWorkshopItem refinedWorkshopItem)
    {
 
        int quantityRs0 = GameStorage.GetResourceQuantity(refinedWorkshopItem.buildingProductItem.resources[0].id);
        int quantityRs1 = GameStorage.GetResourceQuantity(refinedWorkshopItem.buildingProductItem.resources[1].id);

        selectedImg = refinedWorkshopItem.buildingProductItem.id;

        StartCoroutine(Common.RenderResourceIcon(selectedImg , imgStone));
     
        
        SetQuantityResource(quantityRs0,refinedWorkshopItem.buildingProductItem.resources[0].quantity, quantityRs1, refinedWorkshopItem.buildingProductItem.resources[1].quantity);
   
        StartCoroutine(Common.RenderResourceIcon(refinedWorkshopItem.buildingProductItem.resources[0].id, imgSubResource1.GetComponent<Image>()));
        StartCoroutine(Common.RenderResourceIcon(refinedWorkshopItem.buildingProductItem.resources[1].id, imgSubResource2.GetComponent<Image>()));
    }
    
    public void SelectFirstProduct(List<BuildingProduct> buildingProducts)
    {
        ActiveSelectingItem();
        
        //BuildingProduct firstProduct = buildingProducts.Find(product => true);
    
       
        int quantityRs0 = GameStorage.GetResourceQuantity(buildingProducts[0].resources[0].id);
        int quantityRs1 = GameStorage.GetResourceQuantity(buildingProducts[0].resources[1].id);

        if (buildingProducts[0] != null)
        {
            //buildingProduct.id = buildingProducts[0].id;
            selectedImg = buildingProducts[0].id;

            StartCoroutine(Common.RenderResourceIcon( selectedImg, imgStone));
            StartCoroutine(Common.RenderResourceIcon(buildingProducts[0].resources[0].id, imgSubResource1.GetComponent<Image>()));
            StartCoroutine(Common.RenderResourceIcon(buildingProducts[0].resources[1].id, imgSubResource2.GetComponent<Image>()));
         
            SetQuantityResource(quantityRs0,buildingProducts[0].resources[0].quantity, quantityRs1, buildingProducts[0].resources[1].quantity);
            
        }   
    }
    
    public void ActiveSelectingItem()
    {
        imgAddProduction.SetActive(false);
        shadow.SetActive(true);
        imgProduction.SetActive(true);
        productQuantity.SetActive(true);
        beginBtn.SetActive(true);
    }
    
    public void DisableSelectingItem()
    {
        shadow.SetActive(false);
        imgProduction.SetActive(false);
        productQuantity.SetActive(false);
        beginBtn.SetActive(false);
        // loadingProducing.SetActive(false);
        groupClaimBtn.SetActive(false); 
    }
    public void ActiveProducingBtn(bool checkProductBtn)
    {
        if (checkProductBtn )
        {
            //       producingBtn.SetActive(true);
            // loadingProducing.SetActive(true);
        }
        else
        {
            // producingBtn.SetActive(false);
            // loadingProducing.SetActive(false);

        }
    }
    public void ActiveClaimBtn(bool checkClaim)
    {
        if (checkClaim )
        {
            groupClaimBtn.SetActive(true);
        }
        else
        {
            groupClaimBtn.SetActive(false);
        }
    }
    public void SetQuantityResource(int resource1, int quantity1 ,int resource2, int quantity2 )
    {
        textSubResource1.text = 
        $"{Common.FormatTextQuantity(Common.FormatCurrency(resource1),resource1 >= quantity1) }/<color=#F9DDA6>{Common.FormatCurrency(quantity1)}</color>";

        textSubResource2.text = 
            $"{Common.FormatTextQuantity(Common.FormatCurrency(resource2),resource2 >= quantity2) }/<color=#F9DDA6>{Common.FormatCurrency(quantity2)}</color>";

        // print($"quantity1 {quantity1} resource1 {resource1} ");
        //
        // if (resource1 >= quantity1)
        // {
        //      textSubResource1.text = $"<color=white>{resource1}</color> <color=#F8DB9B>/{quantity1}</color>";
        //         
        // }
        // else
        // {
        //     textSubResource1.text = $"<color=red>{resource1}</color> <color=#F8DB9B>/{quantity1}</color>";
        // }
        //
        // if (resource2 >= quantity2)
        // {
        //     textSubResource2.text = $"<color=white>{resource2}</color> <color=#F8DB9B>/{quantity2}</color>";
        // }  
        // else
        // {
        //    textSubResource2.text = $"<color=red>{resource2}</color> <color=#F8DB9B>/{quantity2}</color>";
        //
        // }

        if (resource1 < quantity1 || resource2 < quantity2)
        {
            beginBtn.GetComponent<Button>().interactable = false;
        }
        else
        {
            beginBtn.GetComponent<Button>().interactable = true;

        }

    }
   
  
    
    public int positionIndex
    {
        get { return _positionIndex; }
        set
        {
            _positionIndex = value;
            rectTransform.anchoredPosition = new Vector2(_positionIndex * 500, -70);
        }
    }
   
    public void CompleteMoving()
    {
        _onMove = false;
    }
  
    public void moveLeft()
    {
        if (_onMove)
        {
            return;
        }
        _onMove = true;
        
        var tweenerCore = rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x  + 500  , 0.12f).SetEase(Ease.Linear);

        tweenerCore.onComplete = CompleteMoving;
        _positionIndex++;
    }

    public void moveRight()
    {
        if (_onMove)
        {
            return;
        }
        _onMove = true;
 
        var tweenerCore = rectTransform.DOAnchorPosX( rectTransform.anchoredPosition.x  - 500 , 0.12f).SetEase(Ease.Linear);
        //var tweenerCore= rectTransform.DOMoveX(rectTransform.position.x - 500 , 0.2f).SetEase(Ease.InOutBack);
        tweenerCore.onComplete = CompleteMoving;
        _positionIndex--;
    }
    
    public void ReturnToTopFrame(int n)
    {
        if (_onMove)
        {
            return;
        }
        _onMove = true;
        
        var tweenerCore = rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x  + 500 * n  , 0.1f).SetEase(Ease.Linear);
        _positionIndex += n;
        tweenerCore.onComplete = CompleteMoving;
    }
    
    public void JumpFrame(int n)
    {
        if (_onMove)
        {
            return;
        }
        _onMove = true;
        
        var tweenerCore = rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x  - 500 * n  , 0.1f).SetEase(Ease.Linear);
        _positionIndex -= n;
        tweenerCore.onComplete = CompleteMoving;
    }
   
    public void ConvertTimeInitProduction(int multipliedTotalSeconds)
    {
        int hour = multipliedTotalSeconds / 3600;
        int minute = (multipliedTotalSeconds % 3600) / 60;
        int second = (multipliedTotalSeconds % 3600) % 60;
        timeProduction.text = $"{hour:D2}:{minute:D2}:{second:D2}";
    } 
    
    // public void UpdatePercentage(float elapsedTime, float maxTime)
    // {
    //     initialWidth = widthHolder;
    //     float percentage = 1f - (elapsedTime / maxTime);
        
    //     // float percentage = elapsedTime / seconds;
    //     float width = initialWidth * percentage;
    //     RectTransform rectTransform = progressBar.GetComponent<RectTransform>();
    //     rectTransform.sizeDelta = new Vector2(width, rectTransform.sizeDelta.y);
    // }
    
    // public IEnumerator CountdownForItem(RefinedWorkshopItem refinedWorkshopItem)
    // {
    //     this.totalSeconds = refinedWorkshopItem.buildingProductItem.productionTime;
    //     while (totalSeconds >= 0)
    //     {
    //         ConvertTimeInitProduction(totalSeconds);
    //         UpdatePercentage(totalSeconds,  refinedWorkshopItem.buildingProductItem.productionTime);
    //         yield return new WaitForSeconds(1f);
    //         totalSeconds--;
    //         if (totalSeconds == 0)
    //         {
    //             print("time up");
    //             setState(AssignStone.Complete);
    //         }
    //     }
    // }
    
    // public IEnumerator CountdownForItem(string startTimeStr, string endTimeStr)
    // {
    //     // Chuyển đổi chuỗi thời gian sang kiểu DateTime
    //     DateTime startTime = DateTime.Parse(startTimeStr);
    //     DateTime endTime = DateTime.Parse(endTimeStr);

    //     // Tính số giây còn lại
        
    //     this.totalSeconds = (int)(endTime - DateTime.Now).TotalSeconds;
        
    //     print($"total {this.totalSeconds} end time {endTime} now {DateTime.Now}");
        
    //     while (totalSeconds >= 0)
    //     {
    //         ConvertTimeInitProduction(totalSeconds);
    //         UpdatePercentage(totalSeconds, (int)(endTime - startTime).TotalSeconds);
    //         yield return new WaitForSeconds(1f);
    //         totalSeconds--;

    //         //print("HI " + totalSeconds);
    //         if (totalSeconds == 0)
    //         {
    //             print("time up");
    //             RectTransform rectTransform = progressBar.GetComponent<RectTransform>();
    //             rectTransform.sizeDelta = new Vector2(widthHolder, rectTransform.sizeDelta.y);
    //             setState(AssignStone.Complete);
    //             // StopCountdown();
    //         }
            
    //     }
    // }
    
    
    // public void StartCountdownForItem(RefinedWorkshopItem refinedWorkshopItem)
    // {
    //     // Kiểm tra nếu coroutine đang chạy, dừng nó trước khi bắt đầu coroutine mới
    //     if (countdownCoroutine != null)
    //     {
    //         StopCoroutine(countdownCoroutine);
    //     }
    //     // Bắt đầu coroutine mới
    //    //countdownCoroutine = StartCoroutine(CountdownForItem(refinedWorkshopItem));
    //    
    // }
    
    // public void StartCountdownForItem(string startTimeStr, string endTimeStr)
    // {
    //     // Kiểm tra nếu coroutine đang chạy, dừng nó trước khi bắt đầu coroutine mới
    //     if (countdownCoroutine != null)
    //     {
    //         StopCoroutine(countdownCoroutine);
    //     }
    //     // Bắt đầu coroutine mới
    //     countdownCoroutine = StartCoroutine(CountdownForItem(startTimeStr,endTimeStr));
       
    // }
    
    public void StopCountdown()
    {
        // Kiểm tra nếu coroutine đang chạy, dừng nó
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }
    }
    
    // public void ResetProgress()
    // {
    //     RectTransform rectTransform = progressBar.GetComponent<RectTransform>();
    //     rectTransform.sizeDelta = new Vector2(widthHolder, rectTransform.sizeDelta.y);
    // }


    public void HandleDoubleClick()
    {
        if (!_isClicking)
        {        
            _isClicking = true;
            _lastClickTime = Time.time;
        }
        else
        {
            float timeSinceLastClick = Time.time - _lastClickTime;
        
            if (timeSinceLastClick <= _clickTimeThreshold)
            {
                // Double click đã xảy ra
                if (IsState(AssignStone.Blank))
                    setState(AssignStone.Blank);
            }
            _isClicking = false;
        
        }
    }

    
    
}
