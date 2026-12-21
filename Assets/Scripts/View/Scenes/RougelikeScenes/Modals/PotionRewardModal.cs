using System;
using System.Collections;
using DG.Tweening;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class PotionRewardModal : MonoBehaviour
    {
        [Header("Relic info")] 
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Image _img;
        [SerializeField, ReadOnly] private PotionData _data;
        
        [Header("Buttons")]
        [SerializeField] private Button _btnClaim;
        [SerializeField] private Button _btnDiscard;
        
        [Header("Potion list")]
        [SerializeField] private PotionList _potionList;
        [SerializeField] private CanvasGroup _fullSlotOverlay;
        [SerializeField] private float _fullSlotOverlayWaitDuration = 1f;

        private Tween _tween = null;
        private bool _isProcessing = false;
        public event Action OnClaimed = null;
        private Coroutine _coroutine = null;
        
        public PotionData Data
        {
            get => _data;
            set
            {
                _data = value;
                if (_data == null)
                {
                    ModalController.Instance?.ShowAlert("Error", "Something went wrong!", 
                        onOk: () =>
                        {
                            ModalController.Instance?.CloseModal();
                        });
                    return;
                }
                Render();
            }
        }
        
        private void Render()
        {
            StartCoroutine(Common.RenderPotion(_data.id, _img));
            _name.text = _data.LocaleDisplayData.name;
            _desc.text = _data.LocaleDisplayData.desc;
            var contentContainer = (RectTransform)(_desc.rectTransform.parent);
            contentContainer.sizeDelta = new(contentContainer.sizeDelta.x, _desc.preferredHeight);
            // _btnClaim.interactable = RougelikeController.CanClaimMorePotions;
            if (!RougelikeController.CanClaimMorePotions) _coroutine = StartCoroutine(IE_ShowFullSlotOverlay());
        }

        private IEnumerator IE_ShowFullSlotOverlay()
        {
            const float FADE_DURATION = 0.2f;
            _tween?.Kill();
            
            _fullSlotOverlay.gameObject.SetActive(true);
            var currentOpacityValue = 0f;
            _tween = DOTween.To(() => currentOpacityValue, x => currentOpacityValue = x, 1f, FADE_DURATION)
                .OnUpdate(() =>
                {
                    _fullSlotOverlay.alpha = currentOpacityValue;
                });
            yield return _tween.WaitForCompletion();
            yield return new WaitForSeconds(_fullSlotOverlayWaitDuration);
            _tween = DOTween.To(() => currentOpacityValue, x => currentOpacityValue = x, 0f, FADE_DURATION)
                .OnUpdate(() =>
                {
                    _fullSlotOverlay.alpha = currentOpacityValue;
                });
            yield return _tween.WaitForCompletion();
            _fullSlotOverlay.gameObject.SetActive(false);
        }
        
        public async void Claim()
        {
            if (_isProcessing) return;

            _isProcessing = true;
            if (!RougelikeController.CanClaimMorePotions)
            {
                if (_coroutine != null) StopCoroutine(_coroutine);
                _coroutine = StartCoroutine(IE_ShowFullSlotOverlay());
                _isProcessing = false;
                return;
            }
            
            if (!await Common.gameConfig.Rougelike.ClaimPotion(_data.id))
            {
                ModalController.Instance?.ShowAlert("Error", "Get potion failed!");
                _isProcessing = false;
                return;
            }
            OnClaimed?.Invoke();
            ModalController.Instance?.CloseModal(this.gameObject);
        }
        
        public void Discard()
        {
            OnClaimed?.Invoke();
            ModalController.Instance?.CloseModal(this.gameObject);
        }
    }
}