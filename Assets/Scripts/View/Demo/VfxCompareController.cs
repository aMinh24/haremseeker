using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

[Serializable]
public class VfxCompareEntry
{
    public string displayName;
    public GameObject originalPrefab;
    public GameObject optimizedPrefab;
    public float originalSizeMb;
    public float optimizedSizeMb;
    public int originalPsCount;
    public int optimizedPsCount;
    public int originalMaxParticles;
    public int optimizedMaxParticles;
}

public class VfxCompareController : MonoBehaviour
{
    public enum ViewMode
    {
        SideBySide = 0,
        OnlyOriginal = 1,
        OnlyOptimized = 2
    }

    public List<VfxCompareEntry> entries = new List<VfxCompareEntry>();
    public float sideOffsetX = 5.5f;
    public bool autoLoop = true;
    public float replayInterval = 4.0f;

    private int _currentIndex;
    private ViewMode _viewMode = ViewMode.SideBySide;
    private float _speed = 1.0f;
    private float _replayTimer;

    private GameObject _leftInstance;
    private GameObject _rightInstance;
    private ParticleSystem[] _leftPs = Array.Empty<ParticleSystem>();
    private ParticleSystem[] _rightPs = Array.Empty<ParticleSystem>();

    private double _leftSpawnMs;
    private double _rightSpawnMs;

    private float _frameTimeAccum;
    private int _frameCount;
    private float _avgFrameMs;
    private float _peakFrameMs;
    private float _fps;

    private GUIStyle _headerStyle;
    private GUIStyle _boxStyle;
    private GUIStyle _labelStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnActiveStyle;

    private void Start()
    {
        Time.timeScale = _speed;
        SpawnCurrent();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1.0f;
        ClearInstances();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            SelectIndex(_currentIndex + 1);
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            SelectIndex(_currentIndex - 1);
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            SpawnCurrent();
        }

        float dt = Time.unscaledDeltaTime;
        float dtMs = dt * 1000f;
        if (dtMs > _peakFrameMs && Time.frameCount > 5)
        {
            _peakFrameMs = dtMs;
        }
        _frameTimeAccum += dt;
        _frameCount++;
        if (_frameTimeAccum >= 0.25f)
        {
            _avgFrameMs = (_frameTimeAccum / _frameCount) * 1000f;
            _fps = _frameCount / _frameTimeAccum;
            _frameTimeAccum = 0f;
            _frameCount = 0;
        }

