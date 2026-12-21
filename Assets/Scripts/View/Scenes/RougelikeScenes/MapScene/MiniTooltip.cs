using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class MiniTooltip : MonoBehaviour
    {
        public enum TooltipDirection
        {
            Top, Bottom
        }

        [SerializeField] private ContentFitterRefresh _contentRefresher;
        [SerializeField] private RectTransform _tooltipRTF;
        [SerializeField, ReadOnly] private CanvasGroup _tooltipCanvasGroup;
        [SerializeField] private Vector2 _offset = Vector2.zero;
        
        [Header("Arrows")] 
        [SerializeField] private GameObject _arrowTop;
        [SerializeField] private GameObject _arrowBottom;

        [Header("Content")] 
        [SerializeField] private TextMeshProUGUI _label;

        private ContentFitterRefresh _refresher;
        private List<Tween> _tweens = new List<Tween>();


        private void Awake()
        {
            _tooltipCanvasGroup = _tooltipRTF.GetComponent<CanvasGroup>();
            _refresher = this.GetComponentInChildren<ContentFitterRefresh>();
        }

        public void ShowDetail(bool status = false)
        {
            _tooltipRTF.gameObject.SetActive(status);
        }
        
        public void ShowDetail(string label, TooltipDirection direction, RectTransform rectTransform, Vector2 customOffset)
        {

            _label.text = label;
            StartCoroutine(IE_ShowDetail(direction, rectTransform, customOffset));
        }
        
        public void ShowDetail(TooltipDirection direction, RectTransform rectTransform, Vector2 customOffset)
        {
            StartCoroutine(IE_ShowDetail(direction, rectTransform, customOffset));
        }

        private IEnumerator IE_ShowDetail(TooltipDirection direction, RectTransform rectTransform,  Vector2? customOffset = null)
        {
            if (_tweens.Any())
            {
                foreach (var tween in _tweens)
                {
                    tween.Kill();
                }
                _tweens.Clear();
            }
            if (customOffset == null || customOffset == Vector2.zero)
            {
                customOffset = _offset;
            }
            _arrowBottom.SetActive(direction == TooltipDirection.Top);
            _arrowTop.SetActive(direction == TooltipDirection.Bottom);
            _tooltipRTF.position = new Vector3(
                rectTransform.position.x,
                rectTransform.position.y + customOffset.Value.y
            );
            _tooltipRTF.gameObject.SetActive(true);
            _contentRefresher.RefreshContentFitters();
            _tooltipCanvasGroup.alpha = 0f;
            _tooltipRTF.localPosition = new Vector3(
                _tooltipRTF.localPosition.x, _tooltipRTF.localPosition.y, 0);

            yield return new WaitForEndOfFrame();
            
            
            // Animation
            // Set initial opacity to 0 (optional)
            var duration = 0.2f;
            var offsetY = direction == TooltipDirection.Bottom ? 32f : -32f;

            // Use DOTween to animate the CanvasGroup's alpha property
            _tweens.Add(_tooltipCanvasGroup.DOFade(1f, duration) // Fade to opacity 1 over 1.5 seconds
                .SetEase(Ease.OutQuad)); // Optional: Set the easing function
           _tweens.Add( _tooltipRTF
               .DOLocalMoveY(_tooltipRTF.localPosition.y, duration)
               .From(_tooltipRTF.localPosition.y + offsetY)
               .SetEase(Ease.OutQuad));
        }
    }
}