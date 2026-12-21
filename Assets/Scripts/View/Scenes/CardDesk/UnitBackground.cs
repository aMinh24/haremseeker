using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class UnitBackground : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[HideInInspector] 
	public bool isMouseEnter;

	public void OnDisable()
	{
		isMouseEnter = false;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		isMouseEnter = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		isMouseEnter = false;
	}
}
