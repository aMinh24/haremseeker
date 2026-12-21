using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using LeTai.TrueShadow;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableItem :
	MonoBehaviour,
	IBeginDragHandler,
	IEndDragHandler,
	IPointerUpHandler,
	IPointerDownHandler,
	// IPointerExitHandler,
	// IPointerEnterHandler,
	IDragHandler
{

	[SerializeField] public bool isEnable = false;

	public Image unitImage;
	public Image terrainImage;
	public List<GameObject> unitStars;
	public List<GameObject> terrainStars;
	public GameObject whiteCover;
	public RectTransform container;
	public TrueShadow shadown;

	[SerializeField] public GameObject minusIconObj;
	[SerializeField] public Sprite minusIconSprite;
	[SerializeField] public Sprite minusIconHideSprite;

	[SerializeField] public Material motionBurMaterialLarge;
	[SerializeField] public Material motionBurMaterialSmall;
	[SerializeField] public Image bgImg;
	[SerializeField] public Image motionBlurImg;

	public bool isFirstShow = false;

	public bool isHeroSlot = false;

	private bool mouseIsOver = false;

	public bool blocksRaycasts
	{
		get { return canvasGroup.blocksRaycasts; }
		set { canvasGroup.blocksRaycasts = value; }
	}

	private GameObject draggingCardItemObj;
	private bool _canShowInfo = false;

	public bool canShowInfo
	{
		get
		{
			return _canShowInfo;
		}

		set
		{
			// Logger.Info("debugg | canShowInfo set ", value.ToString());
			_canShowInfo = value;
		}
	}

	[HideInInspector] public RectTransform currentTransform;
	private GameObject mainContent;
	private Vector3 cardItemPosition;
	private Vector2 cardItemLastPos;
	private Canvas canvas;
	private CardDeskCanvas cardDeskCanvas;
	private GridLayoutGroup layoutGroup;

	[HideInInspector] public DraggableItem orgCard;

	[HideInInspector] public DraggableGroups dragGroup;
	public CanvasGroup canvasGroup;
	public bool isGoingToDestroy = false;
	private bool _hasHoverFx = true;
	public bool HasHoverFx
	{
		get => _hasHoverFx;
		set
		{
			_hasHoverFx = value;
			if (!_hasHoverFx)
			{
				whiteCover.SetActive(false);
			}
		}
	}

	private bool isForceRender = false;

	private CardConfig _cardConfig;
	[HideInInspector]
	public CardConfig cardConfig
	{
		get { return _cardConfig; }
		set
		{
			_cardConfig = value;

			
			//check if gameObject is active
			// if (gameObject.activeInHierarchy)
			// {
			// 	Logger.Info("card debug activeInHierarchy ", gameObject.activeInHierarchy.ToString());
			// 	RenderCard();
			// }
			// else
			// {
			// 	isForceRender = true;
			// }

			// StartCoroutine(Common.loadSprite(_cardConfig.cardInfo.unitShard.icon, loadedImage));
			// StartCoroutine(Common.loadSprite(_cardConfig.cardInfo.terrainShard.icon, loadedImage));

			try
			{
				setStars(true, value.cardInfo.unitShard.star);
				setStars(false, value.cardInfo.terrainShard.star);
			}
			catch (Exception e)
			{
				Logger.Exception(e);
				print("exception card " + JsonConvert.SerializeObject(value));
			}


			//check if gameObject is active
			if (gameObject.activeInHierarchy)
			{
				RenderCard();
			}
			else
			{
				isForceRender = true;
			}
		}
	}

	private UserHeroSlotCard _userHeroSlotCard;
	[HideInInspector]
	public UserHeroSlotCard userHeroSlotCard
	{
		get { return _userHeroSlotCard; }
		set
		{
			_userHeroSlotCard = value;
			UnitShard unitShard = value.unitShard;
			TerrainShard terrainShard = value.terrainShard;
			Debug.Log(unitShard.name);

		}
	}

	private Tween cardAnim;

	// private bool _initHoldDetector = false;
	public ScrollRect scrollRect;

	[Header("Property")]
	
	[HideInInspector] public bool isDragging = false;
	
	private bool _CanDrag;

	public bool CanDrag
	{
		get
		{
			if (_CanDrag)
			{
				Logger.Info("Can drag", methodColor: "green");
			}
			else
			{
				Logger.Info("Can't drag", methodColor: "yellow");
			}

			return _CanDrag;
		}

		set
		{
			_CanDrag = value;

			if (_CanDrag)
			{
				SetDebugText(canDragText, "<color=green>Can drag");
			}
			else
			{
				SetDebugText(canDragText, "<color=red>Can't drag");
			}

			Logger.Info("Set::Can drag ", "" + value, methodColor: "brown");
		}
	}

	public bool debugMode = false;

	public bool disableScrollRectEvent;
	
	[Header("Debug")]
	public GameObject debugSection;

	public TextMeshProUGUI canDragText;

	public SwipeDetector swipeDetector;
	
	private void SetDebugText(TextMeshProUGUI textObj, string content)
	{
		debugSection.SetActive(debugMode);
		if (!debugMode) return;

		textObj.text = content;
	}

	public bool enableHoldDetector = true;

	private async void Awake()
	{
		// debugMode = true;
	}

	private void OnEnable()
	{
		if (isForceRender)
		{
			RenderCard();
			isForceRender = false;
		}
	}

	private async void Start()
	{
		if (gameObject != null)
		{
			gameObject.TryGetComponent<BoxCollider2D>(out var boxCollider2D);
			if(boxCollider2D == null){
				AttachBoxCollider2D();
			}
			
			// gameObject.TryGetComponent<SwipeDetector>(out var swipeDetector);
			// if(swipeDetector == null){
			// 	AttachSwipeDetector();
			// }

			RemoveHoldDetector();

			if (enableHoldDetector)
			{
				AttachHoldDetector();
			}
			else
			{
				RemoveHoldDetector();
			}
		}

		currentTransform = this.GetComponent<RectTransform>();
		mainContent = currentTransform.parent.gameObject;
		canvas = transform.GetComponentInParent<Canvas>();
		if (canvas == null) return;
		cardDeskCanvas = canvas.transform.GetComponent<CardDeskCanvas>();
		layoutGroup = transform.GetComponentInParent<GridLayoutGroup>();
	}

	private void AttachHoldDetector()
	{
		print("detector debug AttachHoldDetector");

		var holdDetector = gameObject.AddComponent<TouchHoldDetector>();

		// var dragMergeDelay = await GameStorage.GetDragMergeDelay();
		// if (dragMergeDelay > 0f)
		// {
		// 	// holdDetector.holdDuration = dragMergeDelay + 0.05f;
		// 	// holdDetector.holdDuration = dragMergeDelay + 0.1f;
		// 	holdDetector.holdDuration = dragMergeDelay;
		// }

		holdDetector.holdDuration = 10f;

		holdDetector.OnHold = () =>
		{
			Logger.Info("event seq debug", "hold");

			// return if there is a card that has already dragged (multi-touch)
			// Logger.Info("has dragging card:", (dragGroup?.draggingCard?.cardConfig.cardInfo.unitShard.name));

			// Only allow maximum 1 card to be hold simultaneously
			if (dragGroup?.draggingCard != null)
			{
				// CanDrag = false;
				return;
			}
			if (
				(swipeDetector != null) &&
				swipeDetector.IsVerticalSwipe()
			)
			{
				CanDrag = true;
				canShowInfo = false;
			}
			// dragGroup.draggingCard = this;
		};
	}

	private void AttachBoxCollider2D(){
		// attach boxColiider2D
		var boxCollider2D = gameObject.AddComponent<BoxCollider2D>();
		boxCollider2D.size = gameObject.GetComponent<RectTransform>().sizeDelta;
	}

	// private void AttachSwipeDetector()
	// {
	// 	gameObject.AddComponent<SwipeDetector>();
	// }
	
	private void RemoveHoldDetector()
	{
		gameObject.TryGetComponent<TouchHoldDetector>(out var touchDetector);
		
		if (touchDetector != null)
			Destroy(touchDetector);

		// var boxCollider2D = gameObject.GetComponent<BoxCollider2D>();
		// if (boxCollider2D != null)
		// 	Destroy(boxCollider2D);
	}

	private IEnumerator IE_HoverCardTween(float posY, Vector2 itemPos, Vector3 scale)
	{
		yield return new WaitForEndOfFrame();
		Vector2 newPos = itemPos;
		newPos.y = itemPos.y + posY;
		//currentTransform.DOAnchorPos(newPos, 2f)
		//	.SetEase(Ease.OutQuint)
		//	.WaitForCompletion();
		currentTransform.DOScale(scale, 0.2f);
		//currentTransform.anchoredPosition = newPos;
		yield return new WaitForEndOfFrame();
	}
	
	#region Input Events
	public void OnPointerEnter(PointerEventData eventData)
	{
	}

	public void OnPointerExit(PointerEventData eventData)
	{
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		// print("card swipe is horizontal " + swipeDetector.IsHorizontalSwipe());

		if (
			(swipeDetector != null) &&
			swipeDetector.IsHorizontalSwipe()
			)
		{
			CanDrag = true;
		}
		
		Logger.Info("pointer down");

		if (layoutGroup.name != "GridLayout")
		{
			cardDeskCanvas.isHeroSlot = false;
		}
		else
		{
			cardDeskCanvas.isHeroSlot = true;
			HeroSlotItem heroSlotItem = layoutGroup.transform.GetComponentInParent<HeroSlotItem>();
			cardDeskCanvas.heroSlotItem = heroSlotItem;
		}

		if (cardDeskCanvas.cardItemLargeObj != null || EventSystem.current.IsPointerOverGameObject()) cardDeskCanvas.HiddenInfoCard();

		// if (cardDeskCanvas.cardItemLargeObj != null || EventSystem.current.IsPointerOverGameObject()) cardDeskCanvas.HiddenInfoCard();

		blocksRaycasts = false;

	}

	public void OnPointerUp(PointerEventData eventData)
	{
		CanDrag = false;	
		blocksRaycasts = true;

		if (dragGroup == null || !dragGroup.gameObject.activeSelf) return;

		var isReleaseOnObjectBoxCollider = false;
		// Get the position of the pointer
        Vector2 pointerPosition = eventData.position;

        // Convert the pointer position to world coordinates
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(pointerPosition);

        // Get the GameObject at the world position
        RaycastHit2D hit = Physics2D.Raycast(worldPosition, Vector2.zero);

		// collider: tap then release on that object
		// collidern't: tap, then swipe and release elsewhere
        if (hit.collider != null)
        {
	        if (
		        gameObject.GetInstanceID() == hit.collider.gameObject.GetInstanceID()
	        )
	        {
		        isReleaseOnObjectBoxCollider = true;
	        }
        }

		// can show info condition
		canShowInfo = 
		!CanDrag && 
		!isDragging &&
		isReleaseOnObjectBoxCollider
		;

		if (canShowInfo)
		{
			//temp-disable
			if (!cardDeskCanvas.isHeroSlot)
			{
				DraggableGroups dG = transform.GetComponentInParent<DraggableGroups>();
				if (dG == null) return;
				if (dG.scrolling) return;
				cardDeskCanvas.ShowInfoCard(this);
			}
			else
			{
				cardDeskCanvas.ShowInfoCard(this);
			}
		}
		else
		{
			// dragGroup.draggingCard = null;

			StartCoroutine(dragGroup.OnMouseUp(this));
		}

		// StartCoroutine(dragGroup.OnMouseUp(this));

	}

	public void OnBeginDrag(PointerEventData eventData)
	{
		Logger.Info("Card Debug ", "Begin drag");

		if(
			!disableScrollRectEvent &&
			!CanDrag
		){
			ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
			dragGroup.scrolling = true;
			return;
		}

		dragGroup.draggingCard = this;
		isDragging = true;
		// Logger.Info("begin drag draging card", (dragGroup?.draggingCard != null).ToString());

		// if (dragGroup?.draggingCard != null) return;
		// if (!CanDrag) return;
		if (orgCard != null) return;
		if (dragGroup == null) return;

		SoundManager.Instance.PlaySfx(SfxClips.CardDragUp);

		// MouseMgr.SetCursor(2);
		cardItemPosition = currentTransform.position;
		blocksRaycasts = false;

		if (layoutGroup == null)
		{
			if (draggingCardItemObj != null) CleanUpDraggingCardItem();
			return;
		}

		if (dragGroup.isPlacingCard) return;

		// if (orgCard != null) return;
		// if (dragGroup == null) return;

		dragGroup.OnBeginDrag(this);
	}

	public void OnDrag(PointerEventData eventData)
	{
		Logger.Info("event seq debug", "dragging..");

		Logger.Info("Card Debug", "ondrag");
		Logger.Info("Card Debug", cardDeskCanvas.isHeroSlot.ToString());

		if (
			!disableScrollRectEvent &&
			!CanDrag
		)
		{
			Logger.Info("Draggevent", "on drag", methodColor: "orange");
			ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
			dragGroup.scrolling = true;
			return;
		}

		if (!isDragging) return;

		// Switch to card storage
		if (dragGroup.cardDesk.tabGroups.selectedTabIndex == 0)
		{
			dragGroup.cardDesk.tabGroups.changeTab(1);

			if (dragGroup.cardDesk.LevelUp.gameObject.activeSelf)
			{
				dragGroup.cardDesk.LevelUp.gameObject.SetActive(false);
			}
		}

		if (orgCard != null) return;
		/*if (cardDeskCanvas.isHeroSlot)
		{
			Logger.Info("Card Debug", "OnDragging");
			OnDragging(eventData);
			return;
		}


		DraggableGroups dG = transform.GetComponentInParent<DraggableGroups>();
		if (dG == null) return;
		if (dG.scrolling) return;*/
		OnDragging(eventData);
	}

	private void OnDragging(PointerEventData eventData)
	{
		print("OnDragging");
		Logger.Info("Card Debug ", "dragging");

		// Logger.Info("Card OnDragging ", $"orgCard != null {orgCard != null}");
		// Logger.Info("Card OnDragging ", $"!isDragging {!isDragging}");
		// Logger.Info("Card OnDragging ", $"dragGroup == null {dragGroup == null}");

		if (orgCard != null) return;
		if (!isDragging) return;
		if (dragGroup == null) return;

		dragGroup.OnDrag(this);
		// Logger.Info("draggingCardItemObj null " + (draggingCardItemObj == null));
		// Spawn a card move with mouse cursor
		if (draggingCardItemObj == null)
		{
			draggingCardItemObj = Instantiate(gameObject, canvas.transform);

			draggingCardItemObj.SetActive(false);
			draggingCardItemObj.GetComponent<DraggableItem>().enableHoldDetector = false;
			draggingCardItemObj.SetActive(true);

			draggingCardItemObj.GetComponent<RectTransform>().sizeDelta =
				gameObject.GetComponent<RectTransform>().sizeDelta;

		}
		// Toggle off the card detail panel
		if (cardDeskCanvas.isShowCardInfo) cardDeskCanvas.HiddenInfoCard();

		// Animation?
		StartCoroutine(IE_HoverCardTween(10f, currentTransform.anchoredPosition, new Vector3(0.926f, 0.926f, 1f)));
		// Change original card alpha amount
		setAlpha(0.4f);

		// Move the spawned card to the current mouse pos
		var screenPoint = (Vector3)Input.mousePosition;
		screenPoint.z = 1000f; //distance of the plane from the camera

		draggingCardItemObj.transform.position = Camera.main.ScreenToWorldPoint(screenPoint);
	}

	public void OnEndDrag(PointerEventData eventData)
	{

		Logger.Info("Draggevent", "end drag", methodColor: "orange");
		blocksRaycasts = true;

		if(			
			!disableScrollRectEvent
		  )
			ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);
		
		dragGroup.scrolling = false;
		
		CanDrag = false;
		// dragGroup.draggingCard = null;

		// Logger.Info("enddrag debug",$"orgCard != null {orgCard != null}");
		// Logger.Info("enddrag debug",$"isGoingToDestroy {isGoingToDestroy}");
		// Logger.Info("enddrag debug",$"!isDragging {!isDragging}");
		// Logger.Info("enddrag debug",$"dragGroup == null {dragGroup == null}");
		// Logger.Info("enddrag debug",$"gameObject == null {gameObject == null}");

		if (orgCard != null) return;
		if (isGoingToDestroy)
		{
			isGoingToDestroy = false;
			return;
		}

		if (!isDragging) return;
		if (dragGroup == null) return;

		if (gameObject == null) return;

		dragGroup.OnEndDrag(this);
		StartCoroutine(IE_HoverCardTween(0.0f, cardItemLastPos, new Vector3(1f, 1f, 1f)));
		if (draggingCardItemObj != null) CleanUpDraggingCardItem();

		isDragging = false;

	}

	#endregion

	/// <summary>
	/// fucnt use for drag form pool to hero and hero to pool
	/// </summary>
	public void PlaceCard()
	{
		Logger.Info("enddrag debug", $"PlaceCard {isDragging}");

		isDragging = false;
		if (draggingCardItemObj != null) StartCoroutine(draggingCardItemObj.GetComponent<DraggableItem>().doPlaceCard(this));
	}

	public void PlaceCardRecycle()
	{
		Logger.Info("placeCardRecycle debug", $"PlaceCard {isDragging}");

		isDragging = false;
		Debug.Log("khoa 1:"+this);
		if (draggingCardItemObj != null) StartCoroutine(draggingCardItemObj.GetComponent<DraggableItem>().doPlaceCardRecycle(this));
	}
	
	public void ResetCard()
	{
		setAlpha(1f);
		CleanUpDraggingCardItem();
	}
	public void showBgShadown(bool isShow)
	{
		shadown.enabled = isShow;
	}

	public IEnumerator doPlaceCardRecycle(DraggableItem owner)
	{
		Debug.Log("khoa 2:"+this);
		var anim = new AnimateHelper(0.0f, 1.0f, 0, AnimateHelperType.None, AnimateHelperCurveType.EasyOut);
		while (anim.update())
		{
			// owner.setAlpha(anim.value * 0.4f);
			currentTransform.localScale = new Vector3(anim.value, anim.value, 1);
			yield return null;
		}
		currentTransform.localScale = Vector3.zero;

		if (owner != null)
		{
			DraggableGroups dG = owner.transform.GetComponentInParent<DraggableGroups>();
			if (!owner.dragGroup.RuneRecycleGroup.tryPlaceCard(owner))  yield break;
			Debug.Log("khoa 3:"+this);
			dG.cards.Remove(owner);
			Destroy(owner.gameObject);
			dragGroup.draggingCard = null;
			dragGroup.SetEmptyCardScreen();
		}
		
		Destroy(gameObject);
		if (cardItemLastPos != currentTransform.anchoredPosition) cardItemLastPos = currentTransform.anchoredPosition;

		yield return null;
	}
	
	/// <summary>
	/// fucnt use for drag form pool to hero and hero to pool
	/// </summary>
	public IEnumerator doPlaceCard(DraggableItem owner)
	{
		Debug.Log("Placing card");
		var anim = new AnimateHelper(0.0f, 1.0f, 0, AnimateHelperType.None, AnimateHelperCurveType.EasyOut);
		while (anim.update())
		{
			// owner.setAlpha(anim.value * 0.4f);
			currentTransform.localScale = new Vector3(anim.value, anim.value, 1);
			yield return null;
		}
		currentTransform.localScale = Vector3.zero;

		if (owner != null)
		{
			DraggableGroups dG = owner.transform.GetComponentInParent<DraggableGroups>();
			var isPlaced = owner.dragGroup.cardDesk.heroSlotGroups.tryPlaceCard(owner);
			GridLayoutGroup ownerLayout = owner.transform.GetComponentInParent<GridLayoutGroup>();

			if (ownerLayout == null || !isPlaced)
			{
				Debug.LogWarning("Card unplaceable");
				yield break;
			}

		
			if (ownerLayout.name == "GridLayout") // from hero slot to hero slot
			{
			
				HeroSlotItem ownerHeroSlot = ownerLayout.transform.GetComponentInParent<HeroSlotItem>();
				ownerHeroSlot.RemoveCard(owner);

				if (canvas == null) yield break;

				if (cardDeskCanvas.cardItemLargeObj != null) cardDeskCanvas.HiddenInfoCard();
				isHeroSlot = true;
				Destroy(owner.gameObject);
			}
			// from card pool to hero slot
			else
			{
				Debug.Log("khoa in from card pool to hero slot");
				isHeroSlot = false;

				owner.isGoingToDestroy = true;
				owner.setAlpha(0);

				dG.cards.Remove(owner);
				Destroy(owner.gameObject);

				dragGroup.contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

				int index = owner.transform.GetSiblingIndex();
				int currentCardIndex = 0;

				// for (int i = index + 1; i <= dG.gameObject.transform.childCount; i++)
				for (int i = index + 1; i <= dG.cards.Count; i++)
				{
					currentCardIndex = i;

					Transform childTransform = dG.gameObject.transform.GetChild(i);
					Transform prevChildTransform = dG.gameObject.transform.GetChild(i - 1);

					if (
						childTransform.gameObject.activeSelf &&
						prevChildTransform.gameObject.activeSelf
					)
					{
						StartCoroutine(IE_AnimCardGroups(
							childTransform.gameObject.GetComponent<DraggableItem>(),
							prevChildTransform.gameObject.GetComponent<DraggableItem>())
						);

						StartCoroutine(IE_CardMotionBlur(childTransform.gameObject.GetComponent<DraggableItem>(),
							true));
					}
				}

				// yield return new WaitForSeconds(0.31f);

				if (cardAnim != null)
				{
					cardAnim.OnComplete(() =>
					{
						dragGroup.contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
						dragGroup.contentFitterRefresh.RefreshContentFitters();

						dragGroup.refreshGrid();
					});

					// on last animation
					if (currentCardIndex == dG.cards.Count)
					{
						// reset scrollview's content rect transform
						dG.cardDeskScroller.gameObject.SetActive(false);
						dG.cardDeskScroller.gameObject.SetActive(true);
					}
				}
				else{
					dragGroup.contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
						dragGroup.contentFitterRefresh.RefreshContentFitters();

						dragGroup.refreshGrid();
				}
			}

        	dragGroup.draggingCard = null;
			dragGroup.SetEmptyCardScreen();
		}

		Destroy(gameObject);
		
		if (cardItemLastPos != currentTransform.anchoredPosition) cardItemLastPos = currentTransform.anchoredPosition;
	}


	private IEnumerator IE_AnimCardIndex(int index, List<DraggableItem> cards)
	{
		int next = index + 1;
		if (next < cards.Count)
		{
			RectTransform rtCurrent = cards[index].transform.GetComponent<RectTransform>();
			RectTransform rtNext = cards[next].transform.GetComponent<RectTransform>();
			Vector3 rtCurrentPos = rtCurrent.position;
			Vector3 rtNextPos = rtCurrentPos;

			StartCoroutine(IE_CardAnim(rtNext, rtNextPos));
		}

		yield return new WaitForEndOfFrame();
	}

	private IEnumerator IE_AnimCardGroups(DraggableItem currentCard, DraggableItem prevCard)
	{
		// Logger.Info("cards IE_AnimCardGroups", cards.Count.ToString());

		// int first = current - 1;
		RectTransform rtFirst = prevCard.transform.GetComponent<RectTransform>();
		RectTransform rt = currentCard.transform.GetComponent<RectTransform>();

		Vector3 rtFirstPos = rtFirst.position;
		Vector3 rtPos = rtFirstPos;
		StartCoroutine(IE_CardAnim(rt, rtPos));

		yield return new WaitForEndOfFrame();

	}

	// private IEnumerator IE_AnimCardGroups(int current, List<DraggableItem> cards) 
	// {
	// 	Logger.Info("cards IE_AnimCardGroups", cards.Count.ToString());
	// 	
	// 	int first = current - 1;
	// 	RectTransform rtFirst = cards[first].transform.GetComponent<RectTransform>();
	// 	RectTransform rt = cards[current].transform.GetComponent<RectTransform>();
	//
	// 	Vector3 rtFirstPos = rtFirst.position;
	// 	Vector3 rtPos = rtFirstPos;
	// 	StartCoroutine(IE_CardAnim(rt, rtPos));
	//
	// 	yield return new WaitForEndOfFrame();
	//
	// }

	public IEnumerator IE_CardMotionBlur(DraggableItem card, bool isEnable = false)
	{
		card.CanDrag = false;
		card.motionBlurImg.enabled = isEnable;
		card.bgImg.enabled = !isEnable;


		card.unitImage.material = isEnable ? card.motionBurMaterialLarge : null;
		card.terrainImage.material = isEnable ? card.motionBurMaterialLarge : null;


		foreach (GameObject child in card.unitStars)
		{
			Image img = child.GetComponent<Image>();
			img.material = isEnable ? card.motionBurMaterialSmall : null;
		}

		foreach (GameObject child in card.terrainStars)
		{
			Image img = child.GetComponent<Image>();
			img.material = isEnable ? card.motionBurMaterialSmall : null;
		}

		yield return new WaitForEndOfFrame();
		// card.CanDrag = true;
	}


	public IEnumerator IE_CardAnim(RectTransform rt, Vector3 pos)
	{
		cardAnim = rt.DOMove(pos, 0.3f).SetEase(Ease.OutQuad);
		yield return cardAnim.WaitForCompletion();
	}

	public IEnumerator doShowCard()
	{
		Logger.Info("debug", "Do show card", "green");
		CanDrag = false;
		whiteCover.SetActive(true);
		Common.setObjTintColor(whiteCover, 1.0f, 1.0f);
		var anim = new AnimateHelper(.15f, 1.0f, 0);
		while (anim.update())
		{
			Common.setObjTintColor(whiteCover, anim.value, 1.0f);
			yield return null;
		}
		whiteCover.SetActive(false);
		// CanDrag = true;
		dragGroup.isPlacingCard = false;
	}

	private void CleanUpDraggingCardItem()
	{
		if (draggingCardItemObj == null) return;
		//DraggableGroups parent = cardItemObj.transform.GetComponentInParent<DraggableGroups>();
		//Debug.Log(parent.cards);
		////if (parent.cards == null || parent.cards.Count == 0) return;
		////parent.cards.Remove(cardItemObj.GetComponent<DraggableItem>());


		Destroy(draggingCardItemObj);
		setAlpha(1.0f);
	}

	public void setAlpha(float alpha)
	{
		Image[] children = GetComponentsInChildren<Image>();
		Color newColor;
		foreach (Image child in children)
		{
			newColor = child.color;
			newColor.a = alpha;
			child.color = newColor;
		}
	}

	public IEnumerator doShowPopupCard()
	{
		setAlpha(0);

		yield return new WaitForSeconds(0.2f);

		var duration = 0.5f;
		var anim = new AnimateHelper(duration, 0.0f, 1.0f, AnimateHelperType.None, AnimateHelperCurveType.EasyOut);

		var startPos = container.anchoredPosition3D + new Vector3(0, -150);
		var anim2 = new AnimateHelper(duration, startPos, container.anchoredPosition3D, AnimateHelperType.Position, AnimateHelperCurveType.EasyOut);
		while (anim.update())
		{
			anim2.update();
			container.anchoredPosition3D = anim2.valuePosition;

			setAlpha(anim.value);
			yield return null;
		}
		setAlpha(1.0f);
	}

	//========================

	private void setStars(bool isUnit, int stars)
	{
		if (stars == 3) return;
		var list = isUnit ? unitStars : terrainStars;
		list[2].SetActive(false);
		if (stars == 2) return;
		list[1].SetActive(false);
	}

	private void loadedImage(string image, string data, Sprite sprite)
	{
		if (image.Contains("/Terrain"))
		{
			terrainImage.gameObject.SetActive(true);
			terrainImage.sprite = sprite;
			terrainImage.color = Color.white;
		}
		else
		{
			unitImage.gameObject.SetActive(true);
			unitImage.sprite = sprite;
			unitImage.color = Color.white;
		}
	}

	public void BackToCardDesk()
	{
		if (!cardDeskCanvas.isShowCardInfo) return;
		if (!cardDeskCanvas.isHeroSlot) return;
		if (orgCard == null) return;
		GridLayoutGroup ownerLayout = orgCard.transform.GetComponentInParent<GridLayoutGroup>();
		if (ownerLayout == null) return;
		//Debug.Log(ownerLayout.name);
		if (canvas == null) return;
		if (cardDeskCanvas.cardItemLargeObj == null) return;
		if (ownerLayout.name == "GridLayout")
		{
			HeroSlotItem ownerHeroSlot = ownerLayout.transform.GetComponentInParent<HeroSlotItem>();
			dragGroup.AddCard(orgCard);
			ownerHeroSlot.RemoveCard(orgCard);
			cardDeskCanvas.HiddenInfoCard();
			SoundManager.Instance.PlaySfx(SfxClips.Click);
		}
	}

	private void RenderCard()
	{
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

		setStars(true, _cardConfig.cardInfo.unitShard.star);
		setStars(false, _cardConfig.cardInfo.terrainShard.star);
	}
}
