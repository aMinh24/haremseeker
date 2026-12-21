using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AccordionGroups : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler, ISelectHandler
{

	[SerializeField] private Image statusObj;
	[SerializeField] private Sprite showImg;
	[SerializeField] private Sprite hideImg;

	[SerializeField] private GameObject accordionListObj;

	private bool isShow = false;

	// Start is called before the first frame update
	private void Start()
    {
		//var buildingConfig = Common.gameConfig.buildings;

		//if (buildingConfig == null) return;
		//foreach(BuildingConfig child in buildingConfig)
  //      {
		//	Debug.Log(child.buildingInfo.id);
  //      }

	}

    // Update is called once per frame
    private void Update()
    {
        
    }

	public void OnPointerClick(PointerEventData eventData)
	{
		Show(isShow);
	}


	public void OnSelect(BaseEventData eventData)
	{

	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		MouseMgr.SetCursor(1);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		MouseMgr.SetCursor(0);
	}

	private void Show(bool show = false)
    {
		isShow = !show ? true : false;
		statusObj.sprite = show ? showImg : hideImg;
		accordionListObj.SetActive(show);
	}
}
