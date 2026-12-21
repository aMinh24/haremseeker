using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



public class DropdownSetting : MonoBehaviour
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


    private List<GameObject> dropdownItemObjectList = new List<GameObject>();

    public List<string> values;
    public Action<int> onSelectionChange;

    private int _selectedItem;


    public int selectedItem
    {
        get
        {
            return _selectedItem;
        }

        set
        {
            _selectedItem = value;
            onSelectionChange?.Invoke(value);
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



    private void ToggleMenu(bool isOpen)
    {
        dropdownMenu.SetActive(isOpen);
    }

    public void RenderDropdownItems(Action cb = null)
    {
        values?.ForEach(item =>
        {
            var dropdownItem = Instantiate(dropdownItemTemplate, dropdownListTrans);
            dropdownItem.SetActive(true);

            dropdownItemObjectList.Add(dropdownItem);

            var ddButton = dropdownItem.GetComponent<ButtonBehavior>();
            ddButton.btnText.text = item;

            ddButton.GetComponent<Button>().onClick.AddListener(() =>
            {
                button.GetComponentInChildren<TextMeshProUGUI>().text = item;
                selectedItem = values.IndexOf(item);
                OnItemSelected(dropdownItem);
                ToggleMenu(false);
            });
        });

        cb?.Invoke();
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
        selectedItem = index;
        OnItemSelected(dropdownItemObjectList[index]);
        button.GetComponentInChildren<TextMeshProUGUI>().text = values[index];
    }
}
