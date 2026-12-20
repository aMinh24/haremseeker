#if UNITY_EDITOR
using System.Collections.Generic;
using HaremSeeker.UI;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static TitleScreenController BuildUI01_Title(Transform parent)
        {
            var root = CreateScreenRoot("UI01_Title", parent, out var cg);

            var bg = CreateImg("SkyBG", root, null, new Color(0.06f, 0.11f, 0.21f, 1f), false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            var bottomFade = CreateImg("BottomFade", root, null, new Color(0.03f, 0.06f, 0.12f, 0.9f), false);
            SetAnchorBand(bottomFade.rectTransform, 0f, 0f, 1f, 0.37f);

            var headerGo = new GameObject("TitleHeader", typeof(RectTransform));
            headerGo.transform.SetParent(root, false);
            var headerRt = (RectTransform)headerGo.transform;
            SetAnchorBand(headerRt, 0.04f, 0.62f, 0.96f, 0.92f);

            var crestPanel = CreatePanelBlock("CrestEmblem", headerRt, RawPanelAlt, RawBorderGold, 3f, false);
            SetRect(crestPanel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(180, 180));
            var crestCode = CreateTMP("CrestCode", crestPanel.transform, "HS", 64, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(crestCode.rectTransform, 0, 0, 0, 0);

            var title = CreateTMP("TitleText", headerRt, "HAREMSEEKER", 84, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            title.enableAutoSizing = true; title.fontSizeMin = 42; title.fontSizeMax = 84;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetAnchorBand(title.rectTransform, 0.02f, 0.14f, 0.98f, 0.42f);

            var sub = CreateTMP("SubTitle", headerRt, "SHATTERED HEX SKIES  •  RAW CLEAN UI", 30, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            sub.enableAutoSizing = true; sub.fontSizeMin = 24; sub.fontSizeMax = 30;
            sub.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetAnchorBand(sub.rectTransform, 0.04f, 0.02f, 0.96f, 0.14f);

            var startBtn = CreateCleanButton("TapToStartButton", root, RawBtnPrimary, UIPalette.GoldLight, "TAP TO START", 46, UIPalette.NavyDeep, 3f);
            SetRect((RectTransform)startBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 210), new Vector2(640, 134));
            var prompt = startBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var barRowGo = new GameObject("LoadBarRow", typeof(RectTransform));
            barRowGo.transform.SetParent(root, false);
            var barRowRt = (RectTransform)barRowGo.transform;
            SetRect(barRowRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 124), new Vector2(760, 48));

            var barBg = CreatePanelBlock("LoadBarBg", barRowRt, RawBgDeep, RawBorderSubtle, 2f, false);
            SetRect(barBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(620, 32));
            var barFill = CreateImg("LoadBarFill", barBg.transform, null, UIPalette.Cyan, false);
            barFill.type = UnityEngine.UI.Image.Type.Filled;
            barFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            barFill.fillAmount = 1f;
            Stretch(barFill.rectTransform, 4, 4, 4, 4);

            var percent = CreateTMP("LoadPercent", barRowRt, "100%", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(percent.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(124, 42));

            var statusPill = CreatePanelBlock("StatusPill", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(statusPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 42), new Vector2(480, 62));
            var status = CreateTMP("LoadStatus", statusPill.transform, "READY  •  PHASE 1", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(status.rectTransform, 16, 4, 16, 4);

            var ctrl = root.gameObject.AddComponent<TitleScreenController>();
            ctrl.WireRefs(cg, crestPanel.rectTransform, barFill, status, startBtn, prompt, percent, title, sub, bottomFade);
            return ctrl;
        }

        private static DeckScreenController BuildUI05_Deck(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI05_Deck", parent, out var cg);
            var bg = CreateImg("BG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "DECK & DUAL-CARD LIBRARY", out var backBtn);

            var inspPanel = CreatePanelBlock("InspectorPanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(inspPanel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -134), new Vector2(-32, 376));

            var inspGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, inspPanel.transform);
            inspGo.name = "InspectorDualCard";
            SetRect((RectTransform)inspGo.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(200, 304));
            var inspCard = inspGo.GetComponent<DualCardView>();

            var inspTitle = CreateTMP("InspectorTitle", inspPanel.transform, "Bastion Step  •  1E  •  1-Star", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            inspTitle.enableAutoSizing = true; inspTitle.fontSizeMin = 22; inspTitle.fontSizeMax = 30;
            SetRect(inspTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(236, -20), new Vector2(-256, 44));

            var uhBox = CreatePanelBlock("UhBox", inspPanel.transform, RawBgDeep, RawBorderCyan, 1.5f, false);
            SetRect(uhBox.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(236, -74), new Vector2(-256, 134));
            var uhT = CreateTMP("UhTitle", uhBox.transform, "UNIT HALF  —  Guard Stance", 26, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(uhT.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -10), new Vector2(-32, 36));
            var uhD = CreateTMP("UhDesc", uhBox.transform, "+10 Block to ally.", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            Stretch(uhD.rectTransform, 16, 10, 16, 52);

            var thBox = CreatePanelBlock("ThBox", inspPanel.transform, RawBgDeep, RawBorderGold, 1.5f, false);
            SetRect(thBox.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(236, 16), new Vector2(-256, 134));
            var thT = CreateTMP("ThTitle", thBox.transform, "TERRAIN HALF  —  Earth Hex", 26, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(thT.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -10), new Vector2(-32, 36));
            var thD = CreateTMP("ThDesc", thBox.transform, "Set Earth tile (+25% Block).", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            Stretch(thD.rectTransform, 16, 10, 16, 52);

            var filterRowGo = new GameObject("FilterRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            filterRowGo.transform.SetParent(root, false);
            SetRect((RectTransform)filterRowGo.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -526), new Vector2(-24, 92));
            var flg = filterRowGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            flg.spacing = 8f; flg.childAlignment = TextAnchor.MiddleCenter;
            flg.childControlWidth = true; flg.childForceExpandWidth = true;
            flg.childControlHeight = true; flg.childForceExpandHeight = true;

            string[] fNames = { "ALL", "1S", "2S", "3S", "EARTH", "FIRE", "WTR/WND" };
            var fBtns = new UnityEngine.UI.Button[7];
            for (int i = 0; i < 7; i++)
            {
                fBtns[i] = CreateCleanButton($"Filter_{i}", filterRowGo.transform, i == 0 ? RawBtnPrimary : RawBtnSecondary, RawBorderSubtle,
                    fNames[i], 24, i == 0 ? UIPalette.NavyDeep : UIPalette.Ivory);
            }

            var scrollFrame = CreatePanelBlock("CardScrollFrame", root, RawPanelBg, RawBorderSubtle, 2f, false);
            var sfRt = scrollFrame.rectTransform;
            sfRt.anchorMin = new Vector2(0, 0); sfRt.anchorMax = new Vector2(1, 1);
            sfRt.offsetMin = new Vector2(16, 166); sfRt.offsetMax = new Vector2(-16, -630);

            var scrollGo = new GameObject("CardScrollView", typeof(RectTransform), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(root, false);
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.anchorMin = new Vector2(0, 0); scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(28, 178); scrollRt.offsetMax = new Vector2(-28, -642);

            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D));
            vpGo.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)vpGo.transform, 0, 0, 0, 0);
            vpGo.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0.004f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            contentGo.transform.SetParent(vpGo.transform, false);
            var contentRt = (RectTransform)contentGo.transform;
            contentRt.anchorMin = new Vector2(0, 1); contentRt.anchorMax = new Vector2(1, 1); contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.offsetMin = Vector2.zero; contentRt.offsetMax = Vector2.zero;

            var grid = contentGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(256, 366);
            grid.spacing = new Vector2(18, 18);
            grid.padding = new RectOffset(12, 12, 14, 22);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            var fitter = contentGo.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            sr.viewport = (RectTransform)vpGo.transform;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;

            var pooled = new List<DualCardView>();
            for (int i = 0; i < 12; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, contentGo.transform);
                cGo.name = $"CardItem_{i + 1:00}";
                pooled.Add(cGo.GetComponent<DualCardView>());
            }

            var ctrl = root.gameObject.AddComponent<DeckScreenController>();
            ctrl.WireRefs(cg, inspCard, inspTitle, uhT, uhD, thT, thD, contentRt, backBtn, fBtns, pooled);
            return ctrl;
        }

        private static GameObject BuildBottomDock(Transform parent, out UnityEngine.UI.Button[] btns, out UnityEngine.UI.Image[] pills)
        {
            var dock = CreatePanelBlock("BottomDock", parent, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(dock.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 144));

            var hlgGo = new GameObject("DockRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            hlgGo.transform.SetParent(dock.transform, false);
            Stretch((RectTransform)hlgGo.transform, 16, 16, 16, 16);
            var hlg = hlgGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            string[] labels = { "HOME", "SQUAD", "DECK", "HEROES" };
            btns = new UnityEngine.UI.Button[4];
            pills = new UnityEngine.UI.Image[4];
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject($"Tab_{labels[i]}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(hlgGo.transform, false);
                var hit = go.GetComponent<UnityEngine.UI.Image>();
                hit.color = RawBtnSecondary;
                hit.raycastTarget = true;
                var outline = go.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = RawBorderSubtle;
                outline.effectDistance = new Vector2(2f, -2f);

                var pill = CreatePanelBlock("ActivePill", go.transform, new Color(0.16f, 0.34f, 0.56f, 1f), RawBorderCyan, 2f, false);
                Stretch(pill.rectTransform, 0, 0, 0, 0);
                pill.gameObject.SetActive(i == 0);

                var lbl = CreateTMP("Label", go.transform, labels[i], 30, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(lbl.rectTransform, 8, 8, 8, 8);

                btns[i] = go.GetComponent<UnityEngine.UI.Button>();
                pills[i] = pill;
            }
            return dock.gameObject;
        }
    }
}
#endif
