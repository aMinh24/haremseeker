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

        private UINavigationController _nav;
        private bool _ready;

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (tapToStartButton != null)
            {
                tapToStartButton.onClick.RemoveAllListeners();
                tapToStartButton.onClick.AddListener(HandleTapStart);
            }
        }

        public void WireRefs(
            CanvasGroup cg, RectTransform crest, UnityEngine.UI.Image barFill,
            TMPro.TextMeshProUGUI status, UnityEngine.UI.Button startBtn, TMPro.TextMeshProUGUI prompt)
        {
            canvasGroup = cg;
            crestRect = crest;
            loadBarFill = barFill;
            loadStatusText = status;
            tapToStartButton = startBtn;
            tapPromptText = prompt;
        }

        public void Show()
        {
            _ready = false;
            UITweenHelper.FadeInPanel(canvasGroup, 0.28f);

            if (crestRect != null)
            {
                crestRect.DOKill();
                crestRect.anchoredPosition = new Vector2(crestRect.anchoredPosition.x, 120f);
                UITweenHelper.FloatLoop(crestRect, 12f, 2.2f);
            }

            if (loadBarFill != null)
            {
                loadBarFill.DOKill();
                loadBarFill.fillAmount = 0f;
                if (loadStatusText != null) loadStatusText.text = "CALIBRATING HEX SKIES...";
                loadBarFill.DOFillAmount(1f, 0.75f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
                    .OnComplete(() =>
                    {
                        _ready = true;
                        if (loadStatusText != null) loadStatusText.text = "READY  •  v0.1 DEMO SLICE";
                    });
            }
            else
            {
                _ready = true;
            }

            if (tapPromptText != null)
            {
                tapPromptText.DOKill();
                tapPromptText.color = new Color(0.03f, 0.06f, 0.14f, 1f);
                tapPromptText.DOFade(0.68f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.18f);
        }

        private void HandleTapStart()
        {
            if (!_ready && loadBarFill != null)
            {
                loadBarFill.DOComplete();
                _ready = true;
            }
            UITweenHelper.PunchButton(tapToStartButton != null ? tapToStartButton.transform : transform, 0.06f, 0.16f);
            _nav?.ShowScreen(UIScreenId.UI02_Lobby);
        }
    }
}
