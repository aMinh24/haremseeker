using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SlotCardItem :
	MonoBehaviour,
	IPointerDownHandler
{
	public Image unitImage;
	public Image terrainImage;
	public List<GameObject> unitStars;
	public List<GameObject> terrainStars;

	private bool _isHovering;
	private Coroutine _hoverWatcher;
	public Action<SlotCardItem> OnHoverIn = null;
	public Action<SlotCardItem> OnHoverOut = null;

	public GameObject cardInfoPopupPrefab;

	private readonly int POPUP_OFFSET_X = -20;
	private readonly int POPUP_OFFSET_Y = 40;
	private readonly int POPUP_OFFSET_Y_LOWER = -49;
	
	// private readonly int POPUP_OFFSET_X = 0;
	// private readonly int POPUP_OFFSET_Y = 0;
	
	private CardConfig _cardConfig;

	public CardConfig cardConfig
	{
		get { return _cardConfig; }
		set
		{
			_cardConfig = value;

			StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.unitShard.icon, unitImage, (sprite) =>
			{
				unitImage.gameObject.SetActive(true);
				unitImage.color = Color.white;
			}));
			StartCoroutine(Common.RenderRuneAvatar(_cardConfig.cardInfo.terrainShard.icon, terrainImage, (sprite) =>
			{
				terrainImage.gameObject.SetActive(true);
				terrainImage.color = Color.white;
			}));

			setStars(true, value.cardInfo.unitShard.star);
			setStars(false, value.cardInfo.terrainShard.star);
		}
	}

	public CardInfoPopup cardInfoPopup;
	public GameObject cardDeskDetailPrefab;

	public int unitIndex;
	public int cardIndex;

	private void setStars(bool isUnit, int stars)
	{
		if (stars == 3) return;
		var list = isUnit ? unitStars : terrainStars;
		list[2].SetActive(false);
		if (stars == 2) return;
		list[1].SetActive(false);
	}

	public void ShowInfoCard()
	{
		// cardInfoPopup = Instantiate(cardInfoPopupPrefab, transform).GetComponent<CardInfoPopup>();
		// cardInfoPopup.cardConfig = cardConfig;

		ModalController.Instance.OpenModal(
			cardDeskDetailPrefab,
			onModalSpawned: modal =>
			{
				var controller = modal.GetComponent<CardDeskDetailMobile>();
				controller.cardConfig = cardConfig;
				
				controller.SetRuneImage(controller.imgIcon1, unitImage.sprite);
				controller.SetRuneImage(controller.imgIcon2, terrainImage.sprite);
			},
			showPopupAnimation: false,
			backdropType: ModalBackdropType.Blur
		);
		
		
		// var posX = 0f;
		// var posY = 0f;
		//
		// if (unitIndex == 0)
		// {
		// 	posX = (cardInfoPopup.GetComponent<RectTransform>().sizeDelta.x / 2) + 
		// 	       (gameObject.GetComponent<RectTransform>().sizeDelta.x / 2) + POPUP_OFFSET_X;
		// }
		// else
		// {
		// 	posX = -1 * ((cardInfoPopup.GetComponent<RectTransform>().sizeDelta.x / 2) +
		// 	             (gameObject.GetComponent<RectTransform>().sizeDelta.x / 2) + POPUP_OFFSET_X);
		// }
		//
		// if (cardIndex < 3)
		// {
		// 	posY = -1 * (cardInfoPopup.GetComponent<RectTransform>().sizeDelta.y / 2  -
		// 	             gameObject.GetComponent<RectTransform>().sizeDelta.y / 2) + POPUP_OFFSET_Y;
		// }
		// else
		// {
		// 	posY = (cardInfoPopup.GetComponent<RectTransform>().sizeDelta.y / 2 -
		// 	              gameObject.GetComponent<RectTransform>().sizeDelta.y / 2) + POPUP_OFFSET_Y + POPUP_OFFSET_Y_LOWER;
		// }
		//
		// cardInfoPopup.GetComponent<RectTransform>().localPosition = new Vector3(
		// 	posX,
		// 	posY,
		// 	cardInfoPopup.GetComponent<RectTransform>().localPosition.z
		// );
		//
		// cardInfoPopup.gameObject.layer = LayerMask.NameToLayer("Modal");
		//
		// var canvas = cardInfoPopup.AddComponent<Canvas>();
		// canvas.overrideSorting = true;
		// canvas.sortingLayerName = "Modals";
		// canvas.sortingOrder = 20;
	}

	public void HideInfoCard()
	{
		if (cardInfoPopup != null)
		{
			Destroy(cardInfoPopup.gameObject);
		}
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		// if (cardInfoPopup != null) return;
		ShowInfoCard();
	}
	
	public void OnPointerExit(PointerEventData eventData)
	{
		//HideInfoCard();
	}
}
