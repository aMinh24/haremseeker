using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.UI;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class HeaderController : MonoBehaviour
{
    public GameObject PrefabTab;
    public Transform ParentTabBtn;
    [SerializeField] public Transform LazyContentParent;
    [SerializeField] public List<ButtonTab> tabs;
    public List<ImageBackGroud> BackGroundImage =new List<ImageBackGroud>(); // Group index: 0 for single tab - 1 for multiple tab
    public Action<int> OnTabSelect = null;
    public Action<int> CustomTabSelectHandler = null;
    private int _currentSelectedIndex = -1;
    public int SelectedIndex => _currentSelectedIndex;
    public List<TabItemController> TabItemControllers = new List<TabItemController>();

    private CancellationTokenSource _loadCts;
    private readonly HashSet<int> _loadingTabs = new HashSet<int>();

    float _widthParent;
    float _heightParent;

    private void Awake()
    {
        _loadCts = new CancellationTokenSource();
        DestroyAllChildInContentTab();
        GenerateTab();
        if (tabs != null)
        {
            for (var i = 0; i < tabs.Count; i++)
            {
                var item = tabs[i];
                if (item != null && item.ItemTabControl != null)
                {
                    item.ItemTabControl.onSelected = HandleOnTabSelected;
                }
            }
        }

        SelectTabByIndex(0);
    }

    private void OnDestroy()
    {
        if (_loadCts != null)
        {
            _loadCts.Cancel();
            _loadCts.Dispose();
            _loadCts = null;
        }
        _loadingTabs.Clear();

        if (tabs != null)
        {
            for (var i = 0; i < tabs.Count; i++)
            {
                var tab = tabs[i];
                if (tab != null && tab.ContentTabRef != null && tab.ContentTabRef.RuntimeKeyIsValid())
                {
                    UIManager.Instance.ReleaseSubViewPrefab(tab.ContentTabRef);
                }
            }
        }
    }

    #region FUNCTION LOGIC

    private void HandleOnTabSelected(TabItemController tab)
    {
        if (tabs == null) return;
        var selectedIndex = tabs.FindIndex(item => item != null && item.ItemTabControl == tab);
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
        if (tabs == null || tabIndex < 0 || tabIndex >= tabs.Count) return;
        if (tabIndex == _currentSelectedIndex) return;

        _currentSelectedIndex = tabIndex;
        var deferredEventForLazyTab = false;

        for (var index = 0; index < tabs.Count; index++)
        {
            var tab = tabs[index];
            if (tab == null) continue;

            var isSelected = index == tabIndex;
            if (tab.ItemTabControl != null)
            {
                tab.ItemTabControl.SetActive(isSelected);
                if (tab.ItemTabControl.btnTab != null)
                {
                    tab.ItemTabControl.btnTab.interactable = !isSelected;
                }
            }

            if (isSelected)
            {
                if (tab.ContentTab != null)
                {
                    if (!tab.ContentTab.activeSelf)
                    {
                        tab.ContentTab.SetActive(true);
                    }
                }
                else if (tab.ContentTabRef != null && tab.ContentTabRef.RuntimeKeyIsValid())
                {
                    deferredEventForLazyTab = true;
                    if (_loadingTabs.Add(tabIndex))
                    {
                        LoadTabContentAsync(tabIndex, tab, ignoreEvent).Forget();
                    }
                }
            }
            else if (tab.ContentTab != null && tab.ContentTab.activeSelf)
            {
                tab.ContentTab.SetActive(false);
            }
        }

        if (!deferredEventForLazyTab && OnTabSelect != null && !ignoreEvent)
        {
            OnTabSelect.Invoke(tabIndex);
        }
    }

    private async UniTaskVoid LoadTabContentAsync(int tabIndex, ButtonTab tab, bool ignoreEvent)
    {
        if (_loadCts == null) _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;
        GameObject instance = null;

        try
        {
            var parent = LazyContentParent != null ? LazyContentParent : transform;
            instance = await UIManager.Instance.InstantiateSubViewAsync(tab.ContentTabRef, parent, ct);
        }
        catch (OperationCanceledException)
        {
            if (instance != null) Destroy(instance);
            return;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[HeaderController] Failed to load lazy tab {tabIndex}: {ex.Message}");
            return;
        }
        finally
        {
            _loadingTabs.Remove(tabIndex);
        }

        if (this == null || ct.IsCancellationRequested)
        {
            if (instance != null) Destroy(instance);
            return;
        }

        if (instance == null) return;

        instance.SetLayerRecursively(gameObject.layer, LayerMask.NameToLayer("FX"));
        tab.ContentTab = instance;

        if (_currentSelectedIndex != tabIndex)
        {
            instance.SetActive(false);
            return;
        }

        instance.SetActive(true);
        if (!ignoreEvent)
        {
            OnTabSelect?.Invoke(tabIndex);
        }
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
                var singleTmp = tabButton.ItemTabControl != null ? tabButton.ItemTabControl.GetComponentInChildren<TextMeshProUGUI>() : null;
                if (singleTmp != null) singleTmp.fontSize = 65;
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
                break;
        }
    }

    protected void SetUpButton(ButtonTab tabBtn,GameObject obj,float width,float height,bool CanInteract =true, bool isSingle = false)
    {
        if (tabBtn == null || tabBtn.ItemTabControl == null) return;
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
        RectTransform rectTransform = obj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(width, height);
        Color btnColor = Common.CompareColor(tabBtn.colorBtn,new Color32(0, 0, 0, 0)) ? new Color32(255, 255, 255, 255) : tabBtn.colorBtn;
        print("btnColor " + btnColor);
        tabBtn.ItemTabControl.frame.color = btnColor;

        var btn = tabBtn.ItemTabControl.GetComponent<Button>();
        if (btn != null) btn.interactable = CanInteract;
        var behavior = tabBtn.ItemTabControl.GetComponent<ButtonBehavior>();
        if (behavior != null) behavior.enabled = CanInteract;
    }
    #endregion


    #region BUTTON EDITOR

    [Button]
    public void GenerateTab()
    {
        if (ParentTabBtn == null) return;
        RectTransform parentRectTransform = ParentTabBtn.parent != null ? ParentTabBtn.parent.GetComponent<RectTransform>() : null;
        if (parentRectTransform != null)
        {
            _widthParent = parentRectTransform.rect.width;
            _heightParent = parentRectTransform.rect.height;
        }

        DestroyAllChildInContentTab();

        if (tabs == null || tabs.Count == 0 || PrefabTab == null) return;
        for (int i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            if (tab == null) continue;

            GameObject newTab = Instantiate(PrefabTab, ParentTabBtn, false);

            var itemCtrl = newTab.GetComponent<TabItemController>();
            tab.ItemTabControl = itemCtrl;
            if (itemCtrl != null)
            {
                TabItemControllers.Add(itemCtrl);
                itemCtrl.SetActiveIconQuest(tab.isActiveIcon);
            }

            HorizontalLayoutGroup obj = newTab.GetComponentInChildren<HorizontalLayoutGroup>();
            TextMeshProUGUI TextTab = obj != null ? obj.GetComponentInChildren<TextMeshProUGUI>() : null;

            //WARNING CAN'T "GENERATE" TAB WHEN NOT RUN GAME <BUG FROM m_StringReference.GetLocalizedString()>
            try
            {
                if (TextTab != null)
                {
                    TextTab.text = tab.m_StringReference.GetLocalizedString();
                    if (TextTab.TryGetComponent<LocalizeStringEvent>(out var localizeStringEvent) && localizeStringEvent != null)
                    {
                        localizeStringEvent.StringReference = tab.m_StringReference;
                    }
                }
            }
            catch (Exception)
            {
                Logger.Info("WARNING CAN'T GENERATE TAB WHEN NOT RUN GAME");
            }
            InitTab(tab, tabs.Count, newTab);
        }
    }

    [Button]
    public void DestroyAllChildInContentTab()
    {
        TabItemControllers.Clear();
        if (ParentTabBtn == null) return;
        var isPlaying = Application.isPlaying;
        for (int i = ParentTabBtn.transform.childCount - 1; i >= 0; i--)
        {
            GameObject childObject = ParentTabBtn.transform.GetChild(i).gameObject;
            if (isPlaying)
            {
                Destroy(childObject);
            }
            else
            {
                DestroyImmediate(childObject);
            }
        }
    }

    [Button]
    public void ResetListTab()
    {
        tabs.Clear();
    }
    #endregion
}
