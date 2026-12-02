using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;
using static SevenUI.PickerUi;

namespace SevenUI
{
    // The scrolling grid the scrappers and the CHEF's dialog share: the game's scroll view of the option buttons, placed
    // by hand with a flat handle in the grid's right padding, and the game's hover and selection art on each button
    // giving way to the mod's outline.
    internal sealed class PickerScroll
    {
        private static readonly string[] ScrollbarNames = { "Scrollbar Vertical", "Scrollbar Horizontal" };
        // The vertical bar's width, in the grid's right padding.
        private const float ScrollbarWidth = 6f * PickerPanel.Canvas;
        private const string ScrollHandlePath = "Sliding Area/Handle";
        // The game's hover and selection art on each button: its outlines, and the Drone Scrapper's yellow square and
        // flash (HGButton.hoverHighlightGameObject, turned on every frame while hovered).
        private const string HoverHighlightName = "HoverHighlight";
        internal static readonly string[] SelectionParts =
        {
            PickerPanel.BaseOutlineName, PickerPanel.HoverOutlineName, HoverHighlightName,
            HoverHighlightName + "/ButtonFlashPanel", HoverHighlightName + "/Highlight",
        };
        // The game's own count of the stack on each button, which the slot's count already shows.
        internal const string QuantityName = "Quantity";

        private RectTransform verticalBar;
        private bool placed;

        // The scroll bars, shown only when the options run past the scroll view, as a flat handle without a track. The
        // grid scrolls only up and down. The game's scroll view narrows its viewport to make room for the vertical bar
        // (ScrollbarVisibility.AutoHideAndExpandViewport), which cut off the last column and brought up the horizontal
        // bar; the bar sits in the grid's right padding instead, and the viewport keeps the grid's width.
        public void StyleScrollbars(StyleRecorder recorder, Transform scrollView)
        {
            if (!scrollView) return;
            ScrollRect scroll = scrollView.GetComponent<ScrollRect>();
            if (scroll)
            {
                bool horizontal = scroll.horizontal;
                Scrollbar horizontalBar = scroll.horizontalScrollbar;
                ScrollRect.ScrollbarVisibility verticalVisibility = scroll.verticalScrollbarVisibility;
                recorder.OnRestore(() =>
                {
                    if (scroll)
                    {
                        scroll.horizontal = horizontal;
                        scroll.horizontalScrollbar = horizontalBar;
                        scroll.verticalScrollbarVisibility = verticalVisibility;
                    }
                });
                scroll.horizontal = false;
                scroll.horizontalScrollbar = null;
                if (horizontalBar)
                {
                    recorder.SetActive(horizontalBar.gameObject, false);
                }
                if (verticalVisibility == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport)
                {
                    scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                }
                verticalBar = scroll.verticalScrollbar ? (RectTransform)scroll.verticalScrollbar.transform : null;
                if (verticalBar)
                {
                    recorder.RecordRect(verticalBar);
                }
            }
            foreach (string name in ScrollbarNames)
            {
                Transform bar = scrollView.Find(name);
                if (!bar) continue;
                recorder.Disable(bar.GetComponent<Image>());
                Transform handle = bar.Find(ScrollHandlePath);
                Image image = handle ? handle.GetComponent<Image>() : null;
                if (!image) continue;
                recorder.Record(image);
                image.sprite = null;
                image.type = Image.Type.Simple;
                image.color = Palette.Divider;
            }
        }

        // Puts the scroll view at x, y from its parent's top left, this wide and tall, with the buttons' container, as
        // tall as the buttons, scrolling in it. When the buttons sit straight in the content root (no scroll view of
        // their own), their viewport is placed instead; null when the scroll view is the content's own child.
        public void Place(RectTransform buttons, Transform contentRoot, float x, float y, float width, float height, float contentHeight)
        {
            RectTransform viewport = (RectTransform)buttons.parent;
            RectTransform scrollView = (RectTransform)viewport.parent;
            if (scrollView != contentRoot)
            {
                TopLeft(scrollView, x, y, width, height);
                PickerPanel.Stretch(viewport);
                viewport.pivot = new Vector2(0f, 1f);
                if (verticalBar)
                {
                    // Just outside the scroll view's right edge, centered in the padding, as tall as the scroll view.
                    verticalBar.anchorMin = new Vector2(1f, 0f);
                    verticalBar.anchorMax = Vector2.one;
                    verticalBar.pivot = new Vector2(0f, 0.5f);
                    verticalBar.sizeDelta = new Vector2(ScrollbarWidth, 0f);
                    verticalBar.anchoredPosition = new Vector2((PickerPanel.PaddingX - ScrollbarWidth) / 2f, 0f);
                }
            }
            else
            {
                TopLeft(viewport, x, y, width, height);
            }
            // The grid starts at its top. After that the scroll view owns how far down it is: the panel is laid out again
            // as options are hovered, and putting it back at the top each time undid every scroll.
            if (!placed)
            {
                placed = true;
                buttons.anchoredPosition = Vector2.zero;
            }
            else
            {
                buttons.anchoredPosition = new Vector2(0f, buttons.anchoredPosition.y);
            }
            buttons.sizeDelta = new Vector2(width, Mathf.Max(height, contentHeight));
        }

        // The game's outlines, yellow square and flash on the hovered and selected button give way to the mod's outline,
        // and the game's own stack count to the slot's. The icon and the Drone Scrapper's "carrying items" mark on it
        // (Icon/ItemIndicator) stay. The buttons swap their face's sprite for the game's framed square while hovered or
        // selected (Selectable.Transition.SpriteSwap), which would cover the flat slot; with no transition the face keeps
        // its flat color. Put back, the transition shows the button's state again.
        public static void HideSelection(StyleRecorder recorder, MPButton button)
        {
            Selectable.Transition transition = button.transition;
            recorder.OnRestore(() =>
            {
                if (button)
                {
                    button.transition = transition;
                }
            });
            button.transition = Selectable.Transition.None;
            if (button.image)
            {
                button.image.overrideSprite = null;
            }
            HGButton hg = button as HGButton;
            if (hg)
            {
                Image onHover = hg.imageOnHover;
                bool showOnHover = hg.showImageOnHover;
                GameObject highlight = hg.hoverHighlightGameObject;
                recorder.OnRestore(() =>
                {
                    if (hg)
                    {
                        hg.imageOnHover = onHover;
                        hg.showImageOnHover = showOnHover;
                        hg.hoverHighlightGameObject = highlight;
                    }
                });
                hg.imageOnHover = null;
                hg.showImageOnHover = false;
                hg.hoverHighlightGameObject = null;
            }
            foreach (string path in SelectionParts)
            {
                Transform part = button.transform.Find(path);
                if (!part) continue;
                recorder.Disable(part.GetComponent<Image>());
                if (part.name == HoverHighlightName)
                {
                    recorder.SetActive(part.gameObject, false);
                }
            }
            Transform quantity = button.transform.Find(QuantityName);
            if (quantity)
            {
                recorder.SetActive(quantity.gameObject, false);
            }
        }
    }
}
