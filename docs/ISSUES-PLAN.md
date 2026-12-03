# Plan for the open Super Productivity tasks

**Status (2026-11-24):** Phases A to F shipped in 1.5.0 to 1.8.0, except three tasks that were not addressed: B4 and C2 were never started, and F2 was split off. Each table's Status column says which; the three went into Phases H to J. D3 and F1 shipped without the C2 and B4 they were planned to follow. Phases H, I and J shipped as 1.8.1, 1.9.0 and 1.10.0. Phases K to M plan the five tasks added since; Phase K shipped as 1.10.1. Phase L is merged and waits for its release, 1.11.0. Phase N plans the panels found still in the game's look on 2026-11-24, and Phase O the five bugs added from 2026-11-24 to 2026-12-02, which run after L. Phase G has not started.

This plan orders the open tasks in the SevenUI project in Super Productivity: 23 as of 2026-11-15 (Phases A to G), and the ten added on 2026-11-20 with what A to G left open and four older bugs (Phases H to J); and five added from 2026-11-21 to 2026-11-22 (Phases K to M); and two added on 2026-11-24 for the panels still in the game's look (Phase N); and five bugs added from 2026-11-24 to 2026-12-02 (Phase O). Each task's notes there hold the detail: repro, design and scope. This file only adds the order, the reasons for it and what each task depends on. Task titles are shortened; estimates are the ones in Super Productivity and total about 170 hours for Phases A to G, 64 for H to J (H10 and H11 are B4 and C2, counted in both), 36 for K to M, 16 for N and 18 for O.

## Why this order

1. **Bugs before features.** Seven of the eight bugs are in the ally cards and the scoreboard, and the larger features build on those same two parts.
2. **Ally card bugs first.** Two of them show wrong information (a dead X over living drones, two drone tiers on one card). The scoreboard bugs are cosmetic or about speed.
3. **Tasks that edit the same file run one after the other**, with the one that changes shared data first. In the ally cards, the grouping key goes first because the other three fixes read it.
4. **The scoreboard's speed is fixed before anything is added to the board.** The inspect panel and the allies list both add work on hover, so the profile should be taken before them and kept as the baseline.
5. **Features go cheapest first**, and those that reuse an existing styler go before those that need a new design.
6. **The three large design jobs go last.** Each needs mock-ups and decisions from Jacob before any code. The mock-ups can be started early, alongside the earlier phases, because they touch no code.

## How each phase is built, tested and merged

ModTestRunner's `run-tests.sh` runs the in-game tests unattended (headless gamescope, 2560x1440 by default), so Claude runs them itself. Jacob is needed only for the manual checks at the end of a phase, which the tests can't do, and to approve the merge.

1. **Develop.** Each task goes to COPE, which works in its own worktree under `.claude/worktrees/` on its own branch, builds the mod and its tests with `-p:CopyToProfile=false`, and commits. A task that depends on another branches from it. Ticket tag: `in-progress`.
2. **Review.** The main session reads the diff, rebuilds the mod and the tests, and fixes small problems. Ticket tag: `verification`.
3. **Integrate.** The main session makes a phase branch (`phase/<letter>`) from `main` in the main checkout and merges the phase's task branches into it. Only the main session installs into the r2modman profile, from the main checkout: `dotnet build -c Release` there, then `ModTestRunner/build-tests.sh` on it.
4. **Test.** The main session runs `run-tests.sh --mod SevenUI --suite <the suites the phase touches>` first, then the full `run-tests.sh --mod SevenUI`, and reads `results.json`, the BepInEx log (no exceptions or warnings from SevenUI) and the screenshots of the new scenarios. A failure goes back to COPE on the task's branch, with the failure message and log lines; the fix is merged into the phase branch again and the tests rerun. This repeats until the full run passes, with every skip explained.
5. **Manual check.** Jacob gets one short list per phase: the checks the tests can't make (see each phase's "Manual check" line), the screenshots worth a look, and the result of the full run. Everything else is already verified.
6. **Merge.** With Jacob's approval, `phase/<letter>` merges into `main`, the task worktrees and branches are removed, and the tickets are marked done.

