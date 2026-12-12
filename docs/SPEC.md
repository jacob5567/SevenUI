# SevenUI spec

The exact look of everything SevenUI changes, with sizes, colors and edge cases, and how to build and test it. It's written for working on the mod; [SevenUI in detail](https://github.com/jacob5567/SevenUI/blob/main/docs/DETAILS.md) describes the same changes for players.

## What it changes

### Text

HUD text uses Barlow instead of the game's Bombardier font. Numbers (the run timer, your level, item and buff stacks, and skill and equipment cooldowns), the dollar sign and the boss's name use Barlow Condensed. Barlow's lines are centered on its capitals, so text centered in a box or beside an icon isn't drawn low.

This covers HUD text that appears later too: item and buff icons, notifications, ally cards, the scoreboard, and panels other mods add. Void Fiend's corruption meter by the crosshair, and its percentage, keep the game's font.

### Damage numbers

The floating damage numbers use JetBrains Mono, a monospace font, in place of the game's pixel digits. They have a thinner version of the game's grey outline and dark edge, and the game's damage colors. They keep the font's narrower shape and are spaced to match.

### Flat HUD

The game turns the HUD's corner clusters about 6 degrees inward, so they lean toward the middle of the screen. SevenUI levels them so the whole HUD faces the screen squarely. With `LevelHud` off they keep the lean and everything else is still flat.

### Run info

The timer, the run's difficulty, and the stage and level share one flat translucent panel, wider than the game's.

- The timer is at the left and reads minutes and seconds ("24:51"), without the hundredths unless `TimerHundredths` is on.
- At the right is the difficulty's name in the accent color, in place of its icon (an Eclipse run shows its level as "Eclipse 3"), with the stage and monster level on one line under it.
- The scrolling difficulty segments become a thin bar that fills as the current segment goes on, with the segment's name beside it in spaced capitals.
- While Karma is on, a second row shows eight segments filled up to the run's karma, with "KARMA 4" beside them in blue, in place of the game's Karma icon. The segments sit on whole screen pixels so every gap is the same width.
- While any artifact is on, a row under those shows the artifacts' icons with "ARTIFACTS" at its right, in place of the game's artifact panel. The icons keep the game's tooltips, and shrink to share the row's one line once more than seven are on.

The panel is the design's height, and the panels under it sit a small gap below.

### Health and level

The level is at the left: a large accent number under a small "LV" header. Beside it are the health numbers ("1,240 / 1,520", the current health in bold) with the health regeneration ("+12.4/s") at the right, the health bar under them, and a thin accent experience bar under that. `ShowHealthRegen` turns the regeneration off.

The bars are flat on a dark trough: health green and shield blue. Under 25% health the health turns red and the numbers pink.

- The barrier is a pale gold strip along the top of the health bar, so the health and shield under it still show.
- Maximum health a curse has taken away is striped dark.
- The health that one-shot protection covers (while under a tenth of your health is missing) is striped green, under the barrier and the other effects drawn over the health.

Bars whose pattern means something else, such as the execute threshold, keep the game's look.

### Scoreboard

The scoreboard (Tab) is a dark flat board, 1220 pixels wide at 1080p. With `ScoreboardBesideRunInfo` on it sits near the top of the screen between its left edge and the run info; off, it's centered on the screen as in the game.

Each player has:

- the portrait on a flat square;
- the name in bold, over the survivor, the level and the item count;
- the key item, the equipment with its orange outline, and the money in gold;
- their items in flat 40-pixel slots, sorted by tier (common, uncommon, legendary, boss, lunar, void, then any other) and in pickup order within each tier.

The item count reads "40 items · 22 9 4 2 1 2": the total, then each tier's count in its color. The total counts items the way the game's 50-item Karma milestone does. It counts permanent stacks of every item except hexes, hidden items and consumed items, so food, hallowed items and pages count, and temporary and Ethereal stacks don't.

#### Rows

There's a row per player, split by thin lines, with your own tinted. Each row has the portrait, the name block with the money at the right of the name, the key item slot, the equipment, and then the items. The items wrap under themselves and the row grows a line at a time. Pointing at an item outlines it in every row that holds it and dims the rest.

If the board would run past the bottom of the scoreboard's panel, the slots shrink: down to 32 pixels with more than one player (before the rows collapse to tabs), and down to 24 pixels for a player alone.

#### Tabs

With more than one player, once the items would need to be smaller than 32 pixels to fit, the rows collapse to their top lines (the portrait, the name block, the key item and the equipment). Only one player's items show, after the equipment, running down from that player's row, or up from the board's bottom when they would run past it.

That player's row and items are drawn as one tab: a tinted shape with a solid outline, with the items centered across it a full line at a time, at least 16 pixels in from its edges. Pointing at a player's row, or selecting anything in it with a gamepad, shows that player. The board opens on your own. With `ScoreboardTabs` off the rows never collapse, and the items shrink to fit instead.

#### Allies

