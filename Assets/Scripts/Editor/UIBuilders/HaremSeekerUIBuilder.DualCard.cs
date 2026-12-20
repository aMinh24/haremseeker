#if UNITY_EDITOR
using HaremSeeker.UI;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    public static partial class HaremSeekerUIBuilder
    {
        private static GameObject BuildDualCardPrefab()
        {
            var root = new GameObject("DualCardView", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(DualCardView));
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(226, 316);

            var hitImg = root.GetComponent<UnityEngine.UI.Image>();
            hitImg.color = new Color(0.05f, 0.08f, 0.15f, 1f);
            hitImg.raycastTarget = true;

            var btn = root.GetComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            btn.targetGraphic = hitImg;

            // Selection glow outline (raw cyan block behind frame)
            var glow = CreateImg("SelectionGlow", root.transform, null, new Color(0.30f, 0.88f, 1f, 0.90f), false);
            Stretch(glow.rectTransform, -5, -5, -5, -5);
            glow.gameObject.SetActive(false);

            // Outer frame block tinted by element
            var frame = CreatePanelBlock("Frame", root.transform, UIPalette.SlateLight, UIPalette.Gold, 2.5f, false);
            Stretch(frame.rectTransform, 0, 0, 0, 0);

            // Inner dark navy card body
            var cardBody = CreateImg("CardBody", root.transform, null, new Color(0.07f, 0.11f, 0.20f, 1f), false);
            Stretch(cardBody.rectTransform, 5, 5, 5, 5);

            // Top Header Strip (Cost badge + Title + Element tag)
            var titleScrim = CreateImg("TitleScrim", root.transform, null, new Color(0.04f, 0.08f, 0.16f, 0.98f), false);
            SetAnchorBand(titleScrim.rectTransform, 0.03f, 0.69f, 0.97f, 0.97f);

            var orb = CreatePanelBlock("EnergyOrb", root.transform, UIPalette.EnergyGold, UIPalette.NavyDeep, 1.5f, false);
            SetRect(orb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -7), new Vector2(46, 46));
            var energyTxt = CreateTMP("EnergyText", orb.transform, "1", 32, UIPalette.NavyDeep, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            energyTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Stretch(energyTxt.rectTransform, 0, 0, 0, 0);

            var elem = CreatePanelBlock("ElementGem", root.transform, UIPalette.ElemEarth, UIPalette.NavyDeep, 1.5f, false);
            SetRect(elem.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -7), new Vector2(44, 44));
            var elemCode = CreateTMP("ElemCode", elem.transform, "E", 26, UIPalette.NavyDeep, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(elemCode.rectTransform, 0, 0, 0, 0);

            var title = CreateTMP("TitleText", root.transform, "Card Title", 25, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(title.rectTransform, 0.06f, 0.69f, 0.94f, 0.82f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 20;
            title.fontSizeMax = 25;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            title.overflowMode = TMPro.TextOverflowModes.Ellipsis;

            // Upper Half: Unit Half Block
            var uhIcon = CreatePanelBlock("UhIcon", root.transform, new Color(0.11f, 0.21f, 0.36f, 1f), RawBorderCyan, 1.5f, false);
            SetAnchorBand(uhIcon.rectTransform, 0.05f, 0.37f, 0.95f, 0.67f);

            var uhLabel = CreateTMP("UhLabel", uhIcon.transform, "U: Guard", 24, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(uhLabel.rectTransform, 0.04f, 0.48f, 0.96f, 0.96f);
            uhLabel.enableAutoSizing = true;
            uhLabel.fontSizeMin = 20;
            uhLabel.fontSizeMax = 24;
            uhLabel.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var uhDesc = CreateTMP("UhDesc", uhIcon.transform, "+10 Block", 22, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(uhDesc.rectTransform, 0.04f, 0.04f, 0.96f, 0.50f);
            uhDesc.enableAutoSizing = true;
            uhDesc.fontSizeMin = 20;
            uhDesc.fontSizeMax = 22;
            uhDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;

            // Lower Half: Terrain Half Block
            var thIcon = CreatePanelBlock("ThIcon", root.transform, new Color(0.15f, 0.19f, 0.29f, 1f), RawBorderGold, 1.5f, false);
            SetAnchorBand(thIcon.rectTransform, 0.05f, 0.04f, 0.95f, 0.34f);

            var thLabel = CreateTMP("ThLabel", thIcon.transform, "T: Earth Hex", 24, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(thLabel.rectTransform, 0.04f, 0.48f, 0.96f, 0.96f);
            thLabel.enableAutoSizing = true;
            thLabel.fontSizeMin = 20;
            thLabel.fontSizeMax = 24;
            thLabel.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var thDesc = CreateTMP("ThDesc", thIcon.transform, "Set Earth tile", 22, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(thDesc.rectTransform, 0.04f, 0.04f, 0.96f, 0.50f);
            thDesc.enableAutoSizing = true;
            thDesc.fontSizeMin = 20;
            thDesc.fontSizeMax = 22;
            thDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var view = root.GetComponent<DualCardView>();
            view.WireRefs(rt, root.GetComponent<CanvasGroup>(), btn, glow, frame, orb, energyTxt, elem, title,
                uhIcon, uhLabel, uhDesc, thIcon, thLabel, thDesc, titleScrim);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }
    }
}
#endif
