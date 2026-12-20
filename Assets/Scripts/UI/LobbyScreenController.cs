using System.Collections.Generic;
using Game.Core;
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
        [SerializeField] private TMPro.TextMeshProUGUI squadSummaryText;
        [SerializeField] private TMPro.TextMeshProUGUI toastText;

        private UINavigationController _nav;

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            BindBtn(playButton, () => _nav?.OpenSkyRunScreen());
            if (asyncPvpButton != null)
            {
                asyncPvpButton.onClick.RemoveAllListeners();
                asyncPvpButton.gameObject.SetActive(false);
            }
            BindBtn(quick3v3Button, () => _nav?.StartQuickMatchBattle());
            BindBtn(perfButton, () => _nav?.TogglePerfHud());
            BindBtn(settingsButton, () => _nav?.OpenSettingsModal());
        }

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Button play, UnityEngine.UI.Button pvp,
            UnityEngine.UI.Button quick, UnityEngine.UI.Button perf, UnityEngine.UI.Button settings,
            TMPro.TextMeshProUGUI progress, TMPro.TextMeshProUGUI toast,
            TMPro.TextMeshProUGUI squadSummary = null)
        {
            canvasGroup = cg;
            playButton = play;
            asyncPvpButton = pvp;
            quick3v3Button = quick;
            perfButton = perf;
            settingsButton = settings;
            progressText = progress;
            toastText = toast;
            squadSummaryText = squadSummary;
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
            if (_nav == null) return;

            DeploymentSlot[] slots = _nav.GetActiveSquadDeployments();
            string squadLabel = BuildSquadSummary(slots);
            if (squadSummaryText != null)
            {
                squadSummaryText.text = $"SQUAD  •  {squadLabel}";
            }

            if (progressText != null)
            {
                IRunController run = _nav.RunController;
                string baseText;
                if (run != null)
                {
                    string statusTag = run.Status == RunStatus.InProgress
                        ? $"Node {_nav.CurrentFloor}/5"
                        : run.Status.ToString();
                    baseText = $"{statusTag}  •  Deck {run.Deck.Count} Cards";
                }
                else
                {
                    baseText = $"Node {_nav.CurrentFloor}/5  •  Deck {_nav.DeckCount} Cards";
                }

                progressText.text = squadSummaryText != null ? baseText : $"{baseText}  •  {squadLabel}";
            }
        }

        private static string BuildSquadSummary(DeploymentSlot[] slots)
        {
            if (slots == null || slots.Length == 0) return "None";
            var names = new List<string>(slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                if (HeroCatalog.TryGetById(slots[i].HeroId, out HeroDefinition hero))
                    names.Add(hero.Name);
                else if (!string.IsNullOrEmpty(slots[i].HeroId))
                    names.Add(slots[i].HeroId);
            }
            return names.Count > 0 ? string.Join(" • ", names) : "None";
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
