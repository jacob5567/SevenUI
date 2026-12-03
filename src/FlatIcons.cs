using UnityEngine;

namespace SevenUI
{
    // The scoreboard and sprint buttons' icons, drawn in code as flat white strokes to tint: a ranked list (three rows,
    // each with a square marker), a double chevron for sprint, and the same chevrons pointing down for descending,
    // which the sprint button shows while the player flies a remote-operated drone. Also the hairline arrow between the
    // old and new items of a transformation notification, the check and cross drawn inside a done or failed objective's
    // box, and the disc and rings of the equipment deck's pips and badge. Most are a union of square-capped strokes, so
    // the chevrons' corners come out mitred.
    internal static class FlatIcons
    {
        // Each icon is designed on a 30-unit grid, as on the design canvas, and drawn in the middle of a 36-unit
        // square: the game's button is 36 units, and the canvas leaves the icon a little room inside it. Drawn at 128
        // pixels with mipmaps, so it stays smooth at the button's 30 to 70 screen pixels.
        private const int TextureSize = 128;
        private const float Grid = 36f;
        private const float DesignOffset = 3f;
        private const float PixelsPerUnit = 100f;

        // The list's rows and markers, in the design's units, from the top left: (x, y, width, height).
        private static readonly Rect[] ListParts =
        {
            new Rect(10f, 7f, 16f, 2f),
            new Rect(10f, 14f, 16f, 2f),
            new Rect(10f, 21f, 12f, 2f),
            new Rect(4f, 6f, 4f, 4f),
            new Rect(4f, 13f, 4f, 4f),
            new Rect(4f, 20f, 4f, 4f),
        };

        // The chevrons' strokes, in the design's units, from the top left: from, to.
        private static readonly Vector2[] ChevronStrokes =
        {
            new Vector2(7f, 8f), new Vector2(14f, 15f),
            new Vector2(14f, 15f), new Vector2(7f, 22f),
            new Vector2(16f, 8f), new Vector2(23f, 15f),
            new Vector2(23f, 15f), new Vector2(16f, 22f),
        };
        // The sprint chevrons turned to point down.
        private static readonly Vector2[] DescendStrokes =
        {
            new Vector2(8f, 7f), new Vector2(15f, 14f),
            new Vector2(15f, 14f), new Vector2(22f, 7f),
            new Vector2(8f, 16f), new Vector2(15f, 23f),
            new Vector2(15f, 23f), new Vector2(22f, 16f),
        };
        // A long arrow pointing right: its shaft, then its head.
        private static readonly Vector2[] ArrowStrokes =
        {
            new Vector2(3f, 15f), new Vector2(26f, 15f),
            new Vector2(20f, 9f), new Vector2(26f, 15f),
            new Vector2(26f, 15f), new Vector2(20f, 21f),
        };
        // The disc and rings fill the whole texture, not the design's 30 units, so they size by the box they fill. A
        // ring's width is its share of the box: 2 of the deck badge's 34 pixels, 1 of a pip's 6.
        private const float EdgeInset = 0.5f;
        private const float BadgeRingWidth = Grid * 2f / 34f;
        private const float PipRingWidth = Grid / 6f;
        private const float ChevronHalfWidth = 1.25f;
        // A check and a cross filling an objective's box when the grid's 30 units span it (ObjectiveCheckbox), as on the
        // Phase H design doc's design H; their strokes are heavier, about the box's edge.
        private static readonly Vector2[] CheckStrokes =
        {
            new Vector2(7.9f, 15.5f), new Vector2(13.1f, 20.5f),
            new Vector2(13.1f, 20.5f), new Vector2(22.4f, 9.5f),
        };
        private static readonly Vector2[] CrossStrokes =
        {
            new Vector2(9.5f, 9.5f), new Vector2(20.5f, 20.5f),
            new Vector2(20.5f, 9.5f), new Vector2(9.5f, 20.5f),
        };
        private const float MarkHalfWidth = 2.4f;
        // The grid's share drawn as the design's 30 units: a mark's image is this much larger than the box it fills.
        public const float GridPerDesign = Grid / (Grid - 2f * DesignOffset);

        private static Sprite scoreboard;
        private static Sprite sprint;
        private static Sprite descend;
        private static Sprite arrow;
        private static Sprite disc;
        private static Sprite badgeRing;
        private static Sprite pipRing;
        private static Sprite check;
        private static Sprite cross;
        private static Sprite corner;
        public const string ScoreboardName = "SevenUIScoreboardIcon";
        public const string SprintName = "SevenUISprintIcon";
        public const string DescendName = "SevenUIDescendIcon";
        public const string ArrowName = "SevenUIArrowIcon";
        public const string DiscName = "SevenUIDiscIcon";
        public const string BadgeRingName = "SevenUIBadgeRingIcon";
        public const string PipRingName = "SevenUIPipRingIcon";
        public const string CheckName = "SevenUICheckIcon";
        public const string CrossName = "SevenUICrossIcon";
        public const string CornerName = "SevenUICornerIcon";

        public static Sprite Scoreboard
        {
            get
            {
                if (!scoreboard)
                {
                    scoreboard = Draw(ScoreboardName, ListDistance);
                }
                return scoreboard;
            }
        }

