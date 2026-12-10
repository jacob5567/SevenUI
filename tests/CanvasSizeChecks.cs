using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenUI.Tests
{
    // Checks that parts of the HUD draw at the design canvas's sizes on screen, in its pixels on a 1080-pixel-high
    // screen: the run info's height and the gap under it, the level's block beside the bars, the health and experience
    // bars' heights, the skill slots and the gaps between them, the dividers before the equipment and after the key
    // item, the skills' and the equipment's stocks in their slots' corners, the slot above the skills keeping its place over them, and the
    // buffs' counts in their squares' top-right corners. Also the run timer's and the objective rows' texts.
    internal static class CanvasSizeChecks
    {
        internal const float CanvasHeight = 1080f;
        // Within a pixel or so: the clusters are drawn in perspective, and turned slightly before the mod levels them.
        private const float SizeTolerance = 1.5f;
        // Added to the zone's percentage to write one that doesn't match it.
        private const int MismatchedPercentStep = 7;
        // The canvas's item slots on the scoreboard, at most 40px, and the items' place, 16px after the equipment, their
        // top at the name block's. With the rows collapsed, the shown items are 16px in from every side of their part
        // of the tab, which starts 16px after the equipment. The key item and equipment slots are 52px, and a collapsed
        // row 92px tall, or as tall as the allies' summary line needs while it shows (ScoreboardStyler.AlliesRowHeight).
        private const float ScoreboardItemSlot = 40f;
        // The gap between item slots, as a share of a slot (4px to 40px, ScoreboardItemGrid).
        private const float ScoreboardItemGapRatio = 4f / 40f;
        private const float ScoreboardItemsAfterEquipment = 16f;
        private const float ScoreboardTabInset = 16f;
        private const float ScoreboardLoadoutSlot = 52f;
        private const float ScoreboardCollapsedRow = 92f;
        private const string ScoreboardKeyItemName = "KeyItemBackground";
        // The canvas's board: 1220px wide, 110px from the top; its count line names the total's items.
        private const float ScoreboardWidth = 1220f;
        private const float ScoreboardTop = 110f;
        private const string ScoreboardCountsWord = " items";
        private const string ScoreboardStripsPath = "Container/StripContainer";
        private const string ScoreboardHeadersPath = "Container/HeaderGroup";
        private const string ScoreboardPortraitPath = "ClassBackground/SevenUIPortraitSquare";
        private const string ScoreboardNamePath = "NameObject";
        // The ally cards' place on the canvas.
        private const string AllyClusterPath = "MainContainer/MainUIArea/SpringCanvas/LeftCluster";
        private const float AllySideMargin = 28f;
        private const float AllyTop = 300f;
        private const string ScoreboardEquipmentName = "EquipmentBackground";
        private const float HealthHeight = 22f;
        private const float ExpHeight = 4f;
        // The level's 52px block and the 12px gap after it.
        private const float BarsInset = 64f;
        private const float SkillSize = 68f;
        private const float SkillGap = 8f;
        // The equipment and key item sit past their dividers: 8 + 4 + 2 + 4 + 8.
        private const float DividedGap = 26f;
        // 8 + 34 + 8 + 14.4 + 10, and the column 8 under it.
        private const float RunInfoHeight = 74.4f;
        // The artifacts' row: the rows' 8px gap and its 22px icons.
        private const float ArtifactRowSpace = 8f + 22f;
        private const float ColumnGap = 8f;
        private const string UpperRightPath = "MainContainer/MainUIArea/SpringCanvas/UpperRightCluster";
        // A 500px notification, its middle 758px down.
        private const float NotificationWidth = 500f;
        private const float NotificationMiddleDown = 758f;
        // Its icon 44px in the middle of a 56px slot.
        private const float NotificationSlotSize = 56f;
        private const float NotificationIconSize = 44f;
        private const float TransformationSlotWidth = 136f;
        private const float TransformationIconOffset = 40f;
        private const float TransformationArrowSize = 28f;
        // A transformation notification waits behind any pickups still queued, each shown for six seconds.
        private const float TransformationTimeout = 30f;
        // A slot's stock 4px from its right, and 3px from its bottom in an 18px line box, which puts Barlow's baseline
        // a tenth of the size above the box's bottom.
        private const float StockRightInset = 4f;
        private const float StockBaseline = 3f + 18f * 0.1f;
        // In shares of a slot; the game's look is drawn turned, so its shares come out a little off.
        private const float UtilityAreaTolerance = 0.06f;
        // Operator's display's widest slot, in the skill cluster's plane (the game's look is drawn turned, so on screen
        // the two looks' sizes differ), and how far its right edge may sit from the game's, in shares of a skill slot.
        private const float DroneSizeTolerance = 2f;
        private const float DroneRightTolerance = 0.03f;
        // How far the display's gap over the row may differ from the game's, in shares of a skill slot.
        private const float DroneGapTolerance = 0.03f;
        private const int DroneUiPathLimit = 30;
        // The timer's tags hold dots of their own, "<mspace=0.46em>".
        private const string StageTextName = "Stage Text";
        private static readonly Regex Tags = new Regex("<[^>]*>");

        // Canvas pixels per screen pixel, and a rect's box on screen in canvas pixels.
        private static (Camera camera, float unit) Screen(Harness h)
        {
            Camera camera = CanvasLayoutChecks.HudCamera(SevenUIChecks.HudRoot(h));
            return (camera, CanvasLayoutChecks.ScreenOf(camera).height / CanvasHeight);
        }

        internal static Rect Box(Harness h, RectTransform rect)
        {
            (Camera camera, float unit) = Screen(h);
            Rect box = CanvasLayoutChecks.OnScreen(camera, rect);
            return new Rect(box.x / unit, box.y / unit, box.width / unit, box.height / unit);
        }

        // A rect's box in the skill scaler's plane, in canvas pixels at the scaler's origin.
        private static Rect ScalerBox(Harness h, RectTransform rect)
        {
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            RectTransform scaler = hud && hud.skillIcons != null && hud.skillIcons.Length > 0 && hud.skillIcons[0]
                ? hud.skillIcons[0].transform.parent as RectTransform
                : null;
            if (!scaler) return new Rect();
            (Camera camera, float unit) = Screen(h);
            Vector2 bottom = RectTransformUtility.WorldToScreenPoint(camera, scaler.TransformPoint(Vector3.zero));
            Vector2 top = RectTransformUtility.WorldToScreenPoint(camera, scaler.TransformPoint(Vector3.up));
            float perUnit = (top - bottom).magnitude / unit;
            Vector2 min = scaler.InverseTransformPoint(rect.TransformPoint(rect.rect.min)) * perUnit;
            Vector2 max = scaler.InverseTransformPoint(rect.TransformPoint(rect.rect.max)) * perUnit;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static bool Near(float value, float expected) => Mathf.Abs(value - expected) < SizeTolerance;

        // Null when the portrait's square is centered on the name block beside it, as on the canvas.
        private static string PortraitProblem(Harness h, Transform background)
        {
            RectTransform square = background.Find(ScoreboardPortraitPath) as RectTransform;
            RectTransform name = background.Find(ScoreboardNamePath) as RectTransform;
            if (!square || !name) return "no portrait or name block";
            Rect squareBox = Box(h, square);
            Rect nameBox = Box(h, name);
            return Near(squareBox.center.y, nameBox.center.y)
                ? null
                : $"square's middle at {squareBox.center.y:0.#}, the name block's at {nameBox.center.y:0.#}";
        }

        // With TightMargins, the ally cards' cluster 28px in from the screen's left edge and 300px down, as on the canvas.
        public static IEnumerator ExpectAllyCardsAsCanvas(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    RectTransform cluster = SevenUIChecks.HudRoot(h).Find(AllyClusterPath) as RectTransform;
                    if (!cluster) return false;
                    Rect box = Box(h, cluster);
                    (Camera camera, float unit) = Screen(h);
                    Rect screen = CanvasLayoutChecks.ScreenOf(camera);
                    float left = box.xMin - screen.xMin / unit;
                    float down = screen.yMax / unit - box.yMax;
                    look = $"{left:0.#} in, {down:0.#} down";
                    return !SevenUIPlugin.Settings.TightMargins.Value || Near(left, AllySideMargin) && Near(down, AllyTop);
                },
                () => $"the ally cards {AllySideMargin}px in and {AllyTop}px down ({look}) {h.Diagnosis()}");
        }

        // Null when the board is the canvas's width and in its place: with ScoreboardBesideRunInfo, its top 110px down
        // and as far from the screen's left edge as from the run info's panel; without, centered on the screen.
        private static string PlacementProblem(Harness h, ScoreboardController board)
        {
            RectTransform strips = board.transform.Find(ScoreboardStripsPath) as RectTransform;
            RectTransform headers = board.transform.Find(ScoreboardHeadersPath) as RectTransform;
            if (!strips || !headers) return "no board";
            Rect box = Box(h, strips);
            float top = headers.gameObject.activeInHierarchy ? Box(h, headers).yMax : box.yMax;
            (Camera camera, float unit) = Screen(h);
            Rect screen = CanvasLayoutChecks.ScreenOf(camera);
            float left = box.xMin - screen.xMin / unit;
            float fromTop = screen.yMax / unit - top;
            string look = $"x {left:0.#} to {box.xMax - screen.xMin / unit:0.#}, {box.width:0.#} wide, top {fromTop:0.#} down";
            if (!Near(box.width, ScoreboardWidth)) return look;
            if (!SevenUIPlugin.Settings.ScoreboardBesideRunInfo.Value)
            {
                return Near(box.center.x, screen.center.x / unit) ? null : look;
            }
            RectTransform column = SevenUIChecks.HudRoot(h).GetComponentsInChildren<RectTransform>()
                .FirstOrDefault(rect => rect.name == RunInfoStyler.BackgroundName);
            if (!column) return "no run info panel";
            float toColumn = Box(h, column).xMin - box.xMax;
            float barBottom = ItemBarBottom(h, screen.yMax / unit);
            float wantedTop = Mathf.Max(ScoreboardTop, barBottom + ScoreboardPlacement.ItemBarGap);
            return Near(fromTop, wantedTop) && Near(left, toColumn)
                ? null
                : $"{look}, {toColumn:0.#} from the run info, item bar down to {barBottom:0.#}, wanted top {wantedTop:0.#}";
        }

        // How far down the screen the HUD's item bar reaches, from the screen's top; 0 without items.
        private static float ItemBarBottom(Harness h, float screenTop)
        {
            Transform topCenter = SevenUIChecks.HudRoot(h).Find(HudPaths.TopCenterCluster);
            ItemInventoryDisplay bar = topCenter ? topCenter.GetComponentInChildren<ItemInventoryDisplay>() : null;
            List<ItemIcon> icons = bar ? bar.GetComponentsInChildren<ItemIcon>().Where(icon => icon.isActiveAndEnabled).ToList() : null;
            if (icons == null || icons.Count == 0) return 0f;
            return screenTop - icons.Min(icon => Box(h, icon.rectTransform).yMin);
        }

        // Null when a row's items are drawn as the canvas's grid: slots of one size, at most 40px, none over another,
        // sorted into tier runs, the first at the items' top left, and no counts among them, 16px after the equipment,
        // their top at the name block's. With the rows collapsed, inset into the tab, their top at the name block's or
        // above it (TabProblem checks where).
        private static string GridProblem(Harness h, ScoreboardItemsBoard board, ScoreboardStrip strip, Transform background)
        {
            List<ItemIcon> icons = strip.itemInventoryDisplay.itemIcons.Where(icon => icon && icon.isActiveAndEnabled).ToList();
            if (icons.Count == 0) return "no icons";
            RectTransform cellRect = (RectTransform)strip.itemInventoryDisplay.transform;
            Rect cell = Box(h, cellRect);
            List<(ItemIcon icon, Rect box)> slots = icons.Select(icon => (icon, Box(h, icon.rectTransform))).ToList();
            float size = slots[0].box.width;
            bool sameSize = slots.All(slot => Near(slot.box.width, size) && Near(slot.box.height, size));
            bool overlap = slots.Select((a, i) => slots.Skip(i + 1).Any(b =>
                a.box.xMin < b.box.xMax - SizeTolerance && b.box.xMin < a.box.xMax - SizeTolerance &&
                a.box.yMin < b.box.yMax - SizeTolerance && b.box.yMin < a.box.yMax - SizeTolerance)).Any(any => any);
            List<int> groups = slots.OrderByDescending(slot => Mathf.Round(slot.box.yMax)).ThenBy(slot => slot.box.xMin)
                .Select(slot => TierGroups.Of(slot.icon.itemIndex)).ToList();
            bool sorted = groups.Zip(groups.Skip(1), (a, b) => a <= b).All(inOrder => inOrder);
            List<string> texts = cellRect.GetComponentsInChildren<TMP_Text>()
                .Where(text => text.isActiveAndEnabled && !text.GetComponentInParent<ItemIcon>() && text.text.Length > 0)
                .Select(text => text.text).ToList();
            Rect first = slots.OrderByDescending(slot => Mathf.Round(slot.box.yMax)).ThenBy(slot => slot.box.xMin).First().box;
            bool cornered = Near(first.xMin, cell.xMin) && Near(first.yMax, cell.yMax);
            if (board.Grids.Count == 0) return "no rows laid out yet";
            Rect equipment = Box(h, (RectTransform)background.Find(ScoreboardEquipmentName));
            Rect name = Box(h, (RectTransform)background.Find(ScoreboardNamePath));
            float after = ScoreboardItemsAfterEquipment + (board.Collapsed ? ScoreboardTabInset : 0f);
            bool top = Near(cell.yMax, name.yMax) || board.Collapsed && cell.yMax > name.yMax;
            // In a tab a full line is centered, so the items start up to half a slot step further in (TabProblem checks
            // that the two sides match).
            float gap = cell.xMin - equipment.xMax;
            bool across = board.Collapsed
                ? gap > after - SizeTolerance && gap < after + (size + size * ScoreboardItemGapRatio) / 2f + SizeTolerance
                : Near(gap, after);
            string place = across && top
                ? null
                : $"cell {cell.xMin - equipment.xMax:0.#} after the equipment, top {cell.yMax:0.#} beside a name block " +
                  $"from {name.yMax:0.#}";
            if (!sameSize || size > ScoreboardItemSlot + SizeTolerance || overlap || !sorted || texts.Count > 0 || !cornered || place != null)
            {
                return $"{icons.Count} icons {size:0.#} wide, all one size {sameSize}, overlapping {overlap}, tier order " +
                       $"[{string.Join(" ", groups)}], texts among them [{string.Join(" ", texts)}], " +
                       $"first item at the corner {cornered} (first at {BoxText(first)}, cell {BoxText(cell)}), {place ?? "in place"}";
            }
            return null;
        }

        private static string BoxText(Rect box) => $"x {box.xMin:0.#}-{box.xMax:0.#} y {box.yMin:0.#}-{box.yMax:0.#}";

        public static IEnumerator ExpectPlayerBarsAsCanvas(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    RectTransform bars = SevenUIChecks.HudRoot(h).Find(GameNames.PlayerBars) as RectTransform;
                    RectTransform health = bars ? bars.Find("HealthbarRoot") as RectTransform : null;
                    RectTransform exp = bars ? bars.Find(GameNames.ExpBar) as RectTransform : null;
                    RectTransform level = bars ? bars.Find(GameNames.LevelRoot) as RectTransform : null;
                    if (!health || !exp || !level) return false;
                    Rect all = Box(h, bars);
                    Rect healthBox = Box(h, health);
                    Rect expBox = Box(h, exp);
                    Rect levelBox = Box(h, level);
                    look = $"bars {BoxText(all)}, health {BoxText(healthBox)}, experience {BoxText(expBox)}, level {BoxText(levelBox)}";
                    return Near(healthBox.height, HealthHeight) && Near(expBox.height, ExpHeight) &&
                           Near(healthBox.xMin - all.xMin, BarsInset) && Near(expBox.xMin, healthBox.xMin) &&
                           Near(expBox.yMin, all.yMin) && healthBox.yMin > expBox.yMax && levelBox.xMax <= healthBox.xMin;
                },
                () => $"the level beside a {HealthHeight}px health bar over a {ExpHeight}px experience bar, " +
                      $"{BarsInset}px in ({look}) {h.Diagnosis()}");
        }

        public static IEnumerator ExpectSkillRowAsCanvas(this Harness h) =>
            h.ExpectSkillRow(rect => Box(h, rect));

        // With the game's tilt, whose perspective draws the slots a few percent larger toward one end: the row is
        // measured in its scaler's plane, in canvas pixels by the scaler's height on screen at its origin, as SkillRow
        // measures it, so a row measured for the level view still fails.
        public static IEnumerator ExpectSkillRowAsCanvasTilted(this Harness h) =>
            h.ExpectSkillRow(rect => ScalerBox(h, rect));

        private static IEnumerator ExpectSkillRow(this Harness h, System.Func<RectTransform, Rect> box)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
                    if (!hud || hud.skillIcons == null || hud.skillIcons.Length < 2 || hud.skillIcons.Any(skill => !skill)) return false;
                    List<Rect> boxes = hud.skillIcons.Select(skill => box((RectTransform)skill.transform)).ToList();
                    EquipmentIcon equipment = hud.equipmentIcons.FirstOrDefault(icon => icon && !icon.displayAlternateEquipment &&
                                                                                        icon.displayRoot);
                    Rect equipmentBox = equipment ? box((RectTransform)equipment.displayRoot.transform) : new Rect();
                    Transform divider = hud.skillIcons.Last().transform.Find(SkillRow.DividerName);
                    look = string.Join(", ", boxes.Select(BoxText)) + $"; equipment {BoxText(equipmentBox)}; divider {(bool)divider}";
                    bool sized = boxes.All(box => Near(box.width, SkillSize) && Near(box.height, SkillSize));
                    bool spaced = boxes.Zip(boxes.Skip(1), (a, b) => Near(b.xMin - a.xMax, SkillGap)).All(ok => ok);
                    return sized && spaced && equipment && Near(equipmentBox.width, SkillSize) &&
                           Near(equipmentBox.xMin - boxes.Last().xMax, DividedGap) && divider && divider.gameObject.activeInHierarchy;
                },
                () => $"{SkillSize}px skill slots {SkillGap}px apart, the equipment {DividedGap}px past the last with a " +
                      $"divider between ({look}) {h.Diagnosis()}");
        }

        // The key item a divided gap left of the first skill, at its height, with the divider between them, and its
        // outline in the game's key item color shown while it holds a key item that is ready.
        public static IEnumerator ExpectKeyItemDividedAsCanvas(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
                    if (!hud || hud.skillIcons == null || hud.skillIcons.Length == 0 || !hud.skillIcons[0] || !hud.keyItemIcon ||
                        !hud.keyItemIcon.displayRoot) return false;
                    Rect skillBox = Box(h, (RectTransform)hud.skillIcons[0].transform);
                    Transform display = hud.keyItemIcon.displayRoot.transform;
                    Rect keyItemBox = Box(h, (RectTransform)display);
                    Transform divider = display.Find(SkillRow.DividerName);
                    Image outline = display.Find(GameNames.KeyItemOutline)?.GetComponent<Image>();
                    KeyItemIcon.DisplayData shown = hud.keyItemIcon.currentDisplayData;
                    bool ready = shown.keyItemDef && shown.isReady;
                    look = $"key item {BoxText(keyItemBox)}, first skill {BoxText(skillBox)}, divider {(bool)divider}, " +
                           $"ready {ready}, outline {(outline ? $"shown={outline.gameObject.activeSelf} color={outline.color}" : "none")}";
                    return Near(keyItemBox.width, SkillSize) && Near(skillBox.xMin - keyItemBox.xMax, DividedGap) &&
                           Near(keyItemBox.yMin, skillBox.yMin) && divider && divider.gameObject.activeInHierarchy &&
                           outline && outline.gameObject.activeSelf == ready &&
                           SevenUIChecks.Near(outline.color, ColorCatalog.GetColor(ColorCatalog.ColorIndex.KeyItem));
                },
                () => $"the key item {DividedGap}px left of the first skill with a divider between, outlined in the key " +
                      $"item color while ready ({look}) {h.Diagnosis()}");
        }

        // Each stacking buff with more than one stack shows its count in its square's top-right quarter, and the game's
        // stack text is hidden.
        public static IEnumerator ExpectBuffCountsInCorner(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    BuffDisplay display = CanvasLayoutChecks.PlayerBuffs(h);
                    Transform labels = display ? display.transform.Find(BuffRows.LabelsName) : null;
                    if (!labels) return false;
                    List<BuffIcon> stacked = display.buffIconDisplayData
                        .Select(data => data.buffIconComponent)
                        .Where(icon => icon && icon.gameObject.activeSelf && icon.buffDef && icon.buffDef.canStack &&
                                       icon.buffCount + icon.buffDef.displayOffset > 1)
                        .ToList();
                    List<TMP_Text> counts = labels.Cast<Transform>().Where(child => child.name == "Count" && child.gameObject.activeSelf)
                        .Select(child => child.GetComponent<TMP_Text>()).ToList();
                    look = $"stacked {string.Join(" ", stacked.Select(icon => icon.buffCount))}, counts " +
                           string.Join(" ", counts.Select(count => $"'{count.text}'"));
                    if (stacked.Count == 0) return false;
                    return stacked.All(icon =>
                    {
                        string expected = (icon.buffCount + icon.buffDef.displayOffset).ToString();
                        Rect square = Box(h, icon.rectTransform);
                        return icon.stackCount.alpha == 0f && counts.Any(count =>
                        {
                            if (count.text != expected) return false;
                            Bounds text = count.textBounds;
                            Vector3 center = count.transform.TransformPoint(text.center);
                            (Camera camera, float unit) = Screen(h);
                            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, center) / unit;
                            return point.x > square.center.x && point.y > square.center.y && point.x < square.xMax + SizeTolerance * 4f;
                        });
                    });
                },
                () => $"the stack counts in the buffs' top-right corners ({look}) {h.Diagnosis()}");
        }
        // The canvas's run info has no artifacts' row; while an artifact the tests leave alone (Rebirth) is on, the
        // panel is taller by the row and its gap.
        public static IEnumerator ExpectRunInfoCanvasHeight(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    Transform cluster = SevenUIChecks.HudRoot(h).Find(UpperRightPath);
                    RectTransform background = cluster ? cluster.GetComponentsInChildren<RectTransform>(true)
                        .FirstOrDefault(rect => rect.name == Texts.RunInfoBackgroundName) : null;
                    RectTransform column = background ? background.parent.Find("RightInfoBar") as RectTransform : null;
                    TimerText timer = background ? background.parent.GetComponentInChildren<TimerText>(true) : null;
                    if (!column || !timer || !timer.targetLabel) return false;
                    Rect panel = Box(h, background);
                    Rect below = Box(h, column);
                    string text = timer.targetLabel.text;
                    look = $"panel {BoxText(panel)}, column {BoxText(below)}, timer '{text}'";
                    float height = RunInfoHeight + (RunSetUp.LeftAloneOn() > 0 ? ArtifactRowSpace : 0f);
                    return Near(panel.height, height) && Near(panel.yMin - below.yMax, ColumnGap) &&
                           !text.Contains("<voffset") && !Tags.Replace(text, "").Contains(".");
                },
                () => $"the run info {RunInfoHeight}px tall (and the artifacts' row while Rebirth is on) with the column " +
                      $"{ColumnGap}px under it, and the timer without " +
                      $"hundredths ({look}) {h.Diagnosis()}");
        }

        // The run timer shows its hundredths (or not), and its text, however long, ends left of the stage text.
        public static IEnumerator ExpectTimerHundredths(this Harness h, bool shown)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    Transform cluster = SevenUIChecks.HudRoot(h).Find(UpperRightPath);
                    TimerText timer = cluster ? cluster.GetComponentInChildren<TimerText>(true) : null;
                    Transform stage = cluster ? cluster.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(child => child.name == StageTextName) : null;
                    if (!timer || !timer.targetLabel || !stage) return false;
                    string text = Tags.Replace(timer.targetLabel.text, "");
                    bool hasHundredths = text.Contains(".");
                    (Camera camera, float unit) = Screen(h);
                    TMP_Text label = timer.targetLabel;
                    Vector3 end = label.transform.TransformPoint(new Vector3(label.textBounds.max.x, 0f, 0f));
                    float right = RectTransformUtility.WorldToScreenPoint(camera, end).x / unit;
                    float stageLeft = Box(h, (RectTransform)stage).xMin;
                    look = $"timer '{text}' ends at x {right:0.#}, the stage text starts at x {stageLeft:0.#}";
                    return hasHundredths == shown && (!shown || right <= stageLeft);
                },
                () => $"the run timer {(shown ? "with" : "without")} hundredths, ending left of the stage text ({look}) {h.Diagnosis()}");
        }

        // Each objective's box drawn as the mod's outline on whole screen pixels, the game's picture hidden: grey while
        // open; for a done or failed one in SevenUI's softer yellow or red, with a flat check or cross of that color
        // and the objective's text dimmed.
        public static IEnumerator ExpectObjectiveBoxesFlat(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    List<ObjectiveCheckbox> boxes = SevenUIChecks.HudRoot(h).GetComponentsInChildren<ObjectiveCheckbox>()
                        .Where(box => box.Checkbox && box.Checkbox.gameObject.activeInHierarchy).ToList();
                    look = string.Join(", ", boxes.Select(BoxLook));
                    return boxes.Count > 0 && boxes.All(box => BoxProblem(box) == null);
                },
                () => $"the objectives' boxes as flat outlines ({look}) {h.Diagnosis()}");
        }

        private static string BoxLook(ObjectiveCheckbox box) =>
            $"{BoxState(box)}: outline {box.Box.enabled} #{ColorUtility.ToHtmlStringRGB(box.Box.color)}, game {box.Checkbox.enabled}, " +
            $"mark {(box.Mark && box.Mark.enabled ? box.Mark.sprite.name : "none")}, label " +
            $"{(box.Label ? "#" + ColorUtility.ToHtmlStringRGB(box.Label.color) : "-")}: {BoxProblem(box) ?? "as designed"}";

        private static string BoxState(ObjectiveCheckbox box) =>
            box.Checkbox.sprite == box.DoneSprite ? "done" : box.Checkbox.sprite == box.FailedSprite ? "failed" : "open";

        // Null when the box is as design H draws it.
        internal static string BoxProblem(ObjectiveCheckbox box)
        {
            if (!box.Box.enabled || box.Checkbox.enabled) return "not the mod's outline alone";
            string pixels = CanvasLayoutChecks.PixelOutlineProblem(box.Box);
            if (pixels != null) return pixels;
            string state = BoxState(box);
            bool finished = state != "open";
            Color color = state == "done" ? Palette.ObjectiveDone : state == "failed" ? Palette.ObjectiveFailed : Palette.HeaderText;
            if (!SevenUIChecks.Near(box.Box.color, color)) return $"outline not #{ColorUtility.ToHtmlStringRGB(color)}";
            bool marked = box.Mark && box.Mark.enabled;
            if (marked != finished) return finished ? "no mark" : "a mark on an open box";
            if (finished)
            {
                Sprite sprite = state == "done" ? FlatIcons.Check : FlatIcons.Cross;
                if (box.Mark.sprite != sprite || !SevenUIChecks.Near(box.Mark.color, color)) return "the wrong mark";
                if (!box.Label || !SevenUIChecks.Near(box.Label.color, Palette.HeaderSubtle)) return "the text not dimmed";
            }
            return null;
        }

        // The charge's percentage at the right, the game's, and out of the text.
        public static IEnumerator ExpectChargeRow(this Harness h)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    ChargeRow row = SevenUIChecks.HudRoot(h).GetComponentInChildren<ChargeRow>();
                    if (!row || !row.Zone) return false;
                    int percent = row.Zone.displayChargePercent;
                    look = $"text '{row.Label.text}', percent '{row.Percent.text}', zone {percent}%, game '{row.GameLabel.text}'";
                    return row.Percent.text == percent + "%" && !row.Label.text.Contains(percent + "%") &&
                           row.Label.text.Length > 0 && row.GameLabel.alpha == 0f;
                },
                () => $"the teleporter's charge as a row with its percentage at the right ({look}) {h.Diagnosis()}");

            // The game's text written with another percentage than the zone's, as the Pillar of Mass's objective can be
            // for a frame: the copy still leaves it out.
            ChargeRow charge = SevenUIChecks.HudRoot(h).GetComponentInChildren<ChargeRow>();
            int other = (charge.Zone.displayChargePercent + MismatchedPercentStep) % 100;
            charge.GameLabel.text = charge.Label.text + $" ({other}%)";
            yield return null;
            look = $"text '{charge.Label.text}', game '{charge.GameLabel.text}'";
            if (charge.Label.text.Contains("%"))
            {
                throw h.Fail($"the charge's text without a percentage that isn't the zone's ({look}) {h.Diagnosis()}");
            }
        }

        // The equipment's stock inside its slot's bottom-right corner, as the canvas draws a slot's stock: the last
        // digit's advance at the right inset, which right alignment puts it on, and the digits' baseline just above the
        // bottom inset.
        // The equipment's stock and every skill's that shows, with at least one skill's showing.
        public static IEnumerator ExpectStocksAsCanvas(this Harness h)
        {
            List<string> looks = new List<string>();
            yield return h.Until(
                () =>
                {
                    looks.Clear();
                    HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
                    EquipmentIcon equipment = hud && hud.equipmentIcons != null
                        ? hud.equipmentIcons.FirstOrDefault(icon => icon && !icon.displayAlternateEquipment && icon.displayRoot)
                        : null;
                    if (!equipment || hud.skillIcons == null) return false;
                    bool placed = StockInCorner(h, "equipment", equipment.stockText, (RectTransform)equipment.displayRoot.transform, looks);
                    int skills = 0;
                    foreach (SkillIcon skill in hud.skillIcons)
                    {
                        if (!skill || !skill.stockText || !skill.stockText.gameObject.activeInHierarchy) continue;
                        skills++;
                        placed &= StockInCorner(h, skill.name, skill.stockText, (RectTransform)skill.transform, looks);
                    }
                    if (skills == 0) looks.Add("no skill's stock showing");
                    return placed && skills > 0;
                },
                () => $"the stocks {StockRightInset}px from their slots' right, baselines {StockBaseline:0.#}px up " +
                      $"({string.Join("; ", looks)}) {h.Diagnosis()}");
        }

        private static bool StockInCorner(Harness h, string name, TMP_Text stock, RectTransform slotRect, List<string> looks)
        {
            if (!stock || !stock.gameObject.activeInHierarchy || stock.textInfo.characterCount == 0)
            {
                looks.Add($"{name}'s stock not showing");
                return false;
            }
            Rect slot = Box(h, slotRect);
            TMP_CharacterInfo last = stock.textInfo.characterInfo[stock.textInfo.characterCount - 1];
            Vector2 end = OnCanvas(h, stock.transform.TransformPoint(new Vector3(last.xAdvance, last.baseLine, 0f)));
            float right = slot.xMax - end.x;
            float baseline = end.y - slot.yMin;
            looks.Add($"{name} '{stock.text}', slot {BoxText(slot)}, {right:0.#}px from the right, baseline {baseline:0.#}px up");
            return Near(right, StockRightInset) && Near(baseline, StockBaseline);
        }

        private static Vector2 OnCanvas(Harness h, Vector3 world)
        {
            (Camera camera, float unit) = Screen(h);
            return RectTransformUtility.WorldToScreenPoint(camera, world) / unit;
        }

        // The slot some survivors' displays hang from (Operator's drones, Seeker's lotus) keeps its place over the skill row from the game's look, in shares
        // of a slot: the gap under it, its middle's distance right of the row's, and its height. Measured in the
        // cluster's plane, which the game's look turns slightly away from the screen, so on screen its row's left
        // slots sit higher than its right ones; SevenUI's look draws the same plane facing the screen.
        public static IEnumerator ExpectUtilityAreaFollowsRow(this Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
            Vector3? vanilla = UtilityAreaPlace(h);
            if (vanilla == null) throw h.Fail($"no utility area over the skills in the game's look {h.Diagnosis()}");
            h.SetConfig(settings.FlatPanels, true);
            Vector3? styled = null;
            yield return h.Until(
                () =>
                {
                    styled = UtilityAreaPlace(h);
                    Vector3 difference = styled.GetValueOrDefault() - vanilla.Value;
                    return styled != null && Mathf.Abs(difference.x) < UtilityAreaTolerance &&
                           Mathf.Abs(difference.y) < UtilityAreaTolerance && Mathf.Abs(difference.z) < UtilityAreaTolerance;
                },
                () => $"the utility area over the skill row as in the game's look (gap, offset, height in slots: game " +
                      $"{PlaceText(vanilla)}, SevenUI {PlaceText(styled)}) {h.Diagnosis()}");
        }

        private static Vector3? UtilityAreaPlace(Harness h)
        {
            Transform root = SevenUIChecks.HudRoot(h);
            HUD hud = root.GetComponent<HUD>();
            RectTransform area = root.Find(GameNames.UtilityArea) as RectTransform;
            if (!hud || !area || hud.skillIcons == null || hud.skillIcons.Length == 0 || hud.skillIcons.Any(skill => !skill)) return null;
            Transform plane = area.parent;
            List<Rect> boxes = hud.skillIcons.Select(skill => InPlane(plane, (RectTransform)skill.transform)).ToList();
            Rect row = Rect.MinMaxRect(boxes.Min(box => box.xMin), boxes.Min(box => box.yMin), boxes.Max(box => box.xMax),
                boxes.Max(box => box.yMax));
            float slot = boxes.Average(box => box.height);
            Rect place = InPlane(plane, area);
            if (slot <= 0f) return null;
            return new Vector3((place.yMin - row.yMax) / slot, (place.center.x - row.center.x) / slot, place.height / slot);
        }

        // Every UI object under the HUD whose name mentions a drone or a queue, with its path, to find Operator's display
        // when it isn't where the check looks.
        private static string DroneUiPaths(Harness h)
        {
            IEnumerable<string> paths = SevenUIChecks.HudRoot(h).GetComponentsInChildren<RectTransform>(true)
                .Where(rect => rect.name.IndexOf("Drone", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               rect.name.IndexOf("Queue", System.StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(rect => $"{ObjectPath(rect)} ({(rect.gameObject.activeInHierarchy ? "active" : "inactive")})")
                .Take(DroneUiPathLimit);
            return "[" + string.Join("; ", paths) + "]";
        }

        private static string ObjectPath(Transform at)
        {
            string path = at.name;
            for (Transform up = at.parent; up; up = up.parent)
            {
                path = up.name + "/" + path;
            }
            return path;
        }

        // Operator's (DroneTech in code) display hangs in the utility area, which grows with the slots, and is then
        // set to the size the game draws it at, SkillRow.DroneDisplayGrowth times that with OperatorQueue on. With SevenUI's look its slots keep
        // their place over the row as in the game's (the gap above the row's top and the right edge, in shares of a
        // skill slot), are that much wider than the game's, and are on screen; applying again leaves the display, and the game's look puts back
        // its size and place.
        public static IEnumerator ExpectDroneDisplayFitsSlots(this Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
            DroneDisplay? vanilla = DroneDisplayPlace(h);
            if (vanilla == null)
            {
                throw h.Fail($"no {SkillRow.DroneOverlayName} with {SkillRow.DroneSlotName} slots under the utility area and " +
                             $"skill row in the game's look; UI objects named like it: {DroneUiPaths(h)} {h.Diagnosis()}");
            }
            h.SetConfig(settings.FlatPanels, true);
            DroneDisplay? styled = null;
            yield return h.Until(
                () =>
                {
                    styled = DroneDisplayPlace(h);
                    return styled != null && styled.Value.Problem(vanilla.Value) == null;
                },
                () => $"Operator's display over the skill row as in the game's look ({styled?.Problem(vanilla.Value)}); " +
                      $"game's look {vanilla.Value.Text()}, SevenUI {styled?.Text() ?? "none"}, display at " +
                      $"{(styled != null ? ObjectPath(styled.Value.Display) : "none")} {h.Diagnosis()}");
            // OperatorQueue off: the game's size, still over the row; then back on, grown again.
            bool queueSetting = settings.OperatorQueue.Value;
            foreach (bool queue in new[] { !queueSetting, queueSetting })
            {
                h.SetConfig(settings.OperatorQueue, queue);
                yield return h.Until(
                    () =>
                    {
                        styled = DroneDisplayPlace(h);
                        return styled != null && styled.Value.Problem(vanilla.Value) == null;
                    },
                    () => $"Operator's display with OperatorQueue {(queue ? "on" : "off")} ({styled?.Problem(vanilla.Value)}); " +
                          $"game's look {vanilla.Value.Text()}, SevenUI {styled?.Text() ?? "none"} {h.Diagnosis()}");
            }
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
            DroneDisplay? again = DroneDisplayPlace(h);
            if (again == null || again.Value.Scale != styled.Value.Scale || again.Value.Position != styled.Value.Position)
            {
                throw h.Fail($"Operator's display changed when applied again: scale {styled.Value.Scale} to {again?.Scale}, " +
                             $"position {styled.Value.Position} to {again?.Position}");
            }
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Until(
                () =>
                {
                    DroneDisplay? back = DroneDisplayPlace(h);
                    return back != null && back.Value.Scale == vanilla.Value.Scale && back.Value.Position == vanilla.Value.Position;
                },
                () => $"Operator's display back at its size {vanilla.Value.Scale} and place {vanilla.Value.Position} in the " +
                      $"game's look, now {DroneDisplayPlace(h)?.Scale} at {DroneDisplayPlace(h)?.Position} {h.Diagnosis()}");
            // Back in SevenUI's look, for the shots after.
            h.SetConfig(settings.FlatPanels, true);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
        }

        // Operator's display as measured: its own scale and place, the box its slots fill on canvas pixels on screen,
        // the widest slot's width in the skill cluster's plane, and, in shares of a skill slot in the skill cluster's plane, the gap from the
        // skill row's top to the slots' bottom and the slots' right edge's distance right of the row's.
        private struct DroneDisplay
        {
            public RectTransform Display;
            public Vector3 Scale;
            public Vector2 Position;
            public Rect Screen;
            public Rect Slots;
            public float Widest;
            public float Gap;
            public float Right;

            public string Text() =>
                $"slots {BoxText(Slots)}, widest {Widest:F1} in the plane, gap over the row {Gap:F2} slots, right edge {Right:F2} slots " +
                $"right of the row's";

            // Null when this display (SevenUI's look) is over the row as the game's is, at the game's size (grown by
            // SkillRow.DroneDisplayGrowth with OperatorQueue on) and on screen.
            public string Problem(DroneDisplay game)
            {
                float growth = SevenUIPlugin.Settings.OperatorQueue.Value ? SkillRow.DroneDisplayGrowth : 1f;
                if (Mathf.Abs(Widest - game.Widest * growth) > DroneSizeTolerance) return "widest slot's size";
                if (Mathf.Abs(Gap - game.Gap) > DroneGapTolerance || Gap < -DroneGapTolerance) return "gap over the row";
                if (Mathf.Abs(Right - game.Right) > DroneRightTolerance) return "right edge";
                if (Slots.xMin < Screen.xMin || Slots.yMin < Screen.yMin || Slots.xMax > Screen.xMax || Slots.yMax > Screen.yMax)
                {
                    return "not on screen";
                }
                return null;
            }
        }

        private static DroneDisplay? DroneDisplayPlace(Harness h)
        {
            Transform root = SevenUIChecks.HudRoot(h);
            HUD hud = root.GetComponent<HUD>();
            RectTransform area = root.Find(GameNames.UtilityArea) as RectTransform;
            if (!hud || !area || hud.skillIcons == null || hud.skillIcons.Length == 0 || hud.skillIcons.Any(skill => !skill)) return null;
            Transform plane = area.parent;
            List<Rect> skills = hud.skillIcons.Select(skill => InPlane(plane, (RectTransform)skill.transform)).ToList();
            float rowTop = skills.Max(box => box.yMax);
            float rowRight = skills.Max(box => box.xMax);
            float skill = skills.Average(box => box.height);
            if (skill <= 0f) return null;
            foreach (RectTransform display in area.GetComponentsInChildren<RectTransform>(true))
            {
                if (!display.name.StartsWith(GameNames.DroneOverlay)) continue;
                List<RectTransform> slots = display.GetComponentsInChildren<RectTransform>(true)
                    .Where(slot => slot.name.StartsWith(GameNames.DroneSlot) && Box(h, slot).width > 0f)
                    .ToList();
                if (slots.Count == 0) continue;
                List<Rect> onScreen = slots.Select(slot => Box(h, slot)).ToList();
                List<Rect> inPlane = slots.Select(slot => InPlane(plane, slot)).ToList();
                (Camera camera, float unit) = Screen(h);
                Rect screen = CanvasLayoutChecks.ScreenOf(camera);
                return new DroneDisplay
                {
                    Display = display,
                    Scale = display.localScale,
                    Position = display.anchoredPosition,
                    Screen = Rect.MinMaxRect(screen.xMin / unit, screen.yMin / unit, screen.xMax / unit, screen.yMax / unit),
                    Slots = Rect.MinMaxRect(onScreen.Min(box => box.xMin), onScreen.Min(box => box.yMin),
                        onScreen.Max(box => box.xMax), onScreen.Max(box => box.yMax)),
                    Widest = inPlane.Max(box => box.width),
                    Gap = (inPlane.Min(box => box.yMin) - rowTop) / skill,
                    Right = (inPlane.Max(box => box.xMax) - rowRight) / skill
                };
            }
            return null;
        }

        // Drifter's display of what it carries hangs in the utility area too, and is shrunk back to the size the game draws
        // it at: its card keeps the game's size in the cluster's plane and its place over the row (the gap above the row's top
        // and its right edge, in shares of a skill slot in the cluster's plane), and is on screen; the game's look puts
        // it back.
        public static IEnumerator ExpectBagDisplayMatchesGame(this Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
            BagDisplay? vanilla = BagDisplayPlace(h);
            if (vanilla == null)
            {
                throw h.Fail($"no BaggedCardController with a size under the skill row's scaler in the game's look {h.Diagnosis()}");
            }
            h.Log($"bag overlay in the game's look at {ObjectPath(vanilla.Value.Root)}, card {ObjectPath(vanilla.Value.Card)}");
            h.SetConfig(settings.FlatPanels, true);
            BagDisplay? styled = null;
            yield return h.Until(
                () =>
                {
                    styled = BagDisplayPlace(h);
                    return styled != null && styled.Value.Problem(vanilla.Value) == null;
                },
                () => $"Drifter's bag display as in the game's look ({styled?.Problem(vanilla.Value)}); game's look " +
                      $"{vanilla.Value.Text()}, SevenUI {styled?.Text() ?? "none"}, overlay at " +
                      $"{(styled != null ? ObjectPath(styled.Value.Root) : "none")} {h.Diagnosis()}");
            h.Log($"bag overlay in SevenUI's look at {ObjectPath(styled.Value.Root)}");
            h.SetConfig(settings.FlatPanels, false);
            yield return h.Until(
                () =>
                {
                    BagDisplay? back = BagDisplayPlace(h);
                    return back != null && back.Value.Scale == vanilla.Value.Scale && back.Value.Position == vanilla.Value.Position;
                },
                () => $"Drifter's bag display back at its size {vanilla.Value.Scale} and place {vanilla.Value.Position} in the " +
                      $"game's look, now {BagDisplayPlace(h)?.Scale} at {BagDisplayPlace(h)?.Position} {h.Diagnosis()}");
            // Back in SevenUI's look, for the shots after.
            h.SetConfig(settings.FlatPanels, true);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
        }

        // The bag display's card as measured, like DroneDisplay's slots.
        private struct BagDisplay
        {
            public RectTransform Root;
            public RectTransform Card;
            public Vector3 Scale;
            public Vector2 Position;
            public Rect Screen;
            public Rect OnScreen;
            // The card's size in the cluster's plane: the game's look tilts that plane, so sizes on screen differ
            // between the looks even when the card is drawn at the same size.
            public Vector2 InPlane;
            public float Gap;
            public float Right;

            public string Text() =>
                $"card {BoxText(OnScreen)}, {InPlane.x:F1} by {InPlane.y:F1} in the plane, gap over the row {Gap:F2} slots, right edge {Right:F2} slots right of the row's";

            public string Problem(BagDisplay game)
            {
                if (Mathf.Abs(InPlane.x - game.InPlane.x) > DroneSizeTolerance) return "card's width";
                if (Mathf.Abs(InPlane.y - game.InPlane.y) > DroneSizeTolerance) return "card's height";
                if (Mathf.Abs(Gap - game.Gap) > DroneGapTolerance) return "gap over the row";
                if (Mathf.Abs(Right - game.Right) > DroneRightTolerance) return "right edge";
                if (OnScreen.xMin < Screen.xMin || OnScreen.yMin < Screen.yMin || OnScreen.xMax > Screen.xMax ||
                    OnScreen.yMax > Screen.yMax)
                {
                    return "not on screen";
                }
                return null;
            }
        }

        private static BagDisplay? BagDisplayPlace(Harness h)
        {
            Transform root = SevenUIChecks.HudRoot(h);
            HUD hud = root.GetComponent<HUD>();
            RectTransform area = root.Find(GameNames.UtilityArea) as RectTransform;
            if (!hud || !area || hud.skillIcons == null || hud.skillIcons.Length == 0 || hud.skillIcons.Any(skill => !skill)) return null;
            Transform plane = area.parent;
            List<Rect> skills = hud.skillIcons.Select(skill => InPlane(plane, (RectTransform)skill.transform)).ToList();
            float skill = skills.Average(box => box.height);
            BaggedCardController card = plane.GetComponentsInChildren<BaggedCardController>(true)
                .FirstOrDefault(found => Box(h, (RectTransform)found.transform).width > 0f);
            if (!card || skill <= 0f) return null;
            RectTransform cardRect = (RectTransform)card.transform;
            RectTransform top = cardRect;
            while (top.parent && top.parent != area && top.parent != plane)
            {
                top = (RectTransform)top.parent;
            }
            Rect inPlane = InPlane(plane, cardRect);
            (Camera camera, float unit) = Screen(h);
            Rect screen = CanvasLayoutChecks.ScreenOf(camera);
            return new BagDisplay
            {
                Root = top,
                Card = cardRect,
                Scale = top.localScale,
                Position = top.anchoredPosition,
                Screen = Rect.MinMaxRect(screen.xMin / unit, screen.yMin / unit, screen.xMax / unit, screen.yMax / unit),
                OnScreen = Box(h, cardRect),
                InPlane = inPlane.size,
                Gap = (inPlane.yMin - skills.Max(box => box.yMax)) / skill,
                Right = (inPlane.xMax - skills.Max(box => box.xMax)) / skill
            };
        }

        // A rect's box in a transform it's drawn in.
        private static Rect InPlane(Transform plane, RectTransform rect)
        {
            Rect local = rect.rect;
            Vector2 min = plane.InverseTransformPoint(rect.TransformPoint(local.min));
            Vector2 max = plane.InverseTransformPoint(rect.TransformPoint(local.max));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        private static string PlaceText(Vector3? place) =>
            place is Vector3 value ? $"{value.x:F2}, {value.y:F2}, {value.z:F2}" : "none";

        // The notification showing, or the one whose title is the token's; with its icon in the middle of its slot,
        // whichever of the game's notifications it is (the drone's and the trial's hold their icon in a frame), and
        // its strip in the color given.
        public static IEnumerator ExpectNotificationAsCanvas(this Harness h, Color strip, string titleToken = null)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    GenericNotification notification = SevenUIChecks.HudRoot(h).GetComponentsInChildren<GenericNotification>()
                        .FirstOrDefault(shown => titleToken == null || shown.titleText && shown.titleText.token == titleToken);
                    if (!notification || !notification.canvasGroup || !notification.titleTMP || !notification.iconImage) return false;
                    Transform backdrop = notification.canvasGroup.transform.Find("Backdrop");
                    RectTransform iconArea = notification.canvasGroup.transform.Find("IconArea") as RectTransform;
                    if (!backdrop || !iconArea) return false;
                    Rect slot = Box(h, iconArea);
                    Rect icon = Box(h, notification.iconImage.rectTransform);
                    bool iconCentered = Near(slot.width, NotificationSlotSize) && Near(slot.height, NotificationSlotSize) &&
                                        Near(icon.width, NotificationIconSize) && Near(icon.height, NotificationIconSize) &&
                                        (icon.center - slot.center).magnitude < SizeTolerance;
                    Rect box = Box(h, (RectTransform)backdrop);
                    (Camera camera, float unit) = Screen(h);
                    Rect screen = CanvasLayoutChecks.ScreenOf(camera);
                    float middleDown = screen.height / unit - box.center.y;
                    float offCenter = box.center.x - screen.center.x / unit;
                    Image stripImage = backdrop.Find(PromptsStyler.NotificationStripName)?.GetComponent<Image>();
                    string texts = string.Join(", ", notification.canvasGroup.transform.Find("TextArea")
                        ?.GetComponentsInChildren<TMP_Text>(true).Select(text => $"{text.name} {Box(h, text.rectTransform).width:0.#}px")
                        ?? Enumerable.Empty<string>());
                    look = $"panel {box.width:0.#}px wide (expected {NotificationWidth}) {BoxText(box)}, text widths [{texts}], middle {middleDown:0.#} down, {offCenter:0.#} off center, " +
                           $"strip {(stripImage ? stripImage.color.ToString() : "none")}, title color {notification.titleTMP.color}, " +
                           $"slot {BoxText(slot)}, icon {BoxText(icon)}";
                    return iconCentered && Near(box.width, NotificationWidth) && Near(middleDown, NotificationMiddleDown) &&
                           Mathf.Abs(offCenter) < SizeTolerance && stripImage && SevenUIChecks.Near(stripImage.color, strip) &&
                           SevenUIChecks.Near(notification.titleTMP.color, Palette.Text);
                },
                () => $"the {titleToken ?? "pickup"} notification {NotificationWidth}px wide, {NotificationMiddleDown}px down, " +
                      $"with a strip in {strip}, a white title and its icon {NotificationIconSize}px in the middle of its " +
                      $"{NotificationSlotSize}px slot ({look}) {h.Diagnosis()}");
        }

        // A transformation notification as on the canvas: a 136px slot with the old icon and the new one 44px, one at
        // each end, the game's arrow hidden, and the mod's arrow between them and strip along the slot's foot, both
        // blended from the old tier's color to the new one's.
        public static IEnumerator ExpectTransformationAsCanvas(this Harness h, string titleToken, Color from, Color to)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    GenericNotification notification = SevenUIChecks.HudRoot(h).GetComponentsInChildren<GenericNotification>()
                        .FirstOrDefault(shown => shown.titleText && shown.titleText.token == titleToken);
                    if (!notification || !notification.canvasGroup || !notification.iconImage || !notification.previousIconImage) return false;
                    RectTransform iconArea = notification.canvasGroup.transform.Find("IconArea") as RectTransform;
                    if (!iconArea) return false;
                    Rect slot = Box(h, iconArea);
                    Rect previous = Box(h, notification.previousIconImage.rectTransform);
                    Rect icon = Box(h, notification.iconImage.rectTransform);
                    Graphic gameArrow = iconArea.Find("Arrow")?.GetComponent<Graphic>();
                    Transform arrowObject = iconArea.Find(PromptsStyler.TransformationArrowName);
                    Transform stripObject = iconArea.Find(PromptsStyler.TransformationStripName);
                    TierBlend arrow = arrowObject ? arrowObject.GetComponent<TierBlend>() : null;
                    TierBlend strip = stripObject ? stripObject.GetComponent<TierBlend>() : null;
                    Rect arrowBox = arrow ? Box(h, (RectTransform)arrow.transform) : default;
                    Rect stripBox = strip ? Box(h, (RectTransform)strip.transform) : default;
                    look = $"slot {BoxText(slot)}, old {BoxText(previous)}, new {BoxText(icon)}, " +
                           $"game arrow {(gameArrow ? gameArrow.enabled.ToString() : "none")}, " +
                           $"arrow {(arrow ? BoxText(arrowBox) + $" {arrow.From}-{arrow.To}" : "none")}, " +
                           $"strip {(strip ? BoxText(stripBox) + $" {strip.From}-{strip.To}" : "none")}";
                    bool slotSized = Near(slot.width, TransformationSlotWidth) && Near(slot.height, NotificationSlotSize);
                    bool iconsPlaced = Near(previous.width, NotificationIconSize) && Near(icon.width, NotificationIconSize) &&
                                       Near(previous.center.x, slot.center.x - TransformationIconOffset) &&
                                       Near(icon.center.x, slot.center.x + TransformationIconOffset) &&
                                       Near(previous.center.y, slot.center.y) && Near(icon.center.y, slot.center.y);
                    bool arrowPlaced = arrow && Near(arrowBox.width, TransformationArrowSize) &&
                                       (arrowBox.center - slot.center).magnitude < SizeTolerance;
                    bool stripPlaced = strip && Near(stripBox.width, slot.width) && Near(stripBox.yMin, slot.yMin);
                    bool blended = arrow && strip && SevenUIChecks.Near(arrow.From, from) && SevenUIChecks.Near(arrow.To, to) &&
                                   SevenUIChecks.Near(strip.From, from) && SevenUIChecks.Near(strip.To, to);
                    return slotSized && iconsPlaced && (!gameArrow || !gameArrow.enabled) && arrowPlaced && stripPlaced && blended;
                },
                () => $"the {titleToken} transformation in a {TransformationSlotWidth}px slot, its icons " +
                      $"{NotificationIconSize}px {TransformationIconOffset}px either side of the middle, a {TransformationArrowSize}px " +
                      $"arrow between them and a strip along the foot, blended {from} to {to} ({look}) {h.Diagnosis()}",
                TransformationTimeout);
        }

        // The open scoreboard as wide as the canvas's and where the setting puts it, without the game's headers, and the
        // viewer's row: the survivor and level under the name and the item counts under those, the equipment outlined,
        // and its items as the canvas's grid (GridProblem). The viewer's row tinted, the money at the right of the name's
        // line, and the key item slot before the equipment; with the rows collapsed, the viewer's shown in the tab, which
        // has its own tint in place of the viewer's (CollapsedProblem, TabProblem). Given whether the rows should be
        // collapsed, they must be.
        public static IEnumerator ExpectScoreboardAsCanvas(this Harness h, bool? collapse = null)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    ScoreboardController board = SevenUIChecks.HudRoot(h).GetComponentInChildren<ScoreboardController>();
                    ScoreboardItemsBoard items = board ? board.GetComponentInChildren<ScoreboardItemsBoard>() : null;
                    ScoreboardRow row = board ? board.GetComponentsInChildren<ScoreboardRow>()
                        .FirstOrDefault(r => r.Strip && r.Strip.master == Harness.LocalBody.master) : null;
                    look = $"board {(bool)board}, items board {(bool)items}, viewer's row {(bool)row}";
                    if (!items || !row) return false;
                    // The game removes the rows of players who left in its Update, the frame after the scoreboard opens;
                    // the board drops them in its LateUpdate, after this is read.
                    if (items.Grids.Any(grid => !grid.Alive))
                    {
                        look = "rows removed, not yet dropped by the board";
                        return false;
                    }
                    bool collapsed = items.Collapsed;
                    string folded = collapse.HasValue && collapsed != collapse.Value
                        ? $"rows {(collapsed ? "collapsed" : "not collapsed")}, wanted {(collapse.Value ? "collapsed" : "not")}"
                        : null;
                    Transform background = row.Strip.transform.Find(ScoreboardStyler.RowBackgroundName);
                    Transform headerGroup = board.transform.Find(ScoreboardHeadersPath);
                    Transform equipment = background.Find(ScoreboardEquipmentName);
                    string headed = headerGroup && headerGroup.gameObject.activeInHierarchy ? "headers shown" : null;
                    string parts = RowPartsProblem(h, row, background);
                    if (collapsed)
                    {
                        parts = items.ShownStrip != row.Strip ? "another player shown" :
                            parts ?? CollapsedProblem(h, items) ?? TabProblem(h, items, row.Strip);
                    }
                    Color tint = collapsed ? Color.clear : ScoreboardRow.OwnRowColor;
                    string grid = GridProblem(h, items, row.Strip, background);
                    string placed = PlacementProblem(h, board);
                    string portrait = PortraitProblem(h, background);
                    PixelOutline equipmentOutline = equipment ? equipment.Find("SevenUIEquipmentOutline")?.GetComponent<PixelOutline>() : null;
                    string outlineLook = equipmentOutline ? CanvasLayoutChecks.PixelOutlineProblem(equipmentOutline) : "missing";
                    look = $"{(collapsed ? "collapsed" : "rows")}, {folded ?? "folded as wanted"}, {headed ?? "no headers"}, row color {row.Background.color}, " +
                           $"survivor '{row.Survivor.text}', counts '{row.Counts.text}', parts {parts ?? "in place"}, " +
                           $"items {grid ?? "as the grid"}, board {placed ?? "in place"}, portrait {portrait ?? "centered"}, equipment outline {outlineLook ?? "on whole pixels"}";
                    return folded == null && headed == null && parts == null && grid == null && placed == null && portrait == null &&
                           outlineLook == null && row.Counts.text.Contains(ScoreboardCountsWord) &&
                           SevenUIChecks.Near(row.Background.color, tint) && row.Survivor.text.Contains(" · ") &&
                           equipment;
                },
                () => $"the scoreboard laid out as on the canvas ({look}) {h.Diagnosis()}");
        }

        // Null when a row has its money at the right of the name's line, the name's text ending before it, and the key
        // item's slot shown just before the equipment's, both 52px and at the top of the name block, collapsed or not.
        private static string RowPartsProblem(Harness h, ScoreboardRow row, Transform background)
        {
            RectTransform nameObject = background.Find(ScoreboardNamePath) as RectTransform;
            RectTransform keyItem = background.Find(ScoreboardKeyItemName) as RectTransform;
            RectTransform equipment = background.Find(ScoreboardEquipmentName) as RectTransform;
            TMP_Text money = row.Strip.moneyText;
            TMP_Text name = row.Strip.nameLabel;
            if (!nameObject || !keyItem || !equipment || !money || !name) return "parts missing";
            Rect block = Box(h, nameObject);
            Rect moneyBox = Box(h, money.rectTransform);
            Rect nameBox = Box(h, name.rectTransform);
            Rect keyBox = Box(h, keyItem);
            Rect equipmentBox = Box(h, equipment);
            float moneyText = money.textBounds.size.x;
            bool moneyPlaced = money.isActiveAndEnabled && money.alpha > 0f && Near(moneyBox.xMax, block.xMax) &&
                               Near(moneyBox.yMax, block.yMax) && money.text.Length > 0;
            bool nameBefore = nameBox.xMax - name.margin.z <= moneyBox.xMax - moneyText + SizeTolerance;
            bool keyShown = keyItem.gameObject.activeInHierarchy && keyBox.xMax < equipmentBox.xMin && keyBox.xMin > block.xMax &&
                            Near(keyBox.yMax, block.yMax) && Near(equipmentBox.yMax, block.yMax) &&
                            Near(keyBox.width, ScoreboardLoadoutSlot) && Near(equipmentBox.width, ScoreboardLoadoutSlot);
            return moneyPlaced && nameBefore && keyShown
                ? null
                : $"money '{money.text}' {BoxText(moneyBox)} in a name block {BoxText(block)}, name to " +
                  $"{nameBox.xMax - name.margin.z:0.#}, key item {BoxText(keyBox)} shown {keyItem.gameObject.activeInHierarchy}, " +
                  $"equipment {BoxText(equipmentBox)}";
        }

        // Null when the collapsed rows are each a plain row's height (taller while the allies' line shows), one under another as the rows' container spaces
        // them, their backgrounds ending before the items; only the shown player's items showing, inside the board.
        private static string CollapsedProblem(Harness h, ScoreboardItemsBoard board)
        {
            Rect boardBox = Box(h, (RectTransform)board.transform);
            VerticalLayoutGroup group = board.GetComponent<VerticalLayoutGroup>();
            float spacing = group ? group.spacing / HudUnits.PerCanvasPixel : 0f;
            ScoreboardItemGrid shown = board.Grids.FirstOrDefault(grid => grid.Strip == board.ShownStrip);
            if (shown == null) return "no player shown";
            Rect items = Box(h, shown.Cell);
            List<Rect> rows = board.Grids.Select(grid => Box(h, (RectTransform)grid.Strip.transform)).ToList();
            List<Rect> backgrounds = board.Grids.Select(grid => Box(h, grid.Background.rectTransform)).ToList();
            float plainRow = board.Allies.LineShown
                ? ScoreboardStyler.AlliesRowHeight / HudUnits.PerCanvasPixel
                : ScoreboardCollapsedRow;
            bool plain = rows.All(row => Near(row.height, plainRow));
            bool stacked = rows.Zip(rows.Skip(1), (above, below) => Near(above.yMin - below.yMax, spacing)).All(next => next);
            bool clear = backgrounds.All(background => background.xMax <= items.xMin + SizeTolerance);
            bool hidden = board.Grids.Where(grid => grid != shown).All(grid =>
                grid.Cell.GetComponent<CanvasGroup>() && grid.Cell.GetComponent<CanvasGroup>().alpha == 0f);
            bool inside = items.yMin > boardBox.yMin - SizeTolerance;
            return plain && stacked && clear && hidden && inside
                ? null
                : $"rows [{string.Join(", ", rows.Select(BoxText))}], backgrounds to [{string.Join(", ", backgrounds.Select(box => box.xMax.ToString("0.#")))}], " +
                  $"shown items {BoxText(items)}, others hidden {hidden}, board {BoxText(boardBox)}, {spacing:0.#} apart";
        }

        // With the rows collapsed, the given player shown in the tab (TabProblem).
        public static IEnumerator ExpectScoreboardTab(this Harness h, ScoreboardStrip strip)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    ScoreboardItemsBoard board = strip ? strip.GetComponentInParent<ScoreboardItemsBoard>() : null;
                    look = !board ? "no board" : !board.Collapsed ? "rows not collapsed" :
                        board.ShownStrip != strip ? "another player shown" : TabProblem(h, board, strip);
                    return look == null;
                },
                () => $"the player's row and items as the tab ({look}) {h.Diagnosis()}");
        }

        // Null when the shown player's row and items are drawn as one tab: the tab's row part on the row and the rest
        // from the row's right to the rows' right edge, the items centered across that part at least 16px in from its
        // sides and 16px down from its top, which reach no further than the row does at its top and bottom. It follows
        // the row down from its top, or, if the items would run past the rows' bottom, sits on that bottom, or on the
        // first row's top when it is taller than the rows. The row's own tint is cleared for the tab's.
        private static string TabProblem(Harness h, ScoreboardItemsBoard board, ScoreboardStrip strip)
        {
            ScoreboardTabShape tab = board.Tab;
            ScoreboardItemGrid shown = board.Grids.FirstOrDefault(grid => grid.Strip == strip);
            if (!tab || !tab.isActiveAndEnabled) return "no tab drawn";
            if (shown == null) return "the player's row isn't laid out";
            Rect row = Box(h, (RectTransform)strip.transform);
            Rect cell = Box(h, shown.Cell);
            Rect rowPart = TabBox(h, tab, tab.RowArea);
            Rect itemsPart = TabBox(h, tab, tab.ItemsArea);
            List<Rect> rows = board.Grids.Select(grid => Box(h, (RectTransform)grid.Strip.transform)).ToList();
            float rowsTop = rows.Max(box => box.yMax);
            float rowsBottom = rows.Min(box => box.yMin);
            bool onRow = Near(rowPart.xMin, row.xMin) && Near(rowPart.yMin, row.yMin) && Near(rowPart.yMax, row.yMax) &&
                         Near(itemsPart.xMin, rowPart.xMax) && Near(itemsPart.xMax, row.xMax);
            float padLeft = cell.xMin - itemsPart.xMin;
            float padRight = itemsPart.xMax - cell.xMax;
            bool inset = Near(padLeft, padRight) && padLeft >= ScoreboardTabInset - SizeTolerance &&
                         Near(itemsPart.yMax - cell.yMax, ScoreboardTabInset) &&
                         Near(itemsPart.yMin, Mathf.Min(cell.yMin - ScoreboardTabInset, row.yMin));
            bool placed = Near(itemsPart.yMax, row.yMax) ||
                          Near(itemsPart.yMin, rowsBottom) && itemsPart.yMax > row.yMax ||
                          Near(itemsPart.yMax, rowsTop) && itemsPart.yMin < rowsBottom;
            bool untinted = !shown.Row || SevenUIChecks.Near(shown.Row.Background.color, Color.clear);
            return onRow && inset && placed && untinted
                ? null
                : $"row {BoxText(row)}, tab on the row {BoxText(rowPart)} and by the items {BoxText(itemsPart)}, items " +
                  $"{BoxText(cell)}, rows {rowsBottom:0.#}-{rowsTop:0.#}, on the row {onRow}, inset {inset}, placed {placed}, " +
                  $"row tint cleared {untinted}";
        }

        // A part of the tab, given across and down from its rect's top left, as a box on screen in canvas pixels.
        private static Rect TabBox(Harness h, ScoreboardTabShape tab, Rect area)
        {
            (Camera camera, float unit) = Screen(h);
            RectTransform rect = tab.rectTransform;
            Rect local = rect.rect;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera,
                rect.TransformPoint(new Vector3(local.xMin + area.xMin, local.yMax - area.yMin, 0f)));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camera,
                rect.TransformPoint(new Vector3(local.xMin + area.xMax, local.yMax - area.yMax, 0f)));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x) / unit, Mathf.Min(a.y, b.y) / unit, Mathf.Max(a.x, b.x) / unit,
                Mathf.Max(a.y, b.y) / unit);
        }

        // With the pointer on the icon: the pane describing its item under its name, with the viewer among its holders
        // at the icon's stack (with one player, no holders), the item's tooltip hidden, and the icon outlined, the pane right of the players and the
        // items, inside the board. Unless the rows are collapsed, every other item dimmed.
        public static IEnumerator ExpectItemPane(this Harness h, ItemIcon icon)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    if (!icon) return false;
                    ScoreboardItemsBoard board = icon.GetComponentInParent<ScoreboardItemsBoard>();
                    ScoreboardDetailPane pane = board ? board.Pane : null;
                    if (pane == null) return false;
                    MPEventSystem events = EventSystem.current as MPEventSystem;
                    Canvas tooltip = events && events.currentTooltip ? events.currentTooltip.GetComponent<Canvas>() : null;
                    Transform highlight = icon.transform.parent.Find(ScoreboardItemGrid.HighlightName);
                    Rect slot = Box(h, icon.rectTransform);
                    bool outlined = highlight && highlight.gameObject.activeSelf &&
                                    Near(Box(h, (RectTransform)highlight).center.x, slot.center.x) &&
                                    Near(Box(h, (RectTransform)highlight).center.y, slot.center.y);
                    List<ItemIcon> others = icon.transform.parent.GetComponentsInChildren<ItemIcon>().Where(other => other != icon).ToList();
                    PixelOutline highlightOutline = highlight ? highlight.GetComponentInChildren<PixelOutline>() : null;
                    string highlightLook = highlightOutline ? CanvasLayoutChecks.PixelOutlineProblem(highlightOutline) : "missing";
                    bool dimmed = others.All(other => other.GetComponent<CanvasGroup>() && other.GetComponent<CanvasGroup>().alpha < 1f);
                    bool undimmed = !icon.GetComponent<CanvasGroup>() || Mathf.Approximately(icon.GetComponent<CanvasGroup>().alpha, 1f);
                    string stack = "×" + icon.itemCount;
                    string holders = string.Join(", ", Enumerable.Range(0, pane.HolderCount).Select(pane.HolderText));
                    string title = icon.tooltipProvider ? icon.tooltipProvider.titleText : "";
                    string beside = PaneBesideRows(h, board, pane);
                    look = $"pane on {(pane.Shown ? pane.Title : "nothing")} held by [{holders}], tooltip " +
                           $"{(tooltip ? (tooltip.enabled ? "shown" : "hidden") : "none")}, outlined {outlined} ({highlightLook ?? "on whole pixels"}), " +
                           $"{others.Count} others dimmed {dimmed}, this one undimmed {undimmed}, {beside ?? "placed"}";
                    return pane.Shown && pane.Item == icon.itemIndex && pane.Title == title && pane.Root.gameObject.activeInHierarchy &&
                           (PlayerCharacterMasterController.instances.Count > 1
                               ? Enumerable.Range(0, pane.HolderCount).Any(i => pane.HolderText(i).Contains(stack))
                               : pane.HolderCount == 0) &&
                           (!tooltip || !tooltip.enabled) && outlined && highlightLook == null && undimmed && beside == null &&
                           (board.Collapsed || dimmed);
                },
                () => $"the item described in the scoreboard's pane, {icon.tooltipProvider?.titleText} at its stack ({look}) " +
                      $"{h.Diagnosis()}");
        }

        // With the pointer on a row's equipment, or key item: the pane describing it under its tooltip's title, with
        // that row's player among its holders, the tooltip hidden, no item lit, and the pane right of the players and
        // the items, inside the board.
        public static IEnumerator ExpectLoadoutPane(this Harness h, ScoreboardStrip strip, bool keyItem)
        {
            string what = keyItem ? "key item" : "equipment";
            string look = null;
            yield return h.Until(
                () =>
                {
                    ScoreboardItemsBoard board = strip ? strip.GetComponentInParent<ScoreboardItemsBoard>() : null;
                    ScoreboardDetailPane pane = board ? board.Pane : null;
                    Inventory inventory = strip && strip.master ? strip.master.inventory : null;
                    TooltipProvider provider = !strip ? null :
                        keyItem ? (strip.keyItemIcon ? strip.keyItemIcon.tooltipProvider : null) :
                        strip.equipmentIcon ? strip.equipmentIcon.tooltipProvider : null;
                    if (pane == null || !inventory || !provider) return false;
                    MPEventSystem events = EventSystem.current as MPEventSystem;
                    Canvas tooltip = events && events.currentTooltip ? events.currentTooltip.GetComponent<Canvas>() : null;
                    bool describes = keyItem
                        ? pane.KeyItem != KeyItemIndex.None && pane.KeyItem == inventory.keyItemIndex
                        : pane.Equipment != EquipmentIndex.None && pane.Equipment == inventory.currentEquipmentIndex;
                    string name = strip.nameLabel ? strip.nameLabel.text : "";
                    string holders = string.Join(", ", Enumerable.Range(0, pane.HolderCount).Select(pane.HolderText));
                    string beside = PaneBesideRows(h, board, pane);
                    look = $"pane on {(pane.Shown ? pane.Title : "nothing")} (item {pane.Item}, equipment {pane.Equipment}, " +
                           $"key item {pane.KeyItem}) held by [{holders}], tooltip " +
                           $"{(tooltip ? (tooltip.enabled ? "shown" : "hidden") : "none")}, lit {board.Highlighted}, {beside ?? "placed"}";
                    return pane.Shown && describes && pane.Item == ItemIndex.None && pane.Title == provider.titleText &&
                           pane.Root.gameObject.activeInHierarchy &&
                           (PlayerCharacterMasterController.instances.Count > 1
                               ? Enumerable.Range(0, pane.HolderCount).Any(i => pane.HolderText(i) == name)
                               : pane.HolderCount == 0) &&
                           (!tooltip || !tooltip.enabled) && board.Highlighted == ItemIndex.None && beside == null;
                },
                () => $"the {what} described in the scoreboard's pane ({look}) {h.Diagnosis()}");
        }

        // With ScoreboardDetailPanel off and the pointer on the provider: the game's own tooltip shown (its canvas on), the
        // pane not used, and no room for the pane's column right of the rows.
        public static IEnumerator ExpectGameTooltip(this Harness h, TooltipProvider provider, string what)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    MPEventSystem events = EventSystem.current as MPEventSystem;
                    ScoreboardItemsBoard board = provider ? provider.GetComponentInParent<ScoreboardItemsBoard>() : null;
                    if (!events || !board || events.currentTooltipProvider != provider || !events.currentTooltip) return false;
                    Canvas tooltip = events.currentTooltip.GetComponent<Canvas>();
                    string room = BoardRoom(h, board, false);
                    look = $"tooltip {(tooltip ? (tooltip.enabled ? "shown" : "hidden") : "no canvas")}, pane " +
                           $"{(board.Pane.Shown ? "on " + board.Pane.Title : "unused")}, {room ?? "no room for the pane"}";
                    return tooltip && tooltip.enabled && !board.Pane.Shown && room == null;
                },
                () => $"the game's tooltip over {what} in the scoreboard, the pane unused ({look}) {h.Diagnosis()}");
        }

        // The board holds the pane's column right of its rows: true, as with the setting on; false, as with it off.
        public static IEnumerator ExpectBoardRoomForPane(this Harness h, bool room)
        {
            string look = null;
            yield return h.Until(
                () =>
                {
                    ScoreboardItemsBoard board = SevenUIChecks.HudRoot(h).GetComponentInChildren<ScoreboardItemsBoard>();
                    if (!board) return false;
                    look = BoardRoom(h, board, room);
                    return look == null;
                },
                () => $"the board {(room ? "keeping" : "not keeping")} room for the pane ({look}) {h.Diagnosis()}");
        }

        // Null when the board's right edge is as far from the rows' as the setting says: at least the pane's column when
        // there is room for it, under half of it when there is none (the game's own padding is a few pixels).
        private static string BoardRoom(Harness h, ScoreboardItemsBoard board, bool room)
        {
            float column = ScoreboardItemsBoard.PaneColumnWidth / HudUnits.PerCanvasPixel;
            float rowsRight = board.Grids.Count > 0 ? board.Grids.Max(grid => Box(h, (RectTransform)grid.Strip.transform).xMax) : 0f;
            float gap = Box(h, (RectTransform)board.transform).xMax - rowsRight;
            bool fits = room ? gap >= column - SizeTolerance : gap < column / 2f;
            return fits ? null : $"{gap:0.#}px between the rows and the board's right, the column {column:0.#}px";
        }

        // Null when the pane is right of every row and of the shown items, and inside the board, top and bottom.
        private static string PaneBesideRows(Harness h, ScoreboardItemsBoard board, ScoreboardDetailPane pane)
        {
            Rect paneBox = Box(h, pane.Root);
            Rect boardBox = Box(h, (RectTransform)board.transform);
            float rowsRight = board.Grids.Count > 0 ? board.Grids.Max(grid => Box(h, (RectTransform)grid.Strip.transform).xMax) : 0f;
            foreach (ScoreboardItemGrid grid in board.Grids)
            {
                if (!board.Collapsed || grid.Strip == board.ShownStrip)
                {
                    rowsRight = Mathf.Max(rowsRight, Box(h, grid.Cell).xMax);
                }
            }
            return paneBox.xMin > rowsRight && paneBox.xMax < boardBox.xMax && paneBox.yMin > boardBox.yMin - SizeTolerance &&
                   paneBox.yMax < boardBox.yMax + SizeTolerance
                ? null
                : $"pane {BoxText(paneBox)}, rows to x {rowsRight:0.#}, board {BoxText(boardBox)}";
        }
    }
}
