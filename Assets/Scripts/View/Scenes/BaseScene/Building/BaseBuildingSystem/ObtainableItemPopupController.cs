using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;

public enum ObtainableItemType
{
    Rune,
    Resource
}
public class ObtainableItem
{
    public string id;
    public int quantity;
}
public class ObtainableItemPopupController : MonoBehaviour
{
    public TextMeshProUGUI title;
    public Button claimBtn1;
    public Button claimBtn2;
    [Header("Grid")]
    public RectTransform gridContainerRTF;
    public RectTransform gridRowTemplateRTF;
    public Action OnClaim1;
    public Action OnClaim2;
    public bool canClaim2
    {
        set
        {
            claimBtn2.gameObject.SetActive(value);
        }
    }
    [Header("Item prefab by types ")]
    public ResourceTile resourceTile;
    public ObtainableCard cardTile;
    // >>>>>
    private List<GameObject> itemGOs = new List<GameObject>();
    public ContentFitterRefresh fitterRefresher;
    
    public void RenderItems(
        ObtainableItemType type,
        List<ObtainableItem> items,
        int maxColumn = 3
    )
    {
        Logger.Info("Rendering items");
        StartCoroutine(IE_RenderItems(type, items, maxColumn));
    }

    private IEnumerator IE_RenderItems(
        ObtainableItemType type,
        List<ObtainableItem> items,
        int maxColumn = 3
    )
    {
        
        // HARD CODE
        /*var gridContainerLayout = gridContainerRTF.GetComponent<VerticalLayoutGroup>();
        var gridRowLayout = gridRowTemplateRTF.GetComponent<HorizontalLayoutGroup>();
        var itemScale = 1.0f;
        
        switch (type)
        {
            case ObtainableItemType.Resource:
                gridContainerLayout.spacing = 100;
                gridRowLayout.spacing = 100;
                maxColumn = 5;
                itemScale = 1f;
                break;
            case ObtainableItemType.Rune:
                gridContainerLayout.spacing = 10;
                gridRowLayout.spacing = 10;
                maxColumn = 3;
                itemScale = 1.0f;
                break;
        }*/
        // END HARD CODE

        // Change pivot to top/center position
        var MAX_ROWS = 2;
        if (items.Count > maxColumn * MAX_ROWS)
        {
            gridContainerRTF.pivot = new Vector2(0.5f, 1f);
        }

        var currentColumn = 0;
        RectTransform gridRowRTF = null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            Logger.Info("IE_RenderItems", JsonConvert.SerializeObject(item));
            
            // UI

            if (gridRowRTF == null)
            {
                gridRowRTF = Instantiate(gridRowTemplateRTF, gridContainerRTF);
                gridRowRTF.gameObject.SetActive(true);
            }
            // If grid row reached max column, create a new grid row
            // Otherwise, insert obj into that grid row
            if (currentColumn == maxColumn)
            {
                currentColumn = 0;
                gridRowRTF = Instantiate(gridRowTemplateRTF, gridContainerRTF);
                gridRowRTF.gameObject.SetActive(true);
            }
            GameObject go = Instantiate(GetInstantiatingObjectByType(type));
            itemGOs.Add(go);
            go.SetActive(true);
            RenderObjectByType(type, go, item);
            go.transform.SetParent((Transform)gridRowRTF);
            go.transform.localPosition = new Vector3(
                go.transform.localPosition.x,
                go.transform.localPosition.y, 0);
            go.transform.localScale = new Vector3(1, 1, 1);
            currentColumn++;
        }
        yield return new WaitForEndOfFrame();
        fitterRefresher.RefreshContentFitters();
    }

    private GameObject GetInstantiatingObjectByType(ObtainableItemType type)
    {
        switch (type)
        {
            case ObtainableItemType.Rune:
                return cardTile.gameObject;
            case ObtainableItemType.Resource:
                return resourceTile.gameObject;
        }
        return null;
    }

    private void RenderObjectByType(ObtainableItemType type, GameObject obj, ObtainableItem item)
    {
        switch (type)
        {
            case ObtainableItemType.Rune:
                {
                    var controller = obj.GetComponent<ObtainableCard>();
                    var info = CardInfo.init("|" + item.id);
                    var config = new CardConfig(info);
                    controller.cardConfig = config;
                    break;
                }
            case ObtainableItemType.Resource:
                {
                    var controller = obj.GetComponent<ResourceTile>();
                    print("resource tile " + JsonConvert.SerializeObject(item));
                    controller.Render(item.id, item.quantity);
                    break;
                }
        }
    }

    public void AnimateItems()
    {
        StartCoroutine(IE_AnimateItems());
    }

    private IEnumerator IE_AnimateItems()
    {
        // TODO: scale up animation for items
        yield break;
    }
    public void Claim1()
    {
        OnClaim1?.Invoke();
        ModalController.Instance.CloseModal();
    }
    public void Claim2()
    {
        OnClaim2?.Invoke();
        ModalController.Instance.CloseModal();
    }
}
