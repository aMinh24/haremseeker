#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.EditorTools
{
    /// <summary>
    /// Automatically configures all Assets/Art/UI/**/*.png sprites with crisp Single mode, no mipmaps,
    /// alpha transparency, and exact 9-slice borders for Panels, Buttons, Bars, and Cards.
    /// </summary>
    public class UITextureImportProcessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace("\\", "/");
            if (!path.StartsWith("Assets/Art/UI/") || !path.EndsWith(".png"))
                return;

            TextureImporter imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;

            string file = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (path.Contains("/Panels/"))
            {
                if (file == "panel_glass_navy")
                    imp.spriteBorder = new Vector4(52, 52, 52, 52);
                else if (file == "panel_glass_card")
                    imp.spriteBorder = new Vector4(36, 36, 36, 36);
                else if (file.Contains("top_bar") || file.Contains("bottom_dock"))
                    imp.spriteBorder = new Vector4(48, 26, 48, 26);
                else
                    imp.spriteBorder = Vector4.zero; // crest_victory, frame_portrait_gold, panel_modal_scrim
            }
            else if (path.Contains("/Buttons/"))
            {
                if (file == "btn_gold_bevel" || file == "btn_navy_bevel")
                    imp.spriteBorder = new Vector4(68, 26, 68, 26);
                else
                    imp.spriteBorder = Vector4.zero; // btn_hex_primary, btn_circle_glass, btn_tab_active, slider_knob
            }
            else if (path.Contains("/Bars/"))
            {
                if (file == "bar_bg")
                    imp.spriteBorder = new Vector4(40, 22, 40, 22);
                else
                    imp.spriteBorder = Vector4.zero;
            }
            else
            {
                // Keep card_frame_1/2/3star, card_back, Icons, Portraits, Backgrounds Simple (zero stretch on stars/dividers!)
                imp.spriteBorder = Vector4.zero;
            }
        }
    }
}
#endif
