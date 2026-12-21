using UnityEngine;
using UnityEngine.EventSystems;

public class HeroSlotCardItemMinus :
		MonoBehaviour,
		IPointerUpHandler,
		IPointerExitHandler,
		IPointerEnterHandler,
		IPointerDownHandler
{

	public void OnPointerDown(PointerEventData eventData)
	{
		Transform container = transform.GetComponentInParent<Transform>();
		DraggableItem card = container.GetComponentInParent<DraggableItem>();

		if (card == null) return;
		card.BackToCardDesk();
	}
	public void OnPointerExit(PointerEventData eventData)
	{
		//Debug.Log("Minus exit");
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		//Debug.Log("Minus enter");
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		//Debug.Log("Minus up");
	}
}
