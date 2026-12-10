using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SevenUI
{
    // The Barlow font assets, baked once each on first use from the TTFs embedded in the DLL, and the retargeted
    // copies of the game's text materials.
    internal static class FontLibrary
    {
        private const string MediumResource = "SevenUI.fonts.Barlow-Medium.ttf";
        private const string SemiBoldResource = "SevenUI.fonts.Barlow-SemiBold.ttf";
        private const string ItalicResource = "SevenUI.fonts.Barlow-MediumItalic.ttf";
        private const string CondensedResource = "SevenUI.fonts.BarlowCondensed-SemiBold.ttf";
        private const string CondensedBoldResource = "SevenUI.fonts.BarlowCondensed-Bold.ttf";

        // TMP's font weight table is indexed by weight / 100, so 4 is regular (400) and 7 is bold (700). Italic text
        // takes the italic typeface at its weight, and without one TMP slants the regular letters.
        private const int RegularWeightIndex = 4;
        private const int BoldWeightIndex = 7;

        private static bool baked;
        private static TMP_FontAsset body;
        private static TMP_FontAsset semiBold;
        private static bool condensedBaked;
        private static TMP_FontAsset condensed;
        private static TMP_FontAsset condensedBold;
        private static readonly Dictionary<(Material, TMP_FontAsset), Material> RetargetedMaterials =
            new Dictionary<(Material, TMP_FontAsset), Material>();
        private static readonly Dictionary<Material, Material> ShadowlessMaterials = new Dictionary<Material, Material>();
        private static readonly Dictionary<Material, Material> PlainMaterials = new Dictionary<Material, Material>();
        private static readonly Dictionary<Material, Material> ShadowedMaterials = new Dictionary<Material, Material>();
        // Materials from DropShadow, by source material.
        private static readonly Dictionary<Material, Material> DropShadowedMaterials = new Dictionary<Material, Material>();
        // Materials from HardShadow, by source material.
        private static readonly Dictionary<Material, Material> HardShadowedMaterials = new Dictionary<Material, Material>();
        // The soft shadow's spread and blur, in TMP's underlay units (fractions of the glyphs' distance field).
        private const float ShadowDilate = 0.5f;
        private const float ShadowSoftness = 0.6f;
        // The game's drop shadow, as on the chat's text (tmpBombDropshadow's underlay): a hard copy of the letters
        // offset down and to the right, in black at 95%.
        private const float DropShadowOffsetX = 1f;
        private const float DropShadowOffsetY = -1f;
        private const float DropShadowDilate = 1f;
        private const float DropShadowSoftness = 0f;
        private static readonly Color DropShadowColor = new Color(0f, 0f, 0f, 0.95f);
        // The costs' shadow as on the design canvas (Jacob's pick, 2026-12-09): an ungrown copy of the letters, black at
        // 66%, about 2 pixels down and right of 30-pixel text. TMP scales the offset by the underlay's share of the
        // atlas's gradient (about 6/7 of 7 pixels here, on a 64-point atlas), so 0.75 comes to about 4.5 atlas pixels.
        private const float HardShadowOffset = 0.75f;
        private static readonly Color HardShadowColor = new Color(0f, 0f, 0f, 0.66f);

        // Barlow Medium with Barlow SemiBold as its bold and Barlow Medium Italic as its italic, or null if baking
        // failed. The template material is a game font's, so the baked asset's own material uses the game's text shader.
        public static TMP_FontAsset Body(Material template)
        {
            if (!baked)
            {
                baked = true;
                body = BakeEmbedded(MediumResource, "Barlow Medium", template);
                semiBold = BakeEmbedded(SemiBoldResource, "Barlow SemiBold", template);
                if (body && semiBold)
                {
                    body.fontWeightTable[BoldWeightIndex].regularTypeface = semiBold;
                }
                TMP_FontAsset italic = BakeEmbedded(ItalicResource, "Barlow Medium Italic", template);
                if (body && italic)
                {
                    body.fontWeightTable[RegularWeightIndex].italicTypeface = italic;
                }
            }
            return body;
        }

        // Barlow SemiBold on its own (Body's bold), for the names over pings, or null if baking failed.
        public static TMP_FontAsset SemiBold(Material template)
        {
            Body(template);
            return semiBold;
        }

        // Barlow Condensed SemiBold, for numbers such as the run timer, with Barlow Condensed Bold as its bold for the
        // canvas's 700-weight stack counts, or null if baking failed.
        public static TMP_FontAsset Condensed(Material template)
        {
            if (!condensedBaked)
            {
                condensedBaked = true;
                condensed = BakeEmbedded(CondensedResource, "Barlow Condensed SemiBold", template);
                condensedBold = BakeEmbedded(CondensedBoldResource, "Barlow Condensed Bold", template);
                if (condensed && condensedBold)
                {
                    condensed.fontWeightTable[BoldWeightIndex].regularTypeface = condensedBold;
                }
            }
            return condensed;
        }

        // Barlow Condensed Bold on its own (Condensed's bold), for the costs over paid objects, or null if baking failed.
        public static TMP_FontAsset CondensedBold(Material template)
        {
            Condensed(template);
            return condensedBold;
        }

        // A copy of a game text material (keeping its underlay or outline) that samples the given font's atlas.
        public static Material Retarget(Material source, TMP_FontAsset font)
        {
            if (!RetargetedMaterials.TryGetValue((source, font), out Material material) || !material)
            {
                material = FontBaker.RetargetMaterial(source, font);
                RetargetedMaterials[(source, font)] = material;
            }
            return material;
        }

        // A copy of a text material without the game's drop shadow, which TMP draws as an underlay, for text on a face of
        // its own such as a prompt's key.
        public static Material WithoutShadow(Material source)
        {
            if (!ShadowlessMaterials.TryGetValue(source, out Material material) || !material)
            {
                material = new Material(source) { name = source.name + " (no shadow)" };
                material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, Color.clear);
                }
                ShadowlessMaterials[source] = material;
            }
            return material;
        }

        // A copy of a text material drawn flat, as on the design canvas: no drop shadow, outline or glow, and the
        // letters at the font's own weight. A countdown's time comes in the game's thick outlined material, which also
        // dilates each letter by a quarter of its edge; without the outline that still drew swollen letters.
        public static Material Plain(Material source)
        {
            if (!PlainMaterials.TryGetValue(source, out Material material) || !material)
            {
                material = new Material(WithoutShadow(source)) { name = source.name + " (plain)" };
                material.DisableKeyword(ShaderUtilities.Keyword_Outline);
                material.DisableKeyword(ShaderUtilities.Keyword_Glow);
                SetIfPresent(material, ShaderUtilities.ID_OutlineWidth, 0f);
                SetIfPresent(material, ShaderUtilities.ID_OutlineSoftness, 0f);
                SetIfPresent(material, ShaderUtilities.ID_FaceDilate, 0f);
                PlainMaterials[source] = material;
            }
            return material;
        }

        // A copy of a text material with a soft dark shadow under its letters (TMP's underlay, centered), for text that
        // may sit over something bright: the countdowns' label and time over the moon's white sky, and a buff's count
        // over its picture.
        public static Material SoftShadow(Material source)
        {
            return Shadowed(source, ShadowedMaterials, " (soft shadow)", Palette.TextShadow, 0f, 0f, ShadowDilate,
                ShadowSoftness);
        }

        // A copy of a text material with the game's drop shadow down and to the right, matching the chat's text: the
        // names over pings.
        public static Material DropShadow(Material source)
        {
            return Shadowed(source, DropShadowedMaterials, " (drop shadow)", DropShadowColor, DropShadowOffsetX,
                DropShadowOffsetY, DropShadowDilate, DropShadowSoftness);
        }

        // A copy of a text material drawn flat (Plain: no dilate, outline or glow) with a hard, ungrown shadow down and
        // to the right: the costs floating over paid objects.
        public static Material HardShadow(Material source)
        {
            return Shadowed(Plain(source), HardShadowedMaterials, " (hard shadow)", HardShadowColor, HardShadowOffset,
                -HardShadowOffset, 0f, 0f);
        }

        private static Material Shadowed(Material source, Dictionary<Material, Material> cache, string suffix, Color color,
            float offsetX, float offsetY, float dilate, float softness)
        {
            if (!cache.TryGetValue(source, out Material material) || !material)
            {
                material = new Material(source) { name = source.name + suffix };
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, color);
                }
                SetIfPresent(material, ShaderUtilities.ID_UnderlayOffsetX, offsetX);
                SetIfPresent(material, ShaderUtilities.ID_UnderlayOffsetY, offsetY);
                SetIfPresent(material, ShaderUtilities.ID_UnderlayDilate, dilate);
                SetIfPresent(material, ShaderUtilities.ID_UnderlaySoftness, softness);
                cache[source] = material;
            }
            return material;
        }

        private static void SetIfPresent(Material material, int property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        // Makes sure glyphs Barlow lacks are drawn from the game font the text used before.
        public static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
        {
            if (font.fallbackFontAssetTable == null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!font.fallbackFontAssetTable.Contains(fallback))
            {
                font.fallbackFontAssetTable.Add(fallback);
            }
            TMP_FontAsset bold = font.fontWeightTable[BoldWeightIndex].regularTypeface;
            if (bold && bold != font)
            {
                AddFallback(bold, fallback);
            }
            TMP_FontAsset italic = font.fontWeightTable[RegularWeightIndex].italicTypeface;
            if (italic && italic != font)
            {
                AddFallback(italic, fallback);
            }
        }

        private static TMP_FontAsset BakeEmbedded(string resource, string name, Material template)
        {
            byte[] bytes = UiFactory.ReadResource(resource);
            if (bytes == null)
            {
                SevenUIPlugin.Log.LogError($"The font resource {resource} is missing from the DLL");
                return null;
            }
            return FontBaker.Bake(bytes, name, template);
        }
    }
}
