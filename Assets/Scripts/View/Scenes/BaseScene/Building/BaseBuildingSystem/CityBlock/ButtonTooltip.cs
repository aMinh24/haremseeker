using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string buttonName = "Loading...";

    [SerializeField] private GameObject tooltipPrefab;

    private GameObject tooltip;

    private RectTransform rt;

    [SerializeField] public float posX = 60f;

    // Start is called before the first frame update
    private void Start()
    {
        rt = GetComponent<RectTransform>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip = Instantiate(tooltipPrefab);
        
        tooltip.transform.SetParent(transform);

        RectTransform tooltipRT = tooltip.transform.GetComponent<RectTransform>();

        if (!tooltipRT) return;

        tooltipRT.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        tooltip.transform.position = new Vector3(0f, 0f, 0f);

        Vector3 offsetPos = rt.anchoredPosition;
        offsetPos.x = 0f;
        offsetPos.y = rt.anchoredPosition.y + posX;

        tooltipRT.anchoredPosition = offsetPos;


        MainUITooltip mainUITooltip = tooltip.transform.GetComponent<MainUITooltip>();

        if (mainUITooltip)
        {
            mainUITooltip.buttonName = buttonName;
            mainUITooltip.isShow = true;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!tooltip) return;
        MainUITooltip mainUITooltip = tooltip.transform.GetComponent<MainUITooltip>();
        if (mainUITooltip)
        {
            mainUITooltip.buttonName = null;
            mainUITooltip.isShow = false;
        }

        Destroy(tooltip);
    }
}
