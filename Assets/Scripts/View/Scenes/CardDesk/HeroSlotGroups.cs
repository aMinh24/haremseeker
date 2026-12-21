using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


public class HeroSlotGroups : MonoBehaviour
{
    [Button]
    private void TestAction()
    {

    }
    
    public CardDesk cardDesk;
    public GameObject heroSlotPrefab;
    [SerializeField] private Transform heroDeskParentTF;
    [SerializeField] private GameObject heroDeskPrefab;
    
    [Header("Scroll view")]
    public ScrollRect scrollRect;
    public GameObject heroDeskObj;
    [HideInInspector] public HeroSlotItem selectedSlot;
    private HeroSlotItem _hoveringSlot;
    public HeroSlotItem hoveringSlot
    {
        get
        {
            return _hoveringSlot;
        }
        set
        {
            // if (value == null)
            // {
            //     Logger.Info("phase debug discard hoveringSlot",$"", methodColor: "brown");
            // }
            // else
            // {
            //     Logger.Info("phase debug set hovering slot",$"", methodColor: "green");
            // }
            _hoveringSlot = value;
        }
    }
    private bool _isSelected = false;
    public List<HeroSlotItem> heroSlots = new List<HeroSlotItem>();
    private List<bool> _saveableSlots = new List<bool>();

    public bool CanSave
    {
        get
        {
            return _saveableSlots.All(item => item);
        }
    }
    
    private int _index = 0;
    private bool _isNavigating = false;
    public int CurrentItemIndex
    {
        get
        {
            return _index;
        }
        set
        {
            if (_isNavigating) return;
            if (value >= 0 && value < heroSlots.Count)
            {
                _index = value;
            }
            SelectUnitByIndex();
            if (selectedSlot != null && scrollRect != null)
            {
                scrollRect.FocusOnItem(selectedSlot.GetComponent<RectTransform>());
            }
        }
    }
    // -1 = left edge
    // 0 = middle
    // 1 = right edge
    public int posInRange
    {
        get
        {
            if (_index == 0)
            {
                return -1;
            }
            if (_index >= heroSlots.Count - 1)
            {
                return 1;
            }
            return 0;
        }
    }
    
