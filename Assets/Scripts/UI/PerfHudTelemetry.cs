using DG.Tweening;
using Unity.Profiling;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Live mobile telemetry overlay using Unity.Profiling.ProfilerRecorder, smoothed FPS, and DOTween active count.
    /// </summary>
    public class PerfHudTelemetry : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshProUGUI fpsText;
        [SerializeField] private TMPro.TextMeshProUGUI metricsText;

        private ProfilerRecorder _mainThreadRecorder;
        private ProfilerRecorder _drawCallsRecorder;
        private ProfilerRecorder _setPassRecorder;
        private ProfilerRecorder _gcAllocRecorder;

        private float _smoothDelta = 1f / 60f;
        private float _refreshTimer;

        public float LastFps { get; private set; }
        public float LastFrameMs { get; private set; }
        public float LastMainThreadMs { get; private set; }
        public long LastDrawCalls { get; private set; }
        public long LastSetPassCalls { get; private set; }
        public float LastGcKb { get; private set; }
        public int LastActiveTweens { get; private set; }
        public bool IsVisible => gameObject.activeInHierarchy;

        private void OnEnable()
        {
            _mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            _drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _refreshTimer = 0f;
            RefreshReadout();
        }

        private void OnDisable()
        {
            if (_mainThreadRecorder.Valid) _mainThreadRecorder.Dispose();
            if (_drawCallsRecorder.Valid) _drawCallsRecorder.Dispose();
            if (_setPassRecorder.Valid) _setPassRecorder.Dispose();
            if (_gcAllocRecorder.Valid) _gcAllocRecorder.Dispose();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _smoothDelta = Mathf.Lerp(_smoothDelta, Mathf.Max(0.0001f, dt), 0.1f);
            _refreshTimer += dt;
            if (_refreshTimer >= 0.25f)
            {
                _refreshTimer = 0f;
                RefreshReadout();
            }
        }

        public void ForceRefresh()
        {
            RefreshReadout();
        }

        private void RefreshReadout()
        {
            float fps = 1f / Mathf.Max(0.0001f, _smoothDelta);
            float frameMs = _smoothDelta * 1000f;
            float mainMs = _mainThreadRecorder.Valid ? (float)(GetRecorderAverage(_mainThreadRecorder) * 1e-6) : frameMs;
            if (mainMs <= 0f) mainMs = frameMs;
            long draws = _drawCallsRecorder.Valid ? _drawCallsRecorder.LastValue : 0;
            long setPass = _setPassRecorder.Valid ? _setPassRecorder.LastValue : 0;
            float gcKb = _gcAllocRecorder.Valid ? _gcAllocRecorder.LastValue / 1024f : 0f;
            int tweens = DOTween.TotalActiveTweens();

            LastFps = fps;
            LastFrameMs = frameMs;
            LastMainThreadMs = mainMs;
            LastDrawCalls = draws;
            LastSetPassCalls = setPass;
            LastGcKb = gcKb;
            LastActiveTweens = tweens;

            if (fpsText != null)
            {
                string col = fps >= 55f ? "#4EDE7E" : (fps >= 30f ? "#FFD466" : "#EC4856");
                fpsText.text = $"<color={col}>{fps:0} FPS</color> ({frameMs:0.0}ms)";
            }

            if (metricsText != null)
            {
                metricsText.text = $"Main {mainMs:0.0}ms | DC {draws} SP {setPass} | GC {gcKb:0.0}KB | Tw {tweens}";
            }
        }

        private static double GetRecorderAverage(ProfilerRecorder recorder)
        {
            int count = recorder.Capacity;
            if (count <= 0 || recorder.Count <= 0) return 0;
            double sum = 0;
            int samples = recorder.Count;
            for (int i = 0; i < samples; i++)
                sum += recorder.GetSample(i).Value;
            return sum / samples;
        }

        public void BindLabels(TMPro.TextMeshProUGUI fps, TMPro.TextMeshProUGUI metrics)
        {
            fpsText = fps;
            metricsText = metrics;
        }
    }
}
