using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class UnitOnBuildingSlots : MonoBehaviour
{
    [Header("Data")] 
    public bool isDisplayMode = false;
    
    private int _maxSlots = 5;

    public List<UnitInfo> unitOnBuildingData;

    public List<SlotItemCard> slotItemCards = new List<SlotItemCard>();

    public Action<bool> onSlotClick;
    
    public Func<UnitInfo, Task> onUnitRemove;

    [Header("Prefab")]
    public GameObject slotItemCardPrefab;

    public List<SlotItemCard> RenderSlots(RpcResource buildingData, Action<GameObject> OnSlotRender = null)
    {
        // if (unitOnBuildingData != null)
        // {
        //     print("Unit on BUILDING " + JsonConvert.SerializeObject(unitOnBuildingData));
        // }
        
        foreach (var i in Enumerable.Range(0, _maxSlots))
        {
            var slotItemCard = Instantiate(slotItemCardPrefab, transform).GetComponent<SlotItemCard>();

            slotItemCard.gameObject.name = $"UnitSlot{i}";
            slotItemCard.gameObject.SetActive(true);
            
            OnSlotRender?.Invoke(slotItemCard.gameObject);

            slotItemCard.isEmptySlot = true;

            if (unitOnBuildingData != null && unitOnBuildingData.ElementAtOrDefault(i) != null)
            {
                slotItemCard.setUnit(unitOnBuildingData[i], buildingData);
            }
            
            var button = slotItemCard.GetComponent<Button>();
            button.onClick.AddListener(() => ClickSlotItem());

            slotItemCard.onRemove = onUnitRemove;

            slotItemCards.Add(slotItemCard);
        }

        return slotItemCards;
    }

    public void ClickSlotItem()
    {
        if (isDisplayMode)
        {
            // Navigate to civic centre
            onSlotClick?.Invoke(false);
            return;
        }
        Debug.Log("Click");
        //lay slot dau tien ben trai chua gan unit vô
        var slotIndex = slotItemCards.FindIndex(x => x.isEmptySlot);

        // slotItemCards[slotIndex].isSelecting = true;
        if (slotIndex == -1) return;
        
        if (onSlotClick != null)
        {
            Debug.Log("Click onslotclicl !=null");
            onSlotClick?.Invoke(slotItemCards[slotIndex].isSelecting);
        }

        if (slotItemCards[slotIndex].isSelecting)
        {
            Debug.Log("Click isSelecting");
            slotItemCards[slotIndex].ToggleCard(false);
        }
        else
        {
            Debug.Log("Click NOT isSelecting");
            slotItemCards[slotIndex].ToggleCard(true);
        }

    }
}
