using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-10 Global Overlays: Settings Modal (sliders, quality, FPS, cutscene), live Perf HUD, Pause, Quick Tutorial.
    /// </summary>
    public class OverlayController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup settingsGroup;
        [SerializeField] private RectTransform settingsBox;
        [SerializeField] private UnityEngine.UI.Slider bgmSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;
        [SerializeField] private UnityEngine.UI.Toggle fps60Toggle;
        [SerializeField] private UnityEngine.UI.Toggle cutsceneToggle;
        [SerializeField] private UnityEngine.UI.Button qualityButton;
        [SerializeField] private TMPro.TextMeshProUGUI qualityLabel;
        [SerializeField] private UnityEngine.UI.Button settingsCloseButton;
        [SerializeField] private UnityEngine.UI.Button openTutorialButton;
        [SerializeField] private UnityEngine.UI.Button returnLobbyButton;

        [SerializeField] private GameObject perfHudRoot;
        [SerializeField] private PerfHudTelemetry perfTelemetry;

        [SerializeField] private CanvasGroup tutorialGroup;
        [SerializeField] private RectTransform tutorialBox;
        [SerializeField] private UnityEngine.UI.Button tutorialCloseButton;

        private UINavigationController _nav;
        private int _qualityIdx = 1;
        private static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH" };

        public void WireRefs(
            CanvasGroup sGroup, RectTransform sBox,
            UnityEngine.UI.Slider bgm, UnityEngine.UI.Slider sfx,
            UnityEngine.UI.Toggle fpsTgl, UnityEngine.UI.Toggle csTgl,
            UnityEngine.UI.Button qBtn, TMPro.TextMeshProUGUI qLbl,
            UnityEngine.UI.Button sClose, UnityEngine.UI.Button tutBtn, UnityEngine.UI.Button lobbyBtn,
            GameObject pRoot, PerfHudTelemetry pTel,
            CanvasGroup tGroup, RectTransform tBox, UnityEngine.UI.Button tClose)
        {
            settingsGroup = sGroup; settingsBox = sBox;
            bgmSlider = bgm; sfxSlider = sfx;
            fps60Toggle = fpsTgl; cutsceneToggle = csTgl;
            qualityButton = qBtn; qualityLabel = qLbl;
            settingsCloseButton = sClose; openTutorialButton = tutBtn; returnLobbyButton = lobbyBtn;
            perfHudRoot = pRoot; perfTelemetry = pTel;
            tutorialGroup = tGroup; tutorialBox = tBox; tutorialCloseButton = tClose;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (settingsCloseButton != null)
            {
                settingsCloseButton.onClick.RemoveAllListeners();
                settingsCloseButton.onClick.AddListener(CloseSettings);
            }
            if (qualityButton != null)
            {
                qualityButton.onClick.RemoveAllListeners();
                qualityButton.onClick.AddListener(() =>
                {
                    _qualityIdx = (_qualityIdx + 1) % QualityNames.Length;
                    if (qualityLabel != null) qualityLabel.text = $"QUALITY: {QualityNames[_qualityIdx]}";
                    UITweenHelper.PunchButton(qualityButton.transform, 0.06f, 0.14f);
                });
            }
            if (fps60Toggle != null)
            {
                fps60Toggle.onValueChanged.RemoveAllListeners();
                fps60Toggle.onValueChanged.AddListener(is60 => Application.targetFrameRate = is60 ? 60 : 30);
            }
            if (openTutorialButton != null)
            {
                openTutorialButton.onClick.RemoveAllListeners();
                openTutorialButton.onClick.AddListener(() => { CloseSettings(); OpenTutorial(); });
            }
            if (returnLobbyButton != null)
            {
                returnLobbyButton.onClick.RemoveAllListeners();
                returnLobbyButton.onClick.AddListener(() => { CloseSettings(); _nav?.ShowScreen(UIScreenId.UI02_Lobby); });
            }
            if (tutorialCloseButton != null)
            {
                tutorialCloseButton.onClick.RemoveAllListeners();
                tutorialCloseButton.onClick.AddListener(CloseTutorial);
            }
        }

        public void OpenSettings()
        {
            UITweenHelper.PopInModal(settingsGroup, settingsBox, 0.24f);
        }

        public void CloseSettings()
        {
            UITweenHelper.PopOutModal(settingsGroup, settingsBox, 0.16f);
        }

        public void OpenTutorial()
        {
            UITweenHelper.PopInModal(tutorialGroup, tutorialBox, 0.24f);
        }

        public void CloseTutorial()
        {
            UITweenHelper.PopOutModal(tutorialGroup, tutorialBox, 0.16f);
        }

        public void TogglePerfHud()
        {
            if (perfHudRoot != null) perfHudRoot.SetActive(!perfHudRoot.activeSelf);
        }

        public void SetPerfHudVisible(bool visible)
        {
            if (perfHudRoot != null) perfHudRoot.SetActive(visible);
        }
    }
}
