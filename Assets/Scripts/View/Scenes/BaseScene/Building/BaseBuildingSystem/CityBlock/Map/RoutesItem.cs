using UnityEngine;
using UnityEngine.EventSystems;

public class RoutesItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    private MapController mapController;
    private RoutesGroup routesGroup;

    [SerializeField] public GameObject outlineObj;

    public int itemNum = 0;

    private bool _isSelect = false;
    public bool isSelect
    {
        get { return _isSelect; }
        set
        {
            _isSelect = value;
            if (!mapController) return;
            EnableSelected(_isSelect);
        }
    }

    // Start is called before the first frame update
    private void Start()
    {
        mapController = transform.root.GetComponent<MapController>();
        routesGroup = transform.parent.GetComponent<RoutesGroup>();

    }

    // Update is called once per frame
    private void Update()
    {
   
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
      
        Toggle(isSelect);
        routesGroup.OnMouseClick(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = new Vector3(1f, 1f, 1f);
        MouseMgr.SetCursor(0);
        if (!eventData.fullyExited) return;
        
    }

    private void Toggle(bool select = false)
    {
        isSelect = !select;
       
        if (!mapController) return;
    }

    public void EnableSelected(bool status = false)
    {
        Vector3 defaultSize = new Vector3(1f, 1f, 1f);
        transform.localScale = defaultSize;
        outlineObj.SetActive(status);
        if (mapController && status)
        {
            mapController.SelectHeroModal(itemNum);
        }
    }

  
}
