using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SevenUI.PickerUi;

namespace SevenUI
{
    // The panels whose buttons sit in a scroll view: the two scrappers' (the item scrapper's ScrapperPickerPanel, a
    // PickupPickerPanel laid out its own way, and the Drone Scrapper's, DLC3, a class of its own), and the item pickers
    // built from the scrapper's prefab (the Solus vendor's, the acolyte unlock's, the trials' and Ultima's, which add a
    // ConstantSizeContainer above the content) or laid out their own way (the rebirth shrine's, whose scroll view sits in
    // BGContainer/InventoryContainer/SettingsSubPanel, with the title and Cancel in containers of their own). Under the
    // content (Juice) sit the title (Label), the legend and Cancel, and the game's art, and a part such as
    // ScrapperDetailsVertical holds the scroll view, sometimes beside the inspect panel that shows the hovered option.
    // All are styled alike (J2 design E, Jacob's pick, 2026-11-23; the other pickers flat, as Jacob chose on 2026-12-09):
    // a grid of slots that scrolls when long and the hovered option's description under it; the scrappers add the
    // exchange strip (PickerExchange) across the bottom; the trials' few options are cards instead. The game's inspect
    // panel and art are hidden. The Remote Operation panel (DLC3, its own class, opened while spectating) is built alike,
    // with VerticalContainer holding its scroll view (N2, design A, Jacob's pick, 2026-12-09).
    internal sealed class ScrollSource : PickerSource
    {
        // The prefabs' parts, by name: the content, and under it.
        private const string JuiceName = "Juice";
        private const string DetailsPath = "ScrapperDetailsVertical";
        private const string InspectName = "InspectPanel";
        private const string AreaPath = "InspectPanelArea";
        // The item scrapper's panel, by its prefab's name.
        private const string ItemScrapperName = "ScrapperPickerPanel";
        // The trials' pickers (DLC4: TrialPotentialInitialPickerPanel, TrialPotentialBlessingPickerPanelB), by their
        // prefabs' names; Ultima's is UltimalPotentialPickerPanel.
        private const string TrialName = "TrialPotential";
        // The title is the scrapper's name and, on a second smaller line, "Turn anything into recyclable scrap!", in one
        // text; the header strip shows the first line.
        private const int TitleLines = 1;
        // The narrowest a scrapper's panel is; the exchange strip widens it further to fit its widest option.
        private const float ScrapperMinWidth = 440f * PickerPanel.Canvas;
        // The small slots, for both scrappers, ten to a row, which widen the panel past its narrowest; eight rows show
        // before the grid scrolls.
        internal const int ItemColumns = 10;
        private const int ShownRows = 8;
        // The Remote Operation panel's cost in each slot, design A: Barlow at 15 canvas pixels, 5 from the slot's right
        // and 6 from its bottom; a drone the player can't afford is drawn at this opacity with its cost in red.
        private const string RemoteCostPart = "Text";
        private const float RemoteCostSize = 15f * PickerPanel.Canvas;
        private const float RemoteCostRight = 5f * PickerPanel.Canvas;
        private const float RemoteCostBottom = 6f * PickerPanel.Canvas;
        private const float UnaffordableAlpha = 0.35f;
        // ScrapperController.maxItemsToScrapAtATime as the class sets it, for a scrapper without one.
        private const int DefaultScrapCap = 10;

