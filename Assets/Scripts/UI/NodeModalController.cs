using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-07 Node Action Modal supporting 3 modes: 1-of-3 Card/Power Reward, Camp Heal vs Remove, Run Intro Banner.
    /// </summary>
    public class NodeModalController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardBox;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI subtitleText;
        [SerializeField] private GameObject rewardContainer;
        [SerializeField] private DualCardView[] rewardCards = new DualCardView[3];
        [SerializeField] private GameObject campContainer;
        [SerializeField] private UnityEngine.UI.Button campHealButton;
        [SerializeField] private UnityEngine.UI.Button campRemoveButton;
        [SerializeField] private GameObject introContainer;
        [SerializeField] private UnityEngine.UI.Button introStartButton;
        [SerializeField] private UnityEngine.UI.Button closeButton;

        private UINavigationController _nav;

        public void WireRefs(
            CanvasGroup cg, RectTransform box, TMPro.TextMeshProUGUI title, TMPro.TextMeshProUGUI sub,
            GameObject rewardGo, DualCardView[] rCards,
            GameObject campGo, UnityEngine.UI.Button healBtn, UnityEngine.UI.Button removeBtn,
            GameObject introGo, UnityEngine.UI.Button introStart, UnityEngine.UI.Button close)
        {
            canvasGroup = cg; cardBox = box;
            titleText = title; subtitleText = sub;
            rewardContainer = rewardGo; rewardCards = rCards;
            campContainer = campGo; campHealButton = healBtn; campRemoveButton = removeBtn;
            introContainer = introGo; introStartButton = introStart;
            closeButton = close;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (campHealButton != null)
            {
                campHealButton.onClick.RemoveAllListeners();
                campHealButton.onClick.AddListener(() =>
                {
                    _nav?.HealSquad(0.30f);
                    Close();
                });
            }
            if (campRemoveButton != null)
            {
                campRemoveButton.onClick.RemoveAllListeners();
                campRemoveButton.onClick.AddListener(() =>
                {
                    _nav?.RemoveCardFromDeck();
                    Close();
                });
            }
            if (introStartButton != null)
            {
                introStartButton.onClick.RemoveAllListeners();
                introStartButton.onClick.AddListener(() =>
                {
                    Close();
                    _nav?.ShowScreen(UIScreenId.UI08_Battle);
                });
            }
        }

        public void Open(NodeModalMode mode)
        {
            if (rewardContainer != null) rewardContainer.SetActive(mode == NodeModalMode.RewardSelect);
            if (campContainer != null) campContainer.SetActive(mode == NodeModalMode.CampChoice);
            if (introContainer != null) introContainer.SetActive(mode == NodeModalMode.RunIntro);

            if (mode == NodeModalMode.RewardSelect)
            {
                if (titleText != null) titleText.text = "CHOOSE 1 REWARD CARD";
                if (subtitleText != null) subtitleText.text = "Add a Dual-Purpose Card to your Sky Run deck";
                int[] pick = { 3, 9, 10 };
                for (int i = 0; i < rewardCards.Length; i++)
                {
                    if (rewardCards[i] == null) continue;
                    CardDef c = DemoUIDataCatalog.Cards[pick[i % pick.Length]];
                    rewardCards[i].Bind(c, _nav != null ? _nav.Atlas : null, picked =>
                    {
                        _nav?.AddCardToDeck(picked);
                        Close();
                    }, true);
                }
            }
            else if (mode == NodeModalMode.CampChoice)
            {
                if (titleText != null) titleText.text = "SKY CAMPFIRE";
                if (subtitleText != null) subtitleText.text = "Rest to restore HP or trim your deck for faster reshuffles";
            }
            else
            {
                if (titleText != null) titleText.text = "EXPEDITION ENGAGED";
                if (subtitleText != null) subtitleText.text = "20-Hex Arena (10 vs 10)  •  Energy 3/Turn  •  Ghost Squad Ready";
            }

            UITweenHelper.PopInModal(canvasGroup, cardBox, 0.26f);
        }

        public void Close()
        {
            UITweenHelper.PopOutModal(canvasGroup, cardBox, 0.16f);
        }
    }
}
