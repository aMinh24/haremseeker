using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-06 Roguelike Sky Map: 5 ascending floating islands bottom-to-top, top 3 Hero HP + 4 Power slots + Deck btn.
    /// </summary>
    public class SkyMapScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button deckButton;
        [SerializeField] private TMPro.TextMeshProUGUI deckCountText;
        [SerializeField] private UnityEngine.UI.Button[] nodeButtons = new UnityEngine.UI.Button[5];
        [SerializeField] private UnityEngine.UI.Image[] nodeRings = new UnityEngine.UI.Image[5];
        [SerializeField] private TMPro.TextMeshProUGUI[] nodeTitles = new TMPro.TextMeshProUGUI[5];
        [SerializeField] private TMPro.TextMeshProUGUI[] nodeSubtitles = new TMPro.TextMeshProUGUI[5];
        [SerializeField] private UnityEngine.UI.Image[] heroHpFills = new UnityEngine.UI.Image[3];
        [SerializeField] private TMPro.TextMeshProUGUI[] powerSlotLabels = new TMPro.TextMeshProUGUI[4];
        [SerializeField] private UnityEngine.UI.Image[] nodeSelectionGlows = new UnityEngine.UI.Image[5];
        [SerializeField] private UnityEngine.UI.Image[] nodeLockBadges = new UnityEngine.UI.Image[5];

        private UINavigationController _nav;
        private List<MapNodeDef> _nodes;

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

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            _nodes = DemoUIDataCatalog.CreateDefaultMapNodes();
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI02_Lobby));
            }
            if (deckButton != null)
            {
                deckButton.onClick.RemoveAllListeners();
                deckButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI05_Deck));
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
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.24f);
            RefreshMap();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.16f);
        }

        public void RefreshMap()
        {
            if (_nodes == null) _nodes = DemoUIDataCatalog.CreateDefaultMapNodes();
            if (deckCountText != null && _nav != null)
                deckCountText.text = $"DECK {_nav.DeckCount}";

            for (int i = 0; i < nodeButtons.Length && i < _nodes.Count; i++)
            {
                MapNodeDef n = _nodes[i];
                if (nodeTitles[i] != null) nodeTitles[i].text = n.title;
                if (nodeSubtitles[i] != null) nodeSubtitles[i].text = n.cleared ? "CLEARED" : (n.isCurrent ? "ACTIVE  •  TAP" : n.subtitle);
                if (nodeRings[i] != null)
                {
                    if (nodeRings[i].sprite != null)
                    {
                        nodeRings[i].color = n.cleared
                            ? new Color(0.76f, 0.96f, 0.84f, 1f)
                            : (n.isCurrent ? Color.white : new Color(0.68f, 0.74f, 0.86f, 0.92f));
                    }
                    else
                    {
                        nodeRings[i].color = n.cleared
                            ? new Color(0.11f, 0.27f, 0.22f, 0.96f)
                            : (n.isCurrent ? new Color(0.14f, 0.27f, 0.45f, 0.98f) : new Color(0.08f, 0.13f, 0.23f, 0.94f));
                    }
                }
                if (nodeSelectionGlows != null && i < nodeSelectionGlows.Length && nodeSelectionGlows[i] != null)
                    nodeSelectionGlows[i].gameObject.SetActive(n.isCurrent);
                if (nodeLockBadges != null && i < nodeLockBadges.Length && nodeLockBadges[i] != null)
                    nodeLockBadges[i].gameObject.SetActive(!n.cleared && !n.isCurrent);
                if (nodeButtons[i] != null)
                {
                    nodeButtons[i].interactable = true; // allow demo quick-preview on every island!
                    if (n.isCurrent) UITweenHelper.PulseScale(nodeButtons[i].transform, 1.06f, 1.0f);
                }
            }

            if (_nav != null)
            {
                for (int i = 0; i < heroHpFills.Length; i++)
                    UITweenHelper.AnimateFill(heroHpFills[i], _nav.GetHeroHpRatio(i), 0.3f);
            }

            for (int i = 0; i < powerSlotLabels.Length; i++)
            {
                if (powerSlotLabels[i] == null) continue;
                powerSlotLabels[i].text = i < 2 ? DemoUIDataCatalog.Powers[i].name.Split(' ')[0] : "EMPTY";
            }
        }

        private void OnNodeClicked(int idx)
        {
            if (nodeButtons[idx] != null)
                UITweenHelper.PunchButton(nodeButtons[idx].transform, 0.1f, 0.16f);

            if (idx == 0) _nav?.StartRunBattle();
            else if (idx == 1) _nav?.OpenNodeModal(NodeModalMode.RewardSelect);
            else if (idx == 2) _nav?.OpenNodeModal(NodeModalMode.CampChoice);
            else _nav?.StartRunBattle();
        }
    }
}