        private readonly Component panel;
        private readonly PickupPickerPanel itemPanel;
        private readonly DroneScrapperPickerPanel dronePanel;
        private readonly RemoteOperationDronePickerPanel remotePanel;
        // The Remote Operation panel's drones and buttons, which it keeps to itself: the drones as its Awake orders them,
        // the buttons as its allocator made them, in order under the grid.
        private readonly DroneIndex[] remoteDrones;
        private readonly List<MPButton> remoteButtons = new List<MPButton>();
        // Each Remote Operation slot's icon and the texture it last drew: the game's icons are drawn inside a canvas
        // of the grid's own, and kept the mesh of their old size once the slots were resized, so nothing showed until
        // they were marked to be drawn again.
        private readonly List<(RawImage Icon, Texture Drawn, Vector2 Size)> remoteIcons = new List<(RawImage, Texture, Vector2)>();
        private readonly Transform contentRoot;
        private readonly RectTransform inspect;
        private readonly bool scrapper;
        private readonly bool trial;
        private readonly PickerScroll scroll = new PickerScroll();
        private StackChange? change;
        // The parts stretched to fill their parent, which the game's UIJuice puts back to the size it saved as its open
        // transition ends (the rebirth shrine's content and SettingsSubPanel).
        private readonly List<RectTransform> filled = new List<RectTransform>();
        private StyleRecorder recorder;

        private ScrollSource(Component panel, RectTransform mainPanel, RectTransform juice, Transform contentRoot)
        {
            this.panel = panel;
            itemPanel = panel as PickupPickerPanel;
            dronePanel = panel as DroneScrapperPickerPanel;
            remotePanel = panel as RemoteOperationDronePickerPanel;
            remoteDrones = remotePanel ? RemoteDrones() : null;
            scrapper = dronePanel || panel.name.StartsWith(ItemScrapperName, StringComparison.Ordinal);
            trial = itemPanel && panel.name.StartsWith(TrialName, StringComparison.Ordinal);
            this.contentRoot = contentRoot;
            MainPanel = mainPanel;
            Juice = juice;
            inspect = contentRoot.Find(InspectName) as RectTransform;
        }

        public override Component Component => panel;

        // The item scrapper's panel; null for the Drone Scrapper's.
        public PickupPickerPanel ItemPanel => itemPanel;

        public bool Drones => dronePanel || remotePanel;

        // The Remote Operation panel's drone picker; null for the others.
        public RemoteOperationDronePickerPanel RemotePanel => remotePanel;

        public override GridLayoutGroup Grid => itemPanel ? itemPanel.gridlayoutGroup : dronePanel ? dronePanel.gridlayoutGroup : remotePanel.gridlayoutGroup;

        public override RectTransform ButtonContainer => itemPanel ? itemPanel.buttonContainer : dronePanel ? dronePanel.buttonContainer : remotePanel.buttonContainer;

        public override int MaxColumnCount => itemPanel ? itemPanel.maxColumnCount : dronePanel ? dronePanel.maxColumnCount : remotePanel.maxColumnCount;

        // The Drone Scrapper's SetPickupOptions and the Remote Operation panel's SetUser set each button's explicit
        // navigation; the item scrapper's panel says.
        public override bool AutomaticNavigation => itemPanel && itemPanel.automaticButtonNavigation;

        // The trials' few options are cards, as the other pickers' are, up to the card limit (Jacob, 2026-12-10).
        public override bool AlwaysGrid => !trial;

        public override float MaxContentHeight => ShownRows * PickerPanel.SmallSlotSize + (ShownRows - 1) * PickerPanel.SmallSlotGap
            + 2f * PickerPanel.ScrollGridPadding;

        public override int GridPadding => PickerPanel.ScrollGridPadding;

        public override float GridSlotSize => PickerPanel.SmallSlotSize;

        public override float GridSlotGap => PickerPanel.SmallSlotGap;

        // The Remote Operation panel keeps the game's five columns, which its gamepad navigation follows, and is as wide
        // as they need.
        public override float MinWidth => remotePanel ? base.MinWidth : ScrapperMinWidth;

        public override bool Exchanges => scrapper;

        // The title, legend and Cancel, wherever under the content the game put them; Prepare moves them up into it.
        public override Transform TitlePart => FindPart(PickerPanel.TitleName);

        // The item scrapper's game grid is one row of up to a dozen; it wraps at six, as the Drone Scrapper's mock-up.
        public override int ColumnCap => ItemColumns;

        public override Transform ContentRoot => contentRoot;

