using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ChestMPItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    [SerializeField] public TextMeshProUGUI nameTMP;

    [SerializeField] public Image img;

    [SerializeField] private GameObject detailScrollViewPrefab;

    [SerializeField] private GameObject outlineObj;
    [SerializeField] private GameObject outlineEffectObj;

    private Marketplace marketplace;

    private ChestMPConfig _chestMPConfig;
    public ChestMPConfig chestMPConfig
    {
        get { return _chestMPConfig; }
        set
        {
            _chestMPConfig = value;
            nameTMP.text = value.chestMPInfo.name;
            StartCoroutine(Common.loadSprite(value.chestMPInfo.imgUri, loadedImage));
        }
    }

    // Start is called before the first frame update
    private void Start()
    {
        Transform canvas = transform.root;
        Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
        if (marketTrans == null) return;
        marketplace = marketTrans.GetComponent<Marketplace>();
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void DetailRenderer()
    {
        Destroy(marketplace.scrollView);
        marketplace.scrollView = Instantiate(detailScrollViewPrefab);
        marketplace.scrollView.transform.SetParent(marketplace.transform.Find("MaskBG"));
        marketplace.scrollView.transform.localScale = new Vector3(1f, 1f, 1f);
        RectTransform rt = marketplace.scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        Transform viewPort = marketplace.scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        if (content == null) return;

        ChestMPDetail detail = content.GetComponent<ChestMPDetail>();
        if (detail == null) return;
        detail.chestMPConfig = chestMPConfig;

    }

    private void loadedImage(string image, string data, Sprite sprite)
    {
        img.gameObject.SetActive(true);
        img.sprite = sprite;
        img.color = Color.white;

        img.SetNativeSize();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        if (marketplace == null) return;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!eventData.pointerEnter || this.gameObject == null) return;

        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);


        if (outlineObj == null) return;
        outlineObj.SetActive(true);
        outlineEffectObj.SetActive(true);

        UIOutline outline = outlineObj.transform.GetComponent<UIOutline>();
        if (outline == null) return;
        string color = chestMPConfig.chestMPInfo.color;
        string[] rgba = color.Substring(5, color.Length - 6).Split(", ");
        outline.color = new Color(
            float.Parse(rgba[0]),
            float.Parse(rgba[1]),
            float.Parse(rgba[2]),
            float.Parse(rgba[3])
            );
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        MouseMgr.SetCursor(0);

        if (outlineObj == null) return;
        outlineObj.SetActive(false);
        outlineEffectObj.SetActive(false);

    }
}
