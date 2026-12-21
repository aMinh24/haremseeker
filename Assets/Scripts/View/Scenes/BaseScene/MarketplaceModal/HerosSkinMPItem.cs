using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HerosSkinMPItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    [SerializeField] public TextMeshProUGUI nameTMP;
    [SerializeField] public TextMeshProUGUI idTMP;
    [SerializeField] public TextMeshProUGUI priceTMP;

    [SerializeField] public Image img;

    [SerializeField] private GameObject outlineObj;

    [SerializeField] private GameObject detailScrollViewPrefab;
    private Marketplace marketplace;

    private HerosSkinMPConfig _herosSkinMPConfig;
    public HerosSkinMPConfig herosSkinMPConfig
    {
        get { return _herosSkinMPConfig; }
        set
        {
            _herosSkinMPConfig = value;

            idTMP.text = value.herosSkinMPInfo.id;
            nameTMP.text = value.herosSkinMPInfo.name;
            priceTMP.text = value.herosSkinMPInfo.price.ToString();

            StartCoroutine(Common.loadSprite(value.herosSkinMPInfo.imgUri, loadedImage));
            float size = value.herosSkinMPInfo.size;
            img.transform.localScale = new Vector3(size, size, size);

            RectTransform rt = img.GetComponent<RectTransform>();
            Vector3 pos = rt.anchoredPosition;
            pos.x = value.herosSkinMPInfo.offset.x;
            pos.y = value.herosSkinMPInfo.offset.y;
            rt.anchoredPosition = pos;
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
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        Destroy(marketplace.scrollView);
        marketplace.scrollView = Instantiate(detailScrollViewPrefab);
        marketplace.scrollView.transform.SetParent(marketplace.transform.Find("MaskBG"));
        marketplace.scrollView.transform.localScale = new Vector3(1f, 1f, 1f);
        RectTransform rt = marketplace.scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        Transform viewPort = marketplace.scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        if (content == null) return;

        HeroSkinMPDetail detail = content.GetComponent<HeroSkinMPDetail>();
        if (detail == null) return;
        detail.herosSkinMPConfig = herosSkinMPConfig;

    }

    private void loadedImage(string image, string data, Sprite sprite)
    {
        img.gameObject.SetActive(true);
        img.sprite = sprite;
        img.color = Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!eventData.pointerEnter || this.gameObject == null) return;
        if (outlineObj == null) return;
        outlineObj.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        if (outlineObj == null) return;
        outlineObj.SetActive(false);
    }
}
