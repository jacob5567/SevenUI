using RoR2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SevenUI.PickerPanel;
using static SevenUI.PickerUi;

namespace SevenUI
{
    // Sizes a picker panel and places its parts, whether cards or a grid of slots, from the texts as measured in their
    // current font.
    internal sealed class PickerLayout
    {
        private readonly PickerPanel owner;
        private readonly PickerUi ui;
        private readonly PickerCards cards;
        private readonly PickerGrid pickerGrid;
        private readonly PickerSlots slots;

        // What the tallest-details measurement was made from. Hovering changes none of it, so hovers reuse the result.
        private object measuredOptions;
        private int measuredCount = -1;
        private float measuredTextWidth;
        private TMP_FontAsset measuredFont;
        private bool measuredFull;
        private int measuredVersion = -1;
        private float tallestDetails;
        private readonly PickerExchange exchange;
        private readonly PickerRecipe recipe;

        public PickerLayout(PickerPanel owner, PickerUi ui, PickerCards cards, PickerGrid pickerGrid, PickerSlots slots,
            PickerExchange exchange, PickerRecipe recipe)
        {
            this.exchange = exchange;
            this.recipe = recipe;
            this.owner = owner;
            this.ui = ui;
            this.cards = cards;
            this.pickerGrid = pickerGrid;
            this.slots = slots;
        }

        // The tallest description plus stats over all options, measured again only when the options, the text width, the
        // font or the short/full setting change. Measuring is costly and Command has 100+ options.
        private float TallestDetails(float textWidth)
        {
            var buttons = owner.Buttons;
            TMP_FontAsset font = slots.DetailsDescription.font;
            bool full = ui.FullDescriptions;
            if (owner.ShownOptions == measuredOptions && buttons.Count == measuredCount && textWidth == measuredTextWidth
                && font == measuredFont && full == measuredFull && owner.DescriptionsVersion == measuredVersion)
            {
                return tallestDetails;
            }
            float tallest = 0f;
            foreach (PickerButton slot in buttons)
            {
                float description = slots.DetailsDescription.GetPreferredValues(slot.ShownDescription, textWidth, 0f).y;
                slots.DetailsStats.Set(slot.Parts);
                tallest = Mathf.Max(tallest, description + slots.DetailsStats.Layout(0f, 0f, textWidth));
            }
            measuredOptions = owner.ShownOptions;
            measuredCount = buttons.Count;
            measuredTextWidth = textWidth;
            measuredFont = font;
            measuredFull = full;
            measuredVersion = owner.DescriptionsVersion;
            tallestDetails = tallest;
            return tallest;
        }

