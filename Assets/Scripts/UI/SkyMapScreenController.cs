using System;
using Game.Core.Run;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-06 Roguelike Sky Map: 5 ascending nodes wired directly to Game.Core.Run.IRunController.
    /// Shows real Squad HP, up to 4 acquired Powers, Run Deck count, Abandon/New Run, and node progression.
    /// </summary>
    public class SkyMapScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button abandonOrNewButton;
        [SerializeField] private TMPro.TextMeshProUGUI abandonOrNewLabel;
        [SerializeField] private UnityEngine.UI.Button deckButton;
        [SerializeField] private TMPro.TextMeshProUGUI deckCountText;
        [SerializeField] private UnityEngine.UI.Button[] nodeButtons = new UnityEngine.UI.Button[5];
        [SerializeField] private UnityEngine.UI.Image[] nodeRings = new UnityEngine.UI.Image[5];
        [SerializeField] private TMPro.TextMeshProUGUI[] nodeTitles = new TMPro.TextMeshProUGUI[5];
        [SerializeField] private TMPro.TextMeshProUGUI[] nodeSubtitles = new TMPro.TextMeshProUGUI[5];
        [SerializeField] private UnityEngine.UI.Image[] heroHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] heroHpTexts = new TMPro.TextMeshProUGUI[3];
        [SerializeField] private UnityEngine.UI.Button[] powerSlotButtons = new UnityEngine.UI.Button[4];
        [SerializeField] private TMPro.TextMeshProUGUI[] powerSlotLabels = new TMPro.TextMeshProUGUI[4];
        [SerializeField] private UnityEngine.UI.Image[] nodeSelectionGlows = new UnityEngine.UI.Image[5];
        [SerializeField] private UnityEngine.UI.Image[] nodeLockBadges = new UnityEngine.UI.Image[5];
        [SerializeField] private TMPro.TextMeshProUGUI[] nodeLockTexts = new TMPro.TextMeshProUGUI[5];
        [SerializeField] private TMPro.TextMeshProUGUI runStatusBannerText;
        [SerializeField] private UnityEngine.UI.Button primaryActionButton;
        [SerializeField] private TMPro.TextMeshProUGUI primaryActionLabel;
        [SerializeField] private GameObject powerInspectPill;
        [SerializeField] private TMPro.TextMeshProUGUI powerInspectText;

        private UINavigationController _nav;

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Button back, UnityEngine.UI.Button deck, TMPro.TextMeshProUGUI deckTxt,
            UnityEngine.UI.Button[] nBtns, UnityEngine.UI.Image[] nRings, TMPro.TextMeshProUGUI[] nTitles, TMPro.TextMeshProUGUI[] nSubs,
            UnityEngine.UI.Image[] hpFills, TMPro.TextMeshProUGUI[] pwrLabels,
            UnityEngine.UI.Image[] nGlows = null, UnityEngine.UI.Image[] nLocks = null)
        {
            canvasGroup = cg;
            backButton = back;
            deckButton = deck;
            deckCountText = deckTxt;
            nodeButtons = nBtns;
            nodeRings = nRings;
            nodeTitles = nTitles;
            nodeSubtitles = nSubs;
            heroHpFills = hpFills;
            powerSlotLabels = pwrLabels;
            if (nGlows != null) nodeSelectionGlows = nGlows;
            if (nLocks != null) nodeLockBadges = nLocks;
        }

        public void WireRunRefs(
            UnityEngine.UI.Button abandonNewBtn,
            TMPro.TextMeshProUGUI abandonNewLbl,
            TMPro.TextMeshProUGUI[] hpTexts,
            UnityEngine.UI.Button[] pwrBtns,
            TMPro.TextMeshProUGUI[] lockTexts,
            TMPro.TextMeshProUGUI statusBanner,
            UnityEngine.UI.Button primaryBtn,
            TMPro.TextMeshProUGUI primaryLbl,
            GameObject inspectPill,
            TMPro.TextMeshProUGUI inspectTxt)
        {
            abandonOrNewButton = abandonNewBtn;
            abandonOrNewLabel = abandonNewLbl;
            heroHpTexts = hpTexts;
            powerSlotButtons = pwrBtns;
            nodeLockTexts = lockTexts;
            runStatusBannerText = statusBanner;
            primaryActionButton = primaryBtn;
            primaryActionLabel = primaryLbl;
            powerInspectPill = inspectPill;
            powerInspectText = inspectTxt;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI02_Lobby));
            }
            if (abandonOrNewButton != null)
            {
                abandonOrNewButton.onClick.RemoveAllListeners();
                abandonOrNewButton.onClick.AddListener(OnAbandonOrNewClicked);
            }
            if (deckButton != null)
            {
                deckButton.onClick.RemoveAllListeners();
                deckButton.onClick.AddListener(() => _nav?.OpenRunDeckModal());
            }
            if (primaryActionButton != null)
            {
                primaryActionButton.onClick.RemoveAllListeners();
                primaryActionButton.onClick.AddListener(OnPrimaryActionClicked);
            }
            for (int i = 0; i < nodeButtons.Length; i++)
            {
                int idx = i;
                if (nodeButtons[i] != null)
                {
                    nodeButtons[i].onClick.RemoveAllListeners();
                    nodeButtons[i].onClick.AddListener(() => OnNodeClicked(idx));
                }
            }
            if (powerSlotButtons != null)
            {
                for (int i = 0; i < powerSlotButtons.Length; i++)
                {
                    int idx = i;
                    if (powerSlotButtons[i] != null)
                    {
                        powerSlotButtons[i].onClick.RemoveAllListeners();
                        powerSlotButtons[i].onClick.AddListener(() => OnPowerSlotClicked(idx));
                    }
                }
            }
            if (powerInspectPill != null) powerInspectPill.SetActive(false);
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.24f);
            if (powerInspectPill != null) powerInspectPill.SetActive(false);
            RefreshMap();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.16f);
        }

        public void RefreshMap()
        {
            IRunController run = _nav?.RunController;
            if (run == null) return;

            RunStateSnapshot snap = run.GetSnapshot();
            if (snap == null) return;

            if (deckCountText != null)
                deckCountText.text = $"DECK {snap.Deck.Count}";

            for (int i = 0; i < heroHpFills.Length; i++)
            {
                if (i < snap.Squad.Count)
                {
                    RunHeroSnapshot h = snap.Squad[i];
                    float ratio = h.IsAlive ? Mathf.Clamp01((float)h.CurrentHp / Mathf.Max(1, h.MaxHp)) : 0f;
                    if (heroHpFills[i] != null) UITweenHelper.AnimateFill(heroHpFills[i], ratio, 0.25f);
                    if (heroHpTexts != null && i < heroHpTexts.Length && heroHpTexts[i] != null)
                        heroHpTexts[i].text = h.IsAlive ? $"{ShortHeroTag(h.Name)} {h.CurrentHp}/{h.MaxHp}" : $"{ShortHeroTag(h.Name)} KO";
                }
                else
                {
                    if (heroHpFills[i] != null) heroHpFills[i].fillAmount = 0f;
                    if (heroHpTexts != null && i < heroHpTexts.Length && heroHpTexts[i] != null) heroHpTexts[i].text = "---";
                }
            }

            for (int i = 0; i < powerSlotLabels.Length; i++)
            {
                bool hasPower = snap.AcquiredPowers != null && i < snap.AcquiredPowers.Count;
                if (powerSlotLabels[i] != null)
                {
                    powerSlotLabels[i].text = hasPower ? ShortPowerLabel(snap.AcquiredPowers[i].Name) : "EMPTY";
                    powerSlotLabels[i].color = hasPower ? UIPalette.CyanLight : UIPalette.Muted;
                }
                if (powerSlotButtons != null && i < powerSlotButtons.Length && powerSlotButtons[i] != null)
                    powerSlotButtons[i].interactable = hasPower;
            }

            for (int i = 0; i < nodeButtons.Length && i < snap.Nodes.Count; i++)
            {
                RunNodeSnapshot n = snap.Nodes[i];
                bool isCurrent = n.Status == RunNodeStatus.Available || n.Status == RunNodeStatus.InProgress;

                if (nodeTitles[i] != null) nodeTitles[i].text = FormatNodeTitle(n);
                if (nodeSubtitles[i] != null) nodeSubtitles[i].text = FormatNodeSubtitle(n, snap.PendingChoice != null);

                if (nodeRings[i] != null)
                {
                    switch (n.Status)
                    {
                        case RunNodeStatus.Cleared:
                            nodeRings[i].color = new Color(0.11f, 0.29f, 0.22f, 0.96f);
                            break;
                        case RunNodeStatus.Available:
                        case RunNodeStatus.InProgress:
                            nodeRings[i].color = new Color(0.14f, 0.28f, 0.48f, 0.98f);
                            break;
                        case RunNodeStatus.Failed:
                            nodeRings[i].color = new Color(0.36f, 0.11f, 0.15f, 0.96f);
                            break;
                        default:
                            nodeRings[i].color = new Color(0.08f, 0.13f, 0.23f, 0.94f);
                            break;
                    }
                }

                if (nodeSelectionGlows != null && i < nodeSelectionGlows.Length && nodeSelectionGlows[i] != null)
                    nodeSelectionGlows[i].gameObject.SetActive(isCurrent);

                bool showBadge = n.Status == RunNodeStatus.Locked || n.Status == RunNodeStatus.Failed;
                if (nodeLockBadges != null && i < nodeLockBadges.Length && nodeLockBadges[i] != null)
                    nodeLockBadges[i].gameObject.SetActive(showBadge);
                if (nodeLockTexts != null && i < nodeLockTexts.Length && nodeLockTexts[i] != null)
                    nodeLockTexts[i].text = n.Status == RunNodeStatus.Failed ? "FAIL" : "LOCK";

                if (nodeButtons[i] != null)
                {
                    nodeButtons[i].interactable = snap.Status == RunStatus.InProgress && isCurrent;
                }
            }

            bool inProgress = snap.Status == RunStatus.InProgress;
            if (abandonOrNewLabel != null)
                abandonOrNewLabel.text = inProgress ? "ABANDON" : "NEW RUN";

            if (runStatusBannerText != null && primaryActionLabel != null)
            {
                if (snap.Status == RunStatus.Victory)
                {
                    runStatusBannerText.text = $"RUN VICTORY!  5/5 Nodes  •  {snap.AcquiredPowers.Count} Powers  •  {snap.Deck.Count} Cards";
                    primaryActionLabel.text = "NEW RUN";
                }
                else if (snap.Status == RunStatus.Defeat)
                {
                    runStatusBannerText.text = $"RUN DEFEAT  •  {snap.NodesCleared}/5 Cleared  •  Retry?";
                    primaryActionLabel.text = "NEW RUN";
                }
                else if (snap.Status == RunStatus.Abandoned)
                {
                    runStatusBannerText.text = $"RUN ABANDONED  •  {snap.NodesCleared}/5 Cleared  •  Start fresh?";
                    primaryActionLabel.text = "NEW RUN";
                }
                else if (snap.PendingChoice != null)
                {
                    runStatusBannerText.text = $"NODE {snap.PendingChoice.NodeIndex + 1} REWARD PENDING";
                    primaryActionLabel.text = "RESOLVE";
                }
                else if (snap.ActiveNodeIndex >= 0)
                {
                    runStatusBannerText.text = $"NODE {snap.ActiveNodeIndex + 1}/5 IN BATTLE";
                    primaryActionLabel.text = "BATTLE";
                }
                else if (snap.NextAvailableNodeIndex >= 0)
                {
                    RunNodeSnapshot nextNode = snap.Nodes[snap.NextAvailableNodeIndex];
                    runStatusBannerText.text = $"NEXT: {FormatNodeTitle(nextNode)}";
                    primaryActionLabel.text = "ENTER";
                }
            }
        }

        private void OnNodeClicked(int idx)
        {
            if (nodeButtons != null && idx >= 0 && idx < nodeButtons.Length && nodeButtons[idx] != null)
                UITweenHelper.PunchButton(nodeButtons[idx].transform, 0.08f, 0.14f);
            _nav?.EnterRunNode(idx);
        }

        private void OnAbandonOrNewClicked()
        {
            IRunController run = _nav?.RunController;
            if (run == null) return;
            if (run.Status == RunStatus.InProgress)
                _nav.AbandonActiveRun();
            else
                _nav.StartNewRun();
        }

        private void OnPrimaryActionClicked()
        {
            IRunController run = _nav?.RunController;
            if (run == null) return;
            if (run.Status != RunStatus.InProgress)
            {
                _nav.StartNewRun();
                return;
            }
            if (run.PendingChoice != null)
            {
                _nav.OpenRunPendingChoiceModal();
                return;
            }
            int idx = run.ActiveNodeIndex >= 0 ? run.ActiveNodeIndex : run.NextAvailableNodeIndex;
            if (idx >= 0) _nav.EnterRunNode(idx);
        }

        private void OnPowerSlotClicked(int idx)
        {
            IRunController run = _nav?.RunController;
            if (run == null || idx < 0 || idx >= run.AcquiredPowers.Count) return;
            PowerDefinition p = run.AcquiredPowers[idx];
            if (powerInspectPill != null && powerInspectText != null)
            {
                bool sameOpen = powerInspectPill.activeSelf && powerInspectText.text.StartsWith(p.Name, StringComparison.Ordinal);
                if (sameOpen)
                {
                    powerInspectPill.SetActive(false);
                }
                else
                {
                    powerInspectText.text = $"{p.Name}: {p.EffectSummary}";
                    powerInspectPill.SetActive(true);
                }
            }
        }

        private static string FormatNodeTitle(RunNodeSnapshot n)
        {
            switch (n.NodeType)
            {
                case RunNodeType.Combat:      return $"{n.NodeIndex + 1}. OUTSKIRT COMBAT";
                case RunNodeType.PowerReward: return $"{n.NodeIndex + 1}. POWER SHRINE";
                case RunNodeType.Camp:        return $"{n.NodeIndex + 1}. SKY CAMPFIRE";
                case RunNodeType.EliteCombat: return $"{n.NodeIndex + 1}. ELITE VANGUARD";
                case RunNodeType.BossCombat:  return $"{n.NodeIndex + 1}. BOSS & TOWER";
                default:                      return $"{n.NodeIndex + 1}. NODE";
            }
        }

        private static string FormatNodeSubtitle(RunNodeSnapshot n, bool hasPendingChoice)
        {
            switch (n.Status)
            {
                case RunNodeStatus.Cleared:    return n.ClearedBySkip ? "SKIPPED" : "CLEARED";
                case RunNodeStatus.InProgress: return hasPendingChoice ? "PICK REWARD" : "IN PROGRESS";
                case RunNodeStatus.Available:  return $"TAP  •  {NodeTypeTag(n.NodeType)}";
                case RunNodeStatus.Failed:     return "FAILED";
                default:                       return NodeTypeTag(n.NodeType);
            }
        }

        private static string NodeTypeTag(RunNodeType t)
        {
            switch (t)
            {
                case RunNodeType.Combat:      return "2 FOES + CARD";
                case RunNodeType.PowerReward: return "1 OF 3 POWERS";
                case RunNodeType.Camp:        return "HEAL OR TRIM";
                case RunNodeType.EliteCombat: return "ELITE + 3-STAR";
                case RunNodeType.BossCombat:  return "FINAL BOSS";
                default:                      return "NODE";
            }
        }

        private static string ShortHeroTag(string name)
        {
            if (string.IsNullOrEmpty(name)) return "HERO";
            return name.Length <= 3 ? name.ToUpperInvariant() : name.Substring(0, 3).ToUpperInvariant();
        }

        private static string ShortPowerLabel(string name)
        {
            if (string.IsNullOrEmpty(name)) return "PWR";
            return name.ToUpperInvariant();
        }
    }
}
