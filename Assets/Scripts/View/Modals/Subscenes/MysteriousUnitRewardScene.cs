using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using Spine.Unity;
using System.Collections.Generic;
using EditorCools;

public class MysteriousUnitRewardScene : MonoBehaviour {
    public TextMeshProUGUI titleText;
    public Button claimBtn;
    public GameObject OpenCardFx;
    public SkeletonAnimation skeleton;
    public SkeletonAnimation eggSkeleton;
    public Canvas UICanvas;
    public List<SkeletonAnimation> skullSkeletons;
    public Action onClaimed = null;
    public bool _isClaimed = false;
    [Button]
    private void StartCounting() {
        skullSkeletons.ForEach(item => {
            item.gameObject.SetActive(false);
        });
        StartCoroutine(CountSkull(3, false));
    }

    private Dictionary<ElementType, string> eggSkinByElements = new Dictionary<ElementType, string> {
        {ElementType.Earth, "EggTho"},
        {ElementType.Wind, "EggPhong"},
        {ElementType.Water, "EggThuy"},
        {ElementType.Fire, "EggHoa"},
    };
    public List<GameObject> particleByElements = new List<GameObject>();

    private void Awake() {
        claimBtn.gameObject.SetActive(false);
        OpenCardFx.SetActive(false);
        titleText.gameObject.SetActive(false);
        // skullSkeletons.ForEach(item => {
        //     item.AnimationName = "skull";
        //     item.timeScale = 0f;
        //     item.Initialize(true);
        //     item.gameObject.SetActive(false);
        // });
    }

    public IEnumerator Run(UnitConfig config) {
        UICanvas.sortingLayerName = "Subscene";
        // Logger.Info("Run", config.unitInfo.name);
        // Logger.Info("Run", config.unitInfo.element.ToString());
        // Logger.Info("Run", eggSkinByElements[config.unitInfo.element]);

        eggSkeleton.initialSkinName = eggSkinByElements[config.unitInfo.element];
        eggSkeleton.Initialize(true);

        // Get particle by elemental
        GameObject particleGO = null;
        GameObject currentParticleGO = null;
        if (config.unitInfo.element != ElementType.None)  {
            particleGO = particleByElements[(int) config.unitInfo.element -1];
        }

        StartCoroutine(Common.loadSkeleton(
        config.unitInfo.skeletonAssetUri,
        (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset))));

        OpenCardFx.SetActive(true);
        if (particleGO != null) {
            currentParticleGO = Instantiate(particleGO);
        }

        // yield return new WaitForSeconds(0.8f);

        StartCoroutine(Common.ShakeCamera(2.5f));

        Logger.Info("UI toggle up");

        yield return new WaitForSeconds(4f);
        titleText.gameObject.SetActive(true);
        claimBtn.gameObject.SetActive(true);
        // StartCoroutine(CountSkull(3));

        yield return new WaitUntil(() => {
            return _isClaimed == true;
        });

        // while (!_isClaimed)
        // {
        //     Logger.Info(_isClaimed.ToString());
        //     yield return null;
        // }

        Logger.Info("Cleaning up");
        Destroy(currentParticleGO);
        onClaimed?.Invoke();
    }
    public IEnumerator CountSkull(int n, bool show = true) {
        yield return new WaitForEndOfFrame(); 

        var MAX_SKULL = skullSkeletons.Count;
        var DELAY_BETWEEN_SKULL=0.1f;
        var ACTIVE_SKULL_ANIMATION_NAME="skullGlow";
        for (var index=0; index<n; index++) {
            skullSkeletons[index].AnimationName = ACTIVE_SKULL_ANIMATION_NAME;
            skullSkeletons[index].Initialize(true);
            // skullSkeletons[index].Update(0);
            // skullSkeletons[index].LateUpdate();
            skullSkeletons[index].gameObject.SetActive(true);
        }
        for (var index=n; index<MAX_SKULL; index++) {
            skullSkeletons[index].gameObject.SetActive(true);
        }

        for (var index=0; index<MAX_SKULL; index++) {
            skullSkeletons[index].skeleton.SetToSetupPose();
            yield return new WaitForEndOfFrame();
            skullSkeletons[index].timeScale = 1f;
            yield return new WaitForSeconds(DELAY_BETWEEN_SKULL);
        }
    }
    public void Claim() {
        Logger.Info("Claimed");
        // claimBtn.gameObject.SetActive(false);
        OpenCardFx.SetActive(false);
        _isClaimed = true;
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
    {
        yield return new WaitForEndOfFrame();
        // var unitSA = new SpineAnimator(asset, this.transform);
        // unitSA.SetAnimation("idle");
        // unitSA.setSkin(0);
        // unitSA.reload();

        skeleton.skeletonDataAsset = asset;
        skeleton.AnimationState.TimeScale = 1f;
        // var animName = unitSA.skeletonAnimation.AnimationState.ToString();
        skeleton.AnimationState.SetAnimation(0, "idle", true);
        skeleton.Initialize(true);
        yield return new WaitForEndOfFrame();
    }
}