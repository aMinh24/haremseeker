using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CardDeskCanvas :
		MonoBehaviour,
		IPointerDownHandler
{
	[HideInInspector] public bool isShowCardInfo = false;
	[FormerlySerializedAs("cardItemCloneObj")][HideInInspector] public GameObject cardItemLargeObj;
	[HideInInspector] public GameObject cardDeskDetailObj;

	[HideInInspector] public bool isHeroSlot = false;
	[HideInInspector] public HeroSlotItem heroSlotItem;

	[SerializeField] private GameObject heroSlotScrollView;
	[SerializeField] private GameObject cardDeskScrollView;
	[SerializeField] private GameObject cardDeskDetailPrefab;

	private ScrollRect heroSlotScroller;
	private ScrollRect cardDeskScroller;

	[HideInInspector] public DraggableItem owner;

	private Tween tween;

	private void Awake()
	{
		if (heroSlotScrollView == null || cardDeskScrollView == null) return;
		heroSlotScroller = heroSlotScrollView.transform.GetComponent<ScrollRect>();
		heroSlotScroller.onValueChanged.AddListener(ListenerMethod);

		cardDeskScroller = cardDeskScrollView.transform.GetComponent<ScrollRect>();
		cardDeskScroller.onValueChanged.AddListener(ListenerMethod);
	}

	public void ListenerMethod(Vector2 value)
	{
		HiddenInfoCard();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		HiddenInfoCard();
	}

	// old
	// public void ShowInfoCard(DraggableItem card, RectTransform rt)
	// {
	// 	owner = card;
	//
	// 	cardItemLargeObj = Instantiate(card.gameObject, rt);
	// 	cardDeskDetailObj = Instantiate(cardDeskDetailPrefab);
	//
	// 	var cardDeskDetail = cardDeskDetailObj.transform.GetComponent<CardDeskDetail>();
	// 	cardDeskDetail.cardItem = card;
	//
	// 	isShowCardInfo = true;
	// 	cardItemLargeObj.transform.SetParent(transform);
	// 	cardItemLargeObj.GetComponent<RectTransform>().sizeDelta =
	// 		card.gameObject.GetComponent<RectTransform>().sizeDelta;
	// 	
	// 	var cardRT = cardItemLargeObj.GetComponent<RectTransform>();
	//
	// 	// cardRT.transform.position = new Vector3((rt.position.x + 0.0889f), rt.position.y, rt.position.z);
	// 	cardItemLargeObj.transform.position = card.transform.position;
	//
	// 	//RectTransform cardDetailRT = cardDeskDetailObj.GetComponent<RectTransform>();
	//
	// 	var detailCanvasTrans = cardDeskDetailObj.transform.Find("Canvas");
	// 	if (detailCanvasTrans == null) return;
	// 	var canvasRect = detailCanvasTrans.GetComponent<RectTransform>();
	// 	var detailTrans = detailCanvasTrans.Find("Details");
	// 	var detailRT = detailTrans.GetComponent<RectTransform>();
	//
	// 	var posX = rt.position.x;
	// 	var posY = rt.position.y + 1.5f;
	//
	// 	var offsetPos = new Vector3(posX, posY / 100f, rt.position.z);
	//
	// 	Vector2 canvasPos;
	// 	Vector2 screenPoint = Camera.main.WorldToScreenPoint(offsetPos);
	//
	// 	RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out canvasPos);
	// 	Vector3 cardDetailPos = canvasPos;
	//
	// 	var rectWidth = detailRT.rect.width / 2f;
	// 	var rectHeight = (canvasPos.y * 100f) - detailRT.rect.height / 2f;
	//
	// 	var cardClone = cardItemLargeObj.transform.GetComponent<DraggableItem>();
	// 	cardClone.HasHoverFx = false;
	// 	cardClone.orgCard = card;
	// 	cardClone.blocksRaycasts = false;
	//
	// 	var minusIconTrans = cardClone.minusIconObj.GetComponent<Transform>();
	//
	// 	var minusIconImg = minusIconTrans.GetComponent<Image>();
	// 	minusIconImg.sprite = isHeroSlot && CardDesk.Instance.cardDeskGroups.activeSelf ? cardClone.minusIconSprite : cardClone.minusIconHideSprite;
	//
	// 	if (isHeroSlot) cardDetailPos.x = canvasPos.x - rectWidth - 150f;
	// 	else cardDetailPos.x = canvasPos.x + rectWidth + 170f;
	//
	// 	if (rt.position.y < -2) cardDetailPos.y = rectHeight + 108f;
	// 	else cardDetailPos.y = rectHeight - 54f;
	//
	// 	detailRT.localPosition = cardDetailPos;
	// 	//detailRT.localScale = new Vector3(0.5f, 0.5f, 1f);
	//
	// 	var delayDetailPos = detailRT.position;
	// 	delayDetailPos.y = detailRT.position.y * 5f;
	// 	var rtPosX = isHeroSlot ? 50f : -50f;
	// 	delayDetailPos.x = detailRT.position.x + rtPosX;
	// 	detailRT.position = delayDetailPos;
	// 	StartCoroutine(IE_AnimDisplayCard(cardRT, new Vector3(1.112f, 1.112f, 1f)));
	// 	StartCoroutine(cardInfoPos(detailRT));
	// 	// if (tween != null) tween.OnComplete(showInfoCard);
	//
	//
	// 	// void showInfoCard()
	// 	// {
	// 	// 	StartCoroutine(cardInfoPos(detailRT));
	// 	// }
	// }

	public void ShowInfoCard(DraggableItem card)
	{
		owner = card;
		cardDeskDetailPrefab.SetActive(true);

		cardDeskDetailPrefab.TryGetComponent<Canvas>(out var cardDeskDetailCanvas);

		if (!cardDeskDetailCanvas.overrideSorting)
		{
			cardDeskDetailCanvas.overrideSorting = true;
			cardDeskDetailCanvas.sortingLayerName = "Modals";
			cardDeskDetailCanvas.sortingOrder = 12;
		}

		var controller = cardDeskDetailPrefab.GetComponent<CardDeskDetailMobile>();
		// controller.cardItem = card;

		controller.cardConfig = card.cardConfig;
		controller.SetRuneImage(controller.imgIcon1, card.unitImage.sprite);
		controller.SetRuneImage(controller.imgIcon2, card.terrainImage.sprite);

		// ModalController.Instance.OpenModal(
		// 	cardDeskDetailPrefab,
		// 	onModalSpawned: modal =>
		// 	{
		// 		modal.transform.parent = gameObject.transform;

		// 		var rectTrans = modal.GetComponent<RectTransform>();
		// 		rectTrans.SetAnchorPreset(MyExtensions.AnchorPreset.StretchAll);
		// 		Common.SetRectTransformTop(rectTrans, 107f);
		// 		Common.SetRectTransformBottom(rectTrans, 25f);
		// 		Common.SetRectTransformLeft(rectTrans, 25f);
		// 		Common.SetRectTransformRight(rectTrans, 25f);

		// 		var controller = modal.GetComponent<CardDeskDetailMobile>();
		// 		controller.cardItem = card;
		// 	},
		// 	showPopupAnimation: false,
		// 	backdropType: ModalBackdropType.None
		// );
	}

	private IEnumerator cardInfoPos(RectTransform rt)
	{
		if (rt != null)
		{
			var offsetPos = rt.position;
			offsetPos.y = rt.position.y / 5f;
			//offsetPos.x = rt.position.x - 50f;
			rt.position = offsetPos;
			var rtPosX = isHeroSlot ? -50f : 50f;
			offsetPos.x = rt.position.x + rtPosX;

			Tween infoTween = rt.DOMove(offsetPos, 0.2f).SetEase(Ease.OutQuad);
			yield return infoTween.WaitForCompletion();
			//rt.DOScale(new Vector3(1f, 1f, 1f), 0.2f).SetEase(Ease.OutQuad);
		}
	}

	public void HiddenInfoCard()
	{
		// if (cardDeskDetailObj == null) return;
		// if (cardItemLargeObj == null) return;
		// if (!isShowCardInfo) return;
		//
		// Destroy(cardItemLargeObj);
		// Destroy(cardDeskDetailObj);
		isShowCardInfo = false;
		owner = null;
	}

	private IEnumerator IE_AnimDisplayCard(RectTransform rt, Vector3 scale)
	{
		tween = rt.DOScale(scale, 0.2f)
				.SetEase(Ease.InOutBack);
		yield return tween.WaitForCompletion();
	}
}
