using System.Collections.Generic;
using System.Text;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Shows SevenUI's object icons (ObjectIcons) on Drifter's bag card in place of the game's shared icons. The card
    // (BaggedCardController) sets its portrait's texture when what it shows changes, from the carried object's
    // SpecialObjectAttributes or its body; this puts the object's icon back each frame the game has changed it.
    // Creatures keep their portraits.
    internal sealed class BagIconsStyler : IStyler
    {
        private readonly Transform root;
        private readonly List<BaggedCardController> found = new List<BaggedCardController>();
        private readonly List<BaggedCardController> cards = new List<BaggedCardController>();
        // Per card, the object it last showed and that object's icon (null to keep the game's), so the name is read
        // only when the carried object changes.
        private readonly Dictionary<BaggedCardController, (GameObject Source, Texture2D Icon)> shown =
            new Dictionary<BaggedCardController, (GameObject, Texture2D)>();
        private int swapped;

        public BagIconsStyler(Transform root)
        {
            this.root = root;
        }

        public bool Enabled => SevenUIPlugin.Settings.FlatPanels.Value && SevenUIPlugin.Settings.DrifterBagIcons.Value;

        public void Apply()
        {
            root.GetComponentsInChildren(true, found);
            foreach (BaggedCardController card in found)
            {
                if (!cards.Contains(card))
                {
                    cards.Add(card);
                }
            }
            found.Clear();
            // Now, in the frame the card appeared, so the game's icon is never drawn.
            Update();
        }

        public void Restore()
        {
            foreach (BaggedCardController card in cards)
            {
                // The game sets its own icon again (and the name and health bar, which are unchanged).
                if (card) card.ForceUpdate();
            }
            cards.Clear();
            shown.Clear();
        }

        public void Update()
        {
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                BaggedCardController card = cards[i];
                if (!card)
                {
                    cards.RemoveAt(i);
                    shown.Remove(card);
                    continue;
                }
                Texture2D icon = IconFor(card);
                RawImage portrait = card.portraitIconImage;
                if (!icon || !portrait || portrait.texture == icon) continue;
                portrait.texture = icon;
                portrait.enabled = true;
                swapped++;
            }
        }

        // The object the card shows, chosen as BaggedCardController.InfoOverride does.
        private Texture2D IconFor(BaggedCardController card)
        {
            GameObject source = null;
            if (card.sourcePassengerAttributes && (!card.sourceBody || card.sourcePassengerAttributes.overrideBody))
            {
                source = card.sourcePassengerAttributes.gameObject;
            }
            else if (card.sourceBody)
            {
                source = card.sourceBody.gameObject;
            }
            if (shown.TryGetValue(card, out (GameObject Source, Texture2D Icon) last) && last.Source == source) return last.Icon;
            Texture2D icon = ObjectIcons.Texture(ObjectIcons.KeyFor(source));
            shown[card] = (source, icon);
            if (SevenUIPlugin.Settings.DebugLogging.Value && source)
            {
                SevenUIPlugin.Log.LogInfo($"Bag icon: {source.name} -> {(icon ? icon.name : "game's icon")}");
            }
            return icon;
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  bag icons: cards={cards.Count} swaps={swapped}");
            foreach (KeyValuePair<BaggedCardController, (GameObject Source, Texture2D Icon)> pair in shown)
            {
                if (!pair.Key) continue;
                output.AppendLine($"    {(pair.Value.Source ? pair.Value.Source.name : "nothing")}: " +
                                  $"{(pair.Value.Icon ? pair.Value.Icon.name : "game's icon")}");
            }
        }
    }
}