        public static ScrollSource For(DroneScrapperPickerPanel panel) =>
            panel && panel.buttonContainer && panel.gridlayoutGroup ? Find(panel, panel.buttonContainer) : null;

        // The Remote Operation panel (DLC3), opened while spectating to pick a drone to fly.
        public static ScrollSource For(RemoteOperationDronePickerPanel panel) =>
            panel && panel.buttonContainer && panel.gridlayoutGroup && Run.instance ? Find(panel, panel.buttonContainer) : null;

        // The run's remote-op drones in the order the panel's Awake puts them: by tier, then by base cost. A read of the
        // run's list; the panel's own copy is private.
        private static DroneIndex[] RemoteDrones() => Run.instance.availableRemoteOpDroneList
            .OrderBy(index => DroneCatalog.GetDroneDef(index)?.tier)
            .ThenBy(index => DroneCatalog.GetDroneDef(index)?.remoteOpCost ?? 0)
            .ToArray();

        // The item scrapper's panel, and the game's own item panels with their buttons in a scroll view; the plain
        // pickers are PickupSource's, and the CHEF's CraftingSource's.
        public static ScrollSource For(PickupPickerPanel panel)
        {
            if (!panel || panel.GetType() != typeof(PickupPickerPanel) || !panel.buttonContainer || !panel.gridlayoutGroup) return null;
            if (!panel.name.StartsWith(ItemScrapperName, StringComparison.Ordinal) && !InScrollView(panel.buttonContainer)) return null;
            return Find(panel, panel.buttonContainer);
        }

        // Buttons under a viewport under a scroll view.
        private static bool InScrollView(Transform buttons)
        {
            Transform viewport = buttons.parent;
            Transform scrollView = viewport ? viewport.parent : null;
            return scrollView && scrollView.GetComponent<ScrollRect>();
        }

        private static ScrollSource Find(Component panel, RectTransform buttons)
        {
            Transform mainPanel = panel.transform.Find(PickerPanel.MainPanelName);
            // The content: the nearest part named so above the buttons, under the main panel.
            Transform juice = buttons.parent;
            while (juice && juice.name != JuiceName)
            {
                juice = juice.parent;
            }
            if (!mainPanel || !juice || !juice.IsChildOf(mainPanel)) return null;
            Transform details = juice.Find(DetailsPath);
            // The part of the content that holds the buttons, should it be renamed: the one the buttons are under.
            if (!details || !buttons.IsChildOf(details))
            {
                details = buttons;
                while (details && details.parent != juice)
                {
                    details = details.parent;
                }
            }
            if (!details) return null;
            return new ScrollSource(panel, (RectTransform)mainPanel, (RectTransform)juice, details);
        }

        public override bool TryGetOptions(out object options, out int count, out ReadOnlyCollection<MPButton> elements)
        {
            if (itemPanel)
            {
                PickupPickerController.Option[] items = itemPanel.pickupOptions;
                options = items;
                elements = itemPanel.buttonAllocator?.elements;
                count = items != null ? items.Length : 0;
                return items != null && elements != null && elements.Count >= items.Length;
            }
            if (remotePanel)
            {
                options = remoteDrones;
                count = remoteDrones.Length;
                elements = RemoteButtons();
                return elements.Count >= count;
            }
            DroneScrapperPickerController.Option[] drones = dronePanel.droneOptions;
            options = drones;
            elements = dronePanel.buttonAllocator?.elements;
            count = drones != null ? drones.Length : 0;
            return drones != null && elements != null && elements.Count >= drones.Length;
        }

        public override PickerEntry Entry(int index)
        {
            if (itemPanel)
            {
                UniquePickup pickup = itemPanel.pickupOptions[index].pickup;
                change ??= scrapper ? StackChange.None : PickupSource.ChangeOf(itemPanel);
                return PickerEntry.ForPickup(PickupCatalog.GetPickupDef(pickup.pickupIndex), change.Value,
                    !pickup.isTempItem && !pickup.isRental);
            }
            if (remotePanel) return PickerEntry.ForDrone(DroneCatalog.GetDroneDef(remoteDrones[index]));
            return PickerEntry.ForDrone(DroneCatalog.GetDroneDef(dronePanel.droneOptions[index].droneIndex));
        }

