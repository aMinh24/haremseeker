using UnityEngine;

/// <summary>
/// Compact non-blocking corner FPS pill overlay (default ON, toggle with F3).
/// Auto-spawns on a DontDestroyOnLoad object after scene load with zero raycast blocking.
/// </summary>
public class FpsCornerOverlay : MonoBehaviour
{
    private const float UpdateIntervalSeconds = 0.25f;
    private const float PillWidth = 128f;
    private const float PillHeight = 24f;
    private const float MarginLeft = 8f;
    private const float MarginBottom = 6f;

    private static FpsCornerOverlay _instance;

    private static readonly Color BackgroundColor = new Color(0.05f, 0.05f, 0.06f, 0.72f);
    private static readonly Color GreenColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    private static readonly Color YellowColor = new Color(0.98f, 0.84f, 0.28f, 1f);
    private static readonly Color RedColor = new Color(0.98f, 0.35f, 0.30f, 1f);

    private bool _visible = true;
    private int _frameCount;
    private float _elapsed;
    private string _displayText = "FPS: -- | --ms";
    private Color _textColor = GreenColor;

    private Texture2D _bgTexture;
    private GUIStyle _bgStyle;
    private GUIStyle _labelStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;

        var existing = FindFirstObjectByType<FpsCornerOverlay>();
        if (existing != null)
        {
            _instance = existing;
            return;
        }

        var go = new GameObject("FpsCornerOverlay");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<FpsCornerOverlay>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
        {
            _visible = !_visible;
        }

        if (!_visible) return;

        var dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;

        _frameCount++;
        _elapsed += dt;

        if (_elapsed < UpdateIntervalSeconds) return;

        var fps = _frameCount / _elapsed;
        var frameMs = 1000f * _elapsed / _frameCount;
        var roundedFps = Mathf.RoundToInt(fps);

        _displayText = string.Format("FPS: {0} | {1:0.0}ms", roundedFps, frameMs);
        if (fps >= 55f)
        {
            _textColor = GreenColor;
        }
        else if (fps >= 30f)
        {
            _textColor = YellowColor;
        }
        else
        {
            _textColor = RedColor;
        }

        _frameCount = 0;
        _elapsed = 0f;
    }

    private void EnsureStyles()
    {
        if (_bgTexture == null)
        {
            _bgTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            _bgTexture.SetPixel(0, 0, BackgroundColor);
            _bgTexture.Apply(false, true);
        }

        if (_bgStyle == null)
        {
            _bgStyle = new GUIStyle
            {
                normal = { background = _bgTexture },
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
        }

        if (_labelStyle == null)
        {
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                richText = false,
                wordWrap = false,
                padding = new RectOffset(4, 4, 0, 0)
            };
        }
    }

    private void OnGUI()
    {
        if (!_visible) return;
        if (Event.current == null || Event.current.type != EventType.Repaint) return;

        EnsureStyles();

        var rect = new Rect(MarginLeft, Screen.height - PillHeight - MarginBottom, PillWidth, PillHeight);
        var prevColor = GUI.color;
        GUI.color = Color.white;
        GUI.Box(rect, GUIContent.none, _bgStyle);

        _labelStyle.normal.textColor = _textColor;
        GUI.Label(rect, _displayText, _labelStyle);
        GUI.color = prevColor;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }

        if (_bgTexture != null)
        {
            Destroy(_bgTexture);
            _bgTexture = null;
        }
    }
}
