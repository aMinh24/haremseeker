using System.Collections;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Rougelike.UI
{
    public class MiniTooltipToggler : 
        MonoBehaviour, 
        IPointerDownHandler,
        IPointerUpHandler
    {
        [SerializeField] private MiniTooltip _tooltip;
        [SerializeField] private string _label;
        [SerializeField] private MiniTooltip.TooltipDirection _direction;
        [SerializeField] private Vector2 _customOffset = Vector2.zero;
        [SerializeField] public bool OverrideLabel = false;
        [SerializeField, ReadOnly] private float _hoverDelay = 0.5f;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        private bool _isHovering = false;
        [SerializeField, ReadOnly] private Coroutine _delayCoroutine;
        

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_delayCoroutine != null) return;
            _isHovering = true;
            _delayCoroutine = StartCoroutine(DelayBeforeToggleOn());
        }

        private IEnumerator DelayBeforeToggleOn()
        {
            yield return new WaitForSeconds(_hoverDelay);
            if (OverrideLabel)
            {
                _tooltip.ShowDetail(_direction, (RectTransform) this.transform, _customOffset);
                yield break;
            }
            _tooltip.ShowDetail(_label, _direction, (RectTransform) this.transform, _customOffset);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isHovering) StopCoroutine(_delayCoroutine);
            _tooltip.ShowDetail(false);
            _delayCoroutine = null;
            _isHovering = false;
        }
    }
}