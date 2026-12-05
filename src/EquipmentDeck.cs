using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // The equipment a Functional Coupler's swap (Interact + Equipment) or MUL-T's Retool switches to, drawn inside the
    // equipment slot's square so nothing hangs above it: the equipment in use keeps the whole slot; a pip top left for
    // each set in the game's order (the one in use filled, so it steps along, the next outlined, the rest dim); for a
    // Coupler's swap, the player's own "E+Q" top right; and the next equipment in a round badge bottom left, grey with
    // its seconds and a ring filling as it recharges. The game draws only the next one, in a slot of its own right of the
    // equipment slot, which the tight margins put off the screen. That slot keeps running, invisible, and the badge
    // copies its icon, its grey and its cooldown; the pips come from the inventory. When the active equipment changes,
    // the old next icon grows from the badge into the slot while the new one fades in on the badge.
    internal sealed class EquipmentDeck
    {
        public const string Name = "SevenUIEquipmentDeck";
        public const string PipName = "Pip";
        public const string BadgeName = "Badge";
        public const string IconName = "Icon";
        public const string RingName = "Ring";
        public const string ProgressName = "Progress";
        public const string KeysName = "Keys";
        public const string SwapName = "SevenUIEquipmentSwap";
        // A pip for the equipment in use and each one after it, up to here; with more sets than this the last ones have
        // no pip, since the row would run into the keys. The Coupler gives a few sets, so five is rarely reached.
        public const int PipCap = 5;
        public const float SwapSeconds = 0.25f;

        // Every length below is in pixels of the 2560x1440 design, where the equipment slot is 90 wide. The parts are
        // placed as shares of the slot's side, so they grow and shrink with the slot.
        private const float SlotPixels = 90f;
        private const float PipSize = 6f;
        private const float PipStep = 10f;
        private const float PipLeft = 8f;
        private const float PipTop = 7f;
        private const float KeysTop = 4f;
        private const float KeysHeight = 14f;
        private const float KeysRight = 5f;
        private const float KeysWidth = 60f;
        private const float BadgeSize = 34f;
        private const float BadgeInset = 4f;
        // Font sizes in the design's pixels; the HUD's canvas is smaller (HudUnits.CanvasHeight).
        private const float DesignHeight = 1440f;
        private const float KeyFontSize = 12f;
        private const float CooldownFontSize = 16f;
        private const float DimPipAlpha = 0.35f;
        private const float RingAlpha = 0.55f;

        private readonly EquipmentIcon main;
        private readonly EquipmentIcon alternate;
        private readonly GameObject deck;
        private readonly GameObject keys;
        private readonly Image[] pips = new Image[PipCap];
        private readonly PipRole[] pipRoles = new PipRole[PipCap];

        private enum PipRole
        {
            InUse,
            Next,
            Later,
        }
        private readonly RawImage badgeIcon;
        private readonly Image progress;
        private readonly TMP_Text cooldown;
        private readonly GameObject swap;
        private readonly RawImage growing;
        private readonly List<EquipmentIndex> queue = new List<EquipmentIndex>();
        private EquipmentLocation nextLocation;
        private Inventory inventory;
        private EquipmentLocation location;
        private Texture lastNext;
        private float swapStart = -1f;
        // The most seconds the next equipment was seen to have left, as its cooldown's length: the game doesn't keep it.
        private EquipmentIndex trackedIndex = EquipmentIndex.None;
        private float trackedTotal;

        public EquipmentDeck(EquipmentIcon main, EquipmentIcon alternate, RectTransform slot, SkillRow row, StyleRecorder recorder)
        {
            this.main = main;
            this.alternate = alternate;
            // Kept when the look is turned off, only shown again: turned straight back on, a new group couldn't be
            // added while the old one waited to be destroyed at the frame's end.
            CanvasGroup hidden = alternate.GetComponent<CanvasGroup>();
            if (!hidden)
            {
                hidden = alternate.gameObject.AddComponent<CanvasGroup>();
            }
            hidden.alpha = 0f;
            hidden.interactable = false;
            hidden.blocksRaycasts = false;
            recorder.OnRestore(() =>
            {
                if (!hidden) return;
                hidden.alpha = 1f;
                hidden.interactable = true;
                hidden.blocksRaycasts = true;
            });

            // Under the deck while it plays, its face hiding the slot's own icon and outline, so the pips and the badge
            // stay in view.
            RectTransform swapRect = UiFactory.NewObject(SwapName, slot);
            UiFactory.Stretch(swapRect);
            UiFactory.Stretch(UiFactory.NewImage("Face", swapRect, Palette.Trough).rectTransform);
            growing = UiFactory.NewObject("Next", swapRect).gameObject.AddComponent<RawImage>();
            growing.raycastTarget = false;
            swap = swapRect.gameObject;
            swap.SetActive(false);
            recorder.Add(swap);

            RectTransform root = UiFactory.NewObject(Name, slot);
            UiFactory.Stretch(root);
            for (int i = 0; i < PipCap; i++)
            {
                pips[i] = AddPip(root, i);
            }
            keys = AddKeys(root, row);

            RectTransform badge = UiFactory.NewObject(BadgeName, root);
            PlaceBadge(badge);
            Image face = UiFactory.NewImage("Face", badge, Color.white);
            face.sprite = FlatIcons.Disc;
            UiFactory.Stretch(face.rectTransform);
            // Clips the icon to the circle, and is not drawn itself.
            face.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            badgeIcon = UiFactory.NewObject(IconName, face.rectTransform).gameObject.AddComponent<RawImage>();
            badgeIcon.raycastTarget = false;
            badgeIcon.color = Color.clear;
            UiFactory.Stretch(badgeIcon.rectTransform);
            cooldown = NewLabel("Cooldown", face.rectTransform, main.cooldownText);
            UiFactory.Stretch(cooldown.rectTransform);
            cooldown.fontSize = row.FontSize(cooldown.transform, CooldownFontSize * HudUnits.CanvasHeight / DesignHeight);
            cooldown.fontStyle = FontStyles.Bold;
            cooldown.alignment = TextAlignmentOptions.Center;
            cooldown.gameObject.AddComponent<CondensedText>();
            cooldown.gameObject.SetActive(false);
            Color ring = Palette.Text;
            ring.a = RingAlpha;
            Image outline = UiFactory.NewImage(RingName, badge, ring);
            outline.sprite = FlatIcons.BadgeRing;
            UiFactory.Stretch(outline.rectTransform);
            progress = UiFactory.NewImage(ProgressName, badge, Palette.Equipment);
            progress.sprite = FlatIcons.BadgeRing;
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = (int)Image.Origin360.Top;
            progress.fillClockwise = true;
            UiFactory.Stretch(progress.rectTransform);
            progress.gameObject.SetActive(false);

            deck = root.gameObject;
            deck.SetActive(false);
            recorder.Add(deck);
        }

        public bool Alive => deck && main && alternate;

        // Read by the SevenUI.Tests plugin.
        public bool Swapping => swapStart >= 0f;

        // Every frame: a few reads per equipment held, and the growing icon moved while the swap plays.
        public void Update()
        {
            if (!Alive) return;
            Inventory now = main.targetInventory;
            EquipmentLocation at = now ? now.activeEquipmentLocation : default;
            bool swapped = now && now == inventory && (at.slot != location.slot || at.set != location.set);
            inventory = now;
            location = at;
            ReadQueue(now, at);
            if (swapped && lastNext)
            {
                StartSwap();
            }

            // Shown whenever the game shows its alternate slot: with two sets or slots, even when the next is empty, so
            // the keys and pips stay and the badge is an empty disc.
            bool shown = alternate.displayRoot && alternate.displayRoot.activeSelf;
            if (deck.activeSelf != shown)
            {
                deck.SetActive(shown);
            }
            // The keys switch a Coupler's sets; MUL-T's Retool switches his slots with a skill of its own.
            bool sets = now && now.accessibleEquipmentSetCount > 1;
            if (keys.activeSelf != sets)
            {
                keys.SetActive(sets);
            }
            ShowPips(now, at);
            ShowBadge(now, Animate());
            lastNext = badgeIcon.texture;
        }

        // A pip per set (or per MUL-T slot), in the game's order, so the filled one steps along as you swap and wraps
        // back to the first. Past PipCap, the pips show a window that keeps the one in use and, where it fits, the next.
        private void ShowPips(Inventory now, EquipmentLocation at)
        {
            int total = queue.Count + 1;
            int active = 0;
            if (now)
            {
                active = (int)(now.accessibleEquipmentSetCount > 1 ? at.set : at.slot);
            }
            active = Mathf.Clamp(active, 0, total - 1);
            int next = (active + 1) % total;
            int first = Mathf.Clamp(active + 2 - PipCap, 0, Mathf.Max(0, total - PipCap));
            for (int i = 0; i < PipCap; i++)
            {
                int place = first + i;
                bool shown = place < total;
                if (pips[i].gameObject.activeSelf != shown)
                {
                    pips[i].gameObject.SetActive(shown);
                }
                if (!shown) continue;
                PipRole role = place == active ? PipRole.InUse : place == next ? PipRole.Next : PipRole.Later;
                if (pipRoles[i] != role)
                {
                    pipRoles[i] = role;
                    ColorPip(pips[i], role);
                }
            }
        }

        // In the order the swap reaches them: the active slot's other equipment sets, or with MUL-T's two slots and no
        // Coupler, the other slot's equipment, as the game's own slot shows it. Read only.
        private void ReadQueue(Inventory now, EquipmentLocation at)
        {
            queue.Clear();
            if (!now) return;
            int sets = now.accessibleEquipmentSetCount;
            if (sets > 1)
            {
                for (int k = 1; k < sets; k++)
                {
                    EquipmentLocation later = at;
                    later.set = (uint)((at.set + k) % sets);
                    queue.Add(now.GetEquipment(in later).equipmentIndex);
                    if (k == 1)
                    {
                        nextLocation = later;
                    }
                }
            }
            else if (now.equipmentSlotCount > 1)
            {
                nextLocation = now.nextSlotEquipmentLocation;
                queue.Add(now.GetEquipment(in nextLocation).equipmentIndex);
            }
        }

        // The badge copies the game's alternate slot, which shows the disabled picture when equipment is disabled, its
        // grey while recharging and its seconds; the ring fills with the share of the cooldown that has passed.
        private void ShowBadge(Inventory now, float fade)
        {
            Texture texture = null;
            Color color = Color.clear;
            if (queue.Count > 0 && alternate.iconImage)
            {
                texture = alternate.iconImage.texture;
                color = alternate.iconImage.color;
            }
            if (!texture)
            {
                color = Color.clear;
            }
            color.a *= fade;
            if (badgeIcon.texture != texture)
            {
                badgeIcon.texture = texture;
            }
            if (badgeIcon.color != color)
            {
                badgeIcon.color = color;
            }

            TMP_Text seconds = alternate.cooldownText;
            bool counting = seconds && seconds.gameObject.activeSelf && texture;
            if (cooldown.gameObject.activeSelf != counting)
            {
                cooldown.gameObject.SetActive(counting);
            }
            if (counting && cooldown.text != seconds.text)
            {
                cooldown.text = seconds.text;
            }
            if (progress.gameObject.activeSelf != counting)
            {
                progress.gameObject.SetActive(counting);
            }
            EquipmentIndex next = queue.Count > 0 ? queue[0] : EquipmentIndex.None;
            if (next != trackedIndex || !counting)
            {
                trackedIndex = next;
                trackedTotal = 0f;
            }
            if (counting)
            {
                float left = 0f;
                if (now && next != EquipmentIndex.None)
                {
                    // Reads the stored finish time only; nothing is charged or started.
                    Run.FixedTimeStamp finish = now.GetEquipment(in nextLocation).chargeFinishTime;
                    left = finish.isInfinity ? 0f : finish.timeUntilClamped;
                }
                trackedTotal = Mathf.Max(trackedTotal, left);
                progress.fillAmount = trackedTotal > 0f ? Mathf.Clamp01(1f - left / trackedTotal) : 0f;
            }
        }

        private void StartSwap()
        {
            growing.texture = lastNext;
            growing.color = Color.white;
            swapStart = Time.unscaledTime;
            swap.SetActive(true);
        }

        // The old next icon grows from the badge's place into the slot. Returns how much of the badge's new icon shows,
        // which fades in meanwhile.
        private float Animate()
        {
            if (!Swapping) return 1f;
            float elapsed = (Time.unscaledTime - swapStart) / SwapSeconds;
            if (elapsed >= 1f)
            {
                swapStart = -1f;
                swap.SetActive(false);
                return 1f;
            }
            float eased = Mathf.SmoothStep(0f, 1f, elapsed);
            Vector2 min = BadgeShare(BadgeInset);
            Vector2 max = BadgeShare(BadgeInset + BadgeSize);
            SetAnchors(growing.rectTransform, Vector2.Lerp(min, Vector2.zero, eased), Vector2.Lerp(max, Vector2.one, eased));
            return eased;
        }

        private static Vector2 BadgeShare(float pixels) => new Vector2(pixels, pixels) / SlotPixels;

        private static void PlaceBadge(RectTransform badge)
        {
            SetAnchors(badge, BadgeShare(BadgeInset), BadgeShare(BadgeInset + BadgeSize));
        }

        // The equipment in use filled in the equipment's orange, the next outlined in the text's color, the rest
        // outlined dim.
        private static void ColorPip(Image pip, PipRole role)
        {
            Color color = role == PipRole.InUse ? Palette.Equipment : Palette.Text;
            if (role == PipRole.Later)
            {
                color.a = DimPipAlpha;
            }
            pip.color = color;
            pip.sprite = role == PipRole.InUse ? FlatIcons.Disc : FlatIcons.PipRing;
        }

        // Pip i, from the top left, colored as the first in use until the deck first updates.
        private Image AddPip(RectTransform root, int i)
        {
            float left = PipLeft + PipStep * i;
            Image pip = UiFactory.NewImage(PipName + i, root, Palette.Text);
            pipRoles[i] = i == 0 ? PipRole.InUse : i == 1 ? PipRole.Next : PipRole.Later;
            ColorPip(pip, pipRoles[i]);
            SetAnchors(pip.rectTransform, new Vector2(left, SlotPixels - PipTop - PipSize) / SlotPixels,
                new Vector2(left + PipSize, SlotPixels - PipTop) / SlotPixels);
            return pip;
        }

        // "E+Q": the game's binding display for Interact and Equipment, which shows the player's own keys or their
        // gamepad's buttons, with a plus between, right-aligned in the top right corner. Barlow Condensed with the soft
        // shadow, over whatever the slot's icon is.
        private GameObject AddKeys(RectTransform root, SkillRow row)
        {
            RectTransform keys = UiFactory.NewObject(KeysName, root);
            SetAnchors(keys, new Vector2(1f - (KeysRight + KeysWidth) / SlotPixels, 1f - (KeysTop + KeysHeight) / SlotPixels),
                new Vector2(1f - KeysRight / SlotPixels, 1f - KeysTop / SlotPixels));
            HorizontalLayoutGroup layout = keys.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            InputBindingDisplayController slotKey = main.GetComponentInChildren<InputBindingDisplayController>(true);
            TMP_Text style = slotKey ? slotKey.GetComponent<TMP_Text>() : null;
            float size = KeyFontSize * HudUnits.CanvasHeight / DesignHeight;
            NewKey(keys, style, "Interact", row, size);
            TMP_Text plus = NewLabel("Plus", keys, style);
            StyleKey(plus, row, size);
            plus.text = "+";
            NewKey(keys, style, "Equipment", row, size);
            keys.gameObject.SetActive(false);
            return keys.gameObject;
        }

        private static void NewKey(Transform parent, TMP_Text style, string action, SkillRow row, float size)
        {
            TMP_Text label = NewLabel(action, parent, style);
            StyleKey(label, row, size);
            // Added after the text, which it fills in, and named before it wakes: it looks its binding up as soon as it
            // is enabled. It brings its own event system locator.
            label.gameObject.SetActive(false);
            label.gameObject.AddComponent<InputBindingDisplayController>().actionName = action;
            label.gameObject.SetActive(true);
        }

        private static void StyleKey(TMP_Text label, SkillRow row, float size)
        {
            label.fontSize = row.FontSize(label.transform, size);
            label.gameObject.AddComponent<CondensedText>();
            label.fontSharedMaterial = FontLibrary.SoftShadow(label.fontSharedMaterial);
        }

        private static TMP_Text NewLabel(string name, Transform parent, TMP_Text style)
        {
            TextMeshProUGUI label = UiFactory.NewObject(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (style)
            {
                label.font = style.font;
                label.fontSharedMaterial = style.fontSharedMaterial;
                label.fontSize = style.fontSize;
                label.fontStyle = style.fontStyle;
                label.characterSpacing = style.characterSpacing;
                label.color = style.color;
            }
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
