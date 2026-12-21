using System;
using System.Collections;
using System.Linq;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AnimationState = Spine.AnimationState;

public class BuildingMPDetail : MonoBehaviour
{
    [SerializeField] public TextMeshProUGUI nameTMP;
    [SerializeField] public TextMeshProUGUI idTMP;
    [SerializeField] public TextMeshProUGUI levelTMP;

    [SerializeField] public TextMeshProUGUI buildingDescTMP;

    [SerializeField] public Transform historiesTrans;
    [SerializeField] public GameObject historyPrefab;

    private Marketplace marketplace;

    private SkeletonGraphic skeletonGraphic;
    private SpineAnimator unitSA;
    private GameObject unitObj;
    private AnimationState animState;
    private string animName = "animation";

    [SerializeField] public Transform skeletonTrans;

    private BuildingInfo buildingInfo;

    private BuildingMPConfig _buildingMPConfig;
    public BuildingMPConfig buildingMPConfig
    {
        get { return _buildingMPConfig; }
        set
        {
            _buildingMPConfig = value;

            buildingInfo = Common.buildingInfoData.buildings.Where(x => x.id == value.buildingMPInfo.buildingId).First();


            idTMP.text = value.buildingMPInfo.id;
            nameTMP.text = buildingInfo.name;

            buildingDescTMP.text = buildingInfo.desc;

            for (int i = 0; i < value.buildingMPInfo.histories.Count; i++)
            {
                string historyId = value.buildingMPInfo.histories[i];
                HistoryInfo history = Common.marketplaceInfoData.histories.Where(x => x.id == historyId).First();
                HistoryRenderer(history);
            }

            SkeletonLoaded(buildingInfo);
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

        float size = buildingInfo.size * 0.7f;
        Vector3 localScale = new Vector3(size, size, size);

        Material material = Resources.Load<Material>("Common/Spine/SkeletonGraphicDefault");
        skeletonGraphic = SkeletonGraphic.NewSkeletonGraphicGameObject(asset, skeletonTrans, material);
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

        animName = "animation";
        skeletonGraphic.AnimationState.SetAnimation(0, animName, true);

        yield return new WaitForEndOfFrame();
    }

    private void HistoryRenderer(HistoryInfo history)
    {
        GameObject historyObj = Instantiate(historyPrefab);
        historyObj.transform.SetParent(historiesTrans);
        historyObj.transform.localScale = new Vector3(1f, 1f, 1f);

        HistoryMPItem gearDetail = historyObj.transform.GetComponent<HistoryMPItem>();
        gearDetail.history = history;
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
