using System.Collections;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EggMPDetail : MonoBehaviour
{
    [SerializeField] public TextMeshProUGUI nameTMP;
    [SerializeField] public TextMeshProUGUI idTMP;
    [SerializeField] public TextMeshProUGUI descTMP;
    [SerializeField] public TextMeshProUGUI priceTMP;

    [SerializeField] public Image img;

    [SerializeField] public Transform historiesTrans;
    [SerializeField] public GameObject historyPrefab;

    [SerializeField] public GameObject detailItemPrefab;
    [SerializeField] public Transform detailItemTrans;

    [SerializeField] private GameObject outlineObj;

    private Marketplace marketplace;

    private EggMPConfig _eggMPConfig;
    public EggMPConfig eggMPConfig
    {
        get { return _eggMPConfig; }
        set
        {
            _eggMPConfig = value;
            idTMP.text = value.eggMPInfo.id;
            nameTMP.text = value.eggMPInfo.name;
            descTMP.text = value.eggMPInfo.desc;

            priceTMP.text = value.eggMPInfo.price.ToString();
            StartCoroutine(Common.loadSprite(value.eggMPInfo.imgUri, loadedImage));

            for (int i = 0; i < value.eggMPInfo.histories.Count; i++)
            {
                string historyId = value.eggMPInfo.histories[i];
                HistoryInfo history = Common.marketplaceInfoData.histories.Where(x => x.id == historyId).First();
                HistoryRenderer(history);
            }

            for (int i = 0; i < value.eggMPInfo.items.Count; i++)
            {
                GameObject obj = Instantiate(detailItemPrefab);
                obj.transform.SetParent(detailItemTrans);
                obj.transform.localScale = new Vector3(1f, 1f, 1f);

                DetailItem detail = obj.transform.GetComponent<DetailItem>();
                detail.nameText.text = value.eggMPInfo.items[i].name;
                detail.imgUri = value.eggMPInfo.items[i].imgUri;
            }
        }
    }

    // Start is called before the first frame update
    private void Start()
    {

        Transform canvas = transform.root;
        Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
        if (marketTrans == null) return;
        marketplace = marketTrans.GetComponent<Marketplace>();

        RectTransform rt = marketplace.scrollView.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -500f, -1.590003f);

        StartCoroutine(IE_Anim(rt, true));

        ResetContentViewPos();

        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }



    private void ResetContentViewPos()
    {
        ContentSizeFitter fitter = GetComponent<ContentSizeFitter>();
        VerticalLayoutGroup vertical = gameObject.AddComponent<VerticalLayoutGroup>();

        if (fitter.verticalFit != ContentSizeFitter.FitMode.MinSize)
        {
            fitter.verticalFit = ContentSizeFitter.FitMode.MinSize;
            vertical.padding.bottom = 60;
        }
    }


    private void HistoryRenderer(HistoryInfo history)
    {
        GameObject historyObj = Instantiate(historyPrefab);
        historyObj.transform.SetParent(historiesTrans);
        historyObj.transform.localScale = new Vector3(1f, 1f, 1f);

        HistoryMPItem gearDetail = historyObj.transform.GetComponent<HistoryMPItem>();
        gearDetail.history = history;
    }


    private void loadedImage(string image, string data, Sprite sprite)
    {
        img.gameObject.SetActive(true);
        img.sprite = sprite;
        img.color = Color.white;
        img.SetNativeSize();
        float size = 0.32f;
        img.transform.localScale = new Vector3(size, size, size);

        UIOutline outline = outlineObj.transform.GetComponent<UIOutline>();
        if (outline == null) return;
        string color = eggMPConfig.eggMPInfo.color;
        string[] rgba = color.Substring(5, color.Length - 6).Split(", ");
        outline.color = new Color(
            float.Parse(rgba[0]),
            float.Parse(rgba[1]),
            float.Parse(rgba[2]),
            float.Parse(rgba[3])
        );

    }

    private IEnumerator IE_Anim(RectTransform rt, bool isOpen = false)
    {
        if (rt != null)
        {
            Vector3 offsetPos = rt.anchoredPosition;
            float rtPosY = -30f;
            offsetPos.y = rtPosY;
            Tween infoTween = rt.DOAnchorPos(offsetPos, 0.2f).SetEase(Ease.OutQuad);
            yield return infoTween.WaitForCompletion();

        }
    }
}
