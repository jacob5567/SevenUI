using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.Navigation;
using RoR2.UI;
using UnityEngine;

namespace SevenUI.Tests
{
    // Not checks: sets up each part of the HUD SevenUI restyles and saves a screenshot of it twice, in SevenUI's look and
    // with the mod's settings off, for comparing. They run with the checks, or alone with mod_test --mod SevenUI --suite
    // screenshots; the runner logs where the files went. Tooltips need the pointer, so they aren't shot. The
    // survivor shots turn the player into each survivor that adds HUD elements of its own, and skip the ones whose
    // expansion the player doesn't have.
    internal static class ScreenshotScenarios
    {
        // Long enough for new HUD objects, restyling and the switch between looks to settle, and short enough that a
        // pickup notification or damage numbers are still showing.
        private const float SettleSeconds = 0.5f;
        private const float AllyCardSeconds = 1.5f;
        private const int AllyCount = 2;
        // The ally marker shots: two drones this far ahead of the player, this far up and apart, one at this share of its
        // health (under the game's low-health line); then one killed this far up, shot at these waits as it falls.
        private const float MarkerDroneDistance = 6f;
        private const float MarkerDroneHeight = 2f;
        private const float MarkerDroneSpread = 1.8f;
        private const float MarkerAimDrop = 0.5f;
        private const float MarkerHurtFraction = 0.15f;
        private const float MarkerDeadHeight = 12f;
        private const float MarkerDeadAimDrop = 3f;
        private static readonly float[] MarkerDeadShots = { 0.1f, 0.25f };
        // With the strips' animations skipped, a moment for the panel to settle before the shot.
        private const float TrialObjectivesSeconds = 0.5f;
        private const string TrialTokenPrefix = "QUEST_TRIAL_";
        // The game ignores a new pickup for its first half second (GenericPickupController.waitDuration).
        private const float PickupWaitSeconds = 0.6f;
        private const float PickupTimeout = 5f;
        // The teleporter's boss takes a while to arrive once the event starts.
        private const float BossTimeout = 45f;
        private const int ShownKarma = 4;
        // Shares of the boss's health, leaving it at the canvas's 62%.
        private const float FirstBossHit = 0.3f;
        private const float SecondBossHit = 0.08f;
        // Enough for the drones and the chest, at any difficulty or stage count the tests reach.
        private const int Money = 2000;
        private const float BarrierFraction = 0.4f;
        // Enough Personal Shield Generators for the shield to take a good share of the bar; it fills after a few seconds
        // out of danger.
        private const int ShieldStacks = 3;
        private const float ShieldTimeout = 15f;
        private const float LowHealthFraction = 0.25f;
        private static readonly float[] DamageHits = { 24f, 180f, 1350f, 26000f };
        // Each stack of BoostHp adds 10% to max health (what the game gives bosses for theirs), so the biggest hit
        // shows as thousands without killing the monster.
        private const int BoostHpStacks = 500;
        // Far enough back that the Beetle Queen doesn't fill the view, and the numbers are spread across it.
        private const float DamageNumberStandDistance = 14f;
        private const float DamageNumberSpread = 2.5f;
        // A hit takes at most this share of the monster's health, so it shows its number without killing outright.
        private const float HitHealthShare = 0.9f;
        // Meters between the Lemurians in a row.
        private const float InstakillSpacing = 3f;
        private const float TeleportSettleSeconds = 0.2f;
        // A monster's own state machine, and long enough for the Beetle Queen's 4-second spawn.
        private const string BodyStateMachine = "Body";
        private const float SpawnTimeout = 10f;
        // For finding open ground for the Beetle Queen: a few directions with a clear view from about her stand
        // distance, measured from her middle (about 4 m up, and as wide).
        private const int ViewDirections = 16;
        private const int MaxGroundSamples = 64;
        private const float StandDistanceStep = 2f;
        private const int StandDistanceSteps = 3;
        private const float ViewBlockerMargin = 2f;
        private const float MonsterMiddleHeight = 4f;
        private const float MonsterRadius = 4f;
        // The same values as the runner's StandBefore, which this predicts.
        private const float EyeHeight = 1.6f;
        private const float FeetLift = 0.2f;
        private const float GroundSearchAbove = 15f;
        private const float GroundSearchBelow = 40f;
        // Long enough for the new body's HUD overlays to be made and restyled.
        private const float NewBodySeconds = 2f;
        // Half of Void Fiend's corruption, so the meter shows a level and not empty.
        private const float VoidFiendCorruption = 50f;
        // How hurt the Lemurian Drifter bags is, as a fraction of its health: low enough to show as low on the bar.
        private const float MonsterHealthFraction = 0.2f;
        // DebugToolkit's switch for the combat directors, and how long the killed monsters take to go.
        private const string NoEnemies = "no_enemies";
        private const float ClearSeconds = 1f;

        public static IEnumerable<Scenario> All()
        {
            yield return Shot("hud", Hud);
            yield return DrifterBagIconCatalog.Scenario();
            yield return Shot("barrier_and_low_health", BarrierAndLowHealth);
            yield return Shot("full_health_and_shield", FullHealthAndShield);
            yield return Shot("cooldowns", Cooldowns);
            yield return Shot("ntormat_pages", NtormatPages);
            yield return Shot("eclipse_and_karma", EclipseAndKarma);
            yield return Shot("interaction_prompt", InteractionPrompt);
            yield return Shot("lunar_pod_prompt", LunarPodPrompt);
            yield return Shot("tutorial_popups", TutorialPopupsShown);
            yield return Shot("pickup_notification", PickupNotification);
            yield return Shot("trial_objectives", TrialObjectives);
            yield return Shot("ally_cards", AllyCards);
            yield return Shot("damage_numbers", DamageNumbers);
            yield return Shot("instakills", Instakills);
            yield return Survivor("railgunner", GameNames.Railgunner);
            yield return Survivor("void_fiend", GameNames.VoidFiend, AddCorruption);
            yield return Survivor("seeker", GameNames.Seeker);
            yield return Survivor("drone_tech", GameNames.DroneTech);
            yield return Survivor("drifter", GameNames.Drifter);
            yield return Survivor("acolyte", GameNames.Acolyte);
            // Turns the player into Operator like the survivor shots, so it runs here with them: in the panels suite the
            // item icon checks after them found no icons on the item bar.
            yield return Shot("operator_display_fits_slots", OperatorDisplayFitsSlots);
            // The same for Drifter's display of what it carries, which the game hangs from the same area.
            yield return Shot("drifter_bag_display_matches_game", DrifterBagDisplayMatchesGame);
            yield return Shot("drifter_bag_slams", DrifterBagSlams);
            yield return Shot("ally_world_markers", AllyWorldMarkers);
            yield return Shot("ping_icon_fixes", PingIconFixes);
            yield return Shot("feature_icons", FeatureIcons);
            yield return Shot("world_item_outlines", WorldItemOutlines);
            yield return Shot("remote_operation_panel", RemoteOperationPanel);
            // Starts the teleporter, which changes the stage, so it goes last.
            yield return new Scenario(2, "boss_bar", Stages.TitanicPlains, BossBar);
        }

