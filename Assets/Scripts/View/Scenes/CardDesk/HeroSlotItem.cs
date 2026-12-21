using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class HeroSlotItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{

    [SerializeField] public Image imgAvatar;
    [SerializeField] public GameObject avatarTrailVfx;
    [SerializeField] public Image draggedFx;
    [SerializeField] public Image lineFrameFx;
    [SerializeField] public GameObject cardPrefab;
    [SerializeField] public TextMeshProUGUI textMeshUnitEQL;
    [SerializeField] public TextMeshProUGUI textMeshLoadedEQL;
    public bool isCardLoadError;
    private Canvas canvas;
    private CardDeskCanvas cardDeskCanvas;
    public GridLayoutGroup gridLayout;
    private float itemSpacingY = 12f;
    public GameObject NotificationIcon;
    private bool isHover = false;
    public Action OnSelect = null;
    private bool _showBg = false;
    public bool showBg
    {
        get { return _showBg; }
        set
        {
            _showBg = value;
            draggedFx.enabled = value;
        }
    }

    private bool _showUnitCircle = false;
    public bool showUnitCircle
    {
        get { return _showUnitCircle; }
        set
        {
            _showUnitCircle = value;
            foreach (Transform child in avatarTrailVfx.transform)
            {
                UIParticleSystem lineParticle = child.transform.GetComponent<UIParticleSystem>();
                lineParticle.enabled = value;
            }
            lineFrameFx.enabled = value;
        }
    }
    private HeroSlotGroups heroSlotGroups;

    public HeroSlotCardGroups heroSlotCardGroups;
    public ScrollRect scrollRect;
    
    //private UserHeroSlot _userHeroSlotItem;
    //[HideInInspector]
    //public UserHeroSlot userHeroSlotItem
    //{
    //	get { return _userHeroSlotItem; }
    //	set
    //	{
    //		_userHeroSlotItem = value;
    //		RenderAvatar(value.avatar);
    //	}
    //}
    
    private int _currentEQL;
    private int _maxEQL;
    public bool hasValidEQL
    {
        get { return _currentEQL <= _maxEQL; }
        private set { }
    }
    private UnitConfig _unitConfig;
    public UnitConfig unitConfig
    {
        get { return _unitConfig; }
        set
        {
            _unitConfig = value;
            RenderUnitEQL();
            RenderAvatar();
            RenderNotification();
        }
    }
    public Action<HeroSlotItem> onCardRemoved = null;

    [HideInInspector] public List<DraggableItem> cards = new List<DraggableItem>();

    private List<CardConfig> initCards = new List<CardConfig>();

    public List<HeroSlotItem> HeroSlotItems;

    public Button NextSlotBtn;
    public Button PrevSlotBtn;

    public TextMeshProUGUI orderText;

    private int _SlotOrder;
    public int SlotOrder
    {
        get
        {
            return _SlotOrder;
        }
        set
        {
            _SlotOrder = value;
            // Logger.Info("de1 slot order value " + JsonConvert.SerializeObject(value));

            Common.gameConfig.GameStorage.SetHeroOrder(unitConfig.unitInfo.id, value);

            if (_debugMode)
            {
                orderText.text = value.ToString();
            }
        }
    }
    
    public Action<HeroSlotItem,HeroSlotItem,Action> OnSlotOrderChange;
    
    public void UpdateNavigationButtonStatus(int slotOrder)
    {
        PrevSlotBtn.gameObject.SetActive(slotOrder > 0);
        NextSlotBtn.gameObject.SetActive(slotOrder < HeroSlotItems?.Count - 1);
    }


    private bool _debugMode = false;
    //=============================

    private void Awake()
    {
        PrevSlotBtn.onClick.AddListener(OnPrevSortBtnClick);
        NextSlotBtn.onClick.AddListener(OnNextSortBtnClick);
        
        SetSpineLayer();

        // _debugMode = true;
        orderText.gameObject.SetActive(_debugMode);
    }
    
    private void SetSpineLayer()
    {
        var order = 0;
        try
        {
            order = transform.GetComponentInParent<Canvas>().sortingOrder + 1;
        }
        catch (Exception e)
        {
            
        }
        
        // Common.SetSortingLayer(NotificationIcon.gameObject,"Modals",order);
    }
    
    private void Start()
    {
        // heroSlotCardGroups.parentScrollRect = scrollRect;
        UpdateNavigationButtonStatus(SlotOrder);
        heroSlotGroups = gameObject.transform.GetComponentInParent<HeroSlotGroups>();
        // if (heroSlotGroups) heroSlotGroups.Subscribe(this);
        // if (gridLayout == null)
        // {
        //     gridLayout = gameObject.transform.Find("GridLayout").GetComponent<GridLayoutGroup>();
        // }

        refreshGrid();

        canvas = transform.GetComponentInParent<Canvas>();
        if (canvas != null) cardDeskCanvas = canvas.transform.GetComponent<CardDeskCanvas>();
        else print("CANVAS NULL");

        insertInitCards();
    }
    public void RenderUnitEQL()
    {
        print("RenderUnitEQL");
        GetEQLStat();
        textMeshLoadedEQL.color = !hasValidEQL ? Color.red : Common.hexColor("FFFFFF");
        textMeshLoadedEQL.text = _currentEQL.ToString();
        textMeshUnitEQL.text = _maxEQL.ToString();
    }
    private void GetEQLStat()
    {

        var totalCardLoad = 0;
        foreach (var item in cards)
        {
            if (item is null) continue;
            totalCardLoad += item.cardConfig.cardInfo.cardLoad;
        }

        print($"GetEQLStat {totalCardLoad}");

        _currentEQL = totalCardLoad;
        _maxEQL = _unitConfig.unitInfo.liveStat2(unitConfig.resource.Id)["eql"];
    }
    public void refreshGrid()
    {
        print("refreshGrid");

        //calc eql E1CFAC
        foreach (var item in cards)
        {
            StartCoroutine(item.IE_CardMotionBlur(item, false));
        }

        RenderUnitEQL();
        if (cards.Count > 4)
        {
            // old
            // var spaces = new List<float>() { -23.8f, -45.3f, -59.5f, -69.7f, -77.3f, -83.2f, -87.9f, -91.8f, -95.1f, -97.9f, -100.2f, -102.3f, -104f, -105.6f, -107f, -108.2f };
            var spaces = new List<float>() { -71f, -32f, -58f, -76f, -90f, -99f, -107f, -91.8f, -95.1f, -97.9f, -100.2f, -102.3f, -104f, -105.6f, -107f, -108.2f };

            itemSpacingY = spaces[cards.Count > 20 ? 15 : cards.Count - 4];

            if (cards.Count > 20) itemSpacingY -= (cards.Count - 20) * 0.95f;

            EnableCardShadow(true);
        }
        else
        {
            itemSpacingY = 12;
            EnableCardShadow(false);
        }
        gridLayout.spacing = new Vector2(gridLayout.spacing.x, itemSpacingY);
    }

    private void EnableCardShadow(bool isEnable = false)
    {

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null) continue;
            if (i > 0)
            {
                cards[i].showBgShadown(isEnable);
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Logger.Info("OnPointerClick", $"Selecting {unitConfig.unitInfo.id}");
        if (transform == null) return;

        int index = heroSlotGroups.cardDesk.tabGroups.selectedTab.transform.GetSiblingIndex();
        if (index != 0) return;

        if (cardDeskCanvas.isShowCardInfo) return;

        // heroSlotGroups.OnItemSelected(this);
        
        SoundManager.Instance.PlaySfx(SfxClips.SelectUnit);
        OnSelect?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (heroSlotGroups.cardDesk.draggableGroups.draggingCard == null) return;

        showBg = true;
        heroSlotGroups.OnItemEnter(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        //Debug.Log("Out: " + this.unitConfig.unitInfo.name);
        if (heroSlotGroups.cardDesk.draggableGroups.draggingCard == null) return;
        showBg = false;
        heroSlotGroups.OnItemExit(this);
    }

    private void RenderAvatar()
    {
        StartCoroutine(Common.RenderUnitAvatar(_unitConfig.unitInfo.id, imgAvatar));
        imgAvatar.gameObject.SetActive(true);

        // Sprite sprite = CardDesk.LoadSprite("Assets/Images/" + image);
        // imgAvatar.sprite = sprite;
    }

    private void RenderNotification()
    {
        NotificationIcon.gameObject.SetActive(CardDesk.Instance.CanLevelUp(unitConfig));
    }

    public bool placeCard(DraggableItem card)
    {
        var rs = true;
        showBg = false;
        if (!ValidateSlot(card.cardConfig))
        {
            // ModalController.Instance.ShowAlert("Error", "Cannot equip rune due to EQL Limit");
            isCardLoadError = true;
            rs = false;
        }

        var newCardObj = Common.duplicateObject(card.gameObject);

        newCardObj.transform.SetParent(gridLayout.transform);
        var newCard = newCardObj.GetComponent<DraggableItem>();
        newCard.enableHoldDetector = false;
        newCard.disableScrollRectEvent = true;
        newCard.scrollRect = scrollRect;
        newCard.isFirstShow = false;
        // newCard.CanDrag = true;
        newCard.CanDrag = true;
        newCard.cardConfig = card.cardConfig;
        newCard.dragGroup = heroSlotGroups.cardDesk.draggableGroups;
        newCard.setAlpha(1);

        newCard.transform.localPosition = new Vector3(newCard.transform.localPosition.x, newCard.transform.localPosition.y, 0f);
        newCard.transform.localScale = new Vector3(1f, 1f, 1f);

        cards.Add(newCard);

        StartCoroutine(newCard.doShowCard());
        refreshGrid();

        heroSlotGroups.OnItemExit(this);

        //Debug.Log("Card count: " + cards.Count);

        SaveConfig();
        TrackCardActionEvent(EventName.placeRuneCardInUnit.ToString(), card);

        return rs;
    }

    private bool ValidateSlot(CardConfig config)
    {
        return config.cardInfo.cardLoad + _currentEQL <= _maxEQL && cards.All(item => item.cardConfig.cardInfo.id != config.cardInfo.id);
    }
    public void RemoveCard(DraggableItem card)
    {
        cards.Remove(card);
        refreshGrid();
        SaveConfig();
        onCardRemoved?.Invoke(this);

        TrackCardActionEvent(EventName.removeRuneCardFromUnit.ToString(), card);
    }

    private void TrackCardActionEvent(string eventName, DraggableItem card)
    {
        var selectedCardId = card.cardConfig.cardInfo.id;
        var unitId = unitConfig.unitInfo.id;

        Tracker.Instance.TrackActionEvent(eventName, new Dictionary<string, object>()
        {
            {"card",selectedCardId},
            {"unitId",unitId},
        });
    }

    private void insertInitCards()
    {
        foreach (var card in initCards)
        {
            GameObject cardItem = Instantiate(cardPrefab);
            cardItem.transform.SetParent(gridLayout.transform);
            
            DraggableItem item = cardItem.GetComponent<DraggableItem>();
            item.enableHoldDetector = false;
            item.disableScrollRectEvent = true;
            item.scrollRect = scrollRect;
            item.cardConfig = card;
            item.dragGroup = heroSlotGroups.cardDesk.draggableGroups;
            item.setAlpha(1);

            item.transform.localScale = new Vector3(1f, 1f, 1f);
            item.transform.localPosition = new Vector3(
                item.transform.localPosition.x,
                item.transform.localPosition.y,
                0f
            );

            cards.Add(item);
        }

        refreshGrid();
        SaveConfig();
    }
    public void insertCard(CardConfig card)
    {
        initCards.Add(card);
    }

    //return result, unitUuid, list<cardUuid>
    public (bool, string, List<string>) SaveConfig()
    {


        unitConfig.clearCards();
        foreach (var item in cards)
        {
            unitConfig.addCard(item.cardConfig);
        }

        var totalEql = unitConfig.cards.Sum(card => card.cardInfo.cardLoad);
        print($"totalEql: {totalEql} vs {_maxEQL}");

        isCardLoadError = totalEql > _maxEQL;

        if (isCardLoadError) return (false, null, null);

        return (true, unitConfig.resource.Id, unitConfig.cards.Select(x => x.resource.Id).ToList());
    }

    #region Hero Slot Order
    private void OnNextSortBtnClick()
    {
        NextOrder();
    }
    
    private void OnPrevSortBtnClick()
    {
        PrevOrder();
    }
    
    // private void _AssignOrder(string id, int order)
    // {
    //     Common.gameConfig.GameStorage.HeroSlotOrder[id] = order;
    // }

    public void NextOrder()
    {
        var oldSlot = SlotOrder;
        var newSlot = SlotOrder + 1;
        
        Logger.Info("next order " + newSlot);
        
        if(SlotOrder + 1 <=  Common.gameConfig.GameStorage.HeroSlotOrders.Count){
            OnSlotOrderChange?.Invoke(this,HeroSlotItems.Find(i => i.SlotOrder == newSlot), OnSwapSlotCompleted);
        }
    }

    public void PrevOrder()
    {
        var oldSlot = SlotOrder;
        var newSlot = SlotOrder - 1;
        
        Logger.Info("prev order " + newSlot);

        if (SlotOrder - 1 >= 0)
        {
            OnSlotOrderChange?.Invoke(this,HeroSlotItems.Find(i => i.SlotOrder == newSlot), OnSwapSlotCompleted);
        }
    }

    private async void OnSwapSlotCompleted()
    {
        await GameStorage.Save();
    }
    
    public IEnumerator IE_SwapSlotAnimation(float targetPosX, Action cb = null, Action onBeforeAnimationStart = null)
    {
        var duration = 0.2f;
        
        // Logger.Info($"Swapped hero {unitConfig.unitInfo.name} | order: {order} | target: {targetPosX}");

        transform.DOLocalMoveX(
            targetPosX,
            duration
        );
        
        onBeforeAnimationStart?.Invoke();
        
        yield return new WaitForSeconds(duration);
        
        transform.SetSiblingIndex(SlotOrder);

        cb?.Invoke();
    }

    // public void Calculate()
    // {
    //     Logger.Info("dbz identify", unitConfig.unitInfo.name);
    //
    //     var objectOffsetInScrollView = Math.Round(Math.Abs(transform.localPosition.x - scrollRect.content.rect.position.x),2);
    //     var viewportLeftOffset = Math.Round(heroSlotGroups.ScrollRectValue.x * scrollRect.content.rect.size.x,2);
    //     var viewportRightOffset = Math.Round(viewportLeftOffset + scrollRect.viewport.rect.size.x,2);
    //     
    //     // Logger.Info("dbz transform.localPosition.x", transform.localPosition.x.ToString());
    //     //
    //     // Logger.Info("dbz scrollRect.content.rect.position.x", scrollRect.content.rect.position.x.ToString());
    //     
    //     Logger.Info("dbz item pos offset", Math.Abs(transform.localPosition.x - scrollRect.content.rect.position.x).ToString());
    //     
    //     Logger.Info("dbz viewport leftbound offset", (viewportLeftOffset).ToString());
    //     Logger.Info("dbz viewport rightbound offset", (viewportRightOffset).ToString());
    //     
    //     if (objectOffsetInScrollView > viewportRightOffset)
    //     {
    //         Logger.Info("Object dectect", "Shift right");
    //         heroSlotGroups.scrollRect.ScrollToTarget(heroSlotGroups.scrollRect.content, gameObject.GetComponent<RectTransform>());
    //     }
    //     
    //     if (objectOffsetInScrollView < viewportLeftOffset)
    //     {
    //         Logger.Info("Object dectect", "Shift left");
    //         heroSlotGroups.scrollRect.ScrollToTarget(heroSlotGroups.scrollRect.content, gameObject.GetComponent<RectTransform>());
    //     }
    //     
    //     Logger.Info("dbz rightbound - offset", ((viewportRightOffset - objectOffsetInScrollView).ToString()));
    //     
    // }
    
    #endregion
}
