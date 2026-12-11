using BepInEx.Configuration;
using UnityEngine;

namespace SevenUI
{
    // All config entries, bound from the plugin's config file.
    internal sealed class PluginConfig
    {
        public readonly ConfigEntry<bool> BarlowFont;
        public readonly ConfigEntry<bool> MonospaceDamageNumbers;
        public readonly ConfigEntry<bool> BarlowPingNames;
        public readonly ConfigEntry<bool> BarlowCosts;
        public readonly ConfigEntry<bool> FlatPanels;
        public readonly ConfigEntry<bool> TightMargins;
        public readonly ConfigEntry<bool> ScoreboardBesideRunInfo;
        public readonly ConfigEntry<bool> EquipmentDeck;
        public readonly ConfigEntry<bool> RestyleItemPickers;
        public readonly ConfigEntry<bool> CompactAllyCards;
        public readonly ConfigEntry<bool> GroupAllyCards;
        public readonly ConfigEntry<bool> LevelHud;
        public readonly ConfigEntry<bool> ScoreboardDetailPanel;
        public readonly ConfigEntry<bool> ScoreboardTabs;
        public readonly ConfigEntry<bool> ScoreboardAllies;
        public readonly ConfigEntry<bool> RestylePauseMenu;
        public readonly ConfigEntry<bool> RestyleTooltips;
        public readonly ConfigEntry<bool> TimerHundredths;
        public readonly ConfigEntry<bool> ShowHealthRegen;
        public readonly ConfigEntry<bool> DrifterBagPanel;
        public readonly ConfigEntry<bool> DrifterBagIcons;
        public readonly ConfigEntry<bool> PingIcons;
        public readonly ConfigEntry<bool> RadarGameKinds;
        public readonly ConfigEntry<bool> InspectIcons;
        public readonly ConfigEntry<bool> GroundPingPin;
        public readonly ConfigEntry<bool> EnemyPingReticle;
        public readonly ConfigEntry<bool> EdgeArrows;
        public readonly ConfigEntry<bool> DeadAllyMark;
        public readonly ConfigEntry<bool> DroneUpgradeMark;
        public readonly ConfigEntry<bool> OperatorQueue;
        public readonly ConfigEntry<bool> IconRimShades;
        public readonly ConfigEntry<bool> WorldItemOutlines;

        public readonly ConfigEntry<bool> DebugLogging;
        public readonly ConfigEntry<KeyboardShortcut> DumpKey;

