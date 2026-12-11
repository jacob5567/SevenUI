using System.Collections.Generic;
using UnityEngine;

namespace SevenUI
{
    // Repaints the colored rim the game paints into item, equipment and drone icons in SevenUI's shade of their tier
    // (design A, Jacob's pick, 2026-12-10: the rim keeps its light and dark and takes the shade's hue). No material or
    // game color controls the rim: it is part of each icon's picture, a band about 2 px wide around the art's outline,
    // then a nearly clear gap, then the art. The rim is found as the pixels within RimDepth of the icon's outside (the
    // clear area reached from the border), kept only where a clear gap sits inside it; an icon without that gap (buffs,
    // orbs, some modded art) has no rim and is left alone. Each icon is recolored once per shade, on the CPU, from a
    // readable copy (the game's textures aren't readable), and cached for the session.
    internal static class IconRims
    {
        // Sizes at the game's 128 px icons; scaled for larger ones.
        private const int ReferenceSize = 128;
        private const float RimDepth = 3f;
        private const float GapDepth = 5f;
        private const byte SolidAlpha = 96;
        private const byte RimAlpha = 8;
        private const int MinRimPixels = 50;
        // A rim is separated from the art by a gap that is mostly clear; in an icon without one, the pixels just inside
        // the outermost band are solid art.
        private const float MaxGapSolidShare = 0.4f;
        private const float BrightPercentile = 0.9f;
        private const float MaxBrightening = 1.15f;
        private const float Diagonal = 1.41421356f;

        private readonly struct Key
        {
            public readonly int Texture;
            public readonly Color32 Shade;

            public Key(Texture texture, Color shade)
            {
                Texture = texture.GetInstanceID();
                Shade = shade;
            }
        }

        private sealed class KeyComparer : IEqualityComparer<Key>
        {
            public bool Equals(Key a, Key b) => a.Texture == b.Texture && a.Shade.r == b.Shade.r && a.Shade.g == b.Shade.g &&
                                                a.Shade.b == b.Shade.b;

            public int GetHashCode(Key key) => key.Texture * 31 + (key.Shade.r << 16 | key.Shade.g << 8 | key.Shade.b);
        }

        // Null for an icon with no rim, kept so it isn't searched again.
        private static readonly Dictionary<Key, Texture2D> Made = new Dictionary<Key, Texture2D>(new KeyComparer());
        private static readonly HashSet<Texture> Ours = new HashSet<Texture>();
        private static readonly Dictionary<Texture2D, Sprite> Sprites = new Dictionary<Texture2D, Sprite>();

        public static int Count => Ours.Count;

        // A texture SevenUI made, so a caller can tell its own swap from the game's next picture.
        public static bool IsOurs(Texture texture) => texture && Ours.Contains(texture);

        // The icon with its rim in the shade, or null when it has no rim (then the game's icon stays).
        public static Texture2D Recolored(Texture source, Color shade)
        {
            if (!source || Ours.Contains(source)) return null;
            Key key = new Key(source, shade);
            if (Made.TryGetValue(key, out Texture2D made)) return made;
            made = Make(source, shade);
            Made[key] = made;
            if (made) Ours.Add(made);
            return made;
        }

