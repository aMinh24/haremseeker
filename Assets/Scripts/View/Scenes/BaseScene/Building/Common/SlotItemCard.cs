using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EditorCools;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public enum CardState
{
    Disabled,
    Selecting,
    SelectedDefault,
    SelectedSameElement
}


public class SlotItemCard : MonoBehaviour
{
    public bool isEmptySlot;
    public bool isSelecting = false;

    public Image backgroundUnit;
    public Image avtUnit;
    public Sprite blank;
    public Sprite selecting;

    public GameObject unitAvatar;

    private UnitInfo _unitData;
    public UnitInfo unitData
    {
        get { return _unitData; }
        set
        {
            _unitData = value;
            // print("unit data " + value);
            // if (value != null)
            // {
            //     setUnit(value);
            // }
        }
    }
    public string unitId;
    public Func<UnitInfo, Task> onRemove = null;

    public List<Sprite> cardBackgrounds;

    public void setState(CardState assignUnit)
    {
        print("assignUnit " + assignUnit.ToString());
        backgroundUnit.sprite = cardBackgrounds[(int)assignUnit];

        switch (assignUnit)
        {
            case CardState.Disabled:
                // backgroundUnit.sprite = cardBackgrounds[(int)assignUnit];
                // gameObject.SetActive(false);
                unitAvatar.SetActive(false);
                break;
            case CardState.Selecting:
                // backgroundUnit.sprite = cardBackgrounds[(int)assignUnit];
                gameObject.SetActive(true);

                break;
            case CardState.SelectedDefault:
                // backgroundUnit.sprite = cardBackgrounds[(int)assignUnit];
                unitAvatar.SetActive(true);
                break;
            case CardState.SelectedSameElement:
                // backgroundUnit.sprite = cardBackgrounds[(int)assignUnit];
                unitAvatar.SetActive(true);
                break;
        }
    }

    // public void SelectCard()
    // {
    //     setState(CardState.Selecting);
    //     isSelecting = true;
    // }
    // public void onUnSelectCard()
    // {
    //     backgroundUnit.sprite = blank;
    //     isSelecting = false;
    // }

    public void ToggleCard(bool isActive = false)
    {
        if (isActive)
        {
            setState(CardState.Selecting);
            isSelecting = true;
        }
        else
        {
            backgroundUnit.sprite = blank;
            isSelecting = false;
        }
    }
    
    public void setAvatarUnit(string unitInf)
    {
        // print("unit id in set ava " + unitInf);
        setState(CardState.SelectedDefault);

        StartCoroutine(Common.RenderUnitAvatar(unitInf, avtUnit));
    }

    public void setBackgroundUnit(Sprite sprite)
    {
        backgroundUnit.sprite = sprite;
    }
    public void setUnit(UnitInfo unit, RpcResource building = null)
    {
        unitData = unit;
        
        setAvatarUnit(unit.id);

        if (building != null)
        {
            ElementActive(building, unit);
        }

        isSelecting = false;
        isEmptySlot = false;
    }

    public void ElementActive(RpcResource building, UnitInfo unit)
    {
        var raw = building?.Properties?.Trim();
        BuildingProperty buildingProperty = null;
        if (!string.IsNullOrEmpty(raw) && raw.StartsWith("{"))
        {
            try
            {
                buildingProperty = JsonConvert.DeserializeObject<BuildingProperty>(raw);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SlotItemCard: failed to parse BuildingProperty: {e.Message}");
            }
        }

        if (buildingProperty != null && (ElementType)buildingProperty.element == unit.element)
        {
            setState(CardState.SelectedSameElement);
        }
        else
        {
            setState(CardState.SelectedDefault);
        }
    }


    public async void Remove()
    {
        if (onRemove != null)
        {
            isEmptySlot = true;
            await onRemove(unitData);
        }
    }
}
