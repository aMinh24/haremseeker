using System.Collections;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HeroSkinMPDetail : MonoBehaviour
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
            descTMP.text = value.herosSkinMPInfo.desc;

            priceTMP.text = value.herosSkinMPInfo.price.ToString();

            StartCoroutine(Common.loadSprite(value.herosSkinMPInfo.imgUri, loadedImage));

            for (int i = 0; i < value.herosSkinMPInfo.histories.Count; i++)
            {
                string historyId = value.herosSkinMPInfo.histories[i];
                HistoryInfo history = Common.marketplaceInfoData.histories.Where(x => x.id == historyId).First();
                HistoryRenderer(history);
            }

            float size = value.herosSkinMPInfo.size * 2.5f;
            img.transform.localScale = new Vector3(size, size, size);

            for (int i = 0; i < value.herosSkinMPInfo.items.Count; i++)
            {
                GameObject obj = Instantiate(detailItemPrefab);
                obj.transform.SetParent(detailItemTrans);
                obj.transform.localScale = new Vector3(1f, 1f, 1f);

                DetailItem detail = obj.transform.GetComponent<DetailItem>();
                //detail.nameText.text = value.herosSkinMPInfo.items[i].name;
                detail.nameText.gameObject.SetActive(false);
                detail.imgUri = value.herosSkinMPInfo.items[i].imgUri;

                float deaultSize = 0.2f;
                detail.size = deaultSize;
            }

            RectTransform rt = img.GetComponent<RectTransform>();
            Vector3 pos = rt.anchoredPosition;
            pos.x = value.herosSkinMPInfo.offset.x;
            pos.y = value.herosSkinMPInfo.offset.y;
            rt.anchoredPosition = pos;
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

    // Update is called once per frame
    private void Update()
    {
        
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
