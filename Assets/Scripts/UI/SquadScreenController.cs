using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-03 Squad Formation screen: interactive 10-Hex (3-2-3-2) formation grid, Team A/B presets, 6 Hero strip.
    /// </summary>
    public class SquadScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Image previewPortrait;
        [SerializeField] private TMPro.TextMeshProUGUI previewNameText;
        [SerializeField] private TMPro.TextMeshProUGUI previewStatsText;
        [SerializeField] private UnityEngine.UI.Button presetAButton;
        [SerializeField] private UnityEngine.UI.Button presetBButton;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button confirmButton;
        [SerializeField] private UnityEngine.UI.Button[] hexSlotButtons = new UnityEngine.UI.Button[10];
        [SerializeField] private UnityEngine.UI.Image[] hexSlotPortraits = new UnityEngine.UI.Image[10];
        [SerializeField] private UnityEngine.UI.Image[] hexSlotRims = new UnityEngine.UI.Image[10];
        [SerializeField] private TMPro.TextMeshProUGUI[] hexSlotLabels = new TMPro.TextMeshProUGUI[10];
        [SerializeField] private UnityEngine.UI.Button[] heroStripButtons = new UnityEngine.UI.Button[6];
        [SerializeField] private UnityEngine.UI.Image[] heroStripHighlights = new UnityEngine.UI.Image[6];

        private UINavigationController _nav;
        private readonly Dictionary<int, int> _slotToHeroIdx = new Dictionary<int, int>(); // hexSlot -> hero index
        private int _selectedHeroIdx = 0;

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Image portrait, TMPro.TextMeshProUGUI nameTxt, TMPro.TextMeshProUGUI statsTxt,
            UnityEngine.UI.Button presetA, UnityEngine.UI.Button presetB, UnityEngine.UI.Button back, UnityEngine.UI.Button confirm,
            UnityEngine.UI.Button[] hexBtns, UnityEngine.UI.Image[] hexPorts, UnityEngine.UI.Image[] hexRims, TMPro.TextMeshProUGUI[] hexLabels,
            UnityEngine.UI.Button[] stripBtns, UnityEngine.UI.Image[] stripHighlights)
        {
            canvasGroup = cg;
            previewPortrait = portrait;
            previewNameText = nameTxt;
            previewStatsText = statsTxt;
            presetAButton = presetA;
            presetBButton = presetB;
            backButton = back;
            confirmButton = confirm;
            hexSlotButtons = hexBtns;
            hexSlotPortraits = hexPorts;
            hexSlotRims = hexRims;
            hexSlotLabels = hexLabels;
            heroStripButtons = stripBtns;
            heroStripHighlights = stripHighlights;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            ApplyPresetA();

            if (presetAButton != null)
            {
                presetAButton.onClick.RemoveAllListeners();
                presetAButton.onClick.AddListener(() => { UITweenHelper.PunchButton(presetAButton.transform); ApplyPresetA(); RefreshUI(); });
            }
            if (presetBButton != null)
            {
                presetBButton.onClick.RemoveAllListeners();
                presetBButton.onClick.AddListener(() => { UITweenHelper.PunchButton(presetBButton.transform); ApplyPresetB(); RefreshUI(); });
            }
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI02_Lobby));
            }
            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveAllListeners();
                confirmButton.onClick.AddListener(() =>
                {
                    UITweenHelper.PunchButton(confirmButton.transform, 0.08f, 0.16f);
                    _nav?.ShowScreen(UIScreenId.UI02_Lobby);
                });
            }

            for (int i = 0; i < hexSlotButtons.Length; i++)
            {
                int slotIdx = i;
                if (hexSlotButtons[i] != null)
                {
                    hexSlotButtons[i].onClick.RemoveAllListeners();
                    hexSlotButtons[i].onClick.AddListener(() => OnHexClicked(slotIdx));
                }
            }

            for (int i = 0; i < heroStripButtons.Length; i++)
            {
                int heroIdx = i;
                if (heroStripButtons[i] != null)
                {
                    heroStripButtons[i].onClick.RemoveAllListeners();
                    heroStripButtons[i].onClick.AddListener(() =>
                    {
                        _selectedHeroIdx = heroIdx;
                        UITweenHelper.PunchButton(heroStripButtons[heroIdx].transform, 0.07f, 0.14f);
                        RefreshUI();
                    });
                }
            }
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.22f);
            RefreshUI();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.15f);
        }

        private void ApplyPresetA()
        {
            _slotToHeroIdx.Clear();
            // Front row (0, 2) + mid row (3)
            _slotToHeroIdx[0] = 0; // Aurelia
            _slotToHeroIdx[3] = 2; // Ignis
            _slotToHeroIdx[2] = 4; // Sylpha
        }

        private void ApplyPresetB()
        {
            _slotToHeroIdx.Clear();
            _slotToHeroIdx[1] = 1; // Kaira
            _slotToHeroIdx[4] = 3; // Nereia
            _slotToHeroIdx[6] = 5; // Vespera
        }

        private void OnHexClicked(int slotIdx)
        {
            if (hexSlotButtons[slotIdx] != null)
                UITweenHelper.PunchButton(hexSlotButtons[slotIdx].transform, 0.10f, 0.16f);

            // If this hero is already on another hex, move them here!
            int existingSlot = -1;
            foreach (var kv in _slotToHeroIdx)
            {
                if (kv.Value == _selectedHeroIdx) { existingSlot = kv.Key; break; }
            }
            if (existingSlot == slotIdx)
                return;

            int displacedHero = _slotToHeroIdx.TryGetValue(slotIdx, out int h) ? h : -1;
            if (existingSlot >= 0) _slotToHeroIdx.Remove(existingSlot);

            if (_slotToHeroIdx.Count >= 3 && displacedHero < 0)
            {
                // Replace first slot so squad always holds up to 3 heroes
                int firstKey = -1;
                foreach (var k in _slotToHeroIdx.Keys) { firstKey = k; break; }
                if (firstKey >= 0) _slotToHeroIdx.Remove(firstKey);
            }
            _slotToHeroIdx[slotIdx] = _selectedHeroIdx;
            if (displacedHero >= 0 && existingSlot >= 0)
                _slotToHeroIdx[existingSlot] = displacedHero;

            RefreshUI();
        }

        private void RefreshUI()
        {
            HeroDef sel = DemoUIDataCatalog.Heroes[_selectedHeroIdx];
            if (previewPortrait != null)
            {
                Sprite pSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(sel.portraitKey) : null;
                previewPortrait.sprite = pSp;
                previewPortrait.color = pSp != null ? Color.white : Color.Lerp(UIPalette.Slate, UIPalette.ElementColor(sel.element), 0.55f);
                var pLbl = previewPortrait.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (pLbl != null) pLbl.text = pSp != null ? string.Empty : sel.name.Substring(0, Mathf.Min(3, sel.name.Length)).ToUpperInvariant();
            }
            if (previewNameText != null)
                previewNameText.text = $"{sel.name}  •  {sel.role}  ({sel.element})";
            if (previewStatsText != null)
                previewStatsText.text = $"HP {sel.hp}   ATK {sel.atk}   SPD {sel.spd}   BLK {sel.blk}   •   Tap any hex to deploy";

            for (int i = 0; i < hexSlotButtons.Length; i++)
            {
                bool occupied = _slotToHeroIdx.TryGetValue(i, out int hIdx);
                if (hexSlotPortraits[i] != null)
                {
                    hexSlotPortraits[i].gameObject.SetActive(occupied);
                    if (occupied)
                    {
                        HeroDef hd = DemoUIDataCatalog.Heroes[hIdx];
                        Sprite hSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(hd.portraitKey) : null;
                        hexSlotPortraits[i].sprite = hSp;
                        hexSlotPortraits[i].color = hSp != null ? Color.white : UIPalette.ElementColor(hd.element);
                    }
                }
                if (hexSlotLabels[i] != null)
                {
                    hexSlotLabels[i].text = occupied ? DemoUIDataCatalog.Heroes[hIdx].name.ToUpperInvariant() : $"H{i + 1}";
                    hexSlotLabels[i].color = occupied ? UIPalette.GoldLight : UIPalette.Muted;
                }
                if (hexSlotRims[i] != null)
                {
                    hexSlotRims[i].color = occupied ? Color.white : new Color(0.78f, 0.86f, 0.96f, 0.82f);
                }
            }

            for (int i = 0; i < heroStripHighlights.Length; i++)
            {
                if (heroStripHighlights[i] != null)
                    heroStripHighlights[i].gameObject.SetActive(i == _selectedHeroIdx);
            }
        }
    }
}
