using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SevenUI.PickerPanel;
using static SevenUI.PickerUi;

namespace SevenUI
{
    // The CHEF dialog's recipe row and Confirm (L1 design E, Jacob's pick, 2026-11-25): the two ingredient slots and the
    // result as cards in a row, "first + second → result", under the header strip. A filled card shows its item on a
    // band with the tier's color along its foot, its name in that color and "Uses 1 of your 2" under it; the result's
    // shows how many the craft makes ("×1"). An empty card is an outline saying "First item", "Second item" or "Result".
    // The ingredient cards are the game's own slot buttons, so clicking one empties it as before; the result card is the
    // mod's. Confirm is the game's button in the panel's footer, outlined in the accent while it can be pressed.
    internal sealed class PickerRecipe
    {
        public const string RowName = "SevenUIPickerRecipe";
        public const string CardName = "SevenUIRecipeCard";
        public const string ContextName = "SevenUIPickerContext";
        // The design canvas's sizes: 150px cards 8px from the plus and arrow between them (22px wide), an 84px band with
        // the icon at 64px, 8px of text padding, the name at 15px and the line under it at 12px; the footer's buttons
        // 8px apart.
        internal const float CardHeight = 150f * PickerPanel.Canvas;
        internal const float BandHeight = 84f * PickerPanel.Canvas;
        internal const float IconSize = 64f * PickerPanel.Canvas;
        internal const float GlyphWidth = 22f * PickerPanel.Canvas;
        internal const float GlyphGap = 8f * PickerPanel.Canvas;
        internal const float TextPadding = 8f * PickerPanel.Canvas;
        internal const float CardNameSize = 15f * PickerPanel.Canvas;
        internal const float SubSize = 12f * PickerPanel.Canvas;
        internal const float PlusSize = 22f * PickerPanel.Canvas;
        internal const float ArrowSize = 22f * PickerPanel.Canvas;
        internal const float ButtonGap = 8f * PickerPanel.Canvas;
        internal const float ContextSize = 13f * PickerPanel.Canvas;
        private const string PlusText = "+";
        private const string UsesText = "Uses {0} of your {1}";
        private const string AmountText = "×{0}";
        private static readonly string[] EmptyTexts = { "First item", "Second item" };
        private const string ResultText = "Result";

        // One card: an ingredient slot (the game's button) or the result (the mod's).
        internal sealed class Card
        {
            public PickerButton Button;
            public RectTransform Root;
            public Image Face;
            public RectTransform Band;
            public RectTransform Icon;
            public Image ResultIcon;
            public Image TierStrip;
            public TMP_Text Name;
            public TMP_Text Sub;
            public TMP_Text Empty;
            public PixelOutline EmptyOutline;
            public PickupIndex Shown = PickupIndex.none;
            public int ShownUses = -1;
            public int ShownHeld = -1;
            public int ShownAmount = -1;
            public bool Filled;
        }

        private readonly PickerPanel owner;
        private readonly PickerUi ui;
        private readonly CraftingSource source;
        private readonly List<Card> slots = new List<Card>();
        private Card result;
        private RectTransform row;
        private TMP_Text plus;
        private RectTransform arrow;
        private TMP_Text context;
        private PickerButton confirm;
        private TMP_Text confirmLabel;
        private bool shownConfirmable;

        public PickerRecipe(PickerPanel owner, PickerUi ui, CraftingSource source)
        {
            this.owner = owner;
            this.ui = ui;
            this.source = source;
        }

        public bool Shown => row;

        public IReadOnlyList<Card> Slots => slots;

        public Card Result => result;

        public PickerButton Confirm => confirm;

        public TMP_Text ContextText => context;

        public void Clear()
        {
            slots.Clear();
            result = null;
            row = null;
            plus = null;
            arrow = null;
            context = null;
            confirm = null;
            confirmLabel = null;
        }

