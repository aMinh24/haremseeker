#if UNITY_EDITOR
using System.Collections.Generic;
using Game.Core;
using HaremSeeker.UI;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static SquadScreenController BuildUI03_Squad(Transform parent)
        {
            var root = CreateScreenRoot("UI03_Squad", parent, out var cg);
            var bg = CreateImg("BG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "SQUAD FORMATION", out var backBtn, 48f, 28f);

            var prev = CreatePanelBlock("PreviewPanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(prev.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(-32, 272));

            var pPort = CreatePanelBlock("PreviewPortrait", prev.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(pPort.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(156, 192));
            var pPortCode = CreateTMP("Code", pPort.transform, "AUR", 34, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            pPortCode.enableAutoSizing = true;
            pPortCode.fontSizeMin = 22f;
            pPortCode.fontSizeMax = 34f;
            Stretch(pPortCode.rectTransform, 4, 4, 4, 4);

            var pName = CreateTMP("PreviewName", prev.transform, "Aurelia  •  Vanguard  •  3-STAR EARTH", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            pName.enableAutoSizing = true;
            pName.fontSizeMin = 22f;
            pName.fontSizeMax = 30f;
            pName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(pName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(192, -16), new Vector2(-210, 42));

            var pStats = CreateTMP("PreviewStats", prev.transform, "HP 140   ATK 24   SPD 18   BLK 32", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            pStats.enableAutoSizing = true;
            pStats.fontSizeMin = 22f;
            pStats.fontSizeMax = 24f;
            pStats.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(pStats.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(192, -62), new Vector2(-210, 34));

            var pSkills = CreateTMP("PreviewSkills", prev.transform, "PASS: Bastion Counter  •  STAR: Bastion Taunt  •  SUN: Citadel Sanctuary", 22, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            pSkills.enableAutoSizing = true;
            pSkills.fontSizeMin = 22f;
            pSkills.fontSizeMax = 22f;
            pSkills.textWrappingMode = TMPro.TextWrappingModes.Normal;
            SetRect(pSkills.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(192, -100), new Vector2(-210, 56));

            var presetA = CreateCleanButton("PresetABtn", prev.transform, RawBtnPrimary, UIPalette.GoldLight, "TEAM A", 28, UIPalette.NavyDeep);
            presetA.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22f;
            SetRect((RectTransform)presetA.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(192, 14), new Vector2(210, 96));

            var presetB = CreateCleanButton("PresetBBtn", prev.transform, RawBtnSecondary, RawBorderCyan, "TEAM B", 28, UIPalette.CyanLight);
            presetB.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22f;
            SetRect((RectTransform)presetB.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(418, 14), new Vector2(210, 96));

            var gridPanel = CreatePanelBlock("FormationGridPanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            var gridRt = gridPanel.rectTransform;
            gridRt.anchorMin = new Vector2(0, 0);
            gridRt.anchorMax = new Vector2(1, 1);
            gridRt.pivot = new Vector2(0.5f, 0.5f);
            gridRt.offsetMin = new Vector2(16, 454);
            gridRt.offsetMax = new Vector2(-16, -428);

            var frontTag = CreateTMP("FrontTag", gridPanel.transform, "▲  ENEMY SIDE (FRONT ROW)  ▲", 26, UIPalette.DangerSoft, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            frontTag.enableAutoSizing = true;
            frontTag.fontSizeMin = 22f;
            frontTag.fontSizeMax = 26f;
            SetRect(frontTag.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-40, 38));

            var backTag = CreateTMP("BackTag", gridPanel.transform, "ALLY BACKLINE  •  TAP ANY HEX TO DEPLOY", 22, UIPalette.Muted, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            backTag.enableAutoSizing = true;
            backTag.fontSizeMin = 22f;
            backTag.fontSizeMax = 24f;
            SetRect(backTag.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-40, 34));

            var hexBtns = new UnityEngine.UI.Button[10];
            var hexPorts = new UnityEngine.UI.Image[10];
            var hexRims = new UnityEngine.UI.Image[10];
            var hexLabels = new TMPro.TextMeshProUGUI[10];
            int[] rowCounts = { 3, 2, 3, 2 };
            int idx = 0;
            for (int r = 0; r < rowCounts.Length; r++)
            {
                int count = rowCounts[r];
                float y = 264f - r * 176f;
                for (int c = 0; c < count; c++)
                {
                    float x = (c - (count - 1) * 0.5f) * 256f;
                    var hGo = new GameObject($"HexSlot_{idx}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    hGo.transform.SetParent(gridPanel.transform, false);
                    var hRt = (RectTransform)hGo.transform;
                    SetRect(hRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(220, 152));
                    var rimImg = hGo.GetComponent<UnityEngine.UI.Image>();
                    rimImg.color = RawPanelAlt;
                    rimImg.raycastTarget = true;
                    var outline = hGo.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor = RawBorderCyan;
                    outline.effectDistance = new Vector2(2f, -2f);

                    var port = CreatePanelBlock("HeroToken", hGo.transform, UIPalette.ElemEarth, UIPalette.Ivory, 1.5f, false);
                    SetRect(port.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(68, 68));
                    var tokCode = CreateTMP("Code", port.transform, "", 24, UIPalette.NavyDeep, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                    tokCode.enableAutoSizing = true;
                    tokCode.fontSizeMin = 22f;
                    tokCode.fontSizeMax = 24f;
                    Stretch(tokCode.rectTransform, 2, 2, 2, 2);
                    port.gameObject.SetActive(false);

                    var lbl = CreateTMP("Label", hGo.transform, $"H{idx + 1}", 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 22f;
                    lbl.fontSizeMax = 24f;
                    lbl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                    SetRect(lbl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-12, 42));

                    hexBtns[idx] = hGo.GetComponent<UnityEngine.UI.Button>();
                    hexPorts[idx] = port;
                    hexRims[idx] = rimImg;
                    hexLabels[idx] = lbl;
                    idx++;
                }
            }

            var stripBg = CreatePanelBlock("HeroStrip", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 278), new Vector2(-32, 164));
            var stripRow = new GameObject("StripRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            stripRow.transform.SetParent(stripBg.transform, false);
            Stretch((RectTransform)stripRow.transform, 12, 12, 12, 12);
            var slg = stripRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            slg.spacing = 8f;
            slg.childControlWidth = true;
            slg.childForceExpandWidth = true;
            slg.childControlHeight = true;
            slg.childForceExpandHeight = true;

            IReadOnlyList<HeroDefinition> allHeroes = HeroCatalog.All;
            var stripBtns = new UnityEngine.UI.Button[6];
            var stripHis = new UnityEngine.UI.Image[6];
            var stripDepTags = new TMPro.TextMeshProUGUI[6];
            var stripDepBorders = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6 && i < allHeroes.Count; i++)
            {
                HeroDefinition h = allHeroes[i];
                var slot = new GameObject($"HeroStrip_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(stripRow.transform, false);
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.Element.ToString()), 0.35f);
                hitImg.raycastTarget = true;

                var hi = CreateImg("Highlight", slot.transform, null, UIPalette.GoldLight, false);
                Stretch(hi.rectTransform, -5, -5, -5, -5);
                hi.gameObject.SetActive(i == 0);

                var inner = CreateImg("InnerBg", slot.transform, null, Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.Element.ToString()), 0.35f), false);
                Stretch(inner.rectTransform, 0, 0, 0, 0);

                var depBar = CreateImg("DeployedBar", slot.transform, null, UIPalette.HpGreen, false);
                SetRect(depBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 8));
                depBar.gameObject.SetActive(false);

                var swName = CreateTMP("Name", slot.transform, h.Name.ToUpperInvariant(), 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                swName.enableAutoSizing = true;
                swName.fontSizeMin = 22f;
                swName.fontSizeMax = 24f;
                swName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                SetAnchorBand(swName.rectTransform, 0.04f, 0.34f, 0.96f, 0.90f);

                var depTag = CreateTMP("DeployedTag", slot.transform, "", 22, UIPalette.HpGreen, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                depTag.enableAutoSizing = true;
                depTag.fontSizeMin = 22f;
                depTag.fontSizeMax = 22f;
                depTag.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                SetAnchorBand(depTag.rectTransform, 0.04f, 0.04f, 0.96f, 0.34f);

                stripBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                stripHis[i] = hi;
                stripDepTags[i] = depTag;
                stripDepBorders[i] = depBar;
            }

            var confirmBtn = CreateCleanButton("ConfirmButton", root, RawBtnPrimary, UIPalette.GoldLight, "CONFIRM SQUAD", 38, UIPalette.NavyDeep, 3f);
            confirmBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26f;
            SetRect((RectTransform)confirmBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(520, 104));

            var ctrl = root.gameObject.AddComponent<SquadScreenController>();
            ctrl.WireRefs(cg, pPort, pName, pStats, presetA, presetB, backBtn, confirmBtn,
                hexBtns, hexPorts, hexRims, hexLabels, stripBtns, stripHis,
                pSkills, stripDepTags, stripDepBorders);
            return ctrl;
        }
    }
}
#endif
