#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static LobbyScreenController BuildUI02_Lobby(Transform parent)
        {
            var root = CreateScreenRoot("UI02_Lobby", parent, out var cg);

            // Top bar ONLY (center transparent so 3D Lobby Diorama shines!)
            var topBar = CreatePanelBlock("TopBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 136));

            var avatar = CreatePanelBlock("Avatar", topBar.transform, RawPanelAlt, RawBorderGold, 2f, false);
            SetRect(avatar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(92, 92));
            var avTxt = CreateTMP("AvatarLbl", avatar.transform, "CMD", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            avTxt.enableAutoSizing = true;
            avTxt.fontSizeMin = 22f;
            avTxt.fontSizeMax = 28f;
            Stretch(avTxt.rectTransform, 4, 4, 4, 4);

            var perfBtn = CreateIconBadgeButton("PerfButton", topBar.transform, "PERF", RawBtnSecondary, RawBorderSubtle, UIPalette.Ivory, 24);
            perfBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22f;
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(104, 96));

            var setBtn = CreateIconBadgeButton("SettingsButton", topBar.transform, "SET", RawBtnSecondary, RawBorderGold, UIPalette.GoldLight, 24);
            setBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22f;
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(104, 96));

            var cmdName = CreateTMP("CommanderName", topBar.transform, "COMMANDER", 48, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            cmdName.enableAutoSizing = true;
            cmdName.fontSizeMin = 28f;
            cmdName.fontSizeMax = 48f;
            cmdName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(cmdName.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62, 24), new Vector2(-368, 56));

            var progTxt = CreateTMP("ProgressText", topBar.transform, "Node 1/5  •  Deck 12 Cards", 24, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            progTxt.enableAutoSizing = true;
            progTxt.fontSizeMin = 22f;
            progTxt.fontSizeMax = 26f;
            progTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            SetRect(progTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62, -26), new Vector2(-368, 36));

            var squadPill = CreatePanelBlock("SquadPill", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(squadPill.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -156), new Vector2(-24, 54));
            var squadTxt = CreateTMP("SquadSummaryText", squadPill.transform, "SQUAD  •  Aurelia • Ignis • Sylpha", 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            squadTxt.enableAutoSizing = true;
            squadTxt.fontSizeMin = 22f;
            squadTxt.fontSizeMax = 26f;
            squadTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(squadTxt.rectTransform, 18, 4, 18, 4);

            var toastPill = CreatePanelBlock("ToastPill", root, RawPanelBg, RawBorderGold, 2f, false);
            SetRect(toastPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(760, 62));
            toastPill.gameObject.SetActive(false);
            var toast = CreateTMP("ToastText", toastPill.transform, "", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            toast.enableAutoSizing = true;
            toast.fontSizeMin = 22f;
            toast.fontSizeMax = 28f;
            Stretch(toast.rectTransform, 18, 4, 18, 4);

            // Offline Lite CTA row above bottom dock (responsive across 9:16 1080px & 9:20 966px)
            var ctaRow = new GameObject("LobbyCtaRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            ctaRow.transform.SetParent(root, false);
            SetRect((RectTransform)ctaRow.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 174), new Vector2(-28, 136));
            var hlg = ctaRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var playBtn = CreateCleanButton("PlayButton", ctaRow.transform, RawBtnPrimary, UIPalette.GoldLight, "PLAY RUN", 40, UIPalette.NavyDeep, 3f);
            playBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26f;

            var quickBtn = CreateCleanButton("Quick3v3Button", ctaRow.transform, new Color(0.11f, 0.34f, 0.46f, 1f), RawBorderCyan, "QUICK 3V3", 40, UIPalette.Ivory, 2.5f);
            quickBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 26f;

            var ctrl = root.gameObject.AddComponent<LobbyScreenController>();
            ctrl.WireRefs(cg, playBtn, null, quickBtn, perfBtn, setBtn, progTxt, toast, squadTxt);
            return ctrl;
        }
    }
}
#endif