        public void Add()
        {
            context = ui.AddText(ContextName, ui.Juice, ContextSize, Palette.HeaderSubtle);
            context.alignment = TextAlignmentOptions.TopRight;
            context.enableWordWrapping = false;
            context.text = CraftingSource.Context;
            row = owner.NewObject(RowName, ui.Juice);
            RectTransform container = source.Crafting.ingredientContainer;
            ui.Recorder.Disable(container.GetComponent<Image>());
            List<MPButton> buttons = source.SlotButtons();
            for (int i = 0; i < buttons.Count; i++)
            {
                slots.Add(StyleSlot(buttons[i], i < EmptyTexts.Length ? EmptyTexts[i] : ""));
            }
            plus = ui.AddText("Plus", row, PlusSize, Palette.HeaderText);
            plus.alignment = TextAlignmentOptions.Center;
            plus.text = PlusText;
            arrow = ui.NewImage("Arrow", row, Palette.HeaderText);
            arrow.GetComponent<Image>().sprite = FlatIcons.Arrow;
            arrow.GetComponent<Image>().preserveAspect = true;
            result = NewResult();
            StyleConfirm();
        }

        // The game's slot button as a card: its face the card's, its icon on the band, the mod's texts and outlines over
        // it. Its own outlines and count give way as on the grid's slots.
        private Card StyleSlot(MPButton button, string empty)
        {
            PickerButton styled = ui.StyleButton(button, null, Palette.RecipeCard);
            PickerScroll.HideSelection(ui.Recorder, button);
            ui.Recorder.RecordRect((RectTransform)button.transform);
            Card card = new Card { Button = styled, Root = (RectTransform)button.transform, Face = button.image, Icon = styled.Icon };
            RectTransform back = owner.NewObject(CardName, button.transform);
            back.SetAsFirstSibling();
            Stretch(back);
            AddParts(card, back, empty);
            RectTransform front = owner.NewObject(CardName + "Front", button.transform);
            Stretch(front);
            styled.Outline = ui.AddOutline(front);
            card.EmptyOutline = ui.AddOutline(front, Palette.Divider, RestOutlineEdge);
            return card;
        }

        private Card NewResult()
        {
            RectTransform root = ui.NewImage(CardName + "Result", row, Palette.RecipeCard);
            Card card = new Card { Root = root, Face = root.GetComponent<Image>() };
            AddParts(card, root, ResultText);
            RectTransform icon = ui.NewImage("Icon", card.Band, Color.white);
            card.ResultIcon = icon.GetComponent<Image>();
            card.ResultIcon.preserveAspect = true;
            card.Icon = icon;
            card.EmptyOutline = ui.AddOutline(root, Palette.Divider, RestOutlineEdge);
            return card;
        }

        // The band across the card's top with the tier's strip along its foot, the name and the line under it, and the
        // empty card's label.
        private void AddParts(Card card, RectTransform holder, string empty)
        {
            card.Band = ui.NewImage("Band", holder, Palette.ItemSlot);
            AcrossTop(card.Band, BandHeight);
            RectTransform strip = ui.NewImage("TierStrip", card.Band, Palette.Text);
            strip.anchorMin = Vector2.zero;
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.sizeDelta = new Vector2(0f, TierStripHeight);
            card.TierStrip = strip.GetComponent<Image>();
            card.Name = ui.AddText("Name", holder, CardNameSize, Palette.Text);
            card.Name.fontStyle = FontStyles.Bold;
            card.Name.enableWordWrapping = false;
            card.Name.overflowMode = TextOverflowModes.Ellipsis;
            card.Sub = ui.AddText("Sub", holder, SubSize, Palette.HeaderSubtle);
            card.Sub.enableWordWrapping = false;
            card.Empty = ui.AddText("Empty", holder, DescriptionSize, Palette.HeaderSubtle);
            card.Empty.alignment = TextAlignmentOptions.Center;
            card.Empty.text = empty;
            Stretch(card.Empty.rectTransform);
        }

