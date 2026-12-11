# SevenUI

A flat restyle of Risk of Rain 2's HUD: Barlow text, flat translucent panels and bars, and a matching scoreboard, tooltips, item pickers and pause menu. The game's layout stays the same, so other HUD mods keep working.

Found a bug or have an idea? Open an issue on [GitHub](https://github.com/jacob5567/SevenUI/issues).

![The HUD in a run with SevenUI](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/hud.jpg)

## What it changes

- **Text:** Barlow throughout the HUD and for the names over pings, Barlow Condensed for timers, levels and cooldowns, and JetBrains Mono for damage numbers.
- **Panels and bars:** flat and translucent, with the HUD facing the screen squarely and sitting closer to its edges.
- **Health:** the barrier as a gold strip along the top, curses and one-shot protection as stripes, and the numbers as text.
- **Run info:** the timer, difficulty or Eclipse level, stage, Karma and artifacts in one panel.
- **Items, buffs and skills:** dark slots with tier colors, and a cooldown cover that shrinks as a skill recharges. Bandit's Desperado stacks show above the special slot as the buff's icon and the count.
- **Functional Coupler:** the equipment you can switch to shows inside the equipment slot: a pip for each set (the one in use filled, moving along as you switch), your swap keys top right and the next equipment in a round badge bottom left.
- **Prompts and notifications:** keycaps, with a strip in the color of the cost or the item's tier.
- **Ally cards:** a drone's name is in its tier's color, with a small "T2" badge from tier 2. Allies of one kind share a card, "Gunner Drone ×8", with a bar segment for each, and the cards stay clear of the chat: when they would reach it, the cards of single allies shrink to one-line rows, and if that is still too tall, the last allies' cards fold into a "+N more" row with an icon for each kind it holds. Other players' cards stay full size at the top and are never folded; their allies' cards sit indented under them, as in the game, and fold into a "+N more" row of their own.
- **Scoreboard:** a row or a tab per player, with item counts per tier and the items at full size sorted by tier. The item or equipment you point at is described in a panel docked on the board, with who else holds it. The game's inspect panel under it, for what you stand beside, matches, with LookingGlass's item stats in a column. Under each player's name, their drones and other allies: up to four kinds' portraits stacked and a count, which opens their allies in a panel under the board when clicked, a tile per kind with its count and each ally's health. Pointing at a drone's tile shows what the drone does, as when you buy one (with LookingGlass, its skill description, as on LookingGlass's ally cards), with its command when you play Operator.
- **Operator's drones:** the queue over the utility skill is 25% larger and shows each drone in a rounded slot washed with its kind's color (combat red, healing green, utility purple, gray while not ready), with SevenUI's icon for the kind, and an accent bar beside the drone your next command sends.
- **Drifter's bag:** what she carries shows in a panel above her skills, with its icon, name and weight (light, medium or heavy, in the game's colors), and a pip for each smack it can still take before it breaks, red when two or fewer are left. A creature shows its health instead.
- **Object icons:** one icon per kind of object (a chest, each shrine, a drone, a printer...) on Drifter's bag display, on pings, on the Radar Scanner's markers, on the teleporter's marker and on the inspect panel under the scoreboard, in place of the game's few shared icons. A printer's icon shows the tier it takes, and a dropped item's bag its tier, with an hourglass if it is temporary or the ethereal mark if it is ethereal; a dropped lunar coin has its own icon. On pings, the Radar Scanner's markers, the teleporter's marker and the ground ping's pin they have a hard drop shadow, as the costs do, so their thin lines show against a bright sky. Anything without its own icon, and an ally without a portrait, shows SevenUI's question mark.
- **Markers:** a ping of the ground shows a map pin and a ping of an enemy a lock-on reticle, the arrows at the screen's edge are SevenUI's own in each target's color, and a dead ally's portrait shows SevenUI's red X.
- **Boss bar:** drawn as your health bar is, with the trail, shield, barrier, Lunar Ruin and curse, and a line where the boss would be executed.
- **Countdowns:** the moon's escape, Winnowing trial and Champ Rush timers as flat panels with a draining bar.
- **Tooltips, item pickers, pause menu and dialog boxes:** restyled to match. Dialogs show on a band across the screen. Both scrappers share a grid with a trade strip that says how much scrap a pick gives. The Wandering CHEF's dialog shows the two ingredients and the result as cards over the same grid. With LookingGlass, item stats count the stack you'd end up with: one less when a picker takes one, one more when it gives one, and the stack you hold at the scrapper, which takes it all.

![The game's HUD and SevenUI side by side, midway through a run](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/before-after.jpg)

![The HUD at the start of a run](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/run-start.jpg)

![An interaction prompt and a pickup notification](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/prompts.jpg)

![Gunner Drones sharing an ally card beside a Gunner Turret's](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/allies.jpg)

![The scoreboard with four players, describing the item pointed at](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/scoreboard.jpg)

![A crowded scoreboard collapsed to your tab](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/scoreboard-crowded.jpg)

![The equipment a Functional Coupler holds, shown in the equipment slot](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/equipment-deck.jpg)

![An item picker](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/picker.jpg)

## Compatibility

- **Multiplayer:** client-side. It only changes your own HUD, so it works when you join a host who doesn't have it.
- **[LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/):** its stats panel, buff timers, item stats and full descriptions take on the same look.
- **[MusicDisplay](https://thunderstore.io/package/DestroyedClone/MusicDisplay/):** with the panels on, its now-playing text is hidden and the track is shown in a "Now playing" panel at the bottom of the right-hand panels, under the objectives ("NOW PLAYING", the track's name and its author). The panel shows whether or not MusicDisplay's text has faded, and is left out while MusicDisplay has no track. With the panels off, MusicDisplay's text is shown as the mod has it.
- **Languages:** Barlow has Latin letters only. Languages the game draws in Noto Sans, such as Russian, Chinese, Japanese and Korean, keep the game's font.

## Configuration

Edit `BepInEx/config/sevenstack.SevenUI.cfg`, or use [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) (optional) in game.

| Setting | Default | Description |
|---|---|---|
| `BarlowFont` | true | Draw HUD text in Barlow. |
| `MonospaceDamageNumbers` | true | Draw damage numbers in JetBrains Mono. |
| `BarlowPingNames` | true | Draw the name and distance over each ping in Barlow with a drop shadow, as in the chat, instead of the game's outlined font. |
| `BarlowCosts` | true | Draw the cost floating over chests, shrines and other paid objects in Barlow Condensed Bold instead of the game's font, flat with a hard drop shadow in place of the game's glow, and with SevenUI's lunar coin. Its color stays the game's. |
| `FlatPanels` | true | The flat look: panels, bars, slots, scoreboard, tooltips, pickers, countdown panels, the pause menu and dialog boxes. Off brings back the game's look. |
| `TightMargins` | true | Keep the HUD near the screen's edges, as on SevenUI's design. Only with `FlatPanels` on. |
| `ScoreboardBesideRunInfo` | true | Place the scoreboard near the top of the screen, beside the run info. Only with `FlatPanels` on. |
| `EquipmentDeck` | true | Show the equipment you can switch to inside the equipment slot with a Functional Coupler: pips, swap keys and the next equipment in a round badge. Off shows only the slot. Only with `FlatPanels` on. |
| `RestyleItemPickers` | true | Restyle the panels where you pick an item, such as Command and Void Potentials. Off keeps the game's look for them. Only with `FlatPanels` on. |
| `CompactAllyCards` | true | Shrink the ally cards to compact rows, and fold the ones that don't fit above the chat into "+N more". Other players' cards are never shrunk or folded. Off keeps the cards at full size, never folded. Only with `FlatPanels` on. |
| `GroupAllyCards` | true | Group allies of one kind into a single card with a count and a health segment each. Off shows one card per ally, as the game has it. Only with `FlatPanels` on. |
| `LevelHud` | true | Off keeps the game's inward lean of the HUD's corners, with everything else flat. Only with `FlatPanels` on. |
| `ScoreboardDetailPanel` | true | Off shows the game's tooltip over the pointed-at scoreboard item, instead of the docked panel, and the board keeps no room for the panel. Only with `FlatPanels` on. |
| `ScoreboardTabs` | true | Off keeps every scoreboard row and shrinks the items to fit, instead of collapsing the rows to tabs. Only with `FlatPanels` on. |
| `ScoreboardAllies` | true | Off shows no allies on the scoreboard: no summary under the players' names and no allies panel. Only with `FlatPanels` on. |
| `RestylePauseMenu` | true | Restyle the pause menu. Off keeps the game's look for it. Only with `FlatPanels` on. |
| `RestyleTooltips` | true | Restyle the tooltips of items, equipment and skills in the HUD. Off keeps the game's look for them. Only with `FlatPanels` on. |
| `TimerHundredths` | false | On shows the run timer's hundredths of a second, which the restyled run info leaves out. Only with `FlatPanels` on. |
| `ShowHealthRegen` | true | Off hides the health regeneration text, such as `+12.4/s`, beside the health numbers. The game has no such text. Only with `FlatPanels` on. |
| `DrifterBagPanel` | true | Show what Drifter carries as a panel above the skills: its icon, name and weight, and how many smacks it can still take (its health for a creature). Off keeps the game's display. Only with `FlatPanels` on. |
| `DrifterBagIcons` | true | Show SevenUI's icon for what Drifter carries (a chest, a shrine, a drone...) on the bag display, one per kind of object. Off shows the game's shared icons. Creatures keep their portraits. Only with `FlatPanels` on. |
| `PingIcons` | true | Show SevenUI's icon for an object on its ping and on the Radar Scanner's markers, one per kind of object, and on the teleporter's marker. Off shows the game's shared icons. Only with `FlatPanels` on. |
| `RadarGameKinds` | false | On, the Radar Scanner's markers show no more than the game's own: one icon for every shrine, one for drones and turrets, the chest for every purchase, and the question mark for the rest (such as the newt altar). Off shows each object's own icon. Pings keep their own icons. Only with `PingIcons` on. |
| `InspectIcons` | true | Show SevenUI's icon for an object (a chest, a shrine...) on the inspect panel under the scoreboard when Tab is pressed beside it. Off shows the game's picture. Items, equipment and drones keep theirs. Only with `FlatPanels` on. |
| `GroundPingPin` | true | Show a map pin on a ping of the ground ("wants to move here") in place of the game's running figure. Off shows the game's. Only with `PingIcons` on. |
| `EnemyPingReticle` | true | Show a lock-on reticle on a ping of an enemy ("wants to attack") in place of the game's crossed swords, in the ping's red. Off shows the game's. Only with `PingIcons` on. |
| `EdgeArrows` | true | Show SevenUI's arrow at the screen's edge pointing to bosses, allies, pings, the Radar Scanner's markers, the teleporter and others, in each one's own color. Off shows the game's chevrons. Only with `FlatPanels` on. |
| `DeadAllyMark` | true | Show SevenUI's red X over a dead ally's portrait on the ally cards. Off shows the game's. Only with `FlatPanels` on. |
| `DroneUpgradeMark` | true | Show SevenUI's arrow on the ally card of a drone with an upgrade (Drone Upgrade Station, Spare Drone Parts, Box of Dynamite). Off shows the game's. Only with `FlatPanels` on. |
| `OperatorQueue` | true | Show Operator's queue of drones 25% larger, in SevenUI's colors, with SevenUI's icon for each drone's kind (combat, healing, utility). Off shows the game's. Only with `FlatPanels` on. |
| `IconRimShades` | true | Repaint the colored rim around item icons in SevenUI's shade of their tier instead of the game's. Off shows the game's. Only with `FlatPanels` on. |
| `WorldItemOutlines` | false | Outline items and equipment lying in the world, and tint the wisps rising from them, in SevenUI's shade of their tier instead of the game's brighter tier color. Off shows the game's. |
| `DebugLogging` | false | Log extra detail, and enable the dump key. |
| `DumpKey` | F8 | With `DebugLogging` on, log each HUD's fonts and what the mod restyled. |

Every change, part by part, is described in [SevenUI in detail](https://github.com/jacob5567/SevenUI/blob/main/docs/DETAILS.md).

## Building

Requires the .NET 8 SDK, a local Risk of Rain 2 install, and Risk Of Options in the r2modman profile. `dotnet build -c Release` builds the plugin and copies it into the r2modman Default profile (`-p:CopyToProfile=false` skips the copy), and `./build.sh` also writes the Thunderstore zip to `dist/`. Paths, overrides and the in-game tests are covered in [SevenUI in detail](https://github.com/jacob5567/SevenUI/blob/main/docs/DETAILS.md#building).

The version lives in `thunderstore/manifest.json`. To release, bump it, run `./build.sh`, and publish a GitHub release tagged `v<version>` with the zip attached. The publish workflow then uploads that zip to Thunderstore.

## License

[GPL-3.0](https://github.com/jacob5567/SevenUI/blob/main/LICENSE). The Barlow fonts are by The Barlow Project Authors and the damage numbers are drawn from JetBrains Mono by The JetBrains Mono Project Authors, both under the SIL Open Font License 1.1 ([Barlow](https://github.com/jacob5567/SevenUI/blob/main/fonts/OFL.txt), [JetBrains Mono](https://github.com/jacob5567/SevenUI/blob/main/fonts/OFL-JetBrainsMono.txt)).
