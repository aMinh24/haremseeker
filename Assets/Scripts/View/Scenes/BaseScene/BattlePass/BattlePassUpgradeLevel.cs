using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
using HaremSeeker.Contracts;
public class BattlePassUpgradeLevel : MonoBehaviour
{
    public Button CloseBtn;

    [Header("Resource")] 
    public Image ResourceImage;
    
    [Header("Button Group")]
    public TextMeshProUGUI numberText;
    public GameObject minusBtn;
    public GameObject plusBtn;
    public GameObject clearBtn;
    public GameObject maxBtn;
    public Sprite frameEnableBtn;
    public Sprite frameDisableBtn;

    private static int _minNumber ;
    private int _currentValue ;
    
    [Header("UI")]
    public TextMeshProUGUI newValueText;
    public TextMeshProUGUI currentValueText;
    public Button BuyLevelBtn;
    
    private BattlePassProperties _BattlePassProperties;
    public BattlePass BattlePass;
    
    public BattlePassController BattlePassController;
    
    private int _productionQuantity;
    public int productionQuantity
    {
        get { return _productionQuantity; }
        set
        {
            _productionQuantity = value;
            print("set producing quantity " + value);
            numberText.text = value.ToString();
        }
    }
    
    private int _newValue ;
    public int newValue
    {
        get { return _newValue; }
        set
        {
            _newValue = value;
            print("newValue quantity " + value + " oldValue quantity " + BattlePass.Level );
            newValueText.text = value.ToString();
        }
    }

    private  void Start()
    {
        minusBtn.GetComponent<Image>().sprite = frameDisableBtn;
        minusBtn.GetComponent<Button>().interactable = false;
        numberText.text = _minNumber.ToString();
        SetQuantityButtonsEnable(true);
        // print("RS 02:  " +GameStorage.GetResourceQuantity("R-02"));
    }

    public async void Awake()
    {
        await GetBattlePass();
        
        currentValueText.text = BattlePass.Level.ToString();
        newValue = BattlePass.Level + 1;
        BuyLevelBtn.onClick.AddListener(async () =>
        {
            await BuyLevelHandle(
                LanguageKeys.BuyLevelSuccessBatlePass.Text()
            );
        });
        CloseBtn.onClick.AddListener(() =>
        {
            ModalController.Instance.CloseModal();
        });
        CheckNum();
    }
    
    public async Task GetBattlePass()
    {
        await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
        {
            ResourceCategories.BattlePassInfo
        });

        var battlePassList = Common.gameConfig.GameStorage.BattlePassInfo;
        
        if (battlePassList == null || battlePassList.Count < 0) return;

        BattlePass = battlePassList.Last();
        _BattlePassProperties =  JsonConvert.DeserializeObject<BattlePassProperties>(BattlePass.Properties);
        
