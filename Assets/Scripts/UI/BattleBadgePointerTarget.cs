using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Pointer tap/hold helper attached to Unit Badges (Ally &amp; Enemy) so tapping or holding
    /// inspects the unit, its active statuses, skills/intent, and standing hex tile.
    /// </summary>
    public class BattleBadgePointerTarget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Action _onInspect;
        private bool _holding;
        private float _downTime;
        private bool _holdFired;
        private const float HoldThresholdSeconds = 0.32f;

        public void Bind(Action onInspect)
        {
            _onInspect = onInspect;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _holding = true;
            _holdFired = false;
            _downTime = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_holding && !_holdFired)
            {
                if (GetComponent<UnityEngine.UI.Button>() == null)
                    _onInspect?.Invoke();
            }
            _holding = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _holding = false;
        }

        private void Update()
        {
            if (_holding && !_holdFired && Time.unscaledTime - _downTime >= HoldThresholdSeconds)
            {
                _holdFired = true;
                _holding = false;
                _onInspect?.Invoke();
            }
        }
    }
}