        // The buttons the panel made, in order: the grid's children with a button, past its turned-off template.
        private ReadOnlyCollection<MPButton> RemoteButtons()
        {
            remoteButtons.Clear();
            foreach (Transform child in remotePanel.buttonContainer)
            {
                if (!child.gameObject.activeSelf) continue;
                MPButton button = child.GetComponent<MPButton>();
                if (button)
                {
                    remoteButtons.Add(button);
                }
            }
            return remoteButtons.AsReadOnly();
        }

        // What scrapping the option gives, as the game works it out (PickupCatalog.FindScrapIndexForItemTier, a lookup in
        // the catalog): for an item, one scrap of its tier per stack taken, and a pick takes every stack of the option's
        // kind up to the scrapper's cap (ScrapperController.BeginScrapping, through ItemTransformation.CanTake: a
        // temporary option takes only temporary stacks, a rented one only rented, a permanent one only permanent); for a
        // drone, one of its tier per drone combined into it (DroneUpgradeUtils.GetDroneCountFromUpgradeCount, 2 to the
        // power of its upgrades). Reads only; BeginScrapping is [Server] and takes the items, never call it.
        public override Exchange ExchangeOf(int index)
        {
            if (!scrapper) return null;
            Exchange exchange = new Exchange();
            if (itemPanel)
            {
                PickupPickerController.Option[] items = itemPanel.pickupOptions;
                if (items == null || index < 0 || index >= items.Length) return null;
                PickupDef pickup = PickupCatalog.GetPickupDef(items[index].pickup.pickupIndex);
                if (pickup == null) return null;
                exchange.Scrap = PickupCatalog.GetPickupDef(PickupCatalog.FindScrapIndexForItemTier(pickup.itemTier));
                exchange.Item = pickup.itemIndex;
                exchange.Held = HeldOf(items[index].pickup);
                exchange.ScrapCount = Mathf.Min(ScrapCap, exchange.Held);
                return exchange;
            }
            DroneScrapperPickerController.Option[] drones = dronePanel.droneOptions;
            if (drones == null || index < 0 || index >= drones.Length) return null;
            DroneDef drone = DroneCatalog.GetDroneDef(drones[index].droneIndex);
            if (!drone) return null;
            exchange.Scrap = PickupCatalog.GetPickupDef(PickupCatalog.FindScrapIndexForItemTier(drone.tier));
            exchange.ScrapCount = DroneUpgradeUtils.GetDroneCountFromUpgradeCount(drones[index].droneUpgradeCount);
            exchange.DroneUpgrades = drones[index].droneUpgradeCount;
            exchange.CarryingItems = drones[index].isCarryingItems;
            return exchange;
        }

        // How many of the option's kind of the item the local player holds; the scrapper is used by the local player.
        private static int HeldOf(UniquePickup pickup)
        {
            CharacterMaster master = LocalUserManager.GetFirstLocalUser()?.cachedMaster;
            Inventory inventory = master ? master.inventory : null;
            PickupDef def = PickupCatalog.GetPickupDef(pickup.pickupIndex);
            if (!inventory || def == null || def.itemIndex == ItemIndex.None) return 0;
            if (pickup.isTempItem) return inventory.GetItemCountTemp(def.itemIndex);
            if (pickup.isRental) return inventory.GetItemCountRented(def.itemIndex);
            return inventory.GetItemCountPermanent(def.itemIndex);
        }

        // The most stacks one pick takes: the scrapper's own cap, a field set on its prefab.
        private int ScrapCap
        {
            get
            {
                ScrapperController scrapper = itemPanel && itemPanel.pickerController ? itemPanel.pickerController.GetComponent<ScrapperController>() : null;
                return scrapper ? scrapper.maxItemsToScrapAtATime : DefaultScrapCap;
            }
        }

