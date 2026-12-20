using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Shared Shattered Hex Skies visual palette and 1080x1920 type scale.
    /// </summary>
    public static class UIPalette
    {
        public static readonly Color NavyDeep    = Hex("#0A1326");
        public static readonly Color Navy        = Hex("#0F1B33");
        public static readonly Color Slate       = Hex("#1A2B4C");
        public static readonly Color SlateLight  = Hex("#28406E");
        public static readonly Color Gold        = Hex("#E8C46A");
        public static readonly Color GoldLight   = Hex("#FFE8A0");
        public static readonly Color GoldDark    = Hex("#9E762C");
        public static readonly Color Cyan        = Hex("#4CE0FF");
        public static readonly Color CyanLight   = Hex("#B0F4FF");
        public static readonly Color CyanDark    = Hex("#187EA8");
        public static readonly Color Ivory       = Hex("#F4F7FC");
        public static readonly Color Muted       = Hex("#9BB0D1");
        public static readonly Color Dim         = Hex("#5B7094");

        // Element colors
        public static readonly Color ElemEarth   = Hex("#E0A844");
        public static readonly Color ElemFire    = Hex("#F46238");
        public static readonly Color ElemWater   = Hex("#3EA8F6");
        public static readonly Color ElemWind    = Hex("#40D6A2");
        public static readonly Color ElemVoid    = Hex("#B66AF8");

        // Semantic combat colors
        public static readonly Color HpGreen     = Hex("#4EDE7E");
        public static readonly Color BlockCyan   = Hex("#4CE0FF");
        public static readonly Color EnergyGold  = Hex("#FFD466");
        public static readonly Color DangerRed   = Hex("#EC4856");
        public static readonly Color DangerSoft  = Hex("#FF8E96");
        public static readonly Color ModalScrim  = new Color(0.025f, 0.05f, 0.10f, 0.78f);

        // 1080x1920 type scale
        public const float FontXs = 18f;
        public const float FontSm = 22f;
        public const float FontMd = 26f;
        public const float FontLg = 34f;
        public const float FontXl = 48f;

        // Reference canvas
        public const float RefWidth = 1080f;
        public const float RefHeight = 1920f;

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }

        public static Color ElementColor(string element)
        {
            switch ((element ?? string.Empty).ToUpperInvariant())
            {
                case "EARTH": return ElemEarth;
                case "FIRE":  return ElemFire;
                case "WATER": return ElemWater;
                case "WIND":  return ElemWind;
                case "VOID":  return ElemVoid;
                default:      return Cyan;
            }
        }

        public static string ElementIconKey(string element)
        {
            switch ((element ?? string.Empty).ToUpperInvariant())
            {
                case "EARTH": return "ico_elem_earth";
                case "FIRE":  return "ico_elem_fire";
                case "WATER": return "ico_elem_water";
                case "WIND":  return "ico_elem_wind";
                default:      return "ico_crystal";
            }
        }

        public static string HexTileIconKey(string element)
        {
            switch ((element ?? string.Empty).ToUpperInvariant())
            {
                case "EARTH":   return "ico_hex_earth";
                case "FIRE":    return "ico_hex_fire";
                case "WATER":   return "ico_hex_water";
                case "WIND":    return "ico_hex_wind";
                case "TRAP":    return "ico_hex_trap";
                case "SPIRIT":  return "ico_hex_spirit";
                case "TOWER":   return "ico_hex_tower";
                case "LOCK":    return "ico_hex_lock";
                default:        return "ico_hex_neutral";
            }
        }

        public static string StarFrameKey(int stars)
        {
            if (stars >= 3) return "card_frame_3star";
            if (stars == 2) return "card_frame_2star";
            return "card_frame_1star";
        }
    }
}
