using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SevenUI.Tests
{
    // The Wandering CHEF's dialog (L1 design E), opened at the Computational Exchange's own CHEF as the player would open
    // it (Jacob, 2026-11-24), not a spawned one: the recipe cards over the grid, Confirm and Cancel in the footer, the
    // cards filling as items go into the slots and the result showing once they match a recipe, and the game's look
    // back with its parts where they were. Confirm is never pressed: it would use up the items. Part of the pickers
    // suite.
    internal static class CraftingScenarios
    {
        private const float OpenTimeout = 5f;
        private const float SettleSeconds = 0.6f;
        private const float Tolerance = 1f;
        // In screen pixels, for the panel against the game's window: its size to rounding, its place to a few pixels, as
        // the game's content sits a little off the panel's center when it comes to rest.
        private const float ScreenTolerance = 2f;
        private const float PlaceTolerance = 8f;
        // The game's window in the dialog's prefab (MainPanel/Juice/BGContainer/BGMain).
        private const string GameWindow = "BGMain";
        private const string SevenUIPrefix = "SevenUI";
        // A recipe in the game's data (cdAlienHead): Death Mark and Infusion make an Alien Head. The result is read from
        // the game, so a changed recipe fails only on there being none.
        private static readonly ItemDef[] Ingredients = { RoR2Content.Items.DeathMark, RoR2Content.Items.Infusion };
        private static readonly int[] IngredientCounts = { 1, 2 };
        // Other items, so the grid has more than one row; and enough to scroll.
        private static readonly ItemDef[] Others =
        {
            RoR2Content.Items.Syringe, RoR2Content.Items.Bear, RoR2Content.Items.Hoof, RoR2Content.Items.Feather,
            RoR2Content.Items.Behemoth, RoR2Content.Items.Knurl,
        };
        // More kinds than the slots the grid shows before it scrolls (CraftingSource.Columns by ShownRows).
        private const int ManyItems = 140;
        private static readonly ItemTier[] ManyTiers = { ItemTier.Tier1, ItemTier.Tier2, ItemTier.Tier3, ItemTier.Boss };
        // Where the game's parts sit in the prefab, which the game's look puts them back under.
        private static readonly (string Part, string Parent)[] GameParents =
        {
            ("Label", "LabelContainer"), ("CancelButton", "SubmenuContainer"), ("SubmenuLegend", "SubmenuContainer"),
            ("Scroll View", "SettingsSubPanel"), ("Scrollbar Vertical", "SettingsSubPanel"), ("Confirm Button", "Result"),
            ("InventoryContainer", "BGContainer"),
        };

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "picker_chef_cards", Stages.ComputationalExchange, Cards);
            yield return new Scenario(1, "picker_chef_many_items", Stages.ComputationalExchange, ManyItemsScroll);
        }

        // The dialog with two items for a recipe and a few others: empty cards first, then each slot filled as clicking
        // its item would, the result and Confirm once both are in, a filled card emptied by clicking it, and both looks.
        private static IEnumerator Cards(Harness h)
        {
            Inventory inventory = Give(h, Ingredients.Zip(IngredientCounts, (item, count) => (item, count)).Concat(Others.Select(item => (item, 1))));
            PickerPanel panel = null;
            yield return Open(h, found => panel = found);
            PickerRecipe recipe = panel.Recipe;
            yield return h.Until(() => Problem(panel) == null, () => Problem(panel));
            for (int i = 0; i < recipe.Slots.Count; i++)
            {
                if (recipe.Slots[i].Filled || !recipe.Slots[i].Empty.isActiveAndEnabled) throw h.Fail($"slot {i} isn't an empty card at the start");
            }
            if (recipe.Result.Filled) throw h.Fail("the result card is filled with nothing in the slots");
            if (recipe.Confirm.Button.interactable) throw h.Fail("Confirm can be pressed with nothing in the slots");
            yield return h.Screenshot("empty");

            // Into the slots, as clicking each item in the grid does.
            for (int i = 0; i < Ingredients.Length; i++)
            {
                PickerButton option = panel.Buttons.FirstOrDefault(button => button.Pickup != null && button.Pickup.itemIndex == Ingredients[i].itemIndex);
                if (option == null) throw h.Fail($"the grid has no {Ingredients[i].name}");
                option.Button.onClick.Invoke();
                int slot = i;
                yield return h.Until(() => panel.Alive && panel.Recipe != null && panel.Recipe.Slots.Count > slot && panel.Recipe.Slots[slot].Filled,
                    $"{Ingredients[i].name} in slot {i}", OpenTimeout);
                // The game gives the grid new options as the slots change, which restyles the panel.
                panel = Restyled(panel) ?? panel;
            }
            yield return h.Until(() => (panel = Restyled(panel) ?? panel).Recipe.Result.Filled, "the result card filled", OpenTimeout);
            recipe = panel.Recipe;
            CraftingSource source = (CraftingSource)panel.Source;
            if (!source.TryGetResult(out PickupIndex made, out int amount)) throw h.Fail("the game found no recipe for Death Mark and Infusion");
            PickupDef result = PickupCatalog.GetPickupDef(made);
            string resultName = Language.GetString(result.nameToken);
            h.Log($"Death Mark + Infusion makes {resultName} x{amount}");
            for (int i = 0; i < Ingredients.Length; i++)
            {
                PickerRecipe.Card card = recipe.Slots[i];
                string name = Language.GetString(Ingredients[i].nameToken);
                string uses = $"Uses 1 of your {IngredientCounts[i]}";
                if (card.Name.text != name || card.Sub.text != uses)
                    throw h.Fail($"slot {i} reads \"{card.Name.text}\" / \"{card.Sub.text}\", not \"{name}\" / \"{uses}\"");
                if (card.Empty.isActiveAndEnabled) throw h.Fail($"slot {i} still says \"{card.Empty.text}\"");
            }
            if (recipe.Result.Name.text != resultName || recipe.Result.Sub.text != "×" + amount)
                throw h.Fail($"the result card reads \"{recipe.Result.Name.text}\" / \"{recipe.Result.Sub.text}\", not \"{resultName}\" / \"×{amount}\"");
            if (!recipe.Result.ResultIcon.enabled) throw h.Fail("the result card shows no icon");
            yield return h.Until(() => recipe.Confirm.Button.interactable, "Confirm enabled", OpenTimeout);
            yield return h.Until(() => panel.DetailsNameText.text == resultName, () => $"the details show \"{panel.DetailsNameText.text}\", not the result {resultName}");
            yield return h.Until(() => Problem(panel) == null, () => Problem(panel));
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("ready");
            yield return CaptureLooks(h, panel, picked => panel = picked);

            // Clicking a filled card empties it, as the game's slot did.
            panel.Recipe.Slots[1].Button.Button.onClick.Invoke();
            yield return h.Until(() => (panel = Restyled(panel) ?? panel).Recipe != null && !panel.Recipe.Slots[1].Filled && !panel.Recipe.Result.Filled,
                "the second slot and the result emptied", OpenTimeout);
            if (panel.Recipe.Confirm.Button.interactable) throw h.Fail("Confirm can still be pressed with one slot empty");
            yield return h.Until(() => Problem(panel) == null, () => Problem(panel));
            h.Log($"held after: {inventory.GetItemCountPermanent(Ingredients[0])} Death Mark, {inventory.GetItemCountPermanent(Ingredients[1])} Infusion");
        }

        // Enough kinds of item that the grid scrolls: the panel still fits the screen, the grid scrolls only up and down,
        // and the cards and footer stay inside the panel.
        private static IEnumerator ManyItemsScroll(Harness h)
        {
            Inventory inventory = Harness.LocalBody.master.inventory;
            List<ItemDef> given = new List<ItemDef>();
            foreach (ItemDef item in ItemCatalog.allItemDefs.Where(item => item && ManyTiers.Contains(item.tier) && !item.hidden && item.canRemove))
            {
                if (given.Count >= ManyItems) break;
                if (TestItems.ChangesOthers(item, TestItems.HeldBy(inventory, given))) continue;
                given.Add(item);
            }
            Give(h, given.Select(item => (item, 1)));
            h.Log($"gave {given.Count} kinds of item");
            PickerPanel panel = null;
            yield return Open(h, found => panel = found);
            yield return h.Until(() => Problem(panel) == null, () => Problem(panel));
            yield return h.Until(() => ExchangeChecks.Scrolling(panel) == null, () => ExchangeChecks.Scrolling(panel));
            if (given.Count > CraftingSource.Columns * CraftingSource.ShownRows && panel.Columns != CraftingSource.Columns)
                throw h.Fail($"the grid has {panel.Columns} columns, not {CraftingSource.Columns}");
            Camera camera = panel.MainPanel.GetComponentInParent<Canvas>().worldCamera;
            Rect screen = CanvasLayoutChecks.ScreenOf(camera);
            Rect shown = CanvasLayoutChecks.OnScreen(camera, panel.MainPanel);
            if (shown.yMin < screen.yMin - Tolerance || shown.yMax > screen.yMax + Tolerance) throw h.Fail($"the panel {shown} runs off the screen {screen}");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("many");
        }

        private static Inventory Give(Harness h, IEnumerable<(ItemDef Item, int Count)> items)
        {
            Inventory inventory = Harness.LocalBody.master.inventory;
            foreach ((ItemDef item, int count) in items)
            {
                int before = inventory.GetItemCountPermanent(item);
                for (int i = before; i < count; i++)
                {
                    inventory.GiveItemPermanent(item);
                }
                h.OnCleanup(() =>
                {
                    while (inventory && inventory.GetItemCountPermanent(item) > before) inventory.RemoveItemPermanent(item);
                });
            }
            return inventory;
        }

        // The stage's own CHEF, used as the E key would, and its dialog once restyled.
        private static IEnumerator Open(Harness h, System.Action<PickerPanel> found)
        {
            CraftingController chef = Object.FindObjectsOfType<CraftingController>().FirstOrDefault(controller => controller.isActiveAndEnabled);
            if (!chef) throw h.Skip("no Wandering CHEF on the Computational Exchange");
            HashSet<PickupPickerPanel> before = new HashSet<PickupPickerPanel>(Object.FindObjectsOfType<PickupPickerPanel>());
            h.OnCleanup(() =>
            {
                foreach (PickupPickerPanel made in Object.FindObjectsOfType<PickupPickerPanel>())
                {
                    if (!before.Contains(made))
                    {
                        PickerScenarios.Close(made);
                    }
                }
                NetworkUIPromptController prompt = chef ? chef.GetComponent<NetworkUIPromptController>() : null;
                if (prompt)
                {
                    prompt.ClearParticipant();
                }
            });
            yield return h.Interact(chef.gameObject);
            PickerPanel panel = null;
            yield return h.Until(() => (panel = Styled()) != null, "the CHEF's dialog restyled", OpenTimeout);
            found(panel);
        }

        private static PickerPanel Styled()
        {
            SevenUIController controller = SevenUIChecks.Controller;
            return controller ? controller.Pickers.Panels.FirstOrDefault(panel => panel.Alive && panel.Styled && panel.Recipe != null && panel.Recipe.Shown) : null;
        }

        // The panel as restyled now, after the game gave it new options; null while it is between looks.
        private static PickerPanel Restyled(PickerPanel panel)
        {
            PickerPanel now = Styled();
            return now != null && now.Component == panel.Component ? now : null;
        }

        // Null when the dialog is laid out as design E: the header names the CHEF with the game's line at its right; the
        // cards in one row under the header, as wide as each other, above the grid; Confirm and Cancel side by side in
        // the footer, inside the panel, Cancel to the left; every card's text inside its card; and the game's own art
        // hidden.
        internal static string Problem(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            PickerRecipe recipe = panel.Recipe;
            if (recipe == null || !recipe.Shown) return "the recipe cards are not showing";
            if (recipe.Slots.Count != 2) return $"{recipe.Slots.Count} slot cards, not 2";
            RectTransform main = panel.MainPanel;
            Rect mainRect = main.rect;
            PickerSource source = panel.Source;
            Vector2 cell = source.Grid.cellSize;
            if (Mathf.Abs(cell.x - source.GridSlotSize) > Tolerance || Mathf.Abs(cell.y - source.GridSlotSize) > Tolerance)
                return $"the grid's slots are {cell}, not {source.GridSlotSize:0.#} square";
            if (Mathf.Abs(mainRect.width - CraftingSource.WindowSize) > Tolerance || Mathf.Abs(mainRect.height - CraftingSource.WindowSize) > Tolerance)
                return $"the panel is {mainRect.size}, not the game's window, {CraftingSource.WindowSize:0.#} square";
            if (panel.Buttons.Count > CraftingSource.Columns && panel.Columns != CraftingSource.Columns)
                return $"the grid has {panel.Columns} columns, not the {CraftingSource.Columns} that fit the window";
            string place = PickerScenarios.ScrollGridPlace(panel);
            if (place != null) return place;
            if (panel.Title == null || panel.Title.text != Language.GetString("MEALPREP_NAME")) return $"the header reads \"{panel.Title?.text}\"";
            if (string.IsNullOrEmpty(recipe.ContextText.text)) return "the header has no line at its right";
            List<PickerRecipe.Card> cards = recipe.Slots.Append(recipe.Result).ToList();
            Rect first = RectIn(main, cards[0].Root);
            Rect grid = RectIn(main, (RectTransform)panel.Source.ButtonContainer.parent);
            foreach (PickerRecipe.Card card in cards)
            {
                Rect rect = RectIn(main, card.Root);
                if (!card.Root.gameObject.activeInHierarchy) return $"the card {card.Root.name} is hidden";
                if (Mathf.Abs(rect.width - first.width) > Tolerance || Mathf.Abs(rect.height - first.height) > Tolerance) return $"the card {card.Root.name} is {rect.size}, not {first.size}";
                if (Mathf.Abs(rect.yMax - first.yMax) > Tolerance) return $"the card {card.Root.name} isn't in the row";
                if (rect.xMin < mainRect.xMin - Tolerance || rect.xMax > mainRect.xMax + Tolerance) return $"the card {card.Root.name} {rect} runs outside the panel {mainRect}";
                if (rect.yMin < grid.yMax - Tolerance) return $"the card {card.Root.name} reaches into the grid";
                foreach (TMP_Text text in new[] { card.Name, card.Sub })
                {
                    if (string.IsNullOrEmpty(text.text)) continue;
                    Rect textRect = RectIn(main, text.rectTransform);
                    if (textRect.xMin < rect.xMin - Tolerance || textRect.xMax > rect.xMax + Tolerance || textRect.yMin < rect.yMin - Tolerance)
                        return $"the card {card.Root.name}'s {text.name} {textRect} runs outside it {rect}";
                }
            }
            for (int i = 1; i < cards.Count; i++)
            {
                if (RectIn(main, cards[i].Root).xMin < RectIn(main, cards[i - 1].Root).xMax) return $"card {i} overlaps card {i - 1}";
            }
            if (panel.Cancel == null || !panel.Cancel.Button) return "Cancel isn't styled";
            Rect confirm = RectIn(main, (RectTransform)recipe.Confirm.Button.transform);
            Rect cancel = RectIn(main, (RectTransform)panel.Cancel.Button.transform);
            foreach ((string name, Rect rect) in new[] { ("Confirm", confirm), ("Cancel", cancel) })
            {
                if (rect.xMin < mainRect.xMin - Tolerance || rect.xMax > mainRect.xMax + Tolerance || rect.yMin < mainRect.yMin - Tolerance)
                    return $"{name} {rect} runs outside the panel {mainRect}";
                if (rect.yMax > grid.yMin + Tolerance) return $"{name} {rect} is beside the grid, not under it";
            }
            if (Mathf.Abs(confirm.yMax - cancel.yMax) > Tolerance) return $"Confirm and Cancel aren't side by side ({confirm.yMax:0.#}, {cancel.yMax:0.#})";
            if (cancel.xMax > confirm.xMin + Tolerance) return $"Cancel {cancel} isn't left of Confirm {confirm}";
            if (Mathf.Abs(mainRect.xMax - confirm.xMax - PickerPanel.PaddingX) > Tolerance) return $"Confirm ends {mainRect.xMax - confirm.xMax:0.#} from the panel's edge";
            // The details sit between the grid and the footer, clear of both.
            Rect divider = RectIn(main, panel.DetailsDivider);
            Rect description = RectIn(main, panel.DetailsDescriptionText.rectTransform);
            if (divider.yMax > grid.yMin - PickerPanel.PartGap + Tolerance) return $"the details' line {divider} is less than a gap under the grid {grid}";
            if (description.yMin < confirm.yMax + PickerPanel.PartGap - Tolerance) return $"the details {description} run into the footer {confirm}";
            Transform juice = panel.Source.Juice;
            string art = string.Join(", ", juice.Cast<Transform>()
                .Where(child => child.gameObject.activeSelf && child != panel.Source.ContentRoot && !child.name.StartsWith(SevenUIPrefix) &&
                                !panel.Source.Keeps(child) && child != panel.Title.transform && child.name != "CancelButton" && child.name != "SubmenuLegend")
                .Select(child => child.name));
            return art.Length > 0 ? $"the game's art is showing: {art}" : null;
        }

        // Both looks: with the mod's settings off the dialog is the game's again, its parts back where the prefab has
        // them and none of the mod's left; then restyled.
        private static IEnumerator CaptureLooks(Harness h, PickerPanel panel, System.Action<PickerPanel> restyled)
        {
            yield return h.Screenshot("sevenui");
            Component opened = panel.Component;
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the dialog as it went back to its own look");
            Transform[] parts = opened.GetComponentsInChildren<Transform>(true);
            string left = string.Join(", ", parts.Where(part => part.name.StartsWith(SevenUIPrefix)).Select(part => part.name).Distinct());
            if (left.Length > 0) throw h.Fail($"the game's look still has the mod's {left}");
            foreach ((string part, string parent) in GameParents)
            {
                Transform found = parts.FirstOrDefault(candidate => candidate.name == part);
                if (!found) throw h.Fail($"the dialog has no {part}");
                if (!found.parent || found.parent.name != parent) throw h.Fail($"{part} is under {found.parent?.name}, not {parent}, in the game's look");
            }
            CraftingPanel crafting = opened.GetComponent<CraftingPanel>();
            if (crafting.ingredientContainer.parent.name != "Ingredients") throw h.Fail($"the slots are under {crafting.ingredientContainer.parent.name}, not Ingredients");
            // The game's window, on screen; the restyled panel covers the same.
            RectTransform window = parts.FirstOrDefault(part => part.name == GameWindow) as RectTransform;
            if (!window) throw h.Fail($"the dialog has no {GameWindow}");
            Camera camera = window.GetComponentInParent<Canvas>().worldCamera;
            Rect gameRect = CanvasLayoutChecks.OnScreen(camera, window);
            yield return h.Screenshot("vanilla");
            h.SetConfig(settings.FlatPanels, true);
            PickerPanel again = null;
            yield return h.Until(() => (again = Styled()) != null && again.Component == opened, "the dialog restyled again", OpenTimeout);
            restyled(again);
            yield return h.Wait(SettleSeconds);
            Rect styledRect = CanvasLayoutChecks.OnScreen(camera, again.MainPanel);
            if (Mathf.Abs(styledRect.center.x - gameRect.center.x) > PlaceTolerance || Mathf.Abs(styledRect.center.y - gameRect.center.y) > PlaceTolerance ||
                Mathf.Abs(styledRect.width - gameRect.width) > ScreenTolerance || Mathf.Abs(styledRect.height - gameRect.height) > ScreenTolerance)
                throw h.Fail($"the panel is at {styledRect} on screen, the game's window at {gameRect}");
            h.Log($"the panel {styledRect} covers the game's window {gameRect}");
        }

        private static Rect RectIn(RectTransform root, RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
