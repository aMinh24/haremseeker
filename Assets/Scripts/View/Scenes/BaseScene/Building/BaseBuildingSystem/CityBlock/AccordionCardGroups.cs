using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class AccordionCardGroups : MonoBehaviour
{
    private BuildingSlotController _selectedSlot;

    public BuildingSlotController selectedSlot
    {
        get { return _selectedSlot; }

        set
        {
            _selectedSlot = value;

            // if (value != null)
            // {
            //     RenderBuildingGroupItems();
            // }
        }
    }

    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private Transform itemTransform;
    
    private List<GameObject> _buildingListItems = new List<GameObject>();
    
    [Header("Data")]
    private List<Building> _buildingList;
    
    // private AccordionCardGroupsItem selectedItem;
    
    // public GameObject comingSoonModal;

    
    
}
