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
            SetRect(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 820));

            var title = CreateTMP("Title", box.transform, "CHOOSE 1 REWARD CARD", 40, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(-48, 56));
            var sub = CreateTMP("Subtitle", box.transform, "Add a Dual-Purpose Card to your Sky Run deck", 26, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(-48, 42));

            var rGo = new GameObject("RewardContainer", typeof(RectTransform));
            rGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)rGo.transform, 16, 140, 16, 144);
            var rCards = new DualCardView[3];
            for (int i = 0; i < 3; i++)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, rGo.transform);
                c.name = $"RewardCard_{i}";
                SetRect((RectTransform)c.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 274f, 0), new Vector2(256, 360));
                rCards[i] = c.GetComponent<DualCardView>();
            }

            var cGo = new GameObject("CampContainer", typeof(RectTransform));
            cGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)cGo.transform, 32, 140, 32, 144);
            var healBtn = CreateCleanButton("CampHealBtn", cGo.transform, RawBtnPrimary, UIPalette.GoldLight, "REST  (+30% HP)", 36, UIPalette.NavyDeep);
            SetRect((RectTransform)healBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 82), new Vector2(620, 118));
            var remBtn = CreateCleanButton("CampRemoveBtn", cGo.transform, RawBtnSecondary, RawBorderCyan, "TRIM DECK  (-1 CARD)", 34, UIPalette.CyanLight);
            SetRect((RectTransform)remBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -82), new Vector2(620, 118));
            cGo.SetActive(false);

            var iGo = new GameObject("IntroContainer", typeof(RectTransform));
            iGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)iGo.transform, 32, 140, 32, 144);
            var iDesc = CreateTMP("IntroDesc", iGo.transform, "20-Hex Arena (3v3)  •  Stand-on-Tile Resonance  •  3 Energy / Turn", 30, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(iDesc.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 72), new Vector2(-36, 160));
            var iStart = CreateCleanButton("IntroStartBtn", iGo.transform, RawBtnPrimary, UIPalette.GoldLight, "ENTER ARENA", 38, UIPalette.NavyDeep);
            SetRect((RectTransform)iStart.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -82), new Vector2(460, 112));
            iGo.SetActive(false);

            var closeBtn = CreateCleanButton("CloseButton", box.transform, RawBtnSecondary, RawBorderSubtle, "CLOSE", 30, UIPalette.Ivory);
            SetRect((RectTransform)closeBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(320, 96));

            var ctrl = root.gameObject.AddComponent<NodeModalController>();
            ctrl.WireRefs(cg, box.rectTransform, title, sub, rGo, rCards, cGo, healBtn, remBtn, iGo, iStart, closeBtn);
            return ctrl;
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
