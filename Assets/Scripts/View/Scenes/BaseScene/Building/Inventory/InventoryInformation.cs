using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nakama;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine.Serialization;
using EditorCools;
using UnityEngine.EventSystems;
using UnityEngine.ProBuilder;

public class InventoryInformation : 
    MonoBehaviour
{
    private Vector3 initialLocalPosition;
    
    private int maxCharacters = 120;

    public GameObject tooltip;
    public GameObject parentTransformTooltip;
    public TextMeshProUGUI nameRsTooltip;
    public Image backgroundPopup;
  
    public TextMeshProUGUI descriptionRsTooltip;
    public GameObject arrowPopup;
    
    public Transform LeftPanel;
    [Header("Prefabs")] 
    public GameObject ColumnTable;
    public GameObject resourcePrefabs;
    
    private List<GameObject> displayedResources = new List<GameObject>();
    public InputField searchInputField;

    private bool isTableCreated = false;
   
    private Transform tableBodyTrans;
    private Transform tableBlueprintBodyTrans;
    private Transform tableResourceBodyTrans;

    private List<RpcResource> displayedAvailableItems = new List<RpcResource>();
    private List<RpcResource> displayedAvailableResources = new List<RpcResource>();
    public GameObject nothingShow;
    private readonly Debounce _debounce = new Debounce();

    public ScrollRect scrollRect;

    public GameObject panelDetail;
    private void Start()
    {
         
         tableResourceBodyTrans = RenderTable(ColumnTable, LanguageKeys.InventoryResourcesCategory.Text(), LeftPanel);
         GetStorageInfo();
         
         tableBodyTrans = RenderTable(ColumnTable, LanguageKeys.InventoryItemsCategory.Text(), LeftPanel);
         GenResourceInfo( Common.gameConfig.GameStorage.Resources.Values.ToList());
         
         tableBlueprintBodyTrans = RenderTable(ColumnTable, LanguageKeys.BlueprintTitle.Text() , LeftPanel);
         GenBlueprint( Common.gameConfig.GameStorage.Blueprints.Values.ToList());

        //reset value of panel detail item
        panelDetail.GetComponent<InforPanelDetail>().ResetPanel();

        #region init select default item
        try
        {
            RpcResource rscFirst = displayedAvailableResources.FirstOrDefault();
            var rowValue = $"{Common.FormatMoney(rscFirst.Count)}";
            var resourceId = rscFirst.ResourceId;
            
            // if (resourceId.StartsWith("BP|E"))
            // {
            //     var properties = Common.jsonToDictionary(rscFirst.Properties);
            //     var slot = properties["slot"].ToString();
            //     var slotResources =
            //         Common.jsonToDictionary(
            //             "{\"armor\":\"R-21\",\"ring\":\"R-22\",\"talisman\":\"R-23\",\"weapon\":\"R-20\"}");
            //     resourceId = slotResources[slot].ToString();
            // }
            
            if (resourceId.StartsWith("BP|E"))
            {
                resourceId = resourceId.Replace("|","");
            }
            
            string Fieldname = Common.GetResourceName(resourceId) != null
                ? Common.GetResourceName(resourceId)
                : rscFirst.Name;
            renderInit(Fieldname, rowValue, resourceId);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
        

        #endregion
       

    }
    private void GenResourceInfo( List<RpcResource> resources)
    {
    
      
        foreach (var resource in resources)
        {
           
            // var resourceCategories = Common.gameConfig.GameStorage.getResourceByCategory(ResourceCategories.Resource);
            // var rs=  JsonConvert.SerializeObject(resourceCategories);
            
            if(DisplayResourceMgr.DisplayResourceList.Contains(resource.ResourceId)) continue;
            
            if(resource.Count == 0) continue;
            
            var rowValue = $"{Common.FormatMoney(resource.Count)}";
    
            var resourceId = resource.ResourceId;
            
            //  print($"ResouceID: {resourceId} Value: {rowValue}");

            if (resourceId.StartsWith("BP|E"))
            {
                resourceId = resourceId.Replace("|","");
            }
            
            // if (resourceId.StartsWith("BP|E"))
            // {
            //     var properties = Common.jsonToDictionary(resource.Properties);
            //     var slot = properties["slot"].ToString();
            //     var slotResources =
            //         Common.jsonToDictionary(
            //             "{\"armor\":\"R-21\",\"ring\":\"R-22\",\"talisman\":\"R-23\",\"weapon\":\"R-20\"}");
            //     resourceId = slotResources[slot].ToString();
            // }

            string Fieldname = Common.GetResourceName(resourceId) != null
                ? Common.GetResourceName(resourceId)
                : resource.Name;
            RenderTableRow(Fieldname, tableBodyTrans, resourceId: resourceId, value: rowValue, description: resource.Description);
            displayedAvailableItems.Add(resource);
          
        }
    }

    private void renderInit(string name, string quality, string resourceId)
    {
        panelDetail.SetActive(true);
        InforPanelDetail P_detail = panelDetail.GetComponent<InforPanelDetail>();
        if (resourceId != null)
        {
            StartCoroutine(Common.RenderResourceIcon(resourceId, P_detail.imgRS));
        }
        P_detail.setName(name.ToString());
        P_detail.setQuantity(quality);
    }
 
   
    private void GenBlueprint( List<RpcResource> resources)
    {
    
     //   var tableBlueprintBodyTrans = RenderTable(ColumnTable, "Blueprint" , LeftPanel);
      
        foreach (var resource in resources)
        {
            
            print("Description: "+ resource.Description);
            // var resourceCategories = Common.gameConfig.GameStorage.getResourceByCategory(ResourceCategories.Resource);
            // var rs=  JsonConvert.SerializeObject(resourceCategories);
            
            if(DisplayResourceMgr.DisplayResourceList.Contains(resource.ResourceId)) continue;
            
            if(resource.Count == 0) continue;
            
            var rowValue = $"{Common.FormatMoney(resource.Count)}";
    
            var resourceId = resource.ResourceId;

            if (resourceId.StartsWith("BP|E"))
            {
                resourceId = resource.ResourceId.Replace("|","");
            }

            // if (resourceId.StartsWith("BP|E"))
            // {
            //     var properties = Common.jsonToDictionary(resource.Properties);
            //     var slot = properties["slot"].ToString();
            //     var slotResources =
            //         Common.jsonToDictionary(
            //             "{\"armor\":\"R-21\",\"ring\":\"R-22\",\"talisman\":\"R-23\",\"weapon\":\"R-20\"}");
            //     resourceId = slotResources[slot].ToString();
            // }
            
            string Fieldname = 
                Common.GetResourceBlueprintName(resourceId) != null
                ? Common.GetResourceBlueprintName(resourceId)
                : resource.Name;
            
            RenderTableRow(
                Fieldname,
                tableBlueprintBodyTrans,
                resourceId: resourceId,
                value: rowValue,
                description: resource.Description

            );
   
        }
    }
    
    private void GetStorageInfo()
    {
        
        var resources = Common.gameConfig.GameStorage.Resources;

        foreach (var resourceId in DisplayResourceMgr.DisplayResourceList)
        {
            
            var resource = resources.Values.FirstOrDefault(x => x.ResourceId == resourceId);
            if(resource is null) continue;
            var resourceProductivity = Common.GetTotalResourceProductivity(resourceId).ToString();
            var rowValue = Common.FormatMoney(resource.Count);
            
            string Fieldname = Common.GetResourceName(resourceId) != null
                ? Common.GetResourceName(resourceId)
                : resource.Name;
            RenderTableRow(
                Fieldname,
                tableResourceBodyTrans,
                resourceId: resourceId,
                value: rowValue,
                description: resource.Description
            );
            displayedAvailableResources.Add(resource);

        }
    }
    
    public void RenderTableRow(
        string fieldName,
        Transform parentTrans,
        string resourceId = null,
        string value = null,
        Sprite iconSprite = null,
        string description =  null
      
    )
    {
       // print("Name Resource " + fieldName );
        var row = Instantiate(resourcePrefabs, parentTrans).GetComponent<InfoResource>();
     
        displayedResources.Add(row.gameObject);
        
        if (iconSprite != null)
        {
            row.icon.sprite = iconSprite;
        }
        else if (resourceId != null)
        {
            StartCoroutine(Common.RenderResourceIcon(resourceId, row.icon));
        }
      
        row.scrollRect = scrollRect;
        
        row.nameResource = fieldName;
        row.descResource = description;
        row.SetValue(value);

        //onPointEnter(row); //WHEN HOWER IN PC
        onPoinClick(row);//WHEN CLICK IN PC

    }
    //function for when Click in Resource UI mobile
    protected void onPoinClick(InfoResource row)
    {
       
       
        var eventTrigger = row.gameObject.AddComponent<EventTrigger>();
        // Tạo một entry mới cho sự kiện OnPointerEnter
        var entry = new EventTrigger.Entry();

        entry.eventID = EventTriggerType.PointerClick;
        entry.callback.AddListener((data) =>
        {
            Debug.Log(row.nameResource+"/"+row.number.text+"/"+row.descResource);
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            panelDetail.SetActive(true);
            InforPanelDetail P_detail = panelDetail.GetComponent<InforPanelDetail>();
            P_detail.setImg(row.icon.sprite);
            P_detail.setName(row.nameResource);
            P_detail.setQuantity(row.number.text);
        });
        MouseMgr.SetCursor(1);
        // Thêm entry vào EventTrigger
        eventTrigger.triggers.Add(entry);
    }

    //function for when Hover in Resource UI PC
    protected void onPointEnter(InfoResource row)
    {
        var eventTrigger = row.gameObject.AddComponent<EventTrigger>();
        // Tạo một entry mới cho sự kiện OnPointerEnter
        var entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerEnter;
        entry.callback.AddListener((data) =>
        {
            SetTransform(row.gameObject, row.nameResource, row.descResource);
            Debug.Log(row + "/" + row.nameResource + row.descResource);
        });
        MouseMgr.SetCursor(1);
        // Thêm entry vào EventTrigger
        eventTrigger.triggers.Add(entry);
        // Tạo một entry mới cho sự kiện OnPointerExit
        var entryExit = new EventTrigger.Entry();
        entryExit.eventID = EventTriggerType.PointerExit;
        entryExit.callback.AddListener((data) =>
        {
            InActivePopUp();
        });
        eventTrigger.triggers.Add(entryExit);
    }

    public void SetTransform(GameObject parentTooltip , string text , string description)
    {
        // var xItemGear = parentTooltip.transform.position.x;
        // var yItemGear = parentTooltip.transform.position.y + 0.3f;
        // var zItemGear = parentTooltip.transform.position.z;
        // Vector3 popUpPosition = new Vector3(xItemGear + 0, yItemGear + 270, 0);
        
        var xItemGear = parentTooltip.transform.position.x ;
        var yItemGear = parentTooltip.transform.position.y + 1.3f ;
        var zItemGear = parentTooltip.transform.position.z;

        Vector3 popUpPosition = new Vector3(xItemGear, yItemGear , zItemGear);
        // tooltip.transform.position = popUpPosition;

        if (parentTooltip.transform.localPosition.x == 63.5 )
        {
            Vector3 popUpPosition625  = new Vector3(xItemGear + 1f   , yItemGear, zItemGear );
            parentTransformTooltip.transform.position = popUpPosition625;
            arrowPopup.transform.localPosition = new Vector3(parentTransformTooltip.transform.position.x - 150, parentTransformTooltip.transform.localPosition.y - 46 , 0);
        }
        else if (parentTooltip.transform.localPosition.x == 1768.5 )
        {
            Vector3 popUpPosition1768  = new Vector3(xItemGear - 1 , yItemGear , zItemGear);
            parentTransformTooltip.transform.position = popUpPosition1768;
            arrowPopup.transform.localPosition = new Vector3(parentTransformTooltip.transform.localPosition.x + 100, parentTransformTooltip.transform.localPosition.y - 46 , 0);

        }
            
        else
        {
            parentTransformTooltip.transform.position = popUpPosition;
            arrowPopup.transform.localPosition = new Vector3(parentTransformTooltip.transform.localPosition.x, parentTransformTooltip.transform.localPosition.y - 46 ,0);

        }
//        arrowPopup.transform.localPosition = new Vector3(0, arrowPopup.transform.localPosition.y  ,tooltip.transform.position.z);
        // if (parentTooltip.transform.localPosition.x == 62.5 )
        // {
        //     Vector3 popUpPosition625  = new Vector3(xItemGear + 1f   , yItemGear, zItemGear );
        //
        //     tooltip.transform.position = popUpPosition625;
        //   
        //     arrowPopup.transform.localPosition = new Vector3(-105, arrowPopup.transform.localPosition.y , 0);
        // }
        // else if (parentTooltip.transform.localPosition.x == 1767.5 )
        // {
        //     Vector3 popUpPosition17675  = new Vector3(xItemGear - 1 , yItemGear , zItemGear);
        //     tooltip.transform.position = popUpPosition17675;
        //     arrowPopup.transform.localPosition = new Vector3(96, arrowPopup.transform.localPosition.y , 0);
        // }
        //
        nameRsTooltip.text = text;
        string originalText = description;

        if (originalText.Length > maxCharacters)
        {
            string clippedText = originalText.Substring(0, maxCharacters - 3) + "...";
            descriptionRsTooltip.text = clippedText;
        }
        // descriptionRsTooltip.text = "clippedText clippedTextcl ippedText clippedText clipped Text vclippedText clipp edText clippedText clipp edTex tcli ppedT extcli ppedText clippedText clippedText";
 
        tooltip.SetActive(true);
    }

    public void InActivePopUp()
    {
        tooltip.SetActive(false);

    }

    public List<GameObject> listGO = new List<GameObject>();
    public Transform RenderTable(
        GameObject TableGO, 
        string header,  
        Transform parentTrans,
        int siblingIndex = -1
    )
    {
        var gb = Instantiate(TableGO, parentTrans);
        listGO.Add(gb);
        var table = gb.GetComponent<ResourceItem>();

        if (siblingIndex == 1)
        {
            table.transform.SetAsFirstSibling();
        }
        
        table.tableHeader.text = header;

        return table.tableBodyTrans;
    }
    
    public void OnSearchButtonClicked()
    {
        _debounce.Run((() =>
        {
            string searchKeyword = searchInputField.text;
            searchKeyword = searchKeyword.Trim();
            PerformSearch(searchKeyword);
            
        }), 0.5f , this);
    }
    
    // private void PerformSearch(string searchKeyword)
    // {
    //     FilterAndShowResources(tableBodyTrans , displayedAvailableItems  ,searchKeyword);
    //     FilterAndShowResources(tableBlueprintBodyTrans, Common.gameConfig.GameStorage.Blueprints.Values.ToList(), searchKeyword);
    //     FilterAndShowResources(tableResourceBodyTrans, displayedAvailableResources, searchKeyword);
    // }
    //
    // private void FilterAndShowResources( Transform  table ,List<RpcResource> resources, string searchKeyword)
    // {
    //     foreach (Transform child in table)
    //     {
    //         var resourceObject = child.gameObject;
    //         var resource = resources[child.GetSiblingIndex()]; // Lấy đối tượng tài nguyên tương ứng
    //
    //         //  bool shouldShow = resource.Name.Contains(searchKeyword, StringComparison.OrdinalIgnoreCase);
    //         bool shouldShow = resource.Name.IndexOf(searchKeyword, StringComparison.OrdinalIgnoreCase) >= 0;
    //         resourceObject.SetActive(shouldShow);
    //     }
    //   
    // }
    public void PerformSearch(string searchKeyword)
    {
        bool hasMatchingItem0 = FilterAndShowResources(tableResourceBodyTrans, displayedAvailableResources, searchKeyword);
        bool hasMatchingItem1 = FilterAndShowResources(tableBodyTrans, displayedAvailableItems, searchKeyword);
        bool hasMatchingItem2 = FilterAndShowResources(tableBlueprintBodyTrans, Common.gameConfig.GameStorage.Blueprints.Values.ToList(), searchKeyword );
    
        //Kiểm tra xem có bất kỳ mục nào phù hợp trong tableBodyTrans không
        if (!hasMatchingItem0)
        {
            print("không tìm thấy");
            listGO[0].SetActive(false);
        
        }
        else
        {
            print("tìm thấy");
            listGO[0].SetActive(true);

        }
        if (!hasMatchingItem1)
        {
            listGO[1].SetActive(false);

        }
        else
        {
            listGO[1].SetActive(true);

        } if (!hasMatchingItem2)
        {
            listGO[2].SetActive(false);
        }
        else
        {
            listGO[2].SetActive(true);
        }

        if (!hasMatchingItem0 && !hasMatchingItem1 && !hasMatchingItem2)
        {
            nothingShow.SetActive(true);
        }
        else
        {
            nothingShow.SetActive(false);
        }
        
    }
    
    private bool FilterAndShowResources(Transform table, List<RpcResource> resources, string searchKeyword)
    {
        bool hasMatchingItems = false;
    
        foreach (Transform child in table)
        {
            var resourceObject = child.gameObject;
            var resource = resources[child.GetSiblingIndex()]; // Lấy đối tượng tài nguyên tương ứng
    
            bool shouldShow = resource.Name.IndexOf(searchKeyword, StringComparison.OrdinalIgnoreCase) >= 0;
            resourceObject.SetActive(shouldShow);
    
            if (shouldShow)
            {
                print($"should Show {shouldShow}");
                hasMatchingItems = true; // Đánh dấu rằng có ít nhất một phần tử phù hợp
            }
        }
       
        return hasMatchingItems;
    }

    public void CloseModal()
    {
        ModalController.Instance.CloseModal();
       // Common.LoadScene(GameScenes.BaseScene);
    }
}