        // The game's Confirm as the footer's button: a faint face, an outline in the accent while it can be pressed and
        // in the divider's grey while not, and 13px text.
        private void StyleConfirm()
        {
            MPButton button = source.Crafting.confirmButton;
            confirm = ui.StyleButton(button, null, Palette.GhostButton);
            ui.Recorder.RecordRect((RectTransform)button.transform);
            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                ui.Recorder.Record(text);
                text.enableAutoSizing = false;
                text.enableWordWrapping = false;
                text.fontSize = CancelTextSize;
                text.fontStyle = FontStyles.Normal;
                text.characterSpacing = 0f;
                text.margin = Vector4.zero;
                text.alignment = TextAlignmentOptions.Center;
                if (!confirmLabel)
                {
                    confirmLabel = text;
                }
            }
            RectTransform outlines = owner.NewObject("SevenUIPickerConfirm", button.transform);
            Stretch(outlines);
            confirm.RestOutline = ui.AddOutline(outlines, Palette.Divider, RestOutlineEdge);
            confirm.RestOutline.enabled = true;
            confirm.Outline = ui.AddOutline(outlines, Palette.Accent, OutlineEdge);
            shownConfirmable = !button.interactable;
        }

        // The header strip's right: the game's line for what the dialog does.
        public void PlaceContext(float x, float y, float width, float height)
        {
            if (context)
            {
                TopLeft(context.rectTransform, x, y, width, height);
            }
        }

        // The row at x, y from the content's top left, this wide: three cards with the plus and the arrow between them.
        public void Place(float x, float y, float width)
        {
            if (!row) return;
            float cardWidth = Mathf.Max(0f, (width - 2f * (GlyphWidth + 2f * GlyphGap)) / 3f);
            TopLeft(row, x, y, width, CardHeight);
            TopLeft(source.Crafting.ingredientContainer, x, y, width, CardHeight);
            float left = 0f;
            for (int i = 0; i < slots.Count && i < 2; i++)
            {
                TopLeft(slots[i].Root, left, 0f, cardWidth, CardHeight);
                PlaceParts(slots[i], cardWidth);
                left += cardWidth + GlyphGap;
                if (i == 0)
                {
                    TopLeft(plus.rectTransform, left, 0f, GlyphWidth, CardHeight);
                    left += GlyphWidth + GlyphGap;
                }
            }
            TopLeft(arrow, left, (CardHeight - ArrowSize) / 2f, GlyphWidth, ArrowSize);
            left += GlyphWidth + GlyphGap;
            TopLeft(result.Root, left, 0f, cardWidth, CardHeight);
            PlaceParts(result, cardWidth);
        }

        private static void PlaceParts(Card card, float width)
        {
            if (card.Icon)
            {
                // Centered on the band above its tier strip; the slot's icon is the button's child, the result's the band's.
                if (card.Icon.parent == card.Band)
                {
                    card.Icon.anchorMin = card.Icon.anchorMax = new Vector2(0.5f, 1f);
                    card.Icon.pivot = new Vector2(0.5f, 0.5f);
                    card.Icon.anchoredPosition = new Vector2(0f, -(BandHeight - TierStripHeight) / 2f);
                    card.Icon.sizeDelta = new Vector2(IconSize, IconSize);
                }
                else
                {
                    TopLeft(card.Icon, (width - IconSize) / 2f, (BandHeight - TierStripHeight - IconSize) / 2f, IconSize, IconSize);
                }
            }
            float textWidth = width - 2f * TextPadding;
            float nameHeight = card.Name.GetPreferredValues("A").y;
            float subHeight = card.Sub.GetPreferredValues("A").y;
            float y = BandHeight + TextPadding;
            TopLeft(card.Name.rectTransform, TextPadding, y, textWidth, nameHeight);
            TopLeft(card.Sub.rectTransform, TextPadding, y + nameHeight, textWidth, subHeight);
        }