        public PluginConfig(ConfigFile config)
        {
            BarlowFont = config.Bind("Text", "BarlowFont", true,
                "Draw HUD text in Barlow instead of the game's font. Languages the game draws in Noto Sans keep it.");
            MonospaceDamageNumbers = config.Bind("Text", "MonospaceDamageNumbers", true,
                "Draw the floating damage numbers in JetBrains Mono, a monospace font, instead of the game's pixel digits.");
            BarlowPingNames = config.Bind("Text", "BarlowPingNames", true,
                "Draw the player's name and the distance over each ping in Barlow with a drop shadow, as in the chat, instead of the " +
                "game's outlined font. Languages the game draws in Noto Sans keep it.");
            BarlowCosts = config.Bind("Text", "BarlowCosts", true,
                "Draw the cost floating over chests, shrines and other paid objects in Barlow Condensed Bold instead of " +
                "the game's font, flat with a hard drop shadow in place of the game's glow, and with SevenUI's lunar coin. Its " +
                "color stays the game's.");
            FlatPanels = config.Bind("Panels", "FlatPanels", true,
                "Draw the HUD flat: facing the screen squarely instead of leaning in, with flat translucent panels, flat " +
                "bars and slots, and the health numbers as text. Off brings back the game's look.");
            TightMargins = config.Bind("Panels", "TightMargins", true,
                "Draw the HUD's corners near the screen's edges, as on SevenUI's design: 2.6% of the screen's height " +
                "in (2.2% at the top), and the ally cards 2.6% in and 28% down. Off keeps the game's margins, 5% of the screen. Only with FlatPanels on.");
            ScoreboardBesideRunInfo = config.Bind("Panels", "ScoreboardBesideRunInfo", true,
                "Place the scoreboard as on SevenUI's design: near the top of the screen, centered between its left edge " +
                "and the run info. Off centers it on the screen, where the game puts it. Only with FlatPanels on.");
            EquipmentDeck = config.Bind("Panels", "EquipmentDeck", true,
                "Show the equipment you can switch to inside the equipment slot with a Functional Coupler: a pip for " +
                "each equipment, your swap keys and the next equipment in a small round badge. Off shows only the slot. " +
                "Only with FlatPanels on.");
            RestyleItemPickers = config.Bind("Panels", "RestyleItemPickers", true,
                "Restyle the panels where you pick an item, such as Command and Void Potentials. Off keeps the game's look for " +
                "them. Only with FlatPanels on.");
            CompactAllyCards = config.Bind("Panels", "CompactAllyCards", true,
                "Shrink the ally cards to compact rows and fold the ones that don't fit into \"+N more\" above the chat. Off keeps " +
                "the cards at full size and never folds them. Only with FlatPanels on.");
            GroupAllyCards = config.Bind("Panels", "GroupAllyCards", true,
                "Group allies of one kind into a single card with a count and a health segment each. Off shows one card per " +
                "ally, as the game has it, with its own name and health bar. Only with FlatPanels on.");
            LevelHud = config.Bind("Panels", "LevelHud", true,
                "Keeps the game's inward lean of the HUD's corners, with everything else flat. Only with FlatPanels on.");
            ScoreboardDetailPanel = config.Bind("Panels", "ScoreboardDetailPanel", true,
                "Describes the item, equipment or key item you point at in the scoreboard in a panel docked at the board's right, " +
                "which widens the board. Off shows the game's tooltip over the pointed-at item instead. Only with FlatPanels on.");
            ScoreboardTabs = config.Bind("Panels", "ScoreboardTabs", true,
                "Collapses the scoreboard's rows to tabs when the items would not fit at a readable size. Off keeps every row " +
                "and shrinks the items to fit. Only with FlatPanels on.");
            ScoreboardAllies = config.Bind("Panels", "ScoreboardAllies", true,
                "Shows each player's drones and other allies on the scoreboard: a summary under the player's name, which opens " +
                "their allies in a panel under the board when clicked. Off shows none. Only with FlatPanels on.");
            RestylePauseMenu = config.Bind("Panels", "RestylePauseMenu", true,
                "Restyle the pause menu with a title, the run's line and outlined buttons. Off keeps the game's look for it. " +
                "Only with FlatPanels on.");
            RestyleTooltips = config.Bind("Panels", "RestyleTooltips", true,
                "Restyle the tooltips of items, equipment and skills in the HUD. Off keeps the game's look for them. " +
                "Only with FlatPanels on.");
            TimerHundredths = config.Bind("Panels", "TimerHundredths", false,
                "On shows the run timer's hundredths of a second, which the restyled run info removes. " +
                "Only with FlatPanels on.");
            ShowHealthRegen = config.Bind("Panels", "ShowHealthRegen", true,
                "Off hides the health regeneration text, such as +12.4/s, beside the health numbers. " +
                "The game's HUD has no such text. Only with FlatPanels on.");

            DrifterBagPanel = config.Bind("Panels", "DrifterBagPanel", true,
                "Show what Drifter carries as a panel above the skills: its icon, name and weight, and how many smacks it " +
                "can still take (its health for a creature). Off keeps the game's display. Only with FlatPanels on.");
            DrifterBagIcons = config.Bind("Icons", "DrifterBagIcons", true,
                "Show SevenUI's icon for what Drifter carries (a chest, a shrine, a drone...) on the bag display, one per " +
                "kind of object. Off shows the game's shared icons. Creatures keep their portraits. Only with FlatPanels on.");
            PingIcons = config.Bind("Icons", "PingIcons", true,
                "Show SevenUI's icon for an object on its ping and on the Radar Scanner's markers, one per kind of object, and on the " +
                "teleporter's marker. " +
                "Off shows the game's shared icons. Only with FlatPanels on.");
            RadarGameKinds = config.Bind("Icons", "RadarGameKinds", false,
                "On, the Radar Scanner's markers show no more than the game's own: one icon for every shrine, one for drones " +
                "and turrets, the chest for every purchase, and the question mark for the rest (such as the newt altar). " +
                "Off shows each object's own icon. Pings keep their own icons. Only with PingIcons on.");
            InspectIcons = config.Bind("Icons", "InspectIcons", true,
                "Show SevenUI's icon for an object (a chest, a shrine...) on the inspect panel under the scoreboard when Tab is " +
                "pressed beside it. Off shows the game's picture. Items, equipment and drones keep theirs. Only with FlatPanels on.");
            GroundPingPin = config.Bind("Icons", "GroundPingPin", true,
                "Show a map pin on a ping of the ground (\"wants to move here\") in place of the game's running figure. " +
                "Off shows the game's. Only with PingIcons on.");
            EnemyPingReticle = config.Bind("Icons", "EnemyPingReticle", true,
                "Show a lock-on reticle on a ping of an enemy (\"wants to attack\") in place of the game's crossed swords, in " +
                "the ping's red. Off shows the game's. Only with PingIcons on.");
            EdgeArrows = config.Bind("Icons", "EdgeArrows", true,
                "Show SevenUI's arrow at the screen's edge pointing to bosses, allies, pings, the Radar Scanner's markers, " +
                "the teleporter and others, in each one's own color. Off shows the game's chevrons. Only with FlatPanels on.");
            DeadAllyMark = config.Bind("Icons", "DeadAllyMark", true,
                "Show SevenUI's red X over a dead ally's portrait on the ally cards. Off shows the game's. " +
                "Only with FlatPanels on.");
            DroneUpgradeMark = config.Bind("Icons", "DroneUpgradeMark", true,
                "Show SevenUI's arrow on the ally card of a drone with an upgrade (Drone Upgrade Station, Spare Drone " +
                "Parts, Box of Dynamite). Off shows the game's. Only with FlatPanels on.");
            OperatorQueue = config.Bind("Icons", "OperatorQueue", true,
                "Show Operator's queue of drones 25% larger, in SevenUI's colors, with SevenUI's icon for each drone's " +
                "kind (combat, healing, utility). Off shows the game's. Only with FlatPanels on.");

            IconRimShades = config.Bind("Icons", "IconRimShades", true,
                "Repaint the colored rim around item icons in SevenUI's shade of their tier instead of the game's. Off " +
                "shows the game's. Only with FlatPanels on.");
            WorldItemOutlines = config.Bind("World", "WorldItemOutlines", false,
                "Outline items and equipment lying in the world, and tint the wisps rising from them, in SevenUI's shade " +
                "of their tier instead of the game's brighter tier color. Off shows the game's.");

            // Risk Of Options uses the section name as the menu header, so keep it exactly "Debug".
            DebugLogging = config.Bind("Debug", "DebugLogging", false,
                "Log extra detail, and enable the dump key.");
            DumpKey = config.Bind("Debug", "DumpKey", new KeyboardShortcut(KeyCode.F8),
                "With DebugLogging on, press to log each HUD's fonts and what the mod restyled.");
        }
    }
}
