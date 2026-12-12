# SevenUI in detail

Everything SevenUI changes, part by part. The [README](https://github.com/jacob5567/SevenUI/blob/main/README.md) has the short version and the settings. Exact sizes, colors and the tests are in the [spec](https://github.com/jacob5567/SevenUI/blob/main/docs/SPEC.md).

## Text

HUD text is in Barlow instead of the game's font. Numbers (the run timer, your level, stack counts and cooldowns) and the boss's name use Barlow Condensed. This includes HUD text that appears later, such as notifications, ally cards and panels other mods add. Void Fiend's corruption meter keeps the game's font.

The floating damage numbers are in JetBrains Mono, a monospace font, with the game's damage colors and a thinner outline.

The name and distance over a ping are in Barlow with a drop shadow, as in the chat. The cost over a chest or shrine is in Barlow Condensed Bold with a hard drop shadow instead of the game's glow, in the game's color.

## Panels and bars

The game tilts the HUD's corners slightly toward the middle of the screen. SevenUI levels them so the whole HUD faces the screen, and moves it closer to the screen's edges. Panels are flat and translucent, and bars are flat on a dark trough.

### Run info

The timer, difficulty, stage and level share one panel at the top right.

- The timer reads minutes and seconds ("24:51"). `TimerHundredths` adds the hundredths back.
- The difficulty shows as its name in the accent color, or "Eclipse 3" in an Eclipse run.
- The game's scrolling difficulty bar becomes a thin bar that fills as the current segment goes on, with the segment's name beside it.
- With Karma on, a row of eight segments shows the run's karma.
- With any artifact on, a row shows the artifacts' icons, with the game's tooltips.

### Health and level

Your level is a large number at the left. Beside it are your health ("1,240 / 1,520") and regeneration ("+12.4/s"), with the health bar and a thin experience bar under them.

- Health is green and shield blue. Under 25% health the bar turns red and the numbers pink.
- Barrier is a gold strip along the top of the bar, so the health under it still shows.
- Maximum health lost to curses is striped dark.
- The health that one-shot protection covers is striped green.

### Top of the screen

Money and lunar coins each sit on a small flat panel, money in gold and lunar coins in pale blue with a flat coin. The item bar loses its frame and sits in the middle of the screen, clear of the run info. Each item is on a dark slot with its tier's color along the bottom, and its rim is in SevenUI's shade of the tier.

### Boss bar

The boss bar is flat and drawn like your health bar, with the boss's name, subtitle and health above it. It shows:

- a dark red trail for health just lost, and lighter red for health just healed;
- the shield after the health (pink for void shields);
- the barrier as a gold strip along the top;
- Lunar Ruin, and curses as dark stripes;
- a line where the boss would be executed: at 30% while it's frozen, or at your Old Guillotine threshold for an elite boss.

With several bosses, the bar adds them all together.

### Countdowns

The panels for the moon's escape, a Winnowing trial and Champ Rush's doom timer are flat, with the event's name, the time left ("02:05"), and a bar that drains. They're darker than the other panels so they stay readable over the moon's white sky. In the last 10 seconds the bar turns red. The infinite tower's timer keeps the game's look.

### Objectives

Each objective has a small square that turns into a yellow check when done and a red cross when failed, and the text dims to grey. The teleporter's charge shows as a percentage and a thin bar. The game's inline icons are left out, so "Find and activate the Teleporter" fits on one line.

With MusicDisplay installed, a "Now playing" panel at the bottom of the column shows the track's name and author, in place of MusicDisplay's own text.

## Skills, equipment and buffs

Skill, equipment and key item slots are flat, dark and the same size. A recharging skill gets a dark cover that shrinks as it recharges, in place of the game's radial sweep. Charge counts sit in each slot's corner, and the key labels are small grey capitals.

The equipment has a thin orange outline when ready and the key item a thin blue one. The game's tutorial popups over the buttons are dark panels with white text instead of yellow boxes.

Buffs sit on dark squares like items, with a strip along the bottom: green for a buff, red for a debuff, gold for a cooldown. Their stack count is in the top-right corner. LookingGlass's buff timers sit under them.

### Functional Coupler

With a Functional Coupler (or as MUL-T), the equipment you can switch to shows inside the equipment slot:

- a pip for each set at the top left, filled for the one in use;
- your swap keys ("E+Q") at the top right;
- the next equipment in a round badge at the bottom left, with its cooldown.

When you switch, the next equipment's icon grows from the badge into the slot.

### Survivors

- Operator's drone queue is 25% larger. Each drone sits in a rounded slot in its kind's color (combat red, healing green, utility purple, grey while not ready) with an icon for the kind, and an accent bar marks the drone your next command sends.
- What Drifter carries shows in a panel above her skills: its icon, name and weight, and a pip for each smack it can take before it breaks. A creature shows its health instead.
- Bandit's Desperado stacks show above his special skill as the buff's icon and a count.
- Seeker's lotus keeps its place over the skill row.

## Prompts and notifications

The interaction prompt is a flat panel at the right, with a strip along its top in the color of the cost: gold for money, red for health, blue for lunar coins, the tier's color for items. Each row has the key on a small keycap, then the action and the cost.

Pickup notifications are smaller and higher than the game's, with a strip in the item's tier color, the icon on a dark slot, and the name over the description. When an item turns into another, as when a void item corrupts one, both items show with an arrow between them.

## Ally cards

Ally cards are flat, with flat health bars. A drone's name is in its tier's color (tier 1 white, 2 green, 3 red, 4 and up yellow), with a "T2" badge from tier 2 up. The Gunner Turret and allies that aren't drones keep plain names.

Allies of one kind that follow the same player share one card, "Gunner Drone ×8", with a health segment for each.

The cards stay above the chat. When they would reach it:

1. Single allies' cards shrink to one-line rows.
2. If that's still too tall, the last cards fold into a "+3 more" row with an icon for each kind.

Other players' cards stay full size and never fold. Their allies sit indented under them and fold into a row of their own. The ally cards hide while the scoreboard is open.

## Scoreboard

The scoreboard (Tab) is a dark flat board near the top of the screen, beside the run info. Each player has a row with their portrait, name, survivor and level, their item count, key item, equipment and money, then their items sorted by tier.

The item count reads "40 items · 22 9 4 2 1 2": the total, then each tier's count in its color. It counts items the way the game's 50-item Karma milestone does, so temporary and Ethereal stacks don't count.

Pointing at an item outlines it in every row that holds it and dims the rest. The item, equipment or key item you point at is described in a panel at the board's right, with every player who holds it.

### Crowded boards

With several players, once the items would get too small, the rows collapse to one line each and only one player's items show, as a tab under their row. Pointing at a player's row shows theirs. The board opens on yours. With `ScoreboardTabs` off the items shrink instead.

### Allies

Under each player's name is a small button with up to four of their ally kinds' portraits and a count ("7 allies"). Clicking it opens a panel under the board with a tile per kind, its count and each ally's health.

Pointing at a drone's tile shows what it does, as the game's notification does when you buy one. With LookingGlass, that's the drone's skill description. If the player is Operator with ADMIN-OVERRIDE, the drone's command shows too.

### Inspect panel

The panel under the board for the thing you're standing next to (what Tab shows) matches the board: an icon, the name in its color, and the description. With LookingGlass's `Full Description in Hud` on, an item shows LookingGlass's stats in a column at the right.

If a void item you hold would corrupt the item, it says "Corrupted by Polylute". A void item that would corrupt items you hold says "Corrupts your Ukulele x2" in place of the game's "Corrupts all Ukuleles".

## Tooltips

Tooltips for items, skills and equipment in the HUD are dark panels with a thin strip of the tier's color along the top, the name in bold, the stack count at the right, then the description. LookingGlass's item stats sit under a thin line, a row per stat. Tooltips in menus keep the game's look.

## Item pickers

The panels that ask you to pick an item (Command's cubes, the potentials, the trials, the Lemurian egg, the cursed book and the like) are flat.

- Up to six options show as cards, each with the item, its name and its description.
- More options show as a grid of slots, with the hovered item's details under it.
- A slot shows how many of the item you hold.
- An option a void item you hold would corrupt gets a small void-colored corner, and its description says so.

A Lemurian egg with no items to give says "No items to offer" instead of showing an empty panel.

### Scrappers

The item scrapper and the Drone Scrapper share one look: a grid of small slots, and a strip across the bottom that reads like a trade. It shows what you give ("Scraps 10 of your 12"), an arrow, and the scrap you get. The scrapper takes up to 10 of an item at a time.

### Wandering CHEF

The Wandering CHEF's dialog shows the two ingredients and the result as cards in a row ("first + second → result"), with how many the craft uses of how many you hold. Your items are a grid under the cards. Click a filled card to empty it. RecipeHelper's sidebars still fit beside the panel.

### With LookingGlass

With `Full Description in Hud` on, each option shows LookingGlass's stats for the stack you'd end up with: one more when the panel gives you the item, one less when it takes one (the Lemurian egg, the rebirth shrine and the like), and the stack you hold at the item scrapper, which takes all of it.

## Pause menu and dialog boxes

The pause menu has "PAUSED" in large capitals, a line about the run, and one stack of outlined buttons. The menus it opens, such as settings and the logbook, keep the game's look.

Confirmation and message dialogs show on a dark band across the screen, with the buttons as underlined words. The default button is in the accent color, and dialogs that end the game for others or delete a profile are in red. This works in the menus too.

## Icons and markers

Each kind of object (a chest, each shrine, a drone, a printer...) has its own icon, in place of the game's few shared ones. They show on:

- pings, the Radar Scanner's markers and the teleporter's marker (`PingIcons`);
- the inspect panel under the scoreboard (`InspectIcons`);
- Drifter's bag display (`DrifterBagIcons`).

A printer's icon shows the tier it takes. A dropped item's bag shows its tier, with an hourglass if it's temporary or the ethereal mark if it's ethereal. Anything without its own icon shows SevenUI's question mark.

With `RadarGameKinds` on, the Radar Scanner's markers only tell apart what the game does: shrines, drones, purchases and everything else.

Other markers:

- A ping of the ground shows a map pin, and a ping of an enemy an aim reticle, both in the ping's color.
- The arrows at the screen's edge, pointing to bosses, allies, pings and the teleporter, are SevenUI's, in each target's color.
- A dead ally's portrait on the ally cards has a red X, and an upgraded drone's card has an arrow.

## Items in the world

With `WorldItemOutlines` on (off by default), items and equipment lying in the world are outlined in SevenUI's tier shades instead of the game's brighter colors, and the wisps rising from them are tinted to match.

## Not restyled yet

The buff icons themselves, and menus outside the HUD other than the pause menu and dialog boxes.

## LookingGlass

[LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) works alongside SevenUI. Its stats panel, buff timers and item counters take on the flat look. Its stats panel gets a "STATS" header and shows the stats in two columns, without LookingGlass's colors. Its item stats go under the description in tooltips, and in a column in the scoreboard's inspect panel.

## Multiplayer

SevenUI only changes how your own HUD looks. It never changes gameplay and never sends anything over the network, so it works when you join a host who doesn't have it.

## Notes

- Barlow has Latin letters only. Languages the game draws in Noto Sans (Russian, Chinese, Japanese, Korean and others) keep the game's font, and letters Barlow lacks in other languages are drawn in the game's font.
- SevenUI prepares Barlow when the first HUD appears, which takes a moment once per game launch.
