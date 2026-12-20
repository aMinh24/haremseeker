using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-03 Squad Formation screen: interactive 10-Hex (3-2-3-2) formation grid, Team A/B presets,
    /// 6 Hero strip backed by Game.Core.HeroCatalog and Game.Core.SquadFormation + LocalSquadStorage.
    /// </summary>
    public class SquadScreenController : MonoBehaviour
    {
        private static readonly Color EmptySlotRimColor = new Color(0.11f, 0.18f, 0.31f, 0.95f);

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Image previewPortrait;
        [SerializeField] private TMPro.TextMeshProUGUI previewNameText;
        [SerializeField] private TMPro.TextMeshProUGUI previewStatsText;
        [SerializeField] private TMPro.TextMeshProUGUI previewSkillsText;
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
        [SerializeField] private TMPro.TextMeshProUGUI[] heroStripDeployedTags = new TMPro.TextMeshProUGUI[6];
        [SerializeField] private UnityEngine.UI.Image[] heroStripDeployedBorders = new UnityEngine.UI.Image[6];

        private UINavigationController _nav;
        private DeploymentSlot[] _currentSlots = new DeploymentSlot[SquadFormation.RequiredHeroCount];
        private string _selectedHeroId = HeroCatalog.Aurelia.Id;

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Image portrait, TMPro.TextMeshProUGUI nameTxt, TMPro.TextMeshProUGUI statsTxt,
            UnityEngine.UI.Button presetA, UnityEngine.UI.Button presetB, UnityEngine.UI.Button back, UnityEngine.UI.Button confirm,
            UnityEngine.UI.Button[] hexBtns, UnityEngine.UI.Image[] hexPorts, UnityEngine.UI.Image[] hexRims, TMPro.TextMeshProUGUI[] hexLabels,
            UnityEngine.UI.Button[] stripBtns, UnityEngine.UI.Image[] stripHighlights,
            TMPro.TextMeshProUGUI skillsTxt = null,
            TMPro.TextMeshProUGUI[] stripDeployedTags = null,
            UnityEngine.UI.Image[] stripDeployedBorders = null)
        {
            canvasGroup = cg;
            previewPortrait = portrait;
            previewNameText = nameTxt;
            previewStatsText = statsTxt;
            previewSkillsText = skillsTxt;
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
            heroStripDeployedTags = stripDeployedTags;
            heroStripDeployedBorders = stripDeployedBorders;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            LoadSavedSquad();

            if (presetAButton != null)
            {
                presetAButton.onClick.RemoveAllListeners();
                presetAButton.onClick.AddListener(() =>
                {
                    UITweenHelper.PunchButton(presetAButton.transform);
                    ApplyPresetA();
                });
            }
            if (presetBButton != null)
            {
                presetBButton.onClick.RemoveAllListeners();
                presetBButton.onClick.AddListener(() =>
                {
                    UITweenHelper.PunchButton(presetBButton.transform);
                    ApplyPresetB();
                });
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
                    SaveSquad();
                    _nav?.ShowScreen(UIScreenId.UI02_Lobby);
                });
            }

            if (hexSlotButtons != null)
            {
                for (int i = 0; i < hexSlotButtons.Length; i++)
                {
                    int slotIdx = i;
                    if (hexSlotButtons[i] != null)
                    {
                        hexSlotButtons[i].onClick.RemoveAllListeners();
                        hexSlotButtons[i].onClick.AddListener(() => OnHexClicked(slotIdx));
                    }
                }
            }

            IReadOnlyList<HeroDefinition> allHeroes = HeroCatalog.All;
            if (heroStripButtons != null)
            {
                for (int i = 0; i < heroStripButtons.Length && i < allHeroes.Count; i++)
                {
                    int heroIdx = i;
                    string heroId = allHeroes[i].Id;
                    if (heroStripButtons[i] != null)
                    {
                        heroStripButtons[i].onClick.RemoveAllListeners();
                        heroStripButtons[i].onClick.AddListener(() =>
                        {
                            _selectedHeroId = heroId;
                            UITweenHelper.PunchButton(heroStripButtons[heroIdx].transform, 0.07f, 0.14f);
                            RefreshUI();
                        });
                    }
                }
            }
        }

        public void Show()
        {
            LoadSavedSquad();
            UITweenHelper.FadeInPanel(canvasGroup, 0.22f);
            RefreshUI();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.15f);
        }

        private void LoadSavedSquad()
        {
            DeploymentSlot[] loaded = _nav != null ? _nav.GetActiveSquadDeployments() : LocalSquadStorage.LoadSavedSlots();
            _currentSlots = SquadFormation.NormalizeOrDefault(loaded);
            if (!HeroCatalog.TryGetById(_selectedHeroId, out _))
            {
                _selectedHeroId = (_currentSlots != null && _currentSlots.Length > 0)
                    ? _currentSlots[0].HeroId
                    : HeroCatalog.Aurelia.Id;
            }
        }

        private void SaveSquad()
        {
            _currentSlots = SquadFormation.NormalizeOrDefault(_currentSlots);
            if (_nav != null)
                _nav.SaveSquadDeployments(_currentSlots);
            else
                LocalSquadStorage.SaveSlots(_currentSlots);
        }

        private void ApplyPresetA()
        {
            _currentSlots = SquadFormation.CreatePresetA();
            SaveSquad();
            RefreshUI();
        }

        private void ApplyPresetB()
        {
            _currentSlots = SquadFormation.CreatePresetB();
            SaveSquad();
            RefreshUI();
        }

        private void OnHexClicked(int slotIdx)
        {
            if (hexSlotButtons == null || slotIdx < 0 || slotIdx >= hexSlotButtons.Length) return;
            if (hexSlotButtons[slotIdx] != null)
                UITweenHelper.PunchButton(hexSlotButtons[slotIdx].transform, 0.10f, 0.16f);

            _currentSlots = SquadFormation.AssignHeroToSlot(_currentSlots, _selectedHeroId, slotIdx);
            SaveSquad();
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (!HeroCatalog.TryGetById(_selectedHeroId, out HeroDefinition sel))
            {
                sel = HeroCatalog.All[0];
                _selectedHeroId = sel.Id;
            }

            string elemName = sel.Element.ToString().ToUpperInvariant();
            Color selElemColor = UIPalette.ElementColor(elemName);

            if (previewPortrait != null)
            {
                Sprite pSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(sel.Id.ToLowerInvariant()) : null;
                previewPortrait.sprite = pSp;
                previewPortrait.color = pSp != null ? Color.white : Color.Lerp(UIPalette.Slate, selElemColor, 0.55f);
                var pLbl = previewPortrait.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (pLbl != null)
                    pLbl.text = pSp != null ? string.Empty : sel.Name.Substring(0, Mathf.Min(3, sel.Name.Length)).ToUpperInvariant();
            }

            if (previewNameText != null)
                previewNameText.text = $"{sel.Name}  •  {sel.Role}  •  {sel.Stars}-STAR {elemName}";

            if (previewStatsText != null)
                previewStatsText.text = $"HP {sel.MaxHp}   ATK {sel.Atk}   SPD {sel.Spd}   BLK {sel.StartingBlock}";

            if (previewSkillsText != null)
            {
                string pName = sel.PassiveSkill != null ? sel.PassiveSkill.Name : "-";
                string stName = sel.StarSkill != null ? sel.StarSkill.Name : "-";
                string suName = sel.SunSkill != null ? sel.SunSkill.Name : "-";
                previewSkillsText.text = $"PASS: {pName}  •  STAR: {stName}  •  SUN: {suName}";
            }

            var slotToHero = new Dictionary<int, HeroDefinition>(SquadFormation.RequiredHeroCount);
            var deployedHeroIds = new HashSet<string>(StringComparer.Ordinal);
            if (_currentSlots != null)
            {
                for (int i = 0; i < _currentSlots.Length; i++)
                {
                    DeploymentSlot slot = _currentSlots[i];
                    if (!HeroCatalog.TryGetById(slot.HeroId, out HeroDefinition hero)) continue;
                    deployedHeroIds.Add(hero.Id);
                    int slotIdx = SquadFormation.GetSlotIndex(slot.Coord);
                    if (slotIdx >= 0 && slotIdx < SquadFormation.AllySlotCount)
                        slotToHero[slotIdx] = hero;
                }
            }

            if (hexSlotButtons != null)
            {
                for (int i = 0; i < hexSlotButtons.Length; i++)
                {
                    bool occupied = slotToHero.TryGetValue(i, out HeroDefinition hd);
                    Color elemColor = occupied ? UIPalette.ElementColor(hd.Element.ToString()) : UIPalette.Cyan;

                    if (hexSlotPortraits != null && i < hexSlotPortraits.Length && hexSlotPortraits[i] != null)
                    {
                        hexSlotPortraits[i].gameObject.SetActive(occupied);
                        if (occupied)
                        {
                            Sprite hSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(hd.Id.ToLowerInvariant()) : null;
                            hexSlotPortraits[i].sprite = hSp;
                            hexSlotPortraits[i].color = hSp != null ? Color.white : elemColor;
                            var tokCode = hexSlotPortraits[i].GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                            if (tokCode != null)
                                tokCode.text = hSp != null ? string.Empty : hd.Name.Substring(0, Mathf.Min(3, hd.Name.Length)).ToUpperInvariant();
                        }
                    }

                    if (hexSlotLabels != null && i < hexSlotLabels.Length && hexSlotLabels[i] != null)
                    {
                        if (occupied)
                        {
                            hexSlotLabels[i].text = hd.Name.ToUpperInvariant();
                            hexSlotLabels[i].color = UIPalette.GoldLight;
                        }
                        else
                        {
                            HexCoord coord = SquadFormation.GetCoordForSlot(i);
                            hexSlotLabels[i].text = $"({coord.X},{coord.Y})";
                            hexSlotLabels[i].color = UIPalette.Muted;
                        }
                    }

                    if (hexSlotRims != null && i < hexSlotRims.Length && hexSlotRims[i] != null)
                    {
                        hexSlotRims[i].color = occupied
                            ? Color.Lerp(EmptySlotRimColor, elemColor, 0.32f)
                            : EmptySlotRimColor;
                    }
                }
            }

            IReadOnlyList<HeroDefinition> allHeroes = HeroCatalog.All;
            for (int i = 0; i < allHeroes.Count; i++)
            {
                HeroDefinition hero = allHeroes[i];
                bool isSelected = string.Equals(hero.Id, _selectedHeroId, StringComparison.Ordinal);
                bool isDeployed = deployedHeroIds.Contains(hero.Id);

                if (heroStripHighlights != null && i < heroStripHighlights.Length && heroStripHighlights[i] != null)
                    heroStripHighlights[i].gameObject.SetActive(isSelected);

                if (heroStripDeployedBorders != null && i < heroStripDeployedBorders.Length && heroStripDeployedBorders[i] != null)
                    heroStripDeployedBorders[i].gameObject.SetActive(isDeployed);

                if (heroStripDeployedTags != null && i < heroStripDeployedTags.Length && heroStripDeployedTags[i] != null)
                {
                    heroStripDeployedTags[i].text = isDeployed ? "ON" : string.Empty;
                    heroStripDeployedTags[i].color = UIPalette.HpGreen;
                }
            }
        }
    }
}