        // The scroll view and the layout around it are the game's, which sized them to its panel; they are placed by hand
        // now, so their layout groups step aside, and every part between the content and the scroll view fills the
        // content, with the game's art beside them hidden. The title, legend and Cancel become the content's own
        // children, as in the other pickers, which PickerPanel styles and hides the rest of the content around.
        public override void Prepare(StyleRecorder recorder)
        {
            this.recorder = recorder;
            filled.Clear();
            RecordArea();
            // The game's layout settles after the panel opens; what is recorded is what it settles to.
            LayoutRebuilder.ForceRebuildLayoutImmediate(MainPanel);
            Transform viewport = ButtonContainer.parent;
            Transform scrollView = viewport ? viewport.parent : null;
            foreach (string name in new[] { PickerPanel.TitleName, PickerPanel.LegendName, PickerPanel.CancelName })
            {
                MoveIntoContent(FindPart(name));
            }
            FillMainPanel();
            ScrollRect scrollRect = scrollView ? scrollView.GetComponent<ScrollRect>() : null;
            if (scrollRect)
            {
                // The rebirth shrine's bars sit beside its scroll view rather than in it.
                MoveInto(scrollRect.verticalScrollbar, scrollView);
                MoveInto(scrollRect.horizontalScrollbar, scrollView);
            }
            for (Transform level = scrollView ? scrollView.parent : null; level && level != Juice; level = level.parent)
            {
                recorder.RecordRect((RectTransform)level);
                Unscale(level);
                recorder.Disable(level.GetComponent<LayoutGroup>());
                recorder.Disable(level.GetComponent<ContentSizeFitter>());
                Fill((RectTransform)level);
                if (level != contentRoot)
                {
                    recorder.Disable(level.GetComponent<Image>());
                }
                HideBeside(level, scrollView);
            }
            foreach (Transform part in new[] { scrollView, viewport, ButtonContainer })
            {
                if (!part) continue;
                Unscale(part);
                if (part == ButtonContainer) continue;
                recorder.RecordRect((RectTransform)part);
                recorder.Disable(part.GetComponent<LayoutGroup>());
                recorder.Disable(part.GetComponent<ContentSizeFitter>());
            }
            // Cancel fits itself to the game's preferred size for it (200 by 48), which would undo the pickers' size.
            Transform cancel = Juice.Find(PickerPanel.CancelName);
            recorder.Disable(cancel ? cancel.GetComponent<ContentSizeFitter>() : null);
            StyleTitle();
            scroll.StyleScrollbars(recorder, scrollView);
            HideInspect();
            StyleRemoteSlots();
            if (SevenUIPlugin.Settings.DebugLogging.Value)
            {
                Transform label = Juice.Find(PickerPanel.TitleName);
                TMP_Text title = label ? label.GetComponent<TMP_Text>() : null;
                SevenUIPlugin.Log.LogInfo($"{panel.name} parts: content {Found(Juice)}, title {Found(label)}" +
                                          (title ? $" text \"{title.text}\"" : " without a text") +
                                          $", buttons in {Found(contentRoot)}, scroll view {Found(scrollView)}, inspect {Found(inspect)}, " +
                                          $"legend {Found(Juice.Find(PickerPanel.LegendName))}, cancel {Found(Juice.Find(PickerPanel.CancelName))}");
            }
        }

