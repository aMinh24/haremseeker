using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Fits a RectTransform inside Screen.safeArea for mobile notches and home indicators.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea ||
                _lastScreenSize.x != Screen.width ||
                _lastScreenSize.y != Screen.height)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0)
                return;

            // Guard against stale Device Simulator / Editor GameView safeArea metrics outside the active Screen bounds
            bool invalidBounds = safe.width <= 0f || safe.height <= 0f
                || safe.x < -1f || safe.y < -1f
                || safe.xMax > Screen.width + 1f || safe.yMax > Screen.height + 1f;

            Vector2 anchorMin;
            Vector2 anchorMax;
            if (invalidBounds)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
            }
            else
            {
                anchorMin = safe.position;
                anchorMax = safe.position + safe.size;
                anchorMin.x = Mathf.Clamp01(anchorMin.x / Screen.width);
                anchorMin.y = Mathf.Clamp01(anchorMin.y / Screen.height);
                anchorMax.x = Mathf.Clamp01(anchorMax.x / Screen.width);
                anchorMax.y = Mathf.Clamp01(anchorMax.y / Screen.height);
                if (anchorMax.x - anchorMin.x < 0.25f || anchorMax.y - anchorMin.y < 0.25f)
                {
                    anchorMin = Vector2.zero;
                    anchorMax = Vector2.one;
                }
            }

            _rt.anchorMin = anchorMin;
            _rt.anchorMax = anchorMax;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
