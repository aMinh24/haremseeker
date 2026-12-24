using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlueprintProduction : MonoBehaviour
{
    private const string HammerResourceID = "R-30";

    [Header("UI")]
    public TextMeshProUGUI quantity;
    public Button openBtn;
    public Button openMultipleBtn;
    
    [Header("Resource")]
    public Transform materialListTrans;
    public GameObject materialBlockPrefab;
    private List<MaterialBlock> materialBlockList = new List<MaterialBlock>(){};
    public GameObject ObtainModal;

    public GameObject Loader;
    
    private readonly List<ProductInputResource> ProductRecipeList = new List<ProductInputResource>()
    {
        new ProductInputResource("R-30", 1),
    };

    private void OnEnable()
    {
        RefreshUI();
    }

    private void Start()
    {
        // quantity.autoSizeTextContainer = true;
    }

    public async Task<List<string>> OpenGacha(int quantity = 1)
    {
        Logger.Info("Open gacha " + $"quantity {quantity}");

        List<string> result = null;

        try
        {
            Loader.SetActive(true);
            var rs = await ServerController.Instance.RpcClient.BlueprintGacha(
                Common.gameConfig.Session,
                quantity
            );
            if (rs != null)
            {
                result = rs.ToList();
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        finally
        {
            Loader.SetActive(false);
        }

        return result;
    }

    public async Task OnOpenGachaSuccess(List<string> gachaList)
    {

        List<string> gachaListByGearType = new List<string>();

        var gearList = Common.gameConfig.GameStorage.Gears;
        

        // Optimizable
        foreach (var item in gachaList)
        {
            foreach (var gearVal in gearList)
            {
                if (item.IndexOf(gearVal.Id) != -1)
                {
                    // var gearType = property?.slot?.ToLower();
                    var rawProp = gearVal.Properties?.Trim();
                    if (!string.IsNullOrEmpty(rawProp) && rawProp.StartsWith("{"))
                    {
                        try
                        {
                            JsonConvert.DeserializeObject<GearProperty>(rawProp);
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"BlueprintProduction: failed to parse GearProperty: {e.Message}");
                        }
                    }
                    print("gearVal.Id " + JsonConvert.SerializeObject(gearVal.Id));
                    // print("BlueprintConfig.ResourceId " + JsonConvert.SerializeObject(BlueprintConfig.ResourceId));
                    // var gearRId = Common.GetValueOrDefault(BlueprintConfig.ResourceId, gearType);
                    var gearBluePrintId = "BP" + gearVal.Id;

                    gachaListByGearType.Add(gearBluePrintId);
                }
            }
        }

        Logger.Info("gachaListByGearType " + JsonConvert.SerializeObject(gachaListByGearType));

        var claimnableList = new List<ObtainableItem>();

        var itemGroups = gachaListByGearType.GroupBy(item => item);
        // print("itemGroups " + JsonConvert.SerializeObject(itemGroups));

        foreach (var group in itemGroups)
        {
            claimnableList.Add(
                new ObtainableItem
                {
                    id = group.Key,
                    quantity = group.Count()
                }
            );
        }

        ModalController.Instance.ShowObtainableItems(
            claimnableList,
            ObtainableItemType.Resource,
            popupTitle: $"{LanguageKeys.CommonObtain.Text()} {LanguageKeys.BlueprintTitle.Text()}"
        );

        await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
            { ResourceCategories.Resource, ResourceCategories.Blueprint });
    }
    
    #region init reload resource events
    
    public void RefreshUI()
    {
        var resourceQuantity = GameStorage.GetResourceQuantity(HammerResourceID);
        
        openBtn.interactable = openMultipleBtn.interactable = (resourceQuantity != 0);

        openMultipleBtn.interactable = !(resourceQuantity < 5);

        // quantity.text = Common.RenderQuantityWithBoundary(resourceQuantity);

        RenderResourceList();
    }
    
    private void RenderResourceList()
    {
        ProductRecipeList.ForEach((resourceQuantity) =>
        {
            var existedMaterialBlock =
                materialBlockList.Find((materialBlock) => materialBlock.materialData.id == resourceQuantity.id);
            
            if (existedMaterialBlock)
            {
                existedMaterialBlock.RevalidateImage();
                SetCurrentResourceAmount(existedMaterialBlock);
            }
            else
            {
                var materialBlock = Instantiate(materialBlockPrefab, materialListTrans);
                materialBlock.SetActive(true);
                var controller = materialBlock.GetComponent<MaterialBlock>();
            
                controller.materialData = resourceQuantity;
                SetCurrentResourceAmount(controller);

                materialBlockList.Add(controller);  
            }
        });
    }
    
    private void SetCurrentResourceAmount(MaterialBlock materialBlock)
    {
        var currentResource = Common.gameConfig.GameStorage.Resources.Values.ToList().Find(product => product.ResourceId == materialBlock.materialData.id);
        
        materialBlock.currentResourceAmount = currentResource?.Count ?? 0;
        materialBlock.materialQuantity = 1;
    }
    
    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {
        if (
            categories == null || !categories.Contains(ResourceCategories.Resource)
        ) return;

        if (!gameObject.activeInHierarchy) return;
        
        print("RefreshDataEvent >>>");
        RefreshUI();
    }

    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, BlueprintProduction>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
        
        openBtn.onClick.AddListener(async () =>
        {
           
            var rs = await OpenGacha();
            if (rs != null)
            {
                await OnOpenGachaSuccess(rs);
            }
            else
            {
                ModalController.Instance?.ShowAlert("Error", "Something went wrong!", 
                    onOk: () =>
                    {
                        ModalController.Instance?.CloseModal();
                    });
            }
         
        });

        openMultipleBtn.onClick.AddListener(async () =>
        {
            var rs = await OpenGacha(5);
            if (rs != null)
            {
                await OnOpenGachaSuccess(rs);
            }
            else
            {
                ModalController.Instance?.ShowAlert("Error", "Something went wrong!", 
                    onOk: () =>
                    {
                        ModalController.Instance?.CloseModal();
                    });
            }
           
        });
    }

    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
    }
    

    #endregion

}
