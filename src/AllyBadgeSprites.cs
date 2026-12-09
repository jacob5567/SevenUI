using System;
using System.Collections.Generic;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Swaps one of the ally cards' portrait badges for SevenUI's drawing: the red X over a dead ally (the card's
    // HealthBar.deadImage) or the arrow on a drone carrying an item effect (AllyCardController.droneItemIndicatorObj).
    // The game only turns these on and off, so each card's sprite is swapped once and drawn untinted, keeping its shape
    // in its rect (the drawing carries its own colors and dark edge); the game's sprite, tint and fit are put back when
    // turned off.
    internal sealed class AllyBadgeSprites
    {
        private struct Original
        {
            public Sprite Sprite;
            public Color Color;
            public bool PreserveAspect;
        }

        private readonly string iconKey;
        private readonly Func<AllyCardController, Image> badgeOf;
        private readonly Dictionary<Image, Original> swaps = new Dictionary<Image, Original>();
        private readonly List<Image> gone = new List<Image>();
        private Sprite icon;

        public AllyBadgeSprites(string iconKey, Func<AllyCardController, Image> badgeOf)
        {
            this.iconKey = iconKey;
            this.badgeOf = badgeOf;
        }

        public int Count => swaps.Count;

        // Every frame with the cards: a read per card, a change only for a new card.
        public void Update(List<AllyCardController> cards, bool enabled)
        {
            if (!enabled)
            {
                Restore();
                return;
            }
            if (!icon)
            {
                Texture2D texture = ObjectIcons.Texture(iconKey);
                if (!texture) return;
                icon = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                icon.name = "SevenUI_" + iconKey;
            }
            foreach (AllyCardController card in cards)
            {
                Image badge = card ? badgeOf(card) : null;
                if (!badge || badge.sprite == icon) continue;
                swaps[badge] = new Original { Sprite = badge.sprite, Color = badge.color, PreserveAspect = badge.preserveAspect };
                badge.sprite = icon;
                badge.color = Color.white;
                badge.preserveAspect = true;
            }
            foreach (Image image in swaps.Keys)
            {
                if (!image) gone.Add(image);
            }
            foreach (Image image in gone)
            {
                swaps.Remove(image);
            }
            gone.Clear();
        }

        public void Restore()
        {
            foreach (KeyValuePair<Image, Original> pair in swaps)
            {
                if (pair.Key && pair.Key.sprite == icon)
                {
                    pair.Key.sprite = pair.Value.Sprite;
                    pair.Key.color = pair.Value.Color;
                    pair.Key.preserveAspect = pair.Value.PreserveAspect;
                }
            }
            swaps.Clear();
        }
    }
}