        // The same as a sprite, for icons drawn by an Image; the sprite covers the whole texture as the game's do.
        public static Sprite RecoloredSprite(Sprite source, Color shade)
        {
            if (!source || !source.texture || source.packed) return null;
            Texture2D texture = Recolored(source.texture, shade);
            if (!texture) return null;
            if (Sprites.TryGetValue(texture, out Sprite sprite) && sprite) return sprite;
            Rect rect = source.textureRect;
            sprite = Sprite.Create(texture, rect, new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
            sprite.name = source.name + "_SevenUIRim";
            Sprites[texture] = sprite;
            return sprite;
        }

        private static Texture2D Make(Texture source, Color shade)
        {
            int width = source.width;
            int height = source.height;
            Color32[] pixels = Read(source);
            if (pixels == null) return null;
            float scale = Mathf.Max(width, height) / (float)ReferenceSize;
            float[] depth = DepthFromOutside(pixels, width, height);
            List<int> rim = new List<int>();
            int gap = 0;
            int gapSolid = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                float d = depth[i];
                if (d <= 0f) continue;
                if (d <= RimDepth * scale)
                {
                    if (pixels[i].a > RimAlpha) rim.Add(i);
                }
                else if (d <= GapDepth * scale)
                {
                    gap++;
                    if (pixels[i].a > 127) gapSolid++;
                }
            }
            if (rim.Count < MinRimPixels || gap == 0 || gapSolid > MaxGapSolidShare * gap) return null;

            float[] brightness = new float[rim.Count];
            for (int i = 0; i < rim.Count; i++)
            {
                Color32 p = pixels[rim[i]];
                brightness[i] = Mathf.Max(p.r, Mathf.Max(p.g, p.b)) / 255f;
            }
            float[] sorted = (float[])brightness.Clone();
            System.Array.Sort(sorted);
            float bright = Mathf.Max(sorted[Mathf.Min(sorted.Length - 1, (int)(sorted.Length * BrightPercentile))], 0.001f);
            for (int i = 0; i < rim.Count; i++)
            {
                float k = Mathf.Clamp(brightness[i] / bright, 0f, MaxBrightening);
                Color32 p = pixels[rim[i]];
                pixels[rim[i]] = new Color32(ToByte(shade.r * k), ToByte(shade.g * k), ToByte(shade.b * k), p.a);
            }

            Texture2D made = new Texture2D(width, height, TextureFormat.RGBA32, false);
            made.name = source.name + "_SevenUIRim";
            made.wrapMode = TextureWrapMode.Clamp;
            made.filterMode = source.filterMode;
            made.SetPixels32(pixels);
            made.Apply(false, false);
            return made;
        }

        private static byte ToByte(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);

        // The texture's pixels, drawn into a temporary render target and read back.
        private static Color32[] Read(Texture source)
        {
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                Color32[] pixels = copy.GetPixels32();
                Object.Destroy(copy);
                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        // How far each pixel lies inside the art, in pixels from the nearest clear pixel that the border reaches (0 for
        // those outside). A clear hole inside the art doesn't count as outside.
        private static float[] DepthFromOutside(Color32[] pixels, int width, int height)
        {
            int count = pixels.Length;
            float[] depth = new float[count];
            bool[] outside = new bool[count];
            Queue<int> open = new Queue<int>();
            for (int x = 0; x < width; x++)
            {
                Seed(x, 0);
                Seed(x, height - 1);
            }
            for (int y = 0; y < height; y++)
            {
                Seed(0, y);
                Seed(width - 1, y);
            }
            while (open.Count > 0)
            {
                int i = open.Dequeue();
                int x = i % width;
                int y = i / width;
                Fill(x - 1, y);
                Fill(x + 1, y);
                Fill(x, y - 1);
                Fill(x, y + 1);
            }

            // Distance to the nearest outside pixel by a two-pass chamfer transform (steps of 1 and the diagonal's root of
            // 2), close enough to the true distance for a band a few pixels deep.
            for (int i = 0; i < count; i++)
            {
                depth[i] = outside[i] ? 0f : float.MaxValue;
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    float d = depth[i];
                    if (x > 0) d = Mathf.Min(d, depth[i - 1] + 1f);
                    if (y > 0)
                    {
                        d = Mathf.Min(d, depth[i - width] + 1f);
                        if (x > 0) d = Mathf.Min(d, depth[i - width - 1] + Diagonal);
                        if (x < width - 1) d = Mathf.Min(d, depth[i - width + 1] + Diagonal);
                    }
                    depth[i] = d;
                }
            }
            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = width - 1; x >= 0; x--)
                {
                    int i = y * width + x;
                    float d = depth[i];
                    if (x < width - 1) d = Mathf.Min(d, depth[i + 1] + 1f);
                    if (y < height - 1)
                    {
                        d = Mathf.Min(d, depth[i + width] + 1f);
                        if (x < width - 1) d = Mathf.Min(d, depth[i + width + 1] + Diagonal);
                        if (x > 0) d = Mathf.Min(d, depth[i + width - 1] + Diagonal);
                    }
                    depth[i] = d;
                }
            }
            return depth;

            void Seed(int x, int y)
            {
                int i = y * width + x;
                if (outside[i] || pixels[i].a > SolidAlpha) return;
                outside[i] = true;
                open.Enqueue(i);
            }

            void Fill(int x, int y)
            {
                if (x < 0 || y < 0 || x >= width || y >= height) return;
                Seed(x, y);
            }
        }
    }
}
