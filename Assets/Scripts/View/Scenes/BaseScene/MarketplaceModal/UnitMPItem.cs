using System;
using System.Collections;
using System.Linq;
using Spine;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UnitMPItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
    [SerializeField] public TextMeshProUGUI nameTMP;
    [SerializeField] public TextMeshProUGUI idTMP;
    [SerializeField] public TextMeshProUGUI powerTMP;
    [SerializeField] public TextMeshProUGUI levelTMP;
    [SerializeField] public TextMeshProUGUI elementTMP;
    [SerializeField] public TextMeshProUGUI priceTMP;

    [SerializeField] private GameObject skeletonUnitPrefab;
    [SerializeField] public Transform unitSkeletonTrans;
    [SerializeField] private GameObject outlineObj;

    private TrackEntry _currentSpineEntry = null; 

    private SkeletonGraphic skeletonUnit;
    private SpineAnimator unitSA;
    private GameObject unitObj;
    private string animName = null;

    private bool mouseOver = false;

    [SerializeField] private GameObject unitDetailScrollViewPrefab;

    private Marketplace marketplace;

    [SerializeField] public GameObject loadingObj;

    private UnitMPConfig _unitMPConfig;
    public UnitMPConfig unitMPConfig
    {
        get { return _unitMPConfig; }
        set
        {
            _unitMPConfig = value;

            UnitInfo unit = Common.unitInfoData.unitEnemyTroop.Where(x => x.id == value.unitMPInfo.unitId).First();

            if (unit == null) return;
            idTMP.text = value.unitMPInfo.id;
            nameTMP.text = unit.LocaleDisplayData.name;
            powerTMP.text = value.unitMPInfo.power.ToString();
            levelTMP.text = value.unitMPInfo.level.ToString();
            //elementTMP.text = value.unitMPInfo.info.element;
            priceTMP.text = value.unitMPInfo.price.ToString();

            switch(unit.element)
            {
                case ElementType.Earth:
                    elementTMP.text = "Terra"; 
                    break;
                case ElementType.Water:
                    elementTMP.text = "Aqua"; 
                    break;
                case ElementType.Fire:
                    elementTMP.text = "Ignis"; 
                    break;
                case ElementType.Wind:
                    elementTMP.text = "Acer"; 
                    break;
            }

            SkeletonLoaded(unit);
        }
    }

    // Start is called before the first frame update
    private void Start()
    {
        Transform canvas = transform.root;
        Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
        if (marketTrans == null) return;
        marketplace = marketTrans.GetComponent<Marketplace>();

        RectTransform rt = GetComponent<RectTransform>();
    }

    // Update is called once per frame
    private void Update()
    {
        if (skeletonUnit == null) return;
        //if (!mouseOver) return;
    }

    private void SkeletonLoaded(UnitInfo unitMPInfo)
    {
        StartCoroutine(Common.loadSkeleton(unitMPInfo.skeletonAssetUri, OnSkeletonLoaded));
    }

    private void OnSkeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
    {
        StartCoroutine(IE_LoadSkeleton(skeletonDataAsset));
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
    {
        yield return new WaitForEndOfFrame();
        unitObj = Instantiate(skeletonUnitPrefab, unitSkeletonTrans);
        unitObj.transform.localScale = new Vector3(1f, 1f, 1f);
        RectTransform unitRT = unitObj.GetComponent<RectTransform>();
        unitRT.anchoredPosition = new Vector3(0f, -100f, 0f);

        skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();

        unitSA = new SpineAnimator(asset, this.transform, true);
        unitSA.setSkin(0);
        unitSA.Reload();

        skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;

        // var renderPatch = unitObj.GetComponent<SkeletonGraphicRenderPatch>();
        // renderPatch.FixSkeletonMaterial();
        //
        
        
        
        SetSpineState(false);
        // skeletonUnit.freeze = true;

        loadingObj.SetActive(false);
    }

    private void SetSpineState(bool isAnimating) {
        if (_currentSpineEntry == null) {
            _currentSpineEntry = skeletonUnit.AnimationState.SetAnimation(0, "idle", true);
        }

        if (isAnimating) {
            _currentSpineEntry.TimeScale = 1;
            return;
        }
        _currentSpineEntry.TimeScale = 0f;
    }

    public void DetailRenderer()
    {
        Destroy(marketplace.scrollView);
        marketplace.scrollView = Instantiate(unitDetailScrollViewPrefab);
        marketplace.scrollView.transform.SetParent(marketplace.transform.Find("MaskBG"));
        marketplace.scrollView.transform.localScale = new Vector3(1f, 1f, 1f);
        RectTransform rt = marketplace.scrollView.transform.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

        Transform viewPort = marketplace.scrollView.transform.Find("Viewport");
        Transform content = viewPort.Find("Content");

        if (content == null) return;

        UnitMPDetail detail = content.GetComponent<UnitMPDetail>();
        if (detail == null) return;
        detail.unitMPConfig = unitMPConfig;

    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        if (marketplace == null) return;
        DetailRenderer();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!eventData.pointerEnter || this.gameObject == null) return;
        mouseOver = true;
        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);

        if (skeletonUnit == null) return;
        SetSpineState(true);
        // skeletonUnit.freeze = false;
        if (outlineObj == null) return;
        outlineObj.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        mouseOver = false;
        MouseMgr.SetCursor(0);

        if (skeletonUnit == null) return;
        SetSpineState(false);


        if (outlineObj == null) return;
        outlineObj.SetActive(false);
    }

}
