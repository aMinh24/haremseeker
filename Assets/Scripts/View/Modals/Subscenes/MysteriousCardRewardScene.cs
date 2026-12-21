using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;

public class MysteriousCardRewardScene : MonoBehaviour {
    public TextMeshProUGUI titleText;
    public Button claimBtn;
    public GameObject OpenCardFx;
    public SpriteRenderer CardBgSpriteRenderer;
    public SpriteRenderer CardSpriteRenderer;
    public TextMeshProUGUI rune1Text;
    public TextMeshProUGUI rune2Text;
    public SpriteRenderer rune1Img;
    public SpriteRenderer rune2Img;
    public Canvas UICanvas;
    public Canvas CardUICanvas;
    public SkeletonAnimation runeHolderSpine;
    public SkeletonAnimation runeGlowVfx;
    [Header("Skull")]
    public List<GameObject> skullGOs;
    public SkeletonDataAsset skullGlow;
    public SkeletonDataAsset skull;

    public Action onClaimed = null;
    public bool _isClaimed = false;

    private Canvas _canvas;

    private void Awake() {
        // claimBtn.gameObject.SetActive(false);
        claimBtn.interactable = false;
        
        OpenCardFx.SetActive(false);
        titleText.gameObject.SetActive(true);

        TryGetComponent(out _canvas);
    }

    private void Start() {
        SoundManager.Instance.PlaySfx(SfxClips.MoRune);
        
        // skullSkeletons.ForEach(item => {
        //     item.AnimationName = "skull";
        //     item.timeScale = 0f;
        //     item.Initialize(true);
        //     item.gameObject.SetActive(false);
        // });
    }

    public IEnumerator Run(CardInfo card)
    {
        rune1Text.text = null;
        rune2Text.text = null;
        CardBgSpriteRenderer.sortingLayerName = _canvas.sortingLayerName;
        CardBgSpriteRenderer.sortingOrder = _canvas.sortingOrder + 2;

        CardSpriteRenderer.sortingLayerName = _canvas.sortingLayerName;
        CardSpriteRenderer.sortingOrder = _canvas.sortingOrder + 2;
            
        UICanvas.sortingLayerName = CardUICanvas.sortingLayerName =  _canvas.sortingLayerName;
        CardUICanvas.sortingOrder =  _canvas.sortingOrder + 2;
        RenderCardIcon(card.unitShard.icon);
        RenderCardIcon(card.terrainShard.icon);


        OpenCardFx.SetActive(true);

        StartCoroutine(Common.ShakeCamera(0.7f, customCamera: ModalController.Instance?.ModalViewingCamera));
           
        var btnImage = claimBtn.GetComponent<Image>();
        

        
        yield return new WaitForSeconds(1.2f);

        rune1Text.text = card.unitShard.LocaleDisplayData.name;
        rune2Text.text = card.terrainShard.LocaleDisplayData.name;

        claimBtn.gameObject.SetActive(true);
        StartCoroutine(IE_FadeIn(btnImage,2));

        yield return new WaitForSeconds(0.2f);
        // titleText.gameObject.SetActive(true);
        // claimBtn.gameObject.SetActive(true);



        StartCoroutine(CountSkull(card.cardLoad));
        claimBtn.interactable = true;
        
        yield return new WaitUntil(() => {
            return _isClaimed == true;
        });
        

        Logger.Info("Cleaning up");
        onClaimed?.Invoke();
    }
    public void Claim() {
        Logger.Info("Claimed");

        // claimBtn.gameObject.SetActive(false);
        // titleText.gameObject.SetActive(false);
        
        OpenCardFx.SetActive(false);
        _isClaimed = true;

        // Tutorial
        // Common.gameConfig.Tutorial.Do("NV2_2");

    }
    public void RenderCardIcon(string path) {
        StartCoroutine(Common.loadSprite(path, LoadedImage));
    }
    private void LoadedImage(string image, string data, Sprite sprite)
	{
		if (image.Contains("/Terrain"))
		{
			rune2Img.sprite = sprite;
            rune2Img.sortingOrder = _canvas.sortingOrder + 5;
			// SetImage(terrainCoverImage, sprite);
		}
		else
		{
            rune1Img.sprite = sprite;
            rune1Img.sortingOrder = _canvas.sortingOrder + 5;
			// SetImage(unitCoverImage, sprite);
		}

        runeHolderSpine.gameObject.GetComponent<MeshRenderer>().sortingOrder = _canvas.sortingOrder + 6;
        runeGlowVfx.gameObject.GetComponent<MeshRenderer>().sortingOrder = _canvas.sortingOrder + 7;

	}
    public IEnumerator CountSkull(int n, bool show = true) {
        yield return new WaitForEndOfFrame(); 

        var DELAY_BETWEEN_SKULL = 0.1f;

        var MAX_SKULL = skullGOs.Count;
        for (var index=0; index<n; index++) {
            var skullSA = new SpineAnimator(skullGlow, skullGOs[index].transform);
            skullSA.SetAnimation(0, false);
            // skullSA.setRenderLayer("NoFocusCamera");
            skullSA.setRenderLayer("Modal");
            skullSA.SetLayerSortingOrder(_canvas.sortingLayerName, _canvas.sortingOrder + 1);
            skullSA.Reload();
            // skullSkeletons[index].AnimationName = ACTIVE_SKULL_ANIMATION_NAME;
            // skullSkeletons[index].Initialize(true);
            // skullSkeletons[index].Update(0);
            // skullSkeletons[index].LateUpdate();
            skullGOs[index].SetActive(true);

            yield return new WaitForSeconds(DELAY_BETWEEN_SKULL);
        }
        for (var index=n; index<MAX_SKULL; index++) {
            var skullSA = new SpineAnimator(skull, skullGOs[index].transform);
            skullSA.SetAnimation(0, false);
            // skullSA.setRenderLayer("NoFocusCamera");
            skullSA.setRenderLayer("Modal");
            skullSA.SetLayerSortingOrder(_canvas.sortingLayerName, _canvas.sortingOrder + 1);
            skullSA.Reload();
            skullGOs[index].SetActive(true);

            yield return new WaitForSeconds(DELAY_BETWEEN_SKULL);
        }

        // for (var index=0; index<MAX_SKULL; index++) {
        //     skullSkeletons[index].skeleton.SetToSetupPose();
        //     yield return new WaitForEndOfFrame();
        //     skullSkeletons[index].timeScale = 1f;
        //     yield return new WaitForSeconds(DELAY_BETWEEN_SKULL);
        // }
        
    }

    private IEnumerator IE_FadeIn(Image img, int duration = 1)
    {
        for (float i = 0; i <= duration; i += Time.deltaTime)
        {
            img.color = new Color(1, 1, 1, i);
            yield return null;
        }
    }
}