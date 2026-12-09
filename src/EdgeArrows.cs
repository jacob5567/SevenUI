using System.Collections.Generic;
using System.Text;
using RoR2;
using UnityEngine;

namespace SevenUI
{
    // Shows SevenUI's arrow at the screen's edge in place of the game's chevrons. Each PositionIndicator (bosses, allies,
    // pings, the Radar Scanner's markers, the teleporter, void camps...) has an outsideViewObject the game shows while its
    // target is off screen and turns toward it; its sprites are the white chevron or triangle, which the prefab tints in
    // the indicator's own color and often stretches. The arrow is drawn white on the chevron's own canvas, pointing down
    // like it, so it keeps the tint, size, stretch and turn the game gives. The game never sets these sprites again, so
    // each is swapped once, and put back when turned off. Static and shared by every HUD, like the indicators.
    internal static class EdgeArrows
    {
        private const string ArrowIcon = "edge_arrow";
        // The game's edge sprites (texChevronPlayer: an open chevron; texChevronSimpleTriangle: the allies' triangle).
        // Other indicators show an icon there (the escape ship's), which is left alone.
        private static readonly HashSet<string> GameArrows = new HashSet<string> { "texChevronPlayer", "texChevronSimpleTriangle" };

        private static readonly Dictionary<SpriteRenderer, Sprite> swaps = new Dictionary<SpriteRenderer, Sprite>();
        // Indicators already looked at; their arrows were swapped then, as they are made with the indicator.
        private static readonly HashSet<PositionIndicator> seen = new HashSet<PositionIndicator>();
        private static readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private static readonly List<SpriteRenderer> dead = new List<SpriteRenderer>();
        private static readonly List<PositionIndicator> deadIndicators = new List<PositionIndicator>();
        private static int lastFrame = -1;

        public static int Count => swaps.Count;

        // Called by each HUD's controller every frame; the work runs once a frame, and is one set lookup per indicator.
        public static void Update(bool enabled)
        {
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            if (!enabled)
            {
                RestoreAll();
                return;
            }
            foreach (PositionIndicator indicator in PositionIndicator.instancesList)
            {
                if (!indicator || !seen.Add(indicator)) continue;
                if (indicator.outsideViewObject) Swap(indicator.outsideViewObject);
            }
            Prune();
        }

        private static void Swap(GameObject arrow)
        {
            arrow.GetComponentsInChildren(true, renderers);
            foreach (SpriteRenderer renderer in renderers)
            {
                Sprite original = renderer.sprite;
                if (!original || !GameArrows.Contains(original.name) || swaps.ContainsKey(renderer)) continue;
                Sprite icon = ObjectIcons.IconSprite(ArrowIcon, original.bounds.size.x, ObjectIcons.PivotOf(original));
                if (!icon) continue;
                swaps[renderer] = original;
                renderer.sprite = icon;
            }
            renderers.Clear();
        }

        private static void RestoreAll()
        {
            if (swaps.Count == 0 && seen.Count == 0) return;
            foreach (KeyValuePair<SpriteRenderer, Sprite> pair in swaps)
            {
                if (pair.Key) pair.Key.sprite = pair.Value;
            }
            swaps.Clear();
            seen.Clear();
        }

        // Forgets the renderers and indicators the game has destroyed.
        private static void Prune()
        {
            if (seen.Count <= PositionIndicator.instancesList.Count * 2) return;
            foreach (PositionIndicator indicator in seen)
            {
                if (!indicator) deadIndicators.Add(indicator);
            }
            foreach (PositionIndicator indicator in deadIndicators)
            {
                seen.Remove(indicator);
            }
            deadIndicators.Clear();
            foreach (SpriteRenderer renderer in swaps.Keys)
            {
                if (!renderer) dead.Add(renderer);
            }
            foreach (SpriteRenderer renderer in dead)
            {
                swaps.Remove(renderer);
            }
            dead.Clear();
        }

        public static void Describe(StringBuilder output)
        {
            output.AppendLine($"  edge arrows: {swaps.Count} sprites on {seen.Count} indicators");
        }
    }
}
