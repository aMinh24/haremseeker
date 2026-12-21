using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HeroSlotCardGroups : 
    MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    public List<HeroSlotCardItem> heroSlotItems;

    public void Subscribe(HeroSlotCardItem item)
    {
        if (heroSlotItems == null)
        {
            heroSlotItems = new List<HeroSlotCardItem>();
        }
        heroSlotItems.Add(item);
    }

    public ScrollRect parentScrollRect;
    public CanvasGroup canvasGroup;

    void Start()
    {
        if (canvasGroup == null)
        { 
            gameObject.AddComponent<CanvasGroup>();
            gameObject.TryGetComponent(out canvasGroup);
        }
    }
    
    public void OnBeginDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = false;

        if (parentScrollRect != null)
        {
            parentScrollRect.enabled = false;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
    }
    
    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        
        if (parentScrollRect != null)
        {
            parentScrollRect.enabled = true;
        }
    }
    
}
