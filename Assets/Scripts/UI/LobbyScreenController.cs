using Game.Core.Run;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-02 Main Lobby 3D HUD overlay (transparent center window framing the live 3D Diorama).
    /// </summary>
    public class LobbyScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button asyncPvpButton;
        [SerializeField] private UnityEngine.UI.Button quick3v3Button;
        [SerializeField] private UnityEngine.UI.Button perfButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private TMPro.TextMeshProUGUI progressText;
        [SerializeField] private TMPro.TextMeshProUGUI toastText;

        private UINavigationController _nav;

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            BindBtn(playButton, () => _nav?.OpenSkyRunScreen());
            BindBtn(asyncPvpButton, () =>
            {
                ShowToast("Async PvP: Mock Ghost Squad queued!");
                _nav?.OpenNodeModal(NodeModalMode.RunIntro);
            });
            BindBtn(quick3v3Button, () => _nav?.StartQuickMatchBattle());
            BindBtn(perfButton, () => _nav?.TogglePerfHud());
            BindBtn(settingsButton, () => _nav?.OpenSettingsModal());
        }

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Button play, UnityEngine.UI.Button pvp,
            UnityEngine.UI.Button quick, UnityEngine.UI.Button perf, UnityEngine.UI.Button settings,
            TMPro.TextMeshProUGUI progress, TMPro.TextMeshProUGUI toast)
        {
            canvasGroup = cg;
            playButton = play;
            asyncPvpButton = pvp;
            quick3v3Button = quick;
            perfButton = perf;
            settingsButton = settings;
            progressText = progress;
            toastText = toast;
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.24f);
            if (playButton != null) UITweenHelper.PulseScale(playButton.transform, 1.045f, 1.25f);
            if (toastText != null)
            {
                toastText.text = "";
                if (toastText.transform.parent != null && toastText.transform.parent.name == "ToastPill")
                    toastText.transform.parent.gameObject.SetActive(false);
            }
            RefreshProgress();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.16f);
        }

        public void RefreshProgress()
        {
            if (progressText == null || _nav == null) return;
            IRunController run = _nav.RunController;
            if (run != null)
            {
                string statusTag = run.Status == RunStatus.InProgress
                    ? $"Node {_nav.CurrentFloor}/5"
                    : run.Status.ToString();
                progressText.text = $"{statusTag}  •  Deck {run.Deck.Count} Cards";
            }
            else
            {
                progressText.text = $"Node {_nav.CurrentFloor}/5  •  Deck {_nav.DeckCount} Cards";
            }
        }

        private void ShowToast(string msg)
        {
            if (toastText == null) return;
            if (toastText.transform.parent != null && toastText.transform.parent.name == "ToastPill")
                toastText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            toastText.text = msg;
            UITweenHelper.PunchButton(toastText.transform, 0.05f, 0.2f);
        }

        private static void BindBtn(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                UITweenHelper.PunchButton(btn.transform, 0.07f, 0.15f);
                action?.Invoke();
            });
        }
    }
}