        private static Scenario Shot(string name, System.Func<Harness, IEnumerator> run) =>
            new Scenario(1, name, Stages.TitanicPlains, run);

        private static Scenario Survivor(string name, string body, System.Action<CharacterBody> setUp = null) =>
            Shot($"survivor_{name}", h => AsSurvivor(h, body, setUp));

        // Turns the player into the survivor, shoots the HUD with its own elements, and turns the player back at
        // cleanup.
        private static IEnumerator AsSurvivor(Harness h, string bodyName, System.Action<CharacterBody> setUp)
        {
            yield return TurnInto(h, bodyName, setUp);
            yield return h.AimAway();
            yield return h.CaptureLooks();
        }

        // Turns the player into the survivor (Harness.TurnInto: skipped without the body or its expansion, turned back
        // at cleanup), then lets the new body settle.
        public static IEnumerator TurnInto(Harness h, string bodyName, System.Action<CharacterBody> setUp = null)
        {
            yield return h.TurnInto(bodyName);
            setUp?.Invoke(Harness.LocalBody);
            yield return h.Wait(NewBodySeconds);
        }

        // Operator's (DroneTech) display of queued drones above the row is fitted so its widest slot is a skill slot wide; skipped without its
        // expansion.
        // It is checked and shot under each combination of the tight margins and the level HUD, which move the row.
        private static IEnumerator OperatorDisplayFitsSlots(Harness h)
        {
            yield return TurnInto(h, GameNames.DroneTech);
            foreach (LayoutCombo combo in LayoutCombos)
            {
                yield return SetLayout(h, combo);
                yield return h.ExpectDroneDisplayFitsSlots();
                yield return h.CaptureLooks(combo.Label);
            }
            yield return SetLayout(h, LayoutCombos[0]);
        }

        // Tight margins and the level HUD, each on or off; the first is the defaults.
        internal readonly struct LayoutCombo
        {
            public readonly string Label;
            public readonly bool TightMargins;
            public readonly bool LevelHud;

            public LayoutCombo(string label, bool tightMargins, bool levelHud)
            {
                Label = label;
                TightMargins = tightMargins;
                LevelHud = levelHud;
            }
        }

        internal static readonly LayoutCombo[] LayoutCombos =
        {
            new LayoutCombo("tight_level", true, true),
            new LayoutCombo("tight_nolevel", true, false),
            new LayoutCombo("loose_level", false, true),
            new LayoutCombo("loose_nolevel", false, false)
        };

        // The kinds Drifter's card is also checked for under the other combinations; the rest only under the defaults.
        private static readonly string[] AllLayoutKinds = { GameNames.SmallChest, GameNames.ShrineOfChance };

