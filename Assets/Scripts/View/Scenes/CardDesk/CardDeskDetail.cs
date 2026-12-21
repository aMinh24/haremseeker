using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CardDeskDetail : MonoBehaviour, IPointerDownHandler
{

	[Header("Name")]
	public TextMeshProUGUI textName1;
	public TextMeshProUGUI textName2;

	[Header("Content")]
	public TextMeshProUGUI tmContentItem1;
	public TextMeshProUGUI tmContentItem2;
	
	[Header("Note")]
	public TextMeshProUGUI tmDesc1;
	public TextMeshProUGUI tmDesc2;

	[Header("Image")]

	public Image imgIcon1;
	public Image imgIcon2;

	[Header("Rarity")]
	public Image imgSkull1a;
	public Image imgSkull1b;
	public Image imgSkull1c;

	public Image imgSkull2a;
	public Image imgSkull2b;
	public Image imgSkull2c;

	private DraggableItem _cardItem;
	[HideInInspector]
	public DraggableItem cardItem
	{
		get { return _cardItem; }
		set
		{
			_cardItem = value;

			cardConfig = value.cardConfig;

			imgIcon1.sprite = value.unitImage.sprite;
			imgIcon2.sprite = value.terrainImage.sprite;
		}
	}

	private CardConfig _cardConfig;
	[HideInInspector]
	public CardConfig cardConfig
	{
		get { return _cardConfig; }
		set
		{
			_cardConfig = value;

			textName1.text = value.cardInfo.unitShard.LocaleDisplayData.name;
			textName2.text = value.cardInfo.terrainShard.LocaleDisplayData.name;

			tmDesc1.text = value.cardInfo.unitShard.note;
			tmDesc2.text = value.cardInfo.terrainShard.note;

			setStars(true, value.cardInfo.unitShard.star);
			setStars(false, value.cardInfo.terrainShard.star);

			addText(true, value.cardInfo.unitShard.LocaleDisplayData.desc);
			addText(false, value.cardInfo.terrainShard.LocaleDisplayData.desc);

			tmContentItem1.gameObject.SetActive(false);
			tmContentItem2.gameObject.SetActive(false);
		}
	}


	private bool isDispose = false;


	private AnimateHelper animateHelper;
	private Vector3 topPosition, bottomPosition;
	private RectTransform detailRT;

	public void OnPointerDown(PointerEventData eventData)
	{

	}


	private void Awake()
	{

	}

	private void addText(bool isUnit, String content)
	{
		GameObject objgameObject = Object.Instantiate(isUnit ? tmContentItem1.gameObject : tmContentItem2.gameObject, Vector3.zero, Quaternion.identity) as GameObject;
		objgameObject.gameObject.SetActive(true);
		objgameObject.transform.SetParent(isUnit ? tmContentItem1.transform.parent : tmContentItem2.transform.parent);
		objgameObject.transform.localScale = tmContentItem1.transform.localScale;
		objgameObject.GetComponent<TextMeshProUGUI>().text = content;
	}


	public void dispose()
	{
		isDispose = true;
		print(detailRT.anchoredPosition);
		animateHelper = new AnimateHelper(0.5f, topPosition, bottomPosition, AnimateHelperType.Position, AnimateHelperCurveType.EasyOut);
	}

	private void setStars(bool isUnit, int stars)
	{
		if (stars == 1) return;

		if (isUnit) imgSkull1b.sprite = imgSkull1a.sprite;
		else imgSkull2b.sprite = imgSkull2a.sprite;

		if (stars == 2) return;

		if (isUnit) imgSkull1c.sprite = imgSkull1a.sprite;
		else imgSkull2c.sprite = imgSkull1a.sprite;
	}

}
