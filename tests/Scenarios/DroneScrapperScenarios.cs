using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SevenUI.Tests
{
    // The Drone Scrapper's panel (DLC3), restyled as the other pick-an-item panels are. The player uses a scrapper, and
    // the options it offers are then replaced by drones made up here (SetOptionsServer, as the game does when the
    // player's drones change), so the panel shows a set number of them without the player owning any. Part of the
    // pickers suite (PickerScenarios.All).
    internal static class DroneScrapperScenarios
    {
        private const string PanelKey = "RoR2/DLC3/DroneScrapper/DroneScrapperPickerPanel.prefab";
        private const string SevenUIPrefix = "SevenUI";
        private const float OpenTimeout = 5f;
        private const float SettleSeconds = 0.6f;
        private const float StandDistance = 2f;
        private const int FewOptions = 3;
        private const int ManyOptions = 9;
        // The drones' bodies, by prefab name: the Incinerator Drone and the Gunner Drone.
        private const string IncineratorBody = "FlameDroneBody";
        private const string GunnerBody = "Drone1Body";
        // In HUD units: how far outside the panel a part may reach.
        private const float EdgeTolerance = 1f;

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "picker_drone_scrapper_few", Stages.TitanicPlains, h => Opened(h, FewOptions));
            yield return new Scenario(1, "picker_drone_scrapper_many", Stages.TitanicPlains, h => Opened(h, ManyOptions));
            yield return new Scenario(1, "picker_drone_scrapper_options_change", Stages.TitanicPlains, OptionsChange);
            yield return new Scenario(1, "picker_drone_scrapper_flat_panels_off", Stages.TitanicPlains, FlatPanelsOff);
            yield return new Scenario(1, "picker_drone_scrapper_upgraded_scrap", Stages.TitanicPlains, UpgradedScrap);
        }

        // As many options as asked for: the drones the game can scrap, over again if there are fewer.
        private static DroneScrapperPickerController.Option[] Options(Harness h, int count)
        {
            List<DroneDef> drones = DroneCatalog.allDroneDefs.Where(drone => drone && drone.canScrap && !string.IsNullOrEmpty(drone.nameToken)).ToList();
            if (drones.Count == 0) throw h.Skip("the game has no drone to scrap");
            return Enumerable.Range(0, count).Select(i => new DroneScrapperPickerController.Option
            {
                networkID = new NetworkInstanceId((uint)(i + 1)),
                isCarryingItems = i % 2 == 1,
                droneIndex = drones[i % drones.Count].droneIndex,
            }).ToArray();
        }

        // An Incinerator Drone combined from two (one upgrade) gives two scrap of the Incinerator's own tier, not a tier
        // higher: the game takes the tier from the drone's DroneDef and the count from its upgrades
        // (DroneScrapperController.BeginScrapping). Each option's strip is checked against that, worked out here from
        // the game's own catalog rather than from the mod's.
        private static IEnumerator UpgradedScrap(Harness h)
        {
            DroneDef incinerator = DroneCatalog.allDroneDefs.FirstOrDefault(drone => drone && drone.bodyPrefab && drone.bodyPrefab.name == IncineratorBody);
            DroneDef gunner = DroneCatalog.allDroneDefs.FirstOrDefault(drone => drone && drone.bodyPrefab && drone.bodyPrefab.name == GunnerBody);
            if (!incinerator || !gunner) throw h.Skip("the Incinerator or Gunner Drone isn't in the catalog");
            h.Log($"Incinerator Drone tier {incinerator.tier}, Gunner Drone tier {gunner.tier}");
            DroneScrapperPickerController.Option[] options =
            {
                new DroneScrapperPickerController.Option { networkID = new NetworkInstanceId(1), droneIndex = incinerator.droneIndex, droneUpgradeCount = 1 },
                new DroneScrapperPickerController.Option { networkID = new NetworkInstanceId(2), droneIndex = incinerator.droneIndex },
                new DroneScrapperPickerController.Option { networkID = new NetworkInstanceId(3), droneIndex = gunner.droneIndex, droneUpgradeCount = 2 },
            };
            DroneScrapperPickerController picker = null;
            DroneScrapperPickerPanel opened = null;
            yield return Open(h, 1, (made, panel) => { picker = made; opened = panel; });
            picker.SetOptionsServer(options);
            PickerPanel styled = null;
            yield return h.Until(() => (styled = Styled(opened)) != null && styled.Styled && styled.Buttons.Count == options.Length,
                "the panel restyled with the three drones", OpenTimeout);
            // What each option trades for, as the strip would show it, against the game's rule.
            for (int i = 0; i < options.Length; i++)
            {
                DroneDef drone = DroneCatalog.GetDroneDef(options[i].droneIndex);
                PickupDef scrap = PickupCatalog.GetPickupDef(PickupCatalog.FindScrapIndexForItemTier(drone.tier));
                int count = 1 << options[i].droneUpgradeCount;
                Exchange exchange = styled.Source.ExchangeOf(i);
                if (exchange == null || exchange.Scrap != scrap || exchange.ScrapCount != count)
                    throw h.Fail($"option {i} ({drone.name}, {options[i].droneUpgradeCount} upgrades) trades for " +
                                 $"{exchange?.Scrap?.internalName ?? "nothing"} x{exchange?.ScrapCount}, not {scrap.internalName} x{count}");
                h.Log($"{drone.name} with {options[i].droneUpgradeCount} upgrades -> {Language.GetString(scrap.nameToken)} x{count}");
            }
            // The strip for the option the details show (the game's pointer, in the middle of the screen, may hover one).
            yield return h.Until(() => ExchangeChecks.Problem(styled) == null, () => ExchangeChecks.Problem(styled), OpenTimeout);
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("upgraded");
        }

        // Uses a scrapper and waits for its panel, which is then given this many options.
        private static IEnumerator Open(Harness h, int count, Action<DroneScrapperPickerController, DroneScrapperPickerPanel> found)
        {
            try
            {
                if (!Addressables.LoadAssetAsync<GameObject>(PanelKey).WaitForCompletion()) throw h.Skip($"{PanelKey} loaded as nothing");
            }
            catch (Exception exception) when (!(exception is ScenarioSkipped))
            {
                throw h.Skip($"could not load {PanelKey}: {exception.Message} (the Drone Scrapper needs Alloyed Collective's content)");
            }
            DroneScrapperPickerController picker = null;
            yield return PickerScenarios.GoHome(h);
            picker = h.SpawnPrefab<DroneScrapperPickerController>(DroneScrapping.Prefab);
            h.OnCleanup(() =>
            {
                if (picker)
                {
                    NetworkServer.Destroy(picker.gameObject);
                }
            });
            yield return h.StandBefore(picker.gameObject, StandDistance);
            Interactor interactor = Harness.LocalBody.GetComponent<Interactor>();
            if (!interactor) throw h.Fail("the player body has no Interactor");
            HashSet<DroneScrapperPickerPanel> before = new HashSet<DroneScrapperPickerPanel>(Object.FindObjectsOfType<DroneScrapperPickerPanel>());
            h.OnCleanup(() =>
            {
                foreach (DroneScrapperPickerPanel made in Object.FindObjectsOfType<DroneScrapperPickerPanel>())
                {
                    if (!before.Contains(made))
                    {
                        Close(made);
                    }
                }
            });
            picker.OnInteractionBegin(interactor);
            DroneScrapperPickerPanel opened = null;
            yield return h.Until(() => (opened = Object.FindObjectsOfType<DroneScrapperPickerPanel>().FirstOrDefault(panel => !before.Contains(panel))) != null,
                "the Drone Scrapper's panel", OpenTimeout);
            picker.SetOptionsServer(Options(h, count));
            found(picker, opened);
        }

        private static void Close(DroneScrapperPickerPanel panel)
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

        // The mod's restyling of this scenario's panel.
        private static PickerPanel Styled(DroneScrapperPickerPanel opened)
        {
            SevenUIController controller = SevenUIChecks.Controller;
            return controller ? controller.DroneScrapper.Panels.FirstOrDefault(panel => panel.Alive && panel.Component == opened) : null;
        }

        private static IEnumerator Opened(Harness h, int count)
        {
            DroneScrapperPickerPanel opened = null;
            yield return Open(h, count, (picker, panel) => opened = panel);
            yield return h.Until(() => Styled(opened) is PickerPanel panel && panel.Styled && panel.Buttons.Count == count && AsDesigned(panel, count) == null,
                () => Styled(opened) is PickerPanel panel ? AsDesigned(panel, count) ?? "the panel is not restyled yet" : "the panel is not restyled", OpenTimeout);
            PickerPanel styled = Styled(opened);
            yield return h.Wait(SettleSeconds);
            string shown = AsDesigned(styled, count);
            if (shown != null) throw h.Fail(shown);
            yield return HoverShowsColor(h, styled);
            yield return IconRowShows(h, styled);
            // The first option selected and the last hovered, each of which the game marks with its own art.
            string slots = Slots(styled);
            if (slots != null) throw h.Fail($"with option 0 selected and option {styled.Buttons.Count - 1} hovered, {slots}");
            yield return h.Screenshot("sevenui");
        }

        // The options change while the panel is open, as the game re-sends them when the player's drones change: more of
        // them, then none, then a few again, each as the panel's look for that many.
        private static IEnumerator OptionsChange(Harness h)
        {
            DroneScrapperPickerController picker = null;
            DroneScrapperPickerPanel opened = null;
            yield return Open(h, FewOptions, (made, panel) => { picker = made; opened = panel; });
            foreach (int count in new[] { ManyOptions, 0, FewOptions })
            {
                picker.SetOptionsServer(Options(h, count));
                int expected = count;
                yield return h.Until(() => Styled(opened) is PickerPanel panel && panel.Styled && panel.Buttons.Count == expected &&
                                           (expected == 0 ? EmptyAsDesigned(panel) : AsDesigned(panel, expected)) == null,
                    () => Styled(opened) is PickerPanel panel ? (expected == 0 ? EmptyAsDesigned(panel) : AsDesigned(panel, expected)) ?? "not restyled" : "the panel is not restyled",
                    OpenTimeout);
                yield return h.Screenshot($"options_{count}");
            }
        }

        // With no drones the panel shows its message and Cancel, and the game's scroll view and details are turned off.
        private static string EmptyAsDesigned(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            if (!panel.Empty) return "the panel with no options is not the empty look";
            if (!panel.EmptyMessage || panel.EmptyMessage.text != PickerPanel.EmptyMessageText) return "the empty message is missing";
            if (panel.Source.ContentRoot.gameObject.activeSelf) return "the game's scroll view is still turned on, taking space";
            return null;
        }

        // What differs from the design, or null: the look as the other pickers' (cards for a few, a grid for more, the
        // game's art hidden, the mod's parts on each option), and the game's own buttons, navigation and scrolling working.
        // Any drone panel: the Remote Operation one's undiscovered and unaffordable drones can't be pressed, as in the
        // game, so they pass when pressable is false.
        internal static string AsDesigned(PickerPanel panel, int count, bool pressable = true)
        {
            if (!panel.Alive) return "the panel closed";
            if (panel.Buttons.Count != count) return $"{panel.Buttons.Count} options are styled, not {count}";
            // The scrapper is a grid whatever the number of options.
            const bool cards = false;
            if (panel.Cards) return $"{count} options are cards, not a grid";
            Component game = panel.Component;
            RectTransform buttons = panel.Source.ButtonContainer;
            RectTransform main = panel.MainPanel;
            if (main.rect.width <= 0f || main.rect.height <= 0f) return $"the panel is {main.rect.size} in size";
            string slots = Slots(panel);
            if (slots != null) return slots;
            for (int i = 0; i < panel.Buttons.Count; i++)
            {
                PickerButton option = panel.Buttons[i];
                if (!option.Button || pressable && !option.Button.interactable) return $"option {i} can't be pressed";
                string part = cards ? PickerPanel.CardName : PickerPanel.SlotName;
                if (!option.Button.GetComponentsInChildren<Transform>(true).Any(child => child.name == part)) return $"option {i} has no {part}";
                if (option.Button.navigation.mode != Navigation.Mode.Explicit) return $"option {i}'s gamepad navigation is {option.Button.navigation.mode}, not the game's explicit";
                if (option.Entry == null || option.Entry.Drone == null) return $"option {i} has no drone";
                // Of a grid, the rows the scroll view shows, the first at least.
                if (i < panel.Columns)
                {
                    string outside = Outside(main, (RectTransform)option.Button.transform);
                    if (outside != null) return $"option {i} {outside}";
                }
            }
            string frame = Frame(panel);
            if (frame != null) return frame;
            if (!panel.Cancel?.Button) return "the cancel button isn't styled";
            RectTransform cancel = (RectTransform)panel.Cancel.Button.transform;
            string outsideCancel = Outside(main, cancel, true);
            if (outsideCancel != null)
            {
                RectTransform up = cancel.parent as RectTransform;
                return $"the cancel button {outsideCancel}: anchors {cancel.anchorMin}-{cancel.anchorMax}, pivot {cancel.pivot}, " +
                       $"position {cancel.anchoredPosition}, size {cancel.sizeDelta}, parent '{(up ? up.name : "none")}' " +
                       $"{(up ? up.rect.ToString() : "")} anchors {(up ? up.anchorMin + "-" + up.anchorMax + " offsets " + up.offsetMin + "/" + up.offsetMax : "")}, " +
                       $"main anchors {main.anchorMin}-{main.anchorMax} size {main.sizeDelta}";
            }
            Vector3[] panelCorners = new Vector3[4];
            Vector3[] cancelCorners = new Vector3[4];
            main.GetWorldCorners(panelCorners);
            cancel.GetWorldCorners(cancelCorners);
            // Corners 0 and 1 are the bottom left and top left; under the panel, the cancel button's top is at or below its
            // bottom, and its right edge lines up with the panel's as the other pickers' do.
            float unit = main.lossyScale.x > 0f ? main.lossyScale.x : 1f;
            if (cancelCorners[1].y > panelCorners[0].y + EdgeTolerance * unit) return "the cancel button is not under the panel";
            if (Mathf.Abs(cancelCorners[2].x - panelCorners[2].x) > EdgeTolerance * unit) return "the cancel button is not at the panel's right edge";
            string cancelLook = CancelAsPickers(main, cancel);
            if (cancelLook != null) return cancelLook;
            string details = Details(panel);
            if (details != null) return details;
            string art = string.Join(", ", panel.Source.Juice.Cast<Transform>()
                .Where(child => child.gameObject.activeSelf && child != panel.Source.ContentRoot && !child.name.StartsWith(SevenUIPrefix) &&
                                child.name != "Label" && child.name != "SubmenuLegend" && child.name != "CancelButton")
                .Select(child => child.name));
            if (art.Length > 0) return $"the game's art is showing: {art}";
            ScrollRect scroll = game.GetComponentInChildren<ScrollRect>(true);
            if (!scroll || !scroll.enabled || !scroll.isActiveAndEnabled) return "the scroll view is turned off";
            if (scroll.content != buttons) return "the scroll view no longer scrolls the options";
            if (!scroll.viewport || !scroll.viewport.gameObject.activeInHierarchy) return "the scroll view's viewport is turned off";
            if (!cards && buttons.rect.height <= 0f) return "the grid has no height";
            return null;
        }

        // The slots as PickerGrid lays out the other pickers' grids: the game's grid in the pickers' cell and spacing, each
        // button that size and that far from the next, its icon inset by the pickers' margin, and nothing of the game's
        // drawn on it but the icon (and the "carrying items" mark on it): no sprite on the flat face, which the game swaps
        // in while an option is hovered or selected, and no outline or highlight.
        private static string Slots(PickerPanel panel)
        {
            GridLayoutGroup grid = panel.Source.Grid;
            Vector2 cell = new Vector2(panel.Source.GridSlotSize, panel.Source.GridSlotSize);
            Vector2 spacing = new Vector2(panel.Source.GridSlotGap, panel.Source.GridSlotGap);
            if (!Near(grid.cellSize, cell)) return $"the grid's cells are {grid.cellSize}, not the pickers' {cell}";
            if (!Near(grid.spacing, spacing)) return $"the grid's spacing is {grid.spacing}, not the pickers' {spacing}";
            string place = PickerScenarios.ScrollGridPlace(panel);
            if (place != null) return place;
            for (int i = 0; i < panel.Buttons.Count; i++)
            {
                PickerButton option = panel.Buttons[i];
                if (!option.Button) return $"option {i} has no button";
                RectTransform slot = (RectTransform)option.Button.transform;
                if (!Near(slot.rect.size, cell)) return $"option {i}'s slot is {slot.rect.size}, not the pickers' {cell}";
                if (i % panel.Columns != 0)
                {
                    RectTransform before = (RectTransform)panel.Buttons[i - 1].Button.transform;
                    float step = slot.localPosition.x - before.localPosition.x;
                    float pitch = panel.Source.GridSlotSize + panel.Source.GridSlotGap;
                    if (Mathf.Abs(step - pitch) > EdgeTolerance) return $"option {i} is {step:0.##} across from option {i - 1}, not the pickers' {pitch:0.##} (a {PickerPanel.SlotGap:0.##} gap)";
                }
                string inset = IconInset(i, slot, option.Icon);
                if (inset != null) return inset;
                Image face = option.Button.image;
                if (!face || !face.isActiveAndEnabled) return $"option {i}'s flat face is not drawn";
                if (face.overrideSprite) return $"option {i}'s face draws the game's sprite '{face.overrideSprite.name}' (transition {option.Button.transition}), not the flat slot";
                if (!SevenUIChecks.Near(face.color, Palette.ItemSlot)) return $"option {i}'s face is {face.color}, not the pickers' slot color {Palette.ItemSlot}";
                string selection = SelectionShowing(option.Button);
                if (selection != null) return $"option {i} still shows the game's selection graphic {selection}";
            }
            return null;
        }

        // The icon inside its slot by the pickers' margin on each side.
        private static string IconInset(int index, RectTransform slot, RectTransform icon)
        {
            if (!icon) return $"option {index} has no icon";
            // An Image, or the Remote Operation panel's RawImage.
            Graphic image = icon.GetComponent<Graphic>();
            if (!image || !image.isActiveAndEnabled) return $"option {index}'s icon is not drawn";
            Vector3[] corners = new Vector3[4];
            icon.GetWorldCorners(corners);
            // Corners 0 and 2 are the bottom left and top right, here in the slot's units.
            Vector3 low = slot.InverseTransformPoint(corners[0]);
            Vector3 high = slot.InverseTransformPoint(corners[2]);
            Rect area = slot.rect;
            float left = low.x - area.xMin;
            float bottom = low.y - area.yMin;
            float right = area.xMax - high.x;
            float top = area.yMax - high.y;
            float want = PickerPanel.IconInset;
            if (new[] { left, bottom, right, top }.Any(inset => Mathf.Abs(inset - want) > EdgeTolerance))
            {
                return $"option {index}'s icon is inset {left:0.#} left, {bottom:0.#} bottom, {right:0.#} right, {top:0.#} top from its slot, not the pickers' {want:0.#}";
            }
            return null;
        }

        // Cancel as the other pickers have it: the pickers' size, the legend's gap under the panel.
        private static string CancelAsPickers(RectTransform main, RectTransform cancel)
        {
            Vector2 size = new Vector2(PickerPanel.CancelWidth, PickerPanel.CancelHeight);
            if (!Near(cancel.rect.size, size)) return $"the cancel button is {cancel.rect.size}, not the pickers' {size}";
            Vector3[] corners = new Vector3[4];
            cancel.GetWorldCorners(corners);
            // Corner 1 is the top left, in the panel's units.
            float gap = main.rect.yMin - main.InverseTransformPoint(corners[1]).y;
            if (Mathf.Abs(gap - PickerPanel.LegendGap) > EdgeTolerance) return $"the cancel button's top is {gap:0.#} under the panel, not the pickers' {PickerPanel.LegendGap:0.#}";
            return null;
        }

        private static bool Near(Vector2 value, Vector2 expected) =>
            Mathf.Abs(value.x - expected.x) <= EdgeTolerance && Mathf.Abs(value.y - expected.y) <= EdgeTolerance;

        // The flat face behind the options, and the title inside the header strip across its top.
        private static string Frame(PickerPanel panel)
        {
            Transform juice = panel.Source.Juice;
            Transform backdrop = juice.Find(PickerPanel.BackdropName);
            if (!backdrop || !backdrop.gameObject.activeInHierarchy) return "the panel has no flat face";
            Transform strip = juice.Find("SevenUIPickerStrip");
            if (!strip || !strip.gameObject.activeInHierarchy) return "the panel has no header strip";
            RectTransform face = (RectTransform)backdrop;
            foreach (PickerButton option in panel.Buttons.Take(1))
            {
                string outside = Outside(face, (RectTransform)option.Button.transform);
                if (outside != null) return $"the flat face does not hold option 0: {outside}";
            }
            TMP_Text title = panel.Title;
            if (!title || !title.isActiveAndEnabled) return $"the title is not showing: {DescribeTitle(panel)}";
            string inStrip = Outside((RectTransform)strip, title.rectTransform);
            if (inStrip != null) return $"the title is not in the header strip: {inStrip}";
            if (title.transform.parent != juice) return $"the title is not in the panel's content: {DescribeTitle(panel)}";
            // The game's one text holds the name and, on a second line, the subtitle, which would run onto the grid.
            title.ForceMeshUpdate();
            if (title.textInfo.lineCount > 1 && title.maxVisibleLines > 1) return $"the title's subtitle shows under the strip: {DescribeTitle(panel)}";
            return null;
        }

        // The title the panel uses and the game's Label, as found, so a failure says what is there.
        private static string DescribeTitle(PickerPanel panel)
        {
            TMP_Text title = panel.Title;
            string used = title
                ? $"'{title.name}' under '{(title.transform.parent ? title.transform.parent.name : "nothing")}', active {title.gameObject.activeInHierarchy}, " +
                  $"enabled {title.enabled}, lines {title.textInfo?.lineCount} of {title.maxVisibleLines} shown, text \"{title.text}\""
                : "none";
            Transform label = panel.Source.Juice.Find(PickerPanel.TitleName);
            string game = label
                ? $"'{label.name}' active {label.gameObject.activeInHierarchy} with {string.Join(", ", label.GetComponents<Component>().Select(part => part.GetType().Name))}"
                : $"no {PickerPanel.TitleName} under '{panel.Source.Juice.name}' (children: {string.Join(", ", panel.Source.Juice.Cast<Transform>().Select(child => child.name))})";
            return $"title {used}; game's {game}";
        }

        // The game's own description of the hovered drone is hidden (its icon and scrap arrow stay), the mod's name and
        // description show, and the name takes the tier's color.
        private static string Details(PickerPanel panel)
        {
            if (!panel.DetailsDescriptionText || !panel.DetailsDescriptionText.isActiveAndEnabled) return "the mod's description of the hovered drone is not showing";
            if (!panel.Source.Exchanges)
            {
                Transform inspect = panel.Component.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == InspectPanelName);
                return inspect && inspect.gameObject.activeInHierarchy ? "the game's inspect panel is still showing" : null;
            }
            return ExchangeChecks.Problem(panel);
        }

        // A game image on a button that is still drawn, other than its face, its icon and the "carrying items" mark on the
        // icon (Icon/ItemIndicator), and the mod's own parts: the game's outlines and its yellow hover square and flash.
        private static string SelectionShowing(MPButton button)
        {
            Transform icon = button.transform.Find(PickerPanel.IconName);
            Image face = button.image ? button.image : button.GetComponent<Image>();
            foreach (Image image in button.GetComponentsInChildren<Image>(true))
            {
                if (image == face || !image.isActiveAndEnabled || icon && image.transform.IsChildOf(icon)) continue;
                if (InModPart(button.transform, image.transform)) continue;
                return NamePath(button.transform, image.transform);
            }
            HGButton hg = button as HGButton;
            if (hg && (hg.imageOnHover || hg.showImageOnHover)) return "imageOnHover";
            if (hg && hg.hoverHighlightGameObject) return $"hoverHighlightGameObject ({hg.hoverHighlightGameObject.name})";
            return null;
        }

        private static bool InModPart(Transform root, Transform part)
        {
            for (Transform up = part; up && up != root; up = up.parent)
            {
                if (up.name.StartsWith(SevenUIPrefix)) return true;
            }
            return false;
        }

        private static string NamePath(Transform root, Transform part)
        {
            string path = part.name;
            for (Transform up = part.parent; up && up != root; up = up.parent)
            {
                path = up.name + "/" + path;
            }
            return path;
        }

        // Whether a part's corners lie in the panel, in the panel's units; the cancel button hangs under it instead.
        private static string Outside(RectTransform panel, RectTransform part, bool below = false)
        {
            Vector3[] corners = new Vector3[4];
            part.GetWorldCorners(corners);
            float scale = panel.lossyScale.x > 0f ? panel.lossyScale.x : 1f;
            Rect area = panel.rect;
            foreach (Vector3 world in corners)
            {
                Vector3 local = panel.InverseTransformPoint(world);
                bool inX = local.x >= area.xMin - EdgeTolerance && local.x <= area.xMax + EdgeTolerance;
                bool inY = below || local.y >= area.yMin - EdgeTolerance && local.y <= area.yMax + EdgeTolerance;
                if (!inX || !inY) return $"reaches outside the panel ({local.x:0.#}, {local.y:0.#} against {area})";
            }
            return null;
        }

        // J2 design E: with option 0 selected, the exchange strip trades it for its scrap, and the game's inspect panel
        // (its icon, scrap and arrow) stays hidden.
        private static IEnumerator IconRowShows(Harness h, PickerPanel panel)
        {
            MPEventSystem events = EventSystem.current as MPEventSystem;
            if (!events) throw h.Fail("there is no event system to select an option with");
            events.SetSelectedGameObject(panel.Buttons[0].Button.gameObject);
            yield return h.Until(() => ExchangeChecks.Problem(panel) == null, () => ExchangeChecks.Problem(panel), OpenTimeout);
        }

        // The game's title of the hovered drone takes its tier's color, with the pointer's event sent to the option as
        // the game would get it.
        private static IEnumerator HoverShowsColor(Harness h, PickerPanel panel)
        {
            TMP_Text text = panel.Exchange.NameText;
            if (!text) throw h.Fail("the exchange strip shows no name of the hovered drone");
            MPEventSystem events = EventSystem.current as MPEventSystem;
            if (!events) throw h.Fail("there is no event system to send the pointer's events with");
            int index = panel.Buttons.Count - 1;
            GameObject option = panel.Buttons[index].Button.gameObject;
            PointerEventData pointer = new PointerEventData(events);
            ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerEnterHandler);
            h.OnCleanup(() =>
            {
                if (option)
                {
                    ExecuteEvents.Execute(option, pointer, ExecuteEvents.pointerExitHandler);
                }
            });
            Color want = panel.Buttons[index].Entry.Color;
            yield return h.Until(() => SevenUIChecks.Near(text.color, want), () => $"the strip's name is {text.color} for option {index}, not its tier's {want}", OpenTimeout);
        }

        // With FlatPanels off, a panel opened is the game's, and the look the mod gave it goes back as it was when the
        // setting goes off again: every part's place, state and color is what the game's panel had.
        private static IEnumerator FlatPanelsOff(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            h.OnCleanup(() => h.SetConfig(settings.FlatPanels, true));
            DroneScrapperPickerPanel opened = null;
            yield return Open(h, FewOptions, (picker, panel) => opened = panel);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it opened");
            string marks = Marks(opened);
            if (marks.Length > 0) throw h.Fail($"with FlatPanels off, the panel has the mod's {marks}");
            if (Styled(opened) != null) throw h.Fail("with FlatPanels off, the panel is restyled");
            Dictionary<string, string> game = Snapshot(opened);
            yield return h.Screenshot("off");

            h.SetConfig(settings.FlatPanels, true);
            yield return h.Until(() => Styled(opened) is PickerPanel panel && panel.Styled && AsDesigned(panel, FewOptions) == null,
                () => Styled(opened) is PickerPanel panel ? $"with FlatPanels on: {AsDesigned(panel, FewOptions) ?? "not restyled"}" : "with FlatPanels on the panel is not restyled",
                OpenTimeout);
            yield return h.Wait(SettleSeconds);

            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it went back to its own look");
            marks = Marks(opened);
            if (marks.Length > 0) throw h.Fail($"back in the game's look the panel still has the mod's {marks}");
            Dictionary<string, string> back = Snapshot(opened);
            string differs = string.Join("; ", game.Keys.Where(key => !back.TryGetValue(key, out string now) || now != game[key])
                .Take(8).Select(key => $"{key}: {game[key]} became {(back.TryGetValue(key, out string value) ? value : "missing")}"));
            if (differs.Length > 0) throw h.Fail($"back in the game's look, parts differ from the game's own: {differs}");
            if (back.Count != game.Count) throw h.Fail($"the panel has {back.Count} parts, the game's look had {game.Count}");
        }

        internal static string Marks(Component panel) => string.Join(", ", panel.GetComponentsInChildren<Transform>(true)
            .Where(part => part.name.StartsWith(SevenUIPrefix)).Select(part => part.name).Distinct());

        // Every part's state: whether it is on, where it is, and for what draws or lays out, whether it is enabled and in
        // what color. Colors in the buttons are left out, which the game fades as it hovers and selects them, as are
        // the hover art's on and off and the inspect panel's laid-out places.
        private static readonly string[] HoverArt = { "HoverHighlight", "ButtonFlashPanel", "Highlight", "HoverOutline" };
        private const string InspectPanelName = "InspectPanel";

        internal static Dictionary<string, string> Snapshot(Component panel)
        {
            Dictionary<string, string> state = new Dictionary<string, string>();
            foreach (Transform part in panel.GetComponentsInChildren<Transform>(true))
            {
                string path = Path(panel.transform, part);
                RectTransform rect = part as RectTransform;
                // The game turns a button's hover art on and off as the pointer or the selection moves, and lays out
                // and fills the inspect panel once a drone is shown in it, so those states depend on input, not on the mod.
                bool hoverArt = System.Array.IndexOf(HoverArt, part.name) >= 0;
                bool laidOutByShow = part != panel.transform && part.GetComponentsInParent<Transform>(true)
                    .Any(up => up.name == InspectPanelName);
                string look = hoverArt ? "" : $"{part.gameObject.activeSelf}";
                if (rect && !laidOutByShow)
                {
                    look += $" {rect.anchorMin} {rect.anchorMax} {rect.pivot} {rect.anchoredPosition} {rect.sizeDelta}";
                }
                bool inButton = part.GetComponentInParent<MPButton>(true);
                foreach (Behaviour behaviour in part.GetComponents<Behaviour>())
                {
                    if (behaviour is Graphic graphic)
                    {
                        look += $" {behaviour.GetType().Name}:{behaviour.enabled}";
                        // The inspect panel's icons are the selected option's, which the game fills in as it is selected.
                        Image image = graphic as Image;
                        look += laidOutByShow ? "" : $" {(image ? image.sprite : null)}";
                        if (!inButton)
                        {
                            look += $" {graphic.color}";
                        }
                    }
                    else if (behaviour is Selectable || behaviour is LayoutGroup || behaviour is ContentSizeFitter)
                    {
                        look += $" {behaviour.GetType().Name}:{behaviour.enabled}";
                    }
                }
                Selectable selectable = part.GetComponent<Selectable>();
                if (selectable)
                {
                    Navigation navigation = selectable.navigation;
                    look += $" nav:{navigation.mode},{navigation.selectOnLeft},{navigation.selectOnRight},{navigation.selectOnUp},{navigation.selectOnDown}";
                    look += $" can:{selectable.interactable}";
                }
                state[path] = look;
            }
            return state;
        }

        private static string Path(Transform root, Transform part)
        {
            string path = part.name + part.GetSiblingIndex();
            for (Transform up = part.parent; up && up != root; up = up.parent)
            {
                path = up.name + up.GetSiblingIndex() + "/" + path;
            }
            return path;
        }
    }
}
