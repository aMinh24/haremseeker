using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ModalBackdrop : MonoBehaviour
{
    public Action onClick = null;
    public bool CanDismiss = false;

    private Image imgBackDrop;
    private float _targetAlpha = 0.68f;

    private void Awake()
    {
        EnsureImage();
    }

    private Image EnsureImage()
    {
        if (imgBackDrop == null)
        {
            TryGetComponent(out imgBackDrop);
        }
        return imgBackDrop;
    }

    public void AnimateFadeIn(float timing = 0.20f)
    {
        var img = EnsureImage();
        if (img == null) return;

        DOTween.Kill(img);
        _targetAlpha = ModalController.EnableModalBlur ? 0.625f : 0.68f;
        img.raycastTarget = true;
        img.color = new Color(0f, 0f, 0f, 0f);
        img.DOFade(_targetAlpha, timing).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    public void AnimateFadeOut(Action onComplete, float timing = 0.14f)
    {
        var img = EnsureImage();
        if (img == null)
        {
            onComplete?.Invoke();
            return;
        }

        DOTween.Kill(img);
        img.raycastTarget = false;
        img.DOFade(0f, timing).SetEase(Ease.InCubic).SetUpdate(true).OnComplete(() =>
        {
            onComplete?.Invoke();
        });
    }

    public void ResetForPool()
    {
        var img = EnsureImage();
        if (img != null)
        {
            DOTween.Kill(img);
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;
        }
        CanDismiss = false;
        onClick = null;
    }

    public void Dismiss()
    {
        if (!CanDismiss) return;
        ModalController.Instance.CloseModal();
    }
}
