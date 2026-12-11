using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using RoR2;
using RoR2.UI;
using RoR2.UI.SkinControllers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI
{
    // Restyles the pause menu as on SevenUI's design: "PAUSED" in large condensed capitals over a line of the run (the
    // time, stage and level, and difficulty, copied from the run info), and the game's buttons as outlined buttons in
    // one centered stack, with Quit To Menu and Quit To Desktop side by side under the rest. The game makes the menu as
    // its own canvas, outside the HUD, each time it opens and destroys it when it closes, so this styles each new one
    // once and leaves it; the game's blurred backdrop, its submenus (settings, logbook) and the lobby panel keep their look.
    internal sealed class PauseScreenStyler : IStyler
    {
        public const string TitleName = "SevenUIPauseTitle";
        public const string RunLineName = "SevenUIPauseRun";
        public const string OptionsName = "OptionsPanel (JUICED)";
        private const string LabelName = "ButtonText";
        private const string BaseOutlineName = "BaseOutline";
        private const string HoverOutlineName = "HoverOutline";
        private const string TimerPath = "TimerPanel/TimerText";
        public static readonly string[] QuitTokens = { "PAUSE_QUIT_TO_MENU", "PAUSE_QUIT_TO_DESKTOP" };
        private const string Separator = "   ";

        // In the pause canvas's units, which are a 1080-pixel-high screen's pixels: an 84px title with 4% tracking, the
        // run line 10px under it at 20px, the buttons 44px under that, 360 by 50 and 10px apart with 21px labels, and the
        // quits 18px under them, 42px high with 17px labels.
        private const float TitleSize = 84f;
        private const float TitleTracking = 4f;
        private const float RunLineGap = 10f;
        private const float RunLineSize = 20f;
        private const float ButtonsGap = 44f;
        public const float ButtonWidth = 360f;
        private const float ButtonHeight = 50f;
        private const float ButtonGap = 10f;
        private const float ButtonTextSize = 21f;
        private const float QuitsGap = 18f;
        private const float QuitHeight = 42f;
        private const float QuitTextSize = 17f;
        private const float OutlineEdge = 1f;
        // The share of its color a label keeps while its button can't be pressed (Resume, for a second after a
        // multiplayer pause), as in the item pickers.
        private const float UnavailableAlpha = 0.4f;

        // Whether the game's own panel images were enabled before the last menu was styled (null: no Image). Kept past
        // Restore, until the next menu is styled, so tests can compare against the game's look, not assume it is on.
        internal static bool? OriginalMainPanelEnabled { get; private set; }
        internal static bool? OriginalOptionsEnabled { get; private set; }

        private readonly HUD hud;
        private readonly Transform hudRoot;
        private readonly List<Entry> buttons = new List<Entry>();
        // What the styling of the open menu changed, put back by Restore. New for each menu, as the game destroys the old.
        private StyleRecorder recorder = new StyleRecorder();
        private PauseScreenController styled;
        private HudFontSwapper fonts;
        private RectTransform options;
        private TMP_Text title;
        private TMP_Text runLine;
        private RunInfoText run;
        private TMP_Text timer;
        private string shownRun;
        private TMP_FontAsset builtFont;
        private static readonly Regex Digits = new Regex("[0-9]+");
        private static readonly Dictionary<TMP_FontAsset, float> DigitCells = new Dictionary<TMP_FontAsset, float>();
        private const string DigitCellEnd = "</mspace>";
        private const float BoldSpacingUnit = 0.01f;
        // The run info's texts the run line was built from; it is rebuilt only when one changes.
        private string builtTime;
        private string builtStage;
        private string builtDifficulty;
        private bool builtRun;
        // The menu a styling attempt last failed on, and its canvas's hierarchy count then: the attempt is made again
        // only when the count changes, as the menu's objects may not be there yet when it opens.
        private PauseScreenController attempted;
        private int attemptedCount;
        private int shownActive = -1;
        // The menu's "NEW" markers (the Logbook button's, with unseen entries). The game makes each marker's text on the
        // frame after its button wakes, after the font swap, so the swap runs again whenever their number changes.
        private ViewableTag[] viewableTags = System.Array.Empty<ViewableTag>();
        private int shownTags;

        private sealed class Entry
        {
            public HGButton Button;
            public Image Face;
            public TMP_Text Label;
            public PixelOutline Rest;
            public PixelOutline Hover;
            public bool Quit;
            public bool ShownHover;
            public bool ShownAvailable = true;
        }

        public PauseScreenStyler(HUD hud, Transform hudRoot)
        {
            this.hud = hud;
            this.hudRoot = hudRoot;
        }

        public bool Styled => styled;

        public bool Enabled => SevenUIPlugin.Settings.FlatPanels.Value && SevenUIPlugin.Settings.RestylePauseMenu.Value;

        // The menu is styled as it opens, in Update, not here.
        public void Apply()
        {
        }

        // Puts the open menu back, and forgets it so that Update styles it again if the panels come back on while it
        // is still open. Its own objects are taken out of the menu at once, as Destroy is deferred and Update would
        // take a menu that still has them for one it has styled.
        public void Restore()
        {
            recorder.Restore();
            RestoreFonts();
            recorder = new StyleRecorder();
            ForgetMenu();
            attempted = null;
        }

        // The skin controllers come back on with Restore and then set their button's font from the skin every frame,
        // unless the label takes the language's font (an HGTextMeshProUGUI that does is skipped; the game reads that
        // flag only when the text wakes). The swap clears it so Barlow stays, so with BarlowFont on the flag is set
        // again, which is also how the game has it; with it off the swap is undone, as the skin would have done.
        private void RestoreFonts()
        {
            if (fonts == null) return;
            if (SevenUIPlugin.Settings.BarlowFont.Value)
            {
                foreach (Entry entry in buttons)
                {
                    HGTextMeshProUGUI label = entry.Label as HGTextMeshProUGUI;
                    if (label)
                    {
                        label.useLanguageDefaultFont = true;
                    }
                }
            }
            else
            {
                fonts.Restore();
            }
        }

        private void ForgetMenu()
        {
            fonts = null;
            viewableTags = System.Array.Empty<ViewableTag>();
            shownTags = 0;
            buttons.Clear();
            styled = null;
            options = null;
            title = null;
            runLine = null;
            run = null;
            timer = null;
            shownRun = null;
            builtTime = null;
            builtStage = null;
            builtDifficulty = null;
            builtRun = false;
            shownActive = -1;
        }

        // Every frame while the panels are on: a list read while no menu is open; with one, a "NEW" marker count, a
        // hover and an availability read per button, an active count, and building and comparing the run line.
        public void Update()
        {
            bool barlowFont = SevenUIPlugin.Settings.BarlowFont.Value;
            PauseScreenController menu = PauseScreenController.instancesList.Count > 0 ? PauseScreenController.instancesList[0] : null;
            if (menu != styled)
            {
                // A menu that could not be styled is looked at again only once its hierarchy changes.
                if (menu && menu.mainPanel)
                {
                    int count = menu.mainPanel.hierarchyCount;
                    if (menu == attempted && count == attemptedCount) return;
                    attempted = menu;
                    attemptedCount = count;
                }
                else
                {
                    attempted = null;
                }
                if (styled)
                {
                    recorder = new StyleRecorder();
                }
                ForgetMenu();
                // Each HUD runs this; with several (split screen) the first to see the menu styles it.
                if (menu && menu.mainPanel && !menu.mainPanel.Find(OptionsName + "/" + TitleName))
                {
                    Style(menu, barlowFont);
                }
            }
            if (!styled || !options) return;
            if (fonts != null)
            {
                int tags = CountTags();
                if (tags != shownTags)
                {
                    shownTags = tags;
                    fonts.Apply();
                }
            }
            int active = CountActive();
            if (active != shownActive)
            {
                shownActive = active;
                Layout();
            }
            foreach (Entry entry in buttons)
            {
                UpdateButton(entry);
            }
            UpdateRunLine();
        }

        private void Style(PauseScreenController menu, bool barlowFont)
        {
            options = menu.mainPanel.Find(OptionsName) as RectTransform;
            if (!options) return;
            styled = menu;
            // The panel behind the buttons, and the layout that stacks them; the stack is laid out here instead. The
            // menu's own juice pans and sizes the main panel and this one as it opens, so they keep their places and
            // sizes, and everything is placed from this panel's middle.
            Image mainImage = menu.mainPanel.GetComponent<Image>();
            Image optionsImage = options.GetComponent<Image>();
            OriginalMainPanelEnabled = mainImage ? mainImage.enabled : (bool?)null;
            OriginalOptionsEnabled = optionsImage ? optionsImage.enabled : (bool?)null;
            if (SevenUIPlugin.Settings.DebugLogging.Value)
            {
                SevenUIPlugin.Log.LogInfo($"Pause menu styled; original image enabled: mainPanel={OriginalMainPanelEnabled?.ToString() ?? "none"}, options={OriginalOptionsEnabled?.ToString() ?? "none"}");
            }
            DisableImage(menu.mainPanel);
            DisableImage(options);
            VerticalLayoutGroup stack = options.GetComponent<VerticalLayoutGroup>();
            recorder.Disable(stack);
            TMP_Text font = null;
            foreach (Transform child in options)
            {
                HGButton button = child.GetComponent<HGButton>();
                // Only the menu's own row of buttons: the lobby panel's buttons sit deeper.
                if (!button) continue;
                Entry entry = StyleButton(button);
                buttons.Add(entry);
                font = font ? font : entry.Label;
            }
            title = AddText(TitleName, font, TitleSize, Palette.Text);
            title.gameObject.AddComponent<CondensedText>();
            title.fontStyle = FontStyles.UpperCase;
            title.characterSpacing = TitleTracking;
            title.text = Language.GetString("PAUSE_PAUSED");
            runLine = AddText(RunLineName, font, RunLineSize, Palette.HeaderText);
            runLine.richText = true;
            TMP_Text addedTitle = title;
            TMP_Text addedRunLine = runLine;
            // Runs before the recorder destroys them, which waits for the end of the frame.
            recorder.OnRestore(() =>
            {
                Detach(addedTitle);
                Detach(addedRunLine);
            });
            // Found once: the HUD's run info outlives the menu.
            run = hudRoot ? hudRoot.GetComponentInChildren<RunInfoText>() : null;
            Transform panel = run && run.transform.parent ? run.transform.parent.parent : null;
            Transform timerObject = panel ? panel.Find(TimerPath) : null;
            timer = timerObject ? timerObject.GetComponent<TMP_Text>() : null;
            if (barlowFont)
            {
                fonts = new HudFontSwapper(hud, menu.transform);
                // Not undone with the panels while BarlowFont is on: the menu keeps Barlow, as it always has.
                fonts.Apply();
                viewableTags = options.GetComponentsInChildren<ViewableTag>(true);
            }
        }

        // How many of the menu's "NEW" markers are showing (tagInstance is the marker the game made).
        private int CountTags()
        {
            int count = 0;
            foreach (ViewableTag tag in viewableTags)
            {
                if (tag && tag.tagInstance) count++;
            }
            return count;
        }

        private Entry StyleButton(HGButton button)
        {
            Entry entry = new Entry { Button = button };
            LanguageTextMeshController language = button.GetComponent<LanguageTextMeshController>();
            entry.Quit = language && System.Array.IndexOf(QuitTokens, language.token) >= 0;
            // The game's skin puts its own look and text style back on the button every frame.
            ButtonSkinController skin = button.GetComponent<ButtonSkinController>();
            recorder.Disable(skin);
            ColorBlock originalColors = button.colors;
            recorder.OnRestore(() =>
            {
                if (button)
                {
                    button.colors = originalColors;
                }
            });
            ColorBlock colors = originalColors;
            colors.normalColor = colors.highlightedColor = colors.pressedColor = colors.selectedColor = Color.white;
            button.colors = colors;
            entry.Face = button.image ? button.image : button.GetComponent<Image>();
            if (entry.Face)
            {
                Image face = entry.Face;
                Material originalMaterial = face.material;
                recorder.Record(face);
                recorder.OnRestore(() =>
                {
                    if (face)
                    {
                        face.material = originalMaterial;
                    }
                });
                entry.Face.sprite = null;
                entry.Face.type = Image.Type.Simple;
                entry.Face.material = null;
                entry.Face.color = Palette.Panel;
            }
            DisableImage(button.transform.Find(BaseOutlineName));
            DisableImage(button.transform.Find(HoverOutlineName));
            // The button turns this image back on every frame while it can be pressed.
            Image originalInteractable = button.imageOnInteractable;
            recorder.OnRestore(() =>
            {
                if (button)
                {
                    button.imageOnInteractable = originalInteractable;
                }
            });
            button.imageOnInteractable = null;
            Transform label = button.transform.Find(LabelName);
            entry.Label = label ? label.GetComponent<TMP_Text>() : button.GetComponentInChildren<TMP_Text>(true);
            if (entry.Label)
            {
                TMP_Text text = entry.Label;
                recorder.Record(text);
                recorder.RecordRect(text.rectTransform);
                entry.Label.enableAutoSizing = false;
                entry.Label.enableWordWrapping = false;
                entry.Label.fontSize = entry.Quit ? QuitTextSize : ButtonTextSize;
                entry.Label.fontStyle = FontStyles.Normal;
                entry.Label.characterSpacing = 0f;
                entry.Label.margin = Vector4.zero;
                entry.Label.alignment = TextAlignmentOptions.Center;
                entry.Label.color = entry.Quit ? Palette.HeaderText : Palette.Text;
                RectTransform rect = entry.Label.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            // Placed by Layout, which runs after this.
            recorder.RecordRect((RectTransform)button.transform);
            entry.Rest = AddOutline(button.transform, Palette.Divider);
            entry.Rest.enabled = true;
            entry.Hover = AddOutline(button.transform, Palette.Accent);
            return entry;
        }

        // From the top of the block, which is centered on the panel's middle: the title, the run line, the stack, and
        // the quits in one row under it.
        private void Layout()
        {
            int stacked = 0;
            int quits = 0;
            foreach (Entry entry in buttons)
            {
                if (!entry.Button || !entry.Button.gameObject.activeSelf) continue;
                if (entry.Quit)
                {
                    quits++;
                }
                else
                {
                    stacked++;
                }
            }
            float titleHeight = title.GetPreferredValues("A").y;
            float runHeight = runLine.GetPreferredValues("A").y;
            float stackHeight = stacked > 0 ? stacked * ButtonHeight + (stacked - 1) * ButtonGap : 0f;
            float height = titleHeight + RunLineGap + runHeight + ButtonsGap + stackHeight + (quits > 0 ? QuitsGap + QuitHeight : 0f);
            float y = height / 2f;
            Place(title.rectTransform, 0f, y, ButtonWidth * 2f, titleHeight);
            y -= titleHeight + RunLineGap;
            Place(runLine.rectTransform, 0f, y, ButtonWidth * 2f, runHeight);
            y -= runHeight + ButtonsGap;
            float quitWidth = quits > 0 ? (ButtonWidth - (quits - 1) * ButtonGap) / quits : 0f;
            float quitX = -ButtonWidth / 2f + quitWidth / 2f;
            float quitY = y - stackHeight - QuitsGap;
            foreach (Entry entry in buttons)
            {
                if (!entry.Button || !entry.Button.gameObject.activeSelf) continue;
                RectTransform rect = (RectTransform)entry.Button.transform;
                if (entry.Quit)
                {
                    Place(rect, quitX, quitY, quitWidth, QuitHeight);
                    quitX += quitWidth + ButtonGap;
                }
                else
                {
                    Place(rect, 0f, y, ButtonWidth, ButtonHeight);
                    y -= ButtonHeight + ButtonGap;
                }
            }
        }

        private int CountActive()
        {
            int active = 0;
            foreach (Entry entry in buttons)
            {
                if (entry.Button && entry.Button.gameObject.activeSelf)
                {
                    active++;
                }
            }
            return active;
        }

        // The hovered button (the pointer's, or a gamepad's selection) gets the accent outline and a faint accent face,
        // and a quit's grey label turns white.
        private static void UpdateButton(Entry entry)
        {
            if (!entry.Button) return;
            bool hovered = entry.Button.hovering;
            if (hovered != entry.ShownHover)
            {
                entry.ShownHover = hovered;
                entry.Hover.enabled = hovered;
                entry.Rest.enabled = !hovered;
                if (entry.Face)
                {
                    entry.Face.color = hovered ? Palette.HoverFace : Palette.Panel;
                }
                if (entry.Label && entry.Quit)
                {
                    entry.Label.color = hovered ? Palette.Text : Palette.HeaderText;
                }
            }
            bool available = entry.Button.interactable;
            if (available != entry.ShownAvailable && entry.Label)
            {
                entry.ShownAvailable = available;
                entry.Label.alpha = available ? 1f : UnavailableAlpha;
            }
        }

        // The run info's time, stage and level, and difficulty, as the HUD shows them, so they agree with it on host and
        // client: the time and difficulty in bold, the difficulty in the accent.
        private void UpdateRunLine()
        {
            bool hasRun = run;
            // The HUD timer's digit-width tags come off: their cells, sized for its condensed font, spaced the run line's
            // Barlow digits unevenly. The digits get cells of the run line's own font instead, since the clock keeps
            // running behind the menu in a multiplayer run (the game pauses only a single-player one: PauseManager
            // opens the screen with NetworkServer.dontListen), and proportional digits would shift the line each second.
            TMP_FontAsset font = runLine.font;
            string time = hasRun && timer ? FixedDigits(TightTimerFormat.Strip(timer.text), font) : null;
            string stage = hasRun && run.StageAndLevel ? run.StageAndLevel.text : null;
            string difficulty = hasRun ? run.ShownDifficulty : null;
            if (hasRun == builtRun && shownRun != null && Same(time, builtTime) && Same(stage, builtStage) && Same(difficulty, builtDifficulty) &&
                font == builtFont) return;
            builtFont = font;
            builtRun = hasRun;
            builtTime = time;
            builtStage = stage;
            builtDifficulty = difficulty;
            shownRun = RunText(time, stage, difficulty);
            runLine.text = shownRun;
        }

        // Each run of digits in a cell as wide as the font's widest digit, bold, so the time holds its width as it counts.
        // Unchanged if the font lacks a digit (one from a fallback font): no width is known to give it.
        internal static string FixedDigits(string time, TMP_FontAsset font)
        {
            if (string.IsNullOrEmpty(time)) return time;
            float em = DigitCell(font);
            if (em <= 0f) return time;
            string open = "<mspace=" + em.ToString("0.###", CultureInfo.InvariantCulture) + "em>";
            return Digits.Replace(time, match => open + match.Value + DigitCellEnd);
        }

        // The widest digit's advance in ems of the font, with the extra TMP gives a bold glyph (boldSpacing, in
        // hundredths of an em). Cached per font: a read of its glyph table.
        internal static float DigitCell(TMP_FontAsset font)
        {
            if (!font) return 0f;
            if (DigitCells.TryGetValue(font, out float cached)) return cached;
            float widest = 0f;
            float pointSize = font.faceInfo.pointSize;
            for (char digit = '0'; digit <= '9' && pointSize > 0f; digit++)
            {
                if (!font.characterLookupTable.TryGetValue(digit, out TMP_Character character) || character.glyph == null)
                {
                    widest = 0f;
                    break;
                }
                widest = Mathf.Max(widest, character.glyph.metrics.horizontalAdvance);
            }
            float em = widest > 0f ? widest / pointSize * font.faceInfo.scale + font.boldSpacing * BoldSpacingUnit : 0f;
            DigitCells[font] = em;
            return em;
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, System.StringComparison.Ordinal);
        }

        private static string RunText(string time, string stage, string difficulty)
        {
            StringBuilder line = new StringBuilder();
            if (!string.IsNullOrEmpty(time))
            {
                line.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Palette.Text)).Append("><b>").Append(time).Append("</b></color>");
            }
            if (!string.IsNullOrEmpty(stage))
            {
                line.Append(line.Length > 0 ? Separator : "").Append(stage);
            }
            if (!string.IsNullOrEmpty(difficulty))
            {
                line.Append(line.Length > 0 ? Separator : "").Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Palette.Accent))
                    .Append("><b>").Append(difficulty).Append("</b></color>");
            }
            return line.ToString();
        }

        private TMP_Text AddText(string name, TMP_Text font, float size, Color color)
        {
            TextMeshProUGUI text = UiFactory.NewObject(name, options).gameObject.AddComponent<TextMeshProUGUI>();
            if (font)
            {
                text.font = font.font;
                text.fontSharedMaterial = font.fontSharedMaterial;
            }
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Top;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            recorder.Add(text.gameObject);
            return text;
        }

        private PixelOutline AddOutline(Transform button, Color color)
        {
            PixelOutline outline = PixelOutline.Add(button, "SevenUIPauseOutline", color, OutlineEdge);
            recorder.Add(outline.gameObject);
            return outline;
        }

        private void DisableImage(Transform holder)
        {
            recorder.Disable(holder ? holder.GetComponent<Image>() : null);
        }

        private static void Detach(TMP_Text text)
        {
            if (!text) return;
            text.transform.SetParent(null, false);
            text.gameObject.SetActive(false);
        }

        // Centered across at x from the panel's middle, its top y above the middle.
        private static void Place(RectTransform rect, float x, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, top);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void Describe(StringBuilder output)
        {
            output.AppendLine($"  pause menu styled: {(bool)styled} ({buttons.Count} buttons); original image enabled: mainPanel={OriginalMainPanelEnabled?.ToString() ?? "none"}, options={OriginalOptionsEnabled?.ToString() ?? "none"}");
        }
    }
}
