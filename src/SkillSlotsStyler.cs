using System.Collections.Generic;
using System.Text;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Restyles the skill, equipment and key item slots in the bottom right: flat dark slots at the design canvas's size
    // and spacing (SkillRow), the equipment and key item at the skills' size, each past a thin divider and with a thin
    // ready outline in its own color, a top-down cooldown cover in place of the radial overlay, cooldowns and stocks in
    // Barlow Condensed with the stocks in their slots' bottom-right corners (CornerStock), Bandit's Desperado stacks
    // above the special slot (DesperadoCount), and the key labels (the
    // slots' and the inventory and sprint buttons') as small grey capitals without their dark plates, and the
    // scoreboard and sprint (or descend) buttons' icons as flat strokes (FlatIcons), with the tutorial popups above
    // them as dark panels (TutorialPopups). The equipment a Functional Coupler's swap or MUL-T's Retool switches to is
    // drawn inside the equipment slot (EquipmentDeck). The game keeps running the slots.
    internal sealed class SkillSlotsStyler : IStyler
    {
        // The inventory and sprint buttons and the key item slot, left of the skills.
        private const string ExtraButtonsPath = "Scaler/ExtraButtonPanels";
        // The scoreboard (Tab) and sprint buttons' icons, under the extra buttons. The game names both SprintIcon. The
        // sprint button also has a DescendIcon, which the game shows in its place while the body is a remote-operated
        // drone, when sprint flies it down.
        private const string ScoreboardIconPath = "InventoryCluster/SprintIcon";
        private const string SprintIconPath = "SprintCluster/SprintIcon";
        private const string DescendIconPath = "SprintCluster/DescendIcon";
        // The equipment and key item slots' background, under their display roots.
        private const string SlotBackgroundName = "BGPanel";
        // The key item slot's ready outline, like the equipment's, which the game ships turned off and never shows.
        private const string KeyItemOutlineName = "IsReadyPanel";
        private const string CoverName = "SevenUICooldownCover";

        // In the design canvas's pixels. The game draws cooldowns at the slot's full height; the canvas draws them
        // smaller.
        private const float CooldownFontSize = 30f;
        public const float StockFontSize = 18f;
        public const float KeyFontSize = 12f;
        // 1px at 12px, in hundredths of an em.
        private const float KeyTracking = 8f;

        private readonly HUD hud;
        private readonly Transform root;
        private readonly StyleRecorder recorder = new StyleRecorder();
        // The deck's own, so the EquipmentDeck setting can take it away without restoring the rest of the row.
        private readonly StyleRecorder deckRecorder = new StyleRecorder();
        private readonly List<SkillIcon> skills = new List<SkillIcon>();
        private readonly List<EquipmentIcon> equipment = new List<EquipmentIcon>();
        private readonly List<KeyItemIcon> keyItems = new List<KeyItemIcon>();
        private readonly List<InputBindingDisplayController> keys = new List<InputBindingDisplayController>();
        private SkillRow row;
        private SlotFitter equipmentFit;
        private EquipmentIcon mainEquipment;
        private EquipmentIcon alternateEquipment;
        private EquipmentDeck deck;
        private SlotFitter keyItemFit;
        private RectTransform extraButtons;
        private Vector2 extraButtonsPosition;
        private bool buttonsMoved;
        private KeyItemIcon keyItemSlot;
        private GameObject keyItemOutline;
        // The skills' and the equipment's charge counts, kept in their slots' corners.
        private readonly List<CornerStock> stocks = new List<CornerStock>();
        // Bandit's Desperado stacks above the special slot.
        private DesperadoCount desperado;

        public SkillSlotsStyler(HUD hud, Transform root)
        {
            this.hud = hud;
            this.root = root;
        }

        public bool Enabled => SevenUIPlugin.Settings.FlatPanels.Value;

        public void Apply()
        {
            Transform cluster = root.Find(HudPaths.BottomRightCluster);
            if (!cluster) return;
            // The row is sized first, as the other slots and the texts take their sizes from it.
            if (row == null)
            {
                row = SkillRow.Measure(hud, root);
                if (row == null) return;
                row.Apply(hud, cluster.Find(ExtraButtonsPath), recorder);
            }
            row.FollowDisplays(hud, recorder);
            cluster.GetComponentsInChildren(true, skills);
            foreach (SkillIcon skill in skills)
            {
                StyleSkill(skill);
            }
            AddDesperadoCount();
            skills.Clear();
            cluster.GetComponentsInChildren(true, equipment);
            foreach (EquipmentIcon slot in equipment)
            {
                StyleEquipment(slot);
            }
            equipment.Clear();
            AddDeck();
            // Before the key item, which is among the extra buttons and whose key is then sized to the skills'.
            Transform buttons = cluster.Find(ExtraButtonsPath);
            if (buttons)
            {
                StyleKeys(buttons);
                StyleIcon(buttons.Find(ScoreboardIconPath), FlatIcons.Scoreboard);
                StyleIcon(buttons.Find(SprintIconPath), FlatIcons.Sprint);
                StyleIcon(buttons.Find(DescendIconPath), FlatIcons.Descend);
            }
            TutorialPopups.Style(hud, row, recorder);
            cluster.GetComponentsInChildren(true, keyItems);
            foreach (KeyItemIcon slot in keyItems)
            {
                FlattenBackground(slot.displayRoot);
                StyleKeyItemOutline(slot);
                FitKeyItem(slot);
                MatchSkillKeys(slot.displayRoot);
            }
            keyItems.Clear();
        }

        public void Restore()
        {
            deckRecorder.Restore();
            recorder.Restore();
            row = null;
            equipmentFit = null;
            mainEquipment = null;
            alternateEquipment = null;
            deck = null;
            keyItemFit = null;
            extraButtons = null;
            keyItemSlot = null;
            keyItemOutline = null;
            stocks.Clear();
            desperado = null;
        }

        // The equipment slot as drawn, the right end of the skill row, once fitted.
        public RectTransform EquipmentSlot => equipmentFit != null && equipmentFit.Alive ? equipmentFit.Display : null;

        // Whether the game shows the key item slot (it hides the whole KeyItemIcon object otherwise), or false before
        // it is fitted. Read by the SevenUI.Tests plugin.
        internal bool KeyItemShown => keyItemSlot && keyItemFit != null && keyItemFit.Alive && keyItemSlot.gameObject.activeInHierarchy;

        // The buttons beside the key item slot, shifted left while it shows. Read by the SevenUI.Tests plugin.
        internal RectTransform ExtraButtons => extraButtons;

        // Every frame while applied, so the two slots follow the skills.
        public void Update()
        {
            equipmentFit?.Update();
            deck?.Update();
            desperado?.Update();
            stocks.RemoveAll(stock => !stock.Alive);
            foreach (CornerStock stock in stocks)
            {
                stock.Update();
            }
            // Before the key item's display is placed again, against the skills, after its slot moves.
            FollowKeyItem();
            keyItemFit?.Update();
            ShowKeyItemOutline();
        }

        private void StyleSkill(SkillIcon skill)
        {
            Flatten(skill.GetComponent<Image>());
            // The game shows the ready outline by turning its object on and off, so turning off its image keeps it
            // hidden. The icon still goes grey while the skill isn't ready.
            if (skill.isReadyPanelObject)
            {
                recorder.Disable(skill.isReadyPanelObject.GetComponent<Image>());
            }
            if (skill.cooldownRemapPanel && skill.iconImage && !skill.transform.Find(CoverName))
            {
                AddCover(skill);
            }
            StyleNumbers(skill.cooldownText, skill.stockText);
            KeepInCorner(skill.stockText, (RectTransform)skill.transform);
            StyleKeys(skill.transform);
        }

        // On the special slot, which is the same slot for every survivor; it shows only for Bandit's Desperado.
        private void AddDesperadoCount()
        {
            if (desperado != null && desperado.Alive) return;
            foreach (SkillIcon skill in skills)
            {
                if (skill.targetSkillSlot == SkillSlot.Special)
                {
                    desperado = DesperadoCount.Create(hud, skill, row, recorder);
                    return;
                }
            }
        }

        private void StyleEquipment(EquipmentIcon slot)
        {
            FlattenBackground(slot.displayRoot);
            // The equipment keeps its ready outline, thin and in the equipment tier's orange.
            Image ready = slot.isReadyPanelObject ? slot.isReadyPanelObject.GetComponent<Image>() : null;
            if (ready)
            {
                recorder.Record(ready);
                ready.sprite = FlatSprite.Outline;
                ready.type = Image.Type.Sliced;
                ready.color = Palette.Equipment;
            }
            StyleNumbers(slot.cooldownText, slot.stockText);
            StyleKeys(slot.transform);
            // The main slot; the alternate one, which shows the next equipment, is shown by the deck inside the main slot.
            if (slot.displayAlternateEquipment)
            {
                alternateEquipment = slot;
            }
            else if (slot.displayRoot && slot.displayRoot.transform.Find(SlotBackgroundName) &&
                     (equipmentFit == null || !equipmentFit.Alive))
            {
                equipmentFit = Fit(slot.displayRoot, false);
                if (equipmentFit == null) return;
                mainEquipment = slot;
                KeepInCorner(slot.stockText, equipmentFit.Display);
            }
            if (!slot.displayAlternateEquipment)
            {
                MatchSkillKeys(slot.displayRoot);
            }
        }

        // On the main slot as fitted, once both slots are found.
        private void AddDeck()
        {
            if (!SevenUIPlugin.Settings.EquipmentDeck.Value)
            {
                if (deck != null)
                {
                    deckRecorder.Restore();
                    deck = null;
                }
                return;
            }
            if (deck != null && deck.Alive || equipmentFit == null || !equipmentFit.Alive || !mainEquipment || !alternateEquipment) return;
            deck = new EquipmentDeck(mainEquipment, alternateEquipment, equipmentFit.Display, row, deckRecorder);
        }

        // The equipment and key item slots are drawn at a larger scale than the skills, with their key plates further
        // below them, so their keys would come out bigger and lower than the skills' once the slots are the skills'
        // size. Their keys get the skills' size, and the main key plate the skills' distance below the slot. Both
        // plates sit at their slot's center, as the skills' do.
        private void MatchSkillKeys(GameObject displayRoot)
        {
            if (!displayRoot || hud.skillIcons == null || hud.skillIcons.Length == 0 || !hud.skillIcons[0]) return;
            InputBindingDisplayController skillKey = hud.skillIcons[0].GetComponentInChildren<InputBindingDisplayController>(true);
            RectTransform skillPlate = skillKey ? skillKey.transform.parent as RectTransform : null;
            if (!skillPlate || !skillPlate.parent) return;
            displayRoot.GetComponentsInChildren(true, keys);
            for (int i = 0; i < keys.Count; i++)
            {
                TMP_Text label = keys[i].GetComponent<TMP_Text>();
                if (label)
                {
                    recorder.Record(label);
                    label.fontSize = row.FontSize(label.transform, KeyFontSize);
                }
                // The first is the slot's own key; the rest are the equipment's swap keys, placed by the game.
                RectTransform plate = keys[i].transform.parent as RectTransform;
                if (i == 0 && plate && plate.parent == displayRoot.transform && !recorder.HasPosition(plate))
                {
                    float scale = skillPlate.parent.lossyScale.y / displayRoot.transform.lossyScale.y;
                    recorder.SetAnchoredPosition(plate, new Vector2(plate.anchoredPosition.x, skillPlate.anchoredPosition.y * scale));
                }
            }
            keys.Clear();
        }

        private void KeepInCorner(TMP_Text stock, RectTransform slot)
        {
            if (!stock || !slot || stocks.Exists(kept => kept.Stock == stock)) return;
            stocks.Add(new CornerStock(stock, slot, row, recorder));
        }

        // Thin, in the game's key item color (the blue the N'tormat's icon is outlined in), as the equipment's is in
        // the equipment's orange.
        private void StyleKeyItemOutline(KeyItemIcon slot)
        {
            if (slot == keyItemSlot && keyItemOutline) return;
            Transform outline = slot.displayRoot ? slot.displayRoot.transform.Find(KeyItemOutlineName) : null;
            Image image = outline ? outline.GetComponent<Image>() : null;
            if (!image) return;
            recorder.Record(image);
            image.sprite = FlatSprite.Outline;
            image.type = Image.Type.Sliced;
            image.color = ColorCatalog.GetColor(ColorCatalog.ColorIndex.KeyItem);
            recorder.SetActive(outline.gameObject, false);
            keyItemSlot = slot;
            keyItemOutline = outline.gameObject;
        }

        // While the slot holds a key item that is ready, as the game shows the equipment's.
        private void ShowKeyItemOutline()
        {
            if (!keyItemSlot || !keyItemOutline) return;
            KeyItemIcon.DisplayData shown = keyItemSlot.currentDisplayData;
            bool ready = shown.keyItemDef && shown.isReady;
            if (keyItemOutline.activeSelf != ready)
            {
                keyItemOutline.SetActive(ready);
            }
        }

        private void FitKeyItem(KeyItemIcon slot)
        {
            if (!slot.displayRoot || keyItemFit != null && keyItemFit.Alive) return;
            keyItemFit = Fit(slot.displayRoot, true, slot.extraDisplayHolder as RectTransform);
            if (keyItemFit == null) return;
            keyItemSlot = slot;
            // On the display, which stays active: the game hides the whole KeyItemIcon object, and the divider with
            // it as its descendant.
            if (!keyItemFit.Display.Find(SkillRow.DividerName))
            {
                row.AddDivider(keyItemFit.Display, recorder);
            }
            // Where the skill row left the buttons, kept across refits so they are never moved twice.
            RectTransform group = slot.transform.parent as RectTransform;
            if (!group || group == extraButtons) return;
            extraButtons = group;
            recorder.SetAnchoredPosition(group, group.anchoredPosition);
            extraButtonsPosition = group.anchoredPosition;
            buttonsMoved = false;
        }

        // The inventory and sprint buttons sit a fixed distance left of the key item slot in the game's layout, which
        // places them by the slot's own width; while the slot shows, past its divider, they all move left by the
        // divider's extra gap. The game keeps the slot's display active and hides the whole KeyItemIcon object when
        // there is no key item (ShouldDisplayKeyItemSlot), so that object's activeInHierarchy is what is read. The
        // slot's display is placed against the skills, so it stays where it is.
        private void FollowKeyItem()
        {
            if (!extraButtons || !keyItemSlot || keyItemFit == null || !keyItemFit.Alive) return;
            bool shown = keyItemSlot.gameObject.activeInHierarchy;
            if (shown == buttonsMoved) return;
            buttonsMoved = shown;
            float shift = shown ? row.ScalerLength(SkillRow.DividedExtraGap) : 0f;
            extraButtons.anchoredPosition = extraButtonsPosition - new Vector2(shift, 0f);
        }

        // Past a divider before the first skill (M1) or after the last (R).
        private SlotFitter Fit(GameObject displayRoot, bool leftOfRow, RectTransform follower = null)
        {
            SkillIcon[] icons = hud.skillIcons;
            if (icons == null || icons.Length < 2 || !icons[0] || !icons[1] || !icons[icons.Length - 1] || !icons[icons.Length - 2]) return null;
            Transform end = leftOfRow ? icons[0].transform : icons[icons.Length - 1].transform;
            Transform inner = leftOfRow ? icons[1].transform : icons[icons.Length - 2].transform;
            return new SlotFitter((RectTransform)displayRoot.transform, (RectTransform)end, (RectTransform)inner, leftOfRow,
                SkillRow.DividedExtraGapShare, recorder, follower);
        }

        private void FlattenBackground(GameObject displayRoot)
        {
            if (!displayRoot) return;
            RectTransform background = displayRoot.transform.Find(SlotBackgroundName) as RectTransform;
            if (!background) return;
            Flatten(background.GetComponent<Image>());
            // The game's background reaches a little past the slot; flat, it fills the slot exactly, like a skill's.
            if (background.sizeDelta != Vector2.zero)
            {
                Vector2 size = background.sizeDelta;
                recorder.SetAnchoredPosition(background, Vector2.zero);
                background.sizeDelta = Vector2.zero;
                recorder.OnRestore(() =>
                {
                    if (background)
                    {
                        background.sizeDelta = size;
                    }
                });
            }
        }

        private void Flatten(Image image)
        {
            if (!image) return;
            recorder.Record(image);
            UiFactory.Flatten(image, Palette.Trough);
        }

        // Hides the game's radial overlay as a group (the game turns it on and off and sets its color every frame) and
        // adds the cover just above the icon, under the cooldown number.
        private void AddCover(SkillIcon skill)
        {
            GameObject overlay = skill.cooldownRemapPanel.gameObject;
            if (!overlay.GetComponent<CanvasGroup>())
            {
                CanvasGroup group = overlay.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
                recorder.Add(group);
            }

            GameObject cover = new GameObject(CoverName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cover.layer = skill.gameObject.layer;
            RectTransform rect = (RectTransform)cover.transform;
            rect.SetParent(skill.transform, false);
            rect.SetSiblingIndex(skill.iconImage.transform.GetSiblingIndex() + 1);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = cover.GetComponent<Image>();
            image.color = Palette.CooldownCover;
            image.raycastTarget = false;
            image.enabled = false;
            CooldownCover follower = cover.AddComponent<CooldownCover>();
            follower.Overlay = skill.cooldownRemapPanel;
            follower.Cover = image;
            recorder.Add(cover);
        }

        private void StyleNumbers(TMP_Text cooldown, TMP_Text stock)
        {
            if (cooldown)
            {
                recorder.Record(cooldown);
                cooldown.fontSize = row.FontSize(cooldown.transform, CooldownFontSize);
                cooldown.color = Palette.Text;
            }
            if (stock)
            {
                recorder.Record(stock);
                stock.fontSize = row.FontSize(stock.transform, StockFontSize);
                stock.fontStyle |= FontStyles.Bold;
                stock.color = Palette.Text;
            }
        }

        // The key labels (and the equipment's swap keys) sit on small dark plates; the plates go and the labels become
        // grey spaced capitals. A plate is the label's parent, unless the label sits right under the slot.
        private void StyleKeys(Transform slot)
        {
            slot.GetComponentsInChildren(true, keys);
            foreach (InputBindingDisplayController key in keys)
            {
                TMP_Text label = key.GetComponent<TMP_Text>();
                if (label)
                {
                    recorder.Record(label);
                    label.fontSize = row.FontSize(label.transform, KeyFontSize);
                    label.fontStyle = (label.fontStyle | FontStyles.UpperCase | FontStyles.Bold) & ~FontStyles.Italic;
                    label.characterSpacing = KeyTracking;
                    label.color = Palette.HeaderText;
                }
                Transform plate = key.transform.parent;
                if (plate && plate != slot)
                {
                    recorder.Disable(plate.GetComponent<Image>());
                }
            }
            keys.Clear();
        }

        // In the canvas's flat strokes, in the text white; the game's icons are tinted off-white and pale blue.
        private void StyleIcon(Transform icon, Sprite sprite)
        {
            Image image = icon ? icon.GetComponent<Image>() : null;
            if (!image || image.sprite == sprite) return;
            recorder.Record(image);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = Palette.Text;
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  restyled skill slot values: {recorder.Count}");
            Transform cluster = root.Find(HudPaths.BottomRightCluster);
            if (!cluster) return;
            foreach (CooldownCover cover in cluster.GetComponentsInChildren<CooldownCover>(true))
            {
                output.AppendLine($"  {cover.transform.parent.name}: cooldown cover {cover.ShownRemaining:P0}");
            }
        }
    }
}
