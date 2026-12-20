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

            // Top Battle Status Bar (Raw Clean UI block, 1080x1920 readable sizes)
            var topBar = CreatePanelBlock("BattleTopBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 124));

            var turnPill = CreateTMP("TurnPill", topBar.transform, "TURN 1  •  PLAYER", 32, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            turnPill.enableAutoSizing = true; turnPill.fontSizeMin = 24; turnPill.fontSizeMax = 32;
            SetRect(turnPill.rectTransform, new Vector2(0, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 20), new Vector2(-24, 44));

            var towerTxt = CreateTMP("TowerCountdown", topBar.transform, "TOWER: 3", 26, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            towerTxt.enableAutoSizing = true; towerTxt.fontSizeMin = 22; towerTxt.fontSizeMax = 26;
            SetRect(towerTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, 0.5f), new Vector2(20, -22), new Vector2(-24, 36));

            var spdBtn = CreateCleanButton("SpeedButton", topBar.transform, RawBtnSecondary, RawBorderGold, "x1", 28, UIPalette.GoldLight);
            SetRect((RectTransform)spdBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-346, 0), new Vector2(92, 94));
            var spdLbl = spdBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var csBtn = CreateCleanButton("CutsceneButton", topBar.transform, RawBtnSecondary, RawBorderCyan, "FX ON", 26, UIPalette.CyanLight);
            SetRect((RectTransform)csBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-224, 0), new Vector2(114, 94));
            var csLbl = csBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var perfBtn = CreateIconBadgeButton("PerfButton", topBar.transform, "PERF", RawBtnSecondary, RawBorderSubtle, UIPalette.Ivory, 26);
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-116, 0), new Vector2(100, 94));

            var setBtn = CreateIconBadgeButton("SettingsButton", topBar.transform, "SET", RawBtnSecondary, RawBorderGold, UIPalette.GoldLight, 26);
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(96, 94));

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
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, 520f), new Vector2(246, 122));

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.85f), false);
                Stretch(hi.rectTransform, -5, -5, -5, -5);
                hi.gameObject.SetActive(false);

                var intentPill = CreatePanelBlock("IntentPill", container.transform, new Color(0.11f, 0.08f, 0.16f, 0.96f), RawBorderSubtle, 1.5f, false);
                SetRect(intentPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(236, 44));

                var intIco = CreateImg("IntentIcon", intentPill.transform, null, UIPalette.DangerRed, false);
                SetRect(intIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(12, 26));

                var intTxt = CreateTMP("IntentTxt", intentPill.transform, "ATK 8", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                intTxt.enableAutoSizing = true; intTxt.fontSizeMin = 21; intTxt.fontSizeMax = 26;
                intTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(intTxt.rectTransform, 26, 2, 10, 2);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(246, 48));

                var hpFill = CreateImg("HpFill", hpFrame.transform, null, new Color(0.84f, 0.25f, 0.29f, 1f), false);
                hpFill.type = UnityEngine.UI.Image.Type.Filled;
                hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpFill.fillAmount = 1f;
                Stretch(hpFill.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "68/68", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 23; hpTxt.fontSizeMax = 28;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10, 0), new Vector2(60, 44));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "0", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);
                blkShield.gameObject.SetActive(false);

                var statTxt = CreateTMP("StatusTxt", container.transform, "", 22, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                statTxt.outlineWidth = 0.24f; statTxt.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(statTxt.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -28), new Vector2(0, 28));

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
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, -440f), new Vector2(246, 62));
                var hit = container.GetComponent<UnityEngine.UI.Image>();
                hit.color = new Color(1, 1, 1, 0.004f);
                hit.raycastTarget = true;

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.88f), false);
                Stretch(hi.rectTransform, -4, -4, -4, -4);
                hi.gameObject.SetActive(false);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(246, 48));

                var hpF = CreateImg("HpFill", hpFrame.transform, null, new Color(0.24f, 0.72f, 0.44f, 1f), false);
                hpF.type = UnityEngine.UI.Image.Type.Filled;
                hpF.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpF.fillAmount = 1f;
                Stretch(hpF.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "140/140", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 23; hpTxt.fontSizeMax = 28;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10, 0), new Vector2(60, 44));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "8", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);

                var st = CreateTMP("AllyStat", container.transform, "", 22, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                st.outlineWidth = 0.24f; st.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(st.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -28), new Vector2(0, 28));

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
            SetRect(logPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 486), new Vector2(760, 56));
            var logGrp = logPill.gameObject.AddComponent<CanvasGroup>();
            logGrp.alpha = 0f;
            var logTxt = CreateTMP("CombatLog", logPill.transform, "", 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            logTxt.enableAutoSizing = true; logTxt.fontSizeMin = 22; logTxt.fontSizeMax = 28;
            Stretch(logTxt.rectTransform, 18, 2, 18, 2);
            logPill.gameObject.SetActive(false);

            // Drag Target Preview Pill
            var dragPrev = CreatePanelBlock("DragPreviewPill", root, new Color(0.08f, 0.22f, 0.34f, 0.96f), RawBorderCyan, 2f, false);
            SetRect(dragPrev.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 550), new Vector2(820, 62));
            var dragPrevTxt = CreateTMP("DragPreviewText", dragPrev.transform, "", 30, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            dragPrevTxt.enableAutoSizing = true; dragPrevTxt.fontSizeMin = 22; dragPrevTxt.fontSizeMax = 30;
            Stretch(dragPrevTxt.rectTransform, 18, 2, 18, 2);
            dragPrev.gameObject.SetActive(false);

            // 2-TIER Bottom Battle Dock (470px tall): Top action strip + Bottom 4 large cards (226x316)
            var handDock = CreatePanelBlock("BottomBattleDock", root, new Color(0.04f, 0.07f, 0.13f, 0.95f), RawBorderSubtle, 2f, false);
            SetRect(handDock.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 470));

            // Pre-Battle Deploy Bar (centered in bottom tier)
            var deployBar = CreatePanelBlock("DeployBar", handDock.transform, RawPanelBg, RawBorderCyan, 2f, true);
            SetRect(deployBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(880, 272));

            var depHint = CreateTMP("DeployHint", deployBar.transform, "DEPLOY HERO  •  Tap Ally hex or READY", 30, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            depHint.enableAutoSizing = true; depHint.fontSizeMin = 24; depHint.fontSizeMax = 32;
            SetRect(depHint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(-36, 76));

            var resetDepBtn = CreateCleanButton("ResetDeployButton", deployBar.transform, RawBtnSecondary, RawBorderSubtle, "RESET", 34, UIPalette.Ivory);
            SetRect((RectTransform)resetDepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-210, 32), new Vector2(340, 114));

            var readyBtn = CreateCleanButton("ReadyButton", deployBar.transform, RawBtnPrimary, UIPalette.GoldLight, "READY", 42, UIPalette.NavyDeep, 3f);
            SetRect((RectTransform)readyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(198, 30), new Vector2(420, 118));

            // 4 Large Interactive Dual-Cards (Bottom Tier: 226x316)
            var handCards = new DualCardView[4];
            for (int i = 0; i < 4; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, handDock.transform);
                cGo.name = $"HandCard_{i}";
                SetRect((RectTransform)cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 246f, -60f), new Vector2(226, 316));
                handCards[i] = cGo.GetComponent<DualCardView>();
            }

            // TOP ACTION STRIP (y=362..458, fits 966px at 9:20 with zero overlap)
            var energyOrb = CreatePanelBlock("EnergyOrb", handDock.transform, RawPanelAlt, RawBorderGold, 2.5f, false);
            SetRect(energyOrb.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 362), new Vector2(190, 96));
            var energyHdr = CreateTMP("EnergyLbl", energyOrb.transform, "ENERGY", 22, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(energyHdr.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(-8, 28));
            var energyTxt = CreateTMP("EnergyText", energyOrb.transform, "3/3", 46, UIPalette.EnergyGold, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(energyTxt.rectTransform, 4, 4, 4, 32);

            var deckBtn = CreateCleanButton("DeckCounter", handDock.transform, RawBtnSecondary, RawBorderCyan, "", 24, UIPalette.Ivory);
            SetRect((RectTransform)deckBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(216, 362), new Vector2(180, 96));
            var deckLbl = CreateTMP("DeckLbl", deckBtn.transform, "DRAW", 26, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(deckLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(0, 42));
            var deckCnt = CreateTMP("DeckCount", deckBtn.transform, "8", 38, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(deckCnt.rectTransform, new Vector2(0.55f, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(0, 48));

            var discBtn = CreateCleanButton("DiscardCounter", handDock.transform, RawBtnSecondary, RawBorderGold, "", 24, UIPalette.Ivory);
            SetRect((RectTransform)discBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(408, 362), new Vector2(180, 96));
            var discLbl = CreateTMP("DiscLbl", discBtn.transform, "DISC", 26, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(discLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(0, 42));
            var discCnt = CreateTMP("DiscCount", discBtn.transform, "0", 38, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(discCnt.rectTransform, new Vector2(0.55f, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(0, 48));

            var endBtn = CreateCleanButton("EndTurnButton", handDock.transform, RawBtnPrimary, UIPalette.GoldLight, "END TURN", 34, UIPalette.NavyDeep, 3f);
            SetRect((RectTransform)endBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 362), new Vector2(276, 96));
            var endLbl = endBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            endLbl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            // PILE VIEWER MODAL (fits 966px 9:20 width cleanly)
            var pileRoot = new GameObject("PileViewerModal", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pileRoot.transform.SetParent(root, false);
            Stretch((RectTransform)pileRoot.transform, 0, 0, 0, 0);
            var pileScrim = pileRoot.GetComponent<UnityEngine.UI.Image>();
            pileScrim.color = new Color(0.02f, 0.04f, 0.09f, 0.88f);
            pileScrim.raycastTarget = true;

            var pileBox = CreatePanelBlock("PileBox", pileRoot.transform, RawPanelBg, RawBorderGold, 2.5f, true);
            SetRect(pileBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 1380));
            var pileTitle = CreateTMP("PileTitle", pileBox.transform, "DRAW PILE (8)", 38, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(pileTitle.rectTransform, new Vector2(0, 1), new Vector2(0.78f, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(0, 72));

            var pileClose = CreateCleanButton("CloseButton", pileBox.transform, RawBtnSecondary, RawBorderGold, "X", 36, UIPalette.GoldLight);
            SetRect((RectTransform)pileClose.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -16), new Vector2(96, 96));

            var pileEmpty = CreateTMP("EmptyLabel", pileBox.transform, "No cards in this pile.", 30, UIPalette.Muted, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(pileEmpty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 56));
            pileEmpty.gameObject.SetActive(false);

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(pileBox.transform, false);
            Stretch((RectTransform)scrollGo.transform, 20, 20, 20, 124);
            scrollGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.02f);

            var gridGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            gridGo.transform.SetParent(scrollGo.transform, false);
            var gridRt = (RectTransform)gridGo.transform;
            gridRt.anchorMin = new Vector2(0, 1); gridRt.anchorMax = new Vector2(1, 1); gridRt.pivot = new Vector2(0.5f, 1);
            gridRt.anchoredPosition = Vector2.zero; gridRt.sizeDelta = new Vector2(0, 1100);
            var glg = gridGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            glg.cellSize = new Vector2(264, 368);
            glg.spacing = new Vector2(16, 16);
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
            SetRect(detBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 1260));

            var detCardGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, detBox.transform);
            detCardGo.name = "DetailCard";
            SetRect((RectTransform)detCardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(340, 476));
            var detCardView = detCardGo.GetComponent<DualCardView>();

            var uhBox = CreatePanelBlock("UnitEffectBox", detBox.transform, RawBgDeep, RawBorderCyan, 2f, false);
            SetRect(uhBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -112), new Vector2(800, 188));
            var detUhName = CreateTMP("UnitHalfTitle", uhBox.transform, "UNIT HALF  •  Guard", 32, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detUhName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-44, 44));
            var detUhDesc = CreateTMP("UnitHalfDesc", uhBox.transform, "Grant +10 Block and Reflect.", 28, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detUhDesc.enableAutoSizing = true; detUhDesc.fontSizeMin = 23; detUhDesc.fontSizeMax = 28;
            detUhDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detUhDesc.rectTransform, 22, 16, 22, 66);

            var thBox = CreatePanelBlock("TerrainEffectBox", detBox.transform, RawBgDeep, RawBorderGold, 2f, false);
            SetRect(thBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -322), new Vector2(800, 188));
            var detThName = CreateTMP("TerrainHalfTitle", thBox.transform, "TERRAIN HALF  •  Seal Hex", 32, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detThName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(-44, 44));
            var detThDesc = CreateTMP("TerrainHalfDesc", thBox.transform, "Lock an empty tile, blocking cast and movement.", 28, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detThDesc.enableAutoSizing = true; detThDesc.fontSizeMin = 23; detThDesc.fontSizeMax = 28;
            detThDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detThDesc.rectTransform, 22, 16, 22, 66);

            var detHint = CreateTMP("CloseHint", detBox.transform, "Tap anywhere to close", 28, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(detHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(540, 50));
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
