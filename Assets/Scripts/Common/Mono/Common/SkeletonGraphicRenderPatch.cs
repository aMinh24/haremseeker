using System;
using Spine.Unity;
using UnityEngine;

public class SkeletonGraphicRenderPatch: MonoBehaviour
{
    public Material skeletonMarketMaterial;

    public void Start()
    {
        FixSkeletonMaterial();
    }

    public void FixSkeletonMaterial()
    {
        var skeletonUnit = GetComponent<SkeletonGraphic>();
        skeletonUnit.material = skeletonMarketMaterial;
        skeletonUnit.transform.GetChild(0).GetComponent<SkeletonSubmeshGraphic>().material = skeletonMarketMaterial;
    }
}