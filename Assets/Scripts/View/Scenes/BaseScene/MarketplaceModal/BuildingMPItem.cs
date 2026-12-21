using System;
using System.Collections;
using System.Linq;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using AnimationState = Spine.AnimationState;
// These namespaces are for Spine classes.

public class BuildingMPItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{

    [SerializeField] public TextMeshProUGUI nameTMP;
    [SerializeField] public TextMeshProUGUI idTMP;
    [SerializeField] public TextMeshProUGUI mineralTMP;
    [SerializeField] public TextMeshProUGUI levelTMP;
    [SerializeField] public TextMeshProUGUI elementTMP;
    [SerializeField] public TextMeshProUGUI priceTMP;

    [SerializeField] private GameObject skeletonUnitPrefab;
    [SerializeField] public Transform unitSkeletonTrans;

    [SerializeField] private GameObject outlineObj;

    private Marketplace marketplace;


    private SkeletonGraphic skeletonGraphic;
    private SpineAnimator unitSA;
    private GameObject unitObj;
    private AnimationState animState;
    private string animName = "animation";

    private bool mouseOver = false;

    [SerializeField] private GameObject detailScrollViewPrefab;

    [SerializeField] public GameObject loadingObj;

    private BuildingInfo building;


    private BuildingMPConfig _buildingMPConfig;
    public BuildingMPConfig buildingMPConfig
    {
        get { return _buildingMPConfig; }
        set
        {
            _buildingMPConfig = value;

            building = Common.buildingInfoData.buildings.Where(x => x.id == value.buildingMPInfo.buildingId).First();


            nameTMP.text = building.name;
            idTMP.text = building.id;
            levelTMP.text = building.level.ToString();

            switch(building.element)
            {
                case 0:
                default:
                    elementTMP.text = "Aqua";
                    break;
            }

            priceTMP.text = value.buildingMPInfo.price.ToString();
            mineralTMP.text = building.classify.ToString();
            SkeletonLoaded(building);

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
        if (skeletonGraphic == null) return;
    }


    private void SkeletonLoaded(BuildingInfo buildingMPInfo)
    {
        StartCoroutine(Common.loadSkeleton(buildingMPInfo.skeletonAssetUri, skeletonLoaded));
    }

    private void skeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
    {
        //Debug.Log(skeletonDataAsset);
        StartCoroutine(IE_LoadSkeleton(skeletonDataAsset));
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
    {
        yield return new WaitForEndOfFrame();
        float size = building.size * 0.5f;
        Vector3 localScale = new Vector3(size, size, size);

        Material material = Resources.Load<Material>("Common/Spine/SkeletonGraphicDefault");
        skeletonGraphic = SkeletonGraphic.NewSkeletonGraphicGameObject(asset, unitSkeletonTrans, material);
        skeletonGraphic.name = skeletonGraphic.skeletonDataAsset.name;
        skeletonGraphic.material = material;
        skeletonGraphic.transform.SetAsLastSibling();
        skeletonGraphic.MatchRectTransformWithBounds();
        skeletonGraphic.raycastTarget = false;
        skeletonGraphic.Initialize(true);

        skeletonGraphic.allowMultipleCanvasRenderers = true;
        skeletonGraphic.transform.localScale = localScale;

        AnimationState stateData = new AnimationState(skeletonGraphic.skeletonDataAsset.GetAnimationStateData());
        RectTransform unitRT = skeletonGraphic.transform.GetComponent<RectTransform>();
        unitRT.anchoredPosition = new Vector3(0f, -60f, 0f);

        loadingObj.SetActive(false);
        yield return new WaitForEndOfFrame();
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

        BuildingMPDetail detail = content.GetComponent<BuildingMPDetail>();
        if (detail == null) return;
        detail.buildingMPConfig = buildingMPConfig;

    }

    public void OnPointerClick(PointerEventData eventData)
    {
        //SoundManager.Instance.PlaySfx(SfxClips.Click);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!eventData.pointerEnter || this.gameObject == null) return;
        mouseOver = true;
        MouseMgr.SetCursor(1);
        SoundManager.Instance.PlaySfx(SfxClips.HoverMain);

        if (skeletonGraphic == null) return;
        skeletonGraphic.AnimationState.TimeScale = 1f;
        animName = "animation";
        skeletonGraphic.AnimationState.SetAnimation(0, animName, true);
        if (outlineObj == null) return;
        outlineObj.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        mouseOver = false;
        MouseMgr.SetCursor(0);

        if (skeletonGraphic == null) return;
        skeletonGraphic.Clear();
        skeletonGraphic.Skeleton.SetToSetupPose();
        skeletonGraphic.AnimationState.TimeScale = 0f;
        if (outlineObj == null) return;
        outlineObj.SetActive(false);

    }
}
