using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class DraggableGroups : MonoBehaviour
{
	[Button]
	private void TestAction()
	{
		LayoutRebuilder.ForceRebuildLayoutImmediate(gameObject.GetComponent<RectTransform>());
	}
	
	public CardDesk cardDesk;
	public RuneRecycleGroup RuneRecycleGroup;
	[SerializeField] public Image draggedFx;

	[SerializeField] public Image loadingImg;

	[SerializeField] public GameObject cardItemPrefab;

	private DraggableItem _draggingCard;
	[SerializeField] private CanvasGroup canvasGrSwichHeroRune;
	[HideInInspector]
	public DraggableItem draggingCard
	{
		set
		{
			_draggingCard = value;
			canvasGrSwichHeroRune.blocksRaycasts = _draggingCard == null;;
			Logger.Info("debugg |draggingCard set ", draggingCard?.cardConfig.cardInfo.unitShard.name);
		}

		get
		{
			return _draggingCard;
		}
	}

	private bool _isPlacingCard = false;

	public bool isPlacingCard
	{
		get
		{
			return _isPlacingCard;
		}

		set
		{
			// if (!value)
			// {
			// 	Logger.Info("phase debug discard placingcard",$"", methodColor: "brown");
			// }
			// else
			// {
			// 	Logger.Info("phase debug set placingcard",$"", methodColor: "green");
			// }
			
			_isPlacingCard = value;
			
		}
	}

	private GameObject heroDeskObj;

	private Canvas canvas;
	[HideInInspector] public CardDeskCanvas battleDeskCanvas;
	[HideInInspector] public GridLayoutGroup layoutGroup;

	[SerializeField] public ScrollRect cardDeskScroller;
	[SerializeField] public List<DraggableItem> cards = new List<DraggableItem>();


	private bool isSelected = false;
	[HideInInspector] public bool scrolling = false;
	[HideInInspector] public float velocity;

	private GridLayoutGroup gridLayout;

	private Tween cardAnim;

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

	public SwipeDetector swipeDetector;
	
	private void Start()
	{
		if (gridLayout == null)
		{
			gridLayout = transform.GetComponent<GridLayoutGroup>();
		}
		canvas = transform.GetComponentInParent<Canvas>();
		if (canvas == null) return;
		battleDeskCanvas = canvas.transform.GetComponent<CardDeskCanvas>();

		var rt = cardDeskScroller.transform.GetComponent<RectTransform>();
		
		// Vector3 pos = rt.position;
		// pos.y = rt.position.y * 20f;
		// rt.position = pos;
		loadingImg.enabled = false;

		// StartCoroutine(IE_Spinner(rt, pos));
		// cardDeskScroller.onValueChanged.AddListener(ListenerMethod);
		// print("dezbug assign event");

		// Sort & Search & Filter event
		runeListDataManipulation.onValueChange = () =>
		{
			ReloadCardDisplay(runeListDataManipulation.ConvertData(cards));
			
			// cardDeskScroller.ScrollToTop();
			// SearchEmptyScreen.SetActive(processedCards.Count == 0);
		};
		
	}
	
	public void Test()
	{
		
	}

	// private void Update()
	// {
	// 	velocity = cardDeskScroller.velocity.magnitude;
	// 	if (scrolling && velocity < 1000f)
	// 	{
	// 		scrolling = false;
	// 	}
	// }
	
	// public void ListenerMethod(Vector2 value)
	// {
	// 	scrolling = true;
	// }

	// IEnumerator IE_Spinner(RectTransform rt, Vector3 pos)
	// {
	// 	yield return new WaitForSeconds(1f);
	// 	loadingImg.enabled = false;
	// 	pos.y = rt.position.y / 20f;
	// 	rt.position = pos;
	// 	yield return new WaitForEndOfFrame();
	// }
	
	// Data organize (sort & filter & search)
	
	public RuneListDataManipulation runeListDataManipulation;

	public GameObject SearchEmptyScreen;
	public GameObject EmptyScreen;
	
	// End Data organize
	
	[Header("ContentSizeFitter")]
	public ContentFitterRefresh contentFitterRefresh;
	public ContentSizeFitter contentSizeFitter;
	
	public void Reload()
	{
		
		print("GraggableGroup > CardDisplayRenderer");
		
		//remove all children of transform
		foreach (Transform child in transform)
		{
			Destroy(child.gameObject);
		}

		foreach (var card in cardDesk.cards)
		{
			var cardItem = Instantiate(cardItemPrefab);
			cardItem.transform.SetParent(transform);

			cardItem.transform.localScale = new Vector3(1f, 1f, 1f);
			cardItem.transform.localPosition = new Vector3(0f, 0f, 0f);
			
			var item = cardItem.GetComponent<DraggableItem>();
			
			item.scrollRect = cardDeskScroller;
			item.cardConfig = card;
			item.dragGroup = this;
			item.swipeDetector = swipeDetector;
			
			cards.Add(item);

			print("CardDisplayRenderer: " + card.cardInfo.id);
		}
	}

	public void ReloadCardDisplay(List<DraggableItem> filteredCards = null)
	{
		print("ReloadCardDisplay");

		if (filteredCards == null)
		{
			filteredCards = new List<DraggableItem>(cards);
		}
		else
		{
			SearchEmptyScreen.SetActive(cards.Count > 0 && filteredCards.Count == 0);
		}
		
		for (int i = 0; i < filteredCards.Count; i++)
		{
			filteredCards[i].gameObject.SetActive(true);
			filteredCards[i].gameObject.transform.SetSiblingIndex(i);
		}

		cards.ForEach(card =>
		{
			if (filteredCards.All(item => item.cardConfig.cardInfo.id != card.cardConfig.cardInfo.id))
			{
				card.gameObject.SetActive(false);
			}
		});
	}

	public void OnBeginDrag(DraggableItem item)
	{
		Logger.Info("Case debug ", $"isPlacingCard {isPlacingCard}");
		
		if (scrolling) return;
		if (isPlacingCard) return;
		
		Logger.Info("Card Debug ", $"OnMouserDown {item?.name}");
		
		// draggingCard = item;
	}

	public void OnEndDrag(DraggableItem item)
	{
	}

	public void OnDrag(DraggableItem item)
	{

	}

	public IEnumerator OnMouseUp(DraggableItem item)
	{
		Logger.Info("on mouse up ");
		// draggingCard = null;

		if (scrolling) yield return null;
		
		// If pointer is over:
		var isCardToPool = cardDesk.heroSlotGroups.hoveringSlot == null;
		var isCardRecycle = RuneRecycleGroup.hoveringItem != null;
	
		// true - cardPool | false - heroSlot
		if (isCardToPool)
		{
			item.ResetCard();
			isPlacingCard = true;
			
			/*if (CardDesk.Instance.cardDeskGroups.activeSelf && showBg||isCardRecycle)
			{
				
			}*/
	
			AddCard(item, true);
			showBg = false;
			draggingCard = null;
			
			// runeListDataManipulation.Reset();
			if (gameObject.activeInHierarchy)
			{
		
				ReloadCardDisplay(runeListDataManipulation.ConvertData(cards));
			}
				
		}
		 if (isCardRecycle) //true - card hover receycle
		{
			isPlacingCard = true;
			item.PlaceCardRecycle();
			SoundManager.Instance.PlaySfx(SfxClips.CardDragDown);
		} 
		else if(!isCardToPool)
		{
			isPlacingCard = true;
			item.PlaceCard();
			SoundManager.Instance.PlaySfx(SfxClips.CardDragDown);
		}

		// If neither of those cases...
		if(!isPlacingCard){
			draggingCard = null;
		}

		yield break;
	}
	
	public void refreshGrid()
	{
		var totalCardLoad = 0;
		foreach (var item in cards)
		{
			if (item == null) continue;
			totalCardLoad += item.cardConfig.cardInfo.cardLoad;
			item.transform.localScale = new Vector3(1f, 1f, 1f);
			StartCoroutine(item.IE_CardMotionBlur(item, false));
		}

	}

	public void AddCard(DraggableItem owner, bool isHidden = false)
	{
		Debug.Log("Adding card");

		if (!CardDesk.Instance.cardDeskGroups.activeSelf) return;
		if (owner == null) return;
		var ownerLayout = owner.transform.GetComponentInParent<GridLayoutGroup>();
		if (ownerLayout == null) return;
		// Debug.Log(ownerLayout);
		if (canvas == null) return;
		if (ownerLayout.name == "GridLayout")
		{
			Debug.Log("Adding card to GridLayout");
			var ownerHeroSlot = ownerLayout.transform.GetComponentInParent<HeroSlotItem>();
			StartCoroutine(doPlaceCard(owner, isHidden));
			ownerHeroSlot.RemoveCard(owner);
		
		}

		if (ownerLayout.name == "GridLayoutRecycle")
		{
			Debug.Log("Adding card to GridLayoutRecycle"+owner.cardConfig.cardInfo.id);
			RuneRecycleGroup.dragBackToPool?.Invoke(owner.cardConfig);
			StartCoroutine(doPlaceCard(owner, isHidden));
		}
		showBg = false;
	}

	public IEnumerator srcollDown()
	{
		yield return new WaitForSeconds(0.02f);
		cardDeskScroller.ScrollToBottom();
	}

	public IEnumerator doPlaceCard(DraggableItem item, bool isHidden = false)
	{
		var anim = new AnimateHelper(0.0f, 1.0f, 0, AnimateHelperType.None, AnimateHelperCurveType.EasyOut);

		while (anim.update())
		{
			var currentTransform = item.transform.GetComponent<RectTransform>();
			if (item.currentTransform == null) item.currentTransform = currentTransform;
			item.currentTransform.localScale = new Vector3(anim.value, anim.value, 1);
			yield return null;
		}
		item.currentTransform.localScale = Vector3.zero;

		var newCardObj = Instantiate(cardItemPrefab, transform);
		print("New card land to hero slot " + newCardObj.GetComponent<RectTransform>().sizeDelta);
		// newCardObj.SetActive(!isHidden);
		newCardObj.SetActive(false);

		var newCard = newCardObj.transform.GetComponent<DraggableItem>();
		newCard.scrollRect = cardDeskScroller;
		newCard.isFirstShow = false;
		newCard.cardConfig = item.cardConfig;
		newCard.swipeDetector = swipeDetector;
		newCard.isHeroSlot = false;
		newCard.isDragging = false;
		newCard.transform.localScale = new Vector3(1f, 1f, 1f);
		newCard.transform.localPosition = new Vector3(newCard.transform.localPosition.x, newCard.transform.localPosition.y, 0f);
		newCard.dragGroup = this;
		newCard.setAlpha(1);
		cards.Add(newCard);
		StartCoroutine(newCard.doShowCard());
		refreshGrid();
		Destroy(item.gameObject);
		
		// cardDesk.SaveCardConfig();
		
		SetEmptyCardScreen();
	}

	public void SetEmptyCardScreen()
	{
		if (cards.Count <= 0)
		{
			EmptyScreen.SetActive(true);
		}
		else
		{
			EmptyScreen.SetActive(false);
		}
	}
}
