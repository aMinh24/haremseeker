#if UNITY_EDITOR
using System.Collections.Generic;
using Game.Core;
using HaremSeeker.UI;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static HeroDetailScreenController BuildUI04_HeroDetail(Transform parent)
        {
            var root = CreateScreenRoot("UI04_HeroDetail", parent, out var cg);
            var bg = CreateImg("BG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "HERO ARCHIVE", out var backBtn, 48f, 28f);

            var topCard = CreatePanelBlock("ShowcasePanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topCard.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(-32, 476));

            var port = CreatePanelBlock("ShowcasePortrait", topCard.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(port.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 34), new Vector2(256, 286));
            var portLbl = CreateTMP("PortLbl", port.transform, "AURELIA", 30, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            portLbl.enableAutoSizing = true;
            portLbl.fontSizeMin = 22f;
            portLbl.fontSizeMax = 30f;
            Stretch(portLbl.rectTransform, 8, 8, 8, 8);

            var elem = CreatePanelBlock("ElementGem", port.transform, UIPalette.ElemEarth, UIPalette.NavyDeep, 2f, false);
            SetRect(elem.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(44, 44));

            var nm = CreateTMP("NameTitle", topCard.transform, "Aurelia  •  Vanguard", 36, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            nm.enableAutoSizing = true;
            nm.fontSizeMin = 24f;
            nm.fontSizeMax = 36f;
            nm.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(nm.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(304, -28), new Vector2(-324, 48));

            var stars = CreateTMP("StarsText", topCard.transform, "EARTH  •  3-STAR  •  EQL 12", 25, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            stars.enableAutoSizing = true;
            stars.fontSizeMin = 22f;
            stars.fontSizeMax = 25f;
            stars.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(stars.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(304, -82), new Vector2(-324, 36));

            var hpF = CreateStatBar(topCard.transform, "HP", UIPalette.HpGreen, -146, out var hpV);
            var atkF = CreateStatBar(topCard.transform, "ATK", UIPalette.DangerRed, -204, out var atkV);
            var spdF = CreateStatBar(topCard.transform, "SPD", UIPalette.EnergyGold, -262, out var spdV);
            var blkF = CreateStatBar(topCard.transform, "BLK", UIPalette.BlockCyan, -320, out var blkV);

            var lore = CreateTMP("LoreText", topCard.transform, "Iron-willed paladin guarding the shattered sky bridges.", 24, UIPalette.Muted, TMPro.FontStyles.Italic, TMPro.TextAlignmentOptions.Center);
            lore.enableAutoSizing = true;
            lore.fontSizeMin = 22f;
            lore.fontSizeMax = 24f;
            lore.textWrappingMode = TMPro.TextWrappingModes.Normal;
            SetRect(lore.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-40, 78));

            var skillRow = new GameObject("SkillRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            skillRow.transform.SetParent(root, false);
            SetRect((RectTransform)skillRow.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -636), new Vector2(-32, 154));
            var skHlg = skillRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            skHlg.spacing = 14f;
            skHlg.childAlignment = TextAnchor.MiddleCenter;
            skHlg.childControlWidth = true;
            skHlg.childForceExpandWidth = true;
            skHlg.childControlHeight = true;
            skHlg.childForceExpandHeight = true;

            var pBtn = BuildDetailSkillCard(skillRow.transform, "SkillPassive", "PASSIVE", "Bastion Counter");
            var stBtn = BuildDetailSkillCard(skillRow.transform, "SkillStar", "STAR DIAL", "Bastion Taunt");
            var suBtn = BuildDetailSkillCard(skillRow.transform, "SkillSun", "SUN DIAL", "Citadel Sanctuary");

            var skPanel = CreatePanelBlock("SkillDetailPanel", root, RawPanelBg, RawBorderCyan, 2f, false);
            var skRt = skPanel.rectTransform;
            skRt.anchorMin = new Vector2(0, 0);
            skRt.anchorMax = new Vector2(1, 1);
            skRt.pivot = new Vector2(0.5f, 0.5f);
            skRt.offsetMin = new Vector2(16, 436);
            skRt.offsetMax = new Vector2(-16, -806);

            var skHead = CreateTMP("SkillHead", skPanel.transform, "PASSIVE  •  Bastion Counter", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            skHead.enableAutoSizing = true;
            skHead.fontSizeMin = 22f;
            skHead.fontSizeMax = 30f;
            skHead.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(skHead.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(-48, 46));

            var skDesc = CreateTMP("SkillDesc", skPanel.transform, "Battle start: gain Cover.", 28, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            skDesc.enableAutoSizing = true;
            skDesc.fontSizeMin = 22f;
            skDesc.fontSizeMax = 28f;
            skDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(skDesc.rectTransform, 24, 18, 24, 74);

            var pulseBtn = CreateCleanButton("TestPulseButton", root, RawBtnPrimary, UIPalette.GoldLight, "TEST PULSE FX", 36, UIPalette.NavyDeep, 3f);
            pulseBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26f;
            SetRect((RectTransform)pulseBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 320), new Vector2(440, 100));

            var stripBg = CreatePanelBlock("HeroSwitcher", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(-32, 144));
            var swRow = new GameObject("SwitchRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            swRow.transform.SetParent(stripBg.transform, false);
            Stretch((RectTransform)swRow.transform, 12, 10, 12, 10);
            var hlg = swRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            IReadOnlyList<HeroDefinition> allHeroes = HeroCatalog.All;
            var swBtns = new UnityEngine.UI.Button[6];
            var swHis = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6 && i < allHeroes.Count; i++)
            {
                HeroDefinition h = allHeroes[i];
                var slot = new GameObject($"Switch_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(swRow.transform, false);
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.Element.ToString()), 0.35f);
                hitImg.raycastTarget = true;

                var hi = CreateImg("Hi", slot.transform, null, UIPalette.GoldLight, false);
                Stretch(hi.rectTransform, -5, -5, -5, -5);
                hi.gameObject.SetActive(i == 0);

                var inner = CreateImg("InnerBg", slot.transform, null, Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.Element.ToString()), 0.35f), false);
                Stretch(inner.rectTransform, 0, 0, 0, 0);

                var swName = CreateTMP("Name", slot.transform, h.Name.ToUpperInvariant(), 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                swName.enableAutoSizing = true;
                swName.fontSizeMin = 22f;
                swName.fontSizeMax = 24f;
                swName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(swName.rectTransform, 6, 6, 6, 6);

                swBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                swHis[i] = hi;
            }

            var ctrl = root.gameObject.AddComponent<HeroDetailScreenController>();
            ctrl.WireRefs(cg, port, elem, nm, stars, hpF, atkF, spdF, blkF, hpV, atkV, spdV, blkV,
                lore, pBtn, stBtn, suBtn, skHead, skDesc, pulseBtn, backBtn, swBtns, swHis);
            return ctrl;
        }

        private static UnityEngine.UI.Button BuildDetailSkillCard(Transform parent, string name, string tag, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = null;
            bg.color = RawPanelAlt;
            bg.raycastTarget = true;
            var outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = RawBorderSubtle;
            outline.effectDistance = new Vector2(2f, -2f);

            var badge = CreatePanelBlock("TagBadge", go.transform, RawBgDeep, RawBorderCyan, 1.5f, false);
            SetRect(badge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(180, 42));
            var badgeTxt = CreateTMP("TagText", badge.transform, tag, 22, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            badgeTxt.enableAutoSizing = true;
            badgeTxt.fontSizeMin = 22f;
            badgeTxt.fontSizeMax = 24f;
            badgeTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(badgeTxt.rectTransform, 6, 2, 6, 2);

            var tx = CreateTMP("Label", go.transform, label, 25, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            tx.enableAutoSizing = true;
            tx.fontSizeMin = 22f;
            tx.fontSizeMax = 25f;
            tx.textWrappingMode = TMPro.TextWrappingModes.Normal;
            var txRt = tx.rectTransform;
            txRt.anchorMin = new Vector2(0, 0);
            txRt.anchorMax = new Vector2(1, 1);
            txRt.pivot = new Vector2(0.5f, 0.5f);
            txRt.offsetMin = new Vector2(10, 10);
            txRt.offsetMax = new Vector2(-10, -60);

            return go.GetComponent<UnityEngine.UI.Button>();
        }
    }
}
#endif
