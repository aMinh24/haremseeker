using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;

public class EggHatchSpine : MonoBehaviour
{
    public SkeletonAnimation skeletonAnimation;

    public ParticleSystem HatchFx;

    private readonly List<string> EggSkinList = new List<string>(5){
        "","EggTho","EggThuy","EggHoa","EggPhong"
    };

    private string _currentEggName;

    public SkeletonAnimation normalEgg;
    public SkeletonAnimation mysteryEgg;

    public Transform mainTrans;
    
    private void Awake()
    {
        DeviceScale();
    } 
    
    private void DeviceScale()
    {

        var FxScale = new Vector3(0f,0f,0f);
        // var mainScale = new Vector3(0f,0f,0f);
        var mainPosition = new Vector3(0f,0f,0f);
        var FxPosition = new Vector3(0f, 0f, 0f);

        if (
            Common.IsTablet
        )
        {
            // mainScale = new Vector3(240f,240f,240f);
            FxScale = new Vector3(0.86f,0.86f,0.86f);
            FxPosition = new Vector3(0f, -0.3f, 0f);

            mainPosition = new Vector3(0f,80f,0f);
        }
        else
        {
            // mainScale = new Vector3(180f,180f,180f);
            FxScale = new Vector3(0.86f,0.86f,0.86f);
            FxPosition = new Vector3(0f, -0.3f, 0f);

            mainPosition = new Vector3(0f,0f,0f);
        }
        
        // mainTrans.localScale = mainScale;
        mainTrans.localPosition = mainPosition;

        HatchFx.GetComponent<Transform>().localScale = FxScale;
        HatchFx.GetComponent<Transform>().localPosition = FxPosition;

    }
    
    public void SetSkin(ElementType element,int renderLayer,string sortingLayer = null)
    {
        var eggSkinName = EggSkinList.ElementAt((int)element);
        _currentEggName = eggSkinName;

        if (_currentEggName == "")
        {
            mysteryEgg.gameObject.SetActive(true);
            skeletonAnimation = mysteryEgg;
        }
        else
        {
            normalEgg.gameObject.SetActive(true);
            skeletonAnimation = normalEgg;
        }

        skeletonAnimation.initialSkinName = _currentEggName;
        
        Common.setRenderLayer(gameObject,LayerMask.LayerToName(renderLayer));

        if (sortingLayer != null)
        {
            skeletonAnimation.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            // HatchFx.GetComponent<Renderer>().sortingLayerName = sortingLayer;

            Common.SetSortingLayer(HatchFx.gameObject,sortingLayer);
        }
    }

    public void SetAnimation()
    {
        var animationName = "idle";
        if (_currentEggName == "")
        {
            animationName = "animation";
        }

        skeletonAnimation.AnimationName = animationName;
    }

    public void SetHatchFx(bool isActive)
    {
        HatchFx.gameObject.SetActive(isActive);
    }
}
