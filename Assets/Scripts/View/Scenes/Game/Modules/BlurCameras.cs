using System;
using DG.Tweening;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game
{
    public class BlurCameras : MonoBehaviour
    {
        public GameObject blurCamera;
        public GameObject noBlurCamera;
        public Volume globalVolume;

        private AnimateHelper blurAH;


        // * DEBUG ONLY
        private bool _isBlurring = false;
        private bool _canBlur = true;

        [Button]
        private void ToggleBlur()
        {
            if (!_canBlur) return;
            _canBlur = false;
            Blur(!_isBlurring, onComplete: () =>
            {
                _isBlurring = !_isBlurring;
                _canBlur = true;
            });
        }

        public void ToggleCameras(bool status)
        {
            blurCamera.gameObject.SetActive(status);
            noBlurCamera.gameObject.SetActive(status);
        }

        public void Blur(bool isBlur, float blurValue = 1.0f, float duration = 1.0f, Action onComplete = null)
        {

            Logger.Info(isBlur ? "Blurring" : "Unblurring");
            if (blurAH != null) blurAH = null;
            ToggleCameras(true);

            var currentBlurValue = isBlur ? 0 : blurValue;
            var endBlurValue = isBlur ? blurValue : 0;

            DOTween.To(() => currentBlurValue, x => currentBlurValue = x, endBlurValue, duration)
                .OnUpdate(() => { globalVolume.weight = currentBlurValue; })
                .OnComplete(() =>
                {
                    onComplete?.Invoke();
                    if (isBlur) return;
                    // ToggleCameras(false);
                })
                .SetEase(isBlur ? Ease.OutQuad : Ease.Linear);
        }
    }
}