Phases A, B and C1 can be in progress at once: each has its own phase branch, tested one after another (the game runs once at a time).

## Phase A: ally card bugs (11 h)

All four edit `AllyCardsStyler` and its cards, so each branches from the one before it where they overlap.

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| A1 | Different drone tiers share one card | 3 h | none | Done, 1.5.0 |
| A2 | Dead X over a stack that still has living drones | 5 h | A1 | Done, 1.5.0 |
| A3 | Players must stay full size and at the top | 2 h | A1 | Done, 1.5.0 |
| A4 | Barrier covers the whole bar on compact rows | 1 h | none | Done, 1.5.0 |

- A1 goes first because it changes the grouping key (name and leader, plus tier). A2 asks which card owns a kind after a death or a scrap, and the answer depends on that key. A1's notes also suspect a stale per-body name cache, which may be A2's cause too, so check it once in A1.
- A3 changes the fitting (which cards go compact or fold into "+N more"). Do it after A2 so the two don't both rewrite the card ordering.
- A4 is independent and small. It is here only because it is the same styler.

**Tests:** `panels` and `ally_portraits`, then the full run.
A3's scenario uses stand-in players, as the `scoreboard_leave` suite does (AI Commandos made players on the host). The game shows a player's ally card only if the player has a network user, so the test links the stand-ins to one.
**Manual check:** scrapping a different drone leaves a shared card alone (the tests can't scrap).

## Phase B: scoreboard bugs (10 h)

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| B1 | Equipment outline is unevenly thick | 2 h | none | Done, 1.5.0 |
| B2 | Unequal side padding in the tabbed board | 2 h | none | Done, 1.5.0 |
| B3 | Hide the holders list with one player | 1 h | none | Done, 1.5.0 |
| B4 | Frame rate drops when hovering the item list | 5 h | B1, B3 | **Not addressed**, now H10 |

- B1 replaces the sliced outline sprite with `PixelOutline`. The same sprite is still used at `ScoreboardStyler.cs:509` and `:548`, `ScoreboardItemGrid.cs:268` (the hovered item highlight) and `SkillSlotsStyler.cs:180` and `:266`. Check all five in this task.
- B4 goes last because B1 changes how the hover highlight is drawn and B3 changes what the detail panel builds. Profiling before them would measure code that is about to change.

**Tests:** `scoreboard`, `scoreboard_rows`, `scoreboard_tabs` and `scoreboard_leave`, then the full run. The tests run at 1440p, where B1's uneven outlines showed, and B1's check measures each side. B4 adds a scenario that hovers across the crowded board and logs the time per hover, before and after.
B3's scenario adds and removes a stand-in player.
**Manual check:** the hover feels smooth on the crowded board (B4).

## Phase C: last bug and the mod audit (5 h)

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| C1 | Operator's and Drifter's displays are too big | 2 h | none | Done, 1.5.0 |
| C2 | Check that my other mods fit with SevenUI (audit only) | 3 h | A, B | **Not addressed**, now H11 |

- C2 changes no code and produces follow-up tasks. It goes after A and B so the audit looks at the fixed layout, and before the features so its follow-ups can be slotted into Phase D.
- C2 is mostly in-game time for Jacob. Claude can prepare the checklist, read each mod's code for what it attaches to, and take screenshots with each mod's own test scenarios while SevenUI is installed.
- Operator is `DroneTech` in code (`DRONETECH_BODY_NAME`).

**Tests for C1:** `panels` and `screenshots`, then the full run.
**Manual check for C1:** the Operator and Drifter screenshots look right beside the skill row.

**Release point:** a bug-fix release (1.4.1) with A, B and C1. **Shipped in 1.5.0** instead, without B4 and C2, which were never started.

## Phase D: small features on existing parts (17 h)

These are independent of each other. They are listed cheapest first.

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| D1 | Empty state for the Lemurian egg picker | 2 h | none | Done, 1.6.0 |
| D2 | Desperado stacks above the special skill | 3 h | none | Done, 1.6.0 |
| D3 | Restyle the MusicDisplay mod's panel | 3 h | C2 | Done, 1.6.0 |
| D4 | Shield and other effects on the boss bar | 5 h | none | Done, 1.6.0 |
| D5 | Restyle the "moon detonation" countdown and other timers | 5 h | none | Done, 1.6.0 |
| D6 | Restyle the "confirm quit" dialog and similar ones | 5 h | none | Done, 1.6.0 |

- D3 follows C2 because both are about another mod's panel inside SevenUI's look. If the audit shows a shared need, such as one way for another mod's text to pick up Barlow, build it once and use it in D3.
- D4, D5 and D6 each start with a list made from the assembly (what the vanilla boss bar shows, every HUD countdown, every dialog reachable in a run). Agree the list before the styling starts.
- Follow-up tasks from C2 that belong in SevenUI go in this phase.

**Tests:** each task's new scenario, then the full run. D3's scenario skips without MusicDisplay, so install it in the profile for the phase's run.
**Manual check:** the new screenshots, and D2 and D4 as a client of an unmodded host. D5's escape sequence by hand only if the host can't start it.

## Phase E: new panels (19 h)

Each needs a mock-up agreed before the code.

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| E1 | Redesign the scoreboard's inspect panel | 8 h | B | Done, 1.7.0 |
| E2 | LookingGlass stats in the inspect panel | 3 h | E1 | Done, 1.7.0 |
| E3 | Restyle the drone scrapper's panel | 8 h | D1 | Done, 1.7.0 |

- E1 reuses `ScoreboardDetailPane`'s layout, so it goes after B3 and B4 have settled that file.
- E3 goes after D1 because both extend the picker styling, and D1 is the smaller change to it.

**Release point:** a feature release (1.5.0) with D and E. **Shipped as 1.6.0 (D) and 1.7.0 (E)**, all six D tasks and all three E tasks done.

## Phase F: allies on the scoreboard, and pinning (21 h)

One task in Super Productivity; split it in two.

| # | Task | Depends on | Status |
|---|---|---|---|
| F1 | Show each player's allies on the scoreboard | A1, B4, E1 | Done, 1.8.0 |
| F2 | Pin an ally kind so it keeps a full card near the top | A3, F1 | **Not addressed**, split off; Jacob is doing it separately |

- F1 needs A1 for the grouping key (it should reuse the ally cards' kinds, not build a second grouping) and B4 so the board is fast before it grows.
- F2 extends A3's rule (players exempt from compacting, sorted first) to pinned kinds, and it needs F1 if pinning is done by clicking on the board.

**Jacob decides before F2 starts:** how to pin (click on the board, a key, or something else), whether pins last across stages and runs, and whether a stack is identified by kind, leader and tier. These questions are in F2's ticket.

**Release point:** 1.8.0 with F1. F2 is out of this release; Jacob is working on it separately. **Shipped as 1.8.0** with F1 only.

## Tasks added after 1.8.0 (Phases H to J)

Ten tasks were triaged on 2026-11-20, after 1.8.0. Phases H to J plan them, together with what Phases A to G left open and four older bugs that never had a phase. They run in the order H, I, J, then G: G2's picker backgrounds should be designed for the restyled item scrapper (J2), and G3's character select may reuse the dialog design (J1).

### Still open from Phases A to G

| Task | Where it goes now |
|---|---|
| B4 Frame rate drops when hovering the item list | H10. The inspect panel (E1) and the allies panel (F1) have added hover work since it was planned, so it is profiled with both. |
| C2 Check that my other mods fit with SevenUI | H11, early in Phase H, so its follow-up tasks can go into Phase I, as the plan first meant them to go into Phase D. Still an audit with no code; mostly Jacob's time in game. |
| F2 Pin an ally kind | Jacob is doing it separately, outside these releases. I1 changes the same naming code, so it waits for F2 or is agreed with it. |
| G1 to G3 Large design jobs | After Phase J. G2 now also depends on J2. Their mock-ups can still start at any time. |

Four bugs triaged after the plan was written never got a phase: the status effect padding, the padding between bars on a shared ally card, the checked objective checkbox's size, and Operator's and Drifter's displays overlapping the Functional Coupler's deck. They are H6 to H9.

Why this order:

1. **Bugs first, in one bug-fix release.** They are small, independent of each other except where noted, and none needs a design decision.
2. **Shared data before what reads it.** The tier colors (H1) are used by the inspect panel, the pickers and the scrapper, so they are settled before I2, I3 and J2 draw anything with them. The count audit (H4) decides which stacks each count includes before H5 changes how counts look and I2 adds a corruption mark next to the picker count.
3. **One file, one task at a time.** H4, H5 and I2 all touch the picker count (`PickerButton`); I3 and I2 both change `ScoreboardInspect`, size first, then the new line.
4. **Mock-up tasks last, mock-ups early.** I2, I3, J1 and J2 each need an agreed mock-up before code. The mock-ups touch no code, so they can be made while Phase H is in progress.

### Phase H: bugs (32 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| H1 | Item rarity colors differ in tooltips, inspect panel and scoreboard | 3 h | none |
| H2 | Equipment description wrong with a Functional Coupler | 3 h | none |
| H3 | Moon detonation timer hard to read over the white sky | 3 h | none |
| H4 | LookingGlass and SevenUI counts both showing; temporary and Ethereal stacks | 5 h | none |
| H5 | Item count clashes with the cooldown ring and the Ethereal mark | 3 h | H4 |
| H6 | Less padding on the status effect display in the lower left | 1 h | none |
| H7 | Equal padding between the bars on a shared ally card | 3 h | none |
| H8 | The checked objective checkbox matches the unchecked one's size | 3 h | none |
| H9 | Operator's and Drifter's displays don't overlap the Functional Coupler's deck | 2 h | none |
| H10 | Frame rate drops when hovering the item list (B4) | 5 h | H1, H2 |
| H11 | Check that my other mods fit with SevenUI (C2, audit only) | 3 h | none |

- H1 routes every tier color through one helper (`GameColors.ToCanvas` or `TierGroups`). It goes first because I2, I3 and J2 draw tier colors.
- H4 is an audit first: list each count and the inventory method it uses, then fix double counts. H5 then fixes the look with the counts settled.
- H2 and H10 both touch the scoreboard's hover path (`ScoreboardItemsBoard.Point`, `ScoreboardDetailPane`), so H10 is profiled last, after H1 and H2 change it. Since B4 was planned, the inspect panel and the allies panel have added work on hover; profile with both open.
- H9 and H2 are unrelated despite both being about the Functional Coupler: H9 is the HUD's equipment deck (`EquipmentDeck`) beside the survivor displays, H2 is the scoreboard.
- H6 to H8 are small and independent: `BuffRows`, `AllyCardsStyler`'s segments, `ObjectiveCheckbox`.
- H11 runs early in the phase, alongside the fixes. Its notes list the four mods (KarmaWarnings, ReincarnationDisplay, SaleStarReminder, RecipeHelper) and what to check. Follow-ups that belong in SevenUI go into Phase I; those that belong in another mod go to that mod's project.

**Tests:** `panels`, `objectives`, `ally_portraits`, `countdowns`, `pickers`, `scoreboard` and `scoreboard_inspect`, then the full run. New scenarios: one item of each tier compared across tooltip, inspect and pane strips (H1); a coupler swap with the pane open (H2); the escape countdown over a white backdrop (H3); a permanent, a temporary and an Ethereal stack of one item, checking each count (H4, H5); the hover timing scenario from B4 (H10).
**Manual check:** the moon's real escape sequence looking at the sky (H3); a Winnowing trial's Ethereal items in the item bar (H5); how smooth the hover feels on a crowded board (H10); H11's run of each mod with SevenUI.

**Release point:** a bug-fix release, 1.8.1. H11 ships nothing itself.

### Phase I: small features (11 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| I1 | Drone tiers as short colored tags ("T2", "T3") | 3 h | F2, or agreed with it |
| I2 | Warn when an item you might pick would be corrupted | 5 h | H1, H4, I3 |
| I3 | Make the inspect panel slightly larger | 3 h | H1 |

- I1 changes how `AllyNames` builds a name (the base name plus a tier, drawn as a tag in a color per tier). F2 (pinning), which Jacob is doing separately, identifies a stack by kind, leader and tier in the same code. Do I1 after F2 merges, or agree first that both use the tier number, never the display text.
- I3 goes before I2 because I2 adds a line to the inspect panel, and the panel's size should be settled first. Decide in I3 whether the allies panel keeps the inspect panel's width (it reads `ScoreboardInspect.WidthShare`).
- I2 marks the option in pickers and adds a line in the inspect panel, as Jacob agreed. It reads the synced inventory and `ContagiousItemManager`, as `PickupDescriptions.Contagious` does.
- Mock-ups for I2 and I3 can be made during Phase H.
- Follow-up tasks from H11 that belong in SevenUI go in this phase, triaged and estimated when H11 finishes.

**Tests:** `pickers`, `scoreboard_inspect`, `ally_portraits` and `scoreboard_allies`, then the full run. I1: upgraded drones show the tag in its color on the cards and the scoreboard tiles. I2: a held Lysate Cell marks its original item in a Command picker and on the ground.
**Manual check:** the new mock-up-led looks (I2, I3), and the tier colors on a crowded ally list.

**Release point:** a feature release, 1.9.0.

### Phase J: redesigns (21 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| J1 | Further redesign of "confirm quit" and similar dialogs | 8 h | none |
| J2 | Restyle all scrappers, with one design for the item and drone scrappers | 13 h | H1 |

- Both need mock-ups agreed with Jacob first. Make them during Phases H and I.
- J1 changes `DialogBoxStyler`, which also runs in the menus outside a run. G3 (character select) is the other screen outside a run, so J1's design should be one G3 can reuse.
- J2 adds a `PickerSource` for the item scrapper's scrolling list, which `PickupSource.For` skips today, and moves the drone scrapper (`DroneSource`) to the shared design. Split it into a design task and an implementation task once the design is agreed if it grows.

**Tests:** `panels` (the dialog checks) and `pickers` (the item scrapper with few and many items, as the drone scrapper is tested with 3 and 9), then the full run.
**Manual check:** the dialogs in the main menu and in a run; scrapping with a gamepad and with the mouse.

**Release point:** a feature release, 1.10.0. **Shipped as 1.10.0** (2026-11-24). The item scrapper also wraps at six columns, and its strip says how many stacks a pick takes (up to 10) and gives that much scrap.

## Tasks added after 1.10.0 (Phases K to N)

Five tasks were triaged between 2026-11-21 and 2026-11-22 and had no phase: two bugs, the CHEF's crafting dialog found in the H11 audit, and two tasks that carry SevenUI's tier shades past the HUD's panels. They run in the order K, L, M, then N (added 2026-11-24), then G.

Why this order:

1. **Bugs first, in one bug-fix release.** Both are small and independent of each other.
2. **The CHEF's dialog right after the scrappers.** J2 just settled the picker and scrapper design, and this dialog is to share it, so it goes while that design is fresh. RecipeHelper's own task to match SevenUI waits for it.
3. **The tier outlines last, together.** Both draw SevenUI's tier shades (`GameColors.OfTier`, `GameColors.ToCanvas`) on art the game colors itself, both need a mock-up and decisions from Jacob first, and M1 needs his answer on design principle 5 before any code.

### Phase K: bugs (7 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| K1 | Medkit's stats show inline with no divider or stats column | 2 h | none |
| K2 | Item bar: an item icon is misplaced after a cauldron trade | 5 h | none |

- K1 is in `ItemStatsText.Split`: its stat line pattern allows no markup in the label, and LookingGlass styles ten labels (Medkit, Monster Tooth, Stun Grenade, the "Proc Coefficients" lines). The fix moves a styled part of the label into the value. Decide how the "Proc Coefficients" lines show; they have no colon and no value at the end.
- K2 isn't reproduced yet. The guess in its notes is the game's `ItemInventoryDisplay` keeping a stale `currentIconScale` when the bar's width changes, which SevenUI's `TopBarsWidth` can do at runtime. Confirm with the dump key first. A fix by reflection into `LayoutAllIcons` needs Jacob's agreement (principle 5).

**Tests:** `panels`, `scoreboard` and `pickers`, then the full run. New scenarios: `Split` on Medkit, Monster Tooth and a Proc Coefficients line, and Medkit hovered on the board with the divider and one stat row (K1); items removed and given across an icon size step with the bar's width changed between, every icon the same scale and on the game's grid (K2).
**Manual check:** Medkit and Monster Tooth on the scoreboard and in a Command picker (K1); a real Lunar Cauldron trade in the Bazaar with a full bar, and in multiplayer (K2).

**Release point:** a bug-fix release, 1.10.1.

### Phase L: the CHEF's crafting dialog (8 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| L1 | Restyle the Wandering CHEF's crafting dialog | 8 h | J2 |

- `RoR2.UI.CraftingPanel` keeps the game's look today, under the "panels with layouts of their own" rule. Mock it up next to the item picker and the scrappers so the three read as one design: header strip, dark slots with tier strips, outlined Confirm, the pickers' Cancel, and the hovered item outlined in the accent color.
- Whether it gets a strip like the scrappers' (ingredients on the left, the result on the right) is a question for the mock-up.
- RecipeHelper's task to use SevenUI's look in its sidebars follows this one, in RecipeHelper's project.

**Tests:** `pickers` and `audit`, then the full run. The new scenarios run on the Computational Exchange (`Stages.ComputationalExchange`) and open the dialog from the stage's own Wandering CHEF, not a spawned MealPrep (Jacob, 2026-11-24). They check its layout and shoot both looks, with `FlatPanels` off putting the game's look back.
**Manual check:** crafting a real recipe with the mouse and with a gamepad, with RecipeHelper's sidebars beside it.

**Release point:** a feature release, 1.11.0.

### Phase M: tier shades on icons and in the world (21 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| M1 | Outline items in the world in SevenUI's tier shades | 8 h | Jacob's answer on principle 5 |
| M2 | Recolor item icons' outlines to SevenUI's tier shades | 13 h | none |

- M1 writes `highlightColor` and `CustomColor` on each pickup's `Highlight`, a local, visual-only component, found by polling `Highlight.readonlyHighlightList`. That steps past read-only game access, so ask Jacob before building: these two fields, or a hook on `Highlight.GetColor`. Its notes also leave open whether the colored particles change too, which pickups count, and whether it has its own setting.
- M2 recolors the rim painted into each icon once per item on the CPU and caches the result. Its first step runs the prototype over every item icon and lists the ones it gets wrong; then a mock-up per tier for Jacob to pick. Open: whether the rim keeps its shading, whether equipment and drones are in, and its setting.
- They are independent and can run in parallel, each on its own branch. Ask the two tasks' questions together, so their settings and scope match.

**Tests:** `pickers`, `panels` and `scoreboard`, then the full run. M1: one pickup per tier spawned in front of the player, each `Highlight.GetColor()` equal to SevenUI's shade, and the game's color with the setting off. M2: an icon's rim pixels match the shade, and are the original with the setting off.
**Manual check:** the outlines on a bright and a dark stage, the hover outline and the unaffordable grey (M1); the icons at the HUD's real sizes, with Hallowed Concepts' items and a modded item (M2).

**Release point:** a feature release, 1.13.0. Then Phase N.

### Phase N: the panels still in the game's look (16 h)

Found on 2026-11-24, when Jacob asked for other dialogs like the CHEF's. The picker suite opens every pick-an-item prefab from a Command cube, and logs "SevenUI leaves … in the game's look" for each panel it doesn't restyle. The remote operation panel isn't a pick-an-item panel, and SevenUI has no code for it. Panels nothing in the game opens (the drone cleanup panel, the cut Drone Upgrade Station's, the first trial blessing panel) stay out.

| # | Task | Est. | Depends on |
|---|---|---|---|
| N1 | Restyle the item pickers still in the game's look | 8 h | L1 |
| N2 | Restyle the Remote Operation drone picker | 8 h | J2 |

- N1 covers the Shrine of Rebirth's "Offer Item" (`RebirthPickerPanel`), the Charity Node's (`SolusVendorShrinePickerPanel-Variant`), the acolyte unlock on Champ Rush (`UnlockableAcolytePickerPanel`), the trial blessings (`TrialPotentialInitialPickerPanel`, `TrialPotentialBlessingPickerPanelB`) and Ultima's potential (`UltimalPotentialPickerPanel`). All are the game's `PickupPickerPanel`, but `PickupSource.For` turns them down: a different class, or buttons not straight under the main panel's content. The first step reads each prefab (UnityPy, `ror2-game-lookup` §4) and lists why, then extends `PickupSource` to the layouts that fit the picker design, and asks Jacob about any that don't. After L1, since the CHEF's `MealPrepPickerPanel` fails the same check and its fix may be shared.
- N2 is `RoR2.UI.RemoteOperationDronePickerPanel` (DLC3), which the game opens under the HUD while you are dead and spectating, unless Death is on (`CameraRigControllerSpectateControls`). It lists the drones you can pilot with their cost; undiscovered or unaffordable ones are black. It gets the scrappers' grid of dark slots and the pickers' header and Cancel; mock it up first. Read only: never call its `SetUser` or the spectate controls' open and close methods; the cheat command `remote_operation` opens it for tests.

**Tests:** `pickers`, then the full run. N1: each of these panels, opened from its Command cube as now, checked as styled (`CheckStyled`) instead of logged as left alone, and back in the game's look with `RestyleItemPickers` off. N2: the panel opened with `remote_operation` after the player dies, its grid and header checked and both looks shot.
**Manual check:** each N1 panel at its own interactable where it can be reached (Shrine of Rebirth, a Charity Node, the acolyte unlock, a trial, the Veil of Memory); N2 by dying with drones out, with the mouse and a gamepad.

**Release point:** a feature release, 1.14.0. Then Phase G.

## Tasks added after 1.10.1 (Phase O)

Three bugs were triaged on 2026-12-02, and two more, seen as a client of a modded host, were filed the same day (O4, O5). They run right after Phase L, before M and N, as bugs come before features.

### Phase O: bugs (18 h)

| # | Task | Est. | Depends on |
|---|---|---|---|
| O1 | Barrier on full-size ally cards is the player bar's height, not its share | 3 h | none |
| O2 | Equal spacing between Karma's dashes | 2 h | none |
| O3 | The Functional Coupler's deck moves inside the equipment slot | 8 h | none |
| O4 | A player's ally card shows a drone's name | 3 h | O1 |
| O5 | The dialog band stays after "the host has ended the game" | 2 h | none |

- O1: the flat styles' barrier is `FlatSprite.TopStrip`, a sliced sprite whose 6 px top border stays that tall on any bar (`FlatHealthStyles.StripBar`), and the ally cards share the player bar's styles. Size the ally card's strip to the share it has on the player bar, by the barrier image's `pixelsPerUnitMultiplier` if the game leaves it alone, else a style copy switched as `SetCompact` does.
- O2: `KarmaRow.Layout` places the dashes at fractional pixels, so the 2 px gaps draw as 1 to 3. Lay them out on whole screen pixels, as the shared ally bar's segments are.
- O3: the game's 1.5.1 moved the survivor displays over the skills (Seeker's Tranquility count, Operator's queue), which may now meet the deck above the equipment slot. Jacob chose a redesign on 2026-12-02 (design D3, "SevenUI Functional Coupler in the equipment slot"; the task's notes have the sizes): the deck moves inside the slot, with a pip per equipment along the top left, the swap keys at the top right and the next equipment in a round badge at the bottom left, with a cooldown ring. Nothing hangs over the utility area any more. Open: a cap on the pips, and the swap animation. Check the original overlap as Seeker and Operator before and after.
- O4: seen as a client of a modded host (Jacob's screenshot, 2026-12-02): another player's full-size card read "Healing Drone". Guess: the game reuses ally cards and renames one only when its ally changes and has a body, while `AllyCardsStyler.ShowTier` writes drone names and never writes a player's back, so a drone's card reused for a player with no body (dead, or not yet synced on a client) keeps the drone's name. Branches from O1, which edits `AllyCardsStyler` too.
- O5: seen as a client of a modded host: the dialog's dark band stayed on screen until restart after the host-ended dialog. `DialogBoxStyler.AddBand` puts the band on the root canvas, outside the dialog, and `Forget` never destroys it when the game destroys the dialog; most dialogs' root canvas dies with them, which hid it.

**Tests:** `ally_portraits` and `panels` (which holds the dialog scenarios), then the full run. O1: a full-size ally card given barrier, its strip's height over its bar's within a pixel of the player bar's. O2: with Karma on, every gap between dashes the same number of screen pixels. O3: `next_equipment_deck_swaps` and `equipment_deck_keys_clear_of_drones` adapted: every part of the deck inside the slot's rect, the pips' count and fill, the badge showing the next equipment, the ring and grey while recharging, and the game's alternate slot back with `FlatPanels` off. O4: a drone's card reused for a stand-in player with no body shows the player's name (host-side; a client-only cause can't be tested). O5: a dialog on a canvas that outlives it, destroyed, leaves no band.
**Manual check:** an ally card with barrier beside the player bar (O1); the Karma row at 1440p and 1080p (O2); swapping with a Coupler as Seeker and Operator, and MUL-T's Retool (O3); as a client of a modded host, a teammate dying with drones changing hands (O4), and the host ending the run, then rejoining (O5).

**Release point:** a feature release, 1.12.0, since O3 changes how the deck looks. Then Phase M.

## Phase G: large design jobs (81 h)

| # | Task | Est. | Depends on | Status |
|---|---|---|---|---|
| G1 | New icons for Drifter's display and the Radar Scanner | 13 h | C1 | Not started; after Phase N |
| G2 | A background for each item picker | 34 h | D1, E3, J2 | Not started; after Phase N |
| G3 | Restyle the character select screen | 34 h | D6 | Not started; after Phase N |

- G1 follows C1 so the icons are drawn at the display's final size.
- G2 follows D1, E3 and J2 so the backgrounds are designed for every picker state, including the empty one, and for both scrappers in their shared design. Split it into one subtask per picker once the designs are agreed, as its notes say.
- G3 is last. It is the only task outside a run, so it needs a controller that isn't tied to a HUD. D6 gives the first dialog styling that may carry over.
- Each is its own release.

**Start early:** the lists and mock-ups for G1, G2 and G3 need no code changes, so they can be made at any time while Phases A to M are in progress.

## What the tests can't cover

These stay with Jacob, at the phase's manual check:
- Anything as a client of an unmodded host (D4 reads synced health; D2 reads synced buffs). The runner hosts the run, and extra players are stand-ins on the host, so nothing is tested as a client.
- How smooth the hover feels (B4): a scenario can time it but not judge it.
- Whether the look is right, for every mock-up-led task (E, G, I2, I3, J, L, M) and every new screenshot, and whether text is readable over a bright background (H3). The tests check sizes and places, not taste.
