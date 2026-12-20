#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static BattleHudController BuildUI08_Battle(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI08_Battle", parent, out var cg);

            // Top Battle Status Bar (Raw Clean UI block)
            var topBar = CreatePanelBlock("BattleTopBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 108));

            var turnPill = CreateTMP("TurnPill", topBar.transform, "TURN 1  •  PLAYER", 23, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            turnPill.enableAutoSizing = true; turnPill.fontSizeMin = 16; turnPill.fontSizeMax = 24;
            SetRect(turnPill.rectTransform, new Vector2(0, 0.5f), new Vector2(0.56f, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 16), new Vector2(-24, 34));

            var towerTxt = CreateTMP("TowerCountdown", topBar.transform, "TOWER: 3", 19, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            towerTxt.enableAutoSizing = true; towerTxt.fontSizeMin = 14; towerTxt.fontSizeMax = 20;
            SetRect(towerTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(0.56f, 0.5f), new Vector2(0, 0.5f), new Vector2(20, -18), new Vector2(-24, 30));

            var spdBtn = CreateCleanButton("SpeedButton", topBar.transform, RawBtnSecondary, RawBorderGold, "x1", 20, UIPalette.GoldLight);
            SetRect((RectTransform)spdBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-306, 0), new Vector2(84, 88));
            var spdLbl = spdBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var csBtn = CreateCleanButton("CutsceneButton", topBar.transform, RawBtnSecondary, RawBorderCyan, "FX ON", 18, UIPalette.CyanLight);
            SetRect((RectTransform)csBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-204, 0), new Vector2(94, 88));
            var csLbl = csBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var perfBtn = CreateIconBadgeButton("PerfButton", topBar.transform, "PERF", RawBtnSecondary, RawBorderSubtle, UIPalette.Ivory, 17);
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-108, 0), new Vector2(88, 88));

            var setBtn = CreateIconBadgeButton("SettingsButton", topBar.transform, "SET", RawBtnSecondary, RawBorderGold, UIPalette.GoldLight, 17);
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(88, 88));

            // Floating Enemy Intent + HP Bars
            var eRoots = new GameObject[3];
            var eRects = new RectTransform[3];
            var eHighs = new UnityEngine.UI.Image[3];
            var eFills = new UnityEngine.UI.Image[3];
            var eHpTxts = new TMPro.TextMeshProUGUI[3];
            var eIntTxts = new TMPro.TextMeshProUGUI[3];
            var eIntIcons = new UnityEngine.UI.Image[3];
            var eBlkRoots = new GameObject[3];
            var eBlkTxts = new TMPro.TextMeshProUGUI[3];
            var eStatTxts = new TMPro.TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
            {
                var container = new GameObject($"EnemyBadge_{i}", typeof(RectTransform));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 240f, 520f), new Vector2(206, 94));

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.85f), false);
                Stretch(hi.rectTransform, -5, -5, -5, -5);
                hi.gameObject.SetActive(false);

                var intentPill = CreatePanelBlock("IntentPill", container.transform, new Color(0.11f, 0.08f, 0.16f, 0.96f), RawBorderSubtle, 1.5f, false);
                SetRect(intentPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(186, 34));

                var intIco = CreateImg("IntentIcon", intentPill.transform, null, UIPalette.DangerRed, false);
                SetRect(intIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(10, 22));

                var intTxt = CreateTMP("IntentTxt", intentPill.transform, "ATK 8", 17, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                intTxt.enableAutoSizing = true; intTxt.fontSizeMin = 12; intTxt.fontSizeMax = 17;
                intTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(intTxt.rectTransform, 24, 2, 10, 2);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(206, 36));

                var hpFill = CreateImg("HpFill", hpFrame.transform, null, new Color(0.84f, 0.25f, 0.29f, 1f), false);
                hpFill.type = UnityEngine.UI.Image.Type.Filled;
                hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpFill.fillAmount = 1f;
                Stretch(hpFill.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "68/68", 19, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 14; hpTxt.fontSizeMax = 19;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(44, 34));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "0", 16, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);
                blkShield.gameObject.SetActive(false);

                var statTxt = CreateTMP("StatusTxt", container.transform, "", 14, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                statTxt.outlineWidth = 0.24f; statTxt.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(statTxt.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(0, 22));

                eRoots[i] = container;
                eRects[i] = cRt;
                eHighs[i] = hi;
                eFills[i] = hpFill;
                eHpTxts[i] = hpTxt;
                eIntTxts[i] = intTxt;
                eIntIcons[i] = intIco;
                eBlkRoots[i] = blkShield.gameObject;
                eBlkTxts[i] = blkTxt;
                eStatTxts[i] = statTxt;
            }

            // Floating Ally HP + Block Bars
            var aRects = new RectTransform[3];
            var aBtns = new UnityEngine.UI.Button[3];
            var aHighs = new UnityEngine.UI.Image[3];
            var aHpFills = new UnityEngine.UI.Image[3];
            var aHpTxts = new TMPro.TextMeshProUGUI[3];
            var aBlkRoots = new GameObject[3];
            var aBlkTxts = new TMPro.TextMeshProUGUI[3];
            var aStatTxts = new TMPro.TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
            {
                var container = new GameObject($"AllyBadge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 240f, -440f), new Vector2(206, 52));
                var hit = container.GetComponent<UnityEngine.UI.Image>();
                hit.color = new Color(1, 1, 1, 0.004f);
                hit.raycastTarget = true;

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.88f), false);
                Stretch(hi.rectTransform, -4, -4, -4, -4);
                hi.gameObject.SetActive(false);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(206, 38));

                var hpF = CreateImg("HpFill", hpFrame.transform, null, new Color(0.24f, 0.72f, 0.44f, 1f), false);
                hpF.type = UnityEngine.UI.Image.Type.Filled;
                hpF.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpF.fillAmount = 1f;
                Stretch(hpF.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "140/140", 19, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 14; hpTxt.fontSizeMax = 19;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(44, 34));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "8", 16, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);

                var st = CreateTMP("AllyStat", container.transform, "", 14, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                st.outlineWidth = 0.24f; st.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(st.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(0, 22));

                aRects[i] = cRt;
                aBtns[i] = container.GetComponent<UnityEngine.UI.Button>();
                aHighs[i] = hi;
                aHpFills[i] = hpF;
                aHpTxts[i] = hpTxt;
                aBlkRoots[i] = blkShield.gameObject;
                aBlkTxts[i] = blkTxt;
                aStatTxts[i] = st;
            }

            // Transient Toast Log
            var logPill = CreatePanelBlock("LogPill", root, RawPanelBg, RawBorderSubtle, 1.5f, false);
            SetRect(logPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 404), new Vector2(680, 44));
            var logGrp = logPill.gameObject.AddComponent<CanvasGroup>();
            logGrp.alpha = 0f;
            var logTxt = CreateTMP("CombatLog", logPill.transform, "", 18, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            logTxt.enableAutoSizing = true; logTxt.fontSizeMin = 13; logTxt.fontSizeMax = 19;
            Stretch(logTxt.rectTransform, 18, 2, 18, 2);
            logPill.gameObject.SetActive(false);

            // Drag Target Preview Pill
            var dragPrev = CreatePanelBlock("DragPreviewPill", root, new Color(0.08f, 0.22f, 0.34f, 0.96f), RawBorderCyan, 2f, false);
            SetRect(dragPrev.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 456), new Vector2(720, 48));
            var dragPrevTxt = CreateTMP("DragPreviewText", dragPrev.transform, "", 19, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            dragPrevTxt.enableAutoSizing = true; dragPrevTxt.fontSizeMin = 13; dragPrevTxt.fontSizeMax = 20;
            Stretch(dragPrevTxt.rectTransform, 18, 2, 18, 2);
            dragPrev.gameObject.SetActive(false);

            // Bottom Battle Dock (Raw Clean block, fits 9:16 1080px AND 9:20 966px with zero overlap)
            var handDock = CreatePanelBlock("BottomBattleDock", root, new Color(0.04f, 0.07f, 0.13f, 0.94f), RawBorderSubtle, 2f, false);
            SetRect(handDock.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 392));

            // Pre-Battle Deploy Bar
            var deployBar = CreatePanelBlock("DeployBar", handDock.transform, RawPanelBg, RawBorderCyan, 2f, true);
            SetRect(deployBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(580, 196));

            var depHint = CreateTMP("DeployHint", deployBar.transform, "DEPLOY HERO  •  Tap Ally hex or READY", 20, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            depHint.enableAutoSizing = true; depHint.fontSizeMin = 14; depHint.fontSizeMax = 21;
            SetRect(depHint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-32, 54));

            var resetDepBtn = CreateCleanButton("ResetDeployButton", deployBar.transform, RawBtnSecondary, RawBorderSubtle, "RESET", 20, UIPalette.Ivory);
            SetRect((RectTransform)resetDepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-132, 20), new Vector2(210, 92));

            var readyBtn = CreateCleanButton("ReadyButton", deployBar.transform, RawBtnPrimary, UIPalette.GoldLight, "READY", 26, UIPalette.NavyDeep);
            SetRect((RectTransform)readyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(122, 18), new Vector2(246, 96));

            // 4 Fanned Interactive Dual-Cards
            var handCards = new DualCardView[4];
            for (int i = 0; i < 4; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, handDock.transform);
                cGo.name = $"HandCard_{i}";
                SetRect((RectTransform)cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 156f, 24f), new Vector2(156, 236));
                handCards[i] = cGo.GetComponent<DualCardView>();
            }

            // LEFT COLUMN: Energy Block + Draw Pile Button (both >= 92px tall -> >= 46px at 540px)
            var energyOrb = CreatePanelBlock("EnergyOrb", handDock.transform, RawPanelAlt, RawBorderGold, 2.5f, false);
            SetRect(energyOrb.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 114), new Vector2(122, 116));
            var energyHdr = CreateTMP("EnergyLbl", energyOrb.transform, "ENERGY", 14, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(energyHdr.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-8, 22));
            var energyTxt = CreateTMP("EnergyText", energyOrb.transform, "3/3", 36, UIPalette.EnergyGold, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(energyTxt.rectTransform, 4, 8, 4, 30);

            var deckBtn = CreateCleanButton("DeckCounter", handDock.transform, RawBtnSecondary, RawBorderCyan, "", 16, UIPalette.Ivory);
            SetRect((RectTransform)deckBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(142, 92));
            var deckLbl = CreateTMP("DeckLbl", deckBtn.transform, "DRAW", 17, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(deckLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(0, 32));
            var deckCnt = CreateTMP("DeckCount", deckBtn.transform, "8", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(deckCnt.rectTransform, new Vector2(0.55f, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(0, 38));

            // RIGHT COLUMN: END TURN CTA + Discard Pile Button
            var endBtn = CreateCleanButton("EndTurnButton", handDock.transform, RawBtnPrimary, UIPalette.GoldLight, "END\nTURN", 24, UIPalette.NavyDeep);
            SetRect((RectTransform)endBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 114), new Vector2(132, 116));
            var endLbl = endBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            endLbl.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var discBtn = CreateCleanButton("DiscardCounter", handDock.transform, RawBtnSecondary, RawBorderGold, "", 16, UIPalette.Ivory);
            SetRect((RectTransform)discBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(142, 92));
            var discLbl = CreateTMP("DiscLbl", discBtn.transform, "DISC", 17, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(discLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(0, 32));
            var discCnt = CreateTMP("DiscCount", discBtn.transform, "0", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(discCnt.rectTransform, new Vector2(0.55f, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(0, 38));

            // PILE VIEWER MODAL (fits 966px 9:20 width cleanly)
            var pileRoot = new GameObject("PileViewerModal", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pileRoot.transform.SetParent(root, false);
            Stretch((RectTransform)pileRoot.transform, 0, 0, 0, 0);
            var pileScrim = pileRoot.GetComponent<UnityEngine.UI.Image>();
            pileScrim.color = new Color(0.02f, 0.04f, 0.09f, 0.88f);
            pileScrim.raycastTarget = true;

            var pileBox = CreatePanelBlock("PileBox", pileRoot.transform, RawPanelBg, RawBorderGold, 2.5f, true);
            SetRect(pileBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, 1240));
            var pileTitle = CreateTMP("PileTitle", pileBox.transform, "DRAW PILE (8)", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(pileTitle.rectTransform, new Vector2(0, 1), new Vector2(0.75f, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(0, 64));

            var pileClose = CreateCleanButton("CloseButton", pileBox.transform, RawBtnSecondary, RawBorderGold, "X", 28, UIPalette.GoldLight);
            SetRect((RectTransform)pileClose.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -16), new Vector2(90, 90));

            var pileEmpty = CreateTMP("EmptyLabel", pileBox.transform, "No cards in this pile.", 24, UIPalette.Muted, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(pileEmpty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 48));
            pileEmpty.gameObject.SetActive(false);

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(pileBox.transform, false);
            Stretch((RectTransform)scrollGo.transform, 24, 24, 24, 114);
            scrollGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.02f);

            var gridGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            gridGo.transform.SetParent(scrollGo.transform, false);
            var gridRt = (RectTransform)gridGo.transform;
            gridRt.anchorMin = new Vector2(0, 1); gridRt.anchorMax = new Vector2(1, 1); gridRt.pivot = new Vector2(0.5f, 1);
            gridRt.anchoredPosition = Vector2.zero; gridRt.sizeDelta = new Vector2(0, 960);
            var glg = gridGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            glg.cellSize = new Vector2(236, 336);
            glg.spacing = new Vector2(18, 18);
            glg.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.padding = new RectOffset(12, 12, 12, 20);
            glg.childAlignment = TextAnchor.UpperCenter;
            gridGo.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            sr.content = gridRt;
            sr.viewport = (RectTransform)scrollGo.transform;
            sr.horizontal = false;

            var pilePool = new DualCardView[12];
            for (int i = 0; i < 12; i++)
            {
                var pc = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, gridRt);
                pc.name = $"PileCard_{i}";
                pilePool[i] = pc.GetComponent<DualCardView>();
            }
            pileRoot.SetActive(false);

            // CARD DETAIL MODAL
            var detRoot = new GameObject("CardDetailModal", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            detRoot.transform.SetParent(root, false);
            Stretch((RectTransform)detRoot.transform, 0, 0, 0, 0);
            var detScrim = detRoot.GetComponent<UnityEngine.UI.Image>();
            detScrim.color = new Color(0.02f, 0.04f, 0.09f, 0.86f);
            detScrim.raycastTarget = true;
            var detClose = detRoot.GetComponent<UnityEngine.UI.Button>();

            var detBox = CreatePanelBlock("DetailBox", detRoot.transform, RawPanelBg, RawBorderCyan, 2.5f, false);
            SetRect(detBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 1080));

            var detCardGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, detBox.transform);
            detCardGo.name = "DetailCard";
            SetRect((RectTransform)detCardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 224), new Vector2(310, 468));
            var detCardView = detCardGo.GetComponent<DualCardView>();

            var uhBox = CreatePanelBlock("UnitEffectBox", detBox.transform, RawBgDeep, RawBorderCyan, 2f, false);
            SetRect(uhBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -118), new Vector2(720, 152));
            var detUhName = CreateTMP("UnitHalfTitle", uhBox.transform, "UNIT HALF  •  Guard", 25, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detUhName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-40, 36));
            var detUhDesc = CreateTMP("UnitHalfDesc", uhBox.transform, "Grant +10 Block and Reflect.", 23, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detUhDesc.enableAutoSizing = true; detUhDesc.fontSizeMin = 17; detUhDesc.fontSizeMax = 24;
            detUhDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detUhDesc.rectTransform, 20, 14, 20, 54);

            var thBox = CreatePanelBlock("TerrainEffectBox", detBox.transform, RawBgDeep, RawBorderGold, 2f, false);
            SetRect(thBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(720, 152));
            var detThName = CreateTMP("TerrainHalfTitle", thBox.transform, "TERRAIN HALF  •  Seal Hex", 25, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detThName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-40, 36));
            var detThDesc = CreateTMP("TerrainHalfDesc", thBox.transform, "Lock an empty tile, blocking cast and movement.", 23, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detThDesc.enableAutoSizing = true; detThDesc.fontSizeMin = 17; detThDesc.fontSizeMax = 24;
            detThDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detThDesc.rectTransform, 20, 14, 20, 54);

            var detHint = CreateTMP("CloseHint", detBox.transform, "Tap anywhere to close", 22, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(detHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(460, 44));
            detRoot.SetActive(false);

            var ctrl = root.gameObject.AddComponent<BattleHudController>();
            ctrl.WireRefs(cg, turnPill, towerTxt, logTxt, spdBtn, spdLbl, csBtn, csLbl, perfBtn, setBtn, endBtn,
                deployBar.gameObject, depHint, readyBtn, resetDepBtn,
                energyTxt, energyOrb, deckBtn, deckCnt, discBtn, discCnt,
                handDock.rectTransform, dragPrev.gameObject, dragPrevTxt, dragPrev, handCards,
                eRoots, eRects, eHighs, eFills, eHpTxts, eIntTxts, eIntIcons, eBlkRoots, eBlkTxts, eStatTxts,
                aRects, aBtns, aHighs, aHpFills, aHpTxts, aBlkRoots, aBlkTxts, aStatTxts,
                pileRoot, pileTitle, pileEmpty, pileClose, gridRt, pilePool,
                detRoot, detCardView, detClose, logGrp,
                detUhName, detUhDesc, detThName, detThDesc);
            return ctrl;
        }
    }
}
#endif
