using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight, zero-allocation procedural motion for decorative SpriteRenderer
/// and UI Graphic (Image/RawImage) objects replacing simple single-loop Spine assets.
/// </summary>
[DisallowMultipleComponent]
public class SimpleSpriteMotion : MonoBehaviour
{
    [Header("Timing")]
    public bool useUnscaledTime = false;
    public bool randomizePhase = true;
    public float phaseOffset = 0f;

    [Header("Sway Rotation (Z axis, degrees)")]
    public bool enableSway = false;
    public float swayAngle = 3f;
    public float swaySpeed = 1.2f;

    [Header("Vertical Bob")]
    public bool enableBob = false;
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 1.4f;

    [Header("Scale Pulse (relative multiplier)")]
    public bool enablePulse = false;
    public float pulseScale = 0.04f;
    public float pulseSpeed = 1.6f;

    [Header("Alpha Blink")]
    public bool enableAlphaBlink = false;
    [Range(0f, 1f)] public float alphaMin = 0.6f;
    [Range(0f, 1f)] public float alphaMax = 1f;
    public float alphaSpeed = 1.8f;

    [Header("Continuous Spin (Z axis, degrees/sec)")]
    public bool enableSpin = false;
    public float spinSpeed = 30f;

    private Transform _cachedTransform;
    private RectTransform _cachedRectTransform;
    private SpriteRenderer _spriteRenderer;
    private Graphic _uiGraphic;

    private Vector3 _baseLocalPosition;
    private Vector2 _baseAnchoredPosition;
    private Vector3 _baseLocalEulerAngles;
    private Vector3 _baseLocalScale;
    private Color _baseColor = Color.white;

    private float _elapsedTime;
    private float _spinAngle;
    private bool _hasUiGraphic;
    private bool _hasSpriteRenderer;
    private bool _isInitialized;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (_isInitialized)
        {
            return;
        }

        _cachedTransform = transform;
        _cachedRectTransform = _cachedTransform as RectTransform;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _uiGraphic = GetComponent<Graphic>();
        _hasSpriteRenderer = _spriteRenderer != null;
        _hasUiGraphic = _uiGraphic != null;

        CaptureBasePose();

        if (randomizePhase)
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        _isInitialized = true;
    }

    /// <summary>
    /// Re-snapshots the current Transform/RectTransform pose and Renderer/Graphic base color.
    /// </summary>
    public void CaptureBasePose()
    {
        if (_cachedTransform == null)
        {
            _cachedTransform = transform;
            _cachedRectTransform = _cachedTransform as RectTransform;
        }

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _hasSpriteRenderer = _spriteRenderer != null;
        }

        if (_uiGraphic == null)
        {
            _uiGraphic = GetComponent<Graphic>();
            _hasUiGraphic = _uiGraphic != null;
        }

        _baseLocalPosition = _cachedTransform.localPosition;
        if (_cachedRectTransform != null)
        {
            _baseAnchoredPosition = _cachedRectTransform.anchoredPosition;
        }

        _baseLocalEulerAngles = _cachedTransform.localEulerAngles;
        _baseLocalScale = _cachedTransform.localScale;

        if (_hasSpriteRenderer)
        {
            _baseColor = _spriteRenderer.color;
        }
        else if (_hasUiGraphic)
        {
            _baseColor = _uiGraphic.color;
        }
    }

    /// <summary>
    /// Restores transform and renderer/graphic color to the captured baseline pose.
    /// </summary>
    public void RestoreBasePose()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_cachedRectTransform != null)
        {
            _cachedRectTransform.anchoredPosition = _baseAnchoredPosition;
        }
        else
        {
            _cachedTransform.localPosition = _baseLocalPosition;
        }

        _cachedTransform.localEulerAngles = _baseLocalEulerAngles;
        _cachedTransform.localScale = _baseLocalScale;
        _spinAngle = 0f;
        _elapsedTime = 0f;

        if (_hasSpriteRenderer)
        {
            _spriteRenderer.color = _baseColor;
        }
        else if (_hasUiGraphic)
        {
            _uiGraphic.color = _baseColor;
        }
    }

    private void Update()
    {
        if (!enableSway && !enableBob && !enablePulse && !enableAlphaBlink && !enableSpin)
        {
            return;
        }

        var dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _elapsedTime += dt;

        var t = _elapsedTime + phaseOffset;

        if (enableSpin || enableSway)
        {
            var zAngle = _baseLocalEulerAngles.z;
            if (enableSpin)
            {
                _spinAngle = Mathf.Repeat(_spinAngle + spinSpeed * dt, 360f);
                zAngle += _spinAngle;
            }

            if (enableSway)
            {
                zAngle += Mathf.Sin(t * swaySpeed) * swayAngle;
            }

            _cachedTransform.localRotation = Quaternion.Euler(
                _baseLocalEulerAngles.x,
                _baseLocalEulerAngles.y,
                zAngle);
        }

        if (enableBob)
        {
            var offsetY = Mathf.Sin(t * bobSpeed) * bobAmplitude;
            if (_cachedRectTransform != null)
            {
                _cachedRectTransform.anchoredPosition = new Vector2(
                    _baseAnchoredPosition.x,
                    _baseAnchoredPosition.y + offsetY);
            }
            else
            {
                _cachedTransform.localPosition = new Vector3(
                    _baseLocalPosition.x,
                    _baseLocalPosition.y + offsetY,
                    _baseLocalPosition.z);
            }
        }

        if (enablePulse)
        {
            var scaleFactor = 1f + Mathf.Sin(t * pulseSpeed) * pulseScale;
            _cachedTransform.localScale = new Vector3(
                _baseLocalScale.x * scaleFactor,
                _baseLocalScale.y * scaleFactor,
                _baseLocalScale.z);
        }

        if (enableAlphaBlink)
        {
            var blend = 0.5f + 0.5f * Mathf.Sin(t * alphaSpeed);
            var alpha = Mathf.Lerp(alphaMin, alphaMax, blend);
            if (_hasSpriteRenderer)
            {
                var c = _baseColor;
                c.a = alpha;
                _spriteRenderer.color = c;
            }
            else if (_hasUiGraphic)
            {
                var c = _baseColor;
                c.a = alpha;
                _uiGraphic.color = c;
            }
        }
    }
}