        if (autoLoop && entries.Count > 0)
        {
            _replayTimer += Time.deltaTime;
            if (_replayTimer >= replayInterval)
            {
                SpawnCurrent();
            }
        }
    }

    public void SelectIndex(int index)
    {
        if (entries.Count == 0) return;
        _currentIndex = ((index % entries.Count) + entries.Count) % entries.Count;
        _peakFrameMs = 0f;
        SpawnCurrent();
    }

    private void ClearInstances()
    {
        if (_leftInstance != null)
        {
            Destroy(_leftInstance);
            _leftInstance = null;
        }
        if (_rightInstance != null)
        {
            Destroy(_rightInstance);
            _rightInstance = null;
        }
        _leftPs = Array.Empty<ParticleSystem>();
        _rightPs = Array.Empty<ParticleSystem>();
    }

    public void SpawnCurrent()
    {
        ClearInstances();
        _replayTimer = 0f;
        if (entries.Count == 0) return;

        var entry = entries[_currentIndex];
        Vector3 leftPos = _viewMode == ViewMode.SideBySide ? new Vector3(-sideOffsetX, 0f, 0f) : Vector3.zero;
        Vector3 rightPos = _viewMode == ViewMode.SideBySide ? new Vector3(sideOffsetX, 0f, 0f) : Vector3.zero;

        if (_viewMode != ViewMode.OnlyOptimized && entry.originalPrefab != null)
        {
            var sw = Stopwatch.StartNew();
            _leftInstance = Instantiate(entry.originalPrefab, leftPos, Quaternion.identity);
            sw.Stop();
            _leftSpawnMs = sw.Elapsed.TotalMilliseconds;
            _leftPs = _leftInstance.GetComponentsInChildren<ParticleSystem>(true);
            PlayAll(_leftPs);
        }
        else
        {
            _leftSpawnMs = 0;
        }

        if (_viewMode != ViewMode.OnlyOriginal && entry.optimizedPrefab != null)
        {
            var sw = Stopwatch.StartNew();
            _rightInstance = Instantiate(entry.optimizedPrefab, rightPos, Quaternion.identity);
            sw.Stop();
            _rightSpawnMs = sw.Elapsed.TotalMilliseconds;
            _rightPs = _rightInstance.GetComponentsInChildren<ParticleSystem>(true);
            PlayAll(_rightPs);
        }
        else
        {
            _rightSpawnMs = 0;
        }
    }

    private static void PlayAll(ParticleSystem[] systems)
    {
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] != null && systems[i].gameObject.activeInHierarchy)
            {
                systems[i].Clear(false);
                systems[i].Play(false);
            }
        }
    }

    private static int CountLiveParticles(ParticleSystem[] systems)
    {
        int total = 0;
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] != null) total += systems[i].particleCount;
        }
        return total;
    }

    private void EnsureStyles()
    {
        if (_headerStyle != null) return;
        _headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        _headerStyle.normal.textColor = Color.white;

        _boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            padding = new RectOffset(12, 12, 10, 10)
        };

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            richText = true
        };
        _labelStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);

        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        _btnActiveStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
        _btnActiveStyle.normal.textColor = new Color(1f, 0.9f, 0.35f);
    }

    private static string SavedPct(float before, float after)
    {
        if (before <= 0.0001f) return "0%";
        float pct = (1f - after / before) * 100f;
        return pct >= 0f ? $"-{pct:F0}%" : $"+{-pct:F0}%";
    }

    private void OnGUI()
    {
        EnsureStyles();
        if (entries.Count == 0)
        {
            GUI.Label(new Rect(20, 20, 400, 40), "No VFX comparison entries assigned.", _headerStyle);
            return;
        }

        float scale = Mathf.Clamp(Screen.height / 900f, 0.85f, 1.5f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float w = Screen.width / scale;
        float h = Screen.height / scale;

        var entry = entries[_currentIndex];

        // Top toolbar
        GUILayout.BeginArea(new Rect(14, 12, w - 260, 86), _boxStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("< Prev", _btnStyle, GUILayout.Width(72), GUILayout.Height(28))) SelectIndex(_currentIndex - 1);
        GUILayout.Label($"[{_currentIndex + 1}/{entries.Count}]  {entry.displayName}", _headerStyle, GUILayout.Height(28));
        if (GUILayout.Button("Next >", _btnStyle, GUILayout.Width(72), GUILayout.Height(28))) SelectIndex(_currentIndex + 1);
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Replay (Space)", _btnStyle, GUILayout.Width(115), GUILayout.Height(26))) SpawnCurrent();
        autoLoop = GUILayout.Toggle(autoLoop, " Auto-Loop", GUILayout.Width(95));

        GUILayout.Space(10);
        GUILayout.Label("Speed:", _labelStyle, GUILayout.Width(48));
        foreach (float spd in new[] { 0.25f, 0.5f, 1.0f })
        {
            if (GUILayout.Button($"{spd:0.##}x", Mathf.Approximately(_speed, spd) ? _btnActiveStyle : _btnStyle, GUILayout.Width(50), GUILayout.Height(26)))
            {
                _speed = spd;
                Time.timeScale = _speed;
            }
        }

        GUILayout.Space(10);
        GUILayout.Label("View:", _labelStyle, GUILayout.Width(42));
        if (GUILayout.Button("Both", _viewMode == ViewMode.SideBySide ? _btnActiveStyle : _btnStyle, GUILayout.Width(58), GUILayout.Height(26)))
        {
            _viewMode = ViewMode.SideBySide;
            SpawnCurrent();
        }
        if (GUILayout.Button("Original", _viewMode == ViewMode.OnlyOriginal ? _btnActiveStyle : _btnStyle, GUILayout.Width(72), GUILayout.Height(26)))
        {
            _viewMode = ViewMode.OnlyOriginal;
            SpawnCurrent();
        }
        if (GUILayout.Button("Optimized", _viewMode == ViewMode.OnlyOptimized ? _btnActiveStyle : _btnStyle, GUILayout.Width(82), GUILayout.Height(26)))
        {
            _viewMode = ViewMode.OnlyOptimized;
            SpawnCurrent();
        }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        // Top-right FPS box
        GUILayout.BeginArea(new Rect(w - 236, 12, 222, 86), _boxStyle);
        GUILayout.Label($"<b>FPS:</b> {_fps:F1}   <b>Avg:</b> {_avgFrameMs:F2} ms", _labelStyle);
        GUILayout.Label($"<b>Peak:</b> {_peakFrameMs:F2} ms", _labelStyle);
        if (GUILayout.Button("Reset Peak", _btnStyle, GUILayout.Height(22))) _peakFrameMs = 0f;
        GUILayout.EndArea();

        // Bottom-left ORIGINAL card
        float cardW = Mathf.Min(420f, w * 0.44f);
        float cardH = 132f;
        GUILayout.BeginArea(new Rect(14, h - cardH - 14, cardW, cardH), _boxStyle);
        GUILayout.Label("<color=#ff8a80><b>LEFT — ORIGINAL</b></color>", _labelStyle);
        GUILayout.Label($"File Size: <b>{entry.originalSizeMb:F2} MB</b>", _labelStyle);
        GUILayout.Label($"ParticleSystems: <b>{entry.originalPsCount}</b>   |   Sum maxParticles: <b>{entry.originalMaxParticles:N0}</b>", _labelStyle);
        GUILayout.Label($"Live Particles: <b>{CountLiveParticles(_leftPs)}</b>   |   Instantiate: <b>{_leftSpawnMs:F2} ms</b>", _labelStyle);
        GUILayout.EndArea();

        // Bottom-right OPTIMIZED card
        GUILayout.BeginArea(new Rect(w - cardW - 14, h - cardH - 14, cardW, cardH), _boxStyle);
        GUILayout.Label("<color=#69f0ae><b>RIGHT — OPTIMIZED</b></color>", _labelStyle);
        GUILayout.Label($"File Size: <b>{entry.optimizedSizeMb:F2} MB</b>  <color=#69f0ae>({SavedPct(entry.originalSizeMb, entry.optimizedSizeMb)})</color>", _labelStyle);
        GUILayout.Label($"ParticleSystems: <b>{entry.optimizedPsCount}</b> <color=#69f0ae>({SavedPct(entry.originalPsCount, entry.optimizedPsCount)})</color>  |  MaxP: <b>{entry.optimizedMaxParticles:N0}</b> <color=#69f0ae>({SavedPct(entry.originalMaxParticles, entry.optimizedMaxParticles)})</color>", _labelStyle);
        GUILayout.Label($"Live Particles: <b>{CountLiveParticles(_rightPs)}</b>   |   Instantiate: <b>{_rightSpawnMs:F2} ms</b>", _labelStyle);
        GUILayout.EndArea();
    }
}
