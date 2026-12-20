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
        [SerializeField] private UnityEngine.UI.Button lobbyButton;

        private UINavigationController _nav;

        public void WireRefs(
            CanvasGroup cg, RectTransform box, TMPro.TextMeshProUGUI banner, TMPro.TextMeshProUGUI stats,
            UnityEngine.UI.Button cont, UnityEngine.UI.Button rematch, UnityEngine.UI.Button lobby)
        {
            canvasGroup = cg; cardBox = box; bannerText = banner; statsText = stats;
            continueButton = cont; rematchButton = rematch; lobbyButton = lobby;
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
                rematchButton.onClick.AddListener(() => { Close(); _nav?.ShowScreen(UIScreenId.UI08_Battle); });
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
            if (continueButton != null) continueButton.gameObject.SetActive(isRunBattle && outcome == BattleOutcome.Victory);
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
            UITweenHelper.PopOutModal(canvasGroup, cardBox, 0.16f);
        }
    }
}
