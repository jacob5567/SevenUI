using RoR2;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace SevenUI
{
    // Draws the cost floating over chests, shrines, terminals and other paid objects in Barlow Condensed Bold instead of
    // the game's font (Jacob's pick, 2026-12-08). The cost is a world-space TextMeshPro on CostHologramContent, which
    // each object's HologramProjector instantiates from one shared prefab when a player comes within its display distance
    // and destroys when they leave; the game sets its text and color (CostHologramContent.FixedUpdate) and never its
    // font. The game keeps no list of these, so the font is set on the shared prefab, which every later copy takes,
    // and on the copies already shown when it changes; both are put back when turned off. The letters are drawn flat with a
    // hard drop shadow (FontLibrary.HardShadow), as on the design canvas, not with the hologram's thickening and glow. Languages the game draws in another font keep it.
    internal static class CostHologramFont
    {
        // The prefab every cost hologram is made from: PurchaseInteraction.GetHologramContentPrefab and the shops' load
        // "Prefabs/CostHologramContent" through LegacyResourcesAPI, which looks it up by this GUID.
        private const string PrefabKey = "f71c9d1c742f47442a04662508bae873";

        private static TextMeshPro prefabText;
        private static TMP_FontAsset originalFont;
        private static Material originalMaterial;
        private static TMP_FontAsset barlow;
        private static Material barlowMaterial;
        private static TMP_SpriteAsset originalSprites;
        private static TMP_SpriteAsset coinSprites;
        private static bool loadFailed;
        private static bool applied;

        public static bool Applied => applied;
        public static TMP_FontAsset Font => barlow;

        // Called every frame; one comparison when nothing changed.
        public static void Update(bool enabled)
        {
            if (enabled == applied) return;
            if (enabled)
            {
                Apply();
            }
            else
            {
                Restore();
            }
        }

        private static void Apply()
        {
            if (!Load()) return;
            TMP_FontAsset font = prefabText.font;
            if (!font || !font.name.StartsWith(HudFontSwapper.GameFontPrefix))
            {
                // Another language's font, or another mod's: left alone, and not looked at again until turned off.
                applied = true;
                return;
            }
            originalFont = font;
            originalMaterial = prefabText.fontSharedMaterial;
            Material template = originalMaterial ? originalMaterial : font.material;
            barlow = FontLibrary.CondensedBold(template);
            if (!barlow) return;
            FontLibrary.AddFallback(barlow, font);
            // The hologram's material thickens the letters and adds a glow ring sized for the game's font, which on
            // Barlow's atlas lands outside each letter's box and fills it (a pale box behind a thin "1"); the costs
            // take it flat with a hard drop shadow instead.
            barlowMaterial = FontLibrary.HardShadow(FontLibrary.Retarget(template, barlow));
            // SevenUI's lunar coin, as in the money row, for the coin the game writes into a Lunar Pod's or shop's cost.
            originalSprites = prefabText.spriteAsset;
            coinSprites = CoinSpriteAsset.For(originalSprites, barlow);
            applied = true;
            // The prefab, for copies made later, then the copies on screen. They are searched only when the setting
            // changes; the search skips the prefab asset, which (like any asset) counts as inactive.
            SetFont(prefabText, originalFont, barlow, barlowMaterial, coinSprites);
            foreach (CostHologramContent content in Object.FindObjectsOfType<CostHologramContent>())
            {
                SetFont(content.targetTextMesh, originalFont, barlow, barlowMaterial, coinSprites);
            }
        }

        private static void Restore()
        {
            applied = false;
            if (!barlow || !originalFont) return;
            SetFont(prefabText, barlow, originalFont, originalMaterial, originalSprites);
            foreach (CostHologramContent content in Object.FindObjectsOfType<CostHologramContent>())
            {
                SetFont(content.targetTextMesh, barlow, originalFont, originalMaterial, originalSprites);
            }
            barlow = null;
            barlowMaterial = null;
            coinSprites = null;
        }

        // A text still in the font it is changed from gets the new one; setting the font resets the material, so the
        // material is set after it. The sprites are set only when there are coins to swap to, or back from.
        private static void SetFont(TMP_Text text, TMP_FontAsset from, TMP_FontAsset to, Material material,
            TMP_SpriteAsset sprites)
        {
            if (!text || text.font != from) return;
            text.font = to;
            if (material) text.fontSharedMaterial = material;
            if (coinSprites && text.spriteAsset != sprites) text.spriteAsset = sprites;
        }

        private static bool Load()
        {
            if (prefabText) return true;
            if (loadFailed) return false;
            GameObject prefab = Addressables.LoadAssetAsync<GameObject>(PrefabKey).WaitForCompletion();
            CostHologramContent content = prefab ? prefab.GetComponent<CostHologramContent>() : null;
            prefabText = content ? content.targetTextMesh : null;
            if (!prefabText)
            {
                loadFailed = true;
                SevenUIPlugin.Log.LogError("The cost hologram's prefab or its text wasn't found; costs keep the game's font");
                return false;
            }
            return true;
        }

        public static void Describe(System.Text.StringBuilder output)
        {
            output.AppendLine($"  cost holograms in Barlow: {(applied && barlow ? "yes" : "no")}, SevenUI's lunar coin: " +
                              $"{(applied && coinSprites ? "yes" : "no")} " +
                              $"(prefab's font {(prefabText && prefabText.font ? prefabText.font.name : "not loaded")})");
        }
    }
}
