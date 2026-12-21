using System;
using System.Collections.Generic;
using UnityEngine;
public enum ArenaScreenType {
    MatchMaking,
    CreateCustom,
    JoinCustom
}
public class ArenaTabsController : MonoBehaviour
{

    [Serializable]
    public class ArenaTabItem
    {
        public ArenaTabItemController tabController;
        public GameObject screen;
    }
    
    public List<ArenaTabItem> ArenaTabs = new List<ArenaTabItem>(3);
    private const int InitTabIndex = 0;
    public int selectedTabIndex = 0;
    public event Action<int> OnSwitchTab = null;

    private void Awake()
    {
        InitTabs();
    }

    private void InitTabs()
    {
        ArenaTabs[InitTabIndex].tabController.Render(true);
        for (var index = 0; index < ArenaTabs.Count; index++)
        {
            ArenaTabs[index].screen.SetActive(index == InitTabIndex);  
            ArenaTabs[index].tabController.OnSelected += HandleOnTabSelect;
        }
    }

    private void HandleOnTabSelect(ArenaTabItemController tabItem)
    {
        var currentTabController = tabItem == null ? ArenaTabs[0].tabController : tabItem;
        
        selectedTabIndex = ArenaTabs.FindIndex((item) => item.tabController == currentTabController);
        if (selectedTabIndex < 0) return;

        if (OnSwitchTab != null) {
            OnSwitchTab.Invoke(selectedTabIndex);
            return;
        }
        SelectTab(selectedTabIndex); 
    }

    public void SelectTab(int selectedIndex)
    {
        for (var index = 0; index < ArenaTabs.Count; index++)
        {
            ArenaTabs[index].tabController.Render(index == selectedIndex);
            ArenaTabs[index].screen.SetActive(index == selectedIndex);
        }
    }
}
