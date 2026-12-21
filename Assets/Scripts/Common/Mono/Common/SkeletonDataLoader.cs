using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;

public class SkeletonDataLoader: MonoBehaviour
{
    public string skeletonAddress;
    public string animationName;
    public bool animationLoop = true;

    private IEnumerator Start()
    {
        if(string.IsNullOrEmpty(skeletonAddress)) yield break;
        
        SkeletonDataAsset result = null;
        yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+skeletonAddress, null, null), (output) => result = output);

        var skeletonAnimation = GetComponent<SkeletonAnimation>();
        
        skeletonAnimation.skeletonDataAsset = result;
        skeletonAnimation.Initialize(true);
        
        var spineAnimator = new SpineAnimator(skeletonAnimation);
        spineAnimator.setupDefault(animationLoop, string.IsNullOrEmpty(animationName) ? null : animationName );
    }
}