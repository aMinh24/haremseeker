using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class TabButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    public TabGroups tabGroups;
    
    public Image icon;
    public TextMeshProUGUI title;

    public void OnPointerClick(PointerEventData eventData)
    {
        tabGroups.OnTabSelected(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // tabGroups.OnTabEnter(this);
        // MouseMgr.SetCursor(1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // if (!eventData.fullyExited) return;
        // MouseMgr.SetCursor(0);
        // tabGroups.OnTabExit(this);
    }

    // Start is called before the first frame update
    // private void Start()
    // {
    //     tabGroups.Subscribe(this);
    // }

    public void SetSelectStatus(bool isSelected) {
        gameObject.SetActive(!isSelected);
        title.gameObject.SetActive(!isSelected);
        
        // icon.color  = new Color(1f ,1f, 1f, isSelected ? 1f : 0f); 
    }
}
