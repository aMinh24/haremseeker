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
        [SerializeField] private TMPro.TextMeshProUGUI settingsTitleText;
        [SerializeField] private UnityEngine.UI.Slider bgmSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;
        [SerializeField] private UnityEngine.UI.Toggle fps60Toggle;
        [SerializeField] private UnityEngine.UI.Toggle cutsceneToggle;
        [SerializeField] private UnityEngine.UI.Button qualityButton;
        [SerializeField] private TMPro.TextMeshProUGUI qualityLabel;
        [SerializeField] private UnityEngine.UI.Button settingsCloseButton;
        [SerializeField] private UnityEngine.UI.Button openTutorialButton;
        [SerializeField] private UnityEngine.UI.Button returnLobbyButton;
        [SerializeField] private UnityEngine.UI.Button forfeitButton;

        [SerializeField] private GameObject perfHudRoot;
        [SerializeField] private PerfHudTelemetry perfTelemetry;

        [SerializeField] private CanvasGroup tutorialGroup;
        [SerializeField] private RectTransform tutorialBox;
        [SerializeField] private UnityEngine.UI.Button tutorialCloseButton;

        private UINavigationController _nav;
        private int _qualityIdx = 1;
        private bool _pausedTimeScale;
        private float _prePauseTimeScale = 1f;
        private static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH" };

        public bool IsSettingsOpen { get; private set; }
        public bool IsTutorialOpen { get; private set; }
        public bool IsPerfHudVisible => perfHudRoot != null && perfHudRoot.activeSelf;
        public PerfHudTelemetry PerfTelemetry => perfTelemetry;

        public void WireRefs(
            CanvasGroup sGroup, RectTransform sBox,
            UnityEngine.UI.Slider bgm, UnityEngine.UI.Slider sfx,
            UnityEngine.UI.Toggle fpsTgl, UnityEngine.UI.Toggle csTgl,
            UnityEngine.UI.Button qBtn, TMPro.TextMeshProUGUI qLbl,
            UnityEngine.UI.Button sClose, UnityEngine.UI.Button tutBtn, UnityEngine.UI.Button lobbyBtn,
            GameObject pRoot, PerfHudTelemetry pTel,
            CanvasGroup tGroup, RectTransform tBox, UnityEngine.UI.Button tClose,
            UnityEngine.UI.Button forfeitBtn = null, TMPro.TextMeshProUGUI sTitle = null)
        {
            settingsGroup = sGroup; settingsBox = sBox; settingsTitleText = sTitle;
            bgmSlider = bgm; sfxSlider = sfx;
            fps60Toggle = fpsTgl; cutsceneToggle = csTgl;
            qualityButton = qBtn; qualityLabel = qLbl;
            settingsCloseButton = sClose; openTutorialButton = tutBtn; returnLobbyButton = lobbyBtn;
            forfeitButton = forfeitBtn;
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
            if (forfeitButton != null)
            {
                forfeitButton.onClick.RemoveAllListeners();
                forfeitButton.onClick.AddListener(OnForfeitClicked);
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
                returnLobbyButton.onClick.AddListener(() =>
                {
                    IsSettingsOpen = false;
                    _pausedTimeScale = false;
                    Time.timeScale = 1f;
                    UITweenHelper.PopOutModal(settingsGroup, settingsBox, 0.14f);
                    _nav?.ShowScreen(UIScreenId.UI02_Lobby);
                });
            }
            if (tutorialCloseButton != null)
            {
                tutorialCloseButton.onClick.RemoveAllListeners();
                tutorialCloseButton.onClick.AddListener(CloseTutorial);
            }
        }

        public void OpenSettings()
        {
            IsSettingsOpen = true;
            bool canForfeit = _nav != null && _nav.CanForfeitActiveBattle;
            bool inBattle = _nav != null && _nav.IsInLiveBattle;
            if (inBattle)
            {
                _prePauseTimeScale = _nav.GetActiveBattleTimeScale();
                Time.timeScale = 0f;
                _pausedTimeScale = true;
            }
            else
            {
                _pausedTimeScale = false;
            }

            if (forfeitButton != null) forfeitButton.gameObject.SetActive(canForfeit);
            if (settingsTitleText != null) settingsTitleText.text = inBattle ? "BATTLE PAUSED" : "SETTINGS";
            UITweenHelper.PopInModal(settingsGroup, settingsBox, 0.24f);
        }

        public void CloseSettings()
        {
            IsSettingsOpen = false;
            if (_pausedTimeScale)
            {
                Time.timeScale = _nav != null ? _nav.GetActiveBattleTimeScale() : _prePauseTimeScale;
                _pausedTimeScale = false;
            }
            UITweenHelper.PopOutModal(settingsGroup, settingsBox, 0.16f);
        }

        public void OnForfeitClicked()
        {
            IsSettingsOpen = false;
            _pausedTimeScale = false;
            Time.timeScale = _nav != null ? _nav.GetActiveBattleTimeScale() : 1f;
            UITweenHelper.PopOutModal(settingsGroup, settingsBox, 0.12f);
            _nav?.ForfeitActiveBattle();
        }

        public void OpenTutorial()
        {
            IsTutorialOpen = true;
            UITweenHelper.PopInModal(tutorialGroup, tutorialBox, 0.24f);
        }

        public void CloseTutorial()
        {
            IsTutorialOpen = false;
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
