using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UnitItemCard : MonoBehaviour
{
    [Header("UI")]
    public List<Sprite> elementBackgroundUnit;
    public Image backgroundUnit;
    public Image avtUnit;
    public TextMeshProUGUI nameUnit;
    public GameObject imgSelecting;

    private UnitInfo _unitCardData;
    [HideInInspector]
    public UnitInfo unitCardData
    {
        get { return _unitCardData; }
        set
        {
            _unitCardData = value;
            
            if (value != null)
            {
                SetData(value, false);
            }
            else
            {
                nameUnit.text = "null unitCardData";
            }
            
            
        }
    }
    
    private Button _button;

    [Header("Controller")]
    public AssignUnitToBuildingController assignUnitToBuildingController;

    private void Awake()
    {
        _button = GetComponent<Button>();
    }

    public void SetData(UnitInfo unitInfo, bool selecting)
    {
        // print("set data " + unitInfo.name);
        var ele = (int)unitInfo.element;
        var sprite = elementBackgroundUnit[ele];

        backgroundUnit.sprite = sprite;
        // StartCoroutine(Common.RenderUnitAvatar(unitInfo.id, avtUnit));
        StartCoroutine(SetAvatar(unitInfo));

        nameUnit.text = unitCardData.LocaleDisplayData.name;

        _button.onClick.AddListener(async () =>
        {
            // assignUnitController.selectedBuilding.AddUnit(this);
            await assignUnitToBuildingController.AddUnitToBuildingDelegate(unitCardData);
        });

        Reload(selecting);
    }

    public IEnumerator SetAvatar(UnitInfo unitInfo)
    {
        yield return StartCoroutine(Common.RenderUnitAvatar(unitInfo.id, avtUnit));
        
        // Hide if unit is already on building
        var unitInBuildingList = assignUnitToBuildingController.unitInBuildingList;
        
        if (unitInBuildingList.IndexOf(unitInfo.id) != -1)
        {
            gameObject.SetActive(false);
        }

        Common.setObjOpacity(gameObject, 1);
    }

    public void Reload(bool isSelected)
    {
        _button.interactable = isSelected;
        _button.GetComponent<ButtonBehavior>().enabled = isSelected;
        
        imgSelecting.SetActive(isSelected);
        // Tutorial
        if (isSelected)
        {
            if (unitCardData.id == "U-50")
            {
                gameObject.tag = "TutorialObject";
            }   
        }
    }
}