        // Each Remote Operation drone as design A draws it: the game's black silhouette for a drone the player hasn't
        // discovered, which has no cost; a drone the player can't afford faded, with its cost in red; the cost in the
        // money's color at the slot's bottom right. The game sets these once as the panel opens (SetUser), from the
        // player's money then, so they are read once here: a button the game left pressable, and the cost text it wrote.
        private void StyleRemoteSlots()
        {
            remoteIcons.Clear();
            if (!remotePanel) return;
            foreach (MPButton button in RemoteButtons())
            {
                ChildLocator parts = button.GetComponent<ChildLocator>();
                Transform iconPart = parts ? parts.FindChild(PickerPanel.IconName) : button.transform.Find(PickerPanel.IconName);
                Transform costPart = parts ? parts.FindChild(RemoteCostPart) : null;
                RawImage icon = iconPart ? iconPart.GetComponent<RawImage>() : null;
                TMP_Text cost = costPart ? costPart.GetComponent<TMP_Text>() : null;
                bool priced = cost && !string.IsNullOrEmpty(cost.text);
                bool unaffordable = priced && !button.interactable;
                if (icon)
                {
                    remoteIcons.Add((icon, null, Vector2.zero));
                    if (unaffordable)
                    {
                        recorder.Record(icon);
                        icon.color = new Color(1f, 1f, 1f, UnaffordableAlpha);
                    }
                }
                if (!cost) continue;
                recorder.Record(cost);
                recorder.RecordRect(cost.rectTransform);
                PickerPanel.Stretch(cost.rectTransform);
                cost.rectTransform.offsetMax = new Vector2(-RemoteCostRight, 0f);
                cost.rectTransform.offsetMin = new Vector2(0f, RemoteCostBottom);
                cost.enableAutoSizing = false;
                cost.fontSize = RemoteCostSize;
                cost.alignment = TextAlignmentOptions.BottomRight;
                cost.color = unaffordable ? Palette.Debuff : Palette.Money;
                // The game's cost is gold through the style tag its cost string wraps it in, which would hide the red.
                bool gradient = cost.enableVertexGradient;
                bool tags = cost.overrideColorTags;
                TMP_Text restyled = cost;
                recorder.OnRestore(() =>
                {
                    if (restyled)
                    {
                        restyled.enableVertexGradient = gradient;
                        restyled.overrideColorTags = tags;
                    }
                });
                cost.enableVertexGradient = false;
                cost.overrideColorTags = true;
            }
        }

        // The icons drawn again once each is resized, and whenever the game gives one its picture: a read of each one's
        // texture and size per frame.
        private void RedrawRemoteIcons()
        {
            for (int i = 0; i < remoteIcons.Count; i++)
            {
                (RawImage icon, Texture drawn, Vector2 size) = remoteIcons[i];
                if (!icon || drawn && icon.texture == drawn && icon.rectTransform.rect.size == size) continue;
                icon.SetAllDirty();
                remoteIcons[i] = (icon, icon.texture, icon.rectTransform.rect.size);
            }
        }

        // A part of the content by name: its own child, or the nearest one deeper down, outside the buttons.
        private Transform FindPart(string name)
        {
            Transform own = Juice.Find(name);
            if (own) return own;
            Queue<Transform> next = new Queue<Transform>();
            next.Enqueue(Juice);
            while (next.Count > 0)
            {
                foreach (Transform child in next.Dequeue())
                {
                    if (child == ButtonContainer) continue;
                    if (child.name == name) return child;
                    next.Enqueue(child);
                }
            }
            return null;
        }

        private void MoveIntoContent(Transform part)
        {
            if (part && part.parent != Juice)
            {
                MoveInto(part, Juice);
            }
        }

        // Moves a part under another, as the restyle needs it, and back where it was with the game's look.
        private void MoveInto(Component part, Transform parent)
        {
            if (!part || !parent || part.transform.parent == parent) return;
            Transform moved = part.transform;
            Transform home = moved.parent;
            int index = moved.GetSiblingIndex();
            recorder.RecordRect((RectTransform)moved);
            recorder.OnRestore(() =>
            {
                if (moved && home)
                {
                    moved.SetParent(home, false);
                    moved.SetSiblingIndex(index);
                }
            });
            moved.SetParent(parent, false);
        }

