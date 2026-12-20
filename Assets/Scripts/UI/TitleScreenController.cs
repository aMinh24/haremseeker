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
        [SerializeField] private UnityEngine.UI.Image bottomFadeImage;

        private UINavigationController _nav;
        private bool _ready;
        private bool _transitioning;
        private Vector2 _crestBasePos;
        private bool _hasCrestBasePos;
        private bool _typographyApplied;
        private Texture2D _bottomGradTex;
        private Sprite _bottomGradSprite;

        private void Awake()
        {
            CacheCrestBasePos();
            EnsureBottomGradient();
            ApplyTitleTypography();
        }

        private void OnDestroy()
        {
            if (_bottomGradSprite != null)
            {
                Destroy(_bottomGradSprite);
                _bottomGradSprite = null;
            }
            if (_bottomGradTex != null)
            {
                Destroy(_bottomGradTex);
                _bottomGradTex = null;
            }
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            CacheCrestBasePos();
            EnsureBottomGradient();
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
            TMPro.TextMeshProUGUI percent = null, TMPro.TextMeshProUGUI title = null, TMPro.TextMeshProUGUI subTitle = null,
            UnityEngine.UI.Image bottomFade = null)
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
            bottomFadeImage = bottomFade;
        }

        public void Show()
        {
            _ready = false;
            _transitioning = false;
            CacheCrestBasePos();
            EnsureBottomGradient();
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

        private void EnsureBottomGradient()
        {
            if (bottomFadeImage == null || _bottomGradTex != null || !Application.isPlaying) return;
            const int height = 128;
            _bottomGradTex = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                name = "TitleBottomFadeTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[height];
            for (int y = 0; y < height; y++)
            {
                float t = 1f - (y / (float)(height - 1));
                float alpha = 0.90f * Mathf.Pow(t, 1.45f);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                pixels[y] = new Color32(5, 11, 24, a);
            }
            _bottomGradTex.SetPixels32(pixels);
            _bottomGradTex.Apply(false, false);

            _bottomGradSprite = Sprite.Create(_bottomGradTex, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f);
            _bottomGradSprite.name = "TitleBottomFadeSprite";
            bottomFadeImage.sprite = _bottomGradSprite;
            bottomFadeImage.type = UnityEngine.UI.Image.Type.Simple;
            bottomFadeImage.preserveAspect = false;
            bottomFadeImage.color = Color.white;

            for (int i = 0; i < bottomFadeImage.transform.childCount; i++)
                bottomFadeImage.transform.GetChild(i).gameObject.SetActive(false);
        }

        private void ApplyTitleTypography()
        {
            if (_typographyApplied || !Application.isPlaying) return;
            _typographyApplied = true;
            ApplyCrispTextStyle(titleText, 0.12f, 0.28f, new Color32(6, 14, 28, 255),
                new Color(0.015f, 0.035f, 0.09f, 0.96f), 0.38f, -0.62f, 0.24f, 0.26f);
            ApplyCrispTextStyle(subTitleText, 0.04f, 0.22f, new Color32(6, 14, 28, 255),
                new Color(0.015f, 0.035f, 0.09f, 0.92f), 0.25f, -0.42f, 0.25f, 0.16f);
            ApplyCrispTextStyle(tapPromptText, 0.06f, 0.20f, new Color32(4, 10, 22, 255),
                new Color(0.01f, 0.03f, 0.08f, 0.92f), 0.22f, -0.38f, 0.24f, 0.14f);
            ApplyCrispTextStyle(loadPercentText, 0.06f, 0.24f, new Color32(4, 10, 22, 255),
                new Color(0.01f, 0.03f, 0.08f, 0.95f), 0.22f, -0.35f, 0.22f, 0.16f);
            ApplyCrispTextStyle(loadStatusText, 0.04f, 0.16f, new Color32(4, 10, 22, 255),
                new Color(0.01f, 0.03f, 0.08f, 0.88f), 0.18f, -0.30f, 0.22f, 0.10f);
        }

        private static void ApplyCrispTextStyle(
            TMPro.TextMeshProUGUI tmp,
            float faceDilate, float outlineWidth, Color32 outlineColor,
            Color underlayColor, float offsetX, float offsetY, float softness, float underlayDilate)
        {
            if (tmp == null) return;
            tmp.outlineWidth = outlineWidth;
            tmp.outlineColor = outlineColor;
            Material mat = tmp.fontMaterial;
            if (mat == null) return;
            mat.SetFloat("_FaceDilate", faceDilate);
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetColor("_OutlineColor", outlineColor);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", underlayColor);
            mat.SetFloat("_UnderlayOffsetX", offsetX);
            mat.SetFloat("_UnderlayOffsetY", offsetY);
            mat.SetFloat("_UnderlaySoftness", softness);
            mat.SetFloat("_UnderlayDilate", underlayDilate);
            tmp.UpdateMeshPadding();
        }
    }
}
