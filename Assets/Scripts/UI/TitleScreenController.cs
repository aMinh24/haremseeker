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
        private Font _fantasyOsFont;
        private TMPro.TMP_FontAsset _fantasyTmpFont;
        private Material _fantasyTmpMat;
        private TMPro.TMP_FontAsset _packagedFallbackFont;
        private Material _packagedFallbackMat;
        private bool _forcePackagedFallback;

        public void SetForcePackagedFallback(bool forceFallback)
        {
            _forcePackagedFallback = forceFallback;
            _typographyApplied = false;
            ApplyTitleTypography();
        }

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
            if (_fantasyTmpMat != null)
            {
                Destroy(_fantasyTmpMat);
                _fantasyTmpMat = null;
            }
            if (_fantasyTmpFont != null)
            {
                Destroy(_fantasyTmpFont);
                _fantasyTmpFont = null;
            }
            if (_fantasyOsFont != null)
            {
                Destroy(_fantasyOsFont);
                _fantasyOsFont = null;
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
            if (bottomFadeImage == null || !Application.isPlaying) return;
            // Remove any leftover edit-mode strip children if present
            for (int i = 0; i < bottomFadeImage.transform.childCount; i++)
                bottomFadeImage.transform.GetChild(i).gameObject.SetActive(false);

            // Use the approved pre-dithered ui_bottom_fade Sprite when assigned by UIBuilder;
            // generate runtime 1x128 gradient only as a fallback.
            if (bottomFadeImage.sprite != null)
            {
                bottomFadeImage.type = UnityEngine.UI.Image.Type.Simple;
                bottomFadeImage.preserveAspect = false;
                bottomFadeImage.color = Color.white;
                return;
            }

            if (_bottomGradTex != null) return;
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
        }

        private void ApplyTitleTypography()
        {
            if (_typographyApplied || !Application.isPlaying) return;
            _typographyApplied = true;

            if (_packagedFallbackFont == null && titleText != null)
            {
                _packagedFallbackFont = titleText.font;
                _packagedFallbackMat = titleText.fontSharedMaterial;
            }

            if (TryBuildFantasySerifFont() && titleText != null)
            {
                _fantasyTmpMat = new Material(_fantasyTmpFont.material) { name = "FantasySerifTitleMat" };
                _fantasyTmpMat.SetTexture(TMPro.ShaderUtilities.ID_MainTex, _fantasyTmpFont.atlasTexture);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_TextureWidth, _fantasyTmpFont.atlasWidth);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_TextureHeight, _fantasyTmpFont.atlasHeight);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_GradientScale, _fantasyTmpFont.atlasPadding + 1);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_FaceDilate, 0.08f);
                _fantasyTmpMat.EnableKeyword("OUTLINE_ON");
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_OutlineWidth, 0.24f);
                _fantasyTmpMat.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, new Color32(6, 14, 28, 255));
                _fantasyTmpMat.EnableKeyword("UNDERLAY_ON");
                _fantasyTmpMat.SetColor(TMPro.ShaderUtilities.ID_UnderlayColor, new Color(0.01f, 0.025f, 0.07f, 0.98f));
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_UnderlayOffsetX, 0.36f);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_UnderlayOffsetY, -0.58f);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_UnderlaySoftness, 0.22f);
                _fantasyTmpMat.SetFloat(TMPro.ShaderUtilities.ID_UnderlayDilate, 0.22f);

                titleText.enabled = false;
                titleText.font = _fantasyTmpFont;
                titleText.fontSharedMaterial = _fantasyTmpMat;
                titleText.enabled = true;
                titleText.ForceMeshUpdate(true, true);
                Canvas.ForceUpdateCanvases();
            }
            else if (titleText != null && _packagedFallbackFont != null)
            {
                // Guaranteed mobile fallback using packaged LiberationSans SDF asset
                titleText.font = _packagedFallbackFont;
                if (_packagedFallbackMat != null) titleText.fontSharedMaterial = _packagedFallbackMat;
                ApplyCrispTextStyle(titleText, 0.12f, 0.28f, new Color32(6, 14, 28, 255),
                    new Color(0.01f, 0.025f, 0.07f, 0.98f), 0.38f, -0.62f, 0.22f, 0.26f);
            }

            ApplyCrispTextStyle(subTitleText, 0.12f, 0.40f, new Color32(4, 10, 24, 255),
                new Color(0.004f, 0.012f, 0.038f, 1.0f), 0.34f, -0.56f, 0.24f, 0.44f);
            if (subTitleText != null) subTitleText.color = new Color32(246, 251, 255, 255);
            ApplyCrispTextStyle(tapPromptText, 0.06f, 0.24f, new Color32(4, 10, 22, 255),
                new Color(0.01f, 0.03f, 0.08f, 0.96f), 0.22f, -0.40f, 0.22f, 0.20f);
            ApplyCrispTextStyle(loadPercentText, 0.12f, 0.42f, new Color32(4, 10, 24, 255),
                new Color(0.004f, 0.012f, 0.038f, 1.0f), 0.32f, -0.50f, 0.22f, 0.44f);
            if (loadPercentText != null) loadPercentText.color = new Color32(255, 249, 222, 255);
            ApplyCrispTextStyle(loadStatusText, 0.05f, 0.20f, new Color32(4, 10, 22, 255),
                new Color(0.01f, 0.03f, 0.08f, 0.92f), 0.18f, -0.32f, 0.22f, 0.14f);
        }

        private bool TryBuildFantasySerifFont()
        {
            if (_forcePackagedFallback) return false;
            if (_fantasyTmpFont != null) return true;
            try
            {
                string[] winFontCandidates =
                {
                    @"C:\Windows\Fonts\palab.ttf",
                    @"C:\Windows\Fonts\constanb.ttf",
                    @"C:\Windows\Fonts\georgiab.ttf",
                    @"C:\Windows\Fonts\pala.ttf"
                };
                for (int i = 0; i < winFontCandidates.Length; i++)
                {
                    if (System.IO.File.Exists(winFontCandidates[i]))
                    {
                        _fantasyOsFont = new Font(winFontCandidates[i]);
                        break;
                    }
                }
                if (_fantasyOsFont == null)
                {
                    _fantasyOsFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Palatino Linotype Bold", "Palatino Linotype", "Noto Serif", "Droid Serif", "Georgia Bold", "serif" }, 72);
                }
                if (_fantasyOsFont == null) return false;

                var candidate = TMPro.TMP_FontAsset.CreateFontAsset(_fantasyOsFont);
                if (candidate == null || candidate.material == null || candidate.atlasTexture == null)
                {
                    if (candidate != null) Destroy(candidate);
                    return false;
                }

                string sample = titleText != null && !string.IsNullOrEmpty(titleText.text) ? titleText.text : "HAREMSEEKER";
                if (!candidate.TryAddCharacters(sample, out string missing) || !string.IsNullOrEmpty(missing))
                {
                    Destroy(candidate);
                    return false;
                }

                candidate.name = "FantasySerifDynamicTMP";
                _fantasyTmpFont = candidate;
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[TitleScreenController] Using packaged fallback font instead of OS serif: {ex.Message}");
                return false;
            }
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
