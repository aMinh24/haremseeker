using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CardDeskDetailMobile : MonoBehaviour, IPointerDownHandler
{

	[Header("Name")]
	public TextMeshProUGUI textName1;
	public TextMeshProUGUI textName2;

	[Header("Background")] 
	public bool enableInnerBackground = false;
	public GameObject leftBg;
	public GameObject rightBg;
	
	[Header("Content")] 
	public GameObject textContentItemParent1;
	public TextMeshProUGUI tmContentItem1;
	public GameObject textContentItemParent2;
	public TextMeshProUGUI tmContentItem2;

	[Header("Note")]
	public Image tmDescBg1;
	public GameObject textTmDescItemParent1;
	public GameObject tmDescContentItem1;
	public Image tmDescBg2;
	public GameObject textTmDescItemParent2;
	public GameObject tmDescContentItem2;

	[Header("Background")]
	public Image background;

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

	public Sprite skullActiveSprite;
	public Sprite skullBlankSprite;

	
	
	private CardConfig _cardConfig;
	[HideInInspector]
	public CardConfig cardConfig
	{
		get { return _cardConfig; }
		set
		{
			Reset();
			
			_cardConfig = value;
			
			textName1.text = value.cardInfo.unitShard.LocaleDisplayData.name;
			textName2.text = value.cardInfo.terrainShard.LocaleDisplayData.name;

			tmDescBg1.gameObject.SetActive(
				!(value.cardInfo.unitShard.statusDetails == null || value.cardInfo.unitShard.statusDetails!.Count == 0)
			);

			tmDescBg2.gameObject.SetActive(
				!(value.cardInfo.terrainShard.statusDetails == null ||
				  value.cardInfo.terrainShard.statusDetails!.Count == 0) ||
				Common.TerrainEffectsNoteByCardID.ContainsKey(cardConfig.cardInfo.terrainShard.id)
			);

			setStars(true, value.cardInfo.unitShard.star);
			setStars(false, value.cardInfo.terrainShard.star);

			addText(true, value.cardInfo.unitShard.LocaleDisplayData.desc);
			addText(false, value.cardInfo.terrainShard.LocaleDisplayData.desc);
			
			// Status fx Note

			value.cardInfo.unitShard.statusDetails = value.cardInfo.unitShard.statusDetails.GroupBy(u => u.id)
                                           .Select(g => g.First())
                                           .ToList();
			foreach (var statusDetail in value.cardInfo.unitShard.statusDetails)
			{
				AddNoteText(true, statusDetail.id,
					$"<color=#E88931>{statusDetail.LocaleDisplayData.name}</color>: {statusDetail.LocaleDisplayData.desc}"
				);
				LayoutRebuilder.ForceRebuildLayoutImmediate(textTmDescItemParent1.GetComponent<RectTransform>());
			}
			value.cardInfo.terrainShard.statusDetails = value.cardInfo.terrainShard.statusDetails.GroupBy(u => u.id)
                                           .Select(g => g.First())
                                           .ToList();
			foreach (var statusDetail in value.cardInfo.terrainShard.statusDetails)
			{
				AddNoteText(
					false, statusDetail.id,
					$"<color=#E88931>{statusDetail.LocaleDisplayData.name}</color>: {statusDetail.LocaleDisplayData.desc}"
				);
				LayoutRebuilder.ForceRebuildLayoutImmediate(textTmDescItemParent2.GetComponent<RectTransform>());
			}
			
			// Terrain rune effect Note
			{
				string terrainEffectDesc = Common.GetRuneEffectDesc(cardConfig.cardInfo.terrainShard.id);
				if (terrainEffectDesc.Length > 0)
				{
					AddNoteText(
						isUnit: false,
						resourceId: null,
						content: terrainEffectDesc,
						append: true);
				}
			}
			LayoutRebuilder.ForceRebuildLayoutImmediate(textTmDescItemParent2.GetComponent<RectTransform>());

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
		// DeviceScale();
		leftBg.SetActive(enableInnerBackground);
		rightBg.SetActive(enableInnerBackground);
	}

	private void DeviceScale()
	{
		var pixelPerUnitMultiplier = 1f;

		if (
			Common.IsTablet
		)
		{
			pixelPerUnitMultiplier = (1290f / 768);
		}
		else
		{
			pixelPerUnitMultiplier = 1;
		}

		background.pixelsPerUnitMultiplier = pixelPerUnitMultiplier;
	}

	private 
	void Reset()
	{
		imgSkull1a.sprite = skullBlankSprite;
		imgSkull1b.sprite = skullBlankSprite;
		imgSkull1c.sprite = skullBlankSprite;

		imgSkull2a.sprite = skullBlankSprite;
		imgSkull2b.sprite = skullBlankSprite;
		imgSkull2c.sprite = skullBlankSprite;
		
		foreach (Transform child in textContentItemParent1.transform)
		{
			Destroy(child.gameObject);
		}

		// tmDesc1.text = "";
		foreach (Transform child in textTmDescItemParent1.transform)
		{
			Destroy(child.gameObject);
		}

		foreach (Transform child in textContentItemParent2.transform)
		{
			Destroy(child.gameObject);
		}
		
		// tmDesc2.text = "";
		foreach (Transform child in textTmDescItemParent2.transform)
		{
			Destroy(child.gameObject);
		}

	}
	
	private void addText(bool isUnit, String content)
	{
		GameObject objgameObject = Instantiate(
			isUnit ? tmContentItem1.gameObject : tmContentItem2.gameObject,
			Vector3.zero, Quaternion.identity);
		
		objgameObject.gameObject.SetActive(true);

		objgameObject.transform.SetParent(isUnit ? textContentItemParent1.transform : textContentItemParent2.transform);
		objgameObject.transform.localScale = tmContentItem1.transform.localScale;

		objgameObject.GetComponent<TextMeshProUGUI>().text = content;
		objgameObject.transform.localPosition = new Vector3(0f, 0f, 0f);
	}
	
	private void AddNoteText(bool isUnit,string resourceId, string content, bool append = false)
	{
		GameObject objgameObject = Instantiate(
			isUnit ? tmDescContentItem1.gameObject : tmDescContentItem2.gameObject,
			Vector3.zero, Quaternion.identity);
		
		objgameObject.gameObject.SetActive(true);

		objgameObject.transform.SetParent(isUnit ? textTmDescItemParent1.transform : textTmDescItemParent2.transform);
		objgameObject.transform.localScale = textTmDescItemParent1.transform.localScale;
		objgameObject.transform.localPosition = new Vector3(0f, 0f, 0f);

		objgameObject.TryGetComponent<CardDeskDetailDescText>(out var controller);
		controller.Render(resourceId, content, append);
	}

	public void SetRuneImage(Image image, Sprite sprite)
	{
		image.sprite = sprite;
	}

	public void dispose()
	{
		isDispose = true;
		print(detailRT.anchoredPosition);
		animateHelper = new AnimateHelper(0.5f, topPosition, bottomPosition, AnimateHelperType.Position, AnimateHelperCurveType.EasyOut);
	}

	private void setStars(bool isUnit, int stars)
	{
		imgSkull1a.sprite = skullActiveSprite;
		imgSkull2a.sprite = skullActiveSprite;
		
		if (stars == 1) return;

		if (isUnit) imgSkull1b.sprite = imgSkull1a.sprite;
		else imgSkull2b.sprite = imgSkull2a.sprite;

		if (stars == 2) return;

		if (isUnit) imgSkull1c.sprite = imgSkull1a.sprite;
		else imgSkull2c.sprite = imgSkull1a.sprite;
	}

	public void Close()//use in card desk of Phu
	{
		 // ModalController.Instance.CloseModal();
		 Reset();
		gameObject.SetActive(false);
	}

	public void CloseModal()
	{
		ModalController.Instance.CloseModal();
	}
}
