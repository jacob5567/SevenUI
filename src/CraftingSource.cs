using System.Collections.Generic;
using System.Collections.ObjectModel;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // The Wandering CHEF's dialog (DLC3, MealPrepPickerPanel): a PickupPickerPanel of the items held, with a CraftingPanel
    // on it for the two ingredient slots, the result and Confirm. Its parts sit deeper than the other pickers': under the
    // content (MainPanel/Juice) are BGContainer, holding the recipe row (CraftingContainer), the scroll view of the items
    // (InventoryContainer/SettingsSubPanel/Scroll View) and Cancel with the legend (SubmenuContainer), and LabelContainer,
    // holding the title. While styled (L1 design E, Jacob's pick, 2026-11-25) those parts move up to the content, where
    // the shared picker code places them and hides the rest, and move back with the game's look. The recipe row becomes
    // PickerRecipe's cards; the items are a scrolling grid as in the scrappers.
    internal sealed class CraftingSource : PickerSource
    {
        private const string JuicePath = PickerPanel.MainPanelName + "/Juice";
        private const string LabelPath = "LabelContainer/" + PickerPanel.TitleName;
        private const string SubmenuPath = "BGContainer/SubmenuContainer";
        // The game's text for the dialog's purpose, shown at the header strip's right.
        private const string ContextToken = "MEALPREP_PANEL_CONTEXT";
        private const string NameToken = "MEALPREP_NAME";
        // The panel is the size of the game's window (BGContainer/BGMain, a square 870.4 units across in the panel's
        // own units, centered), so it covers what the game's did and RecipeHelper's sidebars beside it fit as they do
        // with the game's look (Jacob, 2026-12-01).
        internal const float WindowSize = 870.4f;
        // The items' slots are the small ones (PickerPanel.SmallSlotSize), as many to a row as fit the window, and as
        // many rows as fit between the cards and the details, which keep room for a long description with stats.
        private const float ItemSlotSize = PickerPanel.SmallSlotSize;
        private const float ItemSlotGap = PickerPanel.SmallSlotGap;
        private const float DetailsRoom = 150f * PickerPanel.Canvas;
        private const float Padding = PickerPanel.ScrollGridPadding;
        internal static readonly int Columns = Fit(WindowSize - 2f * PickerPanel.PaddingX - 2f * Padding);
        internal static readonly int ShownRows = Fit(-2f * Padding + WindowSize - PickerPanel.StripHeight - PickerRecipe.CardHeight - 3f * PickerPanel.PartGap
            - HudUnits.DividerHeight - PickerPanel.DetailsGap - DetailsRoom - PickerPanel.PartGap - PickerPanel.CancelHeight - PickerPanel.PaddingBottom);

        // How many slots fit in this length.
        private static int Fit(float length) => Mathf.Max(1, Mathf.FloorToInt((length + ItemSlotGap) / (ItemSlotSize + ItemSlotGap)));

        private readonly PickupPickerPanel panel;
        private readonly CraftingPanel crafting;
        private readonly PickerScroll scroll = new PickerScroll();
        private StyleRecorder recorder;
        private Transform scrollView;

        private CraftingSource(PickupPickerPanel panel, CraftingPanel crafting, RectTransform mainPanel, RectTransform juice)
        {
            this.panel = panel;
            this.crafting = crafting;
            MainPanel = mainPanel;
            Juice = juice;
            Transform viewport = panel.buttonContainer.parent;
            scrollView = viewport ? viewport.parent : null;
        }

        public static CraftingSource For(PickupPickerPanel panel)
        {
            if (!panel || !panel.buttonContainer || !panel.gridlayoutGroup) return null;
            CraftingPanel crafting = panel.GetComponent<CraftingPanel>();
            if (!crafting || !crafting.ingredientContainer || !crafting.confirmButton) return null;
            Transform mainPanel = panel.transform.Find(PickerPanel.MainPanelName);
            Transform juice = panel.transform.Find(JuicePath);
            if (!mainPanel || !juice || !juice.Find(LabelPath)) return null;
            return new CraftingSource(panel, crafting, (RectTransform)mainPanel, (RectTransform)juice);
        }

        public override Component Component => panel;

        public PickupPickerPanel Panel => panel;

        public CraftingPanel Crafting => crafting;

        public override GridLayoutGroup Grid => panel.gridlayoutGroup;

        public override RectTransform ButtonContainer => panel.buttonContainer;

        // The game's own count is for its smaller box; the grid's columns are the CHEF's (ColumnCap).
        public override int MaxColumnCount => Mathf.Max(panel.maxColumnCount, Columns);

        public override bool AutomaticNavigation => panel.automaticButtonNavigation;

        public override bool AlwaysGrid => true;

        public override int ColumnCap => Columns;

        public override float GridSlotSize => ItemSlotSize;

        public override float GridSlotGap => ItemSlotGap;

        public override float MaxContentHeight => ShownRows * ItemSlotSize + (ShownRows - 1) * ItemSlotGap + 2f * Padding;

        public override int GridPadding => PickerPanel.ScrollGridPadding;

        public override float MinWidth => WindowSize;

        public override Vector2 FixedSize => new Vector2(WindowSize, WindowSize);

        public override Transform ContentRoot => scrollView ? scrollView : ButtonContainer;

        public override Transform TitlePart => Juice.Find(LabelPath);

        // The ingredient slots' container and Confirm, moved up to the content in Prepare, stay shown, unless there is
        // nothing to craft with and the panel shows its message instead.
        public override bool Keeps(Transform part) =>
            panel.pickupOptions != null && panel.pickupOptions.Length > 0 &&
            (part == crafting.ingredientContainer || part == crafting.confirmButton.transform);

        // Cancel sits in the panel's footer, left of Confirm, instead of under the panel.
        public override Vector2 CancelShift => new Vector2(-(PickerPanel.PaddingX + PickerPanel.CancelWidth + PickerRecipe.ButtonGap),
            PickerPanel.LegendGap + PickerPanel.PaddingBottom + PickerPanel.CancelHeight);

        public override bool TryGetOptions(out object options, out int count, out ReadOnlyCollection<MPButton> elements)
        {
            PickupPickerController.Option[] items = panel.pickupOptions;
            options = items;
            elements = panel.buttonAllocator?.elements;
            count = items != null ? items.Length : 0;
            return items != null && elements != null && elements.Count >= items.Length;
        }

        // Each item put in a slot is used up by the craft, so its stats show for one less.
        public override PickerEntry Entry(int index) =>
            PickerEntry.ForPickup(PickupCatalog.GetPickupDef(panel.pickupOptions[index].pickup.pickupIndex), StackChange.Lose);

        public override void Prepare(StyleRecorder recorder)
        {
            this.recorder = recorder;
            LayoutRebuilder.ForceRebuildLayoutImmediate(MainPanel);
            // The content is a box of its own size in this prefab, where the other pickers' fills their panel; the
            // picker code places everything from the panel's corners, so it fills the panel while styled.
            string before = $"anchors {Juice.anchorMin}-{Juice.anchorMax}, offsets {Juice.offsetMin}-{Juice.offsetMax}, panel {MainPanel.rect}";
            recorder.RecordRect(Juice);
            PickerPanel.Stretch(Juice);
            Transform submenu = Juice.Find(SubmenuPath);
            Transform title = TitlePart;
            MoveUp(title);
            MoveUp(submenu ? submenu.Find(PickerPanel.CancelName) : null);
            MoveUp(submenu ? submenu.Find(PickerPanel.LegendName) : null);
            MoveUp(scrollView);
            MoveScrollbars();
            MoveUp(crafting.ingredientContainer);
            MoveUp(crafting.confirmButton.transform);
            // The game's inventory box, left empty by the scroll view's move and hidden with the art. RecipeHelper finds
            // the dialog's window as the image around both it and the slots, so it lies over the grid, inside the panel;
            // left under the stretched content it would be wider than the panel.
            if (crafting.inventoryContainer)
            {
                recorder.RecordRect(crafting.inventoryContainer);
                MoveUp(crafting.inventoryContainer);
            }
            Transform viewport = ButtonContainer.parent;
            foreach (Transform part in new[] { scrollView, viewport, (Transform)crafting.ingredientContainer })
            {
                if (!part) continue;
                recorder.RecordRect((RectTransform)part);
                recorder.Disable(part.GetComponent<LayoutGroup>());
                recorder.Disable(part.GetComponent<ContentSizeFitter>());
                recorder.Disable(part.GetComponent<LayoutElement>());
            }
            Transform cancel = Juice.Find(PickerPanel.CancelName);
            recorder.Disable(cancel ? cancel.GetComponent<ContentSizeFitter>() : null);
            recorder.Disable(cancel ? cancel.GetComponent<LayoutElement>() : null);
            recorder.Disable(crafting.confirmButton.GetComponent<LayoutElement>());
            StyleTitle(title ? title.GetComponent<TMP_Text>() : null);
            scroll.StyleScrollbars(recorder, scrollView);
            if (SevenUIPlugin.Settings.DebugLogging.Value)
            {
                SevenUIPlugin.Log.LogInfo($"CHEF dialog parts: title {Found(title)}, scroll view {Found(scrollView)}, buttons {Found(ButtonContainer)}, " +
                                          $"slots {Found(crafting.ingredientContainer)} ({crafting.slotCount}), confirm {Found(crafting.confirmButton.transform)}, " +
                                          $"cancel {Found(cancel)}, legend {Found(Juice.Find(PickerPanel.LegendName))}; content was {before}");
            }
        }

        // Moves a part of the dialog up to the content, where the picker code finds and places it, keeping its local
        // values; it goes back to its place with the game's look. The values recorded on it are put back first, while it
        // is still under the content, and are local, so they are right again once it is back.
        private void MoveUp(Transform part) => Move(part, Juice);

        private void Move(Transform part, Transform holder)
        {
            if (!part || !holder || part.parent == holder) return;
            Transform parent = part.parent;
            int index = part.GetSiblingIndex();
            recorder.OnRestore(() =>
            {
                if (part && parent)
                {
                    part.SetParent(parent, false);
                    part.SetSiblingIndex(index);
                }
            });
            part.SetParent(holder, false);
        }

        // The scroll bars hang beside the scroll view in this prefab (under SettingsSubPanel), not in it as in the
        // scrappers'; they go into it, where PickerScroll styles and places them.
        private void MoveScrollbars()
        {
            ScrollRect scroll = scrollView ? scrollView.GetComponent<ScrollRect>() : null;
            if (!scroll) return;
            foreach (Scrollbar bar in new[] { scroll.verticalScrollbar, scroll.horizontalScrollbar })
            {
                if (bar)
                {
                    Move(bar.transform, scrollView);
                }
            }
        }

        // The header strip names the CHEF, as the scrappers' name themselves; the game's "Let's get cooking!" and its
        // second line would run onto the cards. The game's own line for what the dialog does sits at the strip's right
        // (PickerRecipe).
        private void StyleTitle(TMP_Text title)
        {
            if (!title) return;
            recorder.RecordText(title);
            title.text = Language.GetString(NameToken);
        }

        public static string Context => Language.GetString(ContextToken);

        private static string Found(Transform part) => part ? $"'{part.name}'" + (part.gameObject.activeInHierarchy ? "" : " (off)") : "missing";

        // The content filling the panel; logged once when something set it back, with what it was set to.
        public override void KeepShown()
        {
            if (Juice.anchorMin == Vector2.zero && Juice.anchorMax == Vector2.one && Juice.offsetMin == Vector2.zero && Juice.offsetMax == Vector2.zero) return;
            if (!juiceDriftLogged && SevenUIPlugin.Settings.DebugLogging.Value)
            {
                juiceDriftLogged = true;
                SevenUIPlugin.Log.LogInfo($"CHEF dialog: content set back to anchors {Juice.anchorMin}-{Juice.anchorMax}, offsets {Juice.offsetMin}-{Juice.offsetMax}, " +
                                          $"pivot {Juice.pivot}, scale {Juice.localScale}; filling the panel again");
            }
            PickerPanel.Stretch(Juice);
        }

        private bool juiceDriftLogged;

        public override void Restored()
        {
            if (!MainPanel) return;
            // The game's UIJuice slides the content up from below as the dialog opens, so the place recorded in Prepare
            // was partway; the content goes to where the slide ends instead. Reads the juice's fields only.
            foreach (UIJuice juice in panel.GetComponentsInChildren<UIJuice>(true))
            {
                if (juice.panningRect == Juice)
                {
                    Juice.anchoredPosition = juice.transitionEndPosition;
                    Juice.sizeDelta = juice.transitionEndSize;
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(MainPanel);
        }

        // The scroll view is the content's own child here, placed straight in it.
        public override void PlaceContent(float x, float y, float width, float height, float contentHeight)
        {
            scroll.Place(ButtonContainer, null, x, y, width, height, contentHeight);
            if (crafting.inventoryContainer)
            {
                PickerUi.TopLeft(crafting.inventoryContainer, x, y, width, height);
            }
        }

        public override void HideSelection(MPButton button) => PickerScroll.HideSelection(recorder, button);

        // The slot buttons the game made for the ingredients, in slot order.
        public List<MPButton> SlotButtons()
        {
            List<MPButton> slots = new List<MPButton>();
            foreach (Transform child in crafting.ingredientContainer)
            {
                MPButton button = child.GetComponent<MPButton>();
                if (button && child.gameObject.activeSelf)
                {
                    slots.Add(button);
                }
            }
            return slots;
        }

        // What is in each slot, the result once both match a recipe and how many it makes, as the game's own panel reads
        // them (CraftingPanel.UpdateAllVisuals). Reads only: CraftingController's ConfirmSelection, SendToSlot, ClearSlot
        // and the rest change the craft.
        public PickupIndex Ingredient(int slot)
        {
            CraftingController controller = crafting.craftingController;
            PickupIndex[] ingredients = controller ? controller.ingredients : null;
            return ingredients != null && slot >= 0 && slot < ingredients.Length ? ingredients[slot] : PickupIndex.none;
        }

        public bool TryGetResult(out PickupIndex result, out int amount)
        {
            CraftingController controller = crafting.craftingController;
            CraftableCatalog.RecipeEntry recipe = controller && controller.ingredients != null && controller.AllSlotsFilled() ? controller.bestFitRecipe : null;
            result = recipe != null ? recipe.result : PickupIndex.none;
            amount = recipe != null ? recipe.amountToDrop : 0;
            return recipe != null;
        }

        // How many of the ingredient's slots hold it.
        public int Uses(PickupIndex pickup)
        {
            int uses = 0;
            for (int i = 0; i < crafting.slotCount; i++)
            {
                if (Ingredient(i) == pickup)
                {
                    uses++;
                }
            }
            return uses;
        }
    }
}