        // Confirm at the footer's right, at y from the content's top, in a panel this wide.
        public void PlaceConfirm(float y, float width)
        {
            if (confirm == null || !confirm.Button) return;
            TopLeft((RectTransform)confirm.Button.transform, width - PaddingX - CancelWidth, y, CancelWidth, CancelHeight);
        }

        // Each frame: what the slots and the result show, written again only when it changed, and the buttons' hover.
        public void Update(Inventory inventory)
        {
            if (!row) return;
            for (int i = 0; i < slots.Count; i++)
            {
                PickupIndex pickup = source.Ingredient(i);
                int uses = pickup != PickupIndex.none ? source.Uses(pickup) : 0;
                int held = Held(inventory, pickup);
                Card card = slots[i];
                if (pickup != card.Shown || uses != card.ShownUses || held != card.ShownHeld)
                {
                    card.ShownUses = uses;
                    card.ShownHeld = held;
                    Show(card, pickup, string.Format(UsesText, uses, held));
                }
                card.Button.Update(null);
            }
            source.TryGetResult(out PickupIndex made, out int amount);
            if (made != result.Shown || amount != result.ShownAmount)
            {
                result.ShownAmount = amount;
                Show(result, made, string.Format(AmountText, amount));
            }
            if (result.ResultIcon && result.Filled && !result.ResultIcon.sprite)
            {
                // The icon loads in the background the first time.
                result.ResultIcon.sprite = PickupIcons.Get(PickupCatalog.GetPickupDef(made));
            }
            UpdateConfirm();
        }

        // How many of the ingredient's item the player holds; equipment is one.
        private static int Held(Inventory inventory, PickupIndex pickup)
        {
            PickupDef def = PickupCatalog.GetPickupDef(pickup);
            if (def == null || !inventory) return 0;
            return def.itemIndex != ItemIndex.None ? inventory.GetItemCountPermanent(def.itemIndex) : 1;
        }

        private void Show(Card card, PickupIndex pickup, string sub)
        {
            card.Shown = pickup;
            PickupDef def = PickupCatalog.GetPickupDef(pickup);
            bool filled = def != null;
            card.Filled = filled;
            Color tier = filled ? GameColors.ToCanvas(def.baseColor) : Palette.Text;
            card.Face.color = filled ? Palette.RecipeCard : Color.clear;
            card.Band.gameObject.SetActive(filled);
            card.TierStrip.color = tier;
            card.Name.text = filled ? Language.GetString(def.nameToken) : "";
            card.Name.color = tier;
            card.Sub.text = filled ? sub : "";
            card.Empty.gameObject.SetActive(!filled);
            card.EmptyOutline.enabled = !filled;
            if (card.ResultIcon)
            {
                card.ResultIcon.sprite = filled ? PickupIcons.Get(def) : null;
                card.ResultIcon.enabled = filled;
            }
        }

        private void UpdateConfirm()
        {
            if (confirm == null || !confirm.Button) return;
            confirm.Update(null);
            bool confirmable = confirm.Button.interactable;
            if (confirmable == shownConfirmable) return;
            shownConfirmable = confirmable;
            confirm.RestOutline.color = confirmable ? Palette.Accent : Palette.Divider;
            if (confirmLabel)
            {
                confirmLabel.color = confirmable ? Palette.Text : Palette.HeaderSubtle;
            }
        }

        // The pickup the details should show instead of the hovered grid option: a filled card that is hovered, or else
        // the result once there is one and no grid option is hovered. Null for the grid's own.
        public PickupDef Featured(bool gridHovered)
        {
            if (!row) return null;
            foreach (Card card in slots)
            {
                if (card.Filled && card.Button.Hovered) return PickupCatalog.GetPickupDef(card.Shown);
            }
            if (gridHovered || !result.Filled) return null;
            return PickupCatalog.GetPickupDef(result.Shown);
        }

        // Whether the featured pickup is the result, which the craft gives, rather than an ingredient it uses up.
        public bool IsResult(PickupDef pickup) => result != null && result.Filled && pickup != null && pickup.pickupIndex == result.Shown;
    }
}
