#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static readonly Color RawBgDeep = new Color(0.05f, 0.08f, 0.15f, 0.96f);
        private static readonly Color RawPanelBg = new Color(0.08f, 0.13f, 0.23f, 0.95f);
        private static readonly Color RawPanelAlt = new Color(0.11f, 0.18f, 0.31f, 0.95f);
        private static readonly Color RawBorderSubtle = new Color(0.24f, 0.36f, 0.58f, 1f);
        private static readonly Color RawBorderGold = new Color(0.91f, 0.77f, 0.42f, 1f);
        private static readonly Color RawBorderCyan = new Color(0.30f, 0.88f, 1.00f, 1f);
        private static readonly Color RawBtnSecondary = new Color(0.14f, 0.23f, 0.40f, 1f);
        private static readonly Color RawBtnPrimary = new Color(0.91f, 0.77f, 0.42f, 1f);

        private static UnityEngine.UI.Image CreatePanelBlock(
            string name,
            Transform parent,
            Color bgColor,
            Color borderColor,
            float borderThickness = 2f,
            bool raycast = false)
        {
            var img = CreateImg(name, parent, null, bgColor, raycast);
            if (borderThickness > 0f)
            {
                var outline = img.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = borderColor;
                outline.effectDistance = new Vector2(borderThickness, -borderThickness);
            }
            return img;
        }

        private static UnityEngine.UI.Button CreateCleanButton(
            string name,
            Transform parent,
            Color bgColor,
            Color borderColor,
            string label,
            float fontSize,
            Color textColor,
            float borderThickness = 2f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = null;
            bg.color = bgColor;
            bg.raycastTarget = true;

            if (borderThickness > 0f)
            {
                var outline = go.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = borderColor;
                outline.effectDistance = new Vector2(borderThickness, -borderThickness);
            }

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            btn.colors = colors;

            var tx = CreateTMP("Label", go.transform, label, fontSize, textColor, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            tx.enableAutoSizing = true;
            tx.fontSizeMin = Mathf.Min(fontSize, 20f);
            tx.fontSizeMax = fontSize;
            tx.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(tx.rectTransform, 10, 4, 10, 4);
            return btn;
        }

        private static UnityEngine.UI.Button CreateIconBadgeButton(
            string name,
            Transform parent,
            string shortText,
            Color bgColor,
            Color borderColor,
            Color textColor,
            float fontSize = 26f)
        {
            return CreateCleanButton(name, parent, bgColor, borderColor, shortText, fontSize, textColor, 2f);
        }

        private static void BuildSubHeader(
            Transform root,
            string titleText,
            out UnityEngine.UI.Button backBtn,
            float titleFontMax = 38f,
            float titleFontMin = 26f)
        {
            var bar = CreatePanelBlock("HeaderBar", root, RawPanelBg, RawBorderSubtle, 2f, false);
            SetRect(bar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-24, 124));

            backBtn = CreateCleanButton("BackButton", bar.transform, RawBtnSecondary, RawBorderCyan, "< BACK", 28, UIPalette.CyanLight);
            backBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().fontSizeMin = 22f;
            SetRect((RectTransform)backBtn.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(168, 96));

            var t = CreateTMP("HeaderTitle", bar.transform, titleText, titleFontMax, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            t.enableAutoSizing = true;
            t.fontSizeMin = titleFontMin;
            t.fontSizeMax = titleFontMax;
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(t.rectTransform, 194, 6, 20, 6);
        }

        private static UnityEngine.UI.Image CreateStatBar(Transform parent, string label, Color fillColor, float yOffset, out TMPro.TextMeshProUGUI valText)
        {
            var lbl = CreateTMP($"{label}Lbl", parent, label, 26, UIPalette.Muted, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(304, yOffset), new Vector2(80, 38));

            var bg = CreatePanelBlock($"{label}Bg", parent, RawBgDeep, RawBorderSubtle, 1.5f, false);
            SetRect(bg.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(388, yOffset), new Vector2(-506, 32));

            var fill = CreateImg($"{label}Fill", bg.transform, null, fillColor, false);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = 0.7f;
            Stretch(fill.rectTransform, 3, 3, 3, 3);

            valText = CreateTMP($"{label}Val", parent, "100", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(valText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-20, yOffset), new Vector2(88, 38));
            return fill;
        }

        private static UnityEngine.UI.Button CreateSkillCard(Transform parent, string name, string tag, string label, float x, float y)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            SetRect((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(236, 158));

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = null;
            bg.color = RawPanelAlt;
            bg.raycastTarget = true;
            var outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = RawBorderSubtle;
            outline.effectDistance = new Vector2(2f, -2f);

            var badge = CreatePanelBlock("TagBadge", go.transform, RawBgDeep, RawBorderCyan, 1.5f, false);
            SetRect(badge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(168, 48));
            var badgeTxt = CreateTMP("TagText", badge.transform, tag, 24, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(badgeTxt.rectTransform, 6, 2, 6, 2);

            var tx = CreateTMP("Label", go.transform, label, 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(tx.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(-12, 48));
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Slider CreateSliderRow(Transform parent, string label, float yOffset)
        {
            var lbl = CreateTMP($"{label}_Lbl", parent, label, 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0.46f, 1), new Vector2(0, 0.5f), new Vector2(36, yOffset), new Vector2(0, 48));

            var sGo = new GameObject($"{label}_Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sGo.transform.SetParent(parent, false);
            SetRect((RectTransform)sGo.transform, new Vector2(0.46f, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-22, yOffset), new Vector2(-44, 44));

            var bg = CreatePanelBlock("Background", sGo.transform, RawBgDeep, RawBorderSubtle, 1.5f, false);
            Stretch(bg.rectTransform, 0, 8, 0, 8);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sGo.transform, false);
            Stretch((RectTransform)fillArea.transform, 4, 11, 4, 11);
            var fill = CreateImg("Fill", fillArea.transform, null, UIPalette.CyanDark, false);
            Stretch(fill.rectTransform, 0, 0, 0, 0);

            var hArea = new GameObject("HandleArea", typeof(RectTransform));
            hArea.transform.SetParent(sGo.transform, false);
            Stretch((RectTransform)hArea.transform, 18, 0, 18, 0);

            var handle = CreatePanelBlock("Handle", hArea.transform, UIPalette.Gold, UIPalette.Ivory, 2f, true);
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(44, 44);

            var sl = sGo.GetComponent<UnityEngine.UI.Slider>();
            sl.fillRect = fill.rectTransform;
            sl.handleRect = handle.rectTransform;
            sl.targetGraphic = handle;
            sl.value = 0.75f;
            return sl;
        }

        private static UnityEngine.UI.Toggle CreateToggleRow(Transform parent, string label, float yOffset, bool defaultOn)
        {
            var lbl = CreateTMP($"{label}_Lbl", parent, label, 28, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0.74f, 1), new Vector2(0, 0.5f), new Vector2(36, yOffset), new Vector2(0, 48));

            var tGo = new GameObject($"{label}_Toggle", typeof(RectTransform), typeof(UnityEngine.UI.Toggle));
            tGo.transform.SetParent(parent, false);
            SetRect((RectTransform)tGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-36, yOffset), new Vector2(104, 68));

            var bg = CreatePanelBlock("Background", tGo.transform, RawBgDeep, RawBorderSubtle, 2f, true);
            Stretch(bg.rectTransform, 0, 0, 0, 0);

            var chk = CreateImg("Checkmark", bg.transform, null, UIPalette.HpGreen, false);
            Stretch(chk.rectTransform, 8, 8, 8, 8);
            var chkTxt = CreateTMP("OnTxt", chk.transform, "ON", 24, UIPalette.NavyDeep, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(chkTxt.rectTransform, 0, 0, 0, 0);

            var tg = tGo.GetComponent<UnityEngine.UI.Toggle>();
            tg.targetGraphic = bg;
            tg.graphic = chk;
            tg.isOn = defaultOn;
            return tg;
        }

        private static void SetAnchorBand(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static UnityEngine.UI.Image CreateImg(string name, Transform parent, Sprite sprite, Color color, bool raycast, bool sliced = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static TMPro.TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, TMPro.FontStyles style, TMPro.TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
            if (_defaultFont != null) tmp.font = _defaultFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
    }
}
#endif