        internal static IEnumerator SetLayout(Harness h, LayoutCombo combo)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.TightMargins, combo.TightMargins);
            h.SetConfig(settings.LevelHud, combo.LevelHud);
            yield return h.Wait(SevenUIChecks.LookSwitchSeconds);
        }

        // Drifter grabs several interactables in turn with her Repossess skill, as the game does: each shows its overlay
        // (arrow, portrait, name and health bar) above the row's right end, which is checked to keep the game's size and
        // shot in both looks (all five kinds under the defaults, SmallChest and ShrineOfChance also under the other
        // combinations of tight margins and level HUD), before she empties the bag with the skill that replaces Repossess. Kinds that can't be
        // spawned or grabbed are skipped, but at least one must be grabbed. Skipped without Drifter's expansion.
        private static IEnumerator DrifterBagDisplayMatchesGame(Harness h)
        {
            // Checks the game's own display, which the bag panel hides.
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, false);
            yield return TurnInto(h, GameNames.Drifter);
            CharacterBody body = Harness.LocalBody;
            DrifterBagController bag = body.GetComponent<DrifterBagController>();
            if (!bag) throw h.Fail("the Drifter has no DrifterBagController");
            GenericSkill repossess = DrifterBag.FindRepossess(h, body);
            h.OnCleanup(() =>
            {
                if (bag && bag.bagFull)
                {
                    bag.ResetBaggedObject();
                }
            });

            List<string> grabbed = new List<string>();
            List<string> skipped = new List<string>();
            foreach (string kind in DrifterBag.Kinds)
            {
                SpecialObjectAttributes target = null;
                yield return DrifterBag.Spawn(h, kind, found => target = found);
                if (!target)
                {
                    skipped.Add($"{kind}: nothing the bag takes spawned");
                    continue;
                }
                SpecialObjectAttributes spawned = target;
                h.OnCleanup(() => DrifterBag.Discard(spawned));

                string problem = null;
                yield return DrifterBag.Grab(h, repossess, bag, target, reason => problem = reason);
                if (problem != null)
                {
                    skipped.Add($"{kind}: {problem}");
                    yield return DrifterBag.Empty(h, repossess, bag);
                    DrifterBag.Discard(target);
                    continue;
                }
                h.Log($"bagged {kind} (\"{target.bestName}\")");
                int combos = System.Array.IndexOf(AllLayoutKinds, kind) >= 0 ? LayoutCombos.Length : 1;
                for (int i = 0; i < combos; i++)
                {
                    yield return SetLayout(h, LayoutCombos[i]);
                    // Shot first, so a failing check still leaves the pictures to compare.
                    yield return h.CaptureLooks($"{kind}_{LayoutCombos[i].Label}");
                    yield return h.ExpectBagDisplayMatchesGame();
                }
                yield return SetLayout(h, LayoutCombos[0]);
                grabbed.Add(kind);
                yield return DrifterBag.Empty(h, repossess, bag);
                DrifterBag.Discard(target);
            }
            foreach (string reason in skipped)
            {
                h.Log($"skipped {reason}");
            }
            if (grabbed.Count == 0)
            {
                throw h.Fail($"Drifter grabbed none of the {DrifterBag.Kinds.Length} kinds: {string.Join("; ", skipped)} {h.Diagnosis()}");
            }
        }

        // Drifter slams what she carries with her primary until it breaks, each step shot in both looks: a Small Chest
        // from full durability, after the first slam, at the low durability where the game draws its low-health marks on
        // the bar, and as it breaks and empties the bag; then a Lemurian, hurt to low health before she bags it, slammed
        // until it dies. The bag display's bar must follow each, with the low-health marks on only at low durability (a
        // body's marks come only from the viewer's low-health items, so the Lemurian's stay off), and the display must go
        // once the bag is empty. Skipped without Drifter's expansion.
        private static IEnumerator DrifterBagSlams(Harness h)
        {
            // The shots show the bag panel; the checks read the game's display under it, which keeps working.
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, true);
            yield return TurnInto(h, GameNames.Drifter);
            CharacterBody body = Harness.LocalBody;
            DrifterBagController bag = body.GetComponent<DrifterBagController>();
            if (!bag) throw h.Fail("the Drifter has no DrifterBagController");
            GenericSkill repossess = DrifterBag.FindRepossess(h, body);
            h.OnCleanup(() =>
            {
                if (bag && bag.bagFull)
                {
                    bag.ResetBaggedObject();
                }
            });

            SpecialObjectAttributes chest = null;
            yield return DrifterBag.Spawn(h, GameNames.SmallChest, found => chest = found);
            if (!chest) throw h.Fail($"no {GameNames.SmallChest} spawned for the bag {h.Diagnosis()}");
            SpecialObjectAttributes spawned = chest;
            h.OnCleanup(() => DrifterBag.Discard(spawned));
            string problem = null;
            yield return DrifterBag.Grab(h, repossess, bag, chest, reason => problem = reason);
            if (problem != null) throw h.Fail($"Drifter couldn't bag the {GameNames.SmallChest}: {problem} {h.Diagnosis()}");
            int full = chest.maxDurability;
            h.Log($"bagged the {GameNames.SmallChest} at {chest.durability}/{full} durability");
            yield return h.AimAway();
            yield return DrifterBag.ExpectBar(h, chest, null, full <= DrifterBag.LowDurability, "chest at full durability");
            yield return h.CaptureLooks("chest_full");

            yield return DrifterBag.Slam(h, body, () => chest.durability < full, "the chest's first slam");
            yield return DrifterBag.ExpectBar(h, chest, null, chest.durability <= DrifterBag.LowDurability, "chest after one slam");
            yield return h.CaptureLooks("chest_hit");

            yield return DrifterBag.Slam(h, body, () => chest.durability <= DrifterBag.LowDurability, "the chest's low durability");
            yield return DrifterBag.ExpectBar(h, chest, null, true, "chest at low durability");
            yield return h.CaptureLooks("chest_low");

            yield return DrifterBag.Slam(h, body, () => !bag.bagFull, "the chest breaking");
            // Shot first, so a display left behind is in the picture.
            yield return h.CaptureLooks("chest_broken");
            yield return DrifterBag.ExpectCardGone(h, "chest broken");

            // The stage's own monsters would be grabbed in its place if nearer her aim, so they are stopped and cleared.
            h.Cmd($"{NoEnemies} 1");
            h.OnCleanup(() => h.Cmd($"{NoEnemies} 0"));
            h.Cmd(Commands.KillAll);
            yield return h.Wait(ClearSeconds);
            CharacterBody monster = null;
            yield return h.Spawned<CharacterBody>($"{Commands.SpawnAi} {GameNames.ExecutableMonster} 1", found => monster = found);
            h.OnCleanup(() =>
            {
                if (monster && monster.healthComponent && monster.healthComponent.alive)
                {
                    monster.healthComponent.Suicide();
                }
            });
            // A new body gets its inventory from its master a moment after it appears.
            yield return h.Until(() => monster && monster.inventory, "the Lemurian's inventory");
            // It climbs out of the ground first, which Repossess can't grab, then would wander off out of her aim.
            EntityStateMachine monsterBody = EntityStateMachine.FindByCustomName(monster.gameObject, BodyStateMachine);
            yield return h.Until(() => !monster || !monsterBody || monsterBody.IsInMainState(), "the Lemurian out of the ground",
                SpawnTimeout);
            foreach (RoR2.CharacterAI.BaseAI ai in monster.master.GetComponents<RoR2.CharacterAI.BaseAI>())
            {
                ai.enabled = false;
            }
            // Server state; the runner is the host. Low, so a slam or two kills it before it can break out.
            monster.healthComponent.Networkhealth = monster.healthComponent.fullHealth * MonsterHealthFraction;
            string monsterName = Util.GetBestBodyName(monster.gameObject);
            // Put in the bag the way Repossess's last state does: what's checked is the display and the slams, and the
            // real grab never reached a monster in a test (StandBefore left her tens of meters off, and once lost it).
            if (!monster || !monster.healthComponent.alive) throw h.Fail($"the Lemurian was gone before Drifter could bag it {h.Diagnosis()}");
            yield return DrifterBag.Put(h, body, bag, monster.gameObject, monsterName);
            yield return h.AimAway();
            yield return DrifterBag.ExpectBar(h, null, monster, false, "Lemurian at low health");
            yield return h.CaptureLooks("monster_low");

            yield return DrifterBag.Slam(h, body, () => !monster || !monster.healthComponent.alive || !bag.bagFull, "the Lemurian dying");
            if (monster && monster.healthComponent.alive) throw h.Fail($"the Lemurian broke out of the bag alive {h.Diagnosis()}");
            yield return h.CaptureLooks("monster_killed");
            yield return DrifterBag.ExpectCardGone(h, "Lemurian killed");
        }

        // The game's markers over allies in the world (NPCPositionIndicator, which Nameplate drives): two drones ahead
        // of the player as Commando, one badly hurt (the critically hurt icon), then off screen (the arrow at the
        // screen's edge, in both looks), then one killed (the dead mark, shown while its body falls). Logs where each
        // ally is on the screen, for cropping.
        // The objects shot by PingIconFixes, left to right; each is spawned where the console puts it, beside the
        // player, who steps this far sideways between them and then this far back to shoot the row.
        private static readonly string[] PingRowCards =
        {
            GameNames.Printer, GameNames.Multishop, GameNames.SmallChest, GameNames.Barrel, GameNames.EquipmentBarrel,
        };
        private const float PingRowSpread = 4f;
        private const float PingRowBack = 9f;
        private const float PingRowLift = 1f;
        private const float PingRowAimHeight = 1.5f;
        private const float PingRowRevealSeconds = 30f;
        // OpenGround's checks: the eye height looked along, how far ahead must be clear, how far above and below each
        // spot the ground is looked for, how far it may rise or fall, and how many directions are tried.
        private const float PingRowEyeHeight = 1.6f;
        private const float PingRowClear = 16f;
        private const float PingRowProbe = 4f;
        private const float PingRowMaxRise = 2f;
        private const int PingRowDirections = 16;

        // Pings of a printer and of a multishop terminal (white, not ColoredPingChat's yellow), then Radar Scanner markers
        // over a row of a printer, a multishop, a chest, a barrel and an equipment barrel (the barrels drawn smaller than
        // the even size), shot from a few meters back so the icons show above the objects.
        private static IEnumerator PingIconFixes(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, false);
            CharacterBody player = Harness.LocalBody;
            Vector3 start = player.footPosition;
            Vector3 forward = OpenGround(start);
            yield return h.AimAt(start + forward * PingRowBack + Vector3.up * PingRowEyeHeight);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            List<GameObject> row = new List<GameObject>();
            List<SpecialObjectAttributes> wholes = new List<SpecialObjectAttributes>();
            for (int i = 0; i < PingRowCards.Length; i++)
            {
                h.Teleport(start + right * ((i - (PingRowCards.Length - 1) / 2f) * PingRowSpread) + Vector3.up * PingRowLift);
                yield return h.Wait(SettleSeconds);
                SpecialObjectAttributes spawned = null;
                yield return DrifterBag.Spawn(h, PingRowCards[i], found => spawned = found);
                if (!spawned) throw h.Fail($"{PingRowCards[i]} spawned nothing");
                h.OnCleanup(() => DrifterBag.Discard(spawned));
                // The spawn finds whichever new part the bag takes first; the whole object's attributes are on its root.
                GameObject root = spawned.transform.root.gameObject;
                SpecialObjectAttributes whole = root.GetComponent<SpecialObjectAttributes>();
                if (!whole) whole = spawned;
                row.Add(root);
                wholes.Add(whole);
            }
            h.Teleport(start - forward * PingRowBack + Vector3.up * PingRowLift);
            yield return h.Wait(SettleSeconds);
            Vector3 middle = row[row.Count / 2].transform.position;
            yield return h.AimAt(middle + Vector3.up * PingRowAimHeight);

            PingerController pinger = player.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            SpecialObjectAttributes multishop = wholes[1];
            yield return h.Until(() => multishop.childSpecialObjectAttributes.Count > 0,
                () => $"terminals linked to {row[1].name}", SettleSeconds * 10f);
            GameObject terminalTarget = multishop.childSpecialObjectAttributes[0].gameObject;
            foreach ((string label, GameObject target) in new[] { ("ping_printer", row[0]), ("ping_multishop", terminalTarget) })
            {
                // The ping names the shop's item, so wait for it (pinging before then throws in other mods' hooks).
                ShopTerminalBehavior terminal = target.GetComponent<ShopTerminalBehavior>();
                yield return h.Until(() => !terminal || terminal.CurrentPickup().pickupIndex.isValid,
                    () => $"an item in {target.name}", SettleSeconds * 10f);
                pinger.SetCurrentPing(new PingerController.PingInfo
                {
                    active = true, origin = target.transform.position, normal = Vector3.up,
                    targetNetworkIdentity = target.GetComponent<UnityEngine.Networking.NetworkIdentity>(),
                });
                yield return h.Wait(SettleSeconds);
                yield return h.Screenshot(label);
            }
            pinger.SetCurrentPing(new PingerController.PingInfo { active = false });

            foreach (GameObject target in row)
            {
                ChestRevealer.RevealedObject.RevealObject(target, PingRowRevealSeconds);
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("radar_row");
        }

        // The printers, by the tier each takes, and two paid objects for the cost font (a chest's money, a lunar pod's
        // coins), shot by FeatureIcons.
        private static readonly string[] FeatureRowCards =
        {
            GameNames.Printer, GameNames.Printer + "Large", GameNames.Printer + "Military", GameNames.Printer + "Wild",
            GameNames.SmallChest, GameNames.LunarPod,
        };
        // Dropped items shot by FeatureIcons: one per tier (white, green, red, boss, lunar), then a temporary and an
        // ethereal copy of a white item, then a lunar coin.
        private static readonly string[] FeatureTierItems = { GameNames.Syringe, "Feather", "Behemoth", GameNames.Knurl, "LunarDagger" };
        private const float FeatureItemSpread = 1.6f;

        // The new icons in the world, for checking by eye: Radar Scanner markers over the four printers (each with the
        // square of the tier it takes), a chest and a lunar pod (their costs in Barlow with SevenUI's coin), then over a
        // row of dropped items (the bag's gem in each tier, the temporary hourglass, the ethereal mark, the lunar coin).
        private static IEnumerator FeatureIcons(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, false);
            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, true);
            CharacterBody player = Harness.LocalBody;
            Vector3 start = player.footPosition;
            Vector3 forward = OpenGround(start);
            yield return h.AimAt(start + forward * PingRowBack + Vector3.up * PingRowEyeHeight);
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            List<SpecialObjectAttributes> objects = new List<SpecialObjectAttributes>();
            for (int i = 0; i < FeatureRowCards.Length; i++)
            {
                h.Teleport(RowSlot(start, right, i, FeatureRowCards.Length, PingRowSpread));
                yield return h.Wait(SettleSeconds);
                SpecialObjectAttributes spawned = null;
                yield return DrifterBag.Spawn(h, FeatureRowCards[i], found => spawned = found);
                if (!spawned) throw h.Fail($"{FeatureRowCards[i]} spawned nothing");
                h.OnCleanup(() => DrifterBag.Discard(spawned));
                objects.Add(spawned);
            }
            yield return ShootRow(h, start, forward, objects.Select(o => o.transform.root.gameObject).ToList(), "printers_and_costs");
            foreach (SpecialObjectAttributes spawned in objects)
            {
                DrifterBag.Discard(spawned);
            }

            PickupIndex white = PickupCatalog.FindPickupIndex(ItemCatalog.FindItemIndex(GameNames.Syringe));
            List<UniquePickup> pickups = FeatureTierItems
                .Select(name => new UniquePickup(PickupCatalog.FindPickupIndex(ItemCatalog.FindItemIndex(name)))).ToList();
            pickups.Add(new UniquePickup(white) { decayValue = 1f });
            pickups.Add(new UniquePickup(white) { isRental = true });
            pickups.Add(new UniquePickup(PickupCatalog.FindPickupIndex(RoR2Content.MiscPickups.LunarCoin.miscPickupIndex)));
            List<GameObject> drops = new List<GameObject>();
            for (int i = 0; i < pickups.Count; i++)
            {
                h.Teleport(RowSlot(start, right, i, pickups.Count, FeatureItemSpread));
                yield return h.Wait(SettleSeconds);
                GenericPickupController pickup = h.SpawnPickup(GameNames.Syringe);
                pickup.Network_pickupState = pickups[i];
                h.OnCleanup(() =>
                {
                    if (pickup) Object.Destroy(pickup.gameObject);
                });
                drops.Add(pickup.gameObject);
            }
            yield return ShootRow(h, start, forward, drops, "dropped_items");
        }

        // A row of dropped pickups, one per tier and an equipment, shot three ways for picking a look: the game's
        // outlines, SevenUI's shades on the outlines only, and on the outlines and particles.
        private static IEnumerator WorldItemOutlines(Harness h)
        {
            CharacterBody player = Harness.LocalBody;
            Vector3 start = player.footPosition;
            Vector3 forward = OpenGround(start);
            yield return h.AimAt(start + forward * PingRowBack + Vector3.up * PingRowEyeHeight);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            List<PickupIndex> pickups = WorldOutlineChecks.TierPickups();
            List<GameObject> drops = new List<GameObject>();
            for (int i = 0; i < pickups.Count; i++)
            {
                h.Teleport(RowSlot(start, right, i, pickups.Count, FeatureItemSpread));
                yield return h.Wait(SettleSeconds);
                GenericPickupController pickup = h.SpawnPickup(GameNames.Syringe);
                pickup.Network_pickupState = new UniquePickup(pickups[i]);
                h.OnCleanup(() =>
                {
                    if (pickup) Object.Destroy(pickup.gameObject);
                });
                drops.Add(pickup.gameObject);
            }
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            foreach ((bool outlines, bool particles, string label) in new[]
                     { (false, false, "game"), (true, false, "outlines"), (true, true, "outlines_and_particles") })
            {
                h.SetConfig(SevenUIPlugin.Settings.WorldItemOutlines, outlines);
                h.SetConfig(SevenUIPlugin.Settings.WorldItemParticles, particles);
                h.Teleport(start - forward * WorldOutlineBack + Vector3.up * PingRowLift);
                yield return h.Wait(SettleSeconds);
                Vector3 middle = Vector3.zero;
                foreach (GameObject drop in drops)
                {
                    middle += drop.transform.position / drops.Count;
                }
                yield return h.AimAt(middle);
                yield return h.Wait(SettleSeconds * 2f);
                yield return h.Screenshot(label);
            }
        }
        private const float WorldOutlineBack = 4.5f;
        // The Remote Operation drone picker in the game's look, opened with the game's cheat command (the panel is
        // otherwise shown while dead and spectating), with money for some drones and not others, for the mockup. Its
        // hierarchy is logged for the restyle.
        private static IEnumerator RemoteOperationPanel(Harness h)
        {
            h.Cmd($"{Commands.GiveMoney} {RemoteOperationMoney}");
            h.Cmd(RemoteOperationCommand);
            RoR2.UI.RemoteOperationDronePickerPanel panel = null;
            yield return h.Until(() => panel = Object.FindObjectOfType<RoR2.UI.RemoteOperationDronePickerPanel>(), "the Remote Operation panel");
            h.OnCleanup(() =>
            {
                if (panel) Object.Destroy(panel.gameObject);
            });
            yield return h.Wait(SettleSeconds * 2f);
            System.Text.StringBuilder tree = new System.Text.StringBuilder();
            DescribeTree(panel.transform, 0, tree);
            h.Log($"Remote Operation panel:\n{tree}");
            yield return h.Screenshot("game");
        }
        private const string RemoteOperationCommand = "remote_operation";
        private const int RemoteOperationMoney = 60;

        private static void DescribeTree(Transform node, int depth, System.Text.StringBuilder output)
        {
            RectTransform rect = node as RectTransform;
            string components = string.Join(",", node.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            string text = node.GetComponent<TMPro.TMP_Text>() is TMPro.TMP_Text t ? $" \"{t.text}\" {t.fontSize}" : "";
            output.Append(' ', depth * 2).Append(node.name).Append(node.gameObject.activeSelf ? "" : " (off)")
                .Append(rect ? $" {rect.rect.size}" : "").Append(" [").Append(components).Append(']').Append(text).AppendLine();
            if (depth > 8) return;
            foreach (Transform child in node)
            {
                DescribeTree(child, depth + 1, output);
            }
        }


        // A direction, of a few around the player, with open and roughly level ground ahead for the rows and nothing in
        // the way of the view back over them; the player's own if none is.
        private static Vector3 OpenGround(Vector3 start)
        {
            Vector3 own = Vector3.ProjectOnPlane(Harness.LocalBody.transform.forward, Vector3.up).normalized;
            Vector3 eye = start + Vector3.up * PingRowEyeHeight;
            for (int step = 0; step < PingRowDirections; step++)
            {
                Vector3 forward = Quaternion.AngleAxis(step * 360f / PingRowDirections, Vector3.up) * own;
                if (Physics.Linecast(eye - forward * PingRowBack, eye + forward * PingRowClear, LayerIndex.world.mask)) continue;
                bool level = true;
                foreach (float distance in new[] { -PingRowBack, PingRowClear / 2f, PingRowClear })
                {
                    Vector3 spot = start + forward * distance;
                    level &= Physics.Raycast(spot + Vector3.up * PingRowProbe, Vector3.down, out RaycastHit hit,
                                 PingRowProbe * 2f, LayerIndex.world.mask) && Mathf.Abs(hit.point.y - start.y) < PingRowMaxRise;
                }
                if (level) return forward;
            }
            return own;
        }

        // Where the player stands to spawn the i-th of a row of count, this far apart, centered on start.
        private static Vector3 RowSlot(Vector3 start, Vector3 right, int i, int count, float spread) =>
            start + right * ((i - (count - 1) / 2f) * spread) + Vector3.up * PingRowLift;

        // Steps back from the row, turns the Radar Scanner's markers on over it and shoots it.
        private static IEnumerator ShootRow(Harness h, Vector3 start, Vector3 forward, List<GameObject> row, string label)
        {
            h.Teleport(start - forward * PingRowBack + Vector3.up * PingRowLift);
            yield return h.Wait(SettleSeconds);
            Vector3 middle = Vector3.zero;
            foreach (GameObject target in row)
            {
                middle += target.transform.position / row.Count;
                ChestRevealer.RevealedObject.RevealObject(target, PingRowRevealSeconds);
            }
            yield return h.AimAt(middle + Vector3.up * PingRowAimHeight);
            yield return h.Wait(SettleSeconds * 2f);
            yield return h.Screenshot(label);
        }

        private static IEnumerator AllyWorldMarkers(Harness h)
        {
            yield return TurnInto(h, GameNames.Commando);
            yield return Allies.SetAsideOwn(h);
            List<CharacterMaster> drones = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, 2, drones);
            CharacterBody player = Harness.LocalBody;
            Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 ahead = player.footPosition + forward * MarkerDroneDistance + Vector3.up * MarkerDroneHeight;
            CharacterBody healthy = drones[0].GetBody();
            CharacterBody hurt = drones[1].GetBody();
#pragma warning disable CS0618
            TeleportHelper.TeleportBody(healthy, ahead - right * MarkerDroneSpread);
            TeleportHelper.TeleportBody(hurt, ahead + right * MarkerDroneSpread);
#pragma warning restore CS0618
            yield return h.AimAt(ahead + Vector3.down * MarkerAimDrop);
            // Something puts a summoned drone's health back to full (a health set once was gone by the shot), so it is
            // held low each frame up to the shot. Server state; the runner is the host.
            for (float held = 0f; held < SettleSeconds; held += Time.deltaTime)
            {
                h.SetHealthFraction(hurt, MarkerHurtFraction);
                yield return null;
            }
            h.SetHealthFraction(hurt, MarkerHurtFraction);
            LogScreenPositions(h, healthy, hurt);
            yield return h.Screenshot("alive_and_hurt");

            yield return h.AimAway();
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks("off_screen");
            Allies.Remove(drones);

            // A drone falls when killed and is destroyed when it lands, so this one dies high up, shot as it falls.
            List<CharacterMaster> falling = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, 1, falling);
            CharacterBody doomed = falling[0].GetBody();
            Vector3 high = player.footPosition + forward * MarkerDroneDistance + Vector3.up * MarkerDeadHeight;
