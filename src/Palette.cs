using UnityEngine;

namespace SevenUI
{
    // The colors of the design canvas, shared by every restyled part of the HUD.
    internal static class Palette
    {
        // Panels are flat 45% black, with a 6% white strip behind their header.
        public static readonly Color Panel = new Color(0f, 0f, 0f, 0.45f);
        public static readonly Color HeaderStrip = new Color(1f, 1f, 1f, 0.06f);
        // The countdowns' panel, darker so its text reads over the moon's white sky after Mithrix (the game blends in
        // linear light, so 45% black turns light grey there).
        public static readonly Color CountdownPanel = new Color(0f, 0f, 0f, 0.75f);
        // The soft shadow under text that may sit over something bright (FontLibrary.SoftShadow).
        public static readonly Color TextShadow = new Color(0.02f, 0.03f, 0.05f, 0.85f);
        // #a9aebb, for header strip text and secondary labels.
        public static readonly Color HeaderText = new Color(0.663f, 0.682f, 0.733f, 1f);
        // #8b90a0, for fainter header text, such as the stats panel's source.
        public static readonly Color HeaderSubtle = new Color(0.545f, 0.565f, 0.627f, 1f);
        // #e7e9f0, for primary text such as the timer.
        public static readonly Color Text = new Color(0.906f, 0.914f, 0.941f, 1f);
        // #b8c4ff, the accent, for bar fills.
        public static readonly Color Accent = new Color(0.722f, 0.769f, 1f, 1f);
        // #e8a25a, the equipment tier's orange, for the equipment slot's ready outline.
        public static readonly Color Equipment = new Color(0.910f, 0.635f, 0.353f, 1f);
        // rgba(10,12,16,0.72), the cover over a skill that is recharging.
        public static readonly Color CooldownCover = new Color(0.039f, 0.047f, 0.063f, 0.72f);
        // #d9645a and #6a3a3a, the boss bar's health and the health it just lost.
        public static readonly Color BossHealth = new Color(0.851f, 0.392f, 0.353f, 1f);
        public static readonly Color BossHealthLost = new Color(0.416f, 0.227f, 0.227f, 1f);
        // A boss's health just healed, until the trail catches up: the boss red, lighter.
        public static readonly Color BossHealthHealing = new Color(0.937f, 0.659f, 0.635f, 1f);
        // The scoreboard and the chat's input sit on a darker panel, since they cover the game.
        public static readonly Color ScoreboardPanel = new Color(0f, 0f, 0f, 0.62f);
        // An outlined button's faint face, such as a picker's cancel button: the stage shows through it.
        public static readonly Color GhostButton = new Color(0f, 0f, 0f, 0.35f);
        // rgba(184,196,255,0.08), the face of a hovered pause menu button.
        public static readonly Color HoverFace = new Color(0.722f, 0.769f, 1f, 0.08f);
        // rgba(184,196,255,0.06) and #3b4150, the viewer's own row on the scoreboard and the lines between rows.
        public static readonly Color ScoreboardOwnRow = new Color(0.722f, 0.769f, 1f, 0.06f);
        public static readonly Color RowDivider = new Color(0.231f, 0.255f, 0.314f, 1f);
        // rgba(184,196,255,0.2) and #9aa6e0, the collapsed scoreboard's tab (ScoreboardTabShape) and its outline.
        public static readonly Color ScoreboardTab = new Color(0.722f, 0.769f, 1f, 0.2f);
        public static readonly Color ScoreboardTabLine = new Color(0.604f, 0.651f, 0.878f, 1f);
        // The scoreboard's count of items per tier: #7fd07f, #e06a5f, #e3d35a, #7aa8ff and #c07ad8 for uncommon,
        // legendary, boss, lunar and void items; common ones in Text.
        public static readonly Color CountUncommon = new Color(0.498f, 0.816f, 0.498f, 1f);
        public static readonly Color CountLegendary = new Color(0.878f, 0.416f, 0.373f, 1f);
        public static readonly Color CountBoss = new Color(0.890f, 0.827f, 0.353f, 1f);
        public static readonly Color CountLunar = new Color(0.478f, 0.659f, 1f, 1f);
        public static readonly Color CountVoid = new Color(0.753f, 0.478f, 0.847f, 1f);
        // Hallowed Concepts' tiers, softened the same way: #a38af0 for hallowed items (the game's Cursed tier, #9368f9),
        // #c4e25c for hexes (#d0f820), and #62aaec for pages and key items (#2387ff), a little greener than lunar blue.
        public static readonly Color CountHallowed = new Color(0.639f, 0.541f, 0.941f, 1f);
        public static readonly Color CountHex = new Color(0.769f, 0.886f, 0.361f, 1f);
        public static readonly Color CountKey = new Color(0.384f, 0.667f, 0.925f, 1f);
        // #89e331, a Winnowing trial's lime as its icon draws it, greener than the game's #d0ff00 for trials.
        public static readonly Color Trial = new Color(0.537f, 0.890f, 0.192f, 1f);
        // Karma, a lunar mechanic, in the lunar items' blue, apart from the run info's accent.
        public static readonly Color Karma = CountLunar;
        // A done objective's box and check, and a failed one's box and cross: the boss tier's yellow and the legendary
        // tier's red, softer than the game's pure yellow and red. A finished objective's text dims to HeaderSubtle.
        public static readonly Color ObjectiveDone = CountBoss;
        public static readonly Color ObjectiveFailed = CountLegendary;
        // Pickup notifications sit on a slightly darker panel, since they appear over the middle of the screen.
        public static readonly Color NotificationPanel = new Color(0f, 0f, 0f, 0.55f);
        // #2c303a, the slot behind an item icon.
        public static readonly Color ItemSlot = new Color(0.173f, 0.188f, 0.227f, 1f);
        // #1a1c22 and 8% white, a prompt key's lower lip and the light along its top edge, on an ItemSlot face.
        public static readonly Color KeyLip = new Color(0.102f, 0.110f, 0.133f, 1f);
        public static readonly Color KeyHighlight = new Color(1f, 1f, 1f, 0.08f);
        // #3a3f4c, the empty part of a bar.
        public static readonly Color Trough = new Color(0.227f, 0.247f, 0.298f, 1f);
        // #e9d27a and #8fd0e8, the money and lunar coin amounts in the top left.
        public static readonly Color Money = new Color(0.914f, 0.824f, 0.478f, 1f);
        public static readonly Color LunarCoin = new Color(0.561f, 0.816f, 0.910f, 1f);
        // #7fd07f, #e06a5f and #e9d27a, the strip under a buff, a debuff and a cooldown.
        public static readonly Color Buff = new Color(0.498f, 0.816f, 0.498f, 1f);
        public static readonly Color Debuff = new Color(0.878f, 0.416f, 0.373f, 1f);
        public static readonly Color BuffCooldown = new Color(0.914f, 0.824f, 0.478f, 1f);
        // #6fbf73, #5fa3e0 and #e0605a, the health bar's health, its shield, and its health once it is low (under 25%),
        // when the health numbers turn #f0a29c.
        public static readonly Color Health = new Color(0.435f, 0.749f, 0.451f, 1f);
        public static readonly Color Shield = new Color(0.373f, 0.639f, 0.878f, 1f);
        // #ff39c7, the game's color for the shield of a body with void shields (Plasma Shrimp).
        public static readonly Color VoidShield = new Color(1f, 0.224f, 0.780f, 1f);
        public static readonly Color LowHealth = new Color(0.878f, 0.376f, 0.353f, 1f);
        public static readonly Color LowHealthText = new Color(0.941f, 0.635f, 0.612f, 1f);
        // #2a2d36 and #1c1e25, the stripes over maximum health a curse has taken away.
        public static readonly Color CurseStripe = new Color(0.165f, 0.176f, 0.212f, 1f);
        public static readonly Color CurseGap = new Color(0.110f, 0.118f, 0.145f, 1f);
        // #6fbf73 and #57a05b, the stripes over the health one-shot protection covers: the health's green and one a little
        // darker, so the band shows without standing out.
        public static readonly Color ProtectionStripe = new Color(0.435f, 0.749f, 0.451f, 1f);
        public static readonly Color ProtectionGap = new Color(0.341f, 0.627f, 0.357f, 1f);
        // #8fd18f, the health regeneration beside the health numbers.
        public static readonly Color Regen = new Color(0.561f, 0.820f, 0.561f, 1f);
        // #c3c7d3, LookingGlass's buff timers under the buffs.
        public static readonly Color BuffTimer = new Color(0.765f, 0.780f, 0.827f, 1f);
        // #343846, thin dividers, such as the one between the skills and the equipment.
        public static readonly Color Divider = new Color(0.204f, 0.220f, 0.275f, 1f);
        // #e9d27a, the barrier, a strip along the top of the health bar.
        public static readonly Color Barrier = new Color(0.914f, 0.824f, 0.478f, 1f);
        // #e7e9f0, the line that marks where a frozen enemy is executed, as bright as the text.
        public static readonly Color ExecuteMark = Text;
        // rgba(8,9,12,0.92), the item tooltip's panel, with a header band of 8% #e7e9f0 over it and its text #c3c7d3.
        public static readonly Color TooltipPanel = new Color(0.031f, 0.035f, 0.047f, 0.92f);
        public static readonly Color TooltipHeader = new Color(0.906f, 0.914f, 0.941f, 0.08f);
        public static readonly Color TooltipBody = new Color(0.765f, 0.780f, 0.827f, 1f);
        // #1b1e25, the CHEF dialog's recipe cards (L1 design E), between the panel and the item slot.
        public static readonly Color RecipeCard = new Color(0.106f, 0.118f, 0.145f, 1f);
        // The scrappers' exchange strip across the panel's bottom (J2 design E): darker than the panel it sits on.
        public static readonly Color ExchangeStrip = new Color(0f, 0f, 0f, 0.45f);
        // The dialogs' band across the screen (J1 design E): near-black, a little see-through.
        public static readonly Color DialogBand = new Color(0.020f, 0.024f, 0.031f, 0.88f);
    }
}
