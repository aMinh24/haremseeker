using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class RuneRecycleGroup : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    private const int MAX_CARD = 15;
    private const int COST_SELL_RUNE = 200;
    
    [HideInInspector] public DraggableItem hoveringItem;
    public Transform content;
    public GridLayoutGroup gridLayoutGroup;
    public GameObject objNoti;
    public List<CardConfig> cardRecycles = new List<CardConfig>();
    public Action<CardConfig> dragBackToPool;
    [SerializeField] private TMP_Text textCostSell;
    [SerializeField] private GameObject backDropPool;
    [SerializeField] private GameObject modalConfirmSellRune;
    [SerializeField] private DraggableGroups draggableGroups;
    [SerializeField] private CardDesk _cardDesk;
    
    private void Start()
    {
        dragBackToPool += (CardConfig card) =>
        {
            cardRecycles.Remove(card);
            // Cập nhật giao diện
            UpdateUI();
        };

    }

    private async void OnEnable()
    {
        if (_cardDesk != null && _cardDesk.heroSlotGroups != null && _cardDesk.heroSlotGroups.heroSlots.Count > 0)
        {
            await _cardDesk.SaveConfig();
        }
        if (this == null) return;
        if (backDropPool != null && cardRecycles.Count >= MAX_CARD) backDropPool.SetActive(true);
    }

    private void OnDisable()
    {
        backDropPool.SetActive(false);
    }

    public bool tryPlaceCard(DraggableItem card)
    {
      
        if (cardRecycles.Count >= MAX_CARD)
            return false;
        placeCard(card);
        return true;
    }
    
    
    
    public bool placeCard(DraggableItem card)
    {
        var rs = true;
        var newCardObj = Common.duplicateObject(card.gameObject);
        newCardObj.transform.SetParent(content);
        var newCard = newCardObj.GetComponent<DraggableItem>();
  
        newCard.cardConfig = card.cardConfig;
        cardRecycles.Add(card.cardConfig);
        newCard.setAlpha(1);
        newCard.transform.localPosition = new Vector3(newCard.transform.localPosition.x, newCard.transform.localPosition.y, 0f);
        newCard.transform.localScale = new Vector3(1f, 1f, 1f);
        StartCoroutine(newCard.doShowCard());
        
        // Cập nhật giao diện
        UpdateUI();
    
        return rs;
    }
  
    private void UpdateUI()
    {
        // Cập nhật trạng thái thông báo dựa trên số lượng thẻ bài
        objNoti.SetActive(cardRecycles.Count == 0);

        // Điều chỉnh khoảng cách giữa các thẻ bài
        gridLayoutGroup.spacing = new Vector2(gridLayoutGroup.spacing.x, cardRecycles.Count >= 10 ? -85 : 0);

        // Cập nhật giá trị chi phí bán
        textCostSell.text = (cardRecycles.Count * COST_SELL_RUNE).ToString();
        backDropPool.SetActive(cardRecycles.Count >= MAX_CARD);
    }

    public void OnSelectSell()
    {
        if (cardRecycles.Count <= 0 || draggableGroups.draggingCard != null) return;

        if (ModalController.Instance == null || modalConfirmSellRune == null) return;
        ModalController.Instance.OpenModal(modalConfirmSellRune,onModalSpawned: modal =>
        {
            var controller = modal.GetComponent<ModalConfirmRecycleRuneController>();
            controller.SetEvent(
                aYes: async () =>
                {
                    //await recycle card
                    var cardResourceIds = cardRecycles.Select(config => config.resource.Id).ToArray();
                    var quantity = COST_SELL_RUNE * cardRecycles.Count;
                    try
                    {
                        var rs = await ServerController.Instance.RpcClient.SellRune(Common.gameConfig.Session, cardResourceIds, quantity);
                        if (rs)
                        {
                            Debug.Log("RuneRecycle yes");
                            //clear content
                            foreach (Transform child in content)
                            {
                                Destroy(child.gameObject); // Xóa từng phần tử con
                            }
                   
                            // clear card in memory
                            foreach (var card in cardRecycles)
                            {
                                foreach (var unit in Common.gameConfig.Units.Where(unit => unit.cards.Contains(card)))
                                {
                                    unit.cards.Remove(card);
                                }
                                Common.gameConfig.AccountCards.Remove(card);
                                _cardDesk.cards.Remove(card);
                            }
                            cardRecycles.Clear();
                            draggableGroups.ReloadCardDisplay();
                            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
                            
                            backDropPool.SetActive(false);
                            textCostSell.text = "0";
                            ModalController.Instance.CloseModal(modal);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.Log(e);
                    }
                },
                aNo: () =>
                {
                    ModalController.Instance.CloseModal(modal);
                    Debug.Log("RuneRecycle No");
                },
                cardRecycles.Count * COST_SELL_RUNE
                
                );
        },showPopupAnimation:false);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Xử lý khi con trỏ chuột vào đối tượng
        Debug.Log("RuneRecycleGroup OnPointerEnter! " + eventData.pointerDrag);
        hoveringItem = eventData.pointerDrag?.GetComponent<DraggableItem>();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Xử lý khi con trỏ chuột rời khỏi đối tượng
        Debug.Log("RuneRecycleGroup OnPointerExit!");
        hoveringItem = null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Xử lý khi đối tượng được nhấp chuột
        Debug.Log("RuneRecycleGroup clicked!");
    }
}
