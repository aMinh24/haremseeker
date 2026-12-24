using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class ObtainableBuildingPopupController : MonoBehaviour
{
    public TextMeshProUGUI title;
    
    public Button claimBtn1;
    public Button claimBtn2;
    public Action OnClaim1;
    public Action OnClaim2;
    public bool canClaim2
    {
        set
        {
            claimBtn2.gameObject.SetActive(value);
            claimBtn2Disabled.gameObject.SetActive(value);
        }
    }
    
    public Transform starTF;
    public GameObject star;

    public Image buildingImage;
    
    public Image elementImage;
    public ParticleSystem selectedElement; 
    
    public List<ParticleSystem> ElementParticleSystems = new List<ParticleSystem>() { };

    public TextMeshProUGUI name;
    
    [Header("Layers")] 
    public Canvas ModalCanvas;
    public SortingGroup GachaBuildingCanvas;
    [Header("Animation")] 
    public SkeletonAnimation skeletonAnimation;

    public Button claimBtn1Disabled;
    public Button claimBtn2Disabled;
    
    public void Awake()
    {
        
        InitAnimation();
    }

    private void Start()
    {
        InitCanvas();
    }

    private void InitCanvas()
    {
        ModalCanvas.overrideSorting = true;
        ModalCanvas.sortingLayerName = "Modals";

        int orderIndex = 20;
        TryGetComponent(out Canvas mainCanvas);
        if (mainCanvas != null)
        {
            orderIndex = mainCanvas.sortingOrder;
        }
        ModalCanvas.sortingOrder = orderIndex;
        GachaBuildingCanvas.sortingOrder = orderIndex;
    }

    private void InitAnimation()
    {
        InitButton(claimBtn1);
        InitButton(claimBtn2);

        Common.setObjOpacity(name.gameObject,0);
        Common.setObjOpacity(star.gameObject,0);

        InitElement();
    }
    private void InitButton(Button button)
    {
        var btnImage = button.GetComponent<Image>();

        Common.setObjOpacity(btnImage.gameObject,0);
        // btnImage.color = new Color(btnImage.color.r,btnImage.color.g,btnImage.color.b,0);
        button.interactable = false;
    }

    private void InitElement()
    {
        // elementImage.color = new Color(elementImage.color.r, elementImage.color.g, elementImage.color.b, 0f);
        Common.setObjOpacity(elementImage.gameObject, 0);
    }
    
    public void Render(RpcResource buildingData)
    {
        var property = JsonConvert.DeserializeObject<BuildingProperty>(buildingData.Properties);
        
        // Star
        foreach (var i in Enumerable.Range(0,buildingData.Rarity))
        {
            var starObj = Instantiate(star,starTF);
            starObj.SetActive(true);
        }
        
        // Spine
        var config = Common.GetBuildingConfig(buildingData.ResourceId);
        if (config != null)
        {
            StartCoroutine(Common.loadSkeleton(
                config.skeletonAssetUri,
                (asset, data, skeletonDataAsset) =>
                {
                    StartCoroutine(IE_LoadSkeleton(skeletonDataAsset, buildingData.ResourceId));
                }));
        }
        
        // Element
        if (property.element != 0)
        {
            selectedElement = ElementParticleSystems.ElementAt(property.element - 1);
            selectedElement.gameObject.SetActive(true);
        }
        
        name.text = Common.GetBuildingName(buildingData.ResourceId);

        StartCoroutine(IE_RunAnimation());

    }

    private IEnumerator IE_RunAnimation()
    {
        SoundManager.Instance.PlaySfx(SfxClips.MoRune);
        yield return new WaitForSeconds(0.75f);
        
      
        
        StartCoroutine(IE_RunStarAnimation());
        
        StartCoroutine(IE_TextFadeIn(name,1));
        StartCoroutine(IE_RunElementAnimation());
        
        StartCoroutine(IE_FadeIn(claimBtn1.GetComponent<Image>(),1));
        
        yield return new WaitForSeconds(0.75f);
        claimBtn1.interactable = true;

        yield return null;
    }

    private IEnumerator IE_RunStarAnimation()
    {
        foreach (Transform child in starTF)
        {
            child.GetComponent<Image>().DOColor(new Color(
                child.GetComponent<Image>().color.r, child.GetComponent<Image>().color.g,
                child.GetComponent<Image>().color.b, 1f
            ), 0.15f);
            
            yield return new WaitForSeconds(0.15f);
        }
    }

    private IEnumerator IE_RunElementAnimation()
    {
        elementImage.GetComponent<Image>().DOColor(new Color(
            elementImage.color.r, elementImage.color.g,
            elementImage.color.b, 1f
        ), 1f);

        StartCoroutine(IE_FadeIn(elementImage, 1));
        
        yield return null;
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, string buildingId)
    {
        yield return new WaitForEndOfFrame();

        var sa = new SpineAnimator(skeletonAnimation);
        sa.skeletonAnimation.skeletonDataAsset = asset;
        sa.skeletonAnimation.AnimationState.TimeScale = 1f;
        sa.skeletonAnimation.AnimationState.SetAnimation(0, "animation", true);
        sa.skeletonAnimation.Initialize(true);
        
        //adjust style
        switch (buildingId)
        {
            case "BD-02":
                var trans = skeletonAnimation.GetComponent<Transform>();
                trans.localPosition = new Vector3(trans.localPosition.x,-1.24f,trans.localPosition.z);
                break;
        }

        yield return new WaitForEndOfFrame();

        yield return new WaitForEndOfFrame();
    }

    public void Claim1()
    {
        OnClaim1?.Invoke();
        ModalController.Instance.CloseModal(this.gameObject);
    }
    public void Claim2()
    {
        OnClaim2?.Invoke();
        ModalController.Instance.CloseModal(gameObject);
    }
    
    private IEnumerator IE_TextFadeIn(TextMeshProUGUI text, int duration = 1)
    {
        for (float i = 0; i <= duration; i += Time.deltaTime)
        {
            // text.color = new Color(text.color.r, text.color.g, text.color.b, i);
            Common.setObjOpacity(text.gameObject,i);
            yield return null;
        }
    }

    private IEnumerator IE_FadeIn(Image img, int duration = 1)
    {
        for (float i = 0; i <= duration; i += Time.deltaTime)
        {
            // img.color = new Color(1, 1, 1, i);
            Common.setObjOpacity(img.gameObject,i);

            yield return null;
        }
    }
}