    [NaughtyAttributes.Button()]
    public async void GetUnitResource()
    {
        await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.Unit });
        var unitConfig = Common.gameConfig.AccountUnits.Find(unit => unit.unitInfo.id == "U-06");

        var updatedSlot = heroSlots.Find(slot => slot.unitConfig.unitInfo.id == unitConfig.unitInfo.id);
        updatedSlot.unitConfig = unitConfig;
        
        
        Logger.Info("Unit info", JsonConvert.SerializeObject(unitConfig.resource.Dp));

        SelectUnitByIndex(0);
    }
    
    public Debounce _heroColumnSwapDebounce = new Debounce();

    public Vector2 ScrollRectValue;
    
    private void Start()
    {
        GetComponent<RectTransform>();
        
        scrollRect.onValueChanged.AddListener((pos) =>
        {
            // Logger.Info("scroll debug pos " + JsonConvert.SerializeObject(pos.x));
            // Logger.Info("scrollable size" + JsonConvert.SerializeObject(scrollRect.content.rect.size.x - scrollRect.viewport.rect.size.x));
            
            ScrollRectValue = pos;
        });
    }

    private void Update()
    {
        if (!_isSelected) return;
    }

    public void Reload()
    {
        print("render hero slot");
        //remove all children
        heroSlots.Clear();
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
        
        
        // sort account unit by slotOrder
        if (Common.gameConfig.GameStorage.HeroSlotOrders.Any())
        {
            Common.gameConfig.AccountUnits.Sort((item, nextItem) =>
            {
                var iIndex = Common.gameConfig.GameStorage.HeroSlotOrders.IndexOf(item.unitInfo.id);
                var nextIIndex = Common.gameConfig.GameStorage.HeroSlotOrders.IndexOf(nextItem.unitInfo.id);

                return iIndex.CompareTo(nextIIndex);
            });
        }
        
        // Logger.Info("HeroSlotOrders ", JsonConvert.SerializeObject(Common.gameConfig.GameStorage.HeroSlotOrders));
        // Logger.Info("HeroSlotOrders Sorted account unit ", JsonConvert.SerializeObject(Common.gameConfig.AccountUnits));

        for (var i = 0; i < Common.gameConfig.AccountUnits.Count; i++)
        {

            var unitConfig = Common.gameConfig.AccountUnits[i];
            
            var heroSlotItem = Instantiate(heroSlotPrefab, transform);
            heroSlotItem.transform.localScale = new Vector3(1f, 1f, 1f);
            
            var heroSlot = heroSlotItem.GetComponent<HeroSlotItem>();
            
            heroSlot.scrollRect = scrollRect;
            heroSlot.onCardRemoved = onCardRemoved;
            
            if (unitConfig is null) continue;

            heroSlot.unitConfig = unitConfig;
            foreach (var item in heroSlot.unitConfig.cards)
            {
                heroSlot.insertCard(item);
            }
            
            // Sort order
            heroSlot.SlotOrder = i;

            heroSlot.OnSlotOrderChange = HandleSwapSlotOrder;
            
            var i1 = i;
            heroSlot.OnSelect = () => SelectUnitByIndex(i1);
            heroSlots.Add(heroSlot);
            _saveableSlots.Add(true);

            
            heroSlot.HeroSlotItems = heroSlots;

            // Tutorial
            if (i == 0)
            {
                heroSlotItem.tag = "TutorialObject";
            }
        }
        
        // sort column
        // if (Common.gameConfig.GameStorage.HeroSlotOrder.Any())
        // {
        //     foreach (var heroSlotItem in heroSlots)
        //     {
        //         heroSlotItem.transform.SetSiblingIndex(heroSlotItem.SlotOrder);
        //     }
        // }
        
        print("render hero slot");

    }
    
    #region Hero Slot Order

    public void HandleSwapSlotOrder(HeroSlotItem initiatorSlot, HeroSlotItem toBeSwappedSlot, Action onSwapSlotCompleted)
    {
        var initiatorSlotOrder = initiatorSlot.SlotOrder;
        var toBeSwappedSlotOrder = toBeSwappedSlot.SlotOrder;
            
        LockSwapButton(true);
        
        StartCoroutine(
            initiatorSlot.IE_SwapSlotAnimation(
            toBeSwappedSlot.transform.localPosition.x,
            () =>
            {
                // initiatorSlot.Calculate();
                scrollRect.ScrollToTarget(scrollRect.content, initiatorSlot.GetComponent<RectTransform>());

            },
            onBeforeAnimationStart: () =>
            {
                // Logger.Info("de1 before swap init " + JsonConvert.SerializeObject(toBeSwappedSlot.SlotOrder));

                initiatorSlot.SlotOrder = toBeSwappedSlotOrder;
                toBeSwappedSlot.SlotOrder = initiatorSlotOrder;
                
                initiatorSlot.UpdateNavigationButtonStatus(toBeSwappedSlotOrder);
            }
        )
        );
        
        StartCoroutine(
            toBeSwappedSlot.IE_SwapSlotAnimation(
                initiatorSlot.transform.localPosition.x, 
                () =>
                {
                    _heroColumnSwapDebounce.Run(() =>
                    {
                        onSwapSlotCompleted?.Invoke();
                    },0.2f,this);
                    LockSwapButton(false);
                },
                onBeforeAnimationStart: () =>
                {
                    // Logger.Info("de1 before swap tobe " + JsonConvert.SerializeObject(initiatorSlot.SlotOrder));

                    toBeSwappedSlot.SlotOrder = initiatorSlotOrder;
                    toBeSwappedSlot.UpdateNavigationButtonStatus(initiatorSlotOrder);
                }
        ));
    }

    private void LockSwapButton(bool isLocked)
    {
        foreach (var item in heroSlots)
        {
            item.NextSlotBtn.interactable = !isLocked;
            item.PrevSlotBtn.interactable = !isLocked;
        }
    }
    
    #endregion
    
    public void OnItemEnter(HeroSlotItem item)
    {
        hoveringSlot = item;
        // Logger.Info("Case debug",$"OnItemEnter {hoveringSlot.gameObject.name}");
        // Logger.Info("Phase debug",$"HeroSlotGroup OnItemEnter");
    }
    public void OnItemExit(HeroSlotItem item)
    {
        hoveringSlot = null;
        // Logger.Info("Case debug",$"OnItemExit {hoveringSlot == null}");
        // Logger.Info("Phase debug",$"HeroSlotGroup OnItemExit");
    }
    public void SelectUnitByIndex(int index = -1, bool shouldAnimate = true)
    {
        print($"SelectUnitByIndex {index} {heroSlots.Count}");

        if (heroSlots == null || heroSlots.Count == 0) return;
        if (index != -1) _index = index;
        _index = Mathf.Clamp(_index, 0, heroSlots.Count - 1);
        // Logger.Info(
        //     "SelectUnitByIndex",
        //     $"{index} | {heroSlots.Count}"
        // );


        // print($"Selected Unit data {JsonConvert.SerializeObject(heroSlots[_index].unitConfig?.resource?.Dp)}");

        OnItemSelected(heroSlots[_index], shouldAnimate);
    }
    public void OnItemSelected(HeroSlotItem item, bool shouldAnimate = true)
    {
        if (_isNavigating)
        {
            Logger.Warning("OnItemSelected", $"Currently cannot switchable, existing");
            return;
        };
        string itemId = item.unitConfig.unitInfo.id;
        if (selectedSlot != null && selectedSlot.unitConfig.unitInfo.id == itemId)
        {
            Logger.Warning("OnItemSelected", $"Current hero desk not available, existing");
            return;
        }
        
        ResetItems();
        if (selectedSlot != null)
        {
            selectedSlot.showBg = selectedSlot.showUnitCircle = false;
        }
        selectedSlot = item;

        if (shouldAnimate)
        {
            _isNavigating = true;
            StartCoroutine(IE_DisplayUnitDetail(heroDeskObj, item));
        }
    }

    private IEnumerator IE_DisplayUnitDetail(GameObject heroDeskObj, HeroSlotItem item)
    {

        if (CardDesk.Instance != null && !CardDesk.Instance.ShouldAnimated())
        {
            HeroDeskDisplayRenderer(item);
            Destroy(heroDeskObj);
            
            _isNavigating = false;
        
            yield break;
        }

        // if (heroDeskObj != null)
        // {
        //     HeroDesk heroDesk = heroDeskObj.transform.GetComponent<HeroDesk>();
        //     StartCoroutine(heroDesk.IE_ItemListsAnimDisplay(0.05f, 0.1f, new Vector3(0.2f, 0.2f, 1f), true));
        //     // StartCoroutine(heroDesk.IE_SkillListsAnimDisplay(0.05f, 0.1f, -4f, true));
        //     heroDesk.ToggleSkillListVisibility(false);
        //     // StartCoroutine(heroDesk.IE_UnitSkeletonAnimDisplay(-7f, true));
        //     StartCoroutine(heroDesk.IE_ChangeTextNameAlpha(0f));
        //     StartCoroutine(heroDesk.IE_ChangeUnitInfoTextAlpha(0f));
        //     StartCoroutine(heroDesk.IE_ElementAnimDisplay(new Vector3(0f, 0f, 0f)));
        //     heroDesk.LevelUpNotificationIcon.gameObject.SetActive(false);
        //     
        //     yield return new WaitForSeconds(0.15f);
        // }

        HeroDeskDisplayRenderer(item);

        // yield return new WaitForSeconds(0.6f);
        Destroy(heroDeskObj);
        
        _isNavigating = false;
    }

    public void HeroDeskDisplayRenderer(HeroSlotItem item, bool init = false)
    {
        if (heroDeskParentTF == null) return;
        
        if (init && heroDeskObj != null)
        {
            Destroy(heroDeskObj);
        };
        
        heroDeskObj = Instantiate(heroDeskPrefab, heroDeskParentTF);
        
        // set layer
        Common.setRenderLayer(heroDeskObj,"Modal");
        
        var heroDeskObjRTF = heroDeskObj.GetComponent<RectTransform>();
        var heroDeskPrefabRTF = heroDeskPrefab.GetComponent<RectTransform>();

        heroDeskObjRTF.anchorMin = heroDeskPrefabRTF.anchorMin;
        heroDeskObjRTF.anchorMax = heroDeskPrefabRTF.anchorMax;
        heroDeskObjRTF.anchoredPosition = heroDeskPrefabRTF.anchoredPosition;

        HeroDesk heroDesk = heroDeskObj.transform.GetComponent<HeroDesk>();
        // heroDesk.userHeroSlotItem = item.userHeroSlotItem;
        heroDesk.onUpgrade = () =>
        {
            item.RenderUnitEQL();
        };

        if (cardDesk.LevelUp.IsOpen())
        {
            cardDesk.LevelUp.unitConfig = item.unitConfig;
        }

        heroDesk.onLevelUpButonClick = () =>
        {
            cardDesk.LevelUp.Open();
            cardDesk.LevelUp.unitConfig = item.unitConfig;
            
        };
        
        heroDesk.unitConfig = item.unitConfig;
        item.showBg = item.showUnitCircle = true;
    }

    public void ResetItems(bool reEnableLastSelected = false)
    {
        foreach (HeroSlotItem item in heroSlots)
        {
            if (selectedSlot != null && item == selectedSlot) continue;
            if (selectedSlot?.unitConfig.unitInfo.id == item.unitConfig.unitInfo.id) continue;
            item.showBg = item.showUnitCircle = false;
        }

        if (reEnableLastSelected)
        {
            if (selectedSlot == null && heroSlots.Count > 0) CurrentItemIndex = 0;
            if (selectedSlot != null) selectedSlot.showBg = selectedSlot.showUnitCircle = true;
        }
    }
    private void onCardRemoved(HeroSlotItem slotItem)
    {
        var removedSlotIndex = heroSlots.FindIndex(
            0,
            heroSlots.Count,
            item => item.unitConfig.unitInfo.id == slotItem.unitConfig.unitInfo.id
        );
        if (removedSlotIndex > -1)
        {
            _saveableSlots[removedSlotIndex] = slotItem.hasValidEQL;
        }
    }
    public bool tryPlaceCard(DraggableItem card)
    {
        print("Herosolot debug try place card");
        if (hoveringSlot == null) return false;

        var hoverSlotIndex = heroSlots.FindIndex(
            0,
            heroSlots.Count,
            item => item.unitConfig.unitInfo.id == hoveringSlot.unitConfig.unitInfo.id
        );

        var rs = hoveringSlot.placeCard(card);
        
        if (hoverSlotIndex > -1)
        {
            _saveableSlots[hoverSlotIndex] = rs;
        }

        hoveringSlot = null;
        
        Debug.Log("Placing card: to heroslot");
        
        // cardDesk.SaveCardConfig();
        
        // Tutorial
        Common.gameConfig.Tutorial.Do("NV1_1");

        return true;
    }
}