        // The content fills the main panel, which the restyle sizes: the trials' and Ultima's sits in a
        // ConstantSizeContainer the size of their art, and the rebirth shrine's is shorter than its main panel.
        private void FillMainPanel()
        {
            for (Transform level = Juice; level && level != MainPanel; level = level.parent)
            {
                recorder.RecordRect((RectTransform)level);
                Fill((RectTransform)level);
            }
        }

        // The Remote Operation panel's grid is drawn at 0.7 of its size in the prefab; the slots are sized by hand now.
        private void Unscale(Transform part)
        {
            if (part.localScale != Vector3.one)
            {
                recorder.SetLocalScale(part, Vector3.one);
            }
        }

        private void Fill(RectTransform part)
        {
            PickerPanel.Stretch(part);
            filled.Add(part);
        }

        private static bool Fills(RectTransform part) =>
            part.anchorMin == Vector2.zero && part.anchorMax == Vector2.one && part.offsetMin == Vector2.zero && part.offsetMax == Vector2.zero;

        // The game's art beside the way down to the buttons, such as the rebirth shrine's frames and fades; the
        // scrollbars stay, styled, and the inspect panel is HideInspect's.
        private void HideBeside(Transform level, Transform scrollView)
        {
            foreach (Transform child in level)
            {
                if (child == scrollView || scrollView.IsChildOf(child) || child == inspect || child.GetComponent<Scrollbar>()) continue;
                recorder.SetActive(child.gameObject, false);
            }
        }

        // The inspect area as the game had it before the flat look, put back with the game's look: the game turns it on and
        // off as options are hovered, and can turn it off while the panel is hidden. Recorded before Prepare forces the
        // layout.
        private void RecordArea()
        {
            Transform area = inspect ? inspect.Find(AreaPath) : null;
            if (!area) return;
            recorder.SetActive(area.gameObject, area.gameObject.activeSelf);
            recorder.RecordRect((RectTransform)area);
        }

        private static string Found(Transform part) => part ? $"'{part.name}'" + (part.gameObject.activeInHierarchy ? "" : " (off)") : "missing";

        // Its first line, the name, in the header strip; the subtitle under it would run onto the grid.
        private void StyleTitle()
        {
            Transform label = Juice.Find(PickerPanel.TitleName);
            TMP_Text title = label ? label.GetComponent<TMP_Text>() : null;
            if (!title) return;
            int lines = title.maxVisibleLines;
            Vector4 margin = title.margin;
            recorder.OnRestore(() =>
            {
                if (title)
                {
                    title.maxVisibleLines = lines;
                    title.margin = margin;
                }
            });
            title.maxVisibleLines = TitleLines;
            // The Remote Operation panel's title has margins, which made it measure taller than the header strip.
            title.margin = Vector4.zero;
        }

        // The game's inspect panel (the hovered option's icon, the scrap it gives, and the game's name and description)
        // goes: the details and the exchange strip say it. The game keeps filling it in as options are hovered, which is
        // left alone; it is only kept from drawing. Put back with the game's look.
        private void HideInspect()
        {
            if (!inspect) return;
            recorder.SetActive(inspect.gameObject, false);
        }

        // The game turns parts of the inspect panel on as an option is hovered; the panel itself stays off. The parts
        // stretched to fill their parent are stretched again once UIJuice has put them back.
        public override void KeepShown()
        {
            if (inspect && inspect.gameObject.activeSelf)
            {
                inspect.gameObject.SetActive(false);
            }
            foreach (RectTransform part in filled)
            {
                if (part && !Fills(part))
                {
                    PickerPanel.Stretch(part);
                }
            }
            RedrawRemoteIcons();
        }

        public override void Restored()
        {
            filled.Clear();
            if (MainPanel)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(MainPanel);
            }
        }

        public override void PlaceContent(float x, float y, float width, float height, float contentHeight) =>
            scroll.Place(ButtonContainer, contentRoot, x, y, width, height, contentHeight);

        public override void HideSelection(MPButton button) => PickerScroll.HideSelection(recorder, button);
    }
}