While any player on the board has a drone or other ally, each row gets a line under its name block, 6 pixels below it and 26 pixels tall, so the rows are at least 125 pixels tall instead of 92. The line shows the portraits of up to four of the player's ally kinds on dark overlapping squares, then the number of allies ("7 allies", the number in white). It's a faint outlined button. A player with no allies has "No allies" in grey there.

A player's allies are the minions following them, plus those minions' own minions (a Healing Drone following your Gunner Drone), while alive. They're grouped into kinds as the ally cards group them: by name, drone tier and leader.

Clicking a player's line opens their allies in a panel under the board, above the inspect panel and centered at 60% of the board's width like it. The panel has a 2-pixel accent strip, then a header strip with the player's portrait, "ALLIES · <name>" and the number of allies and kinds. Under it is a 48-pixel tile per kind, as many across as fit at 170 pixels or more, each with the portrait, the name and count ("Gunner Drone ×3"), and a health segment per ally. A kind with more than 12 allies shows one bar with their average instead.

Pointing at a drone's tile shows the tooltip the game's notification shows when you buy that drone: the name in the drone's color and what it does.

- With LookingGlass installed, whatever its settings, that's the drone's skill description ("Deploys a healing beam that restores health equal to 200% base damage."). LookingGlass shows the same on its ally cards and, with its `Full Descriptions On Pickup` setting, in the notification.
- Without LookingGlass it's the notification's short line ("Heals you and close allies. Can only heal one target at a time."). Operator's own drones have no short line, so they show their full description.
- For a player who is Operator with ADMIN-OVERRIDE as their secondary, the drone's command follows ("COMMAND: Fires a hail of bullets."), as in the notification.

The text uses the notification's colors: the command in the game's green, and the description in the restyled notification's grey, or the game's light blue with `FlatPanels` or `RestyleTooltips` off. Other allies, such as turrets, have no tooltip.

The line is the same kind of button as the row, so while it's selected you can still move, as on the game's row, and closing the scoreboard gives your input back. Its outline turns the accent color while its panel is open. Clicking it again, or closing the scoreboard, closes the panel. With `ScoreboardAllies` off there's no line and no panel.

#### Item details

The item, equipment or key item you point at (or select with a gamepad) is described in a panel docked in a column at the board's right, in place of the tooltip, which would cover the items. The board grows to hold the panel if the players' rows are shorter. The panel shows:

