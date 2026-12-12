# SevenUI

SevenUI gives Risk of Rain 2's HUD a flat, translucent look with the Barlow font, and restyles the scoreboard, tooltips, item pickers, pause menu and dialog boxes to match. Everything stays where the game puts it, so other HUD mods keep working.

Report bugs and ideas on [GitHub](https://github.com/jacob5567/SevenUI/issues).

## What it changes

![The HUD in a run with SevenUI](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/hud.jpg)

### HUD

- HUD text is in Barlow, with Barlow Condensed for timers, levels and cooldowns. Damage numbers are in JetBrains Mono.
- Panels and bars are flat and translucent. The HUD faces the screen squarely and sits closer to its edges.
- The health bar shows barrier as a gold strip along its top, and curses and one-shot protection as stripes.
- The run timer, difficulty (or Eclipse level), stage, Karma and artifacts share one panel.
- Item, buff and skill slots are dark, and item icons' rims are in SevenUI's tier shades.
- A skill's cooldown cover shrinks as the skill recharges.
- With a Functional Coupler, the equipment slot shows the equipment you can switch to.
- Prompts and pickup notifications show keycaps and a strip in the color of the cost or the item's tier.
- The boss bar works like your health bar, with a line where the boss would be executed.
- The countdowns for the moon's escape, Winnowing trials and Champ Rush are flat panels with a draining bar.

![The same moment of a run with the game's HUD (top) and SevenUI's (bottom)](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/before-after.jpg)

### Ally cards

- A drone's name is in its tier's color, with a "T2" badge from tier 2 up.
- Allies of one kind share a card ("Gunner Drone ×8") with a health segment for each.
- When the cards would reach the chat, single allies shrink to one-line rows, and the rest fold into a "+N more" row.
- Other players' cards stay full size and never fold.

![Three Gunner Drones sharing an ally card above Healing Drones shrunk to one-line rows](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/allies.jpg)

### Scoreboard

- Each player has a row, or a tab once the board is crowded, with item counts per tier and the items sorted by tier.
- The item you point at is described in a panel on the board, with who else holds it.
- The inspect panel under the board matches, with LookingGlass's item stats in a column.
- Each player's allies are listed under their name. Click them to see a tile per kind with each ally's health.
- Pointing at a drone's tile shows what the drone does.

![The scoreboard with four players, describing the item pointed at](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/scoreboard.jpg)

![A crowded scoreboard collapsed to your tab](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/scoreboard-crowded.jpg)

### Item pickers and menus

- A picker with up to six options shows them as cards, and one with more shows a grid.
- Both scrappers show a trade strip with how much scrap a pick gives.
- The Wandering CHEF shows the two ingredients and the result as cards.
- With LookingGlass, item stats count the stack you'd end up with.
- Tooltips, the pause menu and dialog boxes match the rest. Dialogs sit on a band across the screen.

![A Void Potential's three options as cards](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/picker-cards.jpg)

![The item scrapper and the Drone Scrapper, each with its trade strip](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/scrappers.jpg)

![The Wandering CHEF's dialog between RecipeHelper's sidebars](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/chef.jpg)

### Survivors

- Operator's drone queue is 25% larger, colored by each drone's kind, with an icon for the kind.
- Drifter's bag shows what she carries above her skills: its icon, name and weight, and how many smacks it can still take.
- Bandit's Desperado stacks show above his special skill.

![Operator's drone queue and Drifter's bag panel](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/survivors.jpg)

### Icons and markers

- Each kind of object (a chest, each shrine, a drone, a printer...) has its own icon on pings, the Radar Scanner's markers, the teleporter's marker, the inspect panel and Drifter's bag.
- Anything without an icon of its own shows SevenUI's question mark.
- A ping of the ground shows a map pin, and a ping of an enemy an aim reticle.
- The arrows at the screen's edge are in each target's color, and a dead ally's portrait has a red X.
- Costs over chests and shrines are in Barlow Condensed with a hard drop shadow.
- Items lying in the world can be outlined in SevenUI's tier shades with `WorldItemOutlines` (off by default).

![Printer and cost icons, and the aim reticle on a pinged enemy](https://raw.githubusercontent.com/jacob5567/SevenUI/main/docs/screenshots/icons.jpg)

[SevenUI in detail](https://github.com/jacob5567/SevenUI/blob/main/docs/DETAILS.md) describes every change part by part.

## Compatibility

- SevenUI is client-side. It only changes your own HUD, so you can join a host who doesn't have it.
- [LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/)'s stats panel, buff timers, item stats and full descriptions take on SevenUI's look.
- With [MusicDisplay](https://thunderstore.io/package/DestroyedClone/MusicDisplay/) and the panels on, the current track's name and author show in a "Now playing" panel under the objectives, in place of MusicDisplay's text. The panel stays after MusicDisplay's text fades, and hides while there's no track. With the panels off, MusicDisplay's text is left as it is.
- Barlow has Latin letters only, so languages the game draws in Noto Sans, such as Russian, Chinese, Japanese and Korean, keep the game's font.

## Configuration

Edit `BepInEx/config/sevenstack.SevenUI.cfg`, or use [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) (optional) in game.

<details>
<summary>Text (4 settings)</summary>

| Setting | Default | Description |
|---|---|---|
| `BarlowFont` | true | Draw HUD text in Barlow instead of the game's font. Languages the game draws in Noto Sans keep it. |
| `MonospaceDamageNumbers` | true | Draw the floating damage numbers in JetBrains Mono, a monospace font, instead of the game's pixel digits. |
| `BarlowPingNames` | true | Draw the player's name and distance over each ping in Barlow with a drop shadow, as in the chat, instead of the game's outlined font. Languages the game draws in Noto Sans keep it. |
| `BarlowCosts` | true | Draw the cost over chests, shrines and other paid objects in Barlow Condensed Bold with a hard drop shadow, in place of the game's font and glow, and with SevenUI's lunar coin. The cost keeps the game's color. |

</details>

<details>
<summary>Panels (16 settings)</summary>

| Setting | Default | Description |
|---|---|---|
| `FlatPanels` | true | Draw the HUD flat: facing the screen squarely, with flat translucent panels, bars and slots, and the health numbers as text. Off brings back the game's look. |
| `TightMargins` | true | Move the HUD's corners closer to the screen's edges: 2.6% of the screen's height in (2.2% at the top), with the ally cards 2.6% in and 28% down. Off keeps the game's margins of 5%. Only with `FlatPanels` on. |
| `ScoreboardBesideRunInfo` | true | Place the scoreboard near the top of the screen, centered between its left edge and the run info. Off centers it on the screen, as the game does. Only with `FlatPanels` on. |
| `EquipmentDeck` | true | With a Functional Coupler, show the equipment you can switch to inside the equipment slot: a pip for each equipment, your swap keys, and the next equipment in a small round badge. Only with `FlatPanels` on. |
| `RestyleItemPickers` | true | Restyle the panels where you pick an item, such as Command and Void Potentials. Only with `FlatPanels` on. |
| `CompactAllyCards` | true | Shrink the ally cards to compact rows, and fold the ones that don't fit above the chat into a "+N more" row. Only with `FlatPanels` on. |
| `GroupAllyCards` | true | Group allies of one kind into one card with a count and a health segment for each. Off shows a card per ally, as the game does. Only with `FlatPanels` on. |
| `LevelHud` | true | Level the HUD's corners so the HUD faces the screen squarely. Off keeps the game's inward lean, with everything else flat. Only with `FlatPanels` on. |
| `ScoreboardDetailPanel` | true | Describe the item, equipment or key item you point at on the scoreboard in a panel docked at the board's right, which makes the board wider. Off shows the game's tooltip instead. Only with `FlatPanels` on. |
| `ScoreboardTabs` | true | Collapse the scoreboard's rows to tabs when the items wouldn't fit at a readable size. Off keeps every row and shrinks the items to fit. Only with `FlatPanels` on. |
| `ScoreboardAllies` | true | Show each player's drones and other allies under their name on the scoreboard. Clicking them opens a panel of those allies under the board. Only with `FlatPanels` on. |
| `RestylePauseMenu` | true | Restyle the pause menu with a title, a line about the run and outlined buttons. Only with `FlatPanels` on. |
| `RestyleTooltips` | true | Restyle the tooltips of items, equipment and skills in the HUD. Only with `FlatPanels` on. |
| `TimerHundredths` | false | Show hundredths of a second on the run timer. Only with `FlatPanels` on. |
| `ShowHealthRegen` | true | Show your health regeneration, such as `+12.4/s`, beside the health numbers. Only with `FlatPanels` on. |
| `DrifterBagPanel` | true | Show what Drifter carries in a panel above her skills: its icon, name and weight, and how many smacks it can still take (a creature's health instead). Off keeps the game's display. Only with `FlatPanels` on. |

</details>

<details>
<summary>Icons (11 settings)</summary>

| Setting | Default | Description |
|---|---|---|
| `DrifterBagIcons` | true | Show SevenUI's icon for each kind of object Drifter carries (a chest, a shrine, a drone...) on her bag display, in place of the game's shared icons. Creatures keep their portraits. Only with `FlatPanels` on. |
| `PingIcons` | true | Show SevenUI's icon for each kind of object on pings, the Radar Scanner's markers and the teleporter's marker, in place of the game's shared icons. Only with `FlatPanels` on. |
| `RadarGameKinds` | false | Limit the Radar Scanner's markers to the kinds the game tells apart: one icon for all shrines, one for drones and turrets, the chest for every purchase, and the question mark for the rest (such as the newt altar). Pings keep their own icons. Only with `PingIcons` on. |
| `InspectIcons` | true | Show SevenUI's icon for an object (a chest, a shrine...) on the inspect panel that Tab opens under the scoreboard, in place of the game's picture. Items, equipment and drones keep theirs. Only with `FlatPanels` on. |
| `GroundPingPin` | true | Show a map pin on a ping of the ground ("wants to move here") in place of the game's running figure. Only with `PingIcons` on. |
| `EnemyPingReticle` | true | Show an aim reticle in the ping's red on a ping of an enemy ("wants to attack") in place of the game's crossed swords. Only with `PingIcons` on. |
| `EdgeArrows` | true | Show SevenUI's arrows at the screen's edge, in each target's color, pointing to bosses, allies, pings, the Radar Scanner's markers, the teleporter and others. Off shows the game's chevrons. Only with `FlatPanels` on. |
| `DeadAllyMark` | true | Show SevenUI's red X over a dead ally's portrait on the ally cards. Only with `FlatPanels` on. |
| `DroneUpgradeMark` | true | Show SevenUI's arrow on the ally card of an upgraded drone (Drone Upgrade Station, Spare Drone Parts, Box of Dynamite). Only with `FlatPanels` on. |
| `OperatorQueue` | true | Show Operator's drone queue 25% larger in SevenUI's colors, with SevenUI's icon for each drone's kind (combat, healing, utility). Only with `FlatPanels` on. |
| `IconRimShades` | true | Paint the colored rim around item icons in SevenUI's shade of their tier. Only with `FlatPanels` on. |

</details>

<details>
<summary>World (1 setting)</summary>

| Setting | Default | Description |
|---|---|---|
| `WorldItemOutlines` | false | Outline items and equipment lying in the world, and tint the wisps rising from them, in SevenUI's shade of their tier instead of the game's brighter colors. |

</details>

<details>
<summary>Debug (2 settings)</summary>

| Setting | Default | Description |
|---|---|---|
| `DebugLogging` | false | Log extra detail and turn on the dump key. |
| `DumpKey` | F8 | With `DebugLogging` on, press to log each HUD's fonts and what SevenUI restyled. |

</details>

## Building

You need the .NET 8 SDK, Risk of Rain 2, and Risk Of Options in the r2modman profile. `dotnet build -c Release` builds the plugin and copies it into the r2modman Default profile; add `-p:CopyToProfile=false` to skip the copy. `./build.sh` also writes the Thunderstore zip to `dist/`. Paths, overrides and the in-game tests are in the [spec](https://github.com/jacob5567/SevenUI/blob/main/docs/SPEC.md#building).

The version lives in `thunderstore/manifest.json`. To release, bump it, run `./build.sh`, and publish a GitHub release tagged `v<version>` with the zip attached. The publish workflow then uploads that zip to Thunderstore.

## License

[GPL-3.0](https://github.com/jacob5567/SevenUI/blob/main/LICENSE). The Barlow fonts are by The Barlow Project Authors and the damage numbers are drawn from JetBrains Mono by The JetBrains Mono Project Authors, both under the SIL Open Font License 1.1 ([Barlow](https://github.com/jacob5567/SevenUI/blob/main/fonts/OFL.txt), [JetBrains Mono](https://github.com/jacob5567/SevenUI/blob/main/fonts/OFL-JetBrainsMono.txt)).
