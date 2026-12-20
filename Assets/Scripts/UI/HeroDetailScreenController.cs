using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-04 Hero Detail screen: showcase portrait, element gem, 3 star pips, 4 DOTween stat bars,
    /// 3 clickable skill cards (Passive / Star / Sun), lore, Test Pulse, and 6-Hero switcher strip.
    /// </summary>
    public class HeroDetailScreenController : MonoBehaviour
    {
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
            for (int i = 0; i < switcherButtons.Length; i++)
            {
                int idx = i;
                if (switcherButtons[i] != null)
                {
                    switcherButtons[i].onClick.RemoveAllListeners();
                    switcherButtons[i].onClick.AddListener(() => { _heroIdx = idx; RefreshHero(); });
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

        private void RefreshHero()
        {
            HeroDef h = DemoUIDataCatalog.Heroes[_heroIdx];
            if (showcasePortrait != null)
            {
                Sprite pSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(h.portraitKey) : null;
                showcasePortrait.sprite = pSp;
                showcasePortrait.color = pSp != null ? Color.white : Color.Lerp(UIPalette.Slate, UIPalette.ElementColor(h.element), 0.55f);
                var pLbl = showcasePortrait.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (pLbl != null) pLbl.text = pSp != null ? string.Empty : h.name.ToUpperInvariant();
                UITweenHelper.PunchButton(showcasePortrait.transform, 0.05f, 0.2f);
            }
            if (elementGem != null)
            {
                Sprite eSp = _nav != null && _nav.Atlas != null ? _nav.Atlas.Get(UIPalette.ElementIconKey(h.element)) : null;
                elementGem.sprite = eSp;
                elementGem.color = eSp != null ? Color.white : UIPalette.ElementColor(h.element);
            }
            if (nameTitleText != null)
                nameTitleText.text = $"{h.name}  •  {h.role}";
            if (starsText != null)
                starsText.text = $"{h.element}  •  {h.stars}-STAR  {h.role.ToUpperInvariant()}";
            if (loreText != null)
                loreText.text = h.lore;

            if (hpValText != null) hpValText.text = h.hp.ToString();
            if (atkValText != null) atkValText.text = h.atk.ToString();
            if (spdValText != null) spdValText.text = h.spd.ToString();
            if (blkValText != null) blkValText.text = h.blk.ToString();

            UITweenHelper.AnimateFill(hpFill, h.hp / 160f, 0.35f);
            UITweenHelper.AnimateFill(atkFill, h.atk / 48f, 0.35f);
            UITweenHelper.AnimateFill(spdFill, h.spd / 40f, 0.35f);
            UITweenHelper.AnimateFill(blkFill, h.blk / 40f, 0.35f);

            for (int i = 0; i < switcherHighlights.Length; i++)
                if (switcherHighlights[i] != null) switcherHighlights[i].gameObject.SetActive(i == _heroIdx);

            RefreshSkillDetail();
        }

        private void RefreshSkillDetail()
        {
            HeroDef h = DemoUIDataCatalog.Heroes[_heroIdx];
            if (_selectedSkill == 0)
            {
                if (skillDetailHeader != null) skillDetailHeader.text = $"PASSIVE  •  {h.passiveName}";
                if (skillDetailDesc != null) skillDetailDesc.text = h.passiveDesc;
            }
            else if (_selectedSkill == 1)
            {
                if (skillDetailHeader != null) skillDetailHeader.text = $"STAR DIAL  •  {h.starSkillName}";
                if (skillDetailDesc != null) skillDetailDesc.text = h.starSkillDesc;
            }
            else
            {
                if (skillDetailHeader != null) skillDetailHeader.text = $"SUN DIAL  •  {h.sunSkillName}";
                if (skillDetailDesc != null) skillDetailDesc.text = h.sunSkillDesc;
            }
        }
    }
}