        public static Sprite Sprint
        {
            get
            {
                if (!sprint)
                {
                    sprint = Draw(SprintName, point => StrokesDistance(point, ChevronStrokes));
                }
                return sprint;
            }
        }

        public static Sprite Descend
        {
            get
            {
                if (!descend)
                {
                    descend = Draw(DescendName, point => StrokesDistance(point, DescendStrokes));
                }
                return descend;
            }
        }

        public static Sprite Arrow
        {
            get
            {
                if (!arrow)
                {
                    arrow = Draw(ArrowName, point => StrokesDistance(point, ArrowStrokes));
                }
                return arrow;
            }
        }

        // A filled circle across the whole sprite: a pip, and the shape that clips the badge's icon.
        public static Sprite Disc
        {
            get
            {
                if (!disc)
                {
                    disc = Draw(DiscName, point => CircleDistance(point, 0f));
                }
                return disc;
            }
        }

        // A thin ring across the whole sprite: the badge's outline and, filled radially, its cooldown.
        public static Sprite BadgeRing
        {
            get
            {
                if (!badgeRing)
                {
                    badgeRing = Draw(BadgeRingName, point => CircleDistance(point, BadgeRingWidth));
                }
                return badgeRing;
            }
        }

        // A ring a sixth as wide as its sprite: an outlined pip.
        public static Sprite PipRing
        {
            get
            {
                if (!pipRing)
                {
                    pipRing = Draw(PipRingName, point => CircleDistance(point, PipRingWidth));
                }
                return pipRing;
            }
        }

        public static Sprite Check
        {
            get
            {
                if (!check)
                {
                    check = Draw(CheckName, point => StrokesDistance(point, CheckStrokes, MarkHalfWidth));
                }
                return check;
            }
        }

        public static Sprite Cross
        {
            get
            {
                if (!cross)
                {
                    cross = Draw(CrossName, point => StrokesDistance(point, CrossStrokes, MarkHalfWidth));
                }
                return cross;
            }
        }

        // A right triangle filling the top-left half of its square: a mark for a slot's corner.
        public static Sprite Corner
        {
            get
            {
                if (!corner)
                {
                    corner = Draw(CornerName, point => (point.x + point.y + 2f * DesignOffset - Grid) / Mathf.Sqrt(2f));
                }
                return corner;
            }
        }

        private delegate float Shape(Vector2 point);

        // Each pixel's coverage from the shape's signed distance (negative inside), in design units from the top left.
        private static Sprite Draw(string name, Shape distance)
        {
            Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            float pixelsPerGrid = TextureSize / Grid;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    // Texture rows run bottom to top; the design's run top to bottom.
                    Vector2 point = new Vector2((x + 0.5f) / pixelsPerGrid - DesignOffset,
                        Grid - (y + 0.5f) / pixelsPerGrid - DesignOffset);
                    float alpha = Mathf.Clamp01(0.5f - distance(point) * pixelsPerGrid);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(true, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f),
                PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }

        // A disc, or with a width a ring of that width inside the same edge, filling the texture.
        private static float CircleDistance(Vector2 point, float width)
        {
            float radius = Grid / 2f - EdgeInset;
            float fromCenter = (point - new Vector2(Grid / 2f - DesignOffset, Grid / 2f - DesignOffset)).magnitude;
            return width <= 0f ? fromCenter - radius : Mathf.Abs(fromCenter - (radius - width / 2f)) - width / 2f;
        }

        private static float ListDistance(Vector2 point)
        {
            float nearest = float.MaxValue;
            foreach (Rect part in ListParts)
            {
                nearest = Mathf.Min(nearest, BoxDistance(point - part.center, part.size / 2f));
            }
            return nearest;
        }

        // Strokes given as pairs of points: from, to.
        private static float StrokesDistance(Vector2 point, Vector2[] strokes, float halfWidth = ChevronHalfWidth)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < strokes.Length; i += 2)
            {
                nearest = Mathf.Min(nearest, StrokeDistance(point, strokes[i], strokes[i + 1], halfWidth));
            }
            return nearest;
        }

        // A straight stroke with square caps: a box along the segment, reaching half its width past each end.
        private static float StrokeDistance(Vector2 point, Vector2 from, Vector2 to, float halfWidth)
        {
            Vector2 along = to - from;
            float length = along.magnitude;
            Vector2 direction = along / length;
            Vector2 local = point - (from + to) / 2f;
            Vector2 rotated = new Vector2(Vector2.Dot(local, direction),
                Vector2.Dot(local, new Vector2(-direction.y, direction.x)));
            return BoxDistance(rotated, new Vector2(length / 2f + halfWidth, halfWidth));
        }

        // The signed distance from a point to an axis-aligned box around the origin.
        private static float BoxDistance(Vector2 point, Vector2 halfSize)
        {
            Vector2 outside = new Vector2(Mathf.Abs(point.x) - halfSize.x, Mathf.Abs(point.y) - halfSize.y);
            Vector2 positive = Vector2.Max(outside, Vector2.zero);
            return positive.magnitude + Mathf.Min(Mathf.Max(outside.x, outside.y), 0f);
        }
    }
}
