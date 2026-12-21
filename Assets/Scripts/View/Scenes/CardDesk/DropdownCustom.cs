using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class DropdownCustomItem
{
    public string name;
    public RuneSortOption value;
}

public class DropdownCustom : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public GameObject dropdownMenu;

    public Transform dropdownListTrans;

    [HideInInspector]
    public ClickOutsideDetector clickOutsideDetector;

    [Header("Dropdown Item")]
    public Sprite defaultSprite;
    public Sprite activeSprite;

    [Header(("Data"))]
    public List<DropdownCustomItem> dropdownList;

    private List<GameObject> dropdownItemObjectList = new List<GameObject>();

    // private bool _isActive = false;

    public Action<DropdownCustomItem> onValueChange;

    private DropdownCustomItem _selectedItem;


    public DropdownCustomItem selectedItem
    {
        get
        {
            return _selectedItem;
        }

        set
        {
          //  if(_selectedItem != null && _selectedItem.value == value.value) return;
            _selectedItem = value;
            onValueChange?.Invoke(value);
        }
    }

    [Header("Template")]
    public GameObject dropdownItemTemplate;

    public void Awake()
    {
        button.onClick.AddListener(() =>
        {
            ToggleMenu(!dropdownMenu.activeSelf);
        });

        TryGetComponent(
            out clickOutsideDetector
        );

        clickOutsideDetector.OnClickOutside = () =>
        {
            ToggleMenu(false);
        };
    }

    public void Start()
    {
        RenderDropdownItems();

        // select first item
        SelectOptionByIndex(0);
    }

    private void ToggleMenu(bool isOpen)
    {
        dropdownMenu.SetActive(isOpen);
    }

    private void RenderDropdownItems(Action cb = null)
    {
        dropdownList?.ForEach(item =>
        {
            var dropdownItem = Instantiate(dropdownItemTemplate, dropdownListTrans);
            dropdownItem.SetActive(true);

            dropdownItemObjectList.Add(dropdownItem);

            var ddButton = dropdownItem.GetComponent<ButtonBehavior>();
            ddButton.btnText.text = convertLangData(item.value);

            ddButton.GetComponent<Button>().onClick.AddListener(() =>
            {
                selectedItem = item;
                OnItemSelected(dropdownItem);
                ToggleMenu(false);
            });
        });

        cb?.Invoke();
    }

    private string convertLangData(RuneSortOption value)
    {
        switch (value)
        {
            case RuneSortOption.NewestFirst:
                return LanguageKeys.SortNewesFirst.Text();
            case RuneSortOption.HighestFirst:
                return LanguageKeys.SortHightestFirst.Text();
            case RuneSortOption.LowestFirst:
                return LanguageKeys.SortLowerFirst.Text();
            case RuneSortOption.UnitRune:
                return LanguageKeys.AbsortionRune.Text();
            case RuneSortOption.TerrainRune:
                return LanguageKeys.CreationRune.Text();
            default:
                return "Unknown Option";
        }
    }
    private void OnItemSelected(GameObject selectedItem)
    {
        dropdownItemObjectList.ForEach(item =>
        {
            item.TryGetComponent(out Button itemButton);

            if (selectedItem.GetInstanceID() == item.GetInstanceID())
            {
                itemButton.image.sprite = activeSprite;
                itemButton.GetComponent<ButtonBehavior>().btnText.color = Common.hexColor("F6D287");
            }
            else
            {
                itemButton.image.sprite = defaultSprite;
                itemButton.GetComponent<ButtonBehavior>().btnText.color = Common.hexColor("DBDBDB");
            }


        });
    }

    public void SelectOptionByIndex(int index)
    {
        if ((index < 0 && index > dropdownList.Count) && !dropdownList.Any()) return;
        // print("dezbug select option");
        selectedItem = dropdownList[index];
        OnItemSelected(dropdownItemObjectList[index]);
    }
}
