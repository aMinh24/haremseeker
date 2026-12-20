using System;
using DG.Tweening;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Safe DOTween UI animation helpers with DOKill() and SetLink(gameObject) cleanup.
    /// </summary>
    public static class UITweenHelper
    {
        public static Tween FadeInPanel(CanvasGroup cg, float duration = 0.24f)
        {
            if (cg == null) return null;
            cg.DOKill();
            cg.gameObject.SetActive(true);
            cg.alpha = 0f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            return cg.DOFade(1f, duration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetLink(cg.gameObject);
        }

        public static Tween FadeOutPanel(CanvasGroup cg, float duration = 0.16f, bool deactivate = true)
        {
            if (cg == null) return null;
            cg.DOKill();
            cg.interactable = false;
            cg.blocksRaycasts = false;
            return cg.DOFade(0f, duration)
                .SetEase(Ease.InQuad)
                .SetUpdate(true)
                .SetLink(cg.gameObject)
                .OnComplete(() =>
                {
                    if (deactivate && cg != null)
                        cg.gameObject.SetActive(false);
                });
        }

        public static Sequence PopInModal(CanvasGroup backdrop, RectTransform card, float duration = 0.28f)
        {
            if (backdrop != null) DOTween.Kill(backdrop);
            if (card != null) DOTween.Kill(card);
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            if (backdrop != null)
            {
                backdrop.gameObject.SetActive(true);
                backdrop.alpha = 0f;
                backdrop.interactable = true;
                backdrop.blocksRaycasts = true;
                seq.Join(backdrop.DOFade(1f, duration * 0.7f).SetEase(Ease.OutQuad));
                seq.SetLink(backdrop.gameObject).SetId(backdrop);
            }
            if (card != null)
            {
                card.localScale = Vector3.one * 0.86f;
                seq.Join(card.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
                if (backdrop == null) seq.SetLink(card.gameObject).SetId(card);
            }
            return seq;
        }

        public static Sequence PopOutModal(CanvasGroup backdrop, RectTransform card, float duration = 0.18f, Action onComplete = null)
        {
            if (backdrop != null) DOTween.Kill(backdrop);
            if (card != null) DOTween.Kill(card);
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            if (card != null)
            {
                seq.Join(card.DOScale(Vector3.one * 0.90f, duration).SetEase(Ease.InBack));
            }
            if (backdrop != null)
            {
                backdrop.interactable = false;
                backdrop.blocksRaycasts = false;
                seq.Join(backdrop.DOFade(0f, duration).SetEase(Ease.InQuad));
                seq.SetLink(backdrop.gameObject).SetId(backdrop);
            }
            else if (card != null)
            {
                seq.SetLink(card.gameObject).SetId(card);
            }
            seq.OnComplete(() =>
            {
                if (backdrop != null) backdrop.gameObject.SetActive(false);
                onComplete?.Invoke();
            });
            return seq;
        }

        public static Tween PunchButton(Transform target, float strength = 0.08f, float duration = 0.18f)
        {
            if (target == null) return null;
            target.DOKill(true);
            target.localScale = Vector3.one;
            return target.DOPunchScale(Vector3.one * strength, duration, 6, 0.7f)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }

        public static Tween FloatLoop(RectTransform target, float amplitude = 10f, float period = 2.0f)
        {
            if (target == null) return null;
            target.DOKill();
            float baseY = target.anchoredPosition.y;
            return target.DOAnchorPosY(baseY + amplitude, period)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }

        public static Tween LiftCard(RectTransform target, float targetY, float targetRotZ, float targetScale, float duration = 0.18f)
        {
            if (target == null) return null;
            target.DOKill();
            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(target.gameObject);
            seq.Join(target.DOAnchorPosY(targetY, duration).SetEase(Ease.OutCubic));
            seq.Join(target.DOLocalRotate(new Vector3(0f, 0f, targetRotZ), duration).SetEase(Ease.OutCubic));
            seq.Join(target.DOScale(Vector3.one * targetScale, duration).SetEase(Ease.OutBack));
            return seq;
        }

        public static Tween AnimateFill(UnityEngine.UI.Image fillImage, float targetFill, float duration = 0.30f)
        {
            if (fillImage == null) return null;
            fillImage.DOKill();
            return fillImage.DOFillAmount(Mathf.Clamp01(targetFill), duration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetLink(fillImage.gameObject);
        }

        public static Tween ShakeHit(Transform target, float strength = 14f, float duration = 0.25f)
        {
            if (target == null) return null;
            target.DOKill(true);
            return target.DOShakePosition(duration, new Vector3(strength, strength * 0.45f, 0f), 16, 90f, false, true)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }

        public static Tween PulseScale(Transform target, float peakScale = 1.05f, float halfPeriod = 1.1f)
        {
            if (target == null) return null;
            target.DOKill();
            return target.DOScale(Vector3.one * peakScale, halfPeriod)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }
    }
}
