using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class CardDeskNavigationIndicator : MonoBehaviour
{
    public enum ScrollDirection
    {
        Left,Right
    }
    
    public enum AnimState
    {
        Default,FadeIn,FadeOut
    }
    
    public CardDesk cardDesk;

    public ScrollDirection scrollDirection;
    
    public SkeletonAnimation indicator;

    [Header("AnimationState")] private AnimState _animState = AnimState.Default;

    private readonly float lower_bound = 0.5f;
    private readonly float upper_bound = 0.85f;
    
    public void Awake()
    {
        cardDesk.OnScrollEvent += OnScroll;
    }

    public void Start()
    {
        Init();
    }
    
    private void Init()
    {
        Common.setObjOpacity(gameObject,CanScrollTo() ? 1f: 0f);
    }

    public void OnDestroy()
    {
        cardDesk.OnScrollEvent -= OnScroll;
    }

    private void OnScroll()
    {
        Anim_DisplayArrow(CanScrollTo());
    }
    
    private bool CanScrollTo()
    {
        switch (scrollDirection)
        {
            case ScrollDirection.Left:
                return cardDesk.heroSlotScrollRect.horizontalNormalizedPosition > lower_bound;
            case ScrollDirection.Right:
                return cardDesk.heroSlotScrollRect.horizontalNormalizedPosition < upper_bound;
            default: return false;
        }
    }
    
    private void Anim_DisplayArrow(bool isActive)
    {
        if (isActive)
        {
            if (_animState == AnimState.FadeIn) return;
            
            StartCoroutine(IE_FadeIn(indicator));
        }
        else
        {
            var alpha = GetSpineColorAlpha(indicator);
            if (alpha <= 0) return;
            
            StartCoroutine(IE_FadeOut(indicator));
        }
    } 
    
    private IEnumerator IE_FadeOut(SkeletonAnimation skeletonAnimation, float duration = 0.15f)
    {
        float elapsedTime = 0f;

        // Store the original color
        Color originalColor = skeletonAnimation.skeleton.GetColor();
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(1f - (elapsedTime / duration));

            // Set the new alpha value
            Color newColor = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            skeletonAnimation.skeleton.SetColor(newColor);

            _animState = AnimState.FadeOut;
            yield return null; // Wait for the next frame
        }

        // Ensure the final alpha is set to 0
        skeletonAnimation.skeleton.SetColor(new Color(originalColor.r, originalColor.g, originalColor.b, 0f));
    }
    
    private IEnumerator IE_FadeIn(SkeletonAnimation skeletonAnimation, float duration = 0.15f)
    {
        float elapsedTime = 0f;

        // Store the target color
        Color targetColor = skeletonAnimation.skeleton.GetColor();
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsedTime / duration);

            // Set the new alpha value
            Color newColor = new Color(targetColor.r, targetColor.g, targetColor.b, alpha);
            skeletonAnimation.skeleton.SetColor(newColor);
            
            _animState = AnimState.FadeIn;
            yield return null; // Wait for the next frame
        }

        // Ensure the final alpha is set to 1
        skeletonAnimation.skeleton.SetColor(new Color(targetColor.r, targetColor.g, targetColor.b, 1f));
    }
    private float GetSpineColorAlpha(SkeletonAnimation skeletonAnimation)
    {
        Color originalColor = skeletonAnimation.skeleton.GetColor();
        return originalColor.a;
    }
}

