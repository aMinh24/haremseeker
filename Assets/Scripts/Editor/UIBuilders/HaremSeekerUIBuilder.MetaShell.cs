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

        private static LobbyScreenController BuildUI02_Lobby(Transform parent)
        {
            var root = CreateScreenRoot("UI02_Lobby", parent, out var cg);

            // Top bar ONLY (center transparent so 3D Lobby Diorama shines!)
            var topBar = CreatePanelBlock("TopBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 128));

            var avatar = CreatePanelBlock("Avatar", topBar.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(avatar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(92, 92));
            var avTxt = CreateTMP("AvatarLbl", avatar.transform, "CMD", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(avTxt.rectTransform, 0, 0, 0, 0);

            var cmdName = CreateTMP("CommanderName", topBar.transform, "COMMANDER", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(cmdName.rectTransform, new Vector2(0, 0.5f), new Vector2(0.66f, 0.5f), new Vector2(0, 0.5f), new Vector2(122, 22), new Vector2(-122, 42));
            var progTxt = CreateTMP("ProgressText", topBar.transform, "Floor 2/5  •  Deck 12 Cards", 26, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(progTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(0.66f, 0.5f), new Vector2(0, 0.5f), new Vector2(122, -22), new Vector2(-122, 36));

            var perfBtn = CreateIconBadgeButton("PerfButton", topBar.transform, "PERF", RawBtnSecondary, RawBorderSubtle, UIPalette.Ivory, 26);
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-124, 0), new Vector2(102, 94));

            var setBtn = CreateIconBadgeButton("SettingsButton", topBar.transform, "SET", RawBtnSecondary, RawBorderGold, UIPalette.GoldLight, 26);
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(100, 94));

            var toastPill = CreatePanelBlock("ToastPill", root, RawPanelBg, RawBorderGold, 2f, false);
            SetRect(toastPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 420), new Vector2(760, 62));
            toastPill.gameObject.SetActive(false);
            var toast = CreateTMP("ToastText", toastPill.transform, "", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(toast.rectTransform, 18, 4, 18, 4);

            // Action row above bottom dock (responsive across 9:16 1080px & 9:20 966px)
            var ctaRow = new GameObject("LobbyCtaRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            ctaRow.transform.SetParent(root, false);
            SetRect((RectTransform)ctaRow.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 174), new Vector2(-28, 136));
            var hlg = ctaRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var pvpBtn = CreateCleanButton("AsyncPvpButton", ctaRow.transform, RawBtnSecondary, RawBorderSubtle, "ASYNC PVP", 30, UIPalette.CyanLight);
            var playBtn = CreateCleanButton("PlayButton", ctaRow.transform, RawBtnPrimary, UIPalette.GoldLight, "PLAY RUN", 38, UIPalette.NavyDeep, 3f);
            var quickBtn = CreateCleanButton("Quick3v3Button", ctaRow.transform, new Color(0.11f, 0.34f, 0.46f, 1f), RawBorderCyan, "QUICK 3V3", 32, UIPalette.Ivory, 2.5f);

            var ctrl = root.gameObject.AddComponent<LobbyScreenController>();
            ctrl.WireRefs(cg, playBtn, pvpBtn, quickBtn, perfBtn, setBtn, progTxt, toast);
            return ctrl;
        }

        private static SquadScreenController BuildUI03_Squad(Transform parent)
        {
            var root = CreateScreenRoot("UI03_Squad", parent, out var cg);
            var bg = CreateImg("BG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "SQUAD FORMATION  •  10-HEX", out var backBtn);

            var prev = CreatePanelBlock("PreviewPanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(prev.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(-32, 200));
            var pPort = CreatePanelBlock("PreviewPortrait", prev.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(pPort.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(140, 140));
            var pPortCode = CreateTMP("Code", pPort.transform, "AUR", 34, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(pPortCode.rectTransform, 4, 4, 4, 4);

            var pName = CreateTMP("PreviewName", prev.transform, "Aurelia  •  Vanguard  (EARTH)", 32, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(pName.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(180, 50), new Vector2(-200, 46));
            var pStats = CreateTMP("PreviewStats", prev.transform, "HP 140   ATK 24   SPD 18   BLK 32", 26, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(pStats.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(180, 4), new Vector2(-200, 40));

            var presetA = CreateCleanButton("PresetABtn", prev.transform, RawBtnPrimary, UIPalette.GoldLight, "TEAM A", 26, UIPalette.NavyDeep);
            SetRect((RectTransform)presetA.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(180, 12), new Vector2(196, 72));
            var presetB = CreateCleanButton("PresetBBtn", prev.transform, RawBtnSecondary, RawBorderCyan, "TEAM B", 26, UIPalette.CyanLight);
            SetRect((RectTransform)presetB.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(390, 12), new Vector2(196, 72));

            var gridPanel = CreatePanelBlock("FormationGridPanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(gridPanel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(-32, 680));
            var frontTag = CreateTMP("FrontTag", gridPanel.transform, "▲  ENEMY SIDE (FRONT ROW)  ▲", 26, UIPalette.DangerSoft, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(frontTag.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(-40, 38));

            var hexBtns = new UnityEngine.UI.Button[10];
            var hexPorts = new UnityEngine.UI.Image[10];
            var hexRims = new UnityEngine.UI.Image[10];
            var hexLabels = new TMPro.TextMeshProUGUI[10];
            int[] rowCounts = { 3, 2, 3, 2 };
            int idx = 0;
            for (int r = 0; r < rowCounts.Length; r++)
            {
                int count = rowCounts[r];
                float y = 186f - r * 136f;
                for (int c = 0; c < count; c++)
                {
                    float x = (c - (count - 1) * 0.5f) * 214f;
                    var hGo = new GameObject($"HexSlot_{idx}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    hGo.transform.SetParent(gridPanel.transform, false);
                    var hRt = (RectTransform)hGo.transform;
                    SetRect(hRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(174, 120));
                    var rimImg = hGo.GetComponent<UnityEngine.UI.Image>();
                    rimImg.color = RawPanelAlt;
                    rimImg.raycastTarget = true;
                    var outline = hGo.AddComponent<UnityEngine.UI.Outline>();
                    outline.effectColor = RawBorderCyan;
                    outline.effectDistance = new Vector2(2f, -2f);

                    var port = CreatePanelBlock("HeroToken", hGo.transform, UIPalette.ElemEarth, UIPalette.Ivory, 1.5f, false);
                    SetRect(port.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(64, 64));
                    port.gameObject.SetActive(false);

                    var lbl = CreateTMP("Label", hGo.transform, $"H{idx + 1}", 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                    SetRect(lbl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(-12, 34));

                    hexBtns[idx] = hGo.GetComponent<UnityEngine.UI.Button>();
                    hexPorts[idx] = port;
                    hexRims[idx] = rimImg;
                    hexLabels[idx] = lbl;
                    idx++;
                }
            }

            var stripBg = CreatePanelBlock("HeroStrip", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 268), new Vector2(-32, 168));
            var stripRow = new GameObject("StripRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            stripRow.transform.SetParent(stripBg.transform, false);
            Stretch((RectTransform)stripRow.transform, 14, 14, 14, 14);
            var slg = stripRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            slg.spacing = 10f; slg.childControlWidth = true; slg.childForceExpandWidth = true; slg.childControlHeight = true; slg.childForceExpandHeight = true;

            var stripBtns = new UnityEngine.UI.Button[6];
            var stripHis = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6; i++)
            {
                var h = DemoUIDataCatalog.Heroes[i];
                var slot = new GameObject($"HeroStrip_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(stripRow.transform, false);
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.element), 0.35f);
                hitImg.raycastTarget = true;

                var hi = CreateImg("Highlight", slot.transform, null, UIPalette.GoldLight, false);
                Stretch(hi.rectTransform, -4, -4, -4, -4);
                hi.gameObject.SetActive(i == 0);

                var swName = CreateTMP("Name", slot.transform, h.name.ToUpperInvariant(), 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                swName.enableAutoSizing = true; swName.fontSizeMin = 18; swName.fontSizeMax = 24;
                Stretch(swName.rectTransform, 6, 6, 6, 6);

                stripBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                stripHis[i] = hi;
            }

            var confirmBtn = CreateCleanButton("ConfirmButton", root, RawBtnPrimary, UIPalette.GoldLight, "CONFIRM SQUAD", 34, UIPalette.NavyDeep);
            SetRect((RectTransform)confirmBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 168), new Vector2(480, 98));

            var ctrl = root.gameObject.AddComponent<SquadScreenController>();
            ctrl.WireRefs(cg, pPort, pName, pStats, presetA, presetB, backBtn, confirmBtn,
                hexBtns, hexPorts, hexRims, hexLabels, stripBtns, stripHis);
            return ctrl;
        }

        private static HeroDetailScreenController BuildUI04_HeroDetail(Transform parent)
        {
            var root = CreateScreenRoot("UI04_HeroDetail", parent, out var cg);
            var bg = CreateImg("BG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "HERO ARCHIVE", out var backBtn);

            var topCard = CreatePanelBlock("ShowcasePanel", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topCard.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -134), new Vector2(-32, 460));

            var port = CreatePanelBlock("ShowcasePortrait", topCard.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(port.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 18), new Vector2(260, 290));
            var portLbl = CreateTMP("PortLbl", port.transform, "AURELIA", 30, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(portLbl.rectTransform, 8, 8, 8, 8);
            var elem = CreatePanelBlock("ElementGem", port.transform, UIPalette.ElemEarth, UIPalette.NavyDeep, 2f, false);
            SetRect(elem.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(44, 44));

            var nm = CreateTMP("NameTitle", topCard.transform, "Aurelia  •  Vanguard", 36, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(nm.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(304, -36), new Vector2(-324, 50));
            var stars = CreateTMP("StarsText", topCard.transform, "EARTH  •  3-STAR  VANGUARD", 25, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(stars.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(304, -90), new Vector2(-324, 36));

            var hpF = CreateStatBar(topCard.transform, "HP", UIPalette.HpGreen, -152, out var hpV);
            var atkF = CreateStatBar(topCard.transform, "ATK", UIPalette.DangerRed, -210, out var atkV);
            var spdF = CreateStatBar(topCard.transform, "SPD", UIPalette.EnergyGold, -268, out var spdV);
            var blkF = CreateStatBar(topCard.transform, "BLK", UIPalette.BlockCyan, -326, out var blkV);

            var lore = CreateTMP("LoreText", topCard.transform, "Iron-willed paladin guarding the shattered sky bridges.", 25, UIPalette.Muted, TMPro.FontStyles.Italic, TMPro.TextAlignmentOptions.Center);
            SetRect(lore.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(-36, 48));

            var pBtn = CreateSkillCard(root, "SkillPassive", "PASSIVE", "PASSIVE", -268f, 120f);
            var stBtn = CreateSkillCard(root, "SkillStar", "STAR", "STAR DIAL", 0f, 120f);
            var suBtn = CreateSkillCard(root, "SkillSun", "SUN", "SUN DIAL", 268f, 120f);

            var skPanel = CreatePanelBlock("SkillDetailPanel", root, RawPanelBg, RawBorderCyan, 2f, false);
            SetRect(skPanel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -86), new Vector2(-32, 224));
            var skHead = CreateTMP("SkillHead", skPanel.transform, "PASSIVE  •  Bastion Oath", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(skHead.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(-48, 44));
            var skDesc = CreateTMP("SkillDesc", skPanel.transform, "Start battle with +8 Block on Earth tiles.", 28, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            Stretch(skDesc.rectTransform, 24, 18, 24, 72);

            var pulseBtn = CreateCleanButton("TestPulseButton", root, RawBtnPrimary, UIPalette.GoldLight, "TEST PULSE FX", 32, UIPalette.NavyDeep);
            SetRect((RectTransform)pulseBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 354), new Vector2(420, 98));

            var stripBg = CreatePanelBlock("HeroSwitcher", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 174), new Vector2(-32, 160));
            var swRow = new GameObject("SwitchRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            swRow.transform.SetParent(stripBg.transform, false);
            Stretch((RectTransform)swRow.transform, 14, 14, 14, 14);
            var hlg = swRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f; hlg.childControlWidth = true; hlg.childForceExpandWidth = true; hlg.childControlHeight = true; hlg.childForceExpandHeight = true;

            var swBtns = new UnityEngine.UI.Button[6];
            var swHis = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6; i++)
            {
                var h = DemoUIDataCatalog.Heroes[i];
                var slot = new GameObject($"Switch_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(swRow.transform, false);
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = Color.Lerp(RawPanelAlt, UIPalette.ElementColor(h.element), 0.35f);
                hitImg.raycastTarget = true;

                var hi = CreateImg("Hi", slot.transform, null, UIPalette.GoldLight, false);
                Stretch(hi.rectTransform, -4, -4, -4, -4);
                hi.gameObject.SetActive(i == 0);

                var swName = CreateTMP("Name", slot.transform, h.name.ToUpperInvariant(), 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                swName.enableAutoSizing = true; swName.fontSizeMin = 18; swName.fontSizeMax = 24;
                Stretch(swName.rectTransform, 6, 6, 6, 6);

                swBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                swHis[i] = hi;
            }

            var ctrl = root.gameObject.AddComponent<HeroDetailScreenController>();
            ctrl.WireRefs(cg, port, elem, nm, stars, hpF, atkF, spdF, blkF, hpV, atkV, spdV, blkV,
                lore, pBtn, stBtn, suBtn, skHead, skDesc, pulseBtn, backBtn, swBtns, swHis);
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

        private static SkyMapScreenController BuildUI06_SkyMap(Transform parent)
        {
            var root = CreateScreenRoot("UI06_SkyMap", parent, out var cg);
            var bg = CreateImg("SkyBG", root, null, RawBgDeep, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "SKY RUN  •  5 NODES", out var backBtn);

            var statusBar = CreatePanelBlock("RunStatusBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(statusBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(-24, 114));

            var hpFills = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                var bBg = CreatePanelBlock($"HpBg_{i}", statusBar.transform, RawBgDeep, RawBorderSubtle, 1.5f, false);
                SetRect(bBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16 + i * 98, 0), new Vector2(88, 36));
                var f = CreateImg($"HpFill_{i}", bBg.transform, null, UIPalette.HpGreen, false);
                f.type = UnityEngine.UI.Image.Type.Filled;
                f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                f.fillAmount = 0.9f;
                Stretch(f.rectTransform, 3, 3, 3, 3);
                hpFills[i] = f;
            }

            var pwrLabels = new TMPro.TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = CreatePanelBlock($"PwrSlot_{i}", statusBar.transform, RawPanelAlt, i < 2 ? RawBorderCyan : RawBorderSubtle, 1.5f, false);
                SetRect(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-92 + i * 84, 0), new Vector2(78, 66));
                var lbl = CreateTMP("Lbl", slot.transform, i < 2 ? "CORE" : "EMPTY", 20, i < 2 ? UIPalette.CyanLight : UIPalette.Muted, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(lbl.rectTransform, 4, 4, 4, 4);
                pwrLabels[i] = lbl;
            }

            var deckBtn = CreateCleanButton("DeckButton", statusBar.transform, RawBtnPrimary, UIPalette.GoldLight, "DECK 12", 26, UIPalette.NavyDeep);
            SetRect((RectTransform)deckBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(204, 92));
            var deckTxt = deckBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var nodeDefs = DemoUIDataCatalog.CreateDefaultMapNodes();
            var nBtns = new UnityEngine.UI.Button[5];
            var nRings = new UnityEngine.UI.Image[5];
            var nTitles = new TMPro.TextMeshProUGUI[5];
            var nSubs = new TMPro.TextMeshProUGUI[5];
            var nGlows = new UnityEngine.UI.Image[5];
            var nLocks = new UnityEngine.UI.Image[5];
            Vector2[] nodePos = {
                new Vector2(-180, -560),
                new Vector2(180, -310),
                new Vector2(-150, -50),
                new Vector2(170, 200),
                new Vector2(0, 460)
            };

            for (int i = 0; i < 4; i++)
            {
                Vector2 a = nodePos[i];
                Vector2 b = nodePos[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 diff = b - a;
                float len = diff.magnitude;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                var line = CreateImg($"PathLine_{i}", root, null, i == 0 ? UIPalette.HpGreen : RawBorderSubtle, false);
                SetRect(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mid, new Vector2(len, 10));
                line.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            }

            for (int i = 0; i < 5; i++)
            {
                var n = nodeDefs[i];
                var nGo = new GameObject($"MapNode_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                nGo.transform.SetParent(root, false);
                SetRect((RectTransform)nGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), nodePos[i], new Vector2(380, 154));
                var bgImg = nGo.GetComponent<UnityEngine.UI.Image>();
                bgImg.color = n.isCurrent ? new Color(0.14f, 0.27f, 0.45f, 0.98f) : RawPanelBg;
                bgImg.raycastTarget = true;
                var outline = nGo.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = n.isCurrent ? RawBorderCyan : RawBorderSubtle;
                outline.effectDistance = new Vector2(2f, -2f);

                var nodeGlow = CreateImg("SelectionGlow", nGo.transform, null, new Color(0.30f, 0.88f, 1f, 0.30f), false);
                Stretch(nodeGlow.rectTransform, -5, -5, -5, -5);
                nodeGlow.gameObject.SetActive(n.isCurrent);

                var nt = CreateTMP("Title", nGo.transform, n.title, 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                SetRect(nt.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(-24, 42));

                var subPill = CreatePanelBlock("SubPill", nGo.transform, RawBgDeep, RawBorderSubtle, 1f, false);
                SetRect(subPill.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(-36, 42));
                var ns = CreateTMP("Subtitle", subPill.transform, n.subtitle, 24, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(ns.rectTransform, 10, 2, 10, 2);

                var lockBadge = CreatePanelBlock("LockBadge", nGo.transform, RawBgDeep, RawBorderGold, 1.5f, false);
                SetRect(lockBadge.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(84, 34));
                var lockTxt = CreateTMP("LockTxt", lockBadge.transform, "LOCK", 20, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(lockTxt.rectTransform, 2, 0, 2, 0);
                lockBadge.gameObject.SetActive(!n.cleared && !n.isCurrent);

                nBtns[i] = nGo.GetComponent<UnityEngine.UI.Button>();
                nRings[i] = bgImg;
                nTitles[i] = nt;
                nSubs[i] = ns;
                nGlows[i] = nodeGlow;
                nLocks[i] = lockBadge;
            }

            var ctrl = root.gameObject.AddComponent<SkyMapScreenController>();
            ctrl.WireRefs(cg, backBtn, deckBtn, deckTxt, nBtns, nRings, nTitles, nSubs, hpFills, pwrLabels, nGlows, nLocks);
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
