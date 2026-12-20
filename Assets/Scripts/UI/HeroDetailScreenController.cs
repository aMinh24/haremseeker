using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-04 Hero Detail screen: showcase portrait, element gem, stars & EQL, 4 DOTween stat bars,
    /// 3 clickable skill cards (Passive / Star / Sun), lore, Test Pulse, and 6-Hero switcher strip
    /// backed by Game.Core.HeroCatalog.All.
    /// </summary>
    public class HeroDetailScreenController : MonoBehaviour
    {
        private static readonly Color SkillCardNormalBg = new Color(0.11f, 0.18f, 0.31f, 0.95f);
        private static readonly Color SkillCardActiveBg = new Color(0.19f, 0.31f, 0.50f, 1f);
        private static readonly Color SkillCardNormalBorder = new Color(0.24f, 0.36f, 0.58f, 1f);
        private static readonly Color SkillCardActiveBorder = new Color(0.91f, 0.77f, 0.42f, 1f);

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Image showcasePortrait;
        [SerializeField] private UnityEngine.UI.Image elementGem;
        [SerializeField] private TMPro.TextMeshProUGUI nameTitleText;
        [SerializeField] private TMPro.TextMeshProUGUI starsText;
        [SerializeField] private UnityEngine.UI.Image hpFill;
        [SerializeField] private UnityEngine.UI.Image atkFill;
        [SerializeField] private UnityEngine.UI.Image spdFill;
        [SerializeField] private UnityEngine.UI.Image blkFill;
        [SerializeField] private TMPro.TextMeshProUGUI hpValText;
        [SerializeField] private TMPro.TextMeshProUGUI atkValText;
        [SerializeField] private TMPro.TextMeshProUGUI spdValText;
        [SerializeField] private TMPro.TextMeshProUGUI blkValText;
        [SerializeField] private TMPro.TextMeshProUGUI loreText;
        [SerializeField] private UnityEngine.UI.Button passiveButton;
        [SerializeField] private UnityEngine.UI.Button starSkillButton;
        [SerializeField] private UnityEngine.UI.Button sunSkillButton;
        [SerializeField] private TMPro.TextMeshProUGUI skillDetailHeader;
        [SerializeField] private TMPro.TextMeshProUGUI skillDetailDesc;
        [SerializeField] private UnityEngine.UI.Button testPulseButton;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button[] switcherButtons = new UnityEngine.UI.Button[6];
        [SerializeField] private UnityEngine.UI.Image[] switcherHighlights = new UnityEngine.UI.Image[6];

        private UINavigationController _nav;
        private int _heroIdx = 0;
        private int _selectedSkill = 0;

        public void WireRefs(
            CanvasGroup cg, UnityEngine.UI.Image portrait, UnityEngine.UI.Image elem,
            TMPro.TextMeshProUGUI nameTxt, TMPro.TextMeshProUGUI stars,
            UnityEngine.UI.Image hpF, UnityEngine.UI.Image atkF, UnityEngine.UI.Image spdF, UnityEngine.UI.Image blkF,
            TMPro.TextMeshProUGUI hpV, TMPro.TextMeshProUGUI atkV, TMPro.TextMeshProUGUI spdV, TMPro.TextMeshProUGUI blkV,
            TMPro.TextMeshProUGUI lore,
            UnityEngine.UI.Button pBtn, UnityEngine.UI.Button stBtn, UnityEngine.UI.Button suBtn,
            TMPro.TextMeshProUGUI skHead, TMPro.TextMeshProUGUI skDesc,
            UnityEngine.UI.Button pulseBtn, UnityEngine.UI.Button back,
            UnityEngine.UI.Button[] switchBtns, UnityEngine.UI.Image[] switchHi)
        {
            canvasGroup = cg;
            showcasePortrait = portrait;
            elementGem = elem;
            nameTitleText = nameTxt;
            starsText = stars;
            hpFill = hpF; atkFill = atkF; spdFill = spdF; blkFill = blkF;
            hpValText = hpV; atkValText = atkV; spdValText = spdV; blkValText = blkV;
            loreText = lore;
            passiveButton = pBtn; starSkillButton = stBtn; sunSkillButton = suBtn;
            skillDetailHeader = skHead; skillDetailDesc = skDesc;
            testPulseButton = pulseBtn; backButton = back;
            switcherButtons = switchBtns; switcherHighlights = switchHi;
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI02_Lobby));
            }
            if (testPulseButton != null)
            {
                testPulseButton.onClick.RemoveAllListeners();
                testPulseButton.onClick.AddListener(() =>
                {
                    if (showcasePortrait != null) UITweenHelper.PunchButton(showcasePortrait.transform, 0.12f, 0.28f);
                    UITweenHelper.PunchButton(testPulseButton.transform, 0.08f, 0.16f);
                });
            }
            BindSkill(passiveButton, 0);
            BindSkill(starSkillButton, 1);
            BindSkill(sunSkillButton, 2);

            IReadOnlyList<HeroDefinition> allHeroes = HeroCatalog.All;
            if (switcherButtons != null)
            {
                for (int i = 0; i < switcherButtons.Length && i < allHeroes.Count; i++)
                {
                    int idx = i;
                    if (switcherButtons[i] != null)
                    {
                        switcherButtons[i].onClick.RemoveAllListeners();
                        switcherButtons[i].onClick.AddListener(() =>
                        {
                            _heroIdx = idx;
                            RefreshHero();
                        });
                    }
                }
            }
        }

        private void BindSkill(UnityEngine.UI.Button btn, int skillIdx)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                _selectedSkill = skillIdx;
                UITweenHelper.PunchButton(btn.transform, 0.08f, 0.15f);
                RefreshSkillDetail();
            });
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.22f);
            RefreshHero();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.15f);
        }

        private HeroDefinition GetCurrentHero()
        {
            IReadOnlyList<HeroDefinition> all = HeroCatalog.All;
            if (all == null || all.Count == 0) return HeroCatalog.Aurelia;
            _heroIdx = Mathf.Clamp(_heroIdx, 0, all.Count - 1);
            return all[_heroIdx];
        }

        private void RefreshHero()
        {
            HeroDefinition h = GetCurrentHero();
            string elemName = h.Element.ToString().ToUpperInvariant();
            Color elemColor = UIPalette.ElementColor(elemName);

            if (showcasePortrait != null)
            {
                Sprite pSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(h.Id.ToLowerInvariant()) : null;
                showcasePortrait.sprite = pSp;
                showcasePortrait.color = pSp != null ? Color.white : Color.Lerp(UIPalette.Slate, elemColor, 0.55f);
                var pLbl = showcasePortrait.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (pLbl != null) pLbl.text = pSp != null ? string.Empty : h.Name.ToUpperInvariant();
                UITweenHelper.PunchButton(showcasePortrait.transform, 0.05f, 0.2f);
            }
            if (elementGem != null)
            {
                Sprite eSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(UIPalette.ElementIconKey(elemName)) : null;
                elementGem.sprite = eSp;
                elementGem.color = eSp != null ? Color.white : elemColor;
            }
            if (nameTitleText != null)
                nameTitleText.text = $"{h.Name}  •  {h.Role}";
            if (starsText != null)
                starsText.text = $"{elemName}  •  {h.Stars}-STAR  •  EQL {h.Eql}";
            if (loreText != null)
                loreText.text = h.Lore;

            if (hpValText != null) hpValText.text = h.MaxHp.ToString();
            if (atkValText != null) atkValText.text = h.Atk.ToString();
            if (spdValText != null) spdValText.text = h.Spd.ToString();
            if (blkValText != null) blkValText.text = h.StartingBlock.ToString();

            UITweenHelper.AnimateFill(hpFill, h.MaxHp / 160f, 0.35f);
            UITweenHelper.AnimateFill(atkFill, h.Atk / 48f, 0.35f);
            UITweenHelper.AnimateFill(spdFill, h.Spd / 40f, 0.35f);
            UITweenHelper.AnimateFill(blkFill, h.StartingBlock / 40f, 0.35f);

            UpdateSkillCardLabel(passiveButton, h.PassiveSkill?.Name ?? "Passive");
            UpdateSkillCardLabel(starSkillButton, h.StarSkill?.Name ?? "Star Skill");
            UpdateSkillCardLabel(sunSkillButton, h.SunSkill?.Name ?? "Sun Skill");

            if (switcherHighlights != null)
            {
                for (int i = 0; i < switcherHighlights.Length; i++)
                    if (switcherHighlights[i] != null) switcherHighlights[i].gameObject.SetActive(i == _heroIdx);
            }

            RefreshSkillDetail();
        }

        private void RefreshSkillDetail()
        {
            HeroDefinition h = GetCurrentHero();
            HeroSkillDefinition skill;
            string prefix;
            if (_selectedSkill == 0)
            {
                skill = h.PassiveSkill;
                prefix = "PASSIVE";
            }
            else if (_selectedSkill == 1)
            {
                skill = h.StarSkill;
                prefix = "STAR DIAL";
            }
            else
            {
                skill = h.SunSkill;
                prefix = "SUN DIAL";
            }

            string skillName = skill != null ? skill.Name : "-";
            string skillDesc = skill != null ? skill.Description : string.Empty;
            if (skillDetailHeader != null) skillDetailHeader.text = $"{prefix}  •  {skillName}";
            if (skillDetailDesc != null) skillDetailDesc.text = skillDesc;

            SetSkillCardHighlight(passiveButton, _selectedSkill == 0);
            SetSkillCardHighlight(starSkillButton, _selectedSkill == 1);
            SetSkillCardHighlight(sunSkillButton, _selectedSkill == 2);
        }

        private static void UpdateSkillCardLabel(UnityEngine.UI.Button btn, string label)
        {
            if (btn == null) return;
            Transform labelTf = btn.transform.Find("Label");
            var tmp = labelTf != null
                ? labelTf.GetComponent<TMPro.TextMeshProUGUI>()
                : null;
            if (tmp != null)
                tmp.text = label;
        }

        private static void SetSkillCardHighlight(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            var bg = btn.GetComponent<UnityEngine.UI.Image>();
            if (bg != null)
                bg.color = active ? SkillCardActiveBg : SkillCardNormalBg;

            var outline = btn.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null)
            {
                outline.effectColor = active ? SkillCardActiveBorder : SkillCardNormalBorder;
                outline.effectDistance = active ? new Vector2(3f, -3f) : new Vector2(2f, -2f);
            }
        }
    }
}
