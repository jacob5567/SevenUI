using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using ModTestRunner;
using RoR2;
using RoR2.Items;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SevenUI.Tests
{
    // The pick-an-item panels, each checked and shot in SevenUI's look and the game's: a Void Potential's three items
    // as cards; Command for every group of items or equipment it offers, the common items as a grid with the hovered
    // item's details under it, and an item outside any group, which Command offers alone; and every other panel in
    // the game, opened by a Command cube in its place. The pickers suite (SevenUITests.Suites). The pointer can't be
    // moved, so hovering is the game's own hover state, set on a button.
    internal static class PickerScenarios
    {
        // Long enough for the panel's opening transition and the switch between looks to settle.
        private const float SettleSeconds = 0.6f;
        private const float OpenTimeout = 5f;
        // How long a panel the mod would restyle takes to be restyled: it is done in the frame the panel opens.
        private const float StyleTimeout = 1f;
        // Close enough to stay within the picker's reach.
        private const float StandDistance = 2f;
        // The slot hovered in the grid: one past the first row, so it is not the details' starting item.
        private const int HoveredSlot = 6;
        // In HUD units: how far a part's size may be from the canvas's.
        private const float SizeTolerance = 0.5f;
        // The options given to the other panels: a few for the ones that offer a choice of rewards, and a whole
        // inventory's worth for the ones that offer the player's own items.
        private const int FewOptions = 3;
        private const int InventoryOptions = 12;
        // Enough of the item scrapper's options for more rows than its scroll view shows.
        // More than the item scrapper's 80 slots (10 by 8) that show before it scrolls; its tier's items repeat.
        private const int ScrollingOptions = 100;
        private const float ScrollTolerance = 0.02f;
        // LookingGlass's setting for full item descriptions in the HUD, which the descriptions follow.
        private const string LookingGlassGUID = "droppod.lookingglass";
        private const string FullDescriptionSection = "Misc";
        private const string FullDescriptionKey = "Full Description in Hud";
        private const string StatsKey = "Item Stats Calculations";
        // The game's parts of a picker panel the restyle keeps: its title, its key hints and its cancel button.
        private const string CancelName = "CancelButton";
        private static readonly string[] KeptParts = { "Label", "SubmenuLegend", CancelName };
        private const string SevenUIPrefix = "SevenUI";
        private const string StatTag = "<style=\"";
        // How far ahead the player's starting look is kept, and how long a teleport takes to land.
        private const float HomeLookDistance = 10f;
        private const float TeleportSettleSeconds = 0.2f;

        private static Stage homeStage;
        private static Vector3 home;
        private static Vector3 homeLook;

        // Command's groups (PickupTransmutationManager.RebuildPickupGroups), each by what drops for it. The common
        // items are picker_command_white, which also hovers.
        private static readonly (string Name, Func<PickupDef, bool> Drops)[] CommandGroups =
        {
            ("green", pickup => IsGroupItem(pickup, ItemTier.Tier2)),
            ("red", pickup => IsGroupItem(pickup, ItemTier.Tier3)),
            ("boss", pickup => IsGroupItem(pickup, ItemTier.Boss)),
            ("lunar", pickup => IsGroupItem(pickup, ItemTier.Lunar)),
            ("void_white", pickup => IsGroupItem(pickup, ItemTier.VoidTier1)),
            ("void_green", pickup => IsGroupItem(pickup, ItemTier.VoidTier2)),
            ("void_red", pickup => IsGroupItem(pickup, ItemTier.VoidTier3)),
            ("void_boss", pickup => IsGroupItem(pickup, ItemTier.VoidBoss)),
            ("cursed", pickup => IsGroupItem(pickup, ItemTier.Cursed)),
            ("page", pickup => IsGroupItem(pickup, ItemTier.Page)),
            ("hex", pickup => IsGroupItem(pickup, ItemTier.Hex)),
            ("equipment", pickup => IsGroupEquipment(pickup, false)),
            ("lunar_equipment", pickup => IsGroupEquipment(pickup, true)),
        };

        // The other panels' options where they are not a few common items: the player's inventory, or the tier the
        // panel is for.
        private static readonly Dictionary<string, (int Count, ItemTier Tier)> PanelOptions = new Dictionary<string, (int, ItemTier)>
        {
            ["scrapper"] = (InventoryOptions, ItemTier.Tier1),
            ["lemurian_egg"] = (InventoryOptions, ItemTier.Tier1),
            ["rebirth"] = (InventoryOptions, ItemTier.Tier1),
            ["meal_prep"] = (InventoryOptions, ItemTier.Tier1),
            ["solus_vendor"] = (InventoryOptions, ItemTier.Tier1),
            ["cursed_book"] = (FewOptions, ItemTier.Page),
            ["cursed_potential"] = (FewOptions, ItemTier.Cursed),
            ["page_potential"] = (FewOptions, ItemTier.Page),
            ["hallowed_potential"] = (FewOptions, ItemTier.Hex),
        };

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "picker_void_potential", Stages.TitanicPlains, VoidPotential);
            yield return new Scenario(1, "picker_setting_off", Stages.TitanicPlains, SettingOff);
            yield return new Scenario(1, "picker_command_white", Stages.TitanicPlains, CommandWhite);
            foreach ((string name, Func<PickupDef, bool> drops) in CommandGroups)
            {
                yield return new Scenario(1, "picker_command_" + name, Stages.TitanicPlains, h => Command(h, name, drops));
            }
            yield return new Scenario(1, "picker_command_single", Stages.TitanicPlains, CommandSingle);
            yield return new Scenario(1, "picker_descriptions_short", Stages.TitanicPlains, ShortDescriptions);
            yield return new Scenario(1, "picker_descriptions_full", Stages.TitanicPlains, FullDescriptions);
            yield return new Scenario(1, "picker_descriptions_full_grid", Stages.TitanicPlains, FullDescriptionsGrid);
            foreach ((string name, string key) in GameNames.PickerPanels)
            {
                yield return new Scenario(1, "picker_panel_" + name, Stages.TitanicPlains, h => OtherPanel(h, name, key));
            }
            string scrapper = GameNames.PickerPanels.First(entry => entry.Name == "scrapper").Key;
            yield return new Scenario(1, "picker_scrapper_scrolls", Stages.TitanicPlains, h => OtherPanel(h, "scrapper", scrapper, ScrollingOptions, ScrollStays));
            yield return new Scenario(1, "picker_stats_one_less_lemurian_egg", Stages.TitanicPlains,
                h => StatsByPanel(h, "lemurian_egg", StackChange.Lose));
            yield return new Scenario(1, "picker_stats_one_more_fragment_potential", Stages.TitanicPlains,
                h => StatsByPanel(h, "fragment_potential", StackChange.Gain));
            yield return new Scenario(1, "picker_stats_as_held_delusion", Stages.TitanicPlains,
                h => StatsByPanel(h, "delusion", StackChange.None));
            // The scrapper takes every stack of the item (up to its cap), so its stats are the stack as held.
            yield return new Scenario(1, "picker_stats_as_held_scrapper", Stages.TitanicPlains,
                h => StatsByPanel(h, "scrapper", StackChange.None));
            yield return new Scenario(1, "picker_scrapper_takes_stacks", Stages.TitanicPlains, ScrapperTakesStacks);
            yield return new Scenario(1, "item_counts_with_temporary_and_ethereal", Stages.TitanicPlains, CountsWithTemporaryAndEthereal);
            yield return new Scenario(1, "picker_count_hidden_on_locked_options", Stages.TitanicPlains, CountHiddenOnLockedOptions);
            yield return new Scenario(1, "picker_count_corrupted_by_void", Stages.TitanicPlains,
                h => CorruptionCount(h, RoR2Content.Items.ChainLightning, DLC1Content.Items.ChainLightningVoid, 3, Palette.CountVoid));
            yield return new Scenario(1, "picker_count_void_corrupts_held", Stages.TitanicPlains,
                h => CorruptionCount(h, DLC1Content.Items.ChainLightningVoid, RoR2Content.Items.ChainLightning, 2, Palette.CountUncommon));
            yield return new Scenario(1, "picker_egg_empty", Stages.TitanicPlains, EggEmpty);
            yield return new Scenario(1, "picker_egg_empty_then_items", Stages.TitanicPlains, EggEmptyThenItems);
            yield return new Scenario(1, "picker_egg_items_no_message", Stages.TitanicPlains, EggWithItems);
            yield return new Scenario(1, "picker_egg_empty_flat_panels_off", Stages.TitanicPlains, EggEmptyFlatPanelsOff);
            foreach (Scenario scenario in DroneScrapperScenarios.All())
            {
                yield return scenario;
            }
            foreach (Scenario scenario in RemoteOperationScenarios.All())
            {
                yield return scenario;
            }
        }

        private static IEnumerator VoidPotential(Harness h)
        {
            PickupPickerController picker = null;
            yield return SpawnVoidPotential(h, spawned => picker = spawned);
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            yield return CheckStyled(h, picker, panel);
        }

        // RestyleItemPickers off gives the game's look back on the panel that is open and on one opened after, and on
        // again restyles a new one.
        private static IEnumerator SettingOff(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            PickupPickerController picker = null;
            yield return SpawnVoidPotential(h, spawned => picker = spawned);
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            PickupPickerPanel opened = panel.Panel;
            h.SetConfig(settings.RestyleItemPickers, false);
            h.OnCleanup(() => h.SetConfig(settings.RestyleItemPickers, true));
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the open panel as RestyleItemPickers went off");
            string left = MarksLeft(opened);
            if (left.Length > 0) throw h.Fail($"with RestyleItemPickers off, the open panel still has the mod's {left}");
            if (OpenPanel(opened) != null) throw h.Fail("with RestyleItemPickers off, the open panel is still restyled");
            yield return h.Screenshot("open_off");

            Close(opened);
            yield return h.Wait(SettleSeconds);
            PickupPickerController second = null;
            yield return SpawnVoidPotential(h, spawned => second = spawned);
            PickupPickerPanel next = null;
            yield return Open(h, second, found => next = found);
            yield return h.Wait(SettleSeconds);
            left = MarksLeft(next);
            if (left.Length > 0) throw h.Fail($"with RestyleItemPickers off, a new panel has the mod's {left}");
            if (OpenPanel(next) != null) throw h.Fail("with RestyleItemPickers off, a new panel is restyled");
            yield return h.Screenshot("new_off");

            h.SetConfig(settings.RestyleItemPickers, true);
            yield return h.Until(() => OpenPanel(next) is PickerPanel again && again.Styled, "the open panel restyled with RestyleItemPickers on", OpenTimeout);
        }

        // The names of the mod's parts under a panel.
        private static string MarksLeft(PickupPickerPanel panel)
        {
            return string.Join(", ", panel.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(SevenUIPrefix)).Select(part => part.name).Distinct());
        }

        private static IEnumerator SpawnVoidPotential(Harness h, Action<PickupPickerController> spawned)
        {
            UniquePickup[] voids = GameNames.VoidItems.Select(name => ItemCatalog.FindItemIndex(name))
                .Select(item => new UniquePickup(item != ItemIndex.None ? PickupCatalog.FindPickupIndex(item) : PickupIndex.none)).ToArray();
            if (voids.Any(pickup => pickup.pickupIndex == PickupIndex.none)) throw h.Skip("the void items need Survivors of the Void");
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.VoidPotential);
            picker.SetOptionsServer(PickupPickerController.GenerateOptionsFromList(voids));
            spawned(picker);
        }

        // With LookingGlass's full descriptions off, or without LookingGlass, the cards show the game's short pickup text.
        private static IEnumerator ShortDescriptions(Harness h)
        {
            ConfigEntry<bool> full = FullDescriptionSetting();
            if (full != null)
            {
                h.SetConfig(full, false);
            }
            PickupPickerController picker = null;
            yield return SpawnVoidPotential(h, spawned => picker = spawned);
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            foreach (PickerButton card in panel.Buttons)
            {
                string expected = Language.GetString(card.Pickup.pickupToken);
                if (card.Description.text != expected)
                {
                    throw h.Fail($"{Language.GetString(card.Pickup.nameToken)}'s card shows \"{card.Description.text}\", not its pickup text \"{expected}\"");
                }
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("short");
        }

        // With them on, the cards show each item's full description, as LookingGlass's tooltip does, and its stats apart.
        private static IEnumerator FullDescriptions(Harness h)
        {
            ConfigEntry<bool> full = FullDescriptionSetting();
            if (full == null) throw h.Skip("full descriptions are LookingGlass's setting, and it is not installed");
            // LookingGlass reads it as the game sets a panel's options, so it is set before any picker opens.
            h.SetConfig(full, true);
            ConfigEntry<bool> stats = LookingGlassSetting(StatsKey);
            if (stats != null)
            {
                h.SetConfig(stats, true);
            }
            PickupPickerController picker = null;
            yield return SpawnVoidPotential(h, spawned => picker = spawned);
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            foreach (PickerButton card in panel.Buttons)
            {
                string missing = FullDescriptionMissing(card.Pickup, card.Description.text);
                if (missing != null) throw h.Fail($"{Language.GetString(card.Pickup.nameToken)}'s card {missing}");
                if (card.Description.text.Contains(StatTag)) throw h.Fail($"{Language.GetString(card.Pickup.nameToken)}'s card has the stats in its description");
            }
            // LookingGlass has stats for the void items, which go in their own section under a line.
            if (stats != null && !panel.Buttons.Any(card => card.Stats != null && card.Stats.Shown))
            {
                throw h.Fail("no card shows LookingGlass's stats in their own section");
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("cards");
        }

        // The same in a grid's details, which fit the hovered item. Its own scenario: the game opens no picker while
        // another's panel is open.
        private static IEnumerator FullDescriptionsGrid(Harness h)
        {
            ConfigEntry<bool> full = FullDescriptionSetting();
            if (full == null) throw h.Skip("full descriptions are LookingGlass's setting, and it is not installed");
            h.SetConfig(full, true);
            yield return GoHome(h);
            PickupPickerController command = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            command.SetOptionsFromPickupForCommandArtifact(new UniquePickup(PickupCatalog.FindPickupIndex(ItemCatalog.FindItemIndex(GameNames.Syringe))));
            PickerPanel grid = null;
            yield return OpenStyled(h, command, found => grid = found);
            if (grid.Cards) throw h.Fail($"{grid.Buttons.Count} options are cards, not a grid");
            yield return h.Until(() => DetailsShowResting(grid), () => $"the details show {DetailsLook(grid)}, not the first or hovered item");
            // The first option's, or one the pointer rests on as the grid opens.
            int shown = ShownIndex(grid);
            PickupDef shownPickup = grid.Buttons[shown].Pickup;
            string detailsMissing = FullDescriptionMissing(shownPickup, grid.DetailsDescriptionText.text);
            if (detailsMissing != null) throw h.Fail($"the details for {Language.GetString(shownPickup.nameToken)} {detailsMissing}");
            // LookingGlass fails to work out some items' stats in Command (Tougher Times' block chance among the
            // white items) and leaves its caption with nothing under it; no description keeps that caption.
            foreach (PickerButton option in grid.Buttons)
            {
                string description = option.Parts.Description.TrimEnd();
                if (description.EndsWith(":"))
                    throw h.Fail($"{Language.GetString(option.Pickup.nameToken)}'s description ends in a caption with no stats: \"{description}\"");
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("grid");

            // The panel fits the hovered item's details: the item with the longest text makes it taller, with its top,
            // and so the grid, where it was.
            RectTransform main = grid.MainPanel;
            float firstHeight = main.rect.height;
            float firstTop = TopEdge(main);
            int longest = Enumerable.Range(0, grid.Buttons.Count).OrderByDescending(i => grid.Buttons[i].DescriptionText.Length).First();
            if (longest == shown) throw h.Skip("the item shown first has the longest description, so there is none longer to hover");
            PickerButton hovered = grid.Buttons[longest];
            hovered.Hover.hovering = true;
            h.OnCleanup(() =>
            {
                if (hovered.Hover)
                {
                    hovered.Hover.hovering = false;
                }
            });
            yield return h.Until(() => DetailsShow(grid, longest) && main.rect.height > firstHeight + SizeTolerance,
                () => $"the panel is {main.rect.height:0.#} tall with {Language.GetString(hovered.Pickup.nameToken)}'s details, " +
                      $"{firstHeight:0.#} with {Language.GetString(shownPickup.nameToken)}'s");
            if (Mathf.Abs(TopEdge(main) - firstTop) > SizeTolerance)
            {
                throw h.Fail($"the panel's top moved from {firstTop:0.#} to {TopEdge(main):0.#} as it grew");
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("grid_longest");
        }

        // A rect's top edge in its parent's space.
        private static float TopEdge(RectTransform rect) => rect.anchoredPosition.y + (1f - rect.pivot.y) * rect.rect.height;

        private static ConfigEntry<bool> FullDescriptionSetting() => LookingGlassSetting(FullDescriptionKey);

        private static ConfigEntry<bool> LookingGlassSetting(string key)
        {
            if (!Chainloader.PluginInfos.TryGetValue(LookingGlassGUID, out PluginInfo info) || !info.Instance) return null;
            return info.Instance.Config.TryGetEntry(FullDescriptionSection, key, out ConfigEntry<bool> entry) ? entry : null;
        }

        // Why a shown text is not the item's full description, or null: it has the full description and is not the short one.
        private static string FullDescriptionMissing(PickupDef pickup, string shown)
        {
            ItemDef item = ItemCatalog.GetItemDef(pickup.itemIndex);
            if (!item) return "is not an item";
            string description = Language.GetString(item.descriptionToken);
            if (shown == Language.GetString(pickup.pickupToken)) return $"shows the short pickup text \"{shown}\"";
            if (!shown.Contains(description)) return $"shows \"{shown}\", without the full description \"{description}\"";
            return null;
        }

        private static IEnumerator CommandWhite(Harness h)
        {
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.SetOptionsFromPickupForCommandArtifact(new UniquePickup(PickupCatalog.FindPickupIndex(ItemCatalog.FindItemIndex(GameNames.Syringe))));
            if (picker.options.Length <= PickerPanel.CardLimit) throw h.Fail($"Command offers only {picker.options.Length} items");
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            if (panel.Cards) throw h.Fail($"{panel.Buttons.Count} options are cards, not a grid");
            yield return CheckStyled(h, picker, panel);
            // Switching the looks restyles the panel anew.
            panel = OpenPanel(panel.Panel);

            // Hovered, the slot is outlined and the details show its item.
            PickerButton hovered = panel.Buttons[HoveredSlot];
            hovered.Hover.hovering = true;
            h.OnCleanup(() =>
            {
                if (hovered.Hover)
                {
                    hovered.Hover.hovering = false;
                }
            });
            yield return h.Until(() => DetailsShow(panel, HoveredSlot) && hovered.Outline.enabled,
                () => $"the details show \"{panel.DetailsNameText.text}\" and the outline is {(hovered.Outline.enabled ? "on" : "off")} " +
                      $"for the hovered slot {HoveredSlot}");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("hovered");
            hovered.Hover.hovering = false;

            // The cancel button: a thin grey outline and grey text at rest, the accent outline and white text hovered.
            PickerButton cancel = panel.Cancel;
            if (cancel == null || !cancel.Hover) throw h.Fail("the panel has no restyled cancel button");
            // Its face lets the stage show through: the faint face color, drawn with the default UI material rather
            // than the game's skin's.
            Image face = cancel.Button.image;
            if (!face || face.color != Palette.GhostButton || face.material != face.defaultMaterial)
            {
                throw h.Fail($"the cancel button's face is {(face ? face.color.ToString() : "missing")} with the material " +
                             $"{(face ? face.material.name : "none")}, not {Palette.GhostButton} with the default");
            }
            // Its label is centered and fits inside it, as option E's: the game's auto-sizing is off.
            TMP_Text label = cancel.Label;
            Rect button = ((RectTransform)cancel.Button.transform).rect;
            if (label.enableAutoSizing || label.alignment != TextAlignmentOptions.Center || label.preferredHeight > button.height ||
                label.preferredWidth > button.width)
            {
                throw h.Fail($"the cancel button's label is {label.preferredWidth:0.#} by {label.preferredHeight:0.#} in a " +
                             $"{button.width:0.#} by {button.height:0.#} button, {label.alignment}, auto-sizing " +
                             $"{(label.enableAutoSizing ? "on" : "off")}");
            }
            yield return h.Until(() => cancel.RestOutline.enabled && !cancel.Outline.enabled && cancel.Label.color == Palette.HeaderText,
                () => $"the cancel button at rest has its thin outline {OnOff(cancel.RestOutline)}, its accent outline " +
                      $"{OnOff(cancel.Outline)} and text {cancel.Label.color}");
            cancel.Hover.hovering = true;
            h.OnCleanup(() =>
            {
                if (cancel.Hover)
                {
                    cancel.Hover.hovering = false;
                }
            });
            yield return h.Until(() => !cancel.RestOutline.enabled && cancel.Outline.enabled && cancel.Label.color == Palette.Text,
                () => $"the hovered cancel button has its thin outline {OnOff(cancel.RestOutline)}, its accent outline " +
                      $"{OnOff(cancel.Outline)} and text {cancel.Label.color}");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("cancel_hovered");
        }

        private static string OnOff(Behaviour part) => part.enabled ? "on" : "off";

        // Command offers every pickup in the dropped one's group, as cards or a grid by how many there are. Some are
        // unavailable in this run, and dimmed.
        private static IEnumerator Command(Harness h, string group, Func<PickupDef, bool> drops)
        {
            PickupDef dropped = PickupCatalog.allPickups.FirstOrDefault(pickup => drops(pickup) &&
                PickupTransmutationManager.GetGroupFromPickupIndex(pickup.pickupIndex) != null);
            if (dropped == null) throw h.Skip($"the game has no {group} pickups in a Command group");
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.SetOptionsFromPickupForCommandArtifact(new UniquePickup(dropped.pickupIndex));
            if (!picker.options.Any(option => option.available)) throw h.Skip($"no {group} pickup is available in this run");
            h.Log($"Command for {Language.GetString(dropped.nameToken)} offers {picker.options.Length}, " +
                  $"{picker.options.Count(option => option.available)} available");
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            yield return CheckStyled(h, picker, panel);
        }

        // An item in no group, such as a world-unique one like Halcyon Seed: Command offers only that item.
        private static IEnumerator CommandSingle(Harness h)
        {
            PickupDef dropped = PickupCatalog.allPickups.Where(IsVisibleItem)
                .Where(pickup => PickupTransmutationManager.GetGroupFromPickupIndex(pickup.pickupIndex) == null)
                .OrderByDescending(pickup => ItemCatalog.GetItemDef(pickup.itemIndex).ContainsTag(ItemTag.WorldUnique))
                .FirstOrDefault();
            if (dropped == null) throw h.Skip("every item is in a Command group");
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.SetOptionsFromPickupForCommandArtifact(new UniquePickup(dropped.pickupIndex));
            if (picker.options.Length != 1) throw h.Fail($"Command for {dropped.internalName} offers {picker.options.Length} options, not 1");
            h.Log($"Command for {Language.GetString(dropped.nameToken)} offers it alone");
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            yield return CheckStyled(h, picker, panel);
        }

        // Another of the game's panels, opened by a Command cube given it and items like the ones it offers. A panel
        // the mod restyles is checked as Command's are; one it leaves to the game must have none of its parts.
        private static IEnumerator OtherPanel(Harness h, string name, string key, int countOverride = 0,
            Func<Harness, PickerPanel, IEnumerator> then = null)
        {
            GameObject prefab;
            try
            {
                prefab = Addressables.LoadAssetAsync<GameObject>(key).WaitForCompletion();
            }
            catch (Exception exception)
            {
                throw h.Skip($"could not load {key}: {exception.Message}");
            }
            if (!prefab) throw h.Skip($"{key} loaded as nothing");
            PickupPickerPanel prefabPanel = prefab.GetComponent<PickupPickerPanel>();
            if (!prefabPanel) throw h.Skip($"{key} is not a pick-an-item panel");

            (int count, ItemTier tier) = PanelOptions.TryGetValue(name, out (int, ItemTier) options) ? options : (FewOptions, ItemTier.Tier1);
            if (countOverride > 0)
            {
                count = countOverride;
            }
            List<PickupIndex> kinds = ItemCatalog.allItemDefs
                .Where(item => item.tier == tier && !item.hidden && !item.ContainsTag(ItemTag.WorldUnique))
                .Select(item => PickupCatalog.FindPickupIndex(item.itemIndex))
                .Where(pickup => pickup != PickupIndex.none)
                .ToList();
            // A count past the tier's items repeats them, for a grid long enough to scroll.
            PickupPickerController.Option[] items = kinds.Count == 0 ? new PickupPickerController.Option[0] : Enumerable.Range(0, countOverride > kinds.Count ? count : Mathf.Min(count, kinds.Count))
                .Select(i => new PickupPickerController.Option { pickup = new UniquePickup(kinds[i % kinds.Count]), available = true })
                .ToArray();
            if (items.Length == 0) throw h.Skip($"the game has no {tier} items");

            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.panelPrefab = prefab;
            picker.SetOptionsServer(items);
            h.Log($"{name}: {prefabPanel.GetType().Name} with {items.Length} {tier} items");
            PickupPickerPanel opened = null;
            yield return Open(h, picker, found => opened = found, true);
            PickerPanel panel = null;
            float until = Time.unscaledTime + StyleTimeout;
            while (panel == null && Time.unscaledTime < until)
            {
                panel = OpenPanel(opened);
                if (panel != null && !panel.Styled)
                {
                    panel = null;
                }
                yield return null;
            }
            if (panel != null)
            {
                yield return CheckStyled(h, picker, panel);
                if (then != null)
                {
                    yield return then(h, panel);
                }
                yield break;
            }

            // As the lemurian egg's and Ultima's sometimes are, opened from a cube rather than their own interactables.
            if (!opened) throw h.Skip("the game closed the panel as it opened, from a Command cube");
            if (Array.IndexOf(ScrollPanels, name) >= 0)
            {
                throw h.Fail($"SevenUI left {opened.name} in the game's look; {LayoutOf(opened)}");
            }
            h.Log($"{name}: SevenUI leaves {opened.name} in the game's look; {LayoutOf(opened)}");
            System.Text.StringBuilder tree = new System.Text.StringBuilder();
            ScreenshotScenarios.DescribeTree(opened.transform, 0, tree);
            h.Log($"{name} tree:\n{tree}");
            string parts = string.Join(", ", opened.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(SevenUIPrefix)).Select(part => part.name).Distinct());
            if (parts.Length > 0) throw h.Fail($"the unstyled panel has the mod's {parts}");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("game");
        }

        // The panels whose buttons sit in a scroll view, which ScrollSource styles as it does the scrapper's (N1, all six
        // flat, Jacob's pick, 2026-12-09).
        private static readonly string[] ScrollPanels =
        {
            "rebirth", "solus_vendor", "acolyte_unlock", "trial_initial", "trial_blessing_b", "ultima_potential",
        };

        // Where a panel's buttons sit, for telling why PickupSource turned it down: the path from the panel to the button
        // container, and whether it has the main panel and grid the restyle expects.
        private static string LayoutOf(PickupPickerPanel panel)
        {
            List<string> path = new List<string>();
            for (Transform part = panel.buttonContainer; part && part != panel.transform; part = part.parent)
            {
                path.Insert(0, part.name);
            }
            Transform main = panel.transform.Find(PickerPanel.MainPanelName);
            return $"buttons at {string.Join("/", path)}, {PickerPanel.MainPanelName} {(main ? "found" : "missing")}, " +
                   $"grid {(panel.gridlayoutGroup ? panel.gridlayoutGroup.name : "none")}";
        }

        // Scrolled to the bottom, the grid stays there as the panel is laid out again for a newly hovered option; laying
        // it out put the grid back at the top, so the mouse wheel couldn't scroll it and a gamepad's moves flickered.
        private static IEnumerator ScrollStays(Harness h, PickerPanel styled)
        {
            // CaptureLooks put the game's look back and restyled the panel, which made it a new PickerPanel.
            PickerPanel panel = OpenPanel(styled.Panel);
            if (panel == null || !panel.Styled || panel.Buttons.Count == 0) throw h.Fail("the scrapper isn't styled again after its screenshots");
            ScrollRect scroll = panel.Component.GetComponentInChildren<ScrollRect>(true);
            if (!scroll) throw h.Fail("the scrapper has no scroll view");
            scroll.verticalNormalizedPosition = 0f;
            yield return h.Wait(SettleSeconds);
            if (scroll.verticalNormalizedPosition > ScrollTolerance) throw h.Fail($"the grid didn't scroll to the bottom ({scroll.verticalNormalizedPosition:0.##})");
            MPEventSystem events = EventSystem.current as MPEventSystem;
            if (!events) throw h.Fail("there is no event system to send the pointer's events with");
            GameObject option = panel.Buttons[panel.Buttons.Count - 1].Button.gameObject;
            PointerEventData pointer = new PointerEventData(events);
            ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerEnterHandler);
            h.OnCleanup(() =>
            {
                if (option)
                {
                    ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerExitHandler);
                }
            });
            panel.Layout();
            yield return h.Wait(SettleSeconds);
            if (scroll.verticalNormalizedPosition > ScrollTolerance)
                throw h.Fail($"laying the panel out again scrolled the grid back up ({scroll.verticalNormalizedPosition:0.##} of the way from the bottom)");
            yield return h.Screenshot("scrolled");
            ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerExitHandler);
        }

        // As cards or a grid by how many options there are, laid out as the canvas's, with the details under a grid
        // showing its first item or the one under the pointer, in both looks.
        private static IEnumerator CheckStyled(Harness h, PickupPickerController picker, PickerPanel panel)
        {
            int count = picker.options.Length;
            // The scrappers are a grid whatever their number of options.
            bool cards = count <= PickerPanel.CardLimit && !panel.Source.AlwaysGrid;
            if (panel.Cards != cards) throw h.Fail($"{count} options are {(panel.Cards ? "cards" : "a grid")}");
            if (cards)
            {
                yield return h.Until(() => CardsAsCanvas(panel) == null, () => CardsAsCanvas(panel));
            }
            else
            {
                yield return h.Until(() => GridAsCanvas(panel) == null, () => GridAsCanvas(panel));
                yield return h.Until(() => DetailsShowResting(panel), () => $"the details show {DetailsLook(panel)}, not the first or hovered item");
                if (panel.Source.Exchanges)
                {
                    // J2: the item scrapper trades each item for scrap in the exchange strip.
                    yield return h.Until(() => ExchangeChecks.Problem(panel) == null, () => ExchangeChecks.Problem(panel));
                }
            }
            yield return h.Wait(SettleSeconds);
            string shown = ShownAsStyled(panel);
            if (shown != null) throw h.Fail(shown);
            yield return NoTooltipOnHover(h, panel);
            yield return CaptureLooks(h, panel);
        }

        // The pointer moving onto an option opens no tooltip: its card, or the details under the grid, already show
        // its name and description. The pointer can't be moved, so the event the game would get is sent to the button.
        private static IEnumerator NoTooltipOnHover(Harness h, PickerPanel panel)
        {
            string enabled = string.Join(", ", panel.Buttons.Where(option => option.Button &&
                option.Button.GetComponents<TooltipProvider>().Any(tooltip => tooltip.enabled)).Select(option => option.Button.name));
            if (enabled.Length > 0) throw h.Fail($"options still have their tooltips turned on: {enabled}");
            // The event system the game's tooltips open on (TooltipProvider.OnPointerEnter).
            MPEventSystem events = EventSystem.current as MPEventSystem;
            if (!events) throw h.Fail("there is no event system to send the pointer's events with");
            GameObject option = panel.Buttons[0].Button.gameObject;
            PointerEventData pointer = new PointerEventData(events);
            ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerEnterHandler);
            h.OnCleanup(() =>
            {
                if (option)
                {
                    ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerExitHandler);
                }
            });
            yield return h.Wait(SettleSeconds);
            TooltipProvider open = events.currentTooltipProvider;
            if (open && open.transform.IsChildOf(panel.Panel.transform))
            {
                throw h.Fail($"pointing at {option.name} opened its tooltip \"{open.titleText}\"");
            }
            ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerExitHandler);
        }

        // Once settled, what is on screen is the restyled panel: no other picker panel is open in the game's look, and
        // the game has not shown its art under the panel's content again.
        private static string ShownAsStyled(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            string others = string.Join(", ", Object.FindObjectsOfType<PickupPickerPanel>()
                .Where(other => other != panel.Panel && other.isActiveAndEnabled).Select(other => other.name));
            if (others.Length > 0) return $"other picker panels are open beside the restyled one: {others}";
            Transform shownCancel = panel.Source.Juice.Find(CancelName);
            if (shownCancel && shownCancel.gameObject.activeInHierarchy && panel.Cancel == null)
            {
                return "the cancel button is showing in the game's look";
            }
            Transform juice = panel.Source.Juice;
            string art = string.Join(", ", juice.Cast<Transform>()
                .Where(child => child.gameObject.activeSelf && child != panel.Source.ContentRoot && !child.name.StartsWith(SevenUIPrefix) &&
                                !KeptParts.Contains(child.name) && !panel.Source.Keeps(child) && child != panel.Title?.transform)
                .Select(child => child.name));
            return art.Length > 0 ? $"the game's art is showing again: {art}" : null;
        }

        private static bool IsVisibleItem(PickupDef pickup)
        {
            ItemDef item = pickup.itemIndex != ItemIndex.None ? ItemCatalog.GetItemDef(pickup.itemIndex) : null;
            return item && !item.hidden && item.tier != ItemTier.NoTier;
        }

        // As the game picks a group's items: the tier, without power shapes (a group of their own) or world-unique items.
        private static bool IsGroupItem(PickupDef pickup, ItemTier tier)
        {
            ItemDef item = pickup.itemIndex != ItemIndex.None ? ItemCatalog.GetItemDef(pickup.itemIndex) : null;
            return item && item.tier == tier && !item.ContainsTag(ItemTag.PowerShape) && !item.ContainsTag(ItemTag.WorldUnique);
        }

        // Boss equipment is a group of its own.
        private static bool IsGroupEquipment(PickupDef pickup, bool lunar)
        {
            EquipmentDef equipment = pickup.equipmentIndex != EquipmentIndex.None ? EquipmentCatalog.GetEquipmentDef(pickup.equipmentIndex) : null;
            return equipment && equipment.canDrop && !equipment.isBoss && equipment.isLunar == lunar;
        }

        // The player uses the interactable, and the game opens its panel under the HUD. The cube and the potential are
        // dropped with physics, and spawned bare they fall through the ground; the game closes the panel once the
        // player is out of reach of it, so they are held where they are. Opened as the server does on an interaction
        // (the runner is the host), since a spawned cube may not be under the crosshair.
        // A panel opened by a cube in place of its own interactable may need that interactable's state, which the game
        // throws on: a skip, since the panel can't be shown that way.
        private static IEnumerator Open(Harness h, PickupPickerController picker, Action<PickupPickerPanel> found, bool borrowed = false)
        {
            foreach (Rigidbody body in picker.GetComponentsInChildren<Rigidbody>())
            {
                body.velocity = Vector3.zero;
                body.isKinematic = true;
            }
            yield return h.StandInView(picker.gameObject, StandDistance);
            Interactor interactor = Harness.LocalBody.GetComponent<Interactor>();
            if (!interactor) throw h.Fail("the player body has no Interactor");
            // Every panel this opens is closed afterwards, set up before opening: the game can make a panel and then
            // throw while filling it in, and a panel left open would cover the scenarios after.
            HashSet<PickupPickerPanel> before = new HashSet<PickupPickerPanel>(Object.FindObjectsOfType<PickupPickerPanel>());
            h.OnCleanup(() =>
            {
                foreach (PickupPickerPanel made in Object.FindObjectsOfType<PickupPickerPanel>())
                {
                    if (!before.Contains(made))
                    {
                        Close(made);
                    }
                }
            });
            try
            {
                picker.OnInteractionBegin(interactor);
            }
            catch (Exception exception) when (borrowed)
            {
                throw h.Skip($"the game could not open the panel from a Command cube: {exception.GetType().Name} {exception.Message}");
            }
            yield return h.Until(() => picker.panelInstanceController, "the picker's panel", OpenTimeout);
            found(picker.panelInstanceController);
        }

        internal static void Close(PickupPickerPanel panel)
        {
            if (!panel) return;
            // The game's tooltip follows the selected button, and reads it after it is destroyed unless deselected.
            foreach (MPEventSystem events in MPEventSystem.readOnlyInstancesList)
            {
                if (events && events.currentSelectedGameObject && events.currentSelectedGameObject.transform.IsChildOf(panel.transform))
                {
                    events.SetSelectedGameObject(null);
                }
            }
            Object.Destroy(panel.gameObject);
        }

        internal static IEnumerator OpenStyled(Harness h, PickupPickerController picker, Action<PickerPanel> found)
        {
            PickupPickerPanel opened = null;
            yield return Open(h, picker, found => opened = found);
            PickerPanel panel = null;
            yield return h.Until(() => (panel = OpenPanel(opened)) != null && panel.Styled, "a restyled pick-an-item panel", OpenTimeout);
            found(panel);
        }

        // The mod's restyling of this scenario's panel, not of one an earlier scenario left closing.
        private static PickerPanel OpenPanel(PickupPickerPanel opened)
        {
            SevenUIController controller = SevenUIChecks.Controller;
            return controller ? controller.Pickers.Panels.FirstOrDefault(panel => panel.Alive && panel.Panel == opened) : null;
        }

        // Back where the first picker scenario on this stage stood, facing the same way: each cube is spawned ahead
        // of the player and the player then stands before it, so without this they walk on into the stage's walls.
        internal static IEnumerator GoHome(Harness h)
        {
            CharacterBody body = Harness.LocalBody;
            if (!body || !body.inputBank) throw h.Fail("the player has no body");
            if (homeStage != Stage.instance)
            {
                homeStage = Stage.instance;
                home = body.footPosition;
                homeLook = body.inputBank.aimOrigin + body.inputBank.aimDirection * HomeLookDistance;
                yield break;
            }
            h.Teleport(home);
            yield return h.Wait(TeleportSettleSeconds);
            yield return h.AimAt(homeLook);
        }

        // What the details show and why, for a failure: the option they name, by its place, and any option the game
        // counts as hovered, which the details follow (the real pointer resting on the grid, or a gamepad's selection).
        // The option whose details show, by its name; -1 for none.
        private static int ShownIndex(PickerPanel panel)
        {
            string name = panel.DetailsNameText ? panel.DetailsNameText.text : "";
            return panel.Buttons.ToList().FindIndex(option => option.Pickup != null && Language.GetString(option.Pickup.nameToken) == name);
        }

        private static string DetailsLook(PickerPanel panel)
        {
            string name = panel.DetailsNameText ? panel.DetailsNameText.text : "";
            int shown = ShownIndex(panel);
            string hovered = string.Join(", ", panel.Buttons.Select((option, i) => (option, i)).Where(entry => entry.option.Hovered)
                .Select(entry => $"{entry.i} ({Language.GetString(entry.option.Pickup.nameToken)})"));
            return $"\"{name}\" (option {shown} of {panel.Buttons.Count}; hovered: {(hovered.Length > 0 ? hovered : "none")})";
        }

        // As the grid opens: the details show the first item, or one that is hovered. The game puts the pointer in the
        // middle of the screen as a menu opens, where a small grid has a slot (the 10th of 12, in rows of six), and
        // selects the first option while it takes a gamepad to be in use, so both can hover an option at once.
        // The first item, or the hovered one. The runs' resting cursor sits at the screen's middle, which can fall on a
        // small slot as the panel opens; the game hovers it, and the details keep the last item hovered. The details
        // leave the first item only for a hovered one (PickerPanel.Update), so with none hovered now, the item they last
        // moved to counts. The hover itself is checked by picker_command_white.
        private static bool DetailsShowResting(PickerPanel panel)
        {
            List<int> hovered = Enumerable.Range(0, panel.Buttons.Count).Where(i => panel.Buttons[i].Hovered).ToList();
            if (hovered.Count > 0) return hovered.Any(i => DetailsShow(panel, i));
            int shown = panel.DetailsIndex;
            return DetailsShow(panel, 0) || shown > 0 && shown < panel.Buttons.Count && DetailsShow(panel, shown);
        }

        private static bool DetailsShow(PickerPanel panel, int index) =>
            panel.DetailsNameText && panel.DetailsNameText.text == Language.GetString(panel.Buttons[index].Pickup.nameToken);

        // Each card at least the canvas's width and all as wide, side by side without overlapping, with its item's name
        // and its stats' caption on one line (unless the screen is too narrow for that), inside the screen.
        private static string CardsAsCanvas(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            float width = panel.ShownCardWidth;
            if (width < PickerPanel.CardWidth - SizeTolerance)
                return $"the cards are {width:0.#} wide, narrower than the canvas's {PickerPanel.CardWidth:0.#}";
            for (int i = 0; i < panel.Buttons.Count; i++)
            {
                PickerButton card = panel.Buttons[i];
                RectTransform rect = (RectTransform)card.Button.transform;
                if (Mathf.Abs(rect.rect.width - width) > SizeTolerance)
                    return $"card {i} is {rect.rect.width:0.#} wide, not {width:0.#}";
                TMP_Text caption = card.Stats?.Caption;
                if (caption && caption.gameObject.activeInHierarchy && !panel.CardsNarrowed)
                {
                    caption.ForceMeshUpdate();
                    if (caption.textInfo.lineCount > 1)
                        return $"card {i}'s \"{caption.text}\" takes {caption.textInfo.lineCount} lines on a {width:0.#} card";
                }
                if (!card.Name || card.Name.text.Length == 0) return $"card {i} has no name";
                if (!card.Description || card.Description.text.Length == 0) return $"card {i} has no description";
                if (i > 0)
                {
                    RectTransform previous = (RectTransform)panel.Buttons[i - 1].Button.transform;
                    if (rect.anchoredPosition.x < previous.anchoredPosition.x + previous.rect.width)
                        return $"card {i} at {rect.anchoredPosition} overlaps card {i - 1} at {previous.anchoredPosition}";
                    if (Mathf.Abs(rect.anchoredPosition.y - previous.anchoredPosition.y) > SizeTolerance)
                        return $"card {i} at {rect.anchoredPosition} is not in a row with card {i - 1} at {previous.anchoredPosition}";
                }
            }
            return OnScreen(panel);
        }

        // Each slot the canvas's size on the flat panel, with the game's frame gone, the grid's own count left as the
        // game set it (at the panel's maxColumnCount, as columns, or as rows in LookingGlass's larger Command window),
        // the panel sized for the columns the grid actually lays the slots out in, all within the grid's area so none
        // run into the details under it.
        private static string GridAsCanvas(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            if (!panel.Source.Juice.Find(PickerPanel.BackdropName)) return "the panel has no backdrop";
            GridLayoutGroup grid = panel.Panel.gridlayoutGroup;
            // The game's columns, or fewer where the mod caps them (the item scrapper's, at six).
            int cap = panel.Source.ColumnCap;
            int wantColumns = cap > 0 ? Mathf.Clamp(Mathf.Min(panel.Source.MaxColumnCount, cap), 1, Mathf.Max(1, panel.Buttons.Count)) : panel.Panel.maxColumnCount;
            if (grid.constraintCount != wantColumns)
                return $"the grid's count is {grid.constraintCount}, not {wantColumns} (the game's {panel.Panel.maxColumnCount}, cap {cap})";
            float firstRow = ((RectTransform)panel.Buttons[0].Button.transform).anchoredPosition.y;
            int columns = panel.Buttons.TakeWhile(option =>
                Mathf.Abs(((RectTransform)option.Button.transform).anchoredPosition.y - firstRow) <= SizeTolerance).Count();
            if (panel.Columns != columns)
                return $"sized for {panel.Columns} columns, but the grid ({grid.constraint} {grid.constraintCount}) lays out {columns}";
            Rect area = panel.Panel.buttonContainer.rect;
            for (int i = 0; i < panel.Buttons.Count; i++)
            {
                RectTransform rect = (RectTransform)panel.Buttons[i].Button.transform;
                Vector2 first = ((RectTransform)panel.Buttons[i - i % columns].Button.transform).anchoredPosition;
                if (Mathf.Abs(rect.anchoredPosition.y - first.y) > SizeTolerance)
                    return $"slot {i} at {rect.anchoredPosition} is not in the row of slot {i - i % columns} at {first}, with {columns} columns";
                Vector2 low = rect.anchoredPosition - Vector2.Scale(rect.pivot, rect.rect.size);
                if (low.y < -area.height - SizeTolerance)
                    return $"slot {i} reaches {-low.y:0.#} down, past the grid's {area.height:0.#}";
                if (Mathf.Abs(rect.rect.width - panel.Source.GridSlotSize) > SizeTolerance ||
                    Mathf.Abs(rect.rect.height - panel.Source.GridSlotSize) > SizeTolerance)
                    return $"slot {i} is {rect.rect.size}, not {panel.Source.GridSlotSize:0.#} square (grid cell {grid.cellSize}, " +
                           $"{grid.constraint} {grid.constraintCount}, {panel.Columns} columns, grid on {grid.enabled}, panel {panel.MainPanel.rect.size})";
                Image frame = panel.Buttons[i].Button.image;
                if (frame && frame.sprite) return $"slot {i} still has the game's frame {frame.sprite.name}";
                // Its face draws in the item bar's slot grey: the button's tint, which multiplies it, is neutral.
                Color tint = frame ? frame.canvasRenderer.GetColor() : Color.clear;
                if (!frame || frame.color != Palette.ItemSlot || tint != Color.white)
                    return $"slot {i}'s face is {(frame ? frame.color.ToString() : "missing")} tinted {tint}, not {Palette.ItemSlot} untinted";
            }
            string centered = ScrollGridPlace(panel);
            if (centered != null) return centered;
            return OnScreen(panel);
        }

        private static string OnScreen(PickerPanel panel)
        {
            Canvas canvas = panel.MainPanel.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Rect screen = camera ? camera.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
            Vector3[] corners = new Vector3[4];
            panel.MainPanel.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                if (!screen.Contains(point)) return $"the panel's corner {point} is off the screen {screen}";
            }
            return null;
        }

        // The stats an option shows follow what picking it does to your stack, with two Alien Heads held: one less, under
        // the mod's caption, on a panel that takes the item (the Lemurian egg's); one more, under LookingGlass's caption,
        // on one that gives it, though LookingGlass counts one more only on Command's and the Void Potential's
        // (Fragment Potential's); the stack as held, without a caption, where nothing changes (Delusion's guess). The
        // panel is opened from a Command cube offering only Alien Head; one the mod leaves in the game's look skips.
        private static IEnumerator StatsByPanel(Harness h, string name, StackChange change)
        {
            ConfigEntry<bool> full = FullDescriptionSetting();
            if (full == null) throw h.Skip("full descriptions are LookingGlass's setting, and it is not installed");
            h.SetConfig(full, true);
            ConfigEntry<bool> calculations = LookingGlassSetting(StatsKey);
            if (calculations != null)
            {
                h.SetConfig(calculations, true);
            }
            string key = GameNames.PickerPanels.First(entry => entry.Name == name).Key;
            GameObject prefab;
            try
            {
                prefab = Addressables.LoadAssetAsync<GameObject>(key).WaitForCompletion();
            }
            catch (Exception exception)
            {
                throw h.Skip($"could not load {key}: {exception.Message}");
            }
            if (!prefab || !prefab.GetComponent<PickupPickerPanel>()) throw h.Skip($"{key} is not a pick-an-item panel");

            ItemDef item = RoR2Content.Items.AlienHead;
            const int Held = 2;
            Inventory inventory = Harness.LocalBody.master.inventory;
            int before = inventory.GetItemCountPermanent(item);
            for (int i = before; i < Held; i++)
            {
                inventory.GiveItemPermanent(item);
            }
            h.OnCleanup(() =>
            {
                while (inventory && inventory.GetItemCountPermanent(item) > before) inventory.RemoveItemPermanent(item);
            });
            int held = inventory.GetItemCountPermanent(item);

            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.panelPrefab = prefab;
            picker.SetOptionsServer(new[]
            {
                new PickupPickerController.Option { pickup = new UniquePickup(PickupCatalog.FindPickupIndex(item.itemIndex)), available = true },
            });
            PickupPickerPanel opened = null;
            yield return Open(h, picker, found => opened = found, true);
            PickerPanel panel = null;
            float until = Time.unscaledTime + StyleTimeout;
            while ((panel == null || !panel.Styled) && Time.unscaledTime < until)
            {
                panel = OpenPanel(opened);
                yield return null;
            }
            if (panel == null || !panel.Styled) throw h.Skip($"SevenUI leaves {name}'s panel in the game's look");
            yield return h.Until(() => panel.Buttons.Count == 1, () => $"{panel.Buttons.Count} options, not Alien Head alone");

            CharacterMaster master = Harness.LocalBody.master;
            string text = change == StackChange.Lose
                ? ItemStatsText.WithCaption(ScoreboardInspectScenarios.LookingGlassText(h, item, held - 1, master, false), PickupDescriptions.LoseCaption)
                : ScoreboardInspectScenarios.LookingGlassText(h, item, held, master, change == StackChange.Gain);
            ItemStatsText.Parts expected = ItemStatsText.Split(text);
            if (!expected.HasStats) throw h.Fail($"LookingGlass gave no stats for Alien Head: \"{text}\"");
            ItemStatsText.Parts shown = panel.Buttons[0].Parts;
            string shownValues = string.Join(", ", shown.Values);
            string expectedValues = string.Join(", ", expected.Values);
            if (shown.Caption != expected.Caption || shownValues != expectedValues)
            {
                throw h.Fail($"{name} shows \"{shown.Caption}\" {shownValues} for {held} Alien Heads held, not " +
                             $"\"{expected.Caption}\" {expectedValues} ({change})");
            }
            h.Log($"{name}: \"{shown.Caption}\" {shownValues} for {held} held");
            // The count shows once, as the slot's: LookingGlass's own "x2" is hidden.
            Transform lookingGlassCount = panel.Buttons[0].Button.transform.Find(PickerPanel.LookingGlassCountName);
            if (lookingGlassCount && lookingGlassCount.gameObject.activeInHierarchy)
                throw h.Fail($"LookingGlass's count \"{lookingGlassCount.GetComponent<TMP_Text>()?.text}\" shows beside the slot's");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("stats_" + name);
        }

        // One pick at the scrapper takes every stack of the item up to the scrapper's cap (ScrapperController
        // .maxItemsToScrapAtATime, 10), one scrap each: the strip says how many of the held stack it takes and gives that
        // much scrap. 12 held takes 10; 3 held takes all 3.
        private static IEnumerator ScrapperTakesStacks(Harness h)
        {
            const int Cap = 10;
            (ItemDef Item, int Held)[] held = { (RoR2Content.Items.Syringe, 12), (RoR2Content.Items.Bear, 3) };
            Inventory inventory = Harness.LocalBody.master.inventory;
            foreach ((ItemDef item, int count) in held)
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
                if (inventory.GetItemCountPermanent(item) != count) throw h.Fail($"holding {inventory.GetItemCountPermanent(item)} {item.name}, not {count}");
            }
            string key = GameNames.PickerPanels.First(entry => entry.Name == "scrapper").Key;
            GameObject prefab = Addressables.LoadAssetAsync<GameObject>(key).WaitForCompletion();
            if (!prefab || !prefab.GetComponent<PickupPickerPanel>()) throw h.Skip($"{key} is not a pick-an-item panel");
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.panelPrefab = prefab;
            picker.SetOptionsServer(held.Select(entry => new PickupPickerController.Option
            {
                pickup = new UniquePickup(PickupCatalog.FindPickupIndex(entry.Item.itemIndex)), available = true,
            }).ToArray());
            PickupPickerPanel opened = null;
            yield return Open(h, picker, found => opened = found, true);
            PickerPanel panel = null;
            yield return h.Until(() => (panel = OpenPanel(opened)) != null && panel.Styled && panel.Buttons.Count == held.Length,
                "the scrapper styled with its two options", OpenTimeout);
            for (int i = 0; i < held.Length; i++)
            {
                Exchange exchange = panel.Source.ExchangeOf(i);
                int taken = Mathf.Min(Cap, held[i].Held);
                if (exchange == null || exchange.Held != held[i].Held || exchange.ScrapCount != taken)
                    throw h.Fail($"scrapping {held[i].Held} {held[i].Item.name} gives x{exchange?.ScrapCount} of {exchange?.Held} held, not x{taken} of {held[i].Held}");
            }
            yield return h.Until(() => ExchangeChecks.Problem(panel) == null, () => ExchangeChecks.Problem(panel));
            int shown = panel.DetailsIndex;
            string sub = $"Scraps {Mathf.Min(Cap, held[shown].Held)} of your {held[shown].Held}";
            if (panel.Exchange.SubText.text != sub) throw h.Fail($"the strip says \"{panel.Exchange.SubText.text}\", not \"{sub}\"");
            string caption = panel.Buttons[shown].Parts.Caption;
            if (!string.IsNullOrEmpty(caption)) throw h.Fail($"the scrapper's stats have the caption \"{caption}\"; it takes the whole stack");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("takes_stacks");
        }

        // Two permanent, a temporary and an Ethereal (rented) stack of one item, a hallowed item and a hex (H4): the item
        // bar's slot counts all four stacks as the game does, the scoreboard row's total counts as the game's 50-item
        // Karma milestone does (permanent stacks, hallowed items but no hexes), and a Command option counts only the
        // permanent stacks, as LookingGlass does.
        private static IEnumerator CountsWithTemporaryAndEthereal(Harness h)
        {
            ItemDef item = RoR2Content.Items.Syringe;
            const int Permanent = 2;
            Inventory inventory = Harness.LocalBody.master.inventory;
            int before = inventory.GetItemCountPermanent(item);
            if (before > 0) inventory.RemoveItemPermanent(item, before);
            inventory.GiveItemPermanent(item, Permanent);
            inventory.GiveItemTemp(item.itemIndex, 1f);
            inventory.GiveItemRented(item.itemIndex, 1);
            ItemDef[] others =
            {
                ItemCatalog.allItemDefs.Where(each => each && each.tier == ItemTier.Cursed && !each.hidden).OrderBy(each => each.itemIndex).FirstOrDefault(),
                ItemCatalog.allItemDefs.Where(each => each && each.tier == ItemTier.Hex && !each.hidden).OrderBy(each => each.itemIndex).FirstOrDefault(),
            };
            foreach (ItemDef other in others.Where(each => each))
            {
                inventory.GiveItemPermanent(other, 1);
            }
            h.OnCleanup(() =>
            {
                if (!inventory) return;
                inventory.RemoveItemTemp(item.itemIndex, inventory.GetItemCountTemp(item.itemIndex));
                inventory.RemoveItemRented(item.itemIndex, inventory.GetItemCountRented(item.itemIndex));
                inventory.RemoveItemPermanent(item, inventory.GetItemCountPermanent(item));
                if (before > 0) inventory.GiveItemPermanent(item, before);
                foreach (ItemDef other in others.Where(each => each))
                {
                    inventory.RemoveItemPermanent(other, 1);
                }
            });
            const int Effective = Permanent + 2;
            yield return h.Until(() => inventory.GetItemCountEffective(item) == Effective,
                () => $"{item.name}'s effective count {inventory.GetItemCountEffective(item)}, not {Effective} (permanent " +
                      $"{inventory.GetItemCountPermanent(item)}, temporary {inventory.GetItemCountTemp(item.itemIndex)}, " +
                      $"Ethereal {inventory.GetItemCountRented(item.itemIndex)})");

            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            ItemSlot slot = null;
            yield return h.Until(() =>
                {
                    ItemIcon icon = hud.itemInventoryDisplay.GetComponentsInChildren<ItemIcon>().FirstOrDefault(each => each.itemIndex == item.itemIndex);
                    slot = icon ? icon.GetComponentInChildren<ItemSlot>(true) : null;
                    return slot && slot.Count && slot.Count.text == Effective.ToString();
                },
                () => $"the item bar's {item.name} count \"{(slot && slot.Count ? slot.Count.text : "none")}\", not \"{Effective}\"");

            // The milestone's rule, as RoR2.Karma.CollectLotsOfItems has it.
            int karma = inventory.itemAcquisitionOrder
                .Select(index => (index, def: ItemCatalog.GetItemDef(index)))
                .Where(each => each.def && each.def.tier != ItemTier.Hex && each.def.tier != ItemTier.NoTier && !each.def.hidden && !each.def.isConsumed)
                .Sum(each => inventory.GetItemCountPermanent(each.index));
            yield return ScoreboardSetUp.Open(h);
            ScoreboardRow row = null;
            string total = null;
            yield return h.Until(() =>
                {
                    row = SevenUIChecks.HudRoot(h).GetComponentsInChildren<ScoreboardRow>()
                        .FirstOrDefault(each => each.Strip && each.Strip.master == Harness.LocalBody.master);
                    if (!row || !row.Counts) return false;
                    System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(row.Counts.text, @"^<b><color=#[0-9A-Fa-f]{6}>(\d+)");
                    total = match.Success ? match.Groups[1].Value : row.Counts.text;
                    return total == karma.ToString();
                },
                () => $"the scoreboard row's total {total}, not {karma} as the 50-item Karma milestone counts " +
                      $"(row counts \"{(row && row.Counts ? row.Counts.text : "")}\")");
            HUD.SetScoreboardActive(LocalUserManager.GetFirstLocalUser(), false, EScoreboardDeactivateReturnContext.Game);
            yield return h.Wait(SettleSeconds);

            yield return GoHome(h);
            PickupPickerController command = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            command.SetOptionsFromPickupForCommandArtifact(new UniquePickup(PickupCatalog.FindPickupIndex(item.itemIndex)));
            PickerPanel panel = null;
            yield return OpenStyled(h, command, found => panel = found);
            PickerButton option = panel.Buttons.FirstOrDefault(button => button.Pickup != null && button.Pickup.itemIndex == item.itemIndex);
            if (option == null || !option.Count) throw h.Fail($"Command for {item.name} has no option with a count for it");
            yield return h.Until(() => option.Count.text == Permanent.ToString(),
                () => $"{item.name}'s Command count \"{option.Count.text}\", not \"{Permanent}\" for its permanent stacks");
        }

        // An option the game locks (its picture a padlock) shows no count, though its item is held, as LookingGlass's
        // count shows none there; an open option shows its count, even for one. LookingGlass's own count, turned on again as it does
        // when the game sets the options again, is hidden again.
        private static IEnumerator CountHiddenOnLockedOptions(Harness h)
        {
            ItemDef open = RoR2Content.Items.Syringe;
            ItemDef locked = RoR2Content.Items.Feather;
            Inventory inventory = Harness.LocalBody.master.inventory;
            (ItemDef item, int count)[] held = { (open, 1), (locked, 3) };
            foreach ((ItemDef item, int count) in held)
            {
                int before = inventory.GetItemCountPermanent(item);
                inventory.GiveItemPermanent(item, count);
                h.OnCleanup(() =>
                {
                    if (inventory) inventory.RemoveItemPermanent(item, inventory.GetItemCountPermanent(item) - before);
                });
            }
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.SetOptionsServer(new[]
            {
                new PickupPickerController.Option { pickup = new UniquePickup(PickupCatalog.FindPickupIndex(open.itemIndex)), available = true },
                new PickupPickerController.Option { pickup = new UniquePickup(PickupCatalog.FindPickupIndex(locked.itemIndex)), available = false },
            });
            PickerPanel panel = null;
            yield return OpenStyled(h, picker, found => panel = found);
            PickerButton openButton = panel.Buttons.FirstOrDefault(button => button.Pickup != null && button.Pickup.itemIndex == open.itemIndex);
            PickerButton lockedButton = panel.Buttons.FirstOrDefault(button => button.Pickup != null && button.Pickup.itemIndex == locked.itemIndex);
            if (openButton == null || lockedButton == null || !openButton.Count || !lockedButton.Count) throw h.Fail("the two options have no counts");
            yield return h.Until(() => openButton.Count.text == "1" && lockedButton.Count.text == "",
                () => $"counts \"{openButton.Count.text}\" on the open option (1 held) and \"{lockedButton.Count.text}\" on the locked one, not 1 and none");
            Transform lookingGlass = openButton.Button.transform.Find(PickerPanel.LookingGlassCountName);
            if (lookingGlass)
            {
                lookingGlass.gameObject.SetActive(true);
                yield return h.Until(() => !lookingGlass.gameObject.activeSelf, "LookingGlass's count hidden again after it was turned on");
            }
            yield return h.Screenshot("locked_option");
        }

        // With none of an offered item held but items tied to it by void corruption, the option's count shows how many
        // of those are held, in their color, as LookingGlass's own count (which SevenUI hides) does: Polylutes held
        // over Ukulele, in the void color, and Ukuleles held over Polylute, in the uncommon tier's. Opened from
        // Command for the offered item, whose group holds it.
        private static IEnumerator CorruptionCount(Harness h, ItemDef offered, ItemDef held, int count, Color color)
        {
            if (!offered || !held) throw h.Skip("the items' expansion isn't loaded");
            Inventory inventory = Harness.LocalBody.master.inventory;
            int before = inventory.GetItemCountPermanent(held);
            int offeredBefore = inventory.GetItemCountPermanent(offered);
            if (offeredBefore > 0) inventory.RemoveItemPermanent(offered, offeredBefore);
            inventory.GiveItemPermanent(held, count);
            h.OnCleanup(() =>
            {
                if (!inventory) return;
                inventory.RemoveItemPermanent(held, count);
                if (offeredBefore > 0) inventory.GiveItemPermanent(offered, offeredBefore);
            });
            // Giving a plain item while its void item is held corrupts it, so only the corruption's own pair is set up.
            yield return h.Wait(SettleSeconds);
            int total = inventory.GetItemCountPermanent(held);
            yield return GoHome(h);
            PickupPickerController command = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            command.SetOptionsFromPickupForCommandArtifact(new UniquePickup(PickupCatalog.FindPickupIndex(offered.itemIndex)));
            PickerPanel panel = null;
            yield return OpenStyled(h, command, found => panel = found);
            PickerButton option = panel.Buttons.FirstOrDefault(button => button.Pickup != null && button.Pickup.itemIndex == offered.itemIndex);
            if (option == null) throw h.Skip($"Command for {offered.name} doesn't offer it");
            if (!option.Count) throw h.Fail($"{offered.name}'s option has no count");
            string expected = total.ToString();
            yield return h.Until(() => option.Count.text == expected && SevenUIChecks.Near(option.Count.color, color),
                () => $"{offered.name}'s count \"{option.Count.text}\" in {option.Count.color}, not \"{expected}\" in {color} " +
                      $"for {total} {held.name} held");
            Transform lookingGlassCount = option.Button.transform.Find(PickerPanel.LookingGlassCountName);
            if (lookingGlassCount && lookingGlassCount.gameObject.activeInHierarchy) throw h.Fail("LookingGlass's own count shows too");
            // I2: the void corner and "Corrupted by <void item>" on an item a held void item would corrupt; no corner and
            // "Corrupts your <item> x<count>" on a void item that would corrupt held items. The line stays out of the
            // shown description when LookingGlass's own note says it.
            string heldName = Language.GetString(held.nameToken);
            bool corrupted = ContagiousItemManager.GetTransformedItemIndex(offered.itemIndex) == held.itemIndex;
            // A void option says it in its own void sentence, in place of the game's "Corrupts all Ukuleles".
            string line = corrupted ? "Corrupted by " + heldName : "Corrupts your " + heldName + " x" + total;
            yield return h.Until(() => option.CorruptMark && option.CorruptMark.enabled == corrupted &&
                                       (corrupted ? option.CorruptionLine.Contains(line) && option.ShownDescription.Contains(line) != option.LookingGlassNote
                                           : option.CorruptionLine.Length == 0 && option.Corrupts == line &&
                                             option.ShownDescription.Contains("<style=cIsVoid>" + line + "</style>") &&
                                             !option.ShownDescription.Contains("Corrupts all")),
                () => $"{offered.name}'s corner {(option.CorruptMark && option.CorruptMark.enabled ? "shown" : "hidden")} and line " +
                      $"\"{option.CorruptionLine}\" (description \"{option.ShownDescription}\"), not {(corrupted ? "shown" : "hidden")} and \"{line}\"");
            // Shown where the player reads it: on the card, or in the grid's details once the option is hovered.
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            GameObject hovered = option.Button.gameObject;
            ExecuteEvents.Execute(hovered, pointer, ExecuteEvents.pointerEnterHandler);
            h.OnCleanup(() =>
            {
                if (hovered) ExecuteEvents.Execute(hovered, pointer, ExecuteEvents.pointerExitHandler);
            });
            string Shown() => panel.Cards ? (option.Description ? option.Description.text : "") :
                panel.DetailsDescriptionText ? panel.DetailsDescriptionText.text : "";
            // With LookingGlass's full descriptions, its own note says it, in the void color, in place of the line.
            string note = "Has been corrupted by: " + heldName;
            yield return h.Until(() => option.LookingGlassNote
                    ? Shown().Contains(note) && Shown().Contains(ColorUtility.ToHtmlStringRGB(Palette.CountVoid)) && !Shown().Contains(line + "</color>")
                    : Shown().Contains(line),
                () => $"{offered.name}'s shown description \"{Shown()}\" without \"{(option.LookingGlassNote ? note : line)}\"");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("corruption_" + offered.name);
        }

        // The Lemurian egg's panel, opened from a Command cube given it and these options (none for an egg with no items to
        // give). The game's panel makes no check for no options, so it opens as an empty panel.
        private static IEnumerator OpenEgg(Harness h, int itemCount, Action<PickupPickerPanel> found)
        {
            string key = GameNames.PickerPanels.First(entry => entry.Name == "lemurian_egg").Key;
            GameObject prefab;
            try
            {
                prefab = Addressables.LoadAssetAsync<GameObject>(key).WaitForCompletion();
            }
            catch (Exception exception)
            {
                throw h.Skip($"could not load {key}: {exception.Message}");
            }
            if (!prefab || !prefab.GetComponent<PickupPickerPanel>()) throw h.Skip($"{key} is not a pick-an-item panel");
            PickupPickerController.Option[] items = ItemCatalog.allItemDefs
                .Where(item => item.tier == ItemTier.Tier1 && !item.hidden && !item.ContainsTag(ItemTag.WorldUnique))
                .Select(item => PickupCatalog.FindPickupIndex(item.itemIndex))
                .Where(pickup => pickup != PickupIndex.none)
                .Take(itemCount)
                .Select(pickup => new PickupPickerController.Option { pickup = new UniquePickup(pickup), available = true })
                .ToArray();
            if (items.Length < itemCount) throw h.Skip($"the game has fewer than {itemCount} common items");
            yield return GoHome(h);
            PickupPickerController picker = h.SpawnPrefab<PickupPickerController>(GameNames.CommandCube);
            picker.panelPrefab = prefab;
            picker.SetOptionsServer(items);
            h.Log($"lemurian_egg: panel with {items.Length} options");
            yield return Open(h, picker, found, true);
        }

        private static IEnumerator OpenEggStyled(Harness h, int itemCount, Action<PickerPanel> found)
        {
            PickupPickerPanel opened = null;
            yield return OpenEgg(h, itemCount, made => opened = made);
            PickerPanel panel = null;
            yield return h.Until(() => (panel = OpenPanel(opened)) != null && panel.Styled, "a restyled egg panel", OpenTimeout);
            found(panel);
        }

        // An egg with no items opens the panel with a message and Cancel, not an empty grid, in the flat look.
        private static IEnumerator EggEmpty(Harness h)
        {
            PickerPanel panel = null;
            yield return OpenEggStyled(h, 0, found => panel = found);
            yield return h.Until(() => EmptyAsDesigned(panel) == null, () => EmptyAsDesigned(panel));
            yield return h.Wait(SettleSeconds);
            string shown = EmptyAsDesigned(panel);
            if (shown != null) throw h.Fail(shown);
            PickupPickerPanel opened = panel.Panel;
            yield return CaptureLooks(h, panel);
            // Back in the flat look after the toggle round trip, with the message made again. The styler makes a new
            // PickerPanel for the game's panel when the flat look comes back, so it is looked up again.
            panel = OpenPanel(opened);
            if (panel == null) throw h.Fail("after FlatPanels went off and on, the panel was not restyled");
            shown = EmptyAsDesigned(panel);
            if (shown != null) throw h.Fail("after FlatPanels went off and on, " + shown);
        }

        // The same panel given items after it showed none: the message and the empty layout are gone, no part of them
        // left over, and given none again they come back.
        private static IEnumerator EggEmptyThenItems(Harness h)
        {
            PickerPanel panel = null;
            yield return OpenEggStyled(h, 0, found => panel = found);
            yield return h.Until(() => EmptyAsDesigned(panel) == null, () => EmptyAsDesigned(panel));
            PickupPickerPanel opened = panel.Panel;
            PickupPickerController.Option[] items = ItemCatalog.allItemDefs
                .Where(item => item.tier == ItemTier.Tier1 && !item.hidden && !item.ContainsTag(ItemTag.WorldUnique))
                .Select(item => PickupCatalog.FindPickupIndex(item.itemIndex))
                .Where(pickup => pickup != PickupIndex.none)
                .Take(FewOptions)
                .Select(pickup => new PickupPickerController.Option { pickup = new UniquePickup(pickup), available = true })
                .ToArray();
            if (items.Length < FewOptions) throw h.Skip("the game has too few common items");
            opened.SetPickupOptions(items);
            yield return h.Until(() => OpenPanel(opened) is PickerPanel again && again.Styled && !again.Empty && again.Buttons.Count == items.Length,
                "the panel restyled with its items", OpenTimeout);
            yield return h.Wait(SettleSeconds);
            string left = NoEmptyMessage(opened);
            if (left != null) throw h.Fail("with items again, " + left);
            yield return h.Screenshot("items_after_empty");
            opened.SetPickupOptions(new PickupPickerController.Option[0]);
            yield return h.Until(() => OpenPanel(opened) is PickerPanel again && again.Styled && again.Empty && EmptyAsDesigned(again) == null,
                "the empty panel again", OpenTimeout);
        }

        // An egg with items shows them, and no empty message anywhere.
        private static IEnumerator EggWithItems(Harness h)
        {
            PickerPanel panel = null;
            yield return OpenEggStyled(h, FewOptions, found => panel = found);
            yield return h.Wait(SettleSeconds);
            if (panel.Empty) throw h.Fail("a panel with options is styled as empty");
            if (panel.Buttons.Count != FewOptions) throw h.Fail($"the panel has {panel.Buttons.Count} option buttons, not {FewOptions}");
            string left = NoEmptyMessage(panel.Panel);
            if (left != null) throw h.Fail(left);
            if (!panel.Panel.buttonContainer.gameObject.activeSelf) throw h.Fail("the options' grid is turned off");
            yield return h.Screenshot("with_items");
        }

        // With FlatPanels off the panel with no items is the game's own, empty panel; on, it is the flat one with its message.
        private static IEnumerator EggEmptyFlatPanelsOff(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            h.OnCleanup(() => h.SetConfig(settings.FlatPanels, true));
            PickupPickerPanel opened = null;
            yield return OpenEgg(h, 0, made => opened = made);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it opened");
            string left = MarksLeft(opened);
            if (left.Length > 0) throw h.Fail($"with FlatPanels off, the panel with no items has the mod's {left}");
            if (OpenPanel(opened) != null) throw h.Fail("with FlatPanels off, the panel with no items is restyled");
            if (!opened.buttonContainer.gameObject.activeSelf) throw h.Fail("with FlatPanels off, the game's grid is turned off");
            yield return h.Screenshot("empty_off");
            h.SetConfig(settings.FlatPanels, true);
            yield return h.Until(() => OpenPanel(opened) is PickerPanel again && again.Styled && EmptyAsDesigned(again) == null,
                "the panel with no items restyled with FlatPanels on", OpenTimeout);
            yield return h.Screenshot("empty_on");
        }

        // No part of the empty look is under the panel: no message, and the grid is the game's.
        // Null when a scrolling grid (the scrappers', the CHEF's) sits centered in its panel, with its padding inside the
        // scroll view on every side, so a slot's hover outline at the edge shows whole, and its first slot at the top
        // left of that padding: a short last row starts where the full rows do.
        internal static string ScrollGridPlace(PickerPanel panel)
        {
            int pad = panel.Source.GridPadding;
            if (pad <= 0 || panel.Buttons.Count == 0) return null;
            RectTransform main = panel.MainPanel;
            RectTransform view = (RectTransform)panel.Source.ButtonContainer.parent;
            Rect viewRect = RectIn(main, view);
            if (Mathf.Abs(viewRect.center.x - main.rect.center.x) > SizeTolerance)
                return $"the grid {viewRect} isn't centered in the panel {main.rect}";
            Rect first = RectIn(main, (RectTransform)panel.Buttons[0].Button.transform);
            Rect container = RectIn(main, panel.Source.ButtonContainer);
            if (Mathf.Abs(first.xMin - container.xMin - pad) > SizeTolerance || Mathf.Abs(container.yMax - first.yMax - pad) > SizeTolerance)
                return $"the first slot {first} isn't {pad} inside the grid's top left {container}";
            // As wide as its columns, so a single short row sits centered rather than at the left of an empty grid.
            int full = panel.Columns;
            float wantWidth = full * panel.Source.GridSlotSize + (full - 1) * panel.Source.GridSlotGap + 2f * pad;
            if (Mathf.Abs(viewRect.width - wantWidth) > SizeTolerance)
                return $"the grid is {viewRect.width:0.#} wide, not the {wantWidth:0.#} of its {full} columns and its padding";
            return null;
        }

        private static Rect RectIn(RectTransform root, RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static string NoEmptyMessage(PickupPickerPanel panel)
        {
            Transform message = panel.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == PickerPanel.EmptyMessageName);
            return message ? $"the panel still has the empty message \"{message.name}\"" : null;
        }

        // What differs from the empty panel's design, or null: in the flat look (the panel, its header strip and its title),
        // "No items to offer" in grey inside the panel, the outlined Cancel button inside it, and no grid taking space.
        private static string EmptyAsDesigned(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel was closed";
            if (!panel.Styled) return "the panel is not styled";
            if (!panel.Empty) return "the panel is not styled as empty";
            if (panel.Cards) return "the panel with no items is styled as cards";
            Transform root = panel.Panel.transform;
            Transform[] parts = root.GetComponentsInChildren<Transform>(true);
            if (!parts.Any(part => part.name == PickerPanel.BackdropName && part.gameObject.activeInHierarchy)) return "the panel has no flat backdrop";
            if (!parts.Any(part => part.name == "SevenUIPickerStrip" && part.gameObject.activeInHierarchy)) return "the panel has no header strip";
            if (parts.Any(part => part.name == PickerPanel.SlotName || part.name == PickerPanel.CardName || part.name == PickerPanel.DetailsName))
            {
                return "the panel with no items has slots, cards or details";
            }
            if (panel.Buttons.Count != 0) return $"the panel has {panel.Buttons.Count} option buttons";
            if (panel.Panel.buttonContainer.gameObject.activeSelf) return "the game's empty grid is still turned on, taking space";

            TMP_Text message = panel.EmptyMessage;
            if (!message) return "there is no empty message";
            if (!message.gameObject.activeInHierarchy) return "the empty message is hidden";
            if (message.text != PickerPanel.EmptyMessageText) return $"the empty message reads \"{message.text}\"";
            if (message.color != Palette.HeaderText) return $"the empty message is {message.color}, not the grey {Palette.HeaderText}";
            if (parts.Count(part => part.name == PickerPanel.EmptyMessageName) != 1) return "the empty message is there more than once";
            RectTransform main = panel.MainPanel;
            string outside = OutsidePanel(main, message.rectTransform, "the empty message");
            if (outside != null) return outside;
            // The message fits its box: its text's height is the box's, and the box lies under the strip.
            float needed = message.GetPreferredValues(message.text, message.rectTransform.rect.width, 0f).y;
            if (needed > message.rectTransform.rect.height + SizeTolerance) return $"the empty message needs {needed} high, in a box {message.rectTransform.rect.height}";
            float expectedHeight = PickerPanel.StripHeight + PickerPanel.PartGap + needed + PickerPanel.PaddingBottom;
            if (Mathf.Abs(main.rect.height - expectedHeight) > SizeTolerance)
            {
                return $"the panel is {main.rect.height} high, not {expectedHeight}: an empty grid takes space, or the message does not";
            }
            if (Mathf.Abs(main.rect.width - PickerPanel.MinPanelWidth) > SizeTolerance) return $"the panel is {main.rect.width} wide, not {PickerPanel.MinPanelWidth}";

            PickerButton cancel = panel.Cancel;
            if (cancel == null || !cancel.Button) return "the Cancel button is not styled";
            if (!cancel.Button.gameObject.activeInHierarchy) return "the Cancel button is hidden";
            if (!cancel.RestOutline || !cancel.RestOutline.enabled) return "the Cancel button has no outline";
            // Cancel hangs under the panel, so only its sides are held to the panel's.
            return OutsidePanel(main, (RectTransform)cancel.Button.transform, "the Cancel button", false);
        }

        // Whether the part's corners are within the panel's sides, and its top and bottom too if asked.
        private static string OutsidePanel(RectTransform main, RectTransform part, string what, bool vertical = true)
        {
            Vector3[] corners = new Vector3[4];
            part.GetWorldCorners(corners);
            Rect bounds = main.rect;
            foreach (Vector3 corner in corners)
            {
                Vector3 local = main.InverseTransformPoint(corner);
                if (local.x < bounds.xMin - SizeTolerance || local.x > bounds.xMax + SizeTolerance)
                {
                    return $"{what} is at x {local.x}, outside the panel's {bounds.xMin} to {bounds.xMax}";
                }
                if (vertical && (local.y < bounds.yMin - SizeTolerance || local.y > bounds.yMax + SizeTolerance))
                {
                    return $"{what} is at y {local.y}, outside the panel's {bounds.yMin} to {bounds.yMax}";
                }
            }
            return null;
        }

        // Both looks: with the mod's settings off the panel is the game's again, without the mod's parts.
        private static IEnumerator CaptureLooks(Harness h, PickerPanel panel)
        {
            yield return h.Screenshot("sevenui");
            if (!panel.Alive) throw h.Fail("the game closed the panel before its screenshot");
            PickupPickerPanel opened = panel.Panel;
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            h.SetConfig(settings.BarlowFont, false);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it went back to its own look");
            Transform panelRoot = opened.transform;
            string left = string.Join(", ", panelRoot.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(SevenUIPrefix)).Select(part => part.name).Distinct());
            if (left.Length > 0) throw h.Fail($"the game's look still has the mod's {left}");
            yield return h.Screenshot("vanilla");
            h.SetConfig(settings.FlatPanels, true);
            h.SetConfig(settings.BarlowFont, true);
            yield return h.Until(() => OpenPanel(opened) is PickerPanel again && again.Styled, "the panel restyled again", OpenTimeout);
            yield return h.Wait(SettleSeconds);
        }
    }
}
