using System.Collections.Generic;
using System.Text;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Restyles Operator's (DroneTech in code) queue of drones over the utility skill, as agreed on the design canvas:
    // each slot a rounded cell washed with its drone kind's color (combat, healing, utility, or gray while the drone
    // isn't ready), no outline, and SevenUI's line icon for the kind at the slot's right, nearly as tall as the slot,
    // with the drone's portrait at its left. An accent bar left of the first slot marks the selected drone in place of
    // the game's pointer.
    // The game fills the slots (DroneTechSurvivorUIController.FillSecondaryQueue) only when its list of drones changes,
    // so each frame the slots' state is worked out from the same lists the game fills them from (DroneTechController's
    // DroneQueue, the ready drones in order, then the rest of AllDrones) and a slot is written only where it differs.
    // Turned off, each slot gets the game's own look for its state, as FillSecondaryQueue would draw it, and the parts
    // moved or resprited get their prefab values back. The lists exist only for the player's own Operator, the only
    // one the game draws the queue for.
    internal sealed class OperatorQueue
    {
        private enum SlotState
        {
            Empty,
            Ready,
            NotReady
        }

        private struct RectValues
        {
            public Vector2 Position;
            public Vector2 Size;
        }

        private struct ImageValues
        {
            public Sprite Sprite;
            public Image.Type Type;
            public Color Color;
            public float PixelsPerUnitMultiplier;
        }

        private sealed class Slot
        {
            public RawImage Type;
            public RawImage Portrait;
            public RawImage Outline;
            // The visible cell: the image masking the portrait and icon (the slot's locator entry "Content" is the
            // slot's own clear image, which only takes clicks).
            public Image Content;
            // The cell's mask, which the game keeps from drawing its image; SevenUI draws it as the cell.
            public Mask ContentMask;
            public bool ShowedMaskGraphic;
            // The dark squares behind it, cleared: "NoDrone" in the first slot (shown while it is empty) and
            // "Background" in the others.
            public Image NoDrone;
            public Image Pointer;
            // SevenUI's marker for the selected drone, in place of the pointer: an accent bar left of the cell.
            public Image Marker;
            public RectValues TypeRect;
            public RectValues PortraitRect;
            public Vector2 ContentPosition;
            public ImageValues ContentLook;
            public ImageValues NoDroneLook;
            public Color PointerColor;
        }

        // FillSecondaryQueue fills three slots, the ChildLocator entries "Drone 1" to "Drone 3" of "Secondary Queue".
        private const int SlotCount = 3;
        private const string QueueEntry = "Secondary Queue";
        private const string SlotEntryPrefix = "Drone ";
        private const string TypeEntry = "Type";
        private const string PortraitEntry = "Icon";
        private const string OutlineEntry = "Outline";
        private const string NoDroneEntry = "NoDrone";
        private const string BackgroundName = "Background";
        private const string PointerName = "Pointer";

        private const string CombatIcon = "operator_combat";
        private const string HealingIcon = "operator_healing";
        private const string UtilityIcon = "operator_utility";

        // The design canvas's slot is 24 units tall (54 wide); each part is laid out in those units, scaled to the
        // height of the rect it is drawn in, as the slot's parts are drawn at different scales: the kind's icon 19 units
        // tall, its middle 12.5 right of the slot's, the portrait 22 tall with its middle 13 left of it, and corners 3
        // units round. The icon's PNG is drawn with its glyph about 16/19.5 the size of the canvas's
        // (render_object_icons.py evens icons out to a 19.5 box of a 30 grid, the canvas drew these in about 16), so its
        // rect is that much smaller.
        private const float CanvasSlotHeight = 24f;
        private const float IconSize = 19f * 16f / 19.5f;
        private const float IconMiddle = 12.5f;
        private const float PortraitSize = 22f;
        private const float PortraitMiddle = -13f;
        // FlatSprite.Rounded's corners are RoundedRadius sprite pixels, which the image draws at its pixels per unit
        // (the sprite's over the canvas's reference) times its multiplier.
        private const float CornerRadius = 3f;
        // The selected drone's marker (UpdateMarker), in the same canvas units.
        public const string MarkerName = "SevenUIDroneMarker";
        private const float MarkerWidth = 1.4f;
        private const float MarkerGap = 1.4f;
        private const float MarkerInset = 1.6f;
        // A canvas scaler's default, for an image not yet under a canvas.
        private const float DefaultReferencePixelsPerUnit = 100f;
        // The wash: the kind's color this far over SevenUI's item slot gray, the skill slots' color, mostly opaque so
        // it reads over a dark stage and a bright one.
        private const float WashShare = 0.3f;
        private const float WashAlpha = 0.9f;
        private static readonly Color SlotBase = Palette.ItemSlot;
        private const float ColorTolerance = 0.002f;
        // A shift smaller than this, in the cell's parent's units (about a fifth of a pixel at 1440p), is left alone so
        // rounding doesn't rewrite it every frame.
        private const float AlignTolerance = 0.1f;
        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly Vector2[] ScreenCorners = new Vector2[4];
        // The gap between cells, in shares of the upper cell's height: the game's gap between its second and third
        // cells, 2.24 canvas units under cells 15.36 tall, the tighter of its two.
        private const float CellGapShare = 0.146f;

        private readonly HUD hud;
        private readonly Transform root;
        private readonly Dictionary<GameObject, Slot> slots = new Dictionary<GameObject, Slot>();
        private readonly List<GameObject> gone = new List<GameObject>();
        private readonly List<DroneInfo> notReady = new List<DroneInfo>();
        private GameObject body;
        private DroneTechController drones;
        private DroneTechSurvivorUIController ui;
        private Texture combatIcon;
        private Texture healingIcon;
        private Texture utilityIcon;
        private bool styled;

        public OperatorQueue(HUD hud, Transform root)
        {
            this.hud = hud;
            this.root = root;
        }

        // Every frame: a few reads per slot, writes only for a change.
        public void Update(bool enabled)
        {
            if (!enabled)
            {
                Restore();
                return;
            }
            Slot[] queue = Queue();
            if (queue == null || !LoadIcons()) return;
            notReady.Clear();
            foreach (DroneInfo drone in drones.AllDrones)
            {
                if (!drones.DroneQueue.Contains(drone)) notReady.Add(drone);
            }
            for (int i = 0; i < queue.Length; i++)
            {
                if (queue[i] == null) continue;
                DroneInfo drone = DroneAt(i, out SlotState state);
                Style(queue[i], state, drone);
            }
            AlignCells(queue);
            styled = true;
            PruneGone();
        }

        public void Restore()
        {
            if (!styled) return;
            styled = false;
            Slot[] queue = Queue();
            if (queue != null)
            {
                notReady.Clear();
                foreach (DroneInfo drone in drones.AllDrones)
                {
                    if (!drones.DroneQueue.Contains(drone)) notReady.Add(drone);
                }
            }
            foreach (KeyValuePair<GameObject, Slot> pair in slots)
            {
                if (!pair.Key) continue;
                int index = queue != null ? System.Array.IndexOf(queue, pair.Value) : -1;
                SlotState state = SlotState.Empty;
                DroneInfo drone = index >= 0 ? DroneAt(index, out state) : null;
                RestoreSlot(pair.Value, state, drone);
            }
            slots.Clear();
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  operator queue: {(styled ? $"{slots.Count} slots styled" : "not styled")}");
        }

        // The slots of the queue the game draws for the HUD's body, or null when it isn't an Operator with its
        // overlay in this HUD.
        private Slot[] Queue()
        {
            GameObject target = hud.targetBodyObject;
            if (target != body)
            {
                body = target;
                drones = target ? target.GetComponent<DroneTechController>() : null;
                ui = target ? target.GetComponent<DroneTechSurvivorUIController>() : null;
            }
            if (!drones || !ui) return null;
            ChildLocator overlay = ui.overlayInstanceChildLocator;
            if (!overlay || !overlay.transform.IsChildOf(root)) return null;
            Transform queueTransform = overlay.FindChild(QueueEntry);
            ChildLocator queue = queueTransform ? queueTransform.GetComponent<ChildLocator>() : null;
            if (!queue) return null;
            Slot[] found = new Slot[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                Transform slotTransform = queue.FindChild(SlotEntryPrefix + (i + 1));
                found[i] = slotTransform ? SlotOf(slotTransform) : null;
            }
            return found;
        }

        private Slot SlotOf(Transform slotTransform)
        {
            if (slots.TryGetValue(slotTransform.gameObject, out Slot slot)) return slot;
            ChildLocator parts = slotTransform.GetComponent<ChildLocator>();
            if (!parts) return null;
            RawImage type = Part<RawImage>(parts, TypeEntry);
            RawImage portrait = Part<RawImage>(parts, PortraitEntry);
            Image content = type && type.transform.parent ? type.transform.parent.GetComponent<Image>() : null;
            if (!type || !portrait || !content) return null;
            RawImage outline = Part<RawImage>(parts, OutlineEntry);
            Transform pointer = outline ? outline.transform.Find(PointerName) : null;
            slot = new Slot
            {
                Type = type,
                Portrait = portrait,
                Outline = outline,
                Content = content,
                ContentMask = content.GetComponent<Mask>(),
                NoDrone = Part<Image>(parts, NoDroneEntry) ?? Backdrop(slotTransform),
                Pointer = pointer ? pointer.GetComponent<Image>() : null,
                TypeRect = RectOf(type.rectTransform),
                PortraitRect = RectOf(portrait.rectTransform),
                ContentPosition = content.rectTransform.anchoredPosition,
                ContentLook = LookOf(content),
            };
            if (slot.NoDrone)
            {
                slot.NoDroneLook = LookOf(slot.NoDrone);
            }
            if (slot.ContentMask)
            {
                slot.ShowedMaskGraphic = slot.ContentMask.showMaskGraphic;
            }
            if (slot.Pointer)
            {
                slot.PointerColor = slot.Pointer.color;
            }
            slots[slotTransform.gameObject] = slot;
            return slot;
        }

        private static Image Backdrop(Transform slotTransform)
        {
            Transform backdrop = slotTransform.Find(BackgroundName);
            return backdrop ? backdrop.GetComponent<Image>() : null;
        }

        private static T Part<T>(ChildLocator parts, string entry) where T : Component
        {
            Transform part = parts.FindChild(entry);
            return part ? part.GetComponent<T>() : null;
        }

        // As FillSecondaryQueue assigns them: the ready drones in queue order, then the drones not ready.
        private DroneInfo DroneAt(int index, out SlotState state)
        {
            List<DroneInfo> ready = drones.DroneQueue;
            if (index < ready.Count)
            {
                state = SlotState.Ready;
                return ready[index];
            }
            int rest = index - ready.Count;
            if (rest < notReady.Count)
            {
                state = SlotState.NotReady;
                return notReady[rest];
            }
            state = SlotState.Empty;
            return null;
        }

        private void Style(Slot slot, SlotState state, DroneInfo drone)
        {
            Color kind = state == SlotState.Ready ? KindColor(drone.type) : Palette.HeaderSubtle;
            float typeUnit = Unit(slot.Type.rectTransform);
            float portraitUnit = Unit(slot.Portrait.rectTransform);
            SetRect(slot.Type.rectTransform, new Vector2(IconMiddle * typeUnit, 0f),
                Vector2.one * (IconSize * typeUnit / OwnScale(slot.Type.rectTransform)));
            SetRect(slot.Portrait.rectTransform, new Vector2(PortraitMiddle * portraitUnit, 0f),
                Vector2.one * (PortraitSize * portraitUnit / OwnScale(slot.Portrait.rectTransform)));
            if (slot.ContentMask && !slot.ContentMask.showMaskGraphic)
            {
                slot.ContentMask.showMaskGraphic = true;
            }
            float multiplier = CornerMultiplier(slot.Content);
            SetImage(slot.Content, FlatSprite.Rounded, Image.Type.Sliced, Wash(state == SlotState.Empty ? SlotBase : kind),
                multiplier);
            if (slot.NoDrone)
            {
                SetImage(slot.NoDrone, FlatSprite.Rounded, Image.Type.Sliced, Color.clear, multiplier);
            }
            if (slot.Outline)
            {
                SetColor(slot.Outline, Color.clear);
            }
            if (slot.Pointer)
            {
                SetColor(slot.Pointer, Color.clear);
                UpdateMarker(slot, state != SlotState.Empty);
            }
            if (state == SlotState.Empty)
            {
                SetTexture(slot.Type, null, Color.clear);
                return;
            }
            SetTexture(slot.Type, Icon(drone.type), kind);
            if (!slot.Type.gameObject.activeSelf)
            {
                slot.Type.gameObject.SetActive(true);
            }
        }

        // The game's look for the slot's state, as FillSecondaryQueue draws it, and the prefab's rects and sprites.
        private void RestoreSlot(Slot slot, SlotState state, DroneInfo drone)
        {
            if (!slot.Type || !slot.Content || !slot.Portrait) return;
            SetRect(slot.Type.rectTransform, slot.TypeRect.Position, slot.TypeRect.Size);
            SetRect(slot.Portrait.rectTransform, slot.PortraitRect.Position, slot.PortraitRect.Size);
            if (slot.Content.rectTransform.anchoredPosition != slot.ContentPosition)
            {
                slot.Content.rectTransform.anchoredPosition = slot.ContentPosition;
            }
            SetImage(slot.Content, slot.ContentLook.Sprite, slot.ContentLook.Type, slot.ContentLook.Color,
                slot.ContentLook.PixelsPerUnitMultiplier);
            if (slot.ContentMask)
            {
                slot.ContentMask.showMaskGraphic = slot.ShowedMaskGraphic;
            }
            if (slot.NoDrone)
            {
                SetImage(slot.NoDrone, slot.NoDroneLook.Sprite, slot.NoDroneLook.Type, slot.NoDroneLook.Color,
                    slot.NoDroneLook.PixelsPerUnitMultiplier);
            }
            if (slot.Pointer)
            {
                slot.Pointer.color = slot.PointerColor;
            }
            if (slot.Marker)
            {
                Object.Destroy(slot.Marker.gameObject);
                slot.Marker = null;
            }
            if (!ui || drone == null)
            {
                SetTexture(slot.Type, null, Color.clear);
                return;
            }
            if (state == SlotState.Ready)
            {
                Color color = drone.type == DroneType.Healing ? ui.HealingColor
                    : drone.type == DroneType.Combat ? ui.DamageColor : ui.UtilityColor;
                Texture texture = drone.type == DroneType.Healing ? ui.HealingIcon
                    : drone.type == DroneType.Combat ? ui.DamageIcon : ui.UtilityIcon;
                SetTexture(slot.Type, texture, color);
                if (slot.Outline) slot.Outline.color = color;
                return;
            }
            SetTexture(slot.Type, null, ui.UnReadyColor);
            slot.Type.gameObject.SetActive(false);
            if (slot.Outline) slot.Outline.color = ui.UnReadyColor;
        }

        // The game draws the first slot larger than the others, and leaves the cells' right edges a few pixels apart on
        // screen and a wider gap under the second cell than under the third. The HUD's camera sees the cluster at a slant,
        // so cells level in the canvas aren't level on screen. Each later cell is therefore moved on screen: its right
        // edge meets the first one's, and it sits CellGapShare of its own height above the cell below it. The first cell
        // stays where the game puts it, by the pointer. Worked out from where the cells are drawn each frame, so it
        // settles within a frame or two and follows the game if it moves the queue.
        private static void AlignCells(Slot[] queue)
        {
            if (queue[0] == null || !queue[0].Content) return;
            Canvas canvas = queue[0].Content.canvas;
            Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Rect below = ScreenBox(camera, queue[0].Content.rectTransform);
            for (int i = 1; i < queue.Length; i++)
            {
                if (queue[i] == null || !queue[i].Content) continue;
                RectTransform cell = queue[i].Content.rectTransform;
                Rect box = ScreenBox(camera, cell);
                if (box.width <= 0f || box.height <= 0f || cell.rect.width <= 0f || cell.rect.height <= 0f) continue;
                // Screen pixels to the parent's units, in which the anchored position is, through the cell's own size
                // and scale.
                float toParentX = cell.rect.width * cell.localScale.x / box.width;
                float toParentY = cell.rect.height * cell.localScale.y / box.height;
                Vector2 shift = new Vector2((below.xMax - box.xMax) * toParentX,
                    (below.yMax + CellGapShare * box.height - box.yMin) * toParentY);
                if (Mathf.Abs(shift.x) < AlignTolerance) shift.x = 0f;
                if (Mathf.Abs(shift.y) < AlignTolerance) shift.y = 0f;
                if (shift != Vector2.zero)
                {
                    cell.anchoredPosition += shift;
                    box = ScreenBox(camera, cell);
                }
                below = box;
            }
        }

        // The rect on screen, each edge at the middle of the rect's side.
        private static Rect ScreenBox(Camera camera, RectTransform rect)
        {
            rect.GetWorldCorners(Corners);
            for (int i = 0; i < Corners.Length; i++)
            {
                ScreenCorners[i] = RectTransformUtility.WorldToScreenPoint(camera, Corners[i]);
            }
            // Corners: bottom left, top left, top right, bottom right.
            return Rect.MinMaxRect((ScreenCorners[0].x + ScreenCorners[1].x) / 2f, (ScreenCorners[0].y + ScreenCorners[3].y) / 2f,
                (ScreenCorners[2].x + ScreenCorners[3].x) / 2f, (ScreenCorners[1].y + ScreenCorners[2].y) / 2f);
        }

        // The bar marking the selected drone (the first slot's, where the game draws its pointer), as on the design
        // canvas: in canvas units of the cell's 24, MarkerWidth wide and MarkerGap left of the cell, MarkerInset short of
        // its top and bottom, with round ends. It hangs beside the cell from the slot, as the cell masks its children.
        private static void UpdateMarker(Slot slot, bool shown)
        {
            RectTransform cell = slot.Content.rectTransform;
            RectTransform parent = cell.parent as RectTransform;
            if (!parent) return;
            if (!slot.Marker)
            {
                RectTransform rect = UiFactory.NewObject(MarkerName, parent);
                rect.anchorMin = rect.anchorMax = parent.pivot;
                rect.pivot = new Vector2(0.5f, 0.5f);
                Image image = rect.gameObject.AddComponent<Image>();
                image.sprite = FlatSprite.Rounded;
                image.type = Image.Type.Sliced;
                image.color = Palette.Accent;
                image.raycastTarget = false;
                slot.Marker = image;
            }
            if (slot.Marker.gameObject.activeSelf != shown)
            {
                slot.Marker.gameObject.SetActive(shown);
            }
            if (!shown) return;
            cell.GetWorldCorners(Corners);
            Vector3 bottomLeft = parent.InverseTransformPoint(Corners[0]);
            Vector3 topLeft = parent.InverseTransformPoint(Corners[1]);
            float unit = (topLeft.y - bottomLeft.y) / CanvasSlotHeight;
            if (unit <= 0f) return;
            float width = MarkerWidth * unit;
            SetRect(slot.Marker.rectTransform,
                new Vector2(bottomLeft.x - (MarkerGap + MarkerWidth / 2f) * unit, (bottomLeft.y + topLeft.y) / 2f),
                new Vector2(width, (CanvasSlotHeight - 2f * MarkerInset) * unit));
            float multiplier = RoundedMultiplier(slot.Marker, width / 2f);
            if (!Mathf.Approximately(slot.Marker.pixelsPerUnitMultiplier, multiplier))
            {
                slot.Marker.pixelsPerUnitMultiplier = multiplier;
            }
        }

        // The multiplier that draws FlatSprite.Rounded's corners at a radius, in the image's own units.
        private static float RoundedMultiplier(Image image, float radius)
        {
            Canvas canvas = image.canvas;
            float reference = canvas ? canvas.referencePixelsPerUnit : DefaultReferencePixelsPerUnit;
            float pixelsPerUnit = FlatSprite.Rounded.pixelsPerUnit / reference;
            return radius > 0f ? FlatSprite.RoundedRadius / (radius * pixelsPerUnit) : 1f;
        }

        private static float CornerMultiplier(Image image)
        {
            Canvas canvas = image.canvas;
            float reference = canvas ? canvas.referencePixelsPerUnit : DefaultReferencePixelsPerUnit;
            float pixelsPerUnit = FlatSprite.Rounded.pixelsPerUnit / reference;
            float radius = CornerRadius * image.rectTransform.rect.height / CanvasSlotHeight;
            return radius > 0f ? FlatSprite.RoundedRadius / (radius * pixelsPerUnit) : 1f;
        }

        // A part's own scale (the game draws the portrait at about twice its rect), which its size is divided by.
        private static float OwnScale(RectTransform part) => part.localScale.y > 0f ? part.localScale.y : 1f;

        // One design canvas unit in the units of the rect a part is drawn in: the slot's height there over 24.
        private static float Unit(RectTransform part)
        {
            RectTransform parent = part.parent as RectTransform;
            return parent ? parent.rect.height / CanvasSlotHeight : 1f;
        }

        private bool LoadIcons()
        {
            if (!combatIcon) combatIcon = ObjectIcons.Texture(CombatIcon);
            if (!healingIcon) healingIcon = ObjectIcons.Texture(HealingIcon);
            if (!utilityIcon) utilityIcon = ObjectIcons.Texture(UtilityIcon);
            return combatIcon && healingIcon && utilityIcon;
        }

        // DroneType.Any and Utility both take the utility look, as in FillSecondaryQueue.
        private Texture Icon(DroneType type) =>
            type == DroneType.Combat ? combatIcon : type == DroneType.Healing ? healingIcon : utilityIcon;

        private static Color KindColor(DroneType type) =>
            type == DroneType.Combat ? Palette.CountLegendary : type == DroneType.Healing ? Palette.Health : Palette.CountVoid;

        private static Color Wash(Color kind)
        {
            Color wash = Color.Lerp(SlotBase, kind, WashShare);
            wash.a = WashAlpha;
            return wash;
        }

        private void PruneGone()
        {
            foreach (GameObject slot in slots.Keys)
            {
                if (!slot) gone.Add(slot);
            }
            foreach (GameObject slot in gone)
            {
                slots.Remove(slot);
            }
            gone.Clear();
        }

        private static RectValues RectOf(RectTransform rect) =>
            new RectValues { Position = rect.anchoredPosition, Size = rect.sizeDelta };

        private static ImageValues LookOf(Image image) => new ImageValues
        {
            Sprite = image.sprite,
            Type = image.type,
            Color = image.color,
            PixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier
        };

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
        }

        private static void SetImage(Image image, Sprite sprite, Image.Type type, Color color, float multiplier)
        {
            if (image.sprite != sprite) image.sprite = sprite;
            if (image.type != type) image.type = type;
            if (!Same(image.color, color)) image.color = color;
            if (!Mathf.Approximately(image.pixelsPerUnitMultiplier, multiplier)) image.pixelsPerUnitMultiplier = multiplier;
        }

        private static void SetTexture(RawImage image, Texture texture, Color color)
        {
            if (image.texture != texture) image.texture = texture;
            SetColor(image, color);
        }

        private static void SetColor(Graphic graphic, Color color)
        {
            if (!Same(graphic.color, color)) graphic.color = color;
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance &&
            Mathf.Abs(a.b - b.b) < ColorTolerance && Mathf.Abs(a.a - b.a) < ColorTolerance;
    }
}
