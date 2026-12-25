using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Game.Interfaces;
using NaughtyAttributes;
using Spine.Unity;
using Spine.Unity.Examples;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Managers
{
    public class GameOverlay : MonoBehaviour, IGameComponent
    {
        public bool IsOk { get; private set; } = false;
        
        [SerializeField] private GameLoading _loadingOverlay;
        public ColorAnimate _blackBG;

        [Header("Phases")] [SerializeField] private TextMeshProUGUI _debugPhaseText;
        private SpineAnimator _phaseSa;
        private List<SpineAnimator> _subPhaseSas = new List<SpineAnimator>();
        private readonly Dictionary<GamePhases, SpineAnimator> _prewarmedEndSpines = new Dictionary<GamePhases, SpineAnimator>();
        [SerializeField] private  List<SkeletonDataAsset> _phaseSdas;
        [SerializeField] private SkeletonDataAsset _phaseTurnSda;
        [SerializeField] private GameObject _phaseParticlePrefab; // Command/Action phase
        [SerializeField] private GameObject _endGameParticlePrefab; // Victory/Defeat phase
        [SerializeField] private GameObject _overlayCanvas;
        [SerializeField] private WarningAlert _warningAlert;
        
        [Header("Cameras/Volumes")]
        [SerializeField] private Volume _phaseBlurringVolume;
        [SerializeField] private List<Volume> _volumes = new List<Volume>();
        [SerializeField] private Camera _overlayCamera;

        [Header("Config")] 
        [SerializeField] private float _blurAmount = 0.75f;
        [SerializeField] private float _phaseSpineScaling = 100f;

        private Tween _currentBlurringAnimation = null;
        private Tween _blackBgTween = null;
        public GameHelper Helper { get; private set; }

        public void PrewarmEndPhaseSpines()
        {
            if (_phaseSdas == null || _overlayCanvas == null) return;

            PrewarmEndPhaseSpine(GamePhases.VictoryPhase);
            PrewarmEndPhaseSpine(GamePhases.DefeatPhase);
        }

        private void PrewarmEndPhaseSpine(GamePhases phase)
        {
            if (_prewarmedEndSpines.TryGetValue(phase, out var existing))
            {
                if (existing?.skeletonAnimation != null)
                {
                    return;
                }
                _prewarmedEndSpines.Remove(phase);
            }

            var sa = CreatePhaseSpine(phase);
            if (sa?.skeletonAnimation == null) return;

            sa.skeletonAnimation.gameObject.SetActive(false);
            _prewarmedEndSpines[phase] = sa;
        }

        private SpineAnimator CreatePhaseSpine(GamePhases phase)
        {
            var idx = (int)phase;
            if (_phaseSdas == null || _overlayCanvas == null || idx < 0 || idx >= _phaseSdas.Count || _phaseSdas[idx] == null)
            {
                return null;
            }

            var sa = new SpineAnimator(_phaseSdas[idx], _overlayCanvas.transform);
            if (sa.skeletonAnimation == null) return null;

            sa.skeletonAnimation.transform.localScale = Vector3.one * _phaseSpineScaling;
            sa.SetLayerSortingOrder("HID", 1);
            sa.Reload();
            sa.setRenderLayer("NoFocusCamera");
            return sa;
        }

        private bool IsPrewarmedEndSpine(SpineAnimator sa)
        {
            if (sa == null) return false;
            foreach (var cached in _prewarmedEndSpines.Values)
            {
                if (ReferenceEquals(cached, sa)) return true;
            }
            return false;
        }

        private void FadeBlackBgNonBlocking(float targetAlpha, float duration)
        {
            if (_blackBG == null) return;

            _blackBgTween?.Kill();
            _blackBgTween = null;

            if (targetAlpha > 0f)
            {
                _blackBG.gameObject.SetActive(true);
            }

            if (_blackBG.imageObject != null)
            {
                var c = _blackBG.imageObject.color;
                c.a = targetAlpha > 0f ? 0f : c.a;
                _blackBG.imageObject.color = c;
                _blackBgTween = _blackBG.imageObject.DOFade(targetAlpha, duration)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        if (targetAlpha <= 0f && _blackBG != null) _blackBG.gameObject.SetActive(false);
                    });
            }
            else if (_blackBG.spriteRenderer != null)
            {
                var c = _blackBG.spriteRenderer.color;
                c.a = targetAlpha > 0f ? 0f : c.a;
                _blackBG.spriteRenderer.color = c;
                _blackBgTween = _blackBG.spriteRenderer.DOFade(targetAlpha, duration)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        if (targetAlpha <= 0f && _blackBG != null) _blackBG.gameObject.SetActive(false);
                    });
            }
            else
            {
                _blackBG.minAlpha = 0f;
                _blackBG.maxAlpha = Math.Max(targetAlpha, 0.85f);
                _blackBG.duration = duration;
                if (targetAlpha > 0f) _blackBG.show();
                else _blackBG.hide();
            }
        }

        private void OnDestroy()
        {
            _currentBlurringAnimation?.Kill();
            _currentBlurringAnimation = null;
            _blackBgTween?.Kill();
            _blackBgTween = null;

            if (_phaseSa != null && !IsPrewarmedEndSpine(_phaseSa))
            {
                _phaseSa.Destroy();
            }
            _phaseSa = null;

            foreach (var subPhaseSa in _subPhaseSas)
            {
                subPhaseSa?.Destroy();
            }
            _subPhaseSas.Clear();

            foreach (var cached in _prewarmedEndSpines.Values)
            {
                cached?.Destroy();
            }
            _prewarmedEndSpines.Clear();
        }

        [Button("Test something")]
        private void TestButton()
        {
            StartCoroutine(SetPhase(GamePhases.ActionPhase, turn: 9));
        }

        [Button("Test warning")]
        private void TestWarning()
        {
            StartCoroutine(ToggleOverplayingAlert());
        }
        
        public void Init(Game01 game01, GameHelper helper)
        {
            Logger.ValidInfo("OVERLAY", "Loaded");
            // GetCameraVolumes();
            IsOk = true;
            Helper = helper;
        }

        public IEnumerator ToggleLoading(bool isLoading)
        {
            if (isLoading) yield return _loadingOverlay.Show();
            else StartCoroutine(_loadingOverlay.Hide());
        }

        public IEnumerator ToggleOverplayingAlert(int turnLeft = 0)
        {
            // yield return ToggleBackdrop(true, duration: .3f);
            // yield return Helper.Delay(1.1f);
            yield return null;
            _warningAlert.Render(turnLeft);
            StartCoroutine(_warningAlert.Toggle(true));
            yield return null;
            yield return ToggleBackdrop(true);
            yield return null;
            yield return Helper.Delay(0.8f);
            
            StartCoroutine(_warningAlert.Toggle(false));
            yield return ToggleBackdrop(false);
        }
        
        public IEnumerator ToggleBackdrop(bool isShow, float blurValue = 1.0f, float blackAlpha = 0.85f, float startBlackAlpha = 0.0f, float duration = 0.3f,  bool shouldDisableOverlayCamera = true)
        {   
            if (isShow)
            {
                _blackBG.gameObject.SetActive(true);
                _blackBG.minAlpha = startBlackAlpha;
                _blackBG.maxAlpha = blackAlpha;
                _blackBG.duration = duration;
                _blackBG.show();
                ToggleBlur(true, duration: duration, shouldDisableOverlayCamera: shouldDisableOverlayCamera);
                yield return Helper.Delay(duration);
                // game01?.Pause(true);
            }
            else
            {
                _blackBG.duration = duration;
                _blackBG.maxAlpha = blackAlpha;
                // game01?.Pause(false);
                _blackBG.hide();
                ToggleBlur(false, duration: duration, shouldDisableOverlayCamera: shouldDisableOverlayCamera);
                yield return Helper.Delay(duration);
                _blackBG.gameObject.SetActive(false);
            }
        }
        
        public void HidePhase(float duration = 2.0f, bool shouldDestroy = false)
        {
            var isPrewarmed = IsPrewarmedEndSpine(_phaseSa);
            if (!isPrewarmed && $"{_phaseSa?.skeletonAnimation}" != "null")
            {
                var skeletonAnim = _phaseSa?.skeletonAnimation;
                var skeletonRTF = skeletonAnim?.gameObject?.GetComponent<SkeletonRenderTextureFadeout>();
                if (skeletonRTF != null)
                {
                    skeletonRTF.fadeoutSeconds = duration;
                    skeletonRTF.enabled = true;
                }
            }

            if (!shouldDestroy) return;
        
            if (_phaseParticlePrefab != null) _phaseParticlePrefab.SetActive(false);
            if (_endGameParticlePrefab != null) _endGameParticlePrefab.SetActive(false);
            if (_overlayCanvas != null) _overlayCanvas.SetActive(false);
        
            if (_phaseSa == null) return;
            if (isPrewarmed)
            {
                if (_phaseSa.skeletonAnimation != null)
                {
                    _phaseSa.skeletonAnimation.gameObject.SetActive(false);
                }
            }
            else
            {
                _phaseSa.SetLayerSortingOrder("Hidden", 1);
                _phaseSa.setRenderLayer("Default");
                _phaseSa.Destroy();
            }
            _phaseSa = null;
        }
        
         public void SetPhaseEndImmediate(GamePhases phase, bool forceHide = false, int turn = -1)
            {
                SpawnPhaseSpineImmediate(phase, turn);
                if (_overlayCamera != null) _overlayCamera.gameObject.SetActive(true);
                if (_endGameParticlePrefab != null) _endGameParticlePrefab.SetActive(true);
                FadeBlackBgNonBlocking(0.85f, 0.15f);

                if (forceHide)
                {
                    DestroyPhaseSpine();
                    if (_phaseParticlePrefab != null) _phaseParticlePrefab.SetActive(false);
                    if (_endGameParticlePrefab != null) _endGameParticlePrefab.SetActive(false);
                    FadeBlackBgNonBlocking(0f, 0.15f);
                }
            }

         public IEnumerator SetPhase(GamePhases phase, bool forceHide = false, int turn = -1, bool shouldDisableOverlayCamera = true)
            {
                switch (phase)
                {
                    case GamePhases.DefeatPhase:
                    case GamePhases.WaveClearedPhase:
                    case GamePhases.VictoryPhase:
                    {
                        SetPhaseEndImmediate(phase, forceHide, turn);
                        yield break;
                    }
                    default:
                    {
                        yield return SpawnPhaseSpine(phase, turn);
                        yield return Helper.Delay(0.25f);
                        if (_phaseParticlePrefab != null) _phaseParticlePrefab.SetActive(true);
                        yield return null;
                        
                        yield return ToggleBackdrop(true, duration: .3f);
                        yield return Helper.Delay(1.1f);
                        
                        if (_phaseParticlePrefab != null) _phaseParticlePrefab.SetActive(false);
                        yield return ToggleBackdrop(false, shouldDisableOverlayCamera: shouldDisableOverlayCamera);
                        
                        DestroyPhaseSpine();
                        break;
                    }
                }
            }

            public void DestroyPhaseSpine()
            {
                if (_phaseSa != null)
                {
                    if (IsPrewarmedEndSpine(_phaseSa))
                    {
                        if (_phaseSa.skeletonAnimation != null)
                        {
                            _phaseSa.skeletonAnimation.gameObject.SetActive(false);
                        }
                        else
                        {
                            GamePhases? deadKey = null;
                            foreach (var kvp in _prewarmedEndSpines)
                            {
                                if (ReferenceEquals(kvp.Value, _phaseSa))
                                {
                                    deadKey = kvp.Key;
                                    break;
                                }
                            }
                            if (deadKey.HasValue) _prewarmedEndSpines.Remove(deadKey.Value);
                        }
                    }
                    else
                    {
                        _phaseSa.Destroy();
                    }
                    _phaseSa = null;
                }

                foreach (var subPhaseSa in _subPhaseSas)
                {
                    subPhaseSa?.Destroy();
                }
                _subPhaseSas.Clear();
            }

            public IEnumerator SpawnPhaseSpine(GamePhases phase, int turn = -1)
            {
                SpawnPhaseSpineImmediate(phase, turn);
                yield return null;
            }

            private void SpawnPhaseSpineImmediate(GamePhases phase, int turn = -1)
            {
                DestroyPhaseSpine();
                if (_overlayCanvas != null && !_overlayCanvas.activeSelf)
                {
                    _overlayCanvas.SetActive(true);
                }

                if (_prewarmedEndSpines.TryGetValue(phase, out var cached))
                {
                    if (cached?.skeletonAnimation != null)
                    {
                        _phaseSa = cached;
                        _phaseSa.skeletonAnimation.gameObject.SetActive(true);
                        _phaseSa.SetLayerSortingOrder("HID", 1);
                        _phaseSa.setRenderLayer("NoFocusCamera");
                        _phaseSa.SetAnimation(0, false);
                    }
                    else
                    {
                        _prewarmedEndSpines.Remove(phase);
                    }
                }

                if (_phaseSa == null)
                {
                    _phaseSa = CreatePhaseSpine(phase);
                    if (_phaseSa?.skeletonAnimation != null)
                    {
                        _phaseSa.SetAnimation(0, false);
                    }
                }

                if (phase == GamePhases.ActionPhase && turn > 0 && _phaseTurnSda != null && _overlayCanvas != null)
                {
                    Logger.Info("Init digit spines");
                    var turnSa = new SpineAnimator(_phaseTurnSda, _overlayCanvas.transform);
                    turnSa.skeletonAnimation.transform.localScale = Vector3.one * _phaseSpineScaling;
                    turnSa.setSkin("Turn");
                    turnSa.SetAnimation(0, false);
                    turnSa.SetLayerSortingOrder("HID", 1);
                    turnSa.Reload();
                    turnSa.setRenderLayer("NoFocusCamera");
                    
                    _subPhaseSas.Add(turnSa);
                    var charArray = turn.ToString().ToCharArray();
                    for (var i=0; i < charArray.Length; i++)
                    {
                        var digit = charArray[i];
                        var digitSa = new SpineAnimator(_phaseTurnSda, _overlayCanvas.transform);
                        digitSa.skeletonAnimation.transform.localScale = Vector3.one * _phaseSpineScaling;
                        digitSa.skeletonAnimation.transform.Translate(new Vector3(i*0.18f, 0 , 0));
                        digitSa.setSkin(digit.ToString());
                        digitSa.SetAnimation(0, false);
                        digitSa.Reload();
                        digitSa.SetLayerSortingOrder("HID", 1);
                        digitSa.setRenderLayer("NoFocusCamera");
                        _subPhaseSas.Add(digitSa);
                    }

                }
            }
         
            public IEnumerator ShowInfoText(string text)
            {
                yield return ToggleBackdrop(true);
                _debugPhaseText.gameObject.SetActive(true);
                _debugPhaseText.text = text;
            
                yield return Helper.Delay(1f);
                yield return ToggleBackdrop(false);
                _debugPhaseText.gameObject.SetActive(false);
            }
        
        public void ToggleBlur(
            bool isBlurring, 
            Volume blurringVolume = null, 
            float duration = 0.3f, 
            Action onComplete = null, 
            bool shouldDisableOverlayCamera = true)
        {
            blurringVolume ??= _phaseBlurringVolume;
            var mainCam = Camera.main;
            var universalAdditionalCameraData = mainCam != null ? mainCam.GetUniversalAdditionalCameraData() : null;

            if (!isBlurring && (mainCam == null || universalAdditionalCameraData == null ||
                                (!universalAdditionalCameraData.renderPostProcessing &&
                                 (blurringVolume == null || Mathf.Approximately(blurringVolume.weight, 0f)))))
            {
                if (_currentBlurringAnimation != null)
                {
                    _currentBlurringAnimation.Kill();
                    _currentBlurringAnimation = null;
                }
                if (shouldDisableOverlayCamera && _overlayCamera != null)
                {
                    _overlayCamera.gameObject.SetActive(false);
                }
                onComplete?.Invoke();
                return;
            }

            if (mainCam == null || universalAdditionalCameraData == null || blurringVolume == null)
            {
                if (!isBlurring && shouldDisableOverlayCamera && _overlayCamera != null)
                {
                    _overlayCamera.gameObject.SetActive(false);
                }
                onComplete?.Invoke();
                return;
            }

            if (_overlayCamera != null) _overlayCamera.gameObject.SetActive(true);
            universalAdditionalCameraData.renderPostProcessing = true;
            _volumes?.ForEach(v => { if (v != null) v.weight = 0; });
            var startValue = isBlurring ? 0 : _blurAmount;
            var endValue = isBlurring ? _blurAmount : 0;

            if (_currentBlurringAnimation != null)
            {
                _currentBlurringAnimation.Kill();
            }
            _currentBlurringAnimation = DOTween.To(() => startValue, x => startValue = x, endValue, duration)
                .OnUpdate(() =>
                {
                    if (blurringVolume != null) blurringVolume.weight = startValue;
                })
                .OnComplete(() =>
                {
                    onComplete?.Invoke();
                    if (isBlurring) return;
                    if (universalAdditionalCameraData != null) universalAdditionalCameraData.renderPostProcessing = false;
                    if (shouldDisableOverlayCamera && _overlayCamera != null) _overlayCamera.gameObject.SetActive(false);
                })
                .SetEase(isBlurring ? Ease.OutQuad : Ease.Linear);
        
        }

    }
}