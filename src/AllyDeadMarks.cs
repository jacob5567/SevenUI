using System.Collections.Generic;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // SevenUI's red X over a dead ally's portrait on the ally cards, in place of the game's. The mark is the card's
    // HealthBar.deadImage, which the game only turns on and off, so its sprite is swapped once per card and drawn untinted
    // (the X carries its own red and dark edge); the game's sprite and red tint are put back when turned off.
    internal sealed class AllyDeadMarks
    {
        private const string MarkIcon = "dead_mark";

        private struct Original
        {
            public Sprite Sprite;
            public Color Color;
        }

        private readonly Dictionary<Image, Original> swaps = new Dictionary<Image, Original>();
        private readonly List<Image> gone = new List<Image>();
        private Sprite mark;

        public int Count => swaps.Count;

        // Every frame with the cards: a read per card, a change only for a new card.
        public void Update(List<AllyCardController> cards, bool enabled)
        {
            if (!enabled)
            {
                Restore();
                return;
            }
            if (!mark)
            {
                Texture2D texture = ObjectIcons.Texture(MarkIcon);
                if (!texture) return;
                mark = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                mark.name = "SevenUI_" + MarkIcon;
            }
            foreach (AllyCardController card in cards)
            {
                Image dead = card && card.healthBar ? card.healthBar.deadImage : null;
                if (!dead || dead.sprite == mark) continue;
                swaps[dead] = new Original { Sprite = dead.sprite, Color = dead.color };
                dead.sprite = mark;
                dead.color = Color.white;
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
                if (pair.Key && pair.Key.sprite == mark)
                {
                    pair.Key.sprite = pair.Value.Sprite;
                    pair.Key.color = pair.Value.Color;
                }
            }
            swaps.Clear();
        }
    }
}
