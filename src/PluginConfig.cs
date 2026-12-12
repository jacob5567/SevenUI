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
                "Draw the player's name and distance over each ping in Barlow with a drop shadow, as in the chat, instead of the " +
                "game's outlined font. Languages the game draws in Noto Sans keep it.");
            BarlowCosts = config.Bind("Text", "BarlowCosts", true,
                "Draw the cost over chests, shrines and other paid objects in Barlow Condensed Bold with a hard drop shadow, in " +
                "place of the game's font and glow, and with SevenUI's lunar coin. The cost keeps the game's color.");
            FlatPanels = config.Bind("Panels", "FlatPanels", true,
                "Draw the HUD flat: facing the screen squarely, with flat translucent panels, bars and slots, and the health " +
                "numbers as text. Off brings back the game's look.");
            TightMargins = config.Bind("Panels", "TightMargins", true,
                "Move the HUD's corners closer to the screen's edges: 2.6% of the screen's height in (2.2% at the top), with the " +
                "ally cards 2.6% in and 28% down. Off keeps the game's margins of 5%. Only with FlatPanels on.");
            ScoreboardBesideRunInfo = config.Bind("Panels", "ScoreboardBesideRunInfo", true,
                "Place the scoreboard near the top of the screen, centered between its left edge and the run info. Off centers it " +
                "on the screen, as the game does. Only with FlatPanels on.");
            EquipmentDeck = config.Bind("Panels", "EquipmentDeck", true,
                "With a Functional Coupler, show the equipment you can switch to inside the equipment slot: a pip for each " +
                "equipment, your swap keys, and the next equipment in a small round badge. Only with FlatPanels on.");
            RestyleItemPickers = config.Bind("Panels", "RestyleItemPickers", true,
                "Restyle the panels where you pick an item, such as Command and Void Potentials. Only with FlatPanels on.");
            CompactAllyCards = config.Bind("Panels", "CompactAllyCards", true,
                "Shrink the ally cards to compact rows, and fold the ones that don't fit above the chat into a \"+N more\" row. " +
                "Only with FlatPanels on.");
            GroupAllyCards = config.Bind("Panels", "GroupAllyCards", true,
                "Group allies of one kind into one card with a count and a health segment for each. Off shows a card per ally, as " +
                "the game does. Only with FlatPanels on.");
            LevelHud = config.Bind("Panels", "LevelHud", true,
                "Level the HUD's corners so the HUD faces the screen squarely. Off keeps the game's inward lean, with everything " +
                "else flat. Only with FlatPanels on.");
            ScoreboardDetailPanel = config.Bind("Panels", "ScoreboardDetailPanel", true,
                "Describe the item, equipment or key item you point at on the scoreboard in a panel docked at the board's right, " +
                "which makes the board wider. Off shows the game's tooltip instead. Only with FlatPanels on.");
            ScoreboardTabs = config.Bind("Panels", "ScoreboardTabs", true,
                "Collapse the scoreboard's rows to tabs when the items wouldn't fit at a readable size. Off keeps every row and " +
                "shrinks the items to fit. Only with FlatPanels on.");
            ScoreboardAllies = config.Bind("Panels", "ScoreboardAllies", true,
                "Show each player's drones and other allies under their name on the scoreboard. Clicking them opens a panel of " +
                "those allies under the board. Only with FlatPanels on.");
            RestylePauseMenu = config.Bind("Panels", "RestylePauseMenu", true,
                "Restyle the pause menu with a title, a line about the run and outlined buttons. Only with FlatPanels on.");
            RestyleTooltips = config.Bind("Panels", "RestyleTooltips", true,
                "Restyle the tooltips of items, equipment and skills in the HUD. Only with FlatPanels on.");
            TimerHundredths = config.Bind("Panels", "TimerHundredths", false,
                "Show hundredths of a second on the run timer. Only with FlatPanels on.");
            ShowHealthRegen = config.Bind("Panels", "ShowHealthRegen", true,
                "Show your health regeneration, such as +12.4/s, beside the health numbers. Only with FlatPanels on.");

            DrifterBagPanel = config.Bind("Panels", "DrifterBagPanel", true,
                "Show what Drifter carries in a panel above her skills: its icon, name and weight, and how many smacks it can " +
                "still take (a creature's health instead). Off keeps the game's display. Only with FlatPanels on.");
            DrifterBagIcons = config.Bind("Icons", "DrifterBagIcons", true,
                "Show SevenUI's icon for each kind of object Drifter carries (a chest, a shrine, a drone...) on her bag display, " +
                "in place of the game's shared icons. Creatures keep their portraits. Only with FlatPanels on.");
            PingIcons = config.Bind("Icons", "PingIcons", true,
                "Show SevenUI's icon for each kind of object on pings, the Radar Scanner's markers and the teleporter's marker, " +
                "in place of the game's shared icons. Only with FlatPanels on.");
            RadarGameKinds = config.Bind("Icons", "RadarGameKinds", false,
                "Limit the Radar Scanner's markers to the kinds the game tells apart: one icon for all shrines, one for drones " +
                "and turrets, the chest for every purchase, and the question mark for the rest (such as the newt altar). Pings " +
                "keep their own icons. Only with PingIcons on.");
            InspectIcons = config.Bind("Icons", "InspectIcons", true,
                "Show SevenUI's icon for an object (a chest, a shrine...) on the inspect panel that Tab opens under the " +
                "scoreboard, in place of the game's picture. Items, equipment and drones keep theirs. Only with FlatPanels on.");
            GroundPingPin = config.Bind("Icons", "GroundPingPin", true,
                "Show a map pin on a ping of the ground (\"wants to move here\") in place of the game's running figure. Only with " +
                "PingIcons on.");
            EnemyPingReticle = config.Bind("Icons", "EnemyPingReticle", true,
                "Show an aim reticle in the ping's red on a ping of an enemy (\"wants to attack\") in place of the game's crossed " +
                "swords. Only with PingIcons on.");
            EdgeArrows = config.Bind("Icons", "EdgeArrows", true,
                "Show SevenUI's arrows at the screen's edge, in each target's color, pointing to bosses, allies, pings, the Radar " +
                "Scanner's markers, the teleporter and others. Off shows the game's chevrons. Only with FlatPanels on.");
            DeadAllyMark = config.Bind("Icons", "DeadAllyMark", true,
                "Show SevenUI's red X over a dead ally's portrait on the ally cards. Only with FlatPanels on.");
            DroneUpgradeMark = config.Bind("Icons", "DroneUpgradeMark", true,
                "Show SevenUI's arrow on the ally card of an upgraded drone (Drone Upgrade Station, Spare Drone Parts, Box of " +
                "Dynamite). Only with FlatPanels on.");
            OperatorQueue = config.Bind("Icons", "OperatorQueue", true,
                "Show Operator's drone queue 25% larger in SevenUI's colors, with SevenUI's icon for each drone's kind (combat, " +
                "healing, utility). Only with FlatPanels on.");

            IconRimShades = config.Bind("Icons", "IconRimShades", true,
                "Paint the colored rim around item icons in SevenUI's shade of their tier. Only with FlatPanels on.");
            WorldItemOutlines = config.Bind("World", "WorldItemOutlines", false,
                "Outline items and equipment lying in the world, and tint the wisps rising from them, in SevenUI's shade of their " +
                "tier instead of the game's brighter colors.");

            // Risk Of Options uses the section name as the menu header, so keep it exactly "Debug".
            DebugLogging = config.Bind("Debug", "DebugLogging", false,
                "Log extra detail and turn on the dump key.");
            DumpKey = config.Bind("Debug", "DumpKey", new KeyboardShortcut(KeyCode.F8),
                "With DebugLogging on, press to log each HUD's fonts and what SevenUI restyled.");
        }
    }
}
