using System;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace Mobile.UI
{
    public class Mobile_TabController : MonoBehaviour
    {
        [Serializable]
        public class TabWithContent
        {
            public Mobile_TabItem Tab;
            public GameObject Content;
        }
        [SerializeField] private List<TabWithContent> _tabs;
        [SerializeField, ReadOnly] private int _currentSelectedIndex = -1;
        public Action<int> OnTabSelected = null;
        public Action<int> CustomTabSelectHandler = null;
    
        private void Awake()
        {
            _tabs.ForEach(item =>
            {
                item.Tab.OnSelected = HandleOnTabSelected;
            });
        }

        private void Start()
        {
            SelectTab(0);
        }

        private void HandleOnTabSelected(Mobile_TabItem tab)
        {
            var selectedIndex = _tabs.FindIndex(item => item.Tab == tab);
            if (selectedIndex < 0) return;

            if (CustomTabSelectHandler != null)
            {
                CustomTabSelectHandler?.Invoke(selectedIndex);
                return;
            }
            SelectTab(selectedIndex);
        }

        public void SelectTab(int tabIndex = 0)
        {
            if (tabIndex == _currentSelectedIndex) return;
            Logger.ValidInfo("Tab selected", tabIndex.ToString());
            for (var index = 0; index < _tabs.Count; index++)
            {
                var isSelected = index == tabIndex;
                _tabs[index].Tab.SetActive(isSelected);
                _tabs[index].Content.SetActive(isSelected);           
            }

            _currentSelectedIndex = tabIndex;
            OnTabSelected?.Invoke(tabIndex);
        
        }
    }
}