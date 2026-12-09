using System.Text;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Drifter's bag display as a SevenUI panel (design D1): one flat panel right above the skills from M1 to R, with
    // what she carries on an item-slot tile, its name, how heavy it is, and its durability as one pip per smack it can
    // still take (a health bar for a creature). The game's own display (BaggedCardController and the weight arrow, in
    // the overlay the game makes when something is bagged) stays in place, made invisible, and keeps working; the panel
    // reads the same sources it does. Shows only what the game shows: the breakout timer is random and not shown.
    internal sealed class BagPanel
    {
        public const string HolderName = "SevenUIBagPanel";
        // In the design canvas's pixels, where a skill slot is SkillRow.SlotSize wide: a 60-high panel 18 above the
        // slots, a 48 tile with a 44 icon, then the name and weight on one line, the durability's label and count under
        // them, and the pips at the bottom.
        public const float Height = 60f;
        public const float RowGap = 18f;
        private const float Padding = 6f;
        public const float TileSize = 48f;
        public const float IconSize = 44f;
        private const float TextLeft = Padding + TileSize + 9f;
        public const float NameFontSize = 17f;
        private const float NameHeight = 22f;
        public const float SmallFontSize = 11f;
        private const float DetailTop = 31f;
        private const float DetailHeight = 13f;
        private const float GlyphSize = 12f;
        private const float GlyphGap = 3f;
        private const float WeightGap = 8f;
        public const float MeterHeight = 6f;
        private const float PipGap = 2f;
        // Objects last 8 smacks (12 or 20 for big ones, SpecialObjectAttributes.Start); more than this shows as a bar.
        public const int MaxPips = 20;
        // The game's own low mark on a bagged object's health bar (HealthBar, from its altSource).
        public const int LowDurability = 2;
        // The weight arrow's color steps (BaggedObject.SetOverlayIconColor), here in the HUD's palette, and the most
        // the bag counts (DrifterBagController.maxMass).
        public const float LightMass = 100f;
        public const float MediumMass = 350f;
        public const float MaxMass = 700f;
        private const string WeightGlyphKey = "bag_weight";
        private const float MoveTolerance = 0.01f;

        private readonly BaggedCardController card;
        private readonly HUD hud;
        private readonly RectTransform root;
        private readonly RectTransform holder;
        private readonly RawImage icon;
        private readonly TMP_Text nameText;
        private readonly Image glyph;
        private readonly TMP_Text weightText;
        private readonly TMP_Text detailLabel;
        private readonly TMP_Text countText;
        private readonly RectTransform meter;
        private readonly Image[] pips = new Image[MaxPips];
        private readonly float[] pipLefts = new float[MaxPips];
        private readonly float[] pipWidths = new float[MaxPips];
        private readonly Image barTrough;
        private readonly Image barFill;
        private readonly Vector3[] corners = new Vector3[4];
        private readonly StringBuilder builder = new StringBuilder();

        private GameObject source;
        private SpecialObjectAttributes attributes;
        private HealthComponent health;
        private DrifterBagController bag;
        private Texture iconTexture;
        private bool shownBagIcons;
        private string shownName;
        private float shownMass = -1f;
        private int shownValue = -1;
        private int shownMax = -1;
        private float shownWidth = -1f;
        private float shownScreenLeft = float.NaN;
        private float shownScreenRight = float.NaN;

        private BagPanel(BaggedCardController card, HUD hud, RectTransform root, RectTransform holder, RawImage icon,
            TMP_Text nameText, Image glyph, TMP_Text weightText, TMP_Text detailLabel, TMP_Text countText,
            RectTransform meter, Image barTrough, Image barFill)
        {
            this.card = card;
            this.hud = hud;
            this.root = root;
            this.holder = holder;
            this.icon = icon;
            this.nameText = nameText;
            this.glyph = glyph;
            this.weightText = weightText;
            this.detailLabel = detailLabel;
            this.countText = countText;
            this.meter = meter;
            this.barTrough = barTrough;
            this.barFill = barFill;
        }

        public bool Alive => card && holder;
        public BaggedCardController Card => card;
        // The tests read what the panel draws.
        public RectTransform Holder => holder;
        public RawImage Icon => icon;
        public TMP_Text Name => nameText;
        public TMP_Text Weight => weightText;
        public Image WeightGlyph => glyph;
        public TMP_Text DetailLabel => detailLabel;
        public TMP_Text Count => countText;
        public int ShownPips { get; private set; }
        public bool ShowsBar => barTrough && barTrough.enabled;
        public Image[] Pips => pips;
        public Image BarFill => barFill;

        // The overlay the card is in: the object the game made from its overlay prefab, which holds the ChildLocator
        // BaggedObject finds the card and the weight arrow through.
        public static RectTransform OverlayOf(BaggedCardController card)
        {
            ChildLocator locator = card.GetComponentInParent<ChildLocator>();
            return locator ? locator.transform as RectTransform : null;
        }

        public static BagPanel Style(BaggedCardController card, HUD hud, StyleRecorder recorder)
        {
            RectTransform root = OverlayOf(card);
            if (!root || card.nameLabel == null) return null;

            // The game's parts stay active and keep updating, faded out by a group each, which the game doesn't touch
            // (it turns the portrait on and off itself every frame).
            foreach (Transform child in root)
            {
                CanvasGroup group = child.GetComponent<CanvasGroup>();
                if (group)
                {
                    float alpha = group.alpha;
                    recorder.OnRestore(() =>
                    {
                        if (group) group.alpha = alpha;
                    });
                }
                else
                {
                    group = child.gameObject.AddComponent<CanvasGroup>();
                    recorder.Add(group);
                }
                group.alpha = 0f;
            }
            Graphic own = root.GetComponent<Graphic>();
            if (own) recorder.Disable(own);

            RectTransform holder = UiFactory.NewObject(HolderName, root);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = Vector2.zero;
            holder.gameObject.AddComponent<LayoutIgnorer>();
            recorder.Add(holder.gameObject);
            UiFactory.Stretch(UiFactory.NewImage("Background", holder, Palette.Panel).rectTransform);

            Image tile = UiFactory.NewImage("Tile", holder, Palette.ItemSlot);
            Place(tile.rectTransform, Padding, Padding, TileSize, TileSize);
            RawImage icon = UiFactory.NewObject("Icon", tile.transform).gameObject.AddComponent<RawImage>();
            icon.raycastTarget = false;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);

            TMP_Text like = card.nameLabel;
            TMP_Text nameText = NewLabel("Name", holder, like, NameFontSize, Palette.Text, TextAlignmentOptions.Left);
            nameText.fontStyle = FontStyles.Bold;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text weightText = NewLabel("Weight", holder, like, SmallFontSize, Palette.Text, TextAlignmentOptions.Right);
            weightText.fontStyle = FontStyles.Bold;
            Image glyph = UiFactory.NewImage("WeightGlyph", holder, Palette.Text);
            Texture2D glyphTexture = ObjectIcons.Texture(WeightGlyphKey);
            if (glyphTexture)
            {
                glyph.sprite = Sprite.Create(glyphTexture, new Rect(0f, 0f, glyphTexture.width, glyphTexture.height),
                    new Vector2(0.5f, 0.5f));
            }
            TMP_Text detailLabel = NewLabel("DetailLabel", holder, like, SmallFontSize, Palette.HeaderText,
                TextAlignmentOptions.Left);
            TMP_Text countText = NewLabel("Count", holder, like, SmallFontSize, Palette.Text, TextAlignmentOptions.Right);
            countText.richText = true;

            RectTransform meter = UiFactory.NewObject("Meter", holder);
            Image trough = UiFactory.NewImage("Trough", meter, Palette.Trough);
            UiFactory.Stretch(trough.rectTransform);
            Image fill = UiFactory.NewImage("Fill", trough.transform, Palette.CountUncommon);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            BagPanel panel = new BagPanel(card, hud, root, holder, icon, nameText, glyph, weightText, detailLabel,
                countText, meter, trough, fill);
            for (int i = 0; i < MaxPips; i++)
            {
                panel.pips[i] = UiFactory.NewImage("Pip" + i, meter, Palette.Text);
                panel.pips[i].enabled = false;
            }
            panel.Update();
            return panel;
        }

        private static TMP_Text NewLabel(string name, Transform parent, TMP_Text like, float size, Color color,
            TextAlignmentOptions alignment)
        {
            TMP_Text text = UiFactory.NewText(name, parent, like, size, color);
            text.alignment = alignment;
            text.enableWordWrapping = false;
            text.margin = Vector4.zero;
            return text;
        }

        // A child at (x, y) from the holder's top left, in design pixels.
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void Update()
        {
            if (!Alive) return;
            Follow();
            ReadSource();
            Draw();
        }

        // Over M1 to R, a gap above them, scaled so a slot is SlotSize design pixels wide: the panel is built in design
        // pixels and the holder's scale maps them to the overlay's units, wherever the skill row is drawn.
        private void Follow()
        {
            SkillIcon[] skills = hud.skillIcons;
            if (skills == null || skills.Length == 0 || !skills[0] || !skills[skills.Length - 1]) return;
            RectTransform first = (RectTransform)skills[0].transform;
            RectTransform last = (RectTransform)skills[Mathf.Min(3, skills.Length - 1)].transform;
            first.GetWorldCorners(corners);
            Vector3 bottomLeft = root.InverseTransformPoint(corners[0]);
            Vector3 topLeft = root.InverseTransformPoint(corners[1]);
            Vector3 firstRight = root.InverseTransformPoint(corners[2]);
            last.GetWorldCorners(corners);
            Vector3 topRight = root.InverseTransformPoint(corners[2]);
            float slot = firstRight.x - topLeft.x;
            if (slot <= 0f || topLeft.y <= bottomLeft.y) return;
            float unit = slot / SkillRow.SlotSize;
            float width = (topRight.x - topLeft.x) / unit;
            Vector3 position = new Vector3(topLeft.x, topLeft.y + RowGap * unit, 0f);
            if (Mathf.Abs(holder.localScale.x - unit) > MoveTolerance * unit ||
                (holder.localPosition - position).sqrMagnitude > MoveTolerance * MoveTolerance * unit * unit)
            {
                holder.localScale = new Vector3(unit, unit, 1f);
                holder.localPosition = position;
            }
            if (Mathf.Abs(width - shownWidth) > MoveTolerance)
            {
                shownWidth = width;
                holder.sizeDelta = new Vector2(width, Height);
                Layout(width);
            }
            // The pips sit on whole screen pixels, so they are laid out again when the meter's edges on the screen move.
            if (PixelSpans.ScreenEdges(meter, PixelSpans.Eye(meter), out float screenLeft, out float screenRight))
            {
                screenLeft = Mathf.Round(screenLeft);
                screenRight = Mathf.Round(screenRight);
                if (screenLeft != shownScreenLeft || screenRight != shownScreenRight)
                {
                    shownScreenLeft = screenLeft;
                    shownScreenRight = screenRight;
                    shownMax = -1;
                }
            }
        }

        private void Layout(float width)
        {
            float textWidth = width - TextLeft - Padding;
            Place((RectTransform)detailLabel.transform, TextLeft, DetailTop, textWidth, DetailHeight);
            Place((RectTransform)countText.transform, TextLeft, DetailTop, textWidth, DetailHeight);
            Place(meter, TextLeft, Height - Padding - MeterHeight, textWidth, MeterHeight);
            shownMax = -1;
            shownName = null;
            shownMass = -1f;
        }

        // What the card shows, chosen as BaggedCardController.InfoOverride does: the object's attributes (durability)
        // unless it is a body they don't stand in for (health).
        private void ReadSource()
        {
            GameObject now = null;
            SpecialObjectAttributes nowAttributes = null;
            HealthComponent nowHealth = null;
            if (card.sourcePassengerAttributes && (!card.sourceBody || card.sourcePassengerAttributes.overrideBody))
            {
                nowAttributes = card.sourcePassengerAttributes;
                now = nowAttributes.gameObject;
            }
            else if (card.sourceBody)
            {
                nowHealth = card.sourceBody.healthComponent;
                now = card.sourceBody.gameObject;
            }
            bool bagIcons = SevenUIPlugin.Settings.DrifterBagIcons.Value;
            if (now == source && bagIcons == shownBagIcons && (bag && bag.baggedObject == source || !source)) return;
            source = now;
            attributes = nowAttributes;
            health = nowHealth;
            shownBagIcons = bagIcons;
            bag = FindBag(source);
            Texture own = bagIcons ? ObjectIcons.Texture(ObjectIcons.KeyFor(source)) : null;
            Texture game = attributes ? attributes.portraitIcon : card.sourceBody ? card.sourceBody.portraitIcon : null;
            iconTexture = own ? own : bagIcons ? ObjectIcons.Portrait(game) : game;
            shownMax = -1;
            shownMass = -1f;
        }

        // The bag holding it: the HUD's body's, or any Drifter's (a teammate's, while spectating).
        private DrifterBagController FindBag(GameObject carried)
        {
            if (!carried) return null;
            DrifterBagController own = hud.targetBodyObject ? hud.targetBodyObject.GetComponent<DrifterBagController>() : null;
            if (own && own.baggedObject == carried) return own;
            foreach (DrifterBagController other in Object.FindObjectsOfType<DrifterBagController>())
            {
                if (other.baggedObject == carried) return other;
            }
            return own;
        }

        private void Draw()
        {
            icon.texture = iconTexture;
            icon.enabled = iconTexture;

            string name = card.nameLabel.text;
            float mass = bag ? bag.baggedMass : 0f;
            if (name != shownName || !Mathf.Approximately(mass, shownMass))
            {
                shownName = name;
                shownMass = mass;
                nameText.text = name;
                Color color = WeightColor(mass);
                weightText.text = WeightWord(mass);
                weightText.color = color;
                glyph.color = color;
                float weightWidth = weightText.GetPreferredValues(weightText.text).x;
                float right = shownWidth - Padding;
                Place((RectTransform)weightText.transform, right - weightWidth, Padding, weightWidth, NameHeight);
                Place((RectTransform)glyph.transform, right - weightWidth - GlyphGap - GlyphSize,
                    Padding + (NameHeight - GlyphSize) / 2f, GlyphSize, GlyphSize);
                float nameWidth = right - weightWidth - GlyphGap - GlyphSize - WeightGap - TextLeft;
                Place((RectTransform)nameText.transform, TextLeft, Padding, Mathf.Max(0f, nameWidth), NameHeight);
            }

            int value, max;
            bool durability = attributes;
            if (durability)
            {
                value = attributes.durability;
                max = attributes.maxDurability;
            }
            else if (health)
            {
                value = Mathf.CeilToInt(health.combinedHealth);
                max = Mathf.CeilToInt(health.fullCombinedHealth);
            }
            else
            {
                value = max = 0;
            }
            if (value == shownValue && max == shownMax) return;
            shownValue = value;
            shownMax = max;
            bool low = durability ? value <= LowDurability : max > 0 && value <= max * HealthComponent.lowHealthFraction;
            detailLabel.text = durability ? "Durability" : "Health";
            builder.Clear();
            builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(low ? Palette.CountLegendary : Palette.Text))
                .Append('>').Append(value).Append("</color><color=#").Append(ColorUtility.ToHtmlStringRGB(Palette.HeaderSubtle))
                .Append("> / ").Append(max).Append("</color>");
            countText.SetText(builder);
            DrawMeter(durability, value, max, low);
        }

        private void DrawMeter(bool durability, int value, int max, bool low)
        {
            bool usePips = durability && max > 0 && max <= MaxPips;
            ShownPips = usePips ? max : 0;
            barTrough.enabled = barFill.enabled = !usePips;
            // Like the Karma row's segments: whole-pixel pips and gaps, all gaps alike, so no gap rounds wider than
            // another. Falls back to even fractions when the meter is too narrow for a pixel per pip.
            if (usePips && !PixelSpans.Split(meter, PixelSpans.Eye(meter), PipGap, pipLefts, pipWidths, max))
            {
                float pipWidth = (meter.rect.width - PipGap * (max - 1)) / max;
                for (int i = 0; i < max; i++)
                {
                    pipLefts[i] = i * (pipWidth + PipGap);
                    pipWidths[i] = pipWidth;
                }
            }
            Color full = low ? Palette.CountLegendary : Palette.Text;
            for (int i = 0; i < MaxPips; i++)
            {
                Image pip = pips[i];
                pip.enabled = usePips && i < max;
                if (!pip.enabled) continue;
                RectTransform rect = pip.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(pipLefts[i], 0f);
                rect.sizeDelta = new Vector2(pipWidths[i], 0f);
                pip.color = i < value ? full : Palette.Trough;
            }
            if (usePips) return;
            float share = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
            barFill.rectTransform.anchorMax = new Vector2(share, 1f);
            barFill.color = low ? Palette.CountLegendary : Palette.CountUncommon;
        }

        public static string WeightWord(float mass) => mass <= LightMass ? "Light" : mass <= MediumMass ? "Medium" : "Heavy";

        // White to green up to LightMass, green to yellow up to MediumMass, yellow to red up to MaxMass: the game's
        // steps, in the HUD's colors.
        public static Color WeightColor(float mass)
        {
            if (mass <= LightMass) return Color.Lerp(Palette.Text, Palette.CountUncommon, mass / LightMass);
            if (mass <= MediumMass) return Color.Lerp(Palette.CountUncommon, Palette.CountBoss, (mass - LightMass) / (MediumMass - LightMass));
            return Color.Lerp(Palette.CountBoss, Palette.CountLegendary, (mass - MediumMass) / (MaxMass - MediumMass));
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"    {(source ? source.name : "nothing")}: name '{nameText.text}', weight {shownMass} " +
                              $"({weightText.text}), {detailLabel.text} {shownValue}/{shownMax}, " +
                              $"icon {(iconTexture ? iconTexture.name : "none")}, pips {ShownPips}");
        }
    }
}
