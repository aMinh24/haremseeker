#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static SkyMapScreenController BuildUI06_SkyMap(Transform parent)
        {
            var root = CreateScreenRoot("UI06_SkyMap", parent, out var cg);
            var bg = CreateImg("SkyBG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            // HeaderBar: < BACK | SKY RUN • 5 NODES | ABANDON / NEW RUN
            var headerBar = CreatePanelBlock("HeaderBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(headerBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 124));

            var backBtn = CreateCleanButton("BackButton", headerBar.transform, RawBtnSecondary, RawBorderCyan, "< BACK", 28, UIPalette.CyanLight);
            backBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)backBtn.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(164, 96));

            var abandonNewBtn = CreateCleanButton("AbandonNewButton", headerBar.transform, new Color(0.28f, 0.11f, 0.16f, 1f), UIPalette.DangerRed, "ABANDON", 26, UIPalette.DangerSoft);
            var abandonNewLbl = abandonNewBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            abandonNewLbl.fontSizeMin = 22;
            SetRect((RectTransform)abandonNewBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(192, 96));

            var headerTitle = CreateTMP("HeaderTitle", headerBar.transform, "SKY RUN  •  5 NODES", 36, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            headerTitle.enableAutoSizing = true;
            headerTitle.fontSizeMin = 24;
            headerTitle.fontSizeMax = 36;
            headerTitle.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(headerTitle.rectTransform, 188, 6, 214, 6);

            // RunStatusBar: 3 Hero HP Bars + Deck Button (Top Row) + 4 Power Slots (Bottom Row)
            var statusBar = CreatePanelBlock("RunStatusBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(statusBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(-24, 218));

            var hpRowGo = new GameObject("HeroHpRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            hpRowGo.transform.SetParent(statusBar.transform, false);
            var hpRowRt = (RectTransform)hpRowGo.transform;
            hpRowRt.anchorMin = new Vector2(0, 1);
            hpRowRt.anchorMax = new Vector2(1, 1);
            hpRowRt.pivot = new Vector2(0.5f, 1);
            hpRowRt.offsetMin = new Vector2(12, -106);
            hpRowRt.offsetMax = new Vector2(-232, -8);
            var hpHlg = hpRowGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hpHlg.spacing = 8f;
            hpHlg.childAlignment = TextAnchor.MiddleCenter;
            hpHlg.childControlWidth = true;
            hpHlg.childForceExpandWidth = true;
            hpHlg.childControlHeight = true;
            hpHlg.childForceExpandHeight = true;

            var hpFills = new UnityEngine.UI.Image[3];
            var hpTexts = new TMPro.TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var bBg = CreatePanelBlock($"HeroHp_{i}", hpRowGo.transform, RawBgDeep, RawBorderSubtle, 1.5f, false);
                var f = CreateImg("HpFill", bBg.transform, null, UIPalette.HpGreen, false);
                f.type = UnityEngine.UI.Image.Type.Filled;
                f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                f.fillAmount = 1f;
                Stretch(f.rectTransform, 4, 4, 4, 4);

                var hTxt = CreateTMP("HpText", bBg.transform, $"H{i + 1} 100/100", 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hTxt.outlineWidth = 0.28f;
                hTxt.outlineColor = new Color32(4, 10, 22, 255);
                hTxt.enableAutoSizing = true;
                hTxt.fontSizeMin = 22;
                hTxt.fontSizeMax = 24;
                hTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hTxt.rectTransform, 6, 2, 6, 2);

                hpFills[i] = f;
                hpTexts[i] = hTxt;
            }

            var deckBtn = CreateCleanButton("DeckButton", statusBar.transform, RawBtnPrimary, UIPalette.GoldLight, "DECK 12", 28, UIPalette.NavyDeep);
            var deckTxt = deckBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            deckTxt.fontSizeMin = 22;
            SetRect((RectTransform)deckBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -8), new Vector2(208, 96));

            var pwrRowGo = new GameObject("PowerBarRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            pwrRowGo.transform.SetParent(statusBar.transform, false);
            var pwrRowRt = (RectTransform)pwrRowGo.transform;
            pwrRowRt.anchorMin = new Vector2(0, 0);
            pwrRowRt.anchorMax = new Vector2(1, 0);
            pwrRowRt.pivot = new Vector2(0.5f, 0);
            pwrRowRt.offsetMin = new Vector2(12, 8);
            pwrRowRt.offsetMax = new Vector2(-12, 104);
            var pwrHlg = pwrRowGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            pwrHlg.spacing = 10f;
            pwrHlg.childAlignment = TextAnchor.MiddleCenter;
            pwrHlg.childControlWidth = true;
            pwrHlg.childForceExpandWidth = true;
            pwrHlg.childControlHeight = true;
            pwrHlg.childForceExpandHeight = true;

            var pwrBtns = new UnityEngine.UI.Button[4];
            var pwrLabels = new TMPro.TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                var pBtn = CreateCleanButton($"PwrSlot_{i}", pwrRowGo.transform, RawPanelAlt, RawBorderCyan, "EMPTY", 24, UIPalette.Muted, 1.5f);
                var lbl = pBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                lbl.fontSizeMin = 22;
                lbl.fontSizeMax = 24;
                lbl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                pwrBtns[i] = pBtn;
                pwrLabels[i] = lbl;
            }

            // Optional floating Power Inspect Pill
            var inspectPill = CreatePanelBlock("PowerInspectPill", root, RawPanelAlt, RawBorderCyan, 2f, false);
            SetRect(inspectPill.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -368), new Vector2(-28, 72));
            var inspectTxt = CreateTMP("PowerInspectText", inspectPill.transform, "", 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            inspectTxt.enableAutoSizing = true;
            inspectTxt.fontSizeMin = 22;
            inspectTxt.fontSizeMax = 25;
            Stretch(inspectTxt.rectTransform, 14, 4, 14, 4);
            inspectPill.gameObject.SetActive(false);

            // Responsive 5-Node Map Area (fits both 9:16 1080x1920 and 9:20 966x2146 cleanly)
            var mapAreaGo = new GameObject("MapArea", typeof(RectTransform));
            mapAreaGo.transform.SetParent(root, false);
            var mapRt = (RectTransform)mapAreaGo.transform;
            mapRt.anchorMin = Vector2.zero;
            mapRt.anchorMax = Vector2.one;
            mapRt.offsetMin = new Vector2(16, 134);
            mapRt.offsetMax = new Vector2(-16, -370);

            Vector2[] nodeAnchors =
            {
                new Vector2(0.30f, 0.11f),
                new Vector2(0.70f, 0.305f),
                new Vector2(0.30f, 0.50f),
                new Vector2(0.70f, 0.695f),
                new Vector2(0.50f, 0.89f)
            };

            const float refW = 940f;
            const float refH = 1432f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = new Vector2(nodeAnchors[i].x * refW, nodeAnchors[i].y * refH);
                Vector2 b = new Vector2(nodeAnchors[i + 1].x * refW, nodeAnchors[i + 1].y * refH);
                Vector2 midAnchor = (nodeAnchors[i] + nodeAnchors[i + 1]) * 0.5f;
                Vector2 diff = b - a;
                float len = diff.magnitude;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                var line = CreateImg($"PathLine_{i}", mapRt, null, RawBorderSubtle, false);
                SetRect(line.rectTransform, midAnchor, midAnchor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(len, 10));
                line.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            }

            var nodeDefs = DemoUIDataCatalog.CreateDefaultMapNodes();
            var nBtns = new UnityEngine.UI.Button[5];
            var nRings = new UnityEngine.UI.Image[5];
            var nTitles = new TMPro.TextMeshProUGUI[5];
            var nSubs = new TMPro.TextMeshProUGUI[5];
            var nGlows = new UnityEngine.UI.Image[5];
            var nLocks = new UnityEngine.UI.Image[5];
            var nLockTexts = new TMPro.TextMeshProUGUI[5];

            for (int i = 0; i < 5; i++)
            {
                var n = nodeDefs[i];
                var nGo = new GameObject($"MapNode_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                nGo.transform.SetParent(mapRt, false);
                SetRect((RectTransform)nGo.transform, nodeAnchors[i], nodeAnchors[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 156));
                var bgImg = nGo.GetComponent<UnityEngine.UI.Image>();
                bgImg.color = RawPanelBg;
                bgImg.raycastTarget = true;
                var outline = nGo.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = i == 0 ? RawBorderCyan : RawBorderSubtle;
                outline.effectDistance = new Vector2(2f, -2f);

                var nodeGlow = CreateImg("SelectionGlow", nGo.transform, null, new Color(0.30f, 0.88f, 1f, 0.28f), false);
                Stretch(nodeGlow.rectTransform, -5, -5, -5, -5);
                nodeGlow.gameObject.SetActive(i == 0);

                var nt = CreateTMP("Title", nGo.transform, n.title, 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                nt.enableAutoSizing = true;
                nt.fontSizeMin = 22;
                nt.fontSizeMax = 28;
                nt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                SetRect(nt.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 28), new Vector2(-24, 44));

                var subPill = CreatePanelBlock("SubPill", nGo.transform, RawBgDeep, RawBorderSubtle, 1f, false);
                SetRect(subPill.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -28), new Vector2(-32, 46));
                var ns = CreateTMP("Subtitle", subPill.transform, n.subtitle, 24, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                ns.enableAutoSizing = true;
                ns.fontSizeMin = 22;
                ns.fontSizeMax = 24;
                ns.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(ns.rectTransform, 10, 2, 10, 2);

                var lockBadge = CreatePanelBlock("LockBadge", nGo.transform, RawBgDeep, RawBorderGold, 1.5f, false);
                SetRect(lockBadge.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(-8, 4), new Vector2(92, 36));
                var lockTxt = CreateTMP("LockTxt", lockBadge.transform, "LOCK", 22, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                lockTxt.enableAutoSizing = true;
                lockTxt.fontSizeMin = 22;
                lockTxt.fontSizeMax = 22;
                Stretch(lockTxt.rectTransform, 4, 0, 4, 0);
                lockBadge.gameObject.SetActive(i > 0);

                nBtns[i] = nGo.GetComponent<UnityEngine.UI.Button>();
                nRings[i] = bgImg;
                nTitles[i] = nt;
                nSubs[i] = ns;
                nGlows[i] = nodeGlow;
                nLocks[i] = lockBadge;
                nLockTexts[i] = lockTxt;
            }

            // Bottom Run Action Bar
            var actionBar = CreatePanelBlock("RunActionBar", root, RawPanelBg, RawBorderGold, 2f, false);
            SetRect(actionBar.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-24, 116));

            var statusBanner = CreateTMP("RunStatusBanner", actionBar.transform, "NEXT: 1. OUTSKIRT COMBAT", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            statusBanner.enableAutoSizing = true;
            statusBanner.fontSizeMin = 22;
            statusBanner.fontSizeMax = 26;
            statusBanner.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(statusBanner.rectTransform, 18, 6, 260, 6);

            var primaryBtn = CreateCleanButton("PrimaryActionButton", actionBar.transform, RawBtnPrimary, UIPalette.GoldLight, "ENTER", 36, UIPalette.NavyDeep, 3f);
            var primaryLbl = primaryBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            primaryLbl.fontSizeMin = 24;
            SetRect((RectTransform)primaryBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(236, 98));

            var ctrl = root.gameObject.AddComponent<SkyMapScreenController>();
            ctrl.WireRefs(cg, backBtn, deckBtn, deckTxt, nBtns, nRings, nTitles, nSubs, hpFills, pwrLabels, nGlows, nLocks);
            ctrl.WireRunRefs(abandonNewBtn, abandonNewLbl, hpTexts, pwrBtns, nLockTexts, statusBanner, primaryBtn, primaryLbl, inspectPill.gameObject, inspectTxt);
            return ctrl;
        }
    }
}
#endif
