using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;
public class TalismanProduction : MonoBehaviour
{
    [Header("Button Group")]
    public TextMeshProUGUI numberText;
    public GameObject minusBtn;
    public GameObject plusBtn;
    public GameObject clearBtn;
    public GameObject maxBtn;
    public Sprite frameEnableBtn;
    public Sprite frameDisableBtn;
    private static int _minNumber = 1;
    private static int _maxNumber = 100;
    private int _estimateTime;
    private int _productionRate;
    private int _productionQuantity = _minNumber;
   
    public GameObject timeEstimate;
    public TextMeshProUGUI timer;
    public GameObject btnBegin;
    public GameObject btnCancel;
    public GameObject btnClaim;
    
    [Header("Resource")]
    public Transform materialListTrans;
    public GameObject materialBlockPrefab;
    private List<MaterialBlock> materialBlockList = new List<MaterialBlock>(){};

    [HideInInspector]
    public string BuildingInstanceId;
    private BuildingProperty _property;
    private  List<ProductRecipe> _productRecipeList;
    private ProductInput _productionMethod;
    private string _productKey;
    private List<MaterialBlock> requirementResourceList = new List<MaterialBlock>();

    void Start()
    {
       // SetQuantityButtonsEnable(true);
            
       RefreshUI();
       
    }

    // private RpcResource BuildingData =>
    //     Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;

    public RpcResource BuildingData;
    public int productionQuantity
    {
        get => _productionQuantity;
        set
        {
            _productionQuantity = value;
            if (Logger.EnableVerboseLogs) print("set producing quantity " + value);
            numberText.text = value.ToString();
        }
    }
    public int estimateTime
    {
        get { return _estimateTime; }
        set
        {
            _estimateTime = value;
            // timeEstimate.SetActive(value != 0);
            
            if (value > 0)
            {
                timer.text = BuildingController.Instance.GetTotalRemainingTime(value);
            }
            else
            {
                timer.text = "00:00:00";
            }
            
            btnBegin.GetComponent<Button>().interactable = (value != 0);
        }
    }
    
    public async void RefreshUI()
    {
        await SetBuildingProperty();
    }
    
    private async Task SetBuildingProperty()
    {
        if (Logger.EnableVerboseLogs) print("BuildingData " +  BuildingData);

        var raw = BuildingData?.Properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return;
        try
        {
            _property = JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"TalismanProduction: failed to parse BuildingProperty: {e.Message}");
            return;
        }
        if (Logger.EnableVerboseLogs) print("_property " + _property);
        if (_property?.productRecipe == null || _property.productRecipe.Count == 0) return;
        _productKey = _property.productRecipe.FirstOrDefault().Key ?? "";

        _productRecipeList = _property.ProductRecipeToList();
        _productionMethod = _productRecipeList.Count > 0 ? Common.GetValueOrDefault(_productRecipeList[0].input, "default") : null;

        var estimateTask = await GetProductEstimateStat(
            BuildingData.Id,
            _productKey,
            BuildingData.Units
        );

        if (estimateTask == null || !DateTime.TryParse(estimateTask.EndTime, out var endTime) || !DateTime.TryParse(estimateTask.StartTime, out var startTime))
        {
            return;
        }

