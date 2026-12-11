using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // The mod's look for one item icon: a dark slot with a strip in the item's tier color along the bottom, the stack
    // count as text, and the icon's painted rim in SevenUI's shade (IconRims). The game reuses icons for other items as
    // the inventory changes, and loads each picture late (AsyncRawImage), so it follows the icon's item, count and
    // picture rather than setting them once.
    internal sealed class ItemSlot : MonoBehaviour
    {
        public ItemIcon Icon;
        public Image TierStrip;
        public TMP_Text Count;

        private ItemIndex shownItem = ItemIndex.None;
        private int shownCount = -1;
        private Color tierShade;
        private bool hasTier;
        // The game's picture last seen on the icon, and SevenUI's recolored copy of it while shown.
        private Texture gamePicture;
        private Texture rimPicture;
        private bool rimsShown;

        public int ShownCount => shownCount;

        private void LateUpdate()
        {
            if (!Icon) return;
            if (Icon.itemIndex != shownItem)
            {
                shownItem = Icon.itemIndex;
                ItemDef item = ItemCatalog.GetItemDef(shownItem);
                ItemTierDef tier = item ? ItemTierCatalog.GetItemTierDef(item.tier) : null;
                TierStrip.enabled = tier;
                hasTier = tier;
                if (tier)
                {
                    tierShade = GameColors.ToCanvas(ColorCatalog.GetColor(tier.colorIndex));
                    TierStrip.color = tierShade;
                }
                gamePicture = null;
            }
            UpdateRim(SevenUIPlugin.Settings.IconRimShades.Value);
            // The game shows a count only for stacks of two or more.
            if (Count && Icon.itemCount != shownCount)
            {
                shownCount = Icon.itemCount;
                Count.text = shownCount > 1 ? shownCount.ToString() : "";
            }
        }

        // A read and a comparison when nothing changed; a new picture from the game is recolored once (cached).
        private void UpdateRim(bool wanted)
        {
            RawImage image = Icon.image;
            if (!image) return;
            Texture current = image.texture;
            if (rimPicture && current == rimPicture)
            {
                if (wanted) return;
                image.texture = gamePicture;
                rimPicture = null;
                rimsShown = false;
                return;
            }
            if (current == gamePicture && wanted == rimsShown) return;
            gamePicture = current;
            rimsShown = wanted;
            rimPicture = wanted && hasTier ? IconRims.Recolored(current, tierShade) : null;
            if (rimPicture)
            {
                image.texture = rimPicture;
            }
        }

        private void OnDestroy()
        {
            if (Icon && Icon.image && rimPicture && Icon.image.texture == rimPicture)
            {
                Icon.image.texture = gamePicture;
            }
        }
    }
}
