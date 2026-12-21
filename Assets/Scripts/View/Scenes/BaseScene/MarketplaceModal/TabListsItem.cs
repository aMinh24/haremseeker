using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TabListsItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{

    [SerializeField] public Sprite activeImg;
    [SerializeField] public Sprite defaultImg;

    [SerializeField] public Sprite iconActiveImg;
    [SerializeField] public Sprite iconDefaultImg;

    [SerializeField] public Image bgImg;
    [SerializeField] public Image iconImg;

    [SerializeField] public TextMeshProUGUI textMP;

    [SerializeField] public TabLists tabLists;

    private Color activeColor = new Color(0.9529412f, 0.8235295f, 0.5568628f);
    private Color defaultColor = new Color(0.9529412f, 0.8235295f, 0.5568628f);


    private bool _isSelect = false;
    public bool isSelect
    {
        get { return _isSelect; }
        set
        {
            _isSelect = value;
            bgImg.sprite = !value ? defaultImg : activeImg;
            iconImg.sprite = !value ? iconDefaultImg : iconActiveImg;
            textMP.color = !value ? defaultColor : activeColor;

        
        }
    }


    // Start is called before the first frame update
    private void Start()
    {
        //AudioListener.volume = 0f;
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        tabLists.OnTabSelected(this);
        SoundManager.Instance.PlaySfx(SfxClips.Click);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tabLists.selectedTab == this) return;
        bgImg.sprite = activeImg;
        iconImg.sprite = iconActiveImg;
        textMP.color = activeColor;
        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        if (isSelect) return;
        if (tabLists.selectedTab == this) return;
        bgImg.sprite = defaultImg;
        iconImg.sprite = iconDefaultImg;
        textMP.color = defaultColor;
        MouseMgr.SetCursor(0);
    }
}