        _productionRate = (int)endTime.Subtract(startTime).TotalSeconds;
      
    }
    public async Task<RpcResourceOnTask> GetProductEstimateStat(
        string userResourceId, 
        string property, 
        IEnumerable<string> units
    )
    {
        RpcResourceOnTask resourceStat = null;
        
        try
        {
            var rs = await ServerController.Instance.RpcClient.EstimateStat(
                Common.gameConfig.Session,
                userResourceId,
                property,
                units
            );

            if (rs != null)
            {
                resourceStat = rs;
            }
        }
        catch(Exception e)
        {
            Logger.Exception(e);
        }

        return resourceStat;
    }
    
    public int CalculateProductionQuantity(int currentQuantity , int requiredQuantity)
    {
        int roundedValue = Mathf.RoundToInt( currentQuantity / requiredQuantity);
        return roundedValue;
    }
       public async Task SetRequirementResources()
    {
        var resourceList =  Common.gameConfig.GameStorage.Resources;
        int minProductValue = int.MaxValue;
        
        if (!(requirementResourceList.Count > 0))
        {
            List<bool> isSufficient = new List<bool>();
            
            foreach (var resource in _productionMethod.resources)
            {
                var materialItem = Instantiate(materialBlockPrefab, materialListTrans);
                var controller = materialItem.GetComponent<MaterialBlock>();
                
                controller.materialData = resource;
                
                var currentResource = resourceList.Values.ToList().Find(product => product.ResourceId == resource.id);
                controller.currentResourceAmount = currentResource.Count;
                controller.materialQuantity = _productionQuantity;
       
                var calculatedValue = CalculateProductionQuantity(controller.currentResourceAmount, controller.materialData.quantity);
                if (calculatedValue < minProductValue)
                {
                    minProductValue = calculatedValue;
                    _maxNumber = minProductValue;
                    if (Logger.EnableVerboseLogs) print($"min value {minProductValue}");
                }

                int limitQuantityProduction = 99;
                if (_maxNumber > limitQuantityProduction)
                {
                    _maxNumber = _property.maxCapacity;
             
                }
                if (Logger.EnableVerboseLogs)
                {
                    print($"product: {CalculateProductionQuantity(controller.currentResourceAmount,controller.materialData.quantity )}");
                    print($"isSufficient {controller.isSufficient} {controller.currentResourceAmount} || {controller.materialQuantity} || {controller.materialData.quantity}");
                }
             
                
                isSufficient.Add(controller.isSufficient);
                
                if (isSufficient.Contains(false))
                {
                    btnBegin.GetComponent<Button>().interactable = false;
                    SetButtonState(false);
                }
                else
                {
                    btnBegin.GetComponent<Button>().interactable = true;
                    SetButtonState(true);

                }
                
                requirementResourceList.Add(controller);
            }  
        } else {
            List<bool> isSufficient = new List<bool>();
            
            foreach (var rResource in requirementResourceList)
            {
                var currentResource = resourceList.Values.ToList().Find(product => product.ResourceId == rResource.materialData.id);
                rResource.currentResourceAmount = currentResource.Count;
                
                rResource.materialQuantity = productionQuantity;
                
                isSufficient.Add(rResource.isSufficient);

                if (isSufficient.Contains(false))
                {
                   btnBegin.GetComponent<Button>().interactable = false;
                   SetButtonState(false);
                }
                else
                {
                    btnBegin.GetComponent<Button>().interactable = true;
                    SetButtonState(true);

                }
            }
        }
    }
    public int GetPendingProductQuantity()
    {
        var productId = _productRecipeList[0].output.Count == 1 ? _productRecipeList[0].output[0] : null;
        var quantity = BuildingData.PendingResources[productId];
        
        return quantity;
    }
    private void SetQuantityButtonsEnable(bool isEnable)
    {
        var buttons = new List<GameObject>() { minusBtn, plusBtn, clearBtn, maxBtn };
        if (isEnable)
        {
            foreach (var button in buttons)
            {
                SetButtonEnable(button, true);
                button.GetComponent<Button>().onClick.RemoveAllListeners();
            }
            
            minusBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                minusAction();
            });
            plusBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                plusAction();
            });
            clearBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                delAction();
            });
            maxBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                maxAction();
            });
        }
        else
        {
            foreach (var button in buttons)
            {
                button.GetComponent<Button>().onClick.RemoveAllListeners();
                SetButtonEnable(button, false);
            }
        }
    }
    public void SetButtonState(bool isEnable)
    {
        var buttons = new List<GameObject>() { minusBtn, plusBtn, clearBtn, maxBtn };
        foreach (var button in buttons)
        {
            button.GetComponent<Image>().sprite = isEnable ? frameEnableBtn : frameDisableBtn;
            button.GetComponent<Button>().interactable = isEnable ;
        }

    }
    private void SetButtonEnable(GameObject button, bool isEnable)
    {

        button.GetComponent<ButtonBehavior>().enabled = isEnable;
        var text = button.transform.GetChild(0).gameObject.GetComponent<TextMeshProUGUI>();
        text.color = isEnable ? Color.white : Color.gray;
    }
    // PRODUCT QUANTITY BUTTON GROUP METHOD
    public void plusAction()
    {
        if (Logger.EnableVerboseLogs) print("plusAction");
        minusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        minusBtn.GetComponent<Button>().interactable = true;
        productionQuantity++;
        CheckNum();
    }
    public void minusAction()
    {
        if (productionQuantity <= _minNumber) return;

        plusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        plusBtn.GetComponent<Button>().interactable = true;
        productionQuantity--;
        CheckNum();
    }
    public void delAction()
    {
        productionQuantity = _minNumber;
        CheckNum();
    }
    public void maxAction()
    {
        //productionQuantity = _maxProductQuantity;
        if (Logger.EnableVerboseLogs) print($"maxNumber: {_maxNumber}");
        productionQuantity = _maxNumber;
        CheckNum();
    }
    // End Button group method
    public void CheckNum()
    {
       
        estimateTime = _productionRate * _productionQuantity;
        if (Logger.EnableVerboseLogs) print("check num _productionQuantity " + _productionQuantity);
    
        minusBtn.GetComponent<Image>().sprite = _productionQuantity == _minNumber ? frameDisableBtn : frameEnableBtn;
        minusBtn.GetComponent<Button>().interactable = _productionQuantity != _minNumber;

        plusBtn.GetComponent<Image>().sprite = _productionQuantity == _maxNumber ? frameDisableBtn : frameEnableBtn;
        plusBtn.GetComponent<Button>().interactable = _productionQuantity == _maxNumber ? false : true;

        clearBtn.GetComponent<Image>().sprite = _productionQuantity > _minNumber ? frameEnableBtn : frameDisableBtn;
        clearBtn.GetComponent<Button>().interactable = _productionQuantity > _minNumber ? true : false;

        maxBtn.GetComponent<Image>().sprite = _productionQuantity < _maxNumber ? frameEnableBtn : frameDisableBtn;
        maxBtn.GetComponent<Button>().interactable = _productionQuantity < _maxNumber ? true : false;
    
    }
    // END PRODUCT QUANTITY GROUP METHOD
    
    
}
