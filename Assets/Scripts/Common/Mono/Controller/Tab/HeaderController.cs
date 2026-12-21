using System;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class HeaderController : MonoBehaviour
{
    public GameObject PrefabTab;
    public Transform ParentTabBtn;
    [SerializeField] public List<ButtonTab> tabs;
    public List<ImageBackGroud> BackGroundImage =new List<ImageBackGroud>(); // Group index: 0 for single tab - 1 for multiple tab
    public Action<int> OnTabSelect = null;
    public Action<int> CustomTabSelectHandler = null;
    private int _currentSelectedIndex = -1;
    public int SelectedIndex => _currentSelectedIndex;
    public List<TabItemController> TabItemControllers = new List<TabItemController>();
    
    float _widthParent;
    float _heightParent;

    private void Awake()
    {
        DestroyAllChildInContentTab();
        GenerateTab();
        tabs.ForEach(item =>
        {
            item.ItemTabControl.onSelected = HandleOnTabSelected;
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
    }
    public void SelectTabByIndex(int tabIndex = 0, bool ignoreEvent = false)
    {
        if (tabIndex == _currentSelectedIndex) return;
    
        _currentSelectedIndex = tabIndex;
        for (var index = 0; index < tabs.Count; index++)
        {
            var isSelected = index == tabIndex;
            tabs[index].ItemTabControl.SetActive(isSelected);

            //Debug.Log("khoa:"+tabs[index].ItemTabControl.isSelected);
            if (isSelected && !tabs[index].ContentTab.activeSelf)
            {
                tabs[index].ContentTab.SetActive(true);
                //tabs[index].ItemTabControl.btnTab.interactable = false;
                StartCoroutine(setInteractButton(tabs[index].ItemTabControl.btnTab, false));
            }
            else
            {
                tabs[index].ContentTab.SetActive(isSelected);     
               // tabs[index].ItemTabControl.btnTab.interactable = true;
               StartCoroutine(setInteractButton(tabs[index].ItemTabControl.btnTab, true));
            }
        }
        
        if (OnTabSelect != null && !ignoreEvent)
        {
            OnTabSelect.Invoke(tabIndex);
        }
    }

    private IEnumerator setInteractButton(Button btn, bool boolean, float timming =0.1f)
    {
        yield return new WaitForSeconds(timming);
        btn.interactable = boolean;
    }
    #endregion
   

    #region INIT IMAGE BUTTON
    //Init Size butotn & Size image background
    //input : tabButton (change image Br) CountTab (Based on that to choose size)
    public void InitTab(ButtonTab tabButton,int countTab,GameObject objectButton) 
    {
        switch (countTab)
        {
            case 1:
                
                SetUpButton(tabButton, objectButton, _widthParent, _heightParent,false, true);
                tabButton.ItemTabControl.GetComponentInChildren<TextMeshProUGUI>().fontSize=65;
                break;
            case 2:
                SetUpButton(tabButton, objectButton,  _widthParent/2, _heightParent);
                break;
            case 3:
                SetUpButton(tabButton, objectButton,  _widthParent/3, _heightParent);
                break;
            case 4:
                SetUpButton(tabButton, objectButton,  _widthParent/4, _heightParent);
                break;
            case 5:
                SetUpButton(tabButton, objectButton,  _widthParent/5, _heightParent);
                break;
            default:
                // Xử lý khi countTab không thuộc các trường hợp trên
                break;
        }
    }

    protected void SetUpButton(ButtonTab tabBtn,GameObject obj,float width,float height,bool CanInteract =true, bool isSingle = false)
    {
        // Set refenence to ItemTabController
        try
        {
            var bgGroupIndex = isSingle ? 0 : 1;
            
            tabBtn.ItemTabControl.defaultFrame = BackGroundImage[bgGroupIndex].imageUnActice;
            tabBtn.ItemTabControl.activeFrame = BackGroundImage[bgGroupIndex].imageActive;
            tabBtn.ItemTabControl.frame.sprite = BackGroundImage[bgGroupIndex].imageActive;  
        }
        catch (Exception e)
        {
           Debug.LogError("WARNING MISSING BACKGROUND OF TAB CONTROLLER : "+e);
        }
        // Set Rect transform flexible with each size button
        RectTransform rectTransform = obj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(width, height);
      //  rectTransform.anchoredPosition = new Vector2(height, rectTransform.anchoredPosition.y);
        //set color (default is white)
        Color btnColor = Common.CompareColor(tabBtn.colorBtn,new Color32(0, 0, 0, 0)) ? new Color32(255, 255, 255, 255) : tabBtn.colorBtn;
        print("btnColor " + btnColor);
        tabBtn.ItemTabControl.frame.color = btnColor;

        //Set can or not Interact
        tabBtn.ItemTabControl.GetComponent<Button>().interactable = CanInteract;
        tabBtn.ItemTabControl.GetComponent<ButtonBehavior>().enabled = CanInteract;
    }
    #endregion
    
    
    #region BUTTON EDITOR

    [Button]
    public void GenerateTab()
    {
        RectTransform parentRectTransform = ParentTabBtn.parent.GetComponent<RectTransform>();
        _widthParent= parentRectTransform.rect.width;
        _heightParent = parentRectTransform.rect.height;
        
        Debug.Log(_heightParent+"/"+_widthParent+ ParentTabBtn.parent.GetComponent<RectTransform>());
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
                TextTab.text = tabs[i].m_StringReference.GetLocalizedString();

                TextTab.TryGetComponent<LocalizeStringEvent>(out var localizeStringEvent);
                localizeStringEvent.StringReference = tabs[i].m_StringReference;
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
