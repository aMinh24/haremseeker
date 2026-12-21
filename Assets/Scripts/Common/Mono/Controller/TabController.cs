using System;
using System.Collections.Generic;
using UnityEngine;


public class TabController: MonoBehaviour
{
    [Serializable]
    public class TabWithContent
    {
        public TabItemController Tab;
        public GameObject Content;
    }
    
    public List<TabWithContent> tabs;

    public Action<int> OnTabSelect = null;

    private int _currentSelectedIndex = -1;
    
    private void Awake()
    {
        tabs.ForEach(item =>
        {
            item.Tab.onSelected = HandleOnTabSelected;
        });
        
        SelectTabByIndex(0);
    }
    
    private void HandleOnTabSelected(TabItemController tab)
    {
        var selectedIndex = tabs.FindIndex(item => item.Tab == tab);
        if (selectedIndex < 0) return;


        SelectTabByIndex(selectedIndex);
        _currentSelectedIndex = selectedIndex;
    }

    public void SelectTabByIndex(int tabIndex = 0)
    {
        if (tabIndex == _currentSelectedIndex) return;
        
        Logger.Info("Tab selected", tabIndex.ToString());
        for (var index = 0; index < tabs.Count; index++)
        {
            var isSelected = index == tabIndex;
            tabs[index].Tab.SetActive(isSelected);

            if (isSelected && !tabs[index].Content.activeSelf)
            {
                tabs[index].Content.SetActive(true);           
            }
            else
            {
                tabs[index].Content.SetActive(isSelected);           
            }
        }
        
        if (OnTabSelect != null)
        {
            // Logger.Info("On tab selected", tabIndex.ToString() );
            OnTabSelect.Invoke(tabIndex);
        }
        
    }
}