#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static NodeModalController BuildUI07_NodeModal(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI07_NodeModal", parent, out var cg);
            var scrim = CreateImg("Scrim", root, null, UIPalette.ModalScrim, true);
            Stretch(scrim.rectTransform, 0, 0, 0, 0);

            var box = CreatePanelBlock("ModalBox", root, RawPanelBg, RawBorderGold, 2.5f, true);
            SetRect(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 1140));

            var title = CreateTMP("Title", box.transform, "CHOOSE 1 CARD", 48, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            title.enableAutoSizing = true; title.fontSizeMin = 30; title.fontSizeMax = 48;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(-48, 66));

            var sub = CreateTMP("Subtitle", box.transform, "Add a Dual-Purpose Card to your Sky Run deck", 26, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            sub.enableAutoSizing = true; sub.fontSizeMin = 22; sub.fontSizeMax = 26;
            SetRect(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(-48, 44));

            // Reward Container: 3-column HorizontalLayoutGroup supporting Cards AND Power Options
            var rGo = new GameObject("RewardContainer", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            rGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)rGo.transform, 18, 152, 18, 154);
            var rHlg = rGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rHlg.spacing = 14f;
            rHlg.childAlignment = TextAnchor.MiddleCenter;
            rHlg.childControlWidth = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandHeight = true;

            var rCards = new DualCardView[3];
            var pwrBtns = new UnityEngine.UI.Button[3];
            var pwrNames = new TMPro.TextMeshProUGUI[3];
            var pwrTriggers = new TMPro.TextMeshProUGUI[3];
            var pwrSummaries = new TMPro.TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
            {
                var slot = new GameObject($"RewardSlot_{i}", typeof(RectTransform));
                slot.transform.SetParent(rGo.transform, false);

                var c = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, slot.transform);
                c.name = $"RewardCard_{i}";
                Stretch((RectTransform)c.transform, 4, 150, 4, 150);
                EnforceMinTmpFont(c.transform, 22f);
                rCards[i] = c.GetComponent<DualCardView>();

                var pBtn = CreateCleanButton($"PowerOption_{i}", slot.transform, RawPanelAlt, RawBorderCyan, "", 24, UIPalette.Ivory, 2.5f);
                Stretch((RectTransform)pBtn.transform, 4, 130, 4, 130);
                var existingLbl = pBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (existingLbl != null) existingLbl.gameObject.SetActive(false);

                var pTag = CreatePanelBlock("PowerTag", pBtn.transform, RawBgDeep, RawBorderGold, 1.5f, false);
                SetRect(pTag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(184, 42));
                var pTagTxt = CreateTMP("TagTxt", pTag.transform, "POWER", 22, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(pTagTxt.rectTransform, 4, 2, 4, 2);

                var pName = CreateTMP("PowerName", pBtn.transform, "TERRA GUARD", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                pName.enableAutoSizing = true; pName.fontSizeMin = 22; pName.fontSizeMax = 28;
                SetRect(pName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(-20, 62));

                var pTrig = CreateTMP("PowerTrigger", pBtn.transform, "ON HEX CHANGE", 22, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                pTrig.enableAutoSizing = true; pTrig.fontSizeMin = 22; pTrig.fontSizeMax = 22;
                pTrig.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                SetRect(pTrig.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(-18, 36));

                var pSum = CreateTMP("PowerSummary", pBtn.transform, "Grant +6 Block to adjacent Ally Heroes.", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
                pSum.enableAutoSizing = true; pSum.fontSizeMin = 22; pSum.fontSizeMax = 25;
                pSum.textWrappingMode = TMPro.TextWrappingModes.Normal;
                Stretch(pSum.rectTransform, 14, 96, 14, 188);

                var claimPill = CreatePanelBlock("ClaimPill", pBtn.transform, RawBtnPrimary, UIPalette.GoldLight, 1.5f, false);
                SetRect(claimPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(210, 60));
                var claimTxt = CreateTMP("ClaimTxt", claimPill.transform, "SELECT", 26, UIPalette.NavyDeep, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(claimTxt.rectTransform, 6, 2, 6, 2);

                pBtn.gameObject.SetActive(false);
                pwrBtns[i] = pBtn;
                pwrNames[i] = pName;
                pwrTriggers[i] = pTrig;
                pwrSummaries[i] = pSum;
            }

            // Camp Container (UI-07b)
            var cGo = new GameObject("CampContainer", typeof(RectTransform));
            cGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)cGo.transform, 32, 152, 32, 154);

            var healBtn = CreateCleanButton("CampHealBtn", cGo.transform, RawBtnPrimary, UIPalette.GoldLight, "REST  (+30% HP)", 36, UIPalette.NavyDeep, 3f);
            healBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26;
            SetRect((RectTransform)healBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 144), new Vector2(680, 124));
            var healDetail = CreateTMP("HealDetail", cGo.transform, "Restore +30% MaxHP for living heroes", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            healDetail.enableAutoSizing = true; healDetail.fontSizeMin = 22; healDetail.fontSizeMax = 25;
            SetRect(healDetail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 56), new Vector2(740, 44));

            var remBtn = CreateCleanButton("CampRemoveBtn", cGo.transform, RawBtnSecondary, RawBorderCyan, "REMOVE CARD  (-1)", 36, UIPalette.CyanLight, 2.5f);
            remBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26;
            SetRect((RectTransform)remBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(680, 124));
            var remDetail = CreateTMP("RemoveDetail", cGo.transform, "Deck 12 cards (Min 5)  •  Pick 1 to cut", 24, UIPalette.Muted, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            remDetail.enableAutoSizing = true; remDetail.fontSizeMin = 22; remDetail.fontSizeMax = 25;
            SetRect(remDetail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -156), new Vector2(740, 44));
            cGo.SetActive(false);

            // Deck Picker Container (Camp Remove + Run Deck Inspect)
            var pGo = new GameObject("DeckPickerContainer", typeof(RectTransform));
            pGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)pGo.transform, 18, 152, 18, 154);

            var pScroll = new GameObject("PickerScroll", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D), typeof(UnityEngine.UI.ScrollRect));
            pScroll.transform.SetParent(pGo.transform, false);
            Stretch((RectTransform)pScroll.transform, 0, 112, 0, 0);
            pScroll.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.02f);

            var pContent = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            pContent.transform.SetParent(pScroll.transform, false);
            var pContentRt = (RectTransform)pContent.transform;
            pContentRt.anchorMin = new Vector2(0, 1); pContentRt.anchorMax = new Vector2(1, 1); pContentRt.pivot = new Vector2(0.5f, 1);
            pContentRt.anchoredPosition = Vector2.zero; pContentRt.sizeDelta = new Vector2(0, 900);
            var pGrid = pContent.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            pGrid.cellSize = new Vector2(252, 352);
            pGrid.spacing = new Vector2(14, 14);
            pGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            pGrid.constraintCount = 3;
            pGrid.padding = new RectOffset(10, 10, 10, 18);
            pGrid.childAlignment = TextAnchor.UpperCenter;
            pContent.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var pSr = pScroll.GetComponent<UnityEngine.UI.ScrollRect>();
            pSr.content = pContentRt;
            pSr.viewport = (RectTransform)pScroll.transform;
            pSr.horizontal = false;

            var pickerPool = new DualCardView[18];
            for (int i = 0; i < 18; i++)
            {
                var pc = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, pContentRt);
                pc.name = $"PickerCard_{i}";
                EnforceMinTmpFont(pc.transform, 22f);
                pickerPool[i] = pc.GetComponent<DualCardView>();
            }

            var pBackBtn = CreateCleanButton("PickerBackButton", pGo.transform, RawBtnSecondary, RawBorderCyan, "BACK", 32, UIPalette.CyanLight);
            pBackBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)pBackBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(320, 96));
            pGo.SetActive(false);

            // Intro Container
            var iGo = new GameObject("IntroContainer", typeof(RectTransform));
            iGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)iGo.transform, 32, 152, 32, 154);
            var iDesc = CreateTMP("IntroDesc", iGo.transform, "20-Hex Arena (3v3)  •  Stand-on-Tile Resonance  •  3 Energy / Turn", 30, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            iDesc.enableAutoSizing = true; iDesc.fontSizeMin = 24; iDesc.fontSizeMax = 30;
            SetRect(iDesc.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 72), new Vector2(-36, 160));
            var iStart = CreateCleanButton("IntroStartBtn", iGo.transform, RawBtnPrimary, UIPalette.GoldLight, "ENTER ARENA", 38, UIPalette.NavyDeep);
            iStart.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26;
            SetRect((RectTransform)iStart.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -82), new Vector2(460, 112));
            iGo.SetActive(false);

            // Footer Buttons: Skip & Later/Close
            var skipBtn = CreateCleanButton("SkipButton", box.transform, RawBtnSecondary, RawBorderGold, "SKIP REWARD", 36, UIPalette.GoldLight);
            var skipLbl = skipBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            skipLbl.fontSizeMin = 24;
            SetRect((RectTransform)skipBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-180, 26), new Vector2(360, 98));

            var closeBtn = CreateCleanButton("CloseButton", box.transform, RawBtnSecondary, RawBorderSubtle, "LATER", 32, UIPalette.Ivory);
            var closeLbl = closeBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            closeLbl.fontSizeMin = 24;
            SetRect((RectTransform)closeBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 26), new Vector2(300, 98));

            var ctrl = root.gameObject.AddComponent<NodeModalController>();
            ctrl.WireRefs(cg, box.rectTransform, title, sub, rGo, rCards, cGo, healBtn, remBtn, iGo, iStart, closeBtn);
            ctrl.WireRunRefs(pwrBtns, pwrNames, pwrTriggers, pwrSummaries, healDetail, remDetail, pGo, pContentRt, pickerPool, pBackBtn, skipBtn, skipLbl, closeLbl);
            return ctrl;
        }

        private static void EnforceMinTmpFont(Transform root, float minPt)
        {
            var tmps = root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i].enableAutoSizing)
                    tmps[i].fontSizeMin = Mathf.Max(tmps[i].fontSizeMin, minPt);
                else
                    tmps[i].fontSize = Mathf.Max(tmps[i].fontSize, minPt);
            }
        }

        private static ResultModalController BuildUI09_ResultModal(Transform parent)
        {
            var root = CreateScreenRoot("UI09_ResultModal", parent, out var cg);
            var scrim = CreateImg("Scrim", root, null, UIPalette.ModalScrim, true);
            Stretch(scrim.rectTransform, 0, 0, 0, 0);

            var box = CreatePanelBlock("ResultBox", root, RawPanelBg, RawBorderGold, 3f, true);
            SetRect(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 820));

            var banner = CreateTMP("BannerText", box.transform, "VICTORY", 76, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            banner.enableAutoSizing = true; banner.fontSizeMin = 52; banner.fontSizeMax = 76;
            SetRect(banner.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-48, 96));

            var stats = CreateTMP("StatsText", box.transform, "Turns: 9  •  Cards: 27  •  KO: 3/3\nDamage: 225  •  Heal: 3\nAurelia 140/140  •  Ignis 98/98  •  Sylpha 104/104", 30, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            stats.enableAutoSizing = true; stats.fontSizeMin = 24; stats.fontSizeMax = 32;
            stats.lineSpacing = 14f;
            SetRect(stats.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 72), new Vector2(-56, 320));

            var contBtn = CreateCleanButton("ContinueButton", box.transform, RawBtnPrimary, UIPalette.GoldLight, "CONTINUE MAP", 36, UIPalette.NavyDeep);
            contBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)contBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-202, 166), new Vector2(380, 104));

            var replayBtn = CreateCleanButton("ReplayButton", box.transform, RawBtnSecondary, RawBorderCyan, "REPLAY MATCH", 36, UIPalette.CyanLight);
            replayBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)replayBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(202, 166), new Vector2(380, 104));

            var remBtn = CreateCleanButton("RematchButton", box.transform, RawBtnSecondary, RawBorderGold, "REMATCH", 36, UIPalette.GoldLight);
            remBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)remBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-202, 42), new Vector2(380, 104));

            var lobBtn = CreateCleanButton("LobbyButton", box.transform, RawBtnSecondary, RawBorderSubtle, "LOBBY", 36, UIPalette.Ivory);
            lobBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)lobBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(202, 42), new Vector2(380, 104));

            var ctrl = root.gameObject.AddComponent<ResultModalController>();
            ctrl.WireRefs(cg, box.rectTransform, banner, stats, contBtn, remBtn, lobBtn, replayBtn);
            return ctrl;
        }

        private static OverlayController BuildUI10_Overlays(Transform parent)
        {
            var host = new GameObject("UI10_Overlays", typeof(RectTransform), typeof(OverlayController));
            host.transform.SetParent(parent, false);
            Stretch((RectTransform)host.transform, 0, 0, 0, 0);

            // Live Perf HUD
            var perfRoot = CreatePanelBlock("PerfHudPill", host.transform, RawBgDeep, RawBorderCyan, 1.5f, false);
            SetRect(perfRoot.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(-28, 62));
            var fpsTxt = CreateTMP("FpsText", perfRoot.transform, "60 FPS (16.6ms)", 26, UIPalette.HpGreen, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            fpsTxt.enableAutoSizing = true; fpsTxt.fontSizeMin = 22; fpsTxt.fontSizeMax = 26;
            fpsTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(fpsTxt.rectTransform, new Vector2(0, 0), new Vector2(0.35f, 1), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(-16, 0));
            var metTxt = CreateTMP("MetricsText", perfRoot.transform, "Main 0.0ms | DC 0 SP 0 | GC 0.0KB | Tw 0", 23, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Right);
            metTxt.enableAutoSizing = true; metTxt.fontSizeMin = 22; metTxt.fontSizeMax = 23;
            metTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(metTxt.rectTransform, new Vector2(0.34f, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(-16, 0));
            var tel = perfRoot.gameObject.AddComponent<PerfHudTelemetry>();
            tel.BindLabels(fpsTxt, metTxt);
            perfRoot.gameObject.SetActive(false);

            // Settings & Pause Modal
            var sRoot = CreateScreenRoot("SettingsModal", host.transform, out var sCg);
            var sScrim = CreateImg("Scrim", sRoot, null, UIPalette.ModalScrim, true);
            Stretch(sScrim.rectTransform, 0, 0, 0, 0);
            var sBox = CreatePanelBlock("SettingsBox", sRoot, RawPanelBg, RawBorderGold, 2.5f, true);
            SetRect(sBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 980));

            var sTitle = CreateTMP("Title", sBox.transform, "SETTINGS", 42, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            sTitle.enableAutoSizing = true; sTitle.fontSizeMin = 30; sTitle.fontSizeMax = 44;
            SetRect(sTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(-40, 56));

            var bgm = CreateSliderRow(sBox.transform, "BGM VOLUME", -126f);
            var sfx = CreateSliderRow(sBox.transform, "SFX VOLUME", -212f);
            var fpsTgl = CreateToggleRow(sBox.transform, "60 FPS TARGET", -308f, true);
            var csTgl = CreateToggleRow(sBox.transform, "CUTSCENE FX", -396f, true);

            var qBtn = CreateCleanButton("QualityBtn", sBox.transform, RawBtnSecondary, RawBorderCyan, "QUALITY: MEDIUM", 30, UIPalette.CyanLight);
            qBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)qBtn.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -478), new Vector2(560, 96));
            var qLbl = qBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var forfeitBtn = CreateCleanButton("ForfeitButton", sBox.transform, new Color(0.28f, 0.08f, 0.12f, 1f), UIPalette.DangerRed, "FORFEIT MATCH", 32, UIPalette.DangerSoft);
            forfeitBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)forfeitBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 264), new Vector2(560, 96));
            forfeitBtn.gameObject.SetActive(false);

            var tutBtn = CreateCleanButton("TutorialBtn", sBox.transform, RawBtnSecondary, RawBorderGold, "QUICK GUIDE", 30, UIPalette.GoldLight);
            tutBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)tutBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-182, 148), new Vector2(340, 96));
            var lobBtn = CreateCleanButton("LobbyBtn", sBox.transform, RawBtnSecondary, RawBorderSubtle, "MAIN LOBBY", 30, UIPalette.Ivory);
            lobBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 24;
            SetRect((RectTransform)lobBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(182, 148), new Vector2(340, 96));
            var sClose = CreateCleanButton("CloseBtn", sBox.transform, RawBtnPrimary, UIPalette.GoldLight, "RESUME", 38, UIPalette.NavyDeep);
            sClose.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 28;
            SetRect((RectTransform)sClose.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(480, 104));
            sRoot.gameObject.SetActive(false);

            // Quick Tutorial Modal
            var tRoot = CreateScreenRoot("TutorialModal", host.transform, out var tCg);
            var tScrim = CreateImg("Scrim", tRoot, null, UIPalette.ModalScrim, true);
            Stretch(tScrim.rectTransform, 0, 0, 0, 0);
            var tBox = CreatePanelBlock("TutorialBox", tRoot, RawPanelBg, RawBorderCyan, 2.5f, true);
            SetRect(tBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 660));
            var tTitle = CreateTMP("Title", tBox.transform, "2-TURN QUICK GUIDE", 40, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(tTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(-40, 56));
            var tBody = CreateTMP("Body", tBox.transform,
                "1. Check Enemy INTENT badges before spending Energy.\n\n" +
                "2. Drag Dual-Cards (3 Energy/turn): drop on Hero/Enemy for Unit Half,\n   or drop on a Hex for Terrain Half!\n\n" +
                "3. Tap END TURN to resolve enemies & ENV_TOWER countdown.",
                29, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            Stretch(tBody.rectTransform, 44, 152, 44, 112);
            var tClose = CreateCleanButton("TutCloseBtn", tBox.transform, RawBtnPrimary, UIPalette.GoldLight, "GOT IT", 36, UIPalette.NavyDeep);
            SetRect((RectTransform)tClose.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(360, 102));
            tRoot.gameObject.SetActive(false);

            var ctrl = host.GetComponent<OverlayController>();
            ctrl.WireRefs(sCg, sBox.rectTransform, bgm, sfx, fpsTgl, csTgl, qBtn, qLbl, sClose, tutBtn, lobBtn,
                perfRoot.gameObject, tel, tCg, tBox.rectTransform, tClose, forfeitBtn, sTitle);
            return ctrl;
        }
    }
}
#endif
