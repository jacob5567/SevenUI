using System.Collections.Generic;
using System.Text;
using RoR2.UI;
using TMPro;
using UnityEngine;

namespace SevenUI
{
    // Draws the name over each ping, and its distance, in Barlow SemiBold with the chat's drop shadow instead of the game's
    // outlined font. They are world-space texts (PingIndicator.pingText and pingDistanceText) whose text and color the
    // game sets in RebuildPing and never their font, so each pooled ping's are swapped once, and put back when turned
    // off. Languages the game draws in Noto Sans keep it, as on the HUD. Static and shared by every HUD, like the pings.
    internal static class PingNameFont
    {
        private static readonly Dictionary<TMP_Text, (TMP_FontAsset font, Material material)> originals =
            new Dictionary<TMP_Text, (TMP_FontAsset, Material)>();
        private static readonly List<TMP_Text> dead = new List<TMP_Text>();
        private static int lastFrame = -1;

        public static int Count => originals.Count;

        // Called by each HUD's controller every frame; the work runs once a frame.
        public static void Update(bool enabled)
        {
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            if (!enabled)
            {
                RestoreAll();
                return;
            }
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (!ping) continue;
                Swap(ping.pingText);
                Swap(ping.pingDistanceText);
            }
            Prune();
        }

        private static void Swap(TMP_Text text)
        {
            if (!text || originals.ContainsKey(text)) return;
            TMP_FontAsset font = text.font;
            if (!font || !font.name.StartsWith(HudFontSwapper.GameFontPrefix)) return;
            Material template = text.fontSharedMaterial ? text.fontSharedMaterial : font.material;
            TMP_FontAsset barlow = FontLibrary.SemiBold(template);
            if (!barlow) return;
            originals[text] = (font, text.fontSharedMaterial);
            FontLibrary.AddFallback(barlow, font);
            text.font = barlow;
            // Setting the font resets the material to the font's own. The game's outline goes, for the chat's drop shadow.
            text.fontSharedMaterial = FontLibrary.DropShadow(FontLibrary.Plain(FontLibrary.Retarget(template, barlow)));
        }

        private static void RestoreAll()
        {
            if (originals.Count == 0) return;
            foreach (KeyValuePair<TMP_Text, (TMP_FontAsset font, Material material)> pair in originals)
            {
                if (!pair.Key) continue;
                pair.Key.font = pair.Value.font;
                pair.Key.fontSharedMaterial = pair.Value.material;
            }
            originals.Clear();
        }

        // Forgets texts the game has destroyed with their pings.
        private static void Prune()
        {
            foreach (TMP_Text text in originals.Keys)
            {
                if (!text) dead.Add(text);
            }
            foreach (TMP_Text text in dead)
            {
                originals.Remove(text);
            }
            dead.Clear();
        }

        public static void Describe(StringBuilder output)
        {
            output.AppendLine($"  ping names in Barlow: {originals.Count}");
        }
    }
}
