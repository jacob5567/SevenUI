using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace SevenUI
{
    // Outlines items and equipment lying in the world in SevenUI's shade of their tier instead of the game's raw tier
    // color. The outline is the game's Highlight, a local, visual-only component that PickupDisplay sets to the pickup
    // color (HighlightColor.pickup, which GetColor turns into PickupDef.baseColor). Each one is switched to
    // HighlightColor.custom with the shade as CustomColor (Jacob chose writing these two fields over a hook,
    // 2026-12-10), and put back to pickup when turned off. The look-at outline (InteractionDriver) also reads GetColor,
    // so it follows, and its unaffordable grey still wins. With particles on, the pickup's colored particles
    // (PickupDisplay.coloredParticleSystems, which the game tints with baseColor) take the shade too. Highlight is never
    // synced, so other players are unaffected. PickupDef.baseColor itself is never changed: pings, chat and other mods
    // share it.
    internal static class WorldPickupOutlines
    {
        private sealed class Tracked
        {
            public PickupIndex Pickup;
            public PickupDisplay Display;
        }

        private static readonly Dictionary<Highlight, Tracked> tracked = new Dictionary<Highlight, Tracked>();
        private static readonly List<Highlight> gone = new List<Highlight>();
        private static bool outlinesOn;
        private static bool particlesOn;

        public static int Count => tracked.Count;

        // Called every frame: a read of each highlight's color mode, so new and changed pickups are caught the frame the
        // game sets them up.
        public static void Update(bool outlines, bool particles)
        {
            particles &= outlines;
            if (!outlines)
            {
                if (outlinesOn) Restore();
                return;
            }
            bool particlesChanged = particles != particlesOn;
            outlinesOn = true;
            particlesOn = particles;

            foreach (Highlight highlight in Highlight.readonlyHighlightList)
            {
                if (!highlight) continue;
                if (tracked.TryGetValue(highlight, out Tracked known))
                {
                    // The game reset it to the pickup color, or the pickup changed (a reroll, a Command cube's choice).
                    if (highlight.highlightColor == Highlight.HighlightColor.pickup || known.Pickup != highlight.pickupState.pickupIndex ||
                        particlesChanged)
                    {
                        Apply(highlight, known);
                    }
                    continue;
                }
                if (highlight.highlightColor != Highlight.HighlightColor.pickup) continue;
                Tracked added = new Tracked { Display = highlight.GetComponentInParent<PickupDisplay>() };
                tracked[highlight] = added;
                Apply(highlight, added);
            }

            if (tracked.Count > Highlight.readonlyHighlightList.Count)
            {
                Forget();
            }
        }

        private static void Apply(Highlight highlight, Tracked known)
        {
            known.Pickup = highlight.pickupState.pickupIndex;
            PickupDef def = PickupCatalog.GetPickupDef(known.Pickup);
            Color game = def != null ? def.baseColor : PickupCatalog.invalidPickupColor;
            Color shade = GameColors.ToCanvas(game);
            highlight.CustomColor = shade;
            highlight.highlightColor = Highlight.HighlightColor.custom;
            TintParticles(known.Display, particlesOn ? shade : game);
        }

        private static void TintParticles(PickupDisplay display, Color color)
        {
            if (!display || display.coloredParticleSystems == null) return;
            foreach (ParticleSystem particles in display.coloredParticleSystems)
            {
                if (!particles) continue;
                ParticleSystem.MainModule main = particles.main;
                main.startColor = color;
            }
        }

        // Highlights leave the list when disabled or destroyed; a disabled one keeps SevenUI's color until it comes back.
        private static void Forget()
        {
            gone.Clear();
            foreach (Highlight highlight in tracked.Keys)
            {
                if (!highlight) gone.Add(highlight);
            }
            foreach (Highlight highlight in gone)
            {
                tracked.Remove(highlight);
            }
        }

        private static void Restore()
        {
            foreach (KeyValuePair<Highlight, Tracked> entry in tracked)
            {
                Highlight highlight = entry.Key;
                if (!highlight) continue;
                if (highlight.highlightColor == Highlight.HighlightColor.custom)
                {
                    highlight.highlightColor = Highlight.HighlightColor.pickup;
                }
                PickupDef def = PickupCatalog.GetPickupDef(highlight.pickupState.pickupIndex);
                TintParticles(entry.Value.Display, def != null ? def.baseColor : PickupCatalog.invalidPickupColor);
            }
            tracked.Clear();
            outlinesOn = false;
            particlesOn = false;
        }

        public static void Describe(System.Text.StringBuilder output)
        {
            output.AppendLine($"  world pickup outlines: {(outlinesOn ? "on" : "off")}, particles {(particlesOn ? "on" : "off")}, {tracked.Count} tracked");
        }
    }
}
