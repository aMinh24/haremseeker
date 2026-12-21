using UnityEngine;
using UnityEngine.EventSystems;

public class CardDeskViewPort :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private DraggableGroups draggableGroups;

    private void Awake()
    {
        draggableGroups = transform.Find("Content").GetComponent<DraggableGroups>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (draggableGroups.draggingCard == null) return;
        if (!draggableGroups.draggingCard.isDragging) return;
        if (!draggableGroups.battleDeskCanvas.isHeroSlot) return;
        draggableGroups.showBg = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        draggableGroups.showBg = false;
    }
}