- the icon, and the name in its color (an item's tier, the equipment's orange, or the game's color for lunar and boss equipment and key items);
- the full description, or LookingGlass's description and stats when LookingGlass is installed;
- once the run has more than one player, every player who holds it, with their stack of an item. Alone you see no list, since your stack is on your icon.

It stays on the last thing described until you point at another. On a gamepad the focused part still lights up, as a thin outline. With `ScoreboardDetailPanel` off the game's tooltip shows instead and the board keeps no room for the panel.

#### Inspect panel

The game's inspect panel under the board (what Tab shows for the pickup, chest, shrine or drone next to you) is restyled in place. It spans 60% of the board's width, centered 6 pixels under it, on the board's flat face, with a 2-pixel strip along its top, the icon on a dark 64-pixel slot, and the name in bold over the description. The name and description are 30% larger than other panels' text.

The strip and the name take the color the game gives the thing (an item's tier, a drone's kind, a chest's own color), and the description keeps the game's text colors. The lore line is hidden.

- For an item that a void item you hold would corrupt, a line under the description says "Corrupted by Polylute" in the void color.
- A void item that would corrupt items you hold says so in its own sentence: the game's "Corrupts all Ukuleles" becomes "Corrupts your Ukulele x2", so it isn't said twice.

With LookingGlass's `Full Description in Hud` on, an item shows its full description with LookingGlass's stats in a column at the panel's right. The stats are for your stack plus one for a pickup you pressed Tab beside (a teammate's stack while you spectate them), and for the stack that row holds for an item clicked on the board. After the name and description come a 14-pixel gap, a 1-pixel line the height of the content, another 14 pixels, then a 260-pixel column with a row per stat: its name in grey at the left and its value in bold accent at the right, at least 16 pixels apart. An item without stats, an item you haven't discovered, equipment, an interactable, or the setting off leaves the panel without the column. With `FlatPanels` off the game's panel comes back.

#### Chat

The chat's input field, shown while you type, is outlined in thin grey on a faint dark face, with a thin accent strip down its left edge.

### Tooltips

Tooltips of things in the HUD (items, skills, equipment) are a dark panel with a thin strip of the item's tier color along the top (orange for equipment), a header with the name in bold and an item's stack count ("×3") at the right, then the description. LookingGlass's item stats sit apart under a thin line, a row per stat with its name in grey and its value in the accent color at the right. The game's blue outline is gone. Tooltips in menus are left as they are.

The look is set as each tooltip opens, so one already open when `RestyleTooltips` changes keeps its look. With it off, the font still follows `BarlowFont`.

### Item pickers

The panels that ask you to pick an item (Command's cubes, the Void, Cursed and other potentials, the trials, the Lemurian egg, the cursed book and the like) are flat.

- Up to six options sit side by side as cards. Each card has the item centered on a dark band across its top, the tier's color along the band's foot, and the name and description under it. The cards are wide enough to keep LookingGlass's "With this item, you will have:" on one line.
- More options sit in a grid of large dark slots, as many to a row as the game puts there, with the hovered item's name and description under the grid (the first item's until you hover one).

A slot shows how many of the item you have once you have one. It counts only permanent stacks, as LookingGlass's own count does (not temporary or Ethereal ones), and shows nothing on an option the game has locked. LookingGlass's own "x2" count is hidden so the count shows once.

- An option that a void item you hold would corrupt gets a small void-colored corner at its top left, and its description ends with "Corrupted by Polylute" in the void color.
- A void item that would corrupt items you hold says "Corrupts your Ukulele x2" in place of the game's "Corrupts all Ukuleles", in the same void color.
- An item you hold none of, but that void items tie to a stack, shows their count instead, even for one: the void items you hold that would corrupt it, in the void color, or, for a void item, the items it would corrupt, in their tier's color.

The hovered option gets a thin accent outline. Cancel is a small outlined button under the panel, thin and grey until you hover it. A Lemurian egg used with no items to give opens the same flat panel with its header, Cancel, and a short grey "No items to offer" where the grid would be (the game shows an empty panel).

Panels with layouts of their own that aren't described here keep the game's look. With `RestyleItemPickers` off they all keep the game's look, including any open at the time.

#### Scrappers

The item scrapper and the Drone Scrapper (Alloyed Collective) share one look. Both always use a grid of small slots, four fifths of the pickers' size, one per item or drone offered, ten to a row. The grid is centered, with a short last row starting at the left, and scrolls once it has more than eight rows. The panel is as wide as the exchange strip needs for its longest option. The scrapper's name is in the header strip (without the game's subtitle), and the hovered option's description is under the grid. The item scrapper's description shows the stats for the stack you hold.

Across the panel's bottom, on a darker band under a thin line, an exchange strip reads like a trade:

1. the option's icon on a slot, its name in its tier's color (a drone's with its tier badge), and what the pick takes: "Scraps 10 of your 12" for an item (the scrapper takes every stack of the item, up to 10 at a time), or "Carrying items" for a drone that is;
2. an arrow;
3. the scrap's icon, its name in its color and how many: one of an item's tier per stack scrapped, or for a drone, one of its own tier per drone combined into it (×2 for a T2), as the game gives.

The game's gears, spinning outline, overlay, inspect panel, stack counts and yellow selection square are hidden.

#### Wandering CHEF

The Wandering CHEF's dialog (Alloyed Collective) is the same flat panel, with "WANDERING CHEF" in the header strip and the game's "Choose two items to combine." at its right.

Under the header, the two ingredients and the result are cards in a row: "first + second → result". A filled card shows its item on a dark band with its tier's color along the band's foot and its name in that color. Under an ingredient it says how many the craft uses of how many you hold ("Uses 1 of your 2"), and under the result how many it makes ("×1"). An empty card is a thin grey outline saying "First item", "Second item" or "Result". Clicking a filled card empties it, as in the game.

Under the cards, your items are a grid of small slots, four fifths of the pickers' size, twelve to a row and six rows high, centered with a short last row starting at the left, scrolling past that. Under the grid are the hovered item's details, with LookingGlass's stats for one less, since the craft uses it up. Once there's a result and no item is hovered, the result's details show instead, with stats for one more. Cancel and Confirm sit side by side at the panel's bottom right, with Confirm outlined in the accent while it can be pressed.

The panel is the size of the game's window and sits where it did, so RecipeHelper's sidebars fit beside it as they do with the game's look. With no items to offer it keeps that size.

### Countdowns

The panels the game shows near the top of the screen for a timed event (the moon's escape, a Winnowing trial, Champ Rush's doom timer) are flat. Each has the event's name in spaced capitals on a header strip, the time left as `02:05` in Barlow Condensed, and a thin accent bar under it that drains.

The panel is darker than the others (75% black) and its text has a soft dark shadow, so it stays readable over the moon's white sky after Mithrix. In the last 10 seconds the bar turns red and the time light red; a trial keeps its own warning colors for its time.

The bar's full length is the countdown's whole duration when SevenUI finds the game's controller for it (the escape's, the doom timer's), and otherwise the longest time the panel has shown. The panel sits under the item bar and the boss bar and moves with them. The infinite tower's timer keeps the game's look.

### Pause menu

The pause menu has "PAUSED" in large condensed capitals, with a line about the run under it (the time, the stage and level, and the difficulty in the accent color, as the run info shows them). Under that is one centered stack of outlined buttons like the pickers' Cancel: a faint dark face and a thin grey outline, with an accent outline while hovered. Quit To Menu and Quit To Desktop sit side by side in a smaller row under the rest.

The game's blurred backdrop, the lobby panel and the menus the buttons open (settings, the logbook) keep their look.

### Dialog boxes

The game's confirmation and message dialogs (the quit confirmation, a settings change's "keep these?" prompt, and the menus' messages) show on a dark band across the whole screen, edged above and below with a thin grey line. The title is large and centered in Barlow, with the text under it. The buttons are words with a thin underline, faint until hovered or selected with a gamepad. The first button, the game's default choice, is in the accent color. A dialog that ends the game for other players (the host's quit) or deletes a profile has its title and first button in red.

`DialogBoxStyler` on the plugin object watches the open dialogs, so this works in menus too. Turning `FlatPanels` off puts the game's look back on dialogs already open, and a dialog opened while it's off keeps the game's look.

### Prompts and notifications

The interaction prompt sits on a flat translucent panel at the HUD's right edge, with a strip along its top in the color of the cost: gold for money, red for health, blue for lunar coins, the tier's color for items, and the accent when it's free. A cost in lunar coins shows the same flat coin as the top left. Each row is the key on a small grey keycap, then the action ("Open chest") and its cost in bold, without brackets. The Inspect prompt, when shown, is a second row with its text lined up with the first.

Pickup notifications are smaller and higher than the game's. Each is a flat translucent panel with a strip along its top in the item's tier color (a drone's in its kind's color, a Winnowing trial's in green), the item's icon on a dark slot, and its name in bold white over its description in grey. Drone and trial notifications look the same, with their icons on the same slot and without the game's frames.

When an item turns into another, as when a void item corrupts one, the slot is wider and holds the old item and the new one at the same size, with a thin arrow between them. A strip along the slot's foot shades from the old item's tier color to the new one's, and so does the arrow.

### Ally cards

Ally cards sit on flat panels with flat health bars like yours, and stay clear of the chat.

#### Names and tiers

Each drone's name is in its tier's color, rising like item tiers: tier 1 white, 2 green, 3 red, 4 and up yellow. From tier 2 the name is followed by a short "T2" tag in place of the game's "(Tier 2)": a little smaller than the name, centered in a rounded square filled with a dark shade of the tier's color and outlined in a lighter one. A tier 1 drone has no badge. The scoreboard's ally tiles do the same.

Other allies, and drones the Drone Combiner can't upgrade (the Gunner Turret, whose body isn't flagged as a drone), keep their plain names with no badge or tier color. A player's card always shows the player's name, even when the game reuses a drone's card for it and whether or not the player has a body.

#### Grouping

With `GroupAllyCards` on, allies of one kind (the same name, following the same player or ally) share one card: "Gunner Drone ×8", with its bar split into a segment per drone. Each segment shows that drone's health in green, or red under a quarter. The segments and gaps land on whole screen pixels so every gap is the same width.

A kind of one keeps its own card and the game's bar, with its shield and barrier. On a full-size card, the barrier's gold strip is the same share of the bar's height as on your health bar (the bar is shorter, so the strip is thinner); in a compact row it's the bar's full height. Other players always have their own cards, which stay full size and never fold.

#### Fitting above the chat

The cards keep the game's order, in sections: each player's card followed by that player's allies, then your own allies last. As in the game, an ally's card is indented when the ally it follows has a card, so another player's allies sit indented under the player, while your own allies don't, since you have no card.

While every card fits above the chat's messages at the game's size, each shows that way. With `CompactAllyCards` on, once the next card would reach the chat:

1. The cards of single allies become 28-pixel rows: a small portrait, then the name and the health bar side by side. Shared cards keep their size and segments.
2. If that's still too tall, each section keeps the cards that fit and folds the rest into a row of its own under them: a portrait for each kind it holds (up to five) and "+3 more", counting the allies on those cards. The allies in that row show no health bars.

Room goes out in priority order, though the sections stay in the order above: the player cards first, then a row for every section that has allies, then your own allies, then the other players' allies from the top down, each leaving room for the rows of the sections below it. If the player cards and those rows alone don't fit, every ally goes into its section's row, the player cards run on over the chat, and your own row comes after them. As allies leave, the cards come back the same way. With `CompactAllyCards` off every card stays full size and none fold, so the cards may overlap the chat.

While the scoreboard is open the ally cards are hidden, so they don't draw over its left edge.

### Buffs

Each buff sits on a dark square like an item, with a strip along the bottom: green for a buff, red for a debuff, gold for a cooldown. The buff's picture fills the square above the strip, 1 pixel in from its sides. Buffs sit in rows above the level and bars, wrapping onto a new row above once they would run past the bars' width. A buff's stack count is a bold Barlow Condensed number with a soft dark shadow in the square's top-right corner, shown once it has more than one stack. LookingGlass's buff timers sit under the squares.

### Skills and equipment

The slots are flat and dark, at the design's size and spacing. The equipment and key item slots are the same size as the skills, with thin dividers between the key item and the skills and between the skills and the equipment.

- A recharging skill gets a dark cover over the top of its icon that shrinks as it recharges, in place of the game's radial sweep. The game's white ready outline is gone; the icon still turns grey while the skill isn't ready.
- The skills' and the equipment's charge counts sit inside their slots' bottom-right corners. Cooldowns and stocks use Barlow Condensed.
- The equipment keeps a thin orange ready outline, and the key item gets a thin blue one, in the game's key item color, while it's ready.
- Bandit's Desperado stacks show as the buff's icon and a number, side by side and centered above the special slot, while Desperado is equipped and there's at least one stack (Lights Out hides it), for whoever you're watching.
- The key labels, including the inventory and sprint keys, are small grey capitals without their dark plates.
- The scoreboard and sprint buttons' icons are flat white strokes: a short list of rows for the scoreboard, and a double chevron for sprint, which points down while you fly a drone by remote operation, when sprint descends.
- The game's tutorial popups over these buttons (equipment, sprinting and remote operation) are dark panels with an accent strip along the top and white text, in place of yellow boxes with black text.

#### Functional Coupler

With `EquipmentDeck` on, the equipment you can switch to (with Functional Couplers, or MUL-T's second slot) is drawn inside the equipment slot, in place of the game's slot beside it, which the tight margins would push off the screen. The equipment in use keeps the whole slot.

- Top left is a row of pips, one for each set (or MUL-T's slot) in the game's order, up to five. The one in use is filled in the equipment's orange, so the filled pip steps along as you switch and wraps back to the first. The next one is outlined in the text color and the rest are dim.
- With a Coupler, your Interact and Equipment keys ("E+Q") are top right. MUL-T switches with Retool instead, so his slot has the pips but no keys.
- The next equipment is in a round badge bottom left, with a thin light ring. It's an empty disc when the next set is empty, as the game leaves its own slot. While it recharges its icon is grey with its seconds, and an orange ring fills as the cooldown runs. The ones after it are only pips.

When you switch, the old next icon grows from the badge into the slot while the new one fades in on the badge, over a quarter of a second.

#### Operator and Seeker

Operator's drones and Seeker's lotus, which the game hangs above the skills, keep their place over the larger skill row and grow with it. Operator's display is then set to the size the game draws it at (25% larger with `OperatorQueue` on), keeping its bottom right corner over the row.

With `OperatorQueue` on, each slot of Operator's drone queue is a rounded cell washed with the drone's kind color, without the game's outline: combat in the legendary tier's red, healing in the health green, utility in the void purple, and grey while the drone isn't ready to command. The drone's portrait is at its left and SevenUI's line icon for the kind at its right, nearly the slot's height: three bullets on a base line for combat, an outlined cross for healing, and an open ring around a dot for utility. A rounded accent bar left of the first slot marks the drone the next command sends, in place of the game's arrow, and the pointer by the next drone to command is in the accent color. With `OperatorQueue` off the queue is the game's.

#### Drifter

Drifter's display of what she carries, hung from the same place, is shrunk back the same way. With `DrifterBagPanel` on, what she carries shows in a panel above her skills: its icon, name and weight (light, medium or heavy, in the game's colors), and a pip for each smack it can take before it breaks, red when two or fewer are left. A creature shows its health instead. Her junk meter sits beside the crosshair, and SevenUI leaves it alone.

### Top of the screen

Money and lunar coins sit side by side, each on its own flat panel sized to its amount, without the cluster's frame. Money is gold and lunar coins pale blue, with a flat coin (a thin ring around a crescent) in place of the game's shaded one.

The item bar loses its frame and, like the boss bar under it, takes the middle 47% of the screen's width, so a full row stays clear of the run info. Each item sits on a dark slot with its tier's color along the bottom. With `IconRimShades` on, the colored rim around item icons is painted in SevenUI's shade of the tier. Stack counts are Barlow Condensed numbers instead of sprite digits, in the slot's top-right corner as in the game, clear of a temporary item's cooldown ring and an Ethereal item's mark at the bottom right.

### Boss bar

The boss bar is flat, in a muted red. Above it, one row holds the boss's name in Barlow Condensed capitals, its subtitle and its health ("2,730 / 2,730").

The game draws one fill for the boss's health, shield and barrier together, with one trail behind it for all three. SevenUI draws the boss bar the way it draws your health bar, in its colors and in the fill's scale (the group's health, shield and barrier over its largest maximum seen so far):

- Health the boss just lost trails it in dark red and catches up as your health bar's trail does. A hit to the shield or barrier leaves no trail.
- Health just healed shows in a lighter red until the trail catches up.
- A blue shield follows the health (pink for void shields, as in the game, such as Plasma Shrimp's).
- The barrier is a pale gold strip along the top, from the bar's left end. The barrier's share at the end of the game's fill is covered, so the barrier adds no length.
- Lunar Ruin shows over the health, in your health bar's style.
- Dark stripes at the end of the bar mark maximum health a curse took away.
- A thin line marks where the boss would be executed: at 30% of its health while it's frozen, or, for an elite boss, at the Old Guillotine threshold of the player the HUD shows (a teammate while spectating), whichever is higher.

With several bosses, each part is summed over all of them. The threshold pips stay as in the game. With `FlatPanels` off the game's bar comes back and these parts are gone.

### Panels under the run info

The panels under the run info (the objectives, and panels other mods add there) are flat and translucent, with a small gap between them.

The objective panel's title sits in a header strip in spaced capitals, and each objective is left-aligned after a small flat grey square outline. Once the objective is done, the outline turns a soft yellow with a check of that color inside it; once it has failed, a soft red with a cross. These are the boss and red tier colors used elsewhere in the HUD. Either way the objective's text dims to grey.

- The teleporter's charge shows its percentage at the right in the accent color, with a thin bar under the objective that fills as it charges.
- The Winnowing trials that track progress with a bar (Trial of Infernal Greed and Trial of Causality) get the same thin bar, in place of the game's bar and the badge beside their text.
- Objectives are drawn without the game's inline icons (the teleporter's icon after "Teleporter"), so "Find and activate the Teleporter" fits on one line.

With MusicDisplay installed, the last panel in the column is "Now playing": a header strip with "NOW PLAYING" in spaced capitals, then the track's name in the text color and its author (if there is one) under it in the header grey. Each is on one line, cut with an ellipsis if it's too long, at the objectives' size and padding. The panel stays below every other panel in the column, whatever comes and goes above it, and takes no space while there's no track. SevenUI reads the track from MusicDisplay's text and turns off only its rendering, without changing its place, size or alignment, so the track shows whether or not MusicDisplay's text has faded. With `FlatPanels` off there's no panel and MusicDisplay's text is as that mod has it.

### Icons and markers

Each kind of object (a chest, each shrine, a drone, a printer...) has its own icon, in place of the game's few shared ones.

- `DrifterBagIcons` puts them on Drifter's bag display. Creatures keep their portraits.
- `PingIcons` puts them on pings, the Radar Scanner's markers and the teleporter's marker. With `RadarGameKinds` on, the Radar Scanner's markers go back to the kinds the game tells apart: one icon for all shrines, one for drones and turrets, the chest for every purchase, and the question mark for the rest (such as the newt altar). Pings keep their own icons either way.
- `InspectIcons` puts them on the inspect panel under the scoreboard. Items, equipment and drones keep their own pictures.

A printer's icon shows the tier it takes. A dropped item's bag shows its tier, with an hourglass if the item is temporary or the ethereal mark if it's ethereal, and a dropped lunar coin has its own icon. Anything without an icon of its own, and an ally without a portrait, shows SevenUI's question mark. On pings and markers the icons have a hard drop shadow, as the costs do.

- With `GroundPingPin` on, a ping of the ground ("wants to move here") shows a map pin in place of the game's running figure.
- With `EnemyPingReticle` on, a ping of an enemy ("wants to attack") shows an aim reticle in the ping's red, in place of the game's crossed swords. The pin and the reticle keep the game's tint and size.
- With `EdgeArrows` on, the arrows at the screen's edge pointing to bosses, allies, pings, the Radar Scanner's markers, the teleporter and others are SevenUI's, in each target's color, in place of the game's chevrons.
- With `DeadAllyMark` on, a dead ally's portrait on the ally cards has SevenUI's red X.
- With `DroneUpgradeMark` on, the ally card of an upgraded drone (Drone Upgrade Station, Spare Drone Parts, Box of Dynamite) has SevenUI's arrow.

With `BarlowCosts` on, the cost over chests, shrines and other paid objects is in Barlow Condensed Bold with a hard drop shadow, in place of the game's font and glow, with SevenUI's lunar coin. The cost keeps the game's color. With `BarlowPingNames` on, the player's name and distance over each ping are in Barlow with a drop shadow, as in the chat, in place of the game's outlined font.

### Items in the world

With `WorldItemOutlines` on (off by default), items and equipment lying in the world are outlined, and the wisps rising from them tinted, in SevenUI's shade of their tier instead of the game's brighter colors.

### Not restyled yet

The buff icons themselves, and menus outside the HUD other than the pause menu and dialog boxes.

## LookingGlass

[LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) works alongside SevenUI. Its stats panel, buff timers and item counters are added to the game's own HUD objects, so they pick up the restyle like the rest of the HUD. Its item stats go in their own section of the tooltip, under the description.

The stats panel is a copy of the objective panel, so it gets the same flat panel and a header strip of its own ("STATS" and "LOOKINGGLASS"), with the stats in two columns under it, each name in grey with its value in bold white at its right. LookingGlass's colors for the values aren't kept, and a line of a customized stats string that isn't "Name: value" shows as a name alone.

LookingGlass writes an equipment's full description into the scoreboard's tooltip only when the row is set up, so with a Functional Coupler the scoreboard's docked panel builds it again for the equipment in use after each switch.

LookingGlass leaves the scoreboard's inspect panel alone. With `Full Description in Hud` on, SevenUI asks LookingGlass for an item's description and stats and puts the stats in a column at the panel's right: for your stack plus one for a pickup beside you, and for the row's stack for an item clicked on the board.

With `Full Description in Hud` on, the item pickers show each option's full description with LookingGlass's stats under it, worked out for what the pick does to your stack:

- one more on a panel that gives you the item, with "With another stack, you will have:" above them in italics;
- one less on a panel that takes it from you (the Lemurian egg's, the rebirth shrine's, the Solus vendor's and the like), with "With one less stack, you will have:", or no stats when it's your last one;
- the stack you hold for Delusion's guess and the item scrapper, which takes the whole stack (its strip says how many).

LookingGlass's own picker tooltips count one more only in Command and the Void Potential, and otherwise show the game's short pickup text.

## Multiplayer

SevenUI only changes how your own HUD looks. It never changes gameplay and never sends anything over the network, so it works when you join a host who doesn't have it installed.

## Configuration

Edit `BepInEx/config/sevenstack.SevenUI.cfg`, or use the in-game settings menu if [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) is installed (optional). The [README](https://github.com/jacob5567/SevenUI/blob/main/README.md#configuration) lists every setting with its default. A few details it leaves out:

- `FlatPanels` covers everything on this page except the fonts. Most other settings only apply while it's on.
- `RestyleItemPickers` and `RestylePauseMenu` also apply to a panel or menu that's open when they change. `TimerHundredths` and `ShowHealthRegen` take effect at once.
- The skill row and the margins are measured through the HUD's camera whether or not `LevelHud` is on.

## Notes

- Barlow has Latin letters only. Languages the game draws in Noto Sans (Russian, Chinese, Japanese, Korean and others) keep the game's font. Letters Barlow lacks in other languages are drawn in the game's font.
- Barlow is baked into a font atlas when the first HUD appears, which takes a moment once per game launch.

## Building

You need the .NET 8 SDK, Risk of Rain 2, and [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) in the r2modman profile (the build references it for the settings menu). `dotnet build -c Release` builds the plugin and copies it into the r2modman Default profile; add `-p:CopyToProfile=false` to skip the copy. `./build.sh` also writes the Thunderstore zip to `dist/`. The default game and profile paths are in `Directory.Build.props`; override them on the command line or in a `Directory.Build.props.user` file.

### Tests

`tests/` holds in-game tests, run with [ModTestRunner](https://github.com/jacob5567/ModTestRunner), which builds them into a separate dev-only plugin that is never packaged. Clone ModTestRunner and run `./build-tests.sh <path to this repo>` there. Then start a run with DebugToolkit installed and enter `mod_test --mod SevenUI` in the console, which runs every check and takes every screenshot. `mod_test --mod SevenUI list` names every test by suite, and `mod_test --mod SevenUI --test <name>` runs one, such as `boss_bar`. Survivors and the N'tormat are skipped without their expansion.

Suites, each run with `mod_test --mod SevenUI --suite <name>`:

- `screenshots` sets up each restyled part of the HUD and saves a screenshot of it in SevenUI's look and the game's, in `BepInEx/ModTestRunner/Screenshots/`. The parts are: items, the scoreboard, shield and barrier, cooldowns, the N'tormat's pages beside the key item, the interaction prompt, a Lunar Pod's prompt, the tutorial popups, a pickup notification, the Winnowing's trial objectives, ally cards, damage numbers, damage numbers from Lost Seer's Lenses' instakills, the boss bar, and the HUD of each survivor with elements of its own (Railgunner, Void Fiend, Seeker, Operator, Drifter and Acolyte). The survivor shots turn the player into each survivor and back, and the teleporter shots start the teleporter, so these come last in their suite. Each suite starts on a fresh stage as the survivor the run began with.
- `scoreboard` runs the scoreboard's checks and screenshots on two boards: as rows with you alone, and as tabs, crowded with three stand-in players with 100 items each so the rows collapse. The stand-ins are Commandos on your team with a player's controller, since neither the game nor DebugToolkit can add another player during a run (DebugToolkit's `spawn_ai` allies aren't players, so the scoreboard doesn't list them). On each board it checks, with a spread of items and with 3 to 100 different items: the items' grid, the board's place with `ScoreboardBesideRunInfo` on and off, the docked panel for the item, equipment and key item pointed at, and the item bar's tooltip over the open scoreboard. It also checks that three stand-ins with 10 items each keep their rows full size, that pointing at another player's row shows their items, and that with the scoreboard open the rows collapse as the stand-ins pick up 90 more items each, come back as rows when they drop them, and collapse again. Then it turns the flat look off. `scoreboard_rows` and `scoreboard_tabs` run one board's checks and screenshots each, with the collapse while open in both.
- `scoreboard_inspect` checks the inspect panel, shown through the game's controller with Alien Head and with a small chest's own info: its width, gap, face, strip, icon, fonts and colors, and, against the game's panel before SevenUI touched it, that turning `FlatPanels` off puts every value back and removes the strip, and on again restyles it. With LookingGlass installed (its `Full Description in Hud` and `Item Stats Calculations` turned on for the checks) it also checks, with Alien Head: the stats column (the line, the column's width and place, a row per stat matching LookingGlass's stats for your stack plus one, the colors, fonts and right edges, and the description without the stats); that the rows follow when you're given an Alien Head; that clicking your Alien Heads on the board shows the stats for the stack you hold, and showing the pickup again (with Tab, or the sidecar's button) for one more; that a chest, an equipment or the setting off shows no column and the game's text; that the column comes back with the setting on again; and that `FlatPanels` off puts the game's text, gap and objects back. These skip without LookingGlass.
- `scoreboard_allies` summons drones as yours or a stand-in player's and checks: the allies' summary line (two kinds stacked and "4 allies" for three Gunner Drones and a Healing Drone, the rows' least height with and without it, "No allies" for a player with none); the panel a click opens (60% of the board's width, centered under it, a tile per kind with its count, a hurt drone's segment at half); that a second click or closing the scoreboard closes it and leaves nothing selected to hold your input; that pointing at a Gunner Drone's tile opens its tooltip with its name and description (the skill description with LookingGlass, the short one without); that Operator's own CROSSHAIRS, which has no short line, shows its skill or full description and never a token; as Operator, its command when the secondary is ADMIN-OVERRIDE (the profile's loadout decides which is checked; skipped without the expansion); that a drone's drone counts as yours; and that `ScoreboardAllies` off hides both and on brings the line back.
- `boss_bar` makes a boss group of Lemurians with their AI off and checks the boss bar's parts against what the bodies hold: none for a boss with only health, then the shield, the void shield (Plasma Shrimp), the barrier, a curse and the execute line of a frozen boss (and none when it's immune to executes), each in its place and color; the health and shields ending where the game's fill does; the trail after a hit to its health and none after a hit to its shield or barrier; the healed part; Lunar Ruin; Old Guillotine's line on an elite boss; two bosses' parts summed; and the parts gone and back with the flat panels off and on. It shoots the shield, barrier, curse, execute line and the two bosses in both looks.
- `pickers` opens every item picker in the game: Command for each group of items and equipment and for an item it offers alone, every other picker panel (opened from a Command cube), and the Drone Scrapper's panel with 3 and 9 drones, with its options changing, with upgraded drones, and with the flat panels off. It checks each layout and screenshots it in both looks, and checks the descriptions with LookingGlass's setting off and on. With two Alien Heads held it checks that the Lemurian egg's panel shows the stats for one less, Fragment Potential's for one more, and Delusion's and the item scrapper's for the two held. With 12 and 3 of two items, it checks that the item scrapper takes 10 and all 3, for as much scrap, and says so in its strip, and with 35 items that its grid scrolls with all six columns showing and stays scrolled as another item is hovered.
- `countdowns` spawns each countdown panel from the game's prefab (the doom timer's and the trial's are skipped if the game's catalog doesn't have them), checks it and screenshots it with 2:05 left, with 5 seconds left, and with the flat look off. It also opens the Lemurian egg's panel with no items, checking the message, the Cancel button and the panel's size with `FlatPanels` on and off, and that items given to it afterwards leave no message behind.
- `audit` runs only when named. It shoots Jacob's other mods with SevenUI in both looks, each forced on with its own `DebugAlwaysShow`: KarmaWarnings' banner and Mithrix preview, ReincarnationDisplay's panel, SaleStarReminder's reminder (also under a two-row item bar) and RecipeHelper's sidebar beside a spawned CHEF's dialog. A mod that isn't installed is skipped.
- `store` runs only when named and takes the store page's screenshots. Each sets up a run partway through with DebugToolkit's midgame or lategame preset (the run's time, stages cleared, the team's level, random items and a random equipment) on the stage itself instead of the Bazaar, clears the enemies and keeps them away. It then shoots the whole HUD in both looks on Sky Meadow, the scoreboard with three other midgame players and with three lategame players (collapsed), each with an item described in its panel, the Functional Coupler's deck with three equipment, and a crowd of allies. The presets change the run for good, so these run after everything else.

Some single tests worth knowing:

- `operator_display_fits_slots` checks that Operator's drone slots keep the game's size and their place over the skill row (the gap above its top and the right edge), stay on screen, and are put back the same way with the flat look off.
- `drifter_bag_display_matches_game` bags a Lemurian as Drifter and checks the same for the bag display's card.
- `scoreboard_hover_timing` moves the pointer to a new item every frame on a crowded board and checks the median frame stays within 2 ms of the board left alone, logging the same with the docked panel off and in the game's look.
