using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[SerializeField] public Image image;
	[SerializeField] private Sprite imgDefault;
	[SerializeField] private Sprite imgHover;

	public bool isActive = false;
	public bool isHovering = false;

	public string buttonName;
	private bool _isLessenFocus = false;
	// public bool 

	private List<string> _lessFocusBtnNames = new List<string>() { "Marketplace"};

	// private void Update()
	// {
	// 	if (image is not null)
	// 		image.sprite = isActive || isHovering ? imgHover : imgDefault;

	// }

	private void Start()
	{
		if (_lessFocusBtnNames.Contains(buttonName))
		{
			_isLessenFocus = true;
			if (image is not null) image.color = new Color32(111, 111, 111, 255);

		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (image is not null)
		{
			if (_isLessenFocus)
			{
				image.color = new Color32(111, 111, 111, 255);
				return;
			}

			image.sprite = imgHover;
		}

		SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
		isHovering = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (image is not null)
		{
			if (_isLessenFocus)
			{
				image.color = new Color32(111, 111, 111, 255);
			}

			// 6F6F6F
			image.sprite = imgDefault;
		}
		isHovering = false;
	}
}