        // Sizes the panel and places its parts, from the texts as measured in their current font.
        public void Layout()
        {
            if (!owner.Styled) return;
            var buttons = owner.Buttons;
            RectTransform mainPanel = owner.MainPanel;
            var title = ui.Title;
            int columns = pickerGrid.Columns;
            int count = buttons.Count;
            float titleHeight = title ? title.GetPreferredValues("A").y : 0f;
            PickerSource source = ui.Source;
            GridLayoutGroup grid = source.Grid;
            Vector2 size;
            // How far above the screen's middle the panel's top sits.
            float top;
            if (owner.Empty)
            {
                // A fixed panel (the CHEF's) keeps its size with nothing to offer, as the game's window does.
                Vector2 fixedSize = source.FixedSize;
                bool fixedPanel = fixedSize != Vector2.zero;
                float width = fixedPanel ? fixedSize.x : MinPanelWidth;
                float textWidth = width - 2f * PaddingX;
                slots.Strip.sizeDelta = new Vector2(0f, StripHeight);
                if (title)
                {
                    TopLeft(title.rectTransform, PaddingX, (StripHeight - titleHeight) / 2f, textWidth, titleHeight);
                }
                TMP_Text message = owner.EmptyMessage;
                float y = StripHeight + PartGap;
                float messageHeight = message.GetPreferredValues(message.text, textWidth, 0f).y;
                TopLeft(message.rectTransform, PaddingX, y, textWidth, messageHeight);
                // The CHEF's slots are hidden with nothing to craft, but RecipeHelper finds the dialog's window as the
                // image around them, so they lie inside the panel, where the cards would be.
                if (source is CraftingSource crafting)
                {
                    TopLeft(crafting.Crafting.ingredientContainer, PaddingX, y, textWidth, PickerRecipe.CardHeight);
                }
                size = fixedPanel ? fixedSize : new Vector2(width, y + messageHeight + PaddingBottom);
                top = size.y / 2f;
            }
            else if (owner.Cards)
            {
                float cardWidth = cards.FitCards(count);
                float textWidth = cardWidth - 2f * CardPadding;
                float nameHeight = 0f;
                float descriptionHeight = 0f;
                foreach (PickerButton card in buttons)
                {
                    nameHeight = Mathf.Max(nameHeight, Measure(card.Name, textWidth));
                    descriptionHeight = Mathf.Max(descriptionHeight, Measure(card.Description, textWidth));
                }
                float y = CardBandHeight + CardPartGap;
                float statsTop = y + nameHeight + CardPartGap + descriptionHeight;
                float statsHeight = 0f;
                foreach (PickerButton card in buttons)
                {
                    TopLeft(card.Name.rectTransform, CardPadding, y, textWidth, nameHeight);
                    TopLeft(card.Description.rectTransform, CardPadding, y + nameHeight + CardPartGap, textWidth, descriptionHeight);
                    statsHeight = Mathf.Max(statsHeight, card.Stats.Layout(CardPadding, statsTop, textWidth));
                }
                float cardHeight = statsTop + statsHeight + CardPadding;
                float width = count * cardWidth + (count - 1) * CardGap;
                grid.cellSize = new Vector2(cardWidth, cardHeight);
                source.PlaceContent(0f, titleHeight + CardGap, width, cardHeight, cardHeight);
                float panelHeight = titleHeight + CardGap + cardHeight;
                if (title)
                {
                    TopLeft(title.rectTransform, 0f, 0f, width, titleHeight);
                }
                size = new Vector2(width, panelHeight);
                top = size.y / 2f;
            }
            else
            {
                int rows = (count + columns - 1) / columns;
                float slotSize = source.GridSlotSize;
                float slotGap = source.GridSlotGap;
                float gridPadding = source.GridPadding;
                // A capped grid is as wide as its full rows, so a short row starts at the left of the others, and sits
                // centered in the panel.
                int fullColumns = source.ColumnCap > 0 ? Mathf.Max(columns, Mathf.Min(source.MaxColumnCount, source.ColumnCap)) : columns;
                float gridWidth = fullColumns * slotSize + (fullColumns - 1) * slotGap + 2f * gridPadding;
                float gridHeight = rows * slotSize + (rows - 1) * slotGap + 2f * gridPadding;
                // A scrapper's panel is as wide as its exchange strip needs for its widest option.
                float width = Mathf.Max(Mathf.Max(source.MinWidth, gridWidth + 2f * PaddingX), exchange.NeededWidth());
                float textWidth = width - 2f * PaddingX;
                slots.Strip.sizeDelta = new Vector2(0f, StripHeight);
                if (title)
                {
                    TopLeft(title.rectTransform, PaddingX, (StripHeight - titleHeight) / 2f, textWidth, titleHeight);
                }
                grid.cellSize = new Vector2(slotSize, slotSize);
                float y = StripHeight + PartGap;
                // The CHEF's recipe cards between the header and the grid, and the game's line for what the dialog does
                // at the header's right.
                bool crafts = recipe != null && recipe.Shown;
                if (crafts)
                {
                    float contextHeight = recipe.ContextText.GetPreferredValues("A").y;
                    recipe.PlaceContext(PaddingX, (StripHeight - contextHeight) / 2f, textWidth, contextHeight);
                    recipe.Place(PaddingX, y, textWidth);
                    y += PickerRecipe.CardHeight + PartGap;
                }
                // A scroll view shows no more than so many rows; the rest scrolls.
                float shownHeight = Mathf.Min(gridHeight, source.MaxContentHeight);
                source.PlaceContent((width - gridWidth) / 2f, y, gridWidth, shownHeight, gridHeight);
                y += shownHeight + PartGap;
                // A scrapper's option names itself in the exchange strip instead.
                bool trades = exchange.Strip;
                float nameHeight = trades ? -NameGap : slots.DetailsName.GetPreferredValues("A").y;
                // The panel fits the hovered item's details. Its top stays where it would be for the tallest item's,
                // centered on the screen, so the grid keeps its place and only the bottom moves as the item changes.
                float detailsHeight = TallestDetails(textWidth);
                int detailsIndex = slots.DetailsIndex;
                bool featured = detailsIndex == PickerSlots.FeaturedIndex;
                ItemStatsText.Parts shown = featured ? slots.FeaturedParts
                    : detailsIndex >= 0 && detailsIndex < count ? buttons[detailsIndex].Parts : new ItemStatsText.Parts();
                slots.DetailsStats.Set(shown);
                string shownText = featured ? slots.FeaturedDescription
                    : detailsIndex >= 0 && detailsIndex < count ? buttons[detailsIndex].ShownDescription : "";
                float shownDescription = slots.DetailsDescription.GetPreferredValues(shownText, textWidth, 0f).y;
                // A fixed panel (the CHEF's) keeps its footer at the bottom, and the details sit just above it, with the
                // space left over between them and the grid. Their top is where the tallest item's would start, so the
                // line over them stays put as the hovered item changes.
                Vector2 fixedSize = source.FixedSize;
                bool fixedPanel = crafts && fixedSize != Vector2.zero;
                float footer = fixedSize.y - PaddingBottom - CancelHeight;
                if (fixedPanel)
                {
                    float shownBlock = shownDescription + slots.DetailsStats.Layout(0f, 0f, textWidth);
                    float block = HudUnits.DividerHeight + DetailsGap + nameHeight + NameGap + Mathf.Max(detailsHeight, shownBlock);
                    y = Mathf.Max(y, footer - PartGap - block);
                }
                TopLeft(slots.Divider, PaddingX, y, textWidth, HudUnits.DividerHeight);
                y += HudUnits.DividerHeight + DetailsGap;
                TopLeft(slots.DetailsName.rectTransform, PaddingX, y, textWidth, nameHeight);
                y += nameHeight + NameGap;
                TopLeft(slots.DetailsDescription.rectTransform, PaddingX, y, textWidth, shownDescription);
                float shownStats = slots.DetailsStats.Layout(PaddingX, y + shownDescription, textWidth);
                // A scrapper's exchange strip across the bottom, edge to edge, ending the panel.
                float detailsBottom = y + shownDescription + shownStats;
                if (crafts)
                {
                    // Cancel and Confirm in a footer at the panel's bottom right; a fixed panel keeps its size and
                    // sits centered, with the footer at its bottom.
                    if (!fixedPanel)
                    {
                        footer = detailsBottom + PartGap;
                    }
                    recipe.PlaceConfirm(footer, width);
                    size = fixedPanel ? fixedSize : new Vector2(width, footer + CancelHeight + PaddingBottom);
                    top = fixedPanel ? fixedSize.y / 2f : (y + detailsHeight + PartGap + CancelHeight + PaddingBottom) / 2f;
                }
                else if (trades)
                {
                    exchange.Place(detailsBottom + PartGap, width);
                    size = new Vector2(width, detailsBottom + PartGap + PickerExchange.Height);
                    top = (y + detailsHeight + PartGap + PickerExchange.Height) / 2f;
                }
                else
                {
                    size = new Vector2(width, detailsBottom + PaddingBottom);
                    top = (y + detailsHeight + PaddingBottom) / 2f;
                }
            }
            SetPanel(mainPanel, size, top);
        }

        private static void SetPanel(RectTransform mainPanel, Vector2 size, float top)
        {
            mainPanel.anchorMin = mainPanel.anchorMax = new Vector2(0.5f, 0.5f);
            mainPanel.pivot = new Vector2(0.5f, 1f);
            mainPanel.anchoredPosition = new Vector2(0f, top);
            mainPanel.sizeDelta = size;
        }
    }
}
