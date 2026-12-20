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

            // Top Battle Status Bar (Raw Clean UI block, 1080x1920 readable sizes & >=96px touch targets)
            var topBar = CreatePanelBlock("BattleTopBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 132));

            var turnPill = CreateTMP("TurnPill", topBar.transform, "TURN 1  •  PLAYER", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            turnPill.enableAutoSizing = true; turnPill.fontSizeMin = 22; turnPill.fontSizeMax = 28;
            turnPill.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(turnPill.rectTransform, new Vector2(0, 0.5f), new Vector2(0.42f, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 28), new Vector2(-18, 44));

            var towerBtn = CreateCleanButton("TowerButton", topBar.transform, new Color(0.08f, 0.14f, 0.26f, 0.90f), RawBorderCyan, "TOWER: 2", 24, UIPalette.CyanLight, 1.5f);
            SetRect((RectTransform)towerBtn.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -28), new Vector2(220, 54));
            var towerTxt = towerBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            towerTxt.enableAutoSizing = true; towerTxt.fontSizeMin = 22; towerTxt.fontSizeMax = 24;
            towerTxt.alignment = TMPro.TextAlignmentOptions.Center;

            var spdBtn = CreateCleanButton("SpeedButton", topBar.transform, RawBtnSecondary, RawBorderGold, "x1", 28, UIPalette.GoldLight);
            spdBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)spdBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-428, 0), new Vector2(96, 98));
            var spdLbl = spdBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var csBtn = CreateCleanButton("CutsceneButton", topBar.transform, RawBtnSecondary, RawBorderCyan, "FX ON", 24, UIPalette.CyanLight);
            csBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)csBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-322, 0), new Vector2(98, 98));
            var csLbl = csBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var skipBtn = CreateCleanButton("SkipButton", topBar.transform, RawBtnSecondary, RawBorderCyan, "SKIP", 26, UIPalette.CyanLight);
            skipBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)skipBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-218, 0), new Vector2(96, 98));

            var perfBtn = CreateIconBadgeButton("PerfButton", topBar.transform, "PERF", RawBtnSecondary, RawBorderSubtle, UIPalette.Ivory, 24);
            perfBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-114, 0), new Vector2(96, 98));

            var setBtn = CreateIconBadgeButton("SettingsButton", topBar.transform, "SET", RawBtnSecondary, RawBorderGold, UIPalette.GoldLight, 26);
            setBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(96, 98));

            // Floating Enemy Intent + HP + Status Bars (3) — StatusPill inside container so overlap solver sees exact bounds
            var eRoots = new GameObject[3];
            var eRects = new RectTransform[3];
            var eBtns = new UnityEngine.UI.Button[3];
            var eHighs = new UnityEngine.UI.Image[3];
            var eFills = new UnityEngine.UI.Image[3];
            var eHpTxts = new TMPro.TextMeshProUGUI[3];
            var eIntTxts = new TMPro.TextMeshProUGUI[3];
            var eIntIcons = new UnityEngine.UI.Image[3];
            var eBlkRoots = new GameObject[3];
            var eBlkTxts = new TMPro.TextMeshProUGUI[3];
            var eStatRoots = new GameObject[3];
            var eStatTxts = new TMPro.TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
            {
                var container = new GameObject($"EnemyBadge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(BattleBadgePointerTarget));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, 520f), new Vector2(248, 132));
                var eHit = container.GetComponent<UnityEngine.UI.Image>();
                eHit.color = new Color(1, 1, 1, 0.004f);
                eHit.raycastTarget = true;

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.85f), false);
                Stretch(hi.rectTransform, -5, -5, -5, -5);
                hi.gameObject.SetActive(false);

                var intentPill = CreatePanelBlock("IntentPill", container.transform, new Color(0.11f, 0.08f, 0.16f, 0.96f), RawBorderSubtle, 1.5f, false);
                SetRect(intentPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(242, 42));

                var intIco = CreateImg("IntentIcon", intentPill.transform, null, UIPalette.DangerRed, false);
                SetRect(intIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(12, 24));

                var intTxt = CreateTMP("IntentTxt", intentPill.transform, "ATK 8", 25, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                intTxt.enableAutoSizing = true; intTxt.fontSizeMin = 22; intTxt.fontSizeMax = 25;
                intTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(intTxt.rectTransform, 26, 2, 8, 2);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(248, 46));

                var hpFill = CreateImg("HpFill", hpFrame.transform, null, new Color(0.84f, 0.25f, 0.29f, 1f), false);
                hpFill.type = UnityEngine.UI.Image.Type.Filled;
                hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpFill.fillAmount = 1f;
                Stretch(hpFill.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "68/68", 27, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 22; hpTxt.fontSizeMax = 27;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(58, 42));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "0", 25, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                blkTxt.enableAutoSizing = true; blkTxt.fontSizeMin = 22; blkTxt.fontSizeMax = 25;
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);
                blkShield.gameObject.SetActive(false);

                var statPill = CreatePanelBlock("StatusPill", container.transform, RawBgDeep, RawBorderSubtle, 1.5f, false);
                SetRect(statPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(242, 38));
                var statTxt = CreateTMP("StatusTxt", statPill.transform, "", 23, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                statTxt.enableAutoSizing = true; statTxt.fontSizeMin = 22; statTxt.fontSizeMax = 23;
                statTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(statTxt.rectTransform, 6, 2, 6, 2);
                statPill.gameObject.SetActive(false);

                eRoots[i] = container;
                eRects[i] = cRt;
                eBtns[i] = container.GetComponent<UnityEngine.UI.Button>();
                eHighs[i] = hi;
                eFills[i] = hpFill;
                eHpTxts[i] = hpTxt;
                eIntTxts[i] = intTxt;
                eIntIcons[i] = intIco;
                eBlkRoots[i] = blkShield.gameObject;
                eBlkTxts[i] = blkTxt;
                eStatRoots[i] = statPill.gameObject;
                eStatTxts[i] = statTxt;
            }

            // Floating Ally HP + Block + Status Bars (4: 3 main Heroes + 1 optional SubUnit)
            var aRoots = new GameObject[4];
            var aRects = new RectTransform[4];
            var aBtns = new UnityEngine.UI.Button[4];
            var aHighs = new UnityEngine.UI.Image[4];
            var aHpFills = new UnityEngine.UI.Image[4];
            var aHpTxts = new TMPro.TextMeshProUGUI[4];
            var aBlkRoots = new GameObject[4];
            var aBlkTxts = new TMPro.TextMeshProUGUI[4];
            var aStatRoots = new GameObject[4];
            var aStatTxts = new TMPro.TextMeshProUGUI[4];

            for (int i = 0; i < 4; i++)
            {
                var container = new GameObject($"AllyBadge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(BattleBadgePointerTarget));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, -440f), new Vector2(248, 92));
                var hit = container.GetComponent<UnityEngine.UI.Image>();
                hit.color = new Color(1, 1, 1, 0.004f);
                hit.raycastTarget = true;

                var hi = CreateImg("Highlight", container.transform, null, new Color(0.30f, 0.88f, 1f, 0.88f), false);
                SetRect(hi.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(256, 54));
                hi.gameObject.SetActive(false);

                var hpFrame = CreatePanelBlock("HpFrame", container.transform, RawBgDeep, RawBorderSubtle, 2f, false);
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(248, 46));

                var hpF = CreateImg("HpFill", hpFrame.transform, null, new Color(0.24f, 0.72f, 0.44f, 1f), false);
                hpF.type = UnityEngine.UI.Image.Type.Filled;
                hpF.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpF.fillAmount = 1f;
                Stretch(hpF.rectTransform, 3, 3, 3, 3);

                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "140/140", 27, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.28f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 22; hpTxt.fontSizeMax = 27;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 8, 2, 8, 2);

                var blkShield = CreatePanelBlock("BlockShield", hpFrame.transform, UIPalette.CyanDark, UIPalette.CyanLight, 1.5f, false);
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(58, 42));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "8", 25, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                blkTxt.enableAutoSizing = true; blkTxt.fontSizeMin = 22; blkTxt.fontSizeMax = 25;
                Stretch(blkTxt.rectTransform, 2, 0, 2, 0);

                var statPill = CreatePanelBlock("StatusPill", container.transform, RawBgDeep, RawBorderCyan, 1.5f, false);
                SetRect(statPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(242, 38));
                var st = CreateTMP("AllyStat", statPill.transform, "", 23, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                st.enableAutoSizing = true; st.fontSizeMin = 22; st.fontSizeMax = 23;
                st.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(st.rectTransform, 6, 2, 6, 2);
                statPill.gameObject.SetActive(false);

                if (i == 3) container.SetActive(false); // SubUnit badge hidden until summoned

                aRoots[i] = container;
                aRects[i] = cRt;
                aBtns[i] = container.GetComponent<UnityEngine.UI.Button>();
                aHighs[i] = hi;
                aHpFills[i] = hpF;
                aHpTxts[i] = hpTxt;
                aBlkRoots[i] = blkShield.gameObject;
                aBlkTxts[i] = blkTxt;
                aStatRoots[i] = statPill.gameObject;
                aStatTxts[i] = st;
            }

            // Skill / Tower / Trap Callout Banner below TopBar
            var skillBanner = CreatePanelBlock("SkillBannerPill", root, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(skillBanner.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(880, 56));
            var skillGrp = skillBanner.gameObject.AddComponent<CanvasGroup>();
            skillGrp.alpha = 0f;
            var skillTxt = CreateTMP("SkillBannerText", skillBanner.transform, "", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            skillTxt.enableAutoSizing = true; skillTxt.fontSizeMin = 22; skillTxt.fontSizeMax = 28;
            skillTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(skillTxt.rectTransform, 18, 2, 18, 2);
            skillBanner.gameObject.SetActive(false);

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

            // Pre-Battle Deploy Bar (centered in bottom tier) with Swap Hero (6 heroes), Reset, and Ready
            var deployBar = CreatePanelBlock("DeployBar", handDock.transform, RawPanelBg, RawBorderCyan, 2f, true);
            SetRect(deployBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(900, 272));

            var depHint = CreateTMP("DeployHint", deployBar.transform, "DEPLOY HERO  •  Tap Ally hex or READY", 30, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            depHint.enableAutoSizing = true; depHint.fontSizeMin = 23; depHint.fontSizeMax = 30;
            SetRect(depHint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(-36, 76));

            var swapHeroBtn = CreateCleanButton("SwapHeroButton", deployBar.transform, RawBtnSecondary, RawBorderCyan, "SWAP HERO", 28, UIPalette.CyanLight);
            SetRect((RectTransform)swapHeroBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-286, 30), new Vector2(272, 108));
            swapHeroBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;

            var resetDepBtn = CreateCleanButton("ResetDeployButton", deployBar.transform, RawBtnSecondary, RawBorderSubtle, "RESET", 28, UIPalette.Ivory);
            SetRect((RectTransform)resetDepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-12, 30), new Vector2(232, 108));
            resetDepBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;

            var readyBtn = CreateCleanButton("ReadyButton", deployBar.transform, RawBtnPrimary, UIPalette.GoldLight, "READY", 38, UIPalette.NavyDeep, 3f);
            SetRect((RectTransform)readyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(272, 30), new Vector2(296, 112));
            readyBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26;

            // Last-Match Replay Control Bar (shares bottom tier footprint with DeployBar)
            var replayBar = CreatePanelBlock("ReplayBar", handDock.transform, RawPanelBg, RawBorderGold, 2f, true);
            SetRect(replayBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(900, 272));
            var replayStatus = CreateTMP("ReplayStatus", replayBar.transform, "REPLAY  •  STEP 0/0  •  READY", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            replayStatus.enableAutoSizing = true; replayStatus.fontSizeMin = 22; replayStatus.fontSizeMax = 30;
            replayStatus.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(replayStatus.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(-36, 68));

            var repStepBtn = CreateCleanButton("ReplayStepButton", replayBar.transform, RawBtnPrimary, UIPalette.GoldLight, "STEP", 32, UIPalette.NavyDeep, 3f);
            repStepBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)repStepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-340, 34), new Vector2(160, 112));

            var repAutoBtn = CreateCleanButton("ReplayAutoButton", replayBar.transform, RawBtnSecondary, RawBorderCyan, "AUTO", 28, UIPalette.CyanLight);
            repAutoBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)repAutoBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-168, 34), new Vector2(156, 112));
            var repAutoLbl = repAutoBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var repEndBtn = CreateCleanButton("ReplayToEndButton", replayBar.transform, RawBtnSecondary, RawBorderCyan, "TO END", 28, UIPalette.CyanLight);
            repEndBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)repEndBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(156, 112));

            var repResetBtn = CreateCleanButton("ReplayRestartButton", replayBar.transform, RawBtnSecondary, RawBorderSubtle, "RESET", 28, UIPalette.Ivory);
            repResetBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)repResetBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(168, 34), new Vector2(156, 112));

            var repExitBtn = CreateCleanButton("ReplayExitButton", replayBar.transform, RawBtnSecondary, RawBorderSubtle, "EXIT", 28, UIPalette.Ivory);
            repExitBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22;
            SetRect((RectTransform)repExitBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(340, 34), new Vector2(156, 112));
            replayBar.gameObject.SetActive(false);

            // 5 Large Interactive Dual-Cards (Bottom Tier: 226x316; 5th slot supports PWR_QUICK_DRAW)
            var handCards = new DualCardView[5];
            for (int i = 0; i < 5; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, handDock.transform);
                cGo.name = $"HandCard_{i}";
                SetRect((RectTransform)cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 246f, -60f), new Vector2(226, 316));
                handCards[i] = cGo.GetComponent<DualCardView>();
                if (i == 4) cGo.SetActive(false);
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

            var endBtn = CreateCleanButton("EndTurnButton", handDock.transform, RawBtnPrimary, UIPalette.GoldLight, "END TURN", 38, UIPalette.NavyDeep, 3f);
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

            var pilePool = new DualCardView[16];
            for (int i = 0; i < 16; i++)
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

            // BATTLE INSPECT TOOLTIP (Unit / Hex / Status / Tower details, clamped & scrollable, >= 22pt)
            var inspRoot = new GameObject("BattleInspectTooltip", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(BattleInspectTooltip));
            inspRoot.transform.SetParent(root, false);
            Stretch((RectTransform)inspRoot.transform, 0, 0, 0, 0);
            var inspScrim = inspRoot.GetComponent<UnityEngine.UI.Image>();
            inspScrim.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
            inspScrim.raycastTarget = true;
            var inspScrimBtn = inspRoot.GetComponent<UnityEngine.UI.Button>();

            var inspBox = CreatePanelBlock("InspectBox", inspRoot.transform, RawPanelBg, RawBorderCyan, 2.5f, true);
            SetRect(inspBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(880, 840));

            var inspTitle = CreateTMP("InspectTitle", inspBox.transform, "UNIT INSPECT", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            inspTitle.enableAutoSizing = true; inspTitle.fontSizeMin = 24; inspTitle.fontSizeMax = 34;
            inspTitle.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(inspTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-48, -22), new Vector2(-148, 56));

            var inspClose = CreateCleanButton("CloseButton", inspBox.transform, RawBtnSecondary, RawBorderGold, "X", 34, UIPalette.GoldLight);
            SetRect((RectTransform)inspClose.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -14), new Vector2(96, 96));

            var inspSub = CreateTMP("InspectSubtitle", inspBox.transform, "HP 140/140  •  BLK 32", 26, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            inspSub.enableAutoSizing = true; inspSub.fontSizeMin = 22; inspSub.fontSizeMax = 26;
            inspSub.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(inspSub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -86), new Vector2(-56, 44));

            var inspDivider = CreateImg("Divider", inspBox.transform, null, RawBorderSubtle, false);
            SetRect(inspDivider.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -138), new Vector2(-52, 2));

            var inspScrollGo = new GameObject("BodyScroll", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D), typeof(UnityEngine.UI.ScrollRect));
            inspScrollGo.transform.SetParent(inspBox.transform, false);
            Stretch((RectTransform)inspScrollGo.transform, 24, 24, 24, 152);
            inspScrollGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.02f);

            var inspBodyGo = new GameObject("InspectBody", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI), typeof(UnityEngine.UI.ContentSizeFitter));
            inspBodyGo.transform.SetParent(inspScrollGo.transform, false);
            var inspBodyRt = (RectTransform)inspBodyGo.transform;
            inspBodyRt.anchorMin = new Vector2(0, 1); inspBodyRt.anchorMax = new Vector2(1, 1); inspBodyRt.pivot = new Vector2(0.5f, 1);
            inspBodyRt.anchoredPosition = Vector2.zero; inspBodyRt.sizeDelta = new Vector2(-12, 400);
            var inspBody = inspBodyGo.GetComponent<TMPro.TextMeshProUGUI>();
            if (_defaultFont != null) inspBody.font = _defaultFont;
            inspBody.fontSize = 26;
            inspBody.enableAutoSizing = false;
            inspBody.color = UIPalette.Ivory;
            inspBody.alignment = TMPro.TextAlignmentOptions.TopLeft;
            inspBody.textWrappingMode = TMPro.TextWrappingModes.Normal;
            inspBody.lineSpacing = 8f;
            inspBody.raycastTarget = false;
            inspBodyGo.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var inspSr = inspScrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            inspSr.content = inspBodyRt;
            inspSr.viewport = (RectTransform)inspScrollGo.transform;
            inspSr.horizontal = false;

            var inspTooltip = inspRoot.GetComponent<BattleInspectTooltip>();
            inspTooltip.WireRefs(inspRoot, inspBox.rectTransform, inspTitle, inspSub, inspBody, inspScrimBtn, inspClose);
            inspRoot.SetActive(false);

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
            ctrl.WireHs05Refs(
                towerBtn, swapHeroBtn, skillGrp, skillTxt,
                eBtns, eStatRoots, aRoots, aStatRoots, inspTooltip);
            ctrl.WireHs06Refs(
                skipBtn, replayBar.gameObject, replayStatus,
                repStepBtn, repAutoBtn, repAutoLbl, repEndBtn, repResetBtn, repExitBtn);
            return ctrl;
        }
    }
}
#endif
