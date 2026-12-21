using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AccordionCardGroupsItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
	[Header("UI")]
    [SerializeField] private TextMeshProUGUI nameTMP;
    [SerializeField] private TextMeshProUGUI descTMP;
	[SerializeField] private Image buildingImg;
	[SerializeField] private Image backgroundImg;
	[SerializeField] private List<Sprite> bgs;

	private Building _buildingData;
	public Building buildingData
	{
		get { return _buildingData; }
		set
		{
			_buildingData = value;
			nameTMP.text = value.name;
			descTMP.text = value.description;
			// print("id "+ value.id);
			StartCoroutine(Common.RenderBuildingIcon(value.id, buildingImg));
		}
	}

	public BuildingSlotController selectedBuildingSlot;

	public Action onClick = null;
	
	
	public void AddBuilding(BuildingSlotController selectedBuildingSlot,Building buildingData )
	{
		if (selectedBuildingSlot == null) return;

        
		print("In accordion item " + selectedBuildingSlot.slotId);
		// selectedBuildingSlot.buildingData = buildingData;

		SoundManager.Instance.PlaySfx(SfxClips.DropBuilding);
		ModalController.Instance.CloseModal();
	}
	
    public void OnPointerClick(PointerEventData eventData)
	{
		print("Clicka!");
		AddBuilding(selectedBuildingSlot, buildingData);

		SoundManager.Instance.PlaySfx(SfxClips.Click);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		MouseMgr.SetCursor(1);
		SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
		backgroundImg.sprite = bgs[1];
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (!eventData.fullyExited) return;
		MouseMgr.SetCursor(0);
		backgroundImg.sprite = bgs[0];
	}
}
