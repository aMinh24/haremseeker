using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using Spine.Unity;
using System.Collections.Generic;

public class MysteriousUnitRewardModal : MonoBehaviour
{
    public TextMeshProUGUI titleText;
    public GameObject OpenCardFx;
    public SkeletonAnimation skeleton;
    public SkeletonAnimation eggSkeleton;
    public SkeletonAnimation defaultEgg;
    public SkeletonAnimation mysteriousEgg;
    public Canvas UICanvas;
    public Action onClaimed = null;
    public bool _isClaimed = false;

    public Button claimBtn;

    private Dictionary<ElementType, string> eggSkinByElements = new Dictionary<ElementType, string> {
        {ElementType.Earth, "EggTho"},
        {ElementType.Wind, "EggPhong"},
        {ElementType.Water, "EggThuy"},
        {ElementType.Fire, "EggHoa"},
    };
    public List<GameObject> particleByElements = new List<GameObject>();
    public SpriteRenderer modalBg;
    public List<Sprite> modalBackgrounds = new List<Sprite>();
    public Image element;
    public List<GameObject> elements = new List<GameObject>();
    // >>>>>> 
    private SpineAnimator _sa = null;
      private void Awake()
    {
        
        var btnImage = claimBtn.GetComponent<Image>();

        btnImage.color = new Color(btnImage.color.r, btnImage.color.r, btnImage.color.b, 0);
        claimBtn.interactable = false;
        OpenCardFx.SetActive(false);
        
        titleText.color = new Color(titleText.color.r, titleText.color.g, titleText.color.b, 0);

        titleText.gameObject.SetActive(false);

    }

      private void Start()
      {
          StartCoroutine(PlaySFX());
      }

      private IEnumerator PlaySFX()
      {
           yield return new WaitForSeconds(0.15f);
          SoundManager.Instance.PlaySfx(SfxClips.MoTrung);
      }

      public IEnumerator Run(UnitConfig config, bool isRandom) {
        UICanvas.sortingLayerName = "Subscene";

        if (isRandom)
        {
            mysteriousEgg.gameObject.SetActive(true);
            eggSkeleton = mysteriousEgg;
        }
        else
        {
            defaultEgg.gameObject.SetActive(true);
            eggSkeleton = defaultEgg;
            
            eggSkeleton.initialSkinName = eggSkinByElements[config.unitInfo.element];
        }
        
        eggSkeleton.Initialize(true);

        // Get particle by elemental
        GameObject particleGO = null;
        GameObject currentParticleGO = null;
        if (config.unitInfo.element != ElementType.None)  {
            modalBg.sprite = modalBackgrounds[(int) config.unitInfo.element -1];
            
            elements[(int) config.unitInfo.element -1].gameObject.SetActive(true);
            Logger.Info("modalBackgrounds",modalBackgrounds[(int) config.unitInfo.element -1].name);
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

        // StartCoroutine(Common.ShakeCamera(2.5f));

        var btnImage = claimBtn.GetComponent<Image>();
        titleText.gameObject.SetActive(true);

        yield return new WaitForSeconds(3f);
        titleText.text = config.unitInfo.LocaleDisplayData.name;
        StartCoroutine(IE_FadeIn(btnImage,1));
        StartCoroutine(IE_TextFadeIn(titleText,1));
        yield return new WaitForSeconds(1f);
        claimBtn.interactable = true;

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
    public void Claim() {
        Logger.Info("Claimed");
        claimBtn.gameObject.SetActive(false);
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


        _sa = new SpineAnimator(skeleton);
        _sa.skeletonAnimation.skeletonDataAsset = asset;
        _sa.skeletonAnimation.AnimationState.TimeScale = 1f;
        // var animName = unitSA.skeletonAnimation.AnimationState.ToString();
        _sa.skeletonAnimation.AnimationState.SetAnimation(0, "idle", true);
        _sa.skeletonAnimation.Initialize(true);

        yield return new WaitForEndOfFrame();

        ResetColor();

        yield return new WaitForEndOfFrame();
    }

    private void ResetColor()
    {
        if (_sa == null) return;
        _sa.setMaterialFloat("_FillAlpha", 0);
        _sa.setMaterialColor("_FillColor", Color.white, false);
    }

    private IEnumerator IE_TextFadeIn(TextMeshProUGUI text, int duration = 1)
     {
        for (float i = 0; i <= duration; i += Time.deltaTime)
         {
             text.color = new Color(text.color.r, text.color.g, text.color.b, i);
             yield return null;
         }
     }

    private IEnumerator IE_FadeIn(Image img, int duration = 1)
     {
        for (float i = 0; i <= duration; i += Time.deltaTime)
         {
             img.color = new Color(1, 1, 1, i);
             yield return null;
         }
     }

    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }
}