        OnBattlePassDataFetched();
        Logger.Info("BattlePass", JsonConvert.SerializeObject(BattlePass));
        CheckNum();
    }

    private void OnBattlePassDataFetched()
    {
        var purchaseLevelOption = _BattlePassProperties.BuyLevel.First();

        _minNumber = purchaseLevelOption.Quantity;
        productionQuantity =  purchaseLevelOption.Quantity;
        
        StartCoroutine(IE_RenderResourceIcon(purchaseLevelOption.Id, ResourceImage));
    }
    
    private IEnumerator IE_RenderResourceIcon(string rewardId, Image image)
    {
        image.color = new Color(image.color.r,image.color.g,image.color.b,0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, image));
         
        image.color = new Color(image.color.r,image.color.g,image.color.b,1f);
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
    private void SetButtonEnable(GameObject button, bool isEnable)
    {
        button.GetComponent<ButtonBehavior>().enabled = isEnable;
        var text = button.transform.GetChild(0).gameObject.GetComponent<TextMeshProUGUI>();
        text.color = isEnable ? Color.white : Color.gray;
    }

    public void plusAction()
    {
        minusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        minusBtn.GetComponent<Button>().interactable = true;
        productionQuantity += _minNumber ;
        newValue++;
        CheckNum();
    }
    
    public void minusAction()
    {
        if (productionQuantity <= _minNumber) return;

        plusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        plusBtn.GetComponent<Button>().interactable = true;
        productionQuantity -= _minNumber;
        newValue --;

        CheckNum();
    }
    
    public void delAction()
    {
        productionQuantity = _minNumber;
        currentValueText.text = BattlePass.Level.ToString();
        newValue = BattlePass.Level + 1 ;
        CheckNum();
    }
    
    public void maxAction()
    {
        var purchaseLevelOption = _BattlePassProperties.BuyLevel.First();
    
        var availableResource = GameStorage.GetResourceQuantity(purchaseLevelOption.Id);
        
        var canBuyLevel = availableResource / purchaseLevelOption.Quantity;

        if (canBuyLevel == 0)
        {
            return;
        }
        
        newValue = Math.Min(canBuyLevel + BattlePass.Level,_BattlePassProperties.MaxLevel);
        productionQuantity = purchaseLevelOption.Quantity * (newValue - BattlePass.Level); 
        
        // if (canBuyLevel > _BattlePassProperties.MaxLevel || canBuyLevel == _BattlePassProperties.MaxLevel)
        // {
        //     newValue = Math.Min(canBuyLevel + BattlePass.Level,_BattlePassProperties.MaxLevel);
        //     productionQuantity = purchaseLevelOption.Quantity * newValue;
        // }
        // else if (canBuyLevel == 0 )
        // {
        //     return;
        // }
        // else
        // {
        //     newValue = canBuyLevel + BattlePass.Level;
        //     productionQuantity = purchaseLevelOption.Quantity * newValue ;
        // }
        
        print($"Can Buy Level : { purchaseLevelOption.Quantity} | {canBuyLevel} Current Level : { BattlePass.Level} quantity : {productionQuantity}");
        print($"new value {newValue}");
        
        CheckNum();
    }
    
    public void CheckNum()
    {
        var purchaseLevelOption = _BattlePassProperties.BuyLevel.First();
        var myResoucesQuantity = GameStorage.GetResourceQuantity(purchaseLevelOption.Id);


        if (productionQuantity > myResoucesQuantity)
        {
            plusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            plusBtn.GetComponent<Button>().interactable = false;
        }
        
        //  myResoucesQuantity < productionQuantity + purchaseLevelOption.Quantity : 1333 < 1200 + 300 
        if (myResoucesQuantity <  purchaseLevelOption.Quantity || myResoucesQuantity < productionQuantity + purchaseLevelOption.Quantity)
        {
            minusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            minusBtn.GetComponent<Button>().interactable = false;
            plusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            plusBtn.GetComponent<Button>().interactable = false;
            clearBtn.GetComponent<Image>().sprite = frameDisableBtn;
            clearBtn.GetComponent<Button>().interactable = false;
            maxBtn.GetComponent<Image>().sprite = frameDisableBtn;
            maxBtn.GetComponent<Button>().interactable = false;
         
        }
        else
        {
            plusBtn.GetComponent<Image>().sprite = frameEnableBtn;
            plusBtn.GetComponent<Button>().interactable = true;
            maxBtn.GetComponent<Image>().sprite = frameEnableBtn;
            maxBtn.GetComponent<Button>().interactable = true;
            clearBtn.GetComponent<Image>().sprite = frameEnableBtn;
            clearBtn.GetComponent<Button>().interactable = true;
        }
        
        if (GameStorage.GetResourceQuantity(purchaseLevelOption.Id) < purchaseLevelOption.Quantity)
        {
            BuyLevelBtn.interactable = false;
        }
        
        if (productionQuantity == _minNumber)
        {
            minusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            minusBtn.GetComponent<Button>().interactable = false;
            clearBtn.GetComponent<Image>().sprite = frameDisableBtn;
            clearBtn.GetComponent<Button>().interactable = false;
        }
        
        if( productionQuantity > purchaseLevelOption.Quantity ||  newValue ==  _BattlePassProperties.MaxLevel)
        {
            print(" productionQuantity > purchaseLevelOption.Quantity ");
            minusBtn.GetComponent<Image>().sprite = frameEnableBtn;
            minusBtn.GetComponent<Button>().interactable = true;
         
            clearBtn.GetComponent<Image>().sprite = frameEnableBtn;
            clearBtn.GetComponent<Button>().interactable = true;
        }
        
        if (BattlePass.Level == _BattlePassProperties.MaxLevel || newValue ==  _BattlePassProperties.MaxLevel )
        {
            maxBtn.GetComponent<Image>().sprite = frameDisableBtn;
            maxBtn.GetComponent<Button>().interactable = false;
            plusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            plusBtn.GetComponent<Button>().interactable = false;
            minusBtn.GetComponent<Image>().sprite = frameEnableBtn;
            minusBtn.GetComponent<Button>().interactable = true;

        }
    
    }
    
    private async Task<bool> BuyBattlePassLevel()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.BuyBattlePassLevel(
                Common.gameConfig.Session, 
                BattlePass.Id, 
                newValue - BattlePass.Level
            );
            
            return true;
            
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        return false;
    }

    [Button]
    public void ShowAlert()
    {
        
        ModalController.Instance.ShowAlert(
            LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(),
            LanguageKeys.BattlepassBuyLevelBtn.Text()+" "+LanguageKeys.BattlepassDialogPremiumPassSuccessTitle.Text(),
            onOk: Close
            
        );

    }
    
    private async Task BuyLevelHandle( string successMessage)
    {
        var rs =  await BuyBattlePassLevel();
        
        if (rs)
        {
            ModalController.Instance.ShowAlert(
                LanguageKeys.BattlepassDialogPremiumPassPlusSuccessTitle.Text(),
                successMessage,
                onOk: Close
            );
            
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);

            await BattlePassController.Reload();
            
            numberText.text = _minNumber.ToString();
            currentValueText.text = BattlePass.Level.ToString();
            newValue = BattlePass.Level + 1;
        }
        else
        {
            ModalController.Instance.ShowAlert(
                LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(),
                LanguageKeys.BattlePassPurchaseFail.Text()
            );
        }
    }
    public void Close()
    {
        ModalController.Instance.CloseModal();
    }
}
