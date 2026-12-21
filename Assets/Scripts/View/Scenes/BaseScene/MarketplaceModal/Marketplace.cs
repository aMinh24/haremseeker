using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Marketplace : MonoBehaviour
{
    [SerializeField] private GameObject unitMPPrefab;
    [SerializeField] private GameObject runeMPPrefab;
    [SerializeField] private GameObject buildingMPPrefab;
    [SerializeField] private GameObject herosSkinMPPrefab;

    [SerializeField] private GameObject unitMPScrollViewPrefab;
    [SerializeField] private GameObject runeMPScrollViewPrefab;
    [SerializeField] private GameObject officialStoreScrollViewPrefab;

    [SerializeField] private Transform maskTrans;

    [SerializeField] private TabLists tabLists;
    [HideInInspector] public Transform contentView;
    [HideInInspector] public GameObject scrollView;

    // Start is called before the first frame update
    private void Start()
    {
        tabLists.marketplace = this;
        RenderUnits();
        //AudioListener.volume = 0f;
    }

    // Update is called once per frame
    private void Update()
    {
        
    }
    public void RenderUnits()
    {
        scrollView = Instantiate(unitMPScrollViewPrefab);
        scrollView.transform.SetParent(maskTrans);
        scrollView.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        RectTransform rt = scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        scrollView.name = "UnitScrollViewRenderer";

        Transform viewPort = scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        List<UnitMPConfig> items = Common.gameConfig.UnitMPs;

        if (items == null) return;
        foreach (UnitMPConfig child in items)
        {
            GameObject item = Instantiate(unitMPPrefab);
            item.transform.SetParent(content);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);

            UnitMPItem unitMPItem = item.GetComponent<UnitMPItem>();
            unitMPItem.unitMPConfig = child;
        }

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.SetLayoutVertical();
        fitter.verticalFit = ContentSizeFitter.FitMode.MinSize;
    }
 
    public void RenderRunes()
    {
        scrollView = Instantiate(runeMPScrollViewPrefab);
        scrollView.transform.SetParent(maskTrans);
        scrollView.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        RectTransform rt = scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        scrollView.name = "RuneScrollViewRenderer";

        Transform viewPort = scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        List<RuneMPConfig> items = Common.gameConfig.RuneMPs;

        if (items == null) return;
        foreach (RuneMPConfig child in items)
        {
            GameObject item = Instantiate(runeMPPrefab);
            item.transform.SetParent(content);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            RuneMPItem runeMPItem = item.GetComponent<RuneMPItem>();
            runeMPItem.runeMPConfig = child;
        }
    }


    public void RenderBuildings()
    {
        scrollView = Instantiate(unitMPScrollViewPrefab);
        scrollView.transform.SetParent(maskTrans);
        scrollView.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        RectTransform rt = scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        scrollView.name = "BuildingScrollViewRenderer";

        Transform viewPort = scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        List<BuildingMPConfig> items = Common.gameConfig.BuildingMPs;

        if (items == null) return;
        foreach (BuildingMPConfig child in items)
        {
            GameObject item = Instantiate(buildingMPPrefab);
            item.transform.SetParent(content);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            BuildingMPItem buildingMPItem = item.GetComponent<BuildingMPItem>();
            buildingMPItem.buildingMPConfig = child;
        }
    }


    public void RenderSkins()
    {
        scrollView = Instantiate(unitMPScrollViewPrefab);
        scrollView.transform.SetParent(maskTrans);
        scrollView.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        RectTransform rt = scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        scrollView.name = "HerosSkinScrollViewRenderer";

        Transform viewPort = scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        List<HerosSkinMPConfig> items = Common.gameConfig.HeroSkinMPs;

        if (items == null) return;
        foreach (HerosSkinMPConfig child in items)
        {
            GameObject item = Instantiate(herosSkinMPPrefab);
            item.transform.SetParent(content);
            float itemSize = 0.91211f;
            item.transform.localScale = new Vector3(itemSize, itemSize, itemSize);
            HerosSkinMPItem herosSkinMPItem = item.GetComponent<HerosSkinMPItem>();
            herosSkinMPItem.herosSkinMPConfig = child;
        }

    }


    public void RenderStore()
    {
        scrollView = Instantiate(officialStoreScrollViewPrefab);
        scrollView.transform.SetParent(maskTrans);
        scrollView.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        RectTransform rt = scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        scrollView.name = "OfficialStoreScrollViewRenderer";

        Transform viewPort = scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");
    }


    public void CloseModal()
    {
        // controllers.CloseModal();
        ModalController.Instance.CloseModal();
    }
    
}
