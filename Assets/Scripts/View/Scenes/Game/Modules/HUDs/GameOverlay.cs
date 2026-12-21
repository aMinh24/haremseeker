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
        public GameHelper Helper { get; private set; }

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
            yield return new WaitForEndOfFrame();
            _warningAlert.Render(turnLeft);
            StartCoroutine(_warningAlert.Toggle(true));
            yield return new WaitForEndOfFrame();
            yield return ToggleBackdrop(true);
            yield return new WaitForEndOfFrame();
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
            if($"{_phaseSa?.skeletonAnimation}" != "null")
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
        
            _phaseParticlePrefab.SetActive(false);
            _overlayCanvas.SetActive(false);
        
            if (_phaseSa == null) return;
            _phaseSa.SetLayerSortingOrder("Hidden", 1);
            _phaseSa.setRenderLayer("Default");
            _phaseSa.Destroy();
            _phaseSa = null;
        }
        
         public IEnumerator SetPhase(GamePhases phase, bool forceHide = false, int turn = -1, bool shouldDisableOverlayCamera = true)
            {
                // if (phase == GamePhases.CommandPhase && game01 != null) game01.CurrentTurn++;
        
                // StopTimer();
                // readyBtn.SetActive(false);
                // SetEndTurnGrayscale(true);
                // textTimer.text = "";
        
                // 🤔
                // if (phase == GamePhases.CommandPhase) yield return Helper.Delay(0.3f);
                // 👇 Init phase label spine
                // InitPhaseSpine(phase);
                yield return SpawnPhaseSpine(phase,turn);
                
                // 🤔
                // game01?.showAstronomyTower(false);
                // game01?.showAstronomyLight(0);
        
                switch (phase)
                {
                    case GamePhases.DefeatPhase:
                    case GamePhases.WaveClearedPhase:
                    case GamePhases.VictoryPhase:
                    {
                        yield return Helper.Delay(0.25f);
                        _endGameParticlePrefab.SetActive(true);
                        yield return new WaitForEndOfFrame();
                        
                        yield return ToggleBackdrop(true, duration: .3f);
                        yield return Helper.Delay(1.1f);
        
                        if (forceHide)
                        {
                            DestroyPhaseSpine();
                            _phaseParticlePrefab.SetActive(false);
                            yield return ToggleBackdrop(false);
                        }
                        
                        break;
                    }
                    default:
                    {
                        yield return Helper.Delay(0.25f);
                        _phaseParticlePrefab.SetActive(true);
                        yield return new WaitForEndOfFrame();
                        
                        yield return ToggleBackdrop(true, duration: .3f);
                        yield return Helper.Delay(1.1f);
                        
                        _phaseParticlePrefab.SetActive(false);
                        yield return ToggleBackdrop(false, shouldDisableOverlayCamera: shouldDisableOverlayCamera);
                        
                        // 🤔
                        // game01?.showAstronomyTower(true);
                        // game01?.showAstronomyLight(1, 0.5f);
                        // HidePhase(shouldDestroy: true);
                        DestroyPhaseSpine();
                        break;
                    }
                }
            }

            public void DestroyPhaseSpine()
            {
                if (_phaseSa != null)
                {
                    _phaseSa.Destroy();
                }

                foreach (var subPhaseSa in _subPhaseSas)
                {
                    subPhaseSa.Destroy();
                }
            }

            public IEnumerator SpawnPhaseSpine(GamePhases phase, int turn = -1)
            {
                DestroyPhaseSpine();
                _phaseSa = new SpineAnimator(_phaseSdas[(int)phase], _overlayCanvas.transform);
                _phaseSa.skeletonAnimation.transform.localScale = Vector3.one * _phaseSpineScaling;
                _phaseSa.SetLayerSortingOrder("HID", 1);
                _phaseSa.Reload();
                _phaseSa.setRenderLayer("NoFocusCamera");
                _phaseSa.SetAnimation(0, false);

                if (phase == GamePhases.ActionPhase && turn > 0)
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

                yield return null;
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
            _overlayCamera.gameObject.SetActive(true);
            var universalAdditionalCameraData = Camera.main.GetUniversalAdditionalCameraData();
            universalAdditionalCameraData.renderPostProcessing = true;
            _volumes.ForEach(v => v.weight = 0);
            blurringVolume ??= _phaseBlurringVolume;
            var startValue = isBlurring ? 0 : _blurAmount;
            var endValue = isBlurring ? _blurAmount : 0;

            if (_currentBlurringAnimation != null)
            {
                _currentBlurringAnimation.Kill();
            }
            _currentBlurringAnimation = DOTween.To(() => startValue, x => startValue = x, endValue, duration)
                .OnUpdate(() =>
                {
                    blurringVolume.weight = startValue;
                })
                .OnComplete(() =>
                {
                    onComplete?.Invoke();
                    if (isBlurring) return;
                    universalAdditionalCameraData.renderPostProcessing = false;
                    if (shouldDisableOverlayCamera) _overlayCamera.gameObject.SetActive(false);
                })
                .SetEase(isBlurring ? Ease.OutQuad : Ease.Linear);
        
        }

    }
}