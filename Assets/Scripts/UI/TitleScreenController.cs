using DG.Tweening;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-01 Title / Boot screen with animated floating crest, load bar, and pulsing TAP TO START button.
    /// </summary>
    public class TitleScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform crestRect;
        [SerializeField] private UnityEngine.UI.Image loadBarFill;
        [SerializeField] private TMPro.TextMeshProUGUI loadStatusText;
        [SerializeField] private UnityEngine.UI.Button tapToStartButton;
        [SerializeField] private TMPro.TextMeshProUGUI tapPromptText;
        [SerializeField] private TMPro.TextMeshProUGUI loadPercentText;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI subTitleText;

        private UINavigationController _nav;
        private bool _ready;
        private bool _transitioning;
        private Vector2 _crestBasePos;
        private bool _hasCrestBasePos;
        private bool _typographyApplied;

        private void Awake()
        {
            CacheCrestBasePos();
            ApplyTitleTypography();
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            CacheCrestBasePos();
            ApplyTitleTypography();
            if (tapToStartButton != null)
            {
                tapToStartButton.onClick.RemoveAllListeners();
                tapToStartButton.onClick.AddListener(HandleTapStart);
            }
        }

        public void WireRefs(
            CanvasGroup cg, RectTransform crest, UnityEngine.UI.Image barFill,
            TMPro.TextMeshProUGUI status, UnityEngine.UI.Button startBtn, TMPro.TextMeshProUGUI prompt,
            TMPro.TextMeshProUGUI percent = null, TMPro.TextMeshProUGUI title = null, TMPro.TextMeshProUGUI subTitle = null)
        {
            canvasGroup = cg;
            crestRect = crest;
            loadBarFill = barFill;
            loadStatusText = status;
            tapToStartButton = startBtn;
            tapPromptText = prompt;
            loadPercentText = percent;
            titleText = title;
            subTitleText = subTitle;
        }

        public void Show()
        {
            _ready = false;
            _transitioning = false;
            CacheCrestBasePos();
            ApplyTitleTypography();

            if (tapToStartButton != null)
                tapToStartButton.interactable = true;

            UITweenHelper.FadeInPanel(canvasGroup, 0.28f);

            if (crestRect != null)
            {
                crestRect.DOKill();
                crestRect.anchoredPosition = _crestBasePos;
                UITweenHelper.FloatLoop(crestRect, 10f, 2.4f);
            }

            if (loadBarFill != null)
            {
                loadBarFill.DOKill();
                loadBarFill.fillAmount = 0f;
                if (loadStatusText != null) loadStatusText.text = "CALIBRATING HEX SKIES...";
                if (loadPercentText != null) loadPercentText.text = "0%";
                loadBarFill.DOFillAmount(1f, 0.75f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
                    .OnUpdate(() =>
                    {
                        if (loadPercentText != null && loadBarFill != null)
                            loadPercentText.text = $"{Mathf.RoundToInt(loadBarFill.fillAmount * 100f)}%";
                    })
                    .OnComplete(() =>
                    {
                        _ready = true;
                        if (loadPercentText != null) loadPercentText.text = "100%";
                        if (loadStatusText != null) loadStatusText.text = "READY  •  v0.1 DEMO";
                    });
            }
            else
            {
                _ready = true;
                if (loadPercentText != null) loadPercentText.text = "100%";
                if (loadStatusText != null) loadStatusText.text = "READY  •  v0.1 DEMO";
            }

            if (tapPromptText != null)
            {
                tapPromptText.DOKill();
                tapPromptText.color = UIPalette.GoldLight;
                tapPromptText.DOFade(0.76f, 0.95f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void Hide()
        {
            if (crestRect != null) crestRect.DOKill();
            if (loadBarFill != null) loadBarFill.DOKill();
            if (tapPromptText != null) tapPromptText.DOKill();
            UITweenHelper.FadeOutPanel(canvasGroup, 0.18f);
        }

        private void HandleTapStart()
        {
            if (_transitioning) return;
            _transitioning = true;

            if (tapToStartButton != null)
                tapToStartButton.interactable = false;

            if (!_ready && loadBarFill != null)
            {
                loadBarFill.DOComplete();
                _ready = true;
            }

            UITweenHelper.PunchButton(tapToStartButton != null ? tapToStartButton.transform : transform, 0.06f, 0.16f);
            _nav?.ShowScreen(UIScreenId.UI02_Lobby);
        }

        private void CacheCrestBasePos()
        {
            if (!_hasCrestBasePos && crestRect != null)
            {
                _crestBasePos = crestRect.anchoredPosition;
                _hasCrestBasePos = true;
            }
        }

        private void ApplyTitleTypography()
        {
            if (_typographyApplied || !Application.isPlaying) return;
            _typographyApplied = true;
            ApplyUnderlay(titleText, 0.35f, -0.45f, 0.35f, 0.15f);
            ApplyUnderlay(subTitleText, 0.25f, -0.35f, 0.30f, 0.10f);
        }

        private static void ApplyUnderlay(TMPro.TextMeshProUGUI tmp, float offsetX, float offsetY, float softness, float dilate)
        {
            if (tmp == null) return;
            Material mat = tmp.fontMaterial;
            if (mat == null) return;
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", new Color(0.02f, 0.05f, 0.12f, 0.88f));
            mat.SetFloat("_UnderlayOffsetX", offsetX);
            mat.SetFloat("_UnderlayOffsetY", offsetY);
            mat.SetFloat("_UnderlaySoftness", softness);
            mat.SetFloat("_UnderlayDilate", dilate);
        }
    }
}