#pragma warning disable CS0618
            TeleportHelper.TeleportBody(doomed, high);
#pragma warning restore CS0618
            yield return h.AimAt(high + Vector3.down * MarkerDeadAimDrop);
            yield return h.Wait(SettleSeconds);
            doomed.healthComponent.Suicide();
            foreach (float seconds in MarkerDeadShots)
            {
                yield return h.Wait(seconds);
                LogScreenPositions(h, doomed);
                yield return h.Screenshot($"dead_{seconds:0.00}");
            }
        }

        private static void LogScreenPositions(Harness h, params CharacterBody[] bodies)
        {
            CameraRigController rig = CameraRigController.readOnlyInstancesList.FirstOrDefault(r => r && r.localUserViewer != null);
            Camera camera = rig ? rig.sceneCam : null;
            if (!camera) return;
            foreach (CharacterBody body in bodies)
            {
                if (!body) continue;
                Vector3 point = camera.WorldToScreenPoint(body.corePosition);
                h.Log($"marker drone {body.name} at screen ({point.x:0}, {Screen.height - point.y:0}) from the top left, " +
                      $"{point.z:0.0} m away, health {body.healthComponent.combinedHealthFraction:0.00}");
            }
        }

        // A server method; the runner is the host.
        private static void AddCorruption(CharacterBody body)
        {
            VoidSurvivorController controller = body.GetComponent<VoidSurvivorController>();
            if (controller)
            {
                controller.AddCorruption(VoidFiendCorruption);
            }
        }

        // A spread of item tiers with stacks, a shield, an equipment and money: most of the HUD at once.
        private static IEnumerator Hud(Harness h)
        {
            GiveItemSpread(h);
            h.Cmd($"{Commands.GiveItem} {GameNames.PersonalShield} 2");
            h.Cmd($"{Commands.GiveEquipment} {GameNames.Fruit}");
            h.Cmd($"{Commands.GiveMoney} {Money}");
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        private static IEnumerator NtormatPages(Harness h)
        {
            yield return h.GiveNtormat();
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // One item of each main tier, and a stack of a common one, none that changes the player or the others.
        internal static void GiveItemSpread(Harness h)
        {
            List<ItemDef> given = new List<ItemDef>();
            System.Func<ItemDef, bool> held = TestItems.HeldBy(Harness.LocalBody.inventory, given);
            foreach (ItemTier tier in new[] { ItemTier.Tier1, ItemTier.Tier2, ItemTier.Tier3, ItemTier.Lunar, ItemTier.Boss,
                         ItemTier.VoidTier1 })
            {
                string item = Harness.ItemOfTier(tier, candidate => TestItems.ChangesOthers(candidate, held));
                if (item != null)
                {
                    given.Add(ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(item)));
                    h.Cmd($"{Commands.GiveItem} {item} {(tier == ItemTier.Tier1 ? 4 : 1)}");
                }
            }
        }

        // Full health with a full shield beside it on the bar, where the two meet.
        // Healed first: health regenerates far slower than the timeout from what an earlier scenario may have left.
        private static IEnumerator FullHealthAndShield(Harness h)
        {
            h.Cmd($"{Commands.GiveItem} {GameNames.PersonalShield} {ShieldStacks}");
            h.SetHealthFraction(Harness.LocalBody, 1f);
            HealthComponent health = Harness.LocalBody.healthComponent;
            yield return h.Until(() => health && health.shield > 0f && health.shield >= health.fullShield &&
                                       health.health >= health.fullHealth, "full health and a full shield", ShieldTimeout);
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        private static IEnumerator BarrierAndLowHealth(Harness h)
        {
            h.Cmd($"{Commands.GiveItem} {GameNames.PersonalShield} 1");
            yield return h.Wait(SettleSeconds);
            CharacterBody body = Harness.LocalBody;
            HealthComponent health = body.healthComponent;
            h.SetHealthFraction(body, LowHealthFraction);
            // Healed again after, so the next scenario on the stage starts at full health.
            h.OnCleanup(() =>
            {
                if (body)
                {
                    h.SetHealthFraction(body, 1f);
                }
            });
            // A server method; the runner is the host. Barrier decays, so the screenshots follow at once.
            health.AddBarrier(health.fullCombinedHealth * BarrierFraction);
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // Spending a stock starts the skill recharging, which shows the cooldown cover and number.
        private static IEnumerator Cooldowns(Harness h)
        {
            h.Cmd($"{Commands.GiveEquipment} {GameNames.Fruit}");
            SkillLocator skills = Harness.LocalBody.skillLocator;
            foreach (GenericSkill skill in new[] { skills.secondary, skills.utility, skills.special })
            {
                if (skill && skill.stock > 0)
                {
                    skill.DeductStock(skill.stock);
                }
            }
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        private static IEnumerator InteractionPrompt(Harness h)
        {
            // The game shows no action for a chest the player can't afford.
            h.Cmd($"{Commands.GiveMoney} {Money}");
            PurchaseInteraction chest = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.SmallChest}", found => chest = found);
            yield return h.StandBefore(chest.gameObject);
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // A cost in lunar coins, with the top left's coins in the same shot. The coins are the profile's own; without
        // one the game shows no action.
        private static IEnumerator LunarPodPrompt(Harness h)
        {
            NetworkUser user = NetworkUser.readOnlyLocalPlayersList.FirstOrDefault();
            if (!user || user.lunarCoins < 1) throw h.Skip("the profile has no lunar coin, which the Lunar Pod's prompt needs");
            PurchaseInteraction pod = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.LunarPod}", found => pod = found);
            yield return h.StandBefore(pod.gameObject);
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // The game shows the sprint popup after half a minute without sprinting, and the equipment popup on a first
        // equipment, each once per profile; here they are turned on directly, and off at cleanup unless the game has
        // destroyed them.
        private static IEnumerator TutorialPopupsShown(Harness h)
        {
            HUDTutorialController tutorials = SevenUIChecks.HudRoot(h).GetComponentInChildren<HUDTutorialController>(true);
            if (!tutorials) throw h.Skip("the HUD has no tutorial popups");
            GameObject[] shown = { tutorials.sprintTutorialObject, tutorials.equipmentTutorialObject };
            foreach (GameObject popup in shown.Where(popup => popup))
            {
                popup.SetActive(true);
            }
            h.OnCleanup(() =>
            {
                foreach (GameObject popup in shown.Where(popup => popup))
                {
                    popup.SetActive(false);
                }
            });
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // Walking onto a pickup picks it up, which shows its notification.
        private static IEnumerator PickupNotification(Harness h)
        {
            string item = Harness.ItemOfTier(ItemTier.Tier3) ?? Harness.ItemOfTier(ItemTier.Tier1);
            ItemIndex index = ItemCatalog.FindItemIndex(item);
            Inventory inventory = Harness.LocalBody.inventory;
            int before = inventory.GetItemCountPermanent(index);
            GenericPickupController pickup = h.SpawnPickup(item);
            yield return h.Wait(PickupWaitSeconds);
            h.Teleport(pickup.transform.position);
            yield return h.Until(() => inventory.GetItemCountPermanent(index) > before, $"the player picking up {item}", PickupTimeout);
            yield return h.ExpectNotificationAsCanvas(GameColors.ToCanvas(PickupCatalog.GetPickupDef(PickupCatalog.FindPickupIndex(index)).baseColor));
            yield return h.Wait(SettleSeconds);
            yield return h.CaptureLooks();
        }

        // The Winnowing's trial objectives on the panel, those on the standard strip and those with a progress bar.
        private static IEnumerator TrialObjectives(Harness h)
        {
            var objectives = TestObjectives.Tokens.Where(token => token.StartsWith(TrialTokenPrefix))
                .Select(token => (TestObjectives.Text(token), typeof(TestObjectiveTracker), 0f))
                .Concat(ObjectiveScenarios.TrialObjectives());
            (List<TestObjectiveSource> sources, System.Action _) = TestObjectives.Show(h, objectives.ToList());
            yield return TestObjectives.SkipStripAnimations(h, sources);
            yield return h.Wait(TrialObjectivesSeconds);
            yield return h.CaptureLooks();
        }

        private static IEnumerator AllyCards(Harness h)
        {
            yield return Allies.BuyDrones(h, AllyCount);
            yield return h.Wait(AllyCardSeconds);
            yield return h.ExpectAllyCardsAsCanvas();
            yield return h.AimAway();
            yield return h.CaptureLooks();
        }

        // Hits from small to tens of thousands, some critical, so the numbers show digits, K and the crit mark.
        private static IEnumerator DamageNumbers(Harness h)
        {
            CharacterBody monster = null;
            yield return h.Spawned<CharacterBody>($"{Commands.SpawnAi} {GameNames.ToughMonster} 1", found => monster = found);
            // A new body gets its inventory from its master a moment after it appears.
            yield return h.Until(() => monster && monster.inventory, "the Beetle Queen's inventory");
            // She digs up out of the ground for her first seconds, with her middle below it, so no spot can see her.
            EntityStateMachine body = EntityStateMachine.FindByCustomName(monster.gameObject, BodyStateMachine);
            yield return h.Until(() => !monster || !body || body.IsInMainState(), "the Beetle Queen out of the ground",
                SpawnTimeout);
            // Server methods; the runner is the host.
            monster.inventory.GiveItemPermanent(RoR2Content.Items.BoostHp, BoostHpStacks);
            Vector3 spot = OpenSpot(Harness.LocalBody.footPosition, MonsterMiddleHeight, MonsterRadius);
            yield return HitAndShoot(h, monster, spot, "sevenui");
            h.SetConfig(SevenUIPlugin.Settings.MonospaceDamageNumbers, false);
            yield return HitAndShoot(h, monster, spot, "vanilla");
        }

        // The monster appears wherever the game finds room, which can leave no clear view of it, and wanders between
        // the shots. So it is put on open ground before each shot (OpenSpot), and the player stands before it from
        // there.
        private static IEnumerator HitAndShoot(Harness h, CharacterBody monster, Vector3 spot, string look)
        {
            TeleportHelper.TeleportBody(monster, spot, forceOutOfVehicle: false);
            yield return h.Wait(TeleportSettleSeconds);
            yield return h.StandBefore(monster, DamageNumberStandDistance);
            Hit(monster);
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot(look);
        }

        // Somewhere the player can see the monster from its stand distance: the stage's player spawn points, then an
        // even sample of its ground nodes, each put on the ground, then where the player stands. The first with a
        // stand spot the runner's StandBefore would accept wins. Earlier scenarios can leave the player in a dip,
        // where every spot around is behind terrain. A monster's middle and radius are from its feet; a low one is
        // hidden by rocks a tall one shows over.
        private static Vector3 OpenSpot(Vector3 fallback, float middleHeight, float radius)
        {
            List<Vector3> candidates = SpawnPoint.readOnlyInstancesList.Where(point => point)
                .Select(point => point.transform.position).ToList();
            // Read-only: positions only, no pathing and no random picks.
            NodeGraph graph = SceneInfo.instance ? SceneInfo.instance.groundNodes : null;
            if (graph)
            {
                int count = graph.GetNodeCount();
                int step = Mathf.Max(1, count / MaxGroundSamples);
                for (int i = 0; i < count; i += step)
                {
                    if (graph.GetNodePosition(new NodeGraph.NodeIndex(i), out Vector3 position) &&
                        FindGround(position, out RaycastHit ground))
                    {
                        candidates.Add(ground.point);
                    }
                }
            }
            foreach (Vector3 candidate in candidates)
            {
                if (ClearViews(candidate, middleHeight, radius)) return candidate;
            }
            return fallback;
        }

        // Ground under a point, searched tall as the runner does.
        private static bool FindGround(Vector3 point, out RaycastHit ground)
        {
            return Physics.Raycast(point + Vector3.up * GroundSearchAbove, Vector3.down, out ground,
                GroundSearchAbove + GroundSearchBelow, LayerIndex.world.mask);
        }

        // Whether some stand spot has ground and a clear line from eye height to the monster's middle, as the
        // runner's StandBefore checks: nearest ring first, anything inside the monster's own space ignored.
        private static bool ClearViews(Vector3 spot, float middleHeight, float radius)
        {
            Vector3 target = spot + Vector3.up * middleHeight;
            Bounds around = new Bounds(target, Vector3.one * radius * 2f);
            around.Expand(ViewBlockerMargin);
            for (int ring = 0; ring < StandDistanceSteps; ring++)
            {
                float distance = radius + DamageNumberStandDistance + ring * StandDistanceStep;
                for (int i = 0; i < ViewDirections; i++)
                {
                    Vector3 candidate = target + Quaternion.Euler(0f, i * 360f / ViewDirections, 0f) * Vector3.forward * distance;
                    if (!FindGround(candidate, out RaycastHit ground)) continue;
                    Vector3 eye = ground.point + Vector3.up * (FeetLift + EyeHeight);
                    Vector3 toTarget = target - eye;
                    bool blocked = false;
                    foreach (RaycastHit hit in Physics.RaycastAll(eye, toTarget.normalized, toTarget.magnitude,
                                 LayerIndex.world.mask))
                    {
                        if (around.Contains(hit.point)) continue;
                        blocked = true;
                        break;
                    }
                    if (!blocked) return true;
                }
            }
            return false;
        }

        // Server methods, as the runner is the host, which sends each hit's number to every player. A number appears
        // where the hit landed, so the hits land in a row on the monster's near side: one at its middle would be
        // hidden inside it.
        private static void Hit(CharacterBody monster)
        {
            if (!monster || !monster.healthComponent) return;
            Vector3 eye = Harness.LocalBody.inputBank.aimOrigin;
            Vector3 toward = Vector3.ProjectOnPlane(eye - monster.corePosition, Vector3.up).normalized;
            Vector3 across = Vector3.Cross(Vector3.up, toward);
            Vector3 front = monster.corePosition + toward * (monster.radius + 1f);
            for (int i = 0; i < DamageHits.Length; i++)
            {
                monster.healthComponent.TakeDamage(new DamageInfo
                {
                    attacker = Harness.LocalBody.gameObject,
                    damage = Mathf.Min(DamageHits[i], monster.healthComponent.combinedHealth * HitHealthShare),
                    crit = i % 2 == 1,
                    position = front + across * ((i - (DamageHits.Length - 1) / 2f) * DamageNumberSpread),
                    procCoefficient = 0f,
                    damageColorIndex = DamageColorIndex.Default,
                });
            }
        }

        // Lost Seer's Lenses' instakills, on a row of Lemurians with one hit each, normal hits and crits in turn,
        // each with the lenses' burst of fake crit numbers.
        private static IEnumerator Instakills(Harness h)
        {
            LensInstakills.GiveLenses(h);
            yield return InstakillAndShoot(h, "sevenui");
            h.SetConfig(SevenUIPlugin.Settings.MonospaceDamageNumbers, false);
            yield return InstakillAndShoot(h, "vanilla");
        }

        // Each instakill kills its Lemurian, so each look gets a new row. The player stands before the row's middle
        // and the row runs across the view.
        private static IEnumerator InstakillAndShoot(Harness h, string look)
        {
            List<CharacterBody> monsters = new List<CharacterBody>();
            yield return LensInstakills.SpawnLemurians(h, DamageHits.Length, monsters);
            CharacterBody middle = monsters[0];
            if (!middle) throw h.Fail("the first Lemurian died before it was hit");
            Vector3 spot = OpenSpot(Harness.LocalBody.footPosition, middle.corePosition.y - middle.footPosition.y,
                middle.radius);
            TeleportHelper.TeleportBody(middle, spot, forceOutOfVehicle: false);
            yield return h.Wait(TeleportSettleSeconds);
            yield return h.StandBefore(middle, DamageNumberStandDistance);
            Vector3 toward = Vector3.ProjectOnPlane(Harness.LocalBody.inputBank.aimOrigin - spot, Vector3.up).normalized;
            Vector3 across = Vector3.Cross(Vector3.up, toward);
            for (int i = 0; i < monsters.Count; i++)
            {
                if (!monsters[i]) continue;
                // Health for the bigger hits' numbers, as on the Beetle Queen.
                monsters[i].inventory.GiveItemPermanent(RoR2Content.Items.BoostHp, BoostHpStacks);
                Vector3 place = spot + across * ((i - (monsters.Count - 1) / 2f) * InstakillSpacing);
                TeleportHelper.TeleportBody(monsters[i], place, forceOutOfVehicle: false);
            }
            yield return h.Wait(TeleportSettleSeconds);
            for (int i = 0; i < monsters.Count; i++)
            {
                LensInstakills.Hit(monsters[i], DamageHits[i], i % 2 == 1);
            }
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot(look);
        }

        // The longest Eclipse name with Karma on, in the run info.
        private static IEnumerator EclipseAndKarma(Harness h)
        {
            RunSetUp.SetDifficulty(h, DifficultyIndex.Eclipse8);
            RunSetUp.SetKarma(h, ShownKarma);
            yield return h.ExpectDifficultyAndKarmaShown(ShownKarma);
            yield return h.CaptureLooks();
        }

        private static IEnumerator BossBar(Harness h)
        {
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            if (!teleporter) throw h.Skip("this stage has no teleporter");
            yield return h.Interact(teleporter.gameObject);
            HUDBossHealthBarController boss = null;
            yield return h.Until(
                () =>
                {
                    boss = Object.FindObjectOfType<HUDBossHealthBarController>();
                    return boss && boss.container && boss.container.activeInHierarchy;
                },
                "the teleporter's boss and its health bar", BossTimeout);
            yield return h.ExpectBossRowFilled(boss);
            yield return h.ExpectChargeRow();
            yield return h.AimAway();
            // Most of the health left, as on the canvas. The trail follows each hit within a moment.
            HitBoss(boss, FirstBossHit);
            yield return h.ExpectHealthTrail(boss, true);
            yield return h.ExpectHealthTrail(boss, false);
            HitBoss(boss, SecondBossHit);
            yield return h.CaptureLooks();
        }

        // Takes a share of the boss group's health off its first living member, past its armor.
        private static void HitBoss(HUDBossHealthBarController boss, float share)
        {
            BossGroup group = boss.currentBossGroup;
            CharacterMaster master = group && group.combatSquad
                ? group.combatSquad.readOnlyMembersList.FirstOrDefault(member => member && member.GetBody())
                : null;
            CharacterBody body = master ? master.GetBody() : null;
            if (!body) return;
            body.healthComponent.TakeDamage(new DamageInfo
            {
                attacker = Harness.LocalBody.gameObject,
                damage = group.totalMaxObservedMaxHealth * share,
                damageType = DamageType.BypassArmor,
                position = body.corePosition,
                procCoefficient = 0f,
                damageColorIndex = DamageColorIndex.Default,
            });
        }
    }
}
