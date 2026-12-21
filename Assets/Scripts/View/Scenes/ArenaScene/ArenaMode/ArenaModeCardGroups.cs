using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ArenaModeCardGroups : MonoBehaviour
{
    public GameObject itemPrefab;
    public GameObject itemLayoutPrefab;
    private GameObject itemLayoutObject;
    public List<ArenaModeCardItem> arenaModeCardItems;

    [SerializeField] private Transform itemTransform;
    [SerializeField] private float cardSize = 1f;

    private ArenaModeCardItem selectedItem;
    private int index = 0;
    private bool isSelected = false;

    [HideInInspector] public ArenaModeCardItem hoverItem;

    [SerializeField] public Transform layoutGroupsTrans;
    [SerializeField] public List<ArenaModeCardItem> selectListItem = new List<ArenaModeCardItem>();


    [SerializeField] public Transform selectGroupsTrans;
    [SerializeField] public GameObject selectGroupsItemPrefab;


    public bool isReady;
    public bool canPick;
    private Dictionary<string, ArenaModeCardItem> _unitCards;
    private List<UnitConfig> _selectedUnits;

    public List<UnitConfig> SelectedUnits
    {
        get { return _selectedUnits; }
    }

    public Action OnSelect;

    private void Awake()
    {
        _selectedUnits = new List<UnitConfig>();
        _unitCards = new Dictionary<string, ArenaModeCardItem>();
        canPick = true;
        isReady = false;
        RenderCards();
    }

    // Start is called before the first frame update
    private async void Start()
    {
        // if (!GQLController.Instance.isUserDataLoaded) {
        //     await GQLController.Instance.GetArenaData();
        // }
        
        PrePickUnitSet();
    }

    // Update is called once per frame
    private void Update()
    {
        if (!isSelected) return;
    }

    public void Subscribe(ArenaModeCardItem item)
    {
        if (arenaModeCardItems == null)
        {
            arenaModeCardItems = new List<ArenaModeCardItem>();
        }
        arenaModeCardItems.Add(item);
    }

    public void RenderCards()
    {
        foreach (var unitConfig in Common.gameConfig.AccountUnits)
        {
            var item = Instantiate(itemPrefab);
            item.transform.SetParent(transform);
            item.transform.localScale = new Vector3(cardSize, cardSize, cardSize);

            selectedItem = item.GetComponent<ArenaModeCardItem>();
            selectedItem.unitConfig = unitConfig;
            _unitCards.Add(unitConfig.resource.ResourceId, selectedItem);
        }
    }

    public void OnItemClick(ArenaModeCardItem item)
    {
        hoverItem = item;
        ItemSelected(item);
        if (OnSelect != null)
        {
            OnSelect();
        }
    }

    public void OnItemEnter(ArenaModeCardItem item)
    {
        hoverItem = item;
    }

    public void OnItemExit(ArenaModeCardItem item)
    {
        hoverItem = null;
    }

    public void OnItemSelected(ArenaModeCardItem item)
    {
        selectedItem = item;
    }

    private void ItemSelected(ArenaModeCardItem item)
    {
        if (!canPick)
        {
            return;
        }


        if (item.selected)
        {
            RemoveItem(item);
        }
        else
        {
            if (selectListItem.Count < 3)
            {
                AddItem(item);
            }
        }

        if (selectListItem.Count > 2)
        {
            isReady = true;
        }
        else
        {
            isReady = false;
        }

    }

    private void SelectListAdd(ArenaModeCardItem owner)
    {
        selectListItem.Add(owner);
        owner.Selected(owner.selected);
    }

    private void SelectListRemove(ArenaModeCardItem owner)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        selectListItem.Remove(owner);
        owner.Selected(owner.selected);
    }

    public void AddItem(ArenaModeCardItem owner)
    {
        SoundManager.Instance.PlaySfx(SfxClips.SelectUnit);

        if (layoutGroupsTrans)
            GroupsAddItem(owner, itemLayoutPrefab);

        if (selectGroupsTrans)
            GroupsAddItem(owner, selectGroupsItemPrefab);
    }

    private void GroupsAddItem(ArenaModeCardItem owner, GameObject prefab)
    {

        SelectListAdd(owner);
        if (layoutGroupsTrans)
        {
            RenderArenaUnit(owner.unitConfig);
            ToggleUnit(owner.unitConfig);
            // UpdateArenaSelectedUnits();
        }

        if (selectGroupsTrans)
        {
            RenderCampaignUnit(owner.unitConfig);

            //trungph>add to list send to game01
            // UpdateCampaignSelectedUnits();
            ToggleUnit(owner.unitConfig);
        }


    }

    public void RemoveItem(ArenaModeCardItem owner)
    {
        if (layoutGroupsTrans)
        {
            if (layoutGroupsTrans.childCount < 1) return;
            GroupsRemoveItem(owner);
        }

        if (selectGroupsTrans)
        {
            if (selectGroupsTrans.childCount < 1) return;
            GroupsRemoveItem(owner);
        }
    }

    private void GroupsRemoveItem(ArenaModeCardItem owner)
    {
        if (layoutGroupsTrans)
        {
            foreach (Transform child in layoutGroupsTrans)
            {
                ArenaModeLayoutItem item = child.GetComponent<ArenaModeLayoutItem>();
                if (!item) continue;
                // if (item.itemId == owner.unitConfig.unitInfo.id)
                // {
                //     Destroy(item.gameObject, 0.12f);
                //     SelectListRemove(owner);
                // }
            }

            ToggleUnit(owner.unitConfig);
            // UpdateArenaSelectedUnits();

        }

        if (selectGroupsTrans)
        {
            foreach (Transform child in selectGroupsTrans)
            {
                SelectGroupsLayoutItem item = child.GetComponent<SelectGroupsLayoutItem>();
                if (!item) continue;
                if (item.itemId == owner.unitConfig.unitInfo.id)
                {
                    Destroy(item.gameObject, 0.12f);
                    SelectListRemove(owner);
                }

                //trungph > remove item from list that send to game01
            }

            // UpdateCampaignSelectedUnits();
            ToggleUnit(owner.unitConfig);

        }
    }

    private void RenderArenaUnit(UnitConfig config)
    {

        GameObject cardItem = Instantiate(itemLayoutPrefab, layoutGroupsTrans.transform);
        ArenaModeLayoutItem item = cardItem.GetComponent<ArenaModeLayoutItem>();
        item.transform.localScale = new Vector3(1f, 1f, 1f);
        item.unitConfig = config;
    }

    private void RenderCampaignUnit(UnitConfig config)
    {

        GameObject cardItem = Instantiate(selectGroupsItemPrefab, selectGroupsTrans.transform);
        SelectGroupsLayoutItem item = cardItem.GetComponent<SelectGroupsLayoutItem>();
        item.transform.localScale = new Vector3(1f, 1f, 1f);
        item.unitConfig = config;
    }

    private void PrePickUnitSet()
    {
        var myUnits = GameStorage.GetGameUnits(Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds);
        Debug.Log("Pre-picking cards...");
        if (layoutGroupsTrans && myUnits.Count > 0)
        {
            Debug.Log("Current unit set: " + myUnits.Count);
            selectListItem.Clear();
            foreach (Transform child in layoutGroupsTrans.transform)
            {
                Destroy(child.gameObject);
            }

            myUnits.ForEach(config =>
            {
                RenderArenaUnit(config);
                // Select Cards
                if (!_unitCards.ContainsKey(config.unitInfo.id)) return;
                _unitCards[config.unitInfo.id].Selected(false);
                _selectedUnits.Add(config);
                selectListItem.Add(_unitCards[config.unitInfo.id]);
            });
            if (myUnits.Count > 0)
            {
                isReady = true;
            }

        }

        if (selectGroupsTrans && Common.gameConfig.Campaign.Units.Count > 0)
        {
            selectListItem.Clear();
            foreach (Transform child in selectGroupsTrans.transform)
            {
                Destroy(child.gameObject);
            }

            Common.gameConfig.Campaign.Units.ForEach(config =>
            {
                RenderCampaignUnit(config);

                if (!_unitCards.ContainsKey(config.unitInfo.id)) return;
                _unitCards[config.unitInfo.id].Selected(false);
                _selectedUnits.Add(config);
                selectListItem.Add(_unitCards[config.unitInfo.id]);
            });
            if (Common.gameConfig.Campaign.Units.Count > 0)
            {
                canPick = false;
                isReady = true;
            }
        }
    }

    public bool ToggleUnit(UnitConfig unit)
    {
        var selectedUnitIndex = _selectedUnits.FindIndex(item => item.unitInfo.id == unit.unitInfo.id);
        if (selectedUnitIndex != -1)
        {
            // Remove unit from selected
            _selectedUnits.RemoveAt(selectedUnitIndex);
        }
        else
        {
            _selectedUnits.Add(unit);
        }
        return true;
    }
}
