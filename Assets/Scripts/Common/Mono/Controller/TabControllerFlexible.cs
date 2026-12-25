using System;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Events;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Image = UnityEngine.UIElements.Image;

public class TabControllerFlexible : MonoBehaviour
{
    
    public GameObject PrefabTab;
    public Transform ParentTabBtn;
    [SerializeField] public List<ButtonTab> tabs;
    public List<ImageBackGroud> BackGroundImage =new List<ImageBackGroud>();
    public Action<int> OnTabSelect = null;
    public Action<int> CustomTabSelectHandler = null;
    private int _currentSelectedIndex = -1;
    public List<TabItemController> TabItemControllers = new List<TabItemController>();
    private void Start()
    {
       
    }

    private void Awake()
    {
        DestroyAllChildInContentTab();
        GenerateTab();
        tabs.ForEach(item =>
        {
            if (item != null && item.ItemTabControl != null)
            {
                item.ItemTabControl.onSelected = HandleOnTabSelected;
            }
        });
        
        SelectTabByIndex(0);
    }

    #region FUNCTION LOGIC

    private void HandleOnTabSelected(TabItemController tab)
    {
        var selectedIndex = tabs.FindIndex(item => item.ItemTabControl == tab);
        if (selectedIndex < 0) return;
        
        //custom for campain of Tung
        if (CustomTabSelectHandler != null)
        {
            CustomTabSelectHandler?.Invoke(selectedIndex);
            return;
        }
        
        SelectTabByIndex(selectedIndex);
        _currentSelectedIndex = selectedIndex;
    }
    public void SelectTabByIndex(int tabIndex = 0)
    {
        if (tabIndex == _currentSelectedIndex) return;
        
        Logger.Info("Tab selected", tabIndex.ToString());
        for (var index = 0; index < tabs.Count; index++)
        {
            var tab = tabs[index];
            if (tab == null) continue;
            var isSelected = index == tabIndex;
            if (tab.ItemTabControl != null) tab.ItemTabControl.SetActive(isSelected);

            if (tab.ContentTab != null)
            {
                if (isSelected && !tab.ContentTab.activeSelf)
                {
                    tab.ContentTab.SetActive(true);
                }
                else
                {
                    tab.ContentTab.SetActive(isSelected);
                }
            }
        }
        
        if (OnTabSelect != null)
        {
            OnTabSelect.Invoke(tabIndex);
        }
    }

    #endregion
   

    #region INIT IMAGE BUTTON
    //Init Size butotn & Size image background
    //input : tabButton (change image Br) CountTab (Based on that to choose size)
    public void InitTab(ButtonTab tabButton,int countTab,GameObject objectButton) 
    {
        //case 1: use BR index 0 (not action)
        //case 2 & 3 : use BR index 1 --- width =600   height=125
        //case 4 & 5 : use BR index 2 --- width =460   height=125
        switch (countTab)
        {
            case 1:
                
                SetUpButton(tabButton, objectButton, 0, 1460, 125,false);
                tabButton.ItemTabControl.GetComponentInChildren<TextMeshProUGUI>().fontSize=65;
                break;
            case 2:
                SetUpButton(tabButton, objectButton, 1, 600, 125);
                break;
            case 3:
                SetUpButton(tabButton, objectButton, 1, 600, 125);
                break;
            case 4:
                SetUpButton(tabButton, objectButton, 2, 450, 125);
                break;
            case 5:
                SetUpButton(tabButton, objectButton, 2, 450, 125);
                break;
            default:
                // Xử lý khi countTab không thuộc các trường hợp trên
                break;
        }
    }

    protected void SetUpButton(ButtonTab tabBtn,GameObject obj, int index,int width,int height,bool CanInteract =true)
    {
        // Set refenence to ItemTabController
        tabBtn.ItemTabControl.defaultFrame = BackGroundImage[index].imageUnActice;
        tabBtn.ItemTabControl.activeFrame = BackGroundImage[index].imageActive;
        tabBtn.ItemTabControl.frame.sprite=BackGroundImage[index].imageActive;
        // Set Rect transform flexible with each size button
        RectTransform rectTransform = obj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(width, rectTransform.sizeDelta.y);
        rectTransform.anchoredPosition = new Vector2(height, rectTransform.anchoredPosition.y);
        //set color (default is white)
        tabBtn.ItemTabControl.frame.color = tabBtn.colorBtn;
       
        //Set can or not Interact
        tabBtn.ItemTabControl.GetComponent<ButtonBehavior>().enabled = CanInteract;
    }
    #endregion
    
    
    #region BUTTON EDITOR

    [Button]
    public void GenerateTab()
    {
        for (int i = 0; i <ParentTabBtn.transform.childCount ; i++)
        {
            GameObject childObject = ParentTabBtn.transform.GetChild(i).gameObject;
            DestroyImmediate(childObject);
        }

        if (tabs.Count == 0) return;
        for (int i = 0; i < tabs.Count; i++)
        {
            GameObject newTab = Instantiate(PrefabTab);
            
            // set Postion & scale & Parent of new tab
            newTab.transform.SetParent(ParentTabBtn.transform);
            newTab.transform.position = ParentTabBtn.transform.position;
            newTab.transform.localScale = ParentTabBtn.transform.localScale;
            newTab.transform.SetParent(ParentTabBtn, false);
        
            // Set component reference to tab
            tabs[i].ItemTabControl = newTab.GetComponent<TabItemController>();
            TabItemControllers.Add( newTab.GetComponent<TabItemController>());

            HorizontalLayoutGroup obj = newTab.GetComponentInChildren<HorizontalLayoutGroup>();    
            //Get component text
            TextMeshProUGUI TextTab = obj.GetComponentInChildren<TextMeshProUGUI>();
         
            newTab.GetComponent<TabItemController>().SetActiveIconQuest(tabs[i].isActiveIcon);

            //WARNING CAN'T "GENERATE" TAB WHEN NOT RUN GAME <BUG FROM m_StringReference.GetLocalizedString()>
            try
            {
                TextTab.text = tabs[i].m_StringReference.GetLocalizedString().ToString();
            }
            catch (Exception e)
            {
                Logger.Info("WARNING CAN'T GENERATE TAB WHEN NOT RUN GAME");
            }        
            InitTab(tabs[i],tabs.Count,newTab);
        }
    }

    [Button]
    public void DestroyAllChildInContentTab()
    {
        TabItemControllers.Clear();
        for (int i = ParentTabBtn.transform.childCount - 1; i >= 0; i--)
        {
            GameObject childObject = ParentTabBtn.transform.GetChild(i).gameObject;
            DestroyImmediate(childObject);
        }
        
    }

    [Button]
    public void ResetListTab()
    {
        tabs.Clear();
    }
    #endregion
}
[System.Serializable]
public class ButtonTab
{
    public GameObject ContentTab;
    public AssetReferenceGameObject ContentTabRef;
    [HideInInspector]
    public TabItemController ItemTabControl=null;
    public LocalizedString m_StringReference = new LocalizedString();
    public Color colorBtn = new Color(1f, 1f, 1f, 1f);
    public bool isActiveIcon = false;
}

[System.Serializable]
public class ImageBackGroud
{
    public Sprite imageActive;
    public Sprite imageUnActice;
}