using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Run;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-07a / UI-07b Node Action Modal wired to Game.Core.Run.IRunController:
    /// - RewardSelect: 1-of-3 CardReward / PowerReward / EliteReward (1 Power + 2 3-Star Cards) + Skip
    /// - CampChoice: Rest (+30% living HP) / Remove Card (deck picker respecting MinDeckSize) / Skip
    /// - DeckInspect: Read-only Run Deck viewer
    /// - RunIntro: Legacy lobby preview modal
    /// </summary>
    public class NodeModalController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardBox;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI subtitleText;

        [Header("Reward (Cards & Powers)")]
        [SerializeField] private GameObject rewardContainer;
        [SerializeField] private DualCardView[] rewardCards = new DualCardView[3];
        [SerializeField] private UnityEngine.UI.Button[] powerOptionButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] powerOptionNames = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] powerOptionTriggers = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] powerOptionSummaries = new TMPro.TextMeshProUGUI[3];

        [Header("Camp")]
        [SerializeField] private GameObject campContainer;
        [SerializeField] private UnityEngine.UI.Button campHealButton;
        [SerializeField] private TMPro.TextMeshProUGUI campHealDetailText;
        [SerializeField] private UnityEngine.UI.Button campRemoveButton;
        [SerializeField] private TMPro.TextMeshProUGUI campRemoveDetailText;

        [Header("Deck Picker (Camp Remove & Deck Inspect)")]
        [SerializeField] private GameObject deckPickerContainer;
        [SerializeField] private RectTransform deckPickerContent;
        [SerializeField] private DualCardView[] deckPickerPool = new DualCardView[18];
        [SerializeField] private UnityEngine.UI.Button deckPickerBackButton;

        [Header("Intro & Footer")]
        [SerializeField] private GameObject introContainer;
        [SerializeField] private UnityEngine.UI.Button introStartButton;
        [SerializeField] private UnityEngine.UI.Button skipButton;
        [SerializeField] private TMPro.TextMeshProUGUI skipButtonLabel;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private TMPro.TextMeshProUGUI closeButtonLabel;

        private UINavigationController _nav;
        private NodeModalMode _currentMode;
        private bool _isOpen;

        public bool IsOpen => _isOpen && canvasGroup != null && canvasGroup.gameObject.activeSelf;
        public NodeModalMode CurrentMode => _currentMode;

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

        public void WireRunRefs(
            UnityEngine.UI.Button[] pwrBtns,
            TMPro.TextMeshProUGUI[] pwrNames,
            TMPro.TextMeshProUGUI[] pwrTriggers,
            TMPro.TextMeshProUGUI[] pwrSummaries,
            TMPro.TextMeshProUGUI healDetail,
            TMPro.TextMeshProUGUI removeDetail,
            GameObject pickerGo,
            RectTransform pickerContent,
            DualCardView[] pickerPool,
            UnityEngine.UI.Button pickerBackBtn,
            UnityEngine.UI.Button skpBtn,
            TMPro.TextMeshProUGUI skpLbl,
            TMPro.TextMeshProUGUI clsLbl)
        {
            powerOptionButtons = pwrBtns;
            powerOptionNames = pwrNames;
            powerOptionTriggers = pwrTriggers;
            powerOptionSummaries = pwrSummaries;
            campHealDetailText = healDetail;
            campRemoveDetailText = removeDetail;
            deckPickerContainer = pickerGo;
            deckPickerContent = pickerContent;
            deckPickerPool = pickerPool;
            deckPickerBackButton = pickerBackBtn;
            skipButton = skpBtn;
            skipButtonLabel = skpLbl;
            closeButtonLabel = clsLbl;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(OnSkipClicked);
            }
            if (campHealButton != null)
            {
                campHealButton.onClick.RemoveAllListeners();
                campHealButton.onClick.AddListener(OnCampHealClicked);
            }
            if (campRemoveButton != null)
            {
                campRemoveButton.onClick.RemoveAllListeners();
                campRemoveButton.onClick.AddListener(OpenCampDeckPicker);
            }
            if (deckPickerBackButton != null)
            {
                deckPickerBackButton.onClick.RemoveAllListeners();
                deckPickerBackButton.onClick.AddListener(() =>
                {
                    if (_currentMode == NodeModalMode.DeckInspect)
                        Close();
                    else
                        Open(NodeModalMode.CampChoice);
                });
            }
            if (introStartButton != null)
            {
                introStartButton.onClick.RemoveAllListeners();
                introStartButton.onClick.AddListener(() =>
                {
                    Close();
                    _nav?.StartQuickMatchBattle();
                });
            }
        }

        public void Open(NodeModalMode mode)
        {
            _currentMode = mode;
            _isOpen = true;

            if (rewardContainer != null) rewardContainer.SetActive(mode == NodeModalMode.RewardSelect);
            if (campContainer != null) campContainer.SetActive(mode == NodeModalMode.CampChoice);
            if (deckPickerContainer != null) deckPickerContainer.SetActive(mode == NodeModalMode.DeckInspect);
            if (introContainer != null) introContainer.SetActive(mode == NodeModalMode.RunIntro);

            if (mode == NodeModalMode.RewardSelect)
            {
                BindRewardView();
            }
            else if (mode == NodeModalMode.CampChoice)
            {
                BindCampView();
            }
            else if (mode == NodeModalMode.DeckInspect)
            {
                BindDeckPickerView(forRemoval: false);
            }
            else
            {
                if (titleText != null) titleText.text = "EXPEDITION ENGAGED";
                if (subtitleText != null) subtitleText.text = "20-Hex Arena (10 vs 10)  •  3 Energy / Turn";
                if (skipButton != null) skipButton.gameObject.SetActive(false);
                if (closeButton != null) closeButton.gameObject.SetActive(true);
                if (closeButtonLabel != null) closeButtonLabel.text = "CLOSE";
            }

            UITweenHelper.PopInModal(canvasGroup, cardBox, 0.24f);
        }

        public void OpenCampDeckPicker()
        {
            _currentMode = NodeModalMode.CampChoice;
            _isOpen = true;
            if (rewardContainer != null) rewardContainer.SetActive(false);
            if (campContainer != null) campContainer.SetActive(false);
            if (introContainer != null) introContainer.SetActive(false);
            if (deckPickerContainer != null) deckPickerContainer.SetActive(true);
            BindDeckPickerView(forRemoval: true);
        }

        private void BindRewardView()
        {
            IRunController run = _nav?.RunController;
            RunPendingChoice choice = run?.PendingChoice;
            if (choice == null)
            {
                Close();
                return;
            }

            if (choice.Kind == RunChoiceKind.PowerReward)
            {
                if (titleText != null) titleText.text = "CHOOSE 1 POWER";
                if (subtitleText != null) subtitleText.text = "Passive relic active for all remaining Run battles";
            }
            else if (choice.Kind == RunChoiceKind.EliteReward)
            {
                if (titleText != null) titleText.text = "ELITE REWARD";
                if (subtitleText != null) subtitleText.text = "Pick 1 Power OR 1 3-Star Dual-Card for your Run";
            }
            else
            {
                if (titleText != null) titleText.text = "CHOOSE 1 CARD";
                if (subtitleText != null) subtitleText.text = "Add 1 Dual-Purpose Card to your Sky Run deck";
            }

            int optionCount = choice.Options != null ? choice.Options.Count : 0;
            for (int i = 0; i < 3; i++)
            {
                bool hasOpt = i < optionCount;
                RunRewardOption opt = hasOpt ? choice.Options[i] : null;
                bool isCard = hasOpt && opt.Kind == RunRewardOptionKind.Card && opt.Card != null;
                bool isPower = hasOpt && opt.Kind == RunRewardOptionKind.Power && opt.Power != null;

                if (rewardCards != null && i < rewardCards.Length && rewardCards[i] != null)
                {
                    rewardCards[i].gameObject.SetActive(isCard);
                    if (isCard)
                    {
                        int choiceIdx = opt.ChoiceIndex;
                        rewardCards[i].BindCoreDefinition(opt.Card, _nav?.Atlas, _ => OnClaimReward(choiceIdx), compact: false);
                        rewardCards[i].SetInteractable(true);
                    }
                }

                if (powerOptionButtons != null && i < powerOptionButtons.Length && powerOptionButtons[i] != null)
                {
                    powerOptionButtons[i].gameObject.SetActive(isPower);
                    if (isPower)
                    {
                        PowerDefinition p = opt.Power;
                        if (powerOptionNames != null && i < powerOptionNames.Length && powerOptionNames[i] != null)
                            powerOptionNames[i].text = p.Name.ToUpperInvariant();
                        if (powerOptionTriggers != null && i < powerOptionTriggers.Length && powerOptionTriggers[i] != null)
                            powerOptionTriggers[i].text = FormatPowerTrigger(p.Trigger);
                        if (powerOptionSummaries != null && i < powerOptionSummaries.Length && powerOptionSummaries[i] != null)
                            powerOptionSummaries[i].text = p.EffectSummary;

                        int choiceIdx = opt.ChoiceIndex;
                        powerOptionButtons[i].onClick.RemoveAllListeners();
                        powerOptionButtons[i].onClick.AddListener(() => OnClaimReward(choiceIdx));
                    }
                }
            }

            if (skipButton != null) skipButton.gameObject.SetActive(choice.CanSkip);
            if (skipButtonLabel != null) skipButtonLabel.text = "SKIP REWARD";
            if (closeButton != null) closeButton.gameObject.SetActive(true);
            if (closeButtonLabel != null) closeButtonLabel.text = "LATER";
        }

        private void BindCampView()
        {
            IRunController run = _nav?.RunController;
            if (run == null || run.PendingChoice == null || run.PendingChoice.Kind != RunChoiceKind.Camp)
            {
                Close();
                return;
            }

            RunStateSnapshot snap = run.GetSnapshot();
            if (titleText != null) titleText.text = "SKY CAMPFIRE";
            if (subtitleText != null) subtitleText.text = $"Rest (+{run.CampHealPercent}% living HP) or remove 1 card from deck";

            int livingCount = 0;
            int totalHealPreview = 0;
            for (int i = 0; i < snap.Squad.Count; i++)
            {
                RunHeroSnapshot h = snap.Squad[i];
                if (!h.IsAlive) continue;
                livingCount++;
                int healAmt = RunController.CalculateCampHealAmount(h.MaxHp, run.CampHealPercent);
                totalHealPreview += Mathf.Min(h.MaxHp - h.CurrentHp, healAmt);
            }

            if (campHealButton != null) campHealButton.interactable = livingCount > 0;
            if (campHealDetailText != null)
                campHealDetailText.text = totalHealPreview > 0
                    ? $"Restore +{totalHealPreview} HP total across {livingCount} living heroes"
                    : "All living heroes already at Full HP";

            bool canRemove = snap.Deck.Count > run.MinDeckSize;
            if (campRemoveButton != null) campRemoveButton.interactable = canRemove;
            if (campRemoveDetailText != null)
                campRemoveDetailText.text = canRemove
                    ? $"Deck {snap.Deck.Count} cards (Min {run.MinDeckSize})  •  Pick 1 to cut"
                    : $"Min deck size ({run.MinDeckSize}) reached — cannot remove";

            if (skipButton != null) skipButton.gameObject.SetActive(true);
            if (skipButtonLabel != null) skipButtonLabel.text = "SKIP CAMP";
            if (closeButton != null) closeButton.gameObject.SetActive(true);
            if (closeButtonLabel != null) closeButtonLabel.text = "LATER";
        }

        private void BindDeckPickerView(bool forRemoval)
        {
            IRunController run = _nav?.RunController;
            if (run == null)
            {
                Close();
                return;
            }

            IReadOnlyList<RunCardSnapshot> deck = run.Deck;
            if (titleText != null)
                titleText.text = forRemoval ? "REMOVE 1 CARD" : $"RUN DECK ({deck.Count})";
            if (subtitleText != null)
                subtitleText.text = forRemoval
                    ? $"Tap a card to permanently remove it (Min {run.MinDeckSize} cards)"
                    : "Cards currently in your Sky Run draw deck";

            if (deckPickerPool != null)
            {
                for (int i = 0; i < deckPickerPool.Length; i++)
                {
                    DualCardView cv = deckPickerPool[i];
                    if (cv == null) continue;
                    bool show = i < deck.Count;
                    cv.gameObject.SetActive(show);
                    if (!show) continue;

                    RunCardSnapshot cardSnap = deck[i];
                    string instId = cardSnap.InstanceId;
                    cv.BindCoreDefinition(cardSnap.Definition, _nav?.Atlas,
                        forRemoval ? (Action<DualPurposeCardDefinition>)(_ => OnCampRemoveCardSelected(instId)) : null,
                        compact: false);
                    cv.SetInteractable(true);
                }
            }

            if (skipButton != null) skipButton.gameObject.SetActive(false);
            if (closeButton != null) closeButton.gameObject.SetActive(!forRemoval);
            if (closeButtonLabel != null) closeButtonLabel.text = "CLOSE";
        }

        private void OnClaimReward(int choiceIndex)
        {
            if (_nav == null) return;
            RunActionResult res = _nav.ClaimRunReward(choiceIndex);
            if (res != null && res.Success) Close();
        }

        private void OnCampHealClicked()
        {
            if (_nav == null) return;
            RunActionResult res = _nav.ChooseRunCampHeal();
            if (res != null && res.Success) Close();
        }

        private void OnCampRemoveCardSelected(string cardInstanceId)
        {
            if (_nav == null || string.IsNullOrEmpty(cardInstanceId)) return;
            RunActionResult res = _nav.ChooseRunCampRemoveCard(cardInstanceId);
            if (res != null && res.Success) Close();
        }

        private void OnSkipClicked()
        {
            if (_nav == null) return;
            RunActionResult res = _nav.SkipRunPendingChoice();
            if (res != null && res.Success) Close();
        }

        public void Close()
        {
            _isOpen = false;
            UITweenHelper.PopOutModal(canvasGroup, cardBox, 0.16f);
        }

        private static string FormatPowerTrigger(PowerTriggerType trigger)
        {
            switch (trigger)
            {
                case PowerTriggerType.OnBattleStart:      return "ON BATTLE START";
                case PowerTriggerType.OnTurnStart:        return "TURN 1 START";
                case PowerTriggerType.OnTerrainChanged:   return "ON HEX CHANGE";
                case PowerTriggerType.OnStatusApplied:    return "ON POISON";
                case PowerTriggerType.OnUnitCardPlayed:   return "ON STAR / SUN";
                case PowerTriggerType.OnEnvTowerTriggered:return "ON TOWER PULSE";
                default:                                  return "PASSIVE";
            }
        }
    }
}
