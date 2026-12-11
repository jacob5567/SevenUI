using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace SevenUI.Tests
{
    // The pickups the world outline scenarios drop, one per tier the game has, and what their outline should be.
    internal static class WorldOutlineChecks
    {
        // Common, uncommon, legendary, boss, lunar, void, then Hallowed Concepts' hallowed and hexed tiers where the
        // game has them; equipment is added after.
        private static readonly string[] TierItems =
        {
            GameNames.Syringe, "Feather", "Behemoth", GameNames.Knurl, "LunarDagger", "CloverVoid", "GhostBlades", "HexCurse",
        };
        private const string Equipment = "BFG";
        private const float Tolerance = 0.01f;

        public static List<PickupIndex> TierPickups()
        {
            List<PickupIndex> pickups = new List<PickupIndex>();
            foreach (string name in TierItems)
            {
                ItemIndex item = ItemCatalog.FindItemIndex(name);
                if (item != ItemIndex.None) pickups.Add(PickupCatalog.FindPickupIndex(item));
            }
            EquipmentIndex equipment = EquipmentCatalog.FindEquipmentIndex(Equipment);
            if (equipment != EquipmentIndex.None) pickups.Add(PickupCatalog.FindPickupIndex(equipment));
            return pickups;
        }

        // Null when the drop's outline is SevenUI's shade (shaded) or the game's color, otherwise what it is.
        public static string OutlineProblem(GenericPickupController drop, bool shaded)
        {
            // The display's own outline: the pickup's root has another, in the interactable color, for when it is looked at.
            Highlight highlight = drop && drop.pickupDisplay ? drop.pickupDisplay.highlight : null;
            if (!highlight) return $"{(drop ? drop.name : "a drop")} has no outline";
            PickupDef def = PickupCatalog.GetPickupDef(drop.Network_pickupState.pickupIndex);
            if (def == null) return $"{drop.name} has no pickup";
            Color game = def.baseColor;
            Color wanted = shaded ? GameColors.ToCanvas(game) : game;
            string whose = shaded ? "SevenUI's" : "the game's";
            Color shown = highlight.GetColor();
            if (!Near(shown, wanted))
            {
                return $"{def.internalName}'s outline is #{ColorUtility.ToHtmlStringRGB(shown)} ({highlight.highlightColor}), not " +
                       $"{whose} #{ColorUtility.ToHtmlStringRGB(wanted)}";
            }
            // The wisps rising from it follow the outline.
            foreach (ParticleSystem wisps in drop.pickupDisplay.coloredParticleSystems ?? new ParticleSystem[0])
            {
                if (!wisps) continue;
                Color tint = wisps.main.startColor.color;
                if (!Near(tint, wanted))
                {
                    return $"{def.internalName}'s {wisps.name} are #{ColorUtility.ToHtmlStringRGB(tint)}, not {whose} " +
                           $"#{ColorUtility.ToHtmlStringRGB(wanted)}";
                }
            }
            return null;
        }

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < Tolerance && Mathf.Abs(a.g - b.g) < Tolerance && Mathf.Abs(a.b - b.b) < Tolerance;
    }
}
