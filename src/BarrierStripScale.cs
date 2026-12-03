using System.Collections.Generic;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Keeps the barrier's strip on an ally card's health bar the same share of the bar's height as on the player's.
    // The strip is a sliced sprite whose border stays one height however tall the image is, so on the shorter ally bar
    // it would cover more of the health and shield. The image's pixels-per-unit multiplier scales that border, and the
    // game never sets it, so it is set here: the border's height is its own at the player's bar's height, and shrinks
    // or grows by the ratio of the two bars' heights. Only the barrier images drawn with the strip are touched, and the
    // multiplier goes back to 1 when this is destroyed.
    internal sealed class BarrierStripScale : MonoBehaviour
    {
        private const float DefaultMultiplier = 1f;
        private const float Tolerance = 0.001f;

        public HealthBar Bar;
        // The bar whose strip share is kept: the player's.
        public HealthBar Reference;

        private readonly List<Image> bars = new List<Image>();
        private readonly List<Image> found = new List<Image>();
        private RectTransform cachedContainer;
        private int cachedHierarchyCount = -1;

        // LateUpdate, after the bar has placed and styled this frame's images. A few reads of its cached child images.
        private void LateUpdate()
        {
            RectTransform container = Bar ? Bar.barContainer : null;
            if (!container) return;
            Refresh(container);
            float multiplier = Multiplier(container);
            foreach (Image image in bars)
            {
                // Destroyed since the last refresh; the next hierarchy change drops it.
                if (!image) continue;
                float wanted = image.sprite == FlatSprite.TopStrip ? multiplier : DefaultMultiplier;
                if (Mathf.Abs(image.pixelsPerUnitMultiplier - wanted) > Tolerance)
                {
                    image.pixelsPerUnitMultiplier = wanted;
                }
            }
        }

        // The player's bar's height over this one's: a bar half as tall gets a border half as tall.
        private float Multiplier(RectTransform container)
        {
            RectTransform reference = Reference ? Reference.barContainer : null;
            if (!reference || container.rect.height < Tolerance || reference.rect.height < Tolerance)
            {
                return DefaultMultiplier;
            }
            return reference.rect.height / container.rect.height;
        }

        // Rescans only when the container's descendant count changes, as ProtectionStripes does.
        private void Refresh(RectTransform container)
        {
            int count = container.hierarchyCount;
            if (container == cachedContainer && count == cachedHierarchyCount) return;
            cachedContainer = container;
            cachedHierarchyCount = count;
            bars.Clear();
            container.GetComponentsInChildren(true, found);
            foreach (Image image in found)
            {
                if (image.transform.parent == container)
                {
                    bars.Add(image);
                }
            }
            found.Clear();
        }

        private void OnDestroy()
        {
            foreach (Image image in bars)
            {
                if (image && image.pixelsPerUnitMultiplier != DefaultMultiplier)
                {
                    image.pixelsPerUnitMultiplier = DefaultMultiplier;
                }
            }
        }
    }
}
