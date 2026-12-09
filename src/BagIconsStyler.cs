using System.Collections.Generic;
using System.Text;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Shows SevenUI's object icons (ObjectIcons) on Drifter's bag card in place of the game's shared icons. The card
    // (BaggedCardController) sets its portrait's texture from the carried object's SpecialObjectAttributes or its body,
    // and for an object, every frame: it has no master, so AllyCardController.ShouldWeUpdate compares its cached name ""
    // with GetBestMasterName(null), "Null Master", and refreshes in each LateUpdate. So the icon is put back just
    // before the canvases draw (Canvas.willRenderCanvases), after every LateUpdate. Creatures keep their portraits.
    internal sealed class BagIconsStyler : IStyler
    {
        private readonly Transform root;
        private readonly List<BaggedCardController> found = new List<BaggedCardController>();
        private readonly List<BaggedCardController> cards = new List<BaggedCardController>();
        // Per card, the object it last showed and that object's icon (null to keep the game's), so the name is read
        // only when the carried object changes.
        private readonly Dictionary<BaggedCardController, (GameObject Source, Texture2D Icon)> shown =
            new Dictionary<BaggedCardController, (GameObject, Texture2D)>();
        private bool subscribed;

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
            if (!subscribed)
            {
                Canvas.willRenderCanvases += ShowIcons;
                subscribed = true;
            }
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
            Detach();
        }

        // Every frame while on; the icons are put on the cards in ShowIcons.
        public void Update()
        {
        }

        // Unsubscribes from the canvases; called when the HUD goes, as the event outlives it.
        public void Detach()
        {
            if (!subscribed) return;
            Canvas.willRenderCanvases -= ShowIcons;
            subscribed = false;
        }

        private void ShowIcons()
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
            // The game's own portrait, as the card shows it (BaggedCardController.InfoOverride): the question mark for a
            // body without one, which gets SevenUI's.
            Texture game = source && source == (card.sourcePassengerAttributes ? card.sourcePassengerAttributes.gameObject : null)
                ? card.sourcePassengerAttributes.portraitIcon
                : card.sourceBody ? card.sourceBody.portraitIcon : null;
            if (!icon && ObjectIcons.IsGameQuestionMark(game)) icon = ObjectIcons.Texture(ObjectIcons.QuestionMarkIcon);
            shown[card] = (source, icon);
            if (SevenUIPlugin.Settings.DebugLogging.Value && source)
            {
                SevenUIPlugin.Log.LogInfo($"Bag icon: {source.name} -> {(icon ? icon.name : "game's icon")}");
            }
            return icon;
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  bag icons: cards={cards.Count}");
            foreach (KeyValuePair<BaggedCardController, (GameObject Source, Texture2D Icon)> pair in shown)
            {
                if (!pair.Key) continue;
                output.AppendLine($"    {(pair.Value.Source ? pair.Value.Source.name : "nothing")}: " +
                                  $"{(pair.Value.Icon ? pair.Value.Icon.name : "game's icon")}");
            }
        }
    }
}
