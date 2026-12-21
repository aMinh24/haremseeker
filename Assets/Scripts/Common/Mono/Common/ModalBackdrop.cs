using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NaughtyAttributes;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class ModalBackdrop : MonoBehaviour
{
    public Action onClick = null;
    public bool CanDismiss = false;

    private Image imgBackDrop;
    private float _targetAlpha = 0.625f;
    private void Awake()
    {
        TryGetComponent(out imgBackDrop);
    }

    private void Start()
    {
      
      
    }

    public void AnimateFadeIn(float timing=1f)
    {
        if (imgBackDrop != null)
        {
            imgBackDrop.color = new Color(0, 0, 0, 0);
            Debug.Log("FadeIn backdrop modal:"+imgBackDrop.color);
            imgBackDrop.DOFade(_targetAlpha, 1f).SetEase(Ease.OutQuart);
        }
    }
    public void AnimateFadeOut( Action OnComplete)
    {

        if (imgBackDrop != null)
        {

            imgBackDrop.DOFade(0, 0.2f).SetEase(Ease.InQuart).OnComplete(() =>
            {
                OnComplete?.Invoke();
            });
        }
    }
    
    
    

    public void Dismiss()
    {
        if (!CanDismiss) return; 
        ModalController.Instance.CloseModal();
    }
    
}
