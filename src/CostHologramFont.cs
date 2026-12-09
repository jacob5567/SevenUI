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
    // and on the copies already shown when it changes; both are put back when turned off. The hologram's own material
    // (its glow and drop shadow) is kept, retargeted to Barlow. Languages the game draws in another font keep it.
    internal static class CostHologramFont
    {
        // The prefab every cost hologram is made from (PurchaseInteraction.GetHologramContentPrefab and the shops').
        private const string PrefabKey = "RoR2/Base/Common/VFX/HologramContent/CostHologramContent.prefab";

        private static TextMeshPro prefabText;
        private static TMP_FontAsset originalFont;
        private static Material originalMaterial;
        private static TMP_FontAsset barlow;
        private static Material barlowMaterial;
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
            barlowMaterial = FontLibrary.Retarget(template, barlow);
            applied = true;
            foreach (CostHologramContent content in Shown())
            {
                SetFont(content.targetTextMesh, originalFont, barlow, barlowMaterial);
            }
        }

        private static void Restore()
        {
            applied = false;
            if (!barlow || !originalFont) return;
            foreach (CostHologramContent content in Shown())
            {
                SetFont(content.targetTextMesh, barlow, originalFont, originalMaterial);
            }
            barlow = null;
            barlowMaterial = null;
        }

        // The prefab's copies on screen, and the prefab itself. Only searched when the setting changes.
        private static System.Collections.Generic.IEnumerable<CostHologramContent> Shown()
        {
            foreach (CostHologramContent content in Object.FindObjectsOfType<CostHologramContent>())
            {
                if (content) yield return content;
            }
            CostHologramContent prefab = prefabText ? prefabText.GetComponentInParent<CostHologramContent>() : null;
            if (prefab) yield return prefab;
        }

        // A text still in the font it is changed from gets the new one; setting the font resets the material, so the
        // material is set after it.
        private static void SetFont(TMP_Text text, TMP_FontAsset from, TMP_FontAsset to, Material material)
        {
            if (!text || text.font != from) return;
            text.font = to;
            if (material) text.fontSharedMaterial = material;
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
            output.AppendLine($"  cost holograms in Barlow: {(applied && barlow ? "yes" : "no")} " +
                              $"(prefab's font {(prefabText && prefabText.font ? prefabText.font.name : "not loaded")})");
        }
    }
}
