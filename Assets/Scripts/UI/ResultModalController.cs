using Game.Core;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-09 Battle & Run Result Modal with Victory/Defeat stats and Continue / Rematch / Lobby actions.
    /// </summary>
    public class ResultModalController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardBox;
        [SerializeField] private TMPro.TextMeshProUGUI bannerText;
        [SerializeField] private TMPro.TextMeshProUGUI statsText;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button rematchButton;
        [SerializeField] private UnityEngine.UI.Button replayButton;
        [SerializeField] private UnityEngine.UI.Button lobbyButton;

        private UINavigationController _nav;
        private bool _isOpen;

        public bool IsOpen => _isOpen && canvasGroup != null && canvasGroup.gameObject.activeSelf;

        public void WireRefs(
            CanvasGroup cg, RectTransform box, TMPro.TextMeshProUGUI banner, TMPro.TextMeshProUGUI stats,
            UnityEngine.UI.Button cont, UnityEngine.UI.Button rematch, UnityEngine.UI.Button lobby,
            UnityEngine.UI.Button replay = null)
        {
            canvasGroup = cg; cardBox = box; bannerText = banner; statsText = stats;
            continueButton = cont; rematchButton = rematch; lobbyButton = lobby;
            replayButton = replay;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(() => { Close(); _nav?.ShowScreen(UIScreenId.UI06_SkyMap); });
            }
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveAllListeners();
                rematchButton.onClick.AddListener(() => { Close(); _nav?.StartRematchBattle(); });
            }
            if (replayButton != null)
            {
                replayButton.onClick.RemoveAllListeners();
                replayButton.onClick.AddListener(() => { Close(); _nav?.StartLastMatchReplay(); });
            }
            if (lobbyButton != null)
            {
                lobbyButton.onClick.RemoveAllListeners();
                lobbyButton.onClick.AddListener(() => { Close(); _nav?.ShowScreen(UIScreenId.UI02_Lobby); });
            }
        }

        public void Open(bool victory, int turns, int rewards, int cardsPlayed, bool isRunBattle = true)
        {
            OpenOutcome(victory ? BattleOutcome.Victory : BattleOutcome.Defeat, turns, cardsPlayed,
                $"Turns Elapsed: {turns}\nDual-Cards Played: {cardsPlayed}\nRewards Earned: +{rewards} Sky Shards",
                isRunBattle);
        }

        public void OpenOutcome(BattleOutcome outcome, int turns, int cardsPlayed, string detailSummary, bool isRunBattle = false)
        {
            _isOpen = true;
            if (bannerText != null)
            {
                switch (outcome)
                {
                    case BattleOutcome.Victory:
                        bannerText.text = "VICTORY";
                        bannerText.color = UIPalette.GoldLight;
                        break;
                    case BattleOutcome.Draw:
                        bannerText.text = "DRAW";
                        bannerText.color = UIPalette.CyanLight;
                        break;
                    default:
                        bannerText.text = "DEFEAT";
                        bannerText.color = UIPalette.DangerSoft;
                        break;
                }
            }
            bool showContinue = isRunBattle && outcome == BattleOutcome.Victory;
            if (continueButton != null) continueButton.gameObject.SetActive(showContinue);
            if (replayButton != null)
            {
                bool hasReplay = _nav != null && _nav.HasLastMatchReplay;
                replayButton.gameObject.SetActive(hasReplay);
                replayButton.interactable = hasReplay;
                var rt = replayButton.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(showContinue ? 202f : 0f, 166f);
                    rt.sizeDelta = new Vector2(showContinue ? 380f : 480f, 104f);
                }
            }
            if (statsText != null)
            {
                statsText.text = string.IsNullOrEmpty(detailSummary)
                    ? $"Turns Elapsed: {turns}\nDual-Cards Played: {cardsPlayed}"
                    : detailSummary;
            }
            UITweenHelper.PopInModal(canvasGroup, cardBox, 0.28f);
        }

        public void Close()
        {
            _isOpen = false;
            UITweenHelper.PopOutModal(canvasGroup, cardBox, 0.16f);
        }
    }
}
