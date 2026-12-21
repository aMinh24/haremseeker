using System;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;

public class SpineObjectController: MonoBehaviour
{
    public SkeletonDataAsset Sda;
    public bool ShouldUseSpineAnimator;
    public SpineAnimator _sa;
    public SkeletonGraphic _sg;

    [Button]
    public void Load()
    {
        if (ShouldUseSpineAnimator)
        {
            _sa = new SpineAnimator(Sda, gameObject.transform);
        }
        else
        {
            _sg.skeletonDataAsset = Sda;
            _sg.raycastTarget = false;
            _sg.Initialize(true);
        }
    }

    [Button("Scene Spine Animator")]
    public void ChangeScene2()
    {
        // Common.LoadScene(GameScenes.Demo_SpineAnimator);
    }

    private void OnDestroy()
    {
        Resources.UnloadAsset(Sda);
        Sda = null;
    }


    [Button("Scene Spine")]
    public void ChangeScene1()
    {
        // Common.LoadScene(GameScenes.Demo_Spine);
    }
}