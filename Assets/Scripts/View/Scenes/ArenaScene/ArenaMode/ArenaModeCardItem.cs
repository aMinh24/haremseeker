using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ArenaModeCardItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler, ISelectHandler
{
	public TextMeshProUGUI cardStat;
	[SerializeField] public Image imgAvatar;
	[SerializeField] public Image imgElement;
	[SerializeField] public GameObject selectedGameObj;
	[SerializeField] public Material material;
	[SerializeField] public TextMeshProUGUI cardName;
	//[SerializeField] public TextMeshProUGUI level;
	public List<Sprite> elementSprites;
	private ArenaModeCardGroups arenaModeCardGroups;
	private GridLayoutGroup gridLayout;
	[SerializeField] private GameObject outlineEffectObj;

	private bool _selected = false;
	public bool selected
	{
		get { return _selected; }
		set
		{
			_selected = value;
		}
	}

	private UnitConfig _unitConfig;
	public UnitConfig unitConfig
	{
		get { return _unitConfig; }
		set
		{
			_unitConfig = value;

			cardName.text = value.unitInfo.LocaleDisplayData.name;

			RenderAvatar(value.unitInfo);
			imgElement.sprite = elementSprites[((int)value.unitInfo.element) - 1];
			cardStat.text = value.cardLoaded.ToString();
			// imgElement.SetNativeSize();
			// imgElement.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
		}
	}

	private void Start()
	{
		arenaModeCardGroups = gameObject.transform.GetComponentInParent<ArenaModeCardGroups>();
		if (arenaModeCardGroups) arenaModeCardGroups.Subscribe(this);
	}

	private void RenderAvatar(UnitInfo unitInfo)
	{
		StartCoroutine(Common.RenderUnitAvatar(unitInfo.id, imgAvatar));
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		arenaModeCardGroups.OnItemClick(this);
		//Selected(selected);
	}

	public void OnSelect(BaseEventData eventData)
	{
		arenaModeCardGroups.OnItemSelected(this);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		arenaModeCardGroups.OnItemEnter(this);
		SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
		MouseMgr.SetCursor(1);
		outlineEffectObj.SetActive(true);

	}
 
	public void OnPointerExit(PointerEventData eventData)
	{
		if (!eventData.fullyExited) return;
		arenaModeCardGroups.OnItemExit(this);
		MouseMgr.SetCursor(0);
		outlineEffectObj.SetActive(false);

	}

	public void Selected(bool isSelect = false)
	{
		selected = !isSelect ? true : false;
		imgAvatar.material = !isSelect ? material : null;
		TextMeshProUGUI textMesh = selectedGameObj.GetComponent<TextMeshProUGUI>();
		textMesh.enabled = selected;
	}

}
