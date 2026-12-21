using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

public class EggProductSpine : MonoBehaviour
{
    public SkeletonAnimation skeletonAnimation;
    
    public ParticleSystem Fx;
    public ParticleSystem FxComponent1;
    public ParticleSystem FxComponent2;
    public ParticleSystem FxComponent3;

    public Transform mainTrans;
    public Transform iconTrans;
    public Transform particle1Trans;
    public Transform particle2Trans;

    public void SetFx(bool isActive)
    {
        Fx.gameObject.SetActive(isActive);
    }

    public void SetLayer(int renderLayer,string sortingLayer = null)
    {
        Common.setRenderLayer(gameObject,LayerMask.LayerToName(renderLayer));

        if (sortingLayer != null)
        {
            skeletonAnimation.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            particle1Trans.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            particle2Trans.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            
            FxComponent1.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            FxComponent2.GetComponent<Renderer>().sortingLayerName = sortingLayer;
            FxComponent3.GetComponent<Renderer>().sortingLayerName = sortingLayer;
        }
    }

    public void SetScale(Vector3 iconScale, Vector3 outerScale, Vector3 innerScale){
        iconTrans.localScale = iconScale;
        particle1Trans.localScale = outerScale;
        particle2Trans.localScale = innerScale;
    }

    private void Awake()
    {
        DeviceScale();
    }
    
    private void DeviceScale()
    {
    
        var mainScale = new Vector3(0f,0f,0f);
        var mainPosition = new Vector3(0f,0f,0f);
        var iconScale = new Vector3(0f,0f,0f);
        var particle1Scale = new Vector3(0f,0f,0f);
        var particle2Scale = new Vector3(0f,0f,0f);
        
        var FxScale = new Vector3(0f,0f,0f);
        var FxPosition = new Vector3(0f,0f,0f);
        
        if (
            Common.IsTablet
        )
        {
            mainScale = new Vector3(0f,0f,0f);
            mainPosition = new Vector3(0f,100f,0f);
    
            iconScale = new Vector3(1.32f,1.32f,1.32f);
            particle1Scale = new Vector3(0.3f,0.3f,0.3f);
            particle2Scale = new Vector3(0.29f,0.29f,0.29f);
            
            FxScale = new Vector3(4.2f, 4.2f, 4.2f);
            FxPosition = new Vector3(0f, -1.55f, 0f);
        }
        else
        {
            mainScale = new Vector3(0f,0f,0f);
            mainPosition = new Vector3(0f,80f,0f);
    
            iconScale = new Vector3(1.25f,1.25f,1.25f);
            particle1Scale = new Vector3(0.41f,0.41f,0.41f);
            particle2Scale = new Vector3(0.4f,0.4f,0.4f);
            
            FxScale = new Vector3(4.65f, 4.65f, 4.65f);
            FxPosition = new Vector3(0f, -1.37f, 0f);
        }
        
        // mainTrans.localScale = mainScale;
        mainTrans.localPosition = mainPosition;
        
        iconTrans.localScale = iconScale;
        particle1Trans.localScale = particle1Scale;
        particle2Trans.localScale = particle2Scale;
        
        Fx.GetComponent<Transform>().localScale = FxScale;
        Fx.GetComponent<Transform>().localPosition = FxPosition;
    }
}
