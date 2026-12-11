using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace SevenUI.Tests
{
    // SevenUI's object icons (ObjectIcons): on Drifter's bag card (BagIconsStyler), on a ping and on a Radar Scanner marker
    // (PingIcons), each shown for the object's kind, and the game's icon back with its setting off. Also the markers
    // drawn in the same style: the ground ping's pin (PingIcons), the screen-edge arrows (EdgeArrows) and the dead ally
    // mark and the drone upgrade arrow (AllyBadgeSprites).
    internal static class ObjectIconScenarios
    {
        private const string IconPrefix = "SevenUI_";
        private const float IconTimeout = 3f;
        private const string GameQuestionMarkKey = "RoR2/Base/Common/MiscIcons/texMysteryIcon.png";
        // A name SevenUI's icon list doesn't know, prefix or suffix.
        private const string UnlistedObjectName = "SevenUITestUnlisted";
        private const float RevealSeconds = 30f;
        private const float TintSettleSeconds = 0.2f;
        // The idle marker's fade between its two colors isn't a straight line in RGB (one frame measured 0.016 off it),
        // so this is loose; white, which the mod's own untinting would give, is far outside it.
        private const float TintTolerance = 0.03f;
        private const string TeleporterSprite = "TeleporterSprite";
        private const int MultishopTerminals = 3;
        private const string TerminalIcon = "terminal";
        private const string PinIcon = "ping_pin";
        // The enemy ping's reticle, and the game's crossed swords it replaces.
        private const string ReticleIcon = "ping_target";
        private const string EnemyGameSprite = "texAttackIcon";
        private const string MonsterBodyMachine = "Body";
        private const float MonsterSpawnTimeout = 10f;
        private const float PingSettleSeconds = 1f;
        private const string ArrowIcon = "edge_arrow";
        private const string DeadIcon = "dead_mark";
        private const string DroneUpgradeIcon = "drone_upgrade";
        // A combat, a healing and a utility drone (Gunner, Healing and Transport Drones), for Operator's queue.
        private static readonly string[] OperatorQueueMasters = { "Drone1Master", "Drone2Master", "HaulerDroneMaster" };
        private const float OperatorQueueTimeout = 5f;
        private const float OperatorAlignPixels = 1f;
        private static readonly Vector3[] OperatorCorners = new Vector3[4];
        private static readonly Vector2[] OperatorScreenCorners = new Vector2[4];
        // How far ahead of the player the ground is pinged.
        private const float GroundPingDistance = 5f;
        // The game destroys a dead drone's master a second after its death; well past that.
        private const float DeathTimeout = 5f;

        // What the bag grabs (DrifterBag.Kinds) and the icon each should show.
        private static readonly Dictionary<string, string> BagIcons = new Dictionary<string, string>
        {
            { GameNames.SmallChest, "chest" },
            { GameNames.Barrel, "barrel" },
            { GameNames.ShrineOfChance, "chance" },
            { GameNames.BrokenDrone, "drone" },
            { GameNames.LunarPod, "lunar" },
            { GameNames.Multishop, "multishop" },
        };

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "object_icons_bag", Stages.TitanicPlains, Bag);
            yield return new Scenario(1, "object_icons_bag_multishop", Stages.TitanicPlains, BagMultishop);
            yield return new Scenario(1, "object_icons_ping", Stages.TitanicPlains, Ping);
            yield return new Scenario(1, "object_icons_radar", Stages.TitanicPlains, Radar);
            yield return new Scenario(1, "object_icons_radar_game_kinds", Stages.TitanicPlains, RadarGameKinds);
            yield return new Scenario(1, "object_icons_teleporter", Stages.TitanicPlains, Teleporter);
            yield return new Scenario(1, "object_icons_teleporter_states", Stages.TitanicPlains, TeleporterStates);
            yield return new Scenario(1, "object_icons_copy_names", Stages.TitanicPlains, CopyNames);
            yield return new Scenario(1, "object_icons_names", Stages.TitanicPlains, Names);
            yield return new Scenario(1, "object_icons_ground_ping", Stages.TitanicPlains, GroundPing);
            yield return new Scenario(1, "object_icons_enemy_ping", Stages.TitanicPlains, EnemyPing);
            yield return new Scenario(1, "object_icons_edge_arrows", Stages.TitanicPlains, EdgeArrows);
            yield return new Scenario(1, "object_icons_dead_mark", Stages.TitanicPlains, DeadMark);
            yield return new Scenario(1, "object_icons_question_mark", Stages.TitanicPlains, QuestionMark);
            yield return new Scenario(1, "object_icons_item_tier", Stages.TitanicPlains, ItemTier);
            yield return new Scenario(1, "object_icons_item_kinds", Stages.TitanicPlains, ItemKinds);
            yield return new Scenario(1, "object_icons_printer_ping", Stages.TitanicPlains, PrinterPing);
            yield return new Scenario(1, "object_icons_drone_upgrade", Stages.TitanicPlains, DroneUpgrade);
            yield return new Scenario(1, "object_icons_operator_queue", Stages.TitanicPlains, OperatorQueue);
            yield return new Scenario(1, "object_icons_world_outlines", Stages.TitanicPlains, WorldOutlines);
        }

        // As Drifter: each kind grabbed shows its icon on the bag card; with DrifterBagIcons off the card shows the
        // game's icon, and its own again when turned back on.
        // A stage's own copies of a prefab are named "<prefab> (1)" and so on; they get the prefab's icon, not that of
        // a shorter prefix (ShrineCombatCollective (1) once showed the Shrine of Combat's icon).
        private static readonly (string Name, string Key)[] CopyNameCases =
        {
            ("ShrineCombatCollective (1)", "collective"),
            ("ShrineCombatCollective (12)(Clone)", "collective"),
            ("Geode (2)", "geode"),
            ("ShrineCombat (1)", "combat"),
            ("Chest1 (3)", "chest"),
            ("Barrel1(Clone)", "barrel"),
            ("Barrel1 (a)", null),
        };

        // The objects drawn from the alternates page (2026-12-07), and the ones sent to the question mark or another
        // object's icon. Each name maps to its key, and each key's icon is in the DLL.
        private static readonly (string Name, string Key)[] NameCases =
        {
            ("GLPressurePlate", "plate"),
            ("Sconce", "sconce"),
            ("PortalDialerButton", "dialer"),
            ("LunarCauldron, WhiteToGreen(Clone)", "lunarcauldron"),
            ("LunarCauldron, GreenToRed Variant", "lunarcauldron"),
            ("HallowedCauldron2", "hallowcauldron"),
            ("PageDieCauldron", "hallowcauldron"),
            ("MoonBatteryMass", "pillar"),
            ("SurvivorPodBatteryPanel", "pod"),
            ("TripleDroneShop", "droneshop"),
            ("TripleDroneShopTerminal(Clone)", "drone"),
            ("FrogInteractable", "frog"),
            ("NewtStatue (1)", "newt"),
            ("GLPressurePlate 3", "plate"),
            ("Access Codes Node 1", "node"),
            ("NewtStatueWaterfall", "newt"),
            ("NewtStatueCaveWall", "newt"),
            ("NewtStatueShipParts", "newt"),
            ("PortalShop(Clone)", "portal"),
            ("PortalArena", "portal"),
            ("DeepVoidPortal", "portal"),
            ("PM DestinationPortal", "portal"),
            ("TrialGong", "gong"),
            ("VendingMachineProjectile(Clone)", "vending"),
            ("ChefWok, WhitesAndGreens", "wok"),
            ("InfiniteTowerSafeWardAwaitingInteraction", "focus"),
            ("NullSafeWard", "cellvent"),
            ("ChampRushAltar", "altar"),
            ("DeepVoidPortalBattery", "voidsignal"),
            ("CoinSlotStatue", "coffer"),
            ("CoinSlotStatue_SH_PostBossPuzzle", "coffer"),
            ("PowerPedestal_Cube", "matrix"),
            ("PowerCubeVaultSecret", "matrix"),
            ("PowerPedestal_Orb", "ocular"),
            ("PowerPyramidVault", "sentry"),
            ("Access Codes Node", "node"),
            ("AccessCodesNodeON", "node"),
            ("GoldshoresBeacon", "geode"),
            ("FriendUnitUnlockInteractable", "unknown"),
            ("DroneScrapper(Clone)", "dronescrapper"),
            ("Scrapper(Clone)", "scrapper"),
            // The Charity Node, on the scrapper's model, isn't one (Jacob, 2026-12-10).
            ("SolusVendorShrine(Clone)", "unknown"),
            ("DrifterBagChest", "unknown"),
            ("ChaosModeActivator", "unknown"),
            ("LockedMage", "unknown"),
            ("TreebotUnlockInteractable", "unknown"),
            ("WakeStop", null),
            ("Scrapper", "scrapper"),
            ("HallowedGroupPotentialPickup", "hallowpot"),
            // The printers, by the tier each takes; a modded "Duplicator..." gets the plain printer.
            ("Duplicator(Clone)", ObjectIcons.Tinted(ObjectIcons.PrinterIcon, Palette.Text)),
            ("DuplicatorLarge", ObjectIcons.Tinted(ObjectIcons.PrinterIcon, Palette.CountUncommon)),
            ("DuplicatorMilitary", ObjectIcons.Tinted(ObjectIcons.PrinterIcon, Palette.CountLegendary)),
            ("DuplicatorWild", ObjectIcons.Tinted(ObjectIcons.PrinterIcon, Palette.CountBoss)),
            ("DuplicatorModded", ObjectIcons.PrinterIcon),
        };

        private static IEnumerator CopyNames(Harness h)
        {
            CheckNames(h, CopyNameCases, false);
            yield break;
        }

        private static IEnumerator Names(Harness h)
        {
            CheckNames(h, NameCases, true);
            yield break;
        }

        private static void CheckNames(Harness h, (string Name, string Key)[] cases, bool checkTextures)
        {
            foreach ((string name, string expected) in cases)
            {
                GameObject probe = new GameObject(name);
                string key;
                try
                {
                    key = ObjectIcons.KeyFor(probe);
                }
                finally
                {
                    Object.Destroy(probe);
                }
                if (key != expected) throw h.Fail($"\"{name}\" got icon {key ?? "none"}, expected {expected ?? "none"}");
                if (checkTextures && key != null && !ObjectIcons.Texture(key)) throw h.Fail($"the {key} icon is missing from the DLL");
                h.Log($"\"{name}\" -> {key ?? "none"}");
            }
        }

        private static IEnumerator Bag(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagIcons, true);
            yield return ScreenshotScenarios.TurnInto(h, GameNames.Drifter);
            CharacterBody body = Harness.LocalBody;
            DrifterBagController bag = body.GetComponent<DrifterBagController>();
            if (!bag) throw h.Fail("the Drifter has no DrifterBagController");
            GenericSkill repossess = DrifterBag.FindRepossess(h, body);
            h.OnCleanup(() =>
            {
                if (bag && bag.bagFull) bag.ResetBaggedObject();
            });
            int checkedKinds = 0;
            bool toggled = false;
            foreach (string kind in DrifterBag.Kinds)
            {
                SpecialObjectAttributes spawned = null;
                yield return DrifterBag.Spawn(h, kind, found => spawned = found);
                if (!spawned)
                {
                    h.Log($"{kind} spawned nothing the bag takes; skipped");
                    continue;
                }
                h.OnCleanup(() => DrifterBag.Discard(spawned));
                string problem = null;
                yield return DrifterBag.Grab(h, repossess, bag, spawned, reason => problem = reason);
                if (problem != null)
                {
                    h.Log($"{kind} not grabbed: {problem}");
                    DrifterBag.Discard(spawned);
                    continue;
                }
                string expected = IconPrefix + BagIcons[kind];
                yield return h.Until(() => CardTexture(h) == expected,
                    () => $"the bag card showing {expected} for {spawned.name}, not {CardTexture(h)} {h.Diagnosis()}", IconTimeout);
                checkedKinds++;
                if (!toggled)
                {
                    toggled = true;
                    h.SetConfig(SevenUIPlugin.Settings.DrifterBagIcons, false);
                    yield return h.Until(() => CardTexture(h) != null && !CardTexture(h).StartsWith(IconPrefix),
                        () => $"the game's icon on the bag card with DrifterBagIcons off, not {CardTexture(h)}", IconTimeout);
                    h.SetConfig(SevenUIPlugin.Settings.DrifterBagIcons, true);
                    yield return h.Until(() => CardTexture(h) == expected,
                        () => $"{expected} on the bag card with DrifterBagIcons back on, not {CardTexture(h)}", IconTimeout);
                }
                yield return DrifterBag.Empty(h, repossess, bag);
                DrifterBag.Discard(spawned);
            }
            if (checkedKinds == 0) throw h.Skip("nothing could be put in the Drifter's bag");
            h.Log($"{checkedKinds} of {DrifterBag.Kinds.Length} kinds checked on the bag card");
        }

        // As Drifter: grabbing a multishop takes the whole shop (MultiShopController makes its terminals children of the
        // shop's SpecialObjectAttributes), and the card shows the multishop icon; a ping of one terminal shows the
        // single-terminal icon. Logs the shop's mass and durability.
        private static IEnumerator BagMultishop(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagIcons, true);
            yield return ScreenshotScenarios.TurnInto(h, GameNames.Drifter);
            CharacterBody body = Harness.LocalBody;
            DrifterBagController bag = body.GetComponent<DrifterBagController>();
            if (!bag) throw h.Fail("the Drifter has no DrifterBagController");
            GenericSkill repossess = DrifterBag.FindRepossess(h, body);
            h.OnCleanup(() =>
            {
                if (bag && bag.bagFull) bag.ResetBaggedObject();
            });

            SpecialObjectAttributes spawned = null;
            yield return DrifterBag.Spawn(h, GameNames.Multishop, found => spawned = found);
            if (!spawned) throw h.Skip($"{GameNames.Multishop} spawned nothing the bag takes");
            h.OnCleanup(() => DrifterBag.Discard(spawned));
            SpecialObjectAttributes shop = spawned.transform.root.GetComponent<SpecialObjectAttributes>();
            if (!shop || !shop.GetComponent<MultiShopController>())
            {
                throw h.Fail($"the multishop's root {spawned.transform.root.name} has no SpecialObjectAttributes or MultiShopController");
            }
            yield return h.Until(() => shop.childSpecialObjectAttributes.Count >= MultishopTerminals,
                () => $"{MultishopTerminals} terminals linked to {shop.name}, not {shop.childSpecialObjectAttributes.Count}", IconTimeout);

            // One terminal on its own (a ping) shows the single-terminal icon, not the whole shop's.
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            GameObject terminal = shop.childSpecialObjectAttributes[0].gameObject;
            NetworkIdentity identity = terminal.GetComponent<NetworkIdentity>();
            if (!identity) throw h.Fail($"{terminal.name} has no NetworkIdentity to ping");
            // The ping names the terminal's item, so wait for it: pinging before then throws in other mods' ping
            // hooks (PingChat).
            ShopTerminalBehavior shopTerminal = terminal.GetComponent<ShopTerminalBehavior>();
            yield return h.Until(() => shopTerminal && shopTerminal.CurrentPickup().pickupIndex.isValid,
                () => $"an item in {terminal.name}", IconTimeout);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = terminal.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
            });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = PingRenderer(terminal)) && renderer.sprite,
                () => $"a ping of {terminal.name} {h.Diagnosis()}", IconTimeout);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + TerminalIcon,
                () => $"the {TerminalIcon} icon on the ping of {terminal.name}, not {renderer.sprite.name}", IconTimeout);
            yield return null;
            string look = GamePingLook(renderer);
            if (look != null) throw h.Fail($"the ping of {terminal.name}: {look}");
            pinger.SetCurrentPing(new PingerController.PingInfo { active = false });

            string problem = null;
            yield return DrifterBag.Grab(h, repossess, bag, shop, reason => problem = reason);
            if (problem != null) throw h.Fail($"the whole multishop not grabbed: {problem}");
            string expected = IconPrefix + BagIcons[GameNames.Multishop];
            yield return h.Until(() => CardTexture(h) == expected,
                () => $"the bag card showing {expected} for {shop.name}, not {CardTexture(h)} {h.Diagnosis()}", IconTimeout);
            h.Log($"{shop.name} in the bag: mass {bag.baggedMass}, durability {shop.durability} of {shop.maxDurability}, " +
                  $"{shop.childSpecialObjectAttributes.Count} terminals");
            yield return DrifterBag.Empty(h, repossess, bag);
        }

        // A ping of a chest shows the chest icon, with its drop shadow, at the game's sprite's size; with PingIcons off,
        // the game's sprite. A barrel's icon is the same size as the chest's, though the game's barrel sprite is a third
        // of that.
        private static IEnumerator Ping(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            SpecialObjectAttributes chest = null;
            yield return DrifterBag.Spawn(h, GameNames.SmallChest, found => chest = found);
            if (!chest) throw h.Fail($"{GameNames.SmallChest} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(chest));
            GameObject target = chest.transform.root.gameObject;
            NetworkIdentity identity = target.GetComponent<NetworkIdentity>();
            if (!identity) throw h.Fail($"{target.name} has no NetworkIdentity to ping");

            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            // As AttemptPing does on a hit, without aiming: the host owns its ping.
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = target.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
            });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = PingRenderer(target)) && renderer.sprite,
                () => $"a ping of {target.name} {h.Diagnosis()}", IconTimeout);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + "chest",
                () => $"the chest icon on the ping, not {renderer.sprite.name}", IconTimeout);
            Sprite icon = renderer.sprite;
            if (!ObjectIcons.HasShadow(icon.texture)) throw h.Fail($"the ping's icon ({icon.texture.name}) has no drop shadow");
            yield return h.Screenshot("ping_shadow");

            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's icon on the ping with PingIcons off, not {renderer.sprite.name}", IconTimeout);
            float sizeError = Mathf.Abs(renderer.sprite.bounds.size.x - icon.bounds.size.x);
            if (sizeError > 0.001f * icon.bounds.size.x)
            {
                throw h.Fail($"the ping's icon is {icon.bounds.size.x:0.###} wide in the world, the game's " +
                             $"{renderer.sprite.bounds.size.x:0.###}");
            }
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + "chest",
                () => $"the chest icon on the ping with PingIcons back on, not {renderer.sprite.name}", IconTimeout);

            SpecialObjectAttributes barrel = null;
            yield return DrifterBag.Spawn(h, GameNames.Barrel, found => barrel = found);
            if (!barrel) throw h.Fail($"{GameNames.Barrel} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(barrel));
            GameObject barrelTarget = barrel.transform.root.gameObject;
            NetworkIdentity barrelIdentity = barrelTarget.GetComponent<NetworkIdentity>();
            if (!barrelIdentity) throw h.Fail($"{barrelTarget.name} has no NetworkIdentity to ping");
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = barrelTarget.transform.position, normal = Vector3.up, targetNetworkIdentity = barrelIdentity,
            });
            SpriteRenderer barrelRenderer = null;
            yield return h.Until(() => (barrelRenderer = PingRenderer(barrelTarget)) && barrelRenderer.sprite &&
                                       barrelRenderer.sprite.name == IconPrefix + "barrel",
                () => $"the barrel icon on a ping of {barrelTarget.name}, not " +
                      $"{(barrelRenderer && barrelRenderer.sprite ? barrelRenderer.sprite.name : "nothing")}", IconTimeout);
            float barrelError = Mathf.Abs(barrelRenderer.sprite.rect.width / barrelRenderer.sprite.pixelsPerUnit -
                                          icon.rect.width / icon.pixelsPerUnit);
            if (barrelError > 0.001f * icon.bounds.size.x)
            {
                throw h.Fail($"the barrel's icon is {barrelRenderer.sprite.rect.width / barrelRenderer.sprite.pixelsPerUnit:0.###} " +
                             $"wide in the world, the chest's {icon.rect.width / icon.pixelsPerUnit:0.###}");
            }
            h.Log($"barrel and chest icons both {icon.rect.width / icon.pixelsPerUnit:0.###} wide in the world");
        }

        // A Radar Scanner marker on a Shrine of Chance shows its icon, with its drop shadow (the reveal the scanner's pulse
        // makes, on one object).
        private static IEnumerator Radar(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, false);
            SpecialObjectAttributes shrine = null;
            yield return DrifterBag.Spawn(h, GameNames.ShrineOfChance, found => shrine = found);
            if (!shrine) throw h.Fail($"{GameNames.ShrineOfChance} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(shrine));
            GameObject target = shrine.transform.root.gameObject;
            ChestRevealer.RevealedObject.RevealObject(target, RevealSeconds);
            h.OnCleanup(() =>
            {
                if (target && target.GetComponent<ChestRevealer.RevealedObject>())
                {
                    Object.Destroy(target.GetComponent<ChestRevealer.RevealedObject>());
                }
            });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = MarkerRenderer(target)) && renderer.sprite,
                () => $"a radar marker on {target.name} {h.Diagnosis()}", IconTimeout);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + "chance",
                () => $"the Shrine of Chance icon on the radar marker, not {renderer.sprite.name}", IconTimeout);
            // The marker's prefab tints its sprite yellow; the icon carries its own color.
            if (renderer.color != Color.white) throw h.Fail($"the radar marker's icon is tinted {renderer.color}");
            if (!ObjectIcons.HasShadow(renderer.sprite.texture))
            {
                throw h.Fail($"the radar marker's icon ({renderer.sprite.texture.name}) has no drop shadow");
            }
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's icon on the radar marker with PingIcons off, not {renderer.sprite.name}", IconTimeout);
        }

        // With RadarGameKinds on, a radar marker shows only the kind the game's marker shows: the shrine icon on a Shrine
        // of Chance, the drone on a broken drone, the barrel on a barrel. Off, the shrine's own icon comes back; pings
        // keep their own icons throughout. Also checks the DLL has every icon a game marker sprite maps to.
        private static IEnumerator RadarGameKinds(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, true);
            foreach (KeyValuePair<string, string> pair in ObjectIcons.GameKindIcons)
            {
                if (!ObjectIcons.Texture(pair.Value)) throw h.Fail($"the {pair.Value} icon for {pair.Key} is missing from the DLL");
            }

            var cases = new (string Card, string Kind, string Own)[]
            {
                (GameNames.ShrineOfChance, "shrine", "chance"),
                (GameNames.BrokenDrone, "drone", "drone"),
                (GameNames.Barrel, "barrel", "barrel"),
            };
            SpriteRenderer shrineRenderer = null;
            foreach ((string card, string kind, string own) in cases)
            {
                SpecialObjectAttributes spawned = null;
                yield return DrifterBag.Spawn(h, card, found => spawned = found);
                if (!spawned) throw h.Fail($"{card} spawned nothing");
                h.OnCleanup(() => DrifterBag.Discard(spawned));
                GameObject target = spawned.transform.root.gameObject;
                ChestRevealer.RevealedObject.RevealObject(target, RevealSeconds);
                h.OnCleanup(() =>
                {
                    if (target && target.GetComponent<ChestRevealer.RevealedObject>())
                    {
                        Object.Destroy(target.GetComponent<ChestRevealer.RevealedObject>());
                    }
                });
                SpriteRenderer renderer = null;
                yield return h.Until(() => (renderer = MarkerRenderer(target)) && renderer.sprite &&
                                           renderer.sprite.name == IconPrefix + kind,
                    () => $"the {kind} icon on the radar marker of {target.name}, not " +
                          $"{(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} {h.Diagnosis()}", IconTimeout);
                h.Log($"{target.name}: radar marker shows {renderer.sprite.name} (its own icon is {own})");
                if (card == GameNames.ShrineOfChance) shrineRenderer = renderer;
            }

            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, false);
            yield return h.Until(() => shrineRenderer.sprite.name == IconPrefix + "chance",
                () => $"the Shrine of Chance icon on its radar marker with RadarGameKinds off, not {shrineRenderer.sprite.name}",
                IconTimeout);
            h.SetConfig(SevenUIPlugin.Settings.RadarGameKinds, true);
            yield return h.Until(() => shrineRenderer.sprite.name == IconPrefix + "shrine",
                () => $"the shrine icon on the radar marker with RadarGameKinds back on, not {shrineRenderer.sprite.name}",
                IconTimeout);
        }

        // The teleporter's marker, shown once the teleporter is found (made active here as discovery does), shows the
        // teleporter all in white, still tinted by the game by its charge state, with a drop shadow under it and its dot;
        // the game's icon with PingIcons off.
        private static IEnumerator Teleporter(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            if (!teleporter || !teleporter.teleporterPositionIndicator) throw h.Fail("the stage has no teleporter marker");
            GameObject marker = teleporter.teleporterPositionIndicator.gameObject;
            bool wasActive = marker.activeSelf;
            h.OnCleanup(() =>
            {
                if (marker) marker.SetActive(wasActive);
            });
            marker.SetActive(true);
            SpriteRenderer renderer = null;
            foreach (SpriteRenderer sprite in teleporter.teleporterChargeIndicatorController.iconSprites)
            {
                if (sprite && sprite.name == TeleporterSprite) renderer = sprite;
            }
            if (!renderer) throw h.Fail($"the teleporter marker has no {TeleporterSprite}");
            yield return h.Until(() => renderer.sprite && renderer.sprite.name == IconPrefix + "teleporter_mono",
                () => $"the white teleporter icon on its marker, not {(renderer.sprite ? renderer.sprite.name : "none")}", IconTimeout);
            yield return h.Wait(TintSettleSeconds);
            Color tint = teleporter.teleporterChargeIndicatorController.spriteBaseColor;
            if (renderer.color != tint && !teleporter.teleporterChargeIndicatorController.isPinged)
            {
                h.Log($"the marker's tint is {renderer.color}, the game's base color {tint} (it flashes while not charging)");
            }
            if (renderer.color == Color.white) throw h.Fail("the teleporter marker lost the game's tint");
            // Its red dot is a sprite of its own over the lines, which the game's tint doesn't reach.
            SpriteRenderer dot = TeleporterDot(renderer);
            if (!dot || !dot.sprite || dot.sprite.name != IconPrefix + "teleporter_dot")
            {
                throw h.Fail($"the red dot over the teleporter marker, not {(dot && dot.sprite ? dot.sprite.name : "none")}");
            }
            if (dot.color != Color.white) throw h.Fail($"the teleporter marker's dot is tinted {dot.color}");
            if (!ObjectIcons.HasShadow(renderer.sprite.texture) || !ObjectIcons.HasShadow(dot.sprite.texture))
            {
                throw h.Fail($"the teleporter marker ({renderer.sprite.texture.name}) or its dot ({dot.sprite.texture.name}) " +
                             "has no drop shadow");
            }
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's icon on the teleporter marker with PingIcons off, not {renderer.sprite.name}", IconTimeout);
            yield return h.Until(() => !TeleporterDot(renderer),
                () => "the teleporter marker's red dot gone with PingIcons off", IconTimeout);
        }

        // The marker through each look the game gives it (ChargeIndicatorController.Update): idle, pinged, charging and
        // charged. Its lines keep the game's color for each, and the red dot stays red, over them and the same size. The
        // states are set on the marker's controller, as the teleporter does when its own state changes, so the stage's
        // teleporter isn't started; charging is read from the holdout zone every frame, so the zone is unhooked meanwhile.
        private static IEnumerator TeleporterStates(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            if (!teleporter || !teleporter.teleporterPositionIndicator) throw h.Fail("the stage has no teleporter marker");
            ChargeIndicatorController charge = teleporter.teleporterChargeIndicatorController;
            GameObject marker = teleporter.teleporterPositionIndicator.gameObject;
            bool wasActive = marker.activeSelf;
            HoldoutZoneController zone = charge.holdoutZoneController;
            bool activated = charge.isActivated, charged = charge.isCharged, discovered = charge.isDiscovered, pinged = charge.isPinged;
            h.OnCleanup(() =>
            {
                if (!charge) return;
                charge.holdoutZoneController = zone;
                charge.isActivated = activated;
                charge.isCharged = charged;
                charge.isDiscovered = discovered;
                charge.isPinged = pinged;
                charge.isCharging = false;
                if (marker) marker.SetActive(wasActive);
            });
            // Pinged, as the teleporter keeps its marker on only while it is active, discovered or pinged
            // (TeleporterInteraction.FixedUpdate). The ping marks it discovered too, which is put back.
            bool wasDiscovered = teleporter.isDiscovered;
            NetworkIdentity identity = teleporter.GetComponent<NetworkIdentity>();
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
                if (teleporter) teleporter.NetworkisDiscovered = wasDiscovered;
            });
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = teleporter.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
            });
            yield return h.Until(() => marker.activeInHierarchy, "the teleporter's marker shown by the ping", IconTimeout);
            charge.holdoutZoneController = null;
            SpriteRenderer renderer = null;
            foreach (SpriteRenderer sprite in charge.iconSprites)
            {
                if (sprite && sprite.name == TeleporterSprite) renderer = sprite;
            }
            if (!renderer) throw h.Fail($"the teleporter marker has no {TeleporterSprite}");
            // Off screen the game shows an arrow in place of the in-view marker, so the teleporter is looked at.
            yield return h.AimAt(teleporter.transform.position);
            yield return h.Until(() => renderer.gameObject.activeInHierarchy, "the teleporter's marker in view", IconTimeout);

            var states = new (string Name, bool Activated, bool Charging, bool Charged, bool Pinged, Color[] Tints)[]
            {
                ("idle", false, false, false, false, new[] { charge.spriteBaseColor, charge.spriteFlashColor }),
                ("pinged", false, false, false, true, new[] { charge.playerPingColor }),
                ("charging", true, true, false, false, new[] { charge.spriteChargingColor }),
                ("charged", true, false, true, false, new[] { charge.spriteChargedColor }),
            };
            foreach (var state in states)
            {
                charge.isDiscovered = false;
                charge.isActivated = state.Activated;
                charge.isCharging = state.Charging;
                charge.isCharged = state.Charged;
                charge.isPinged = state.Pinged;
                yield return h.Until(() => renderer.sprite && renderer.sprite.name == IconPrefix + "teleporter_mono",
                    () => $"the teleporter's lines on its marker while {state.Name}, not " +
                          $"{(renderer.sprite ? renderer.sprite.name : "none")}", IconTimeout);
                yield return h.Wait(TintSettleSeconds);
                if (!GameTint(renderer.color, state.Tints))
                {
                    throw h.Fail($"the marker's lines are {renderer.color} while {state.Name}, not the game's " +
                                 string.Join(" or ", System.Array.ConvertAll(state.Tints, tint => tint.ToString())));
                }
                ExpectDot(h, renderer, state.Name);
                h.Log($"teleporter marker {state.Name}: lines {renderer.color}, dot white over them");
            }
        }

        // One of the game's colors for the state, or for idle a blend of its two: the marker fades between the base and
        // the flash color rather than switching.
        private static bool GameTint(Color color, Color[] tints)
        {
            if (tints.Length == 1) return Near(color, tints[0]);
            Vector4 from = tints[0], to = tints[1], at = color;
            Vector4 span = to - from;
            float t = Mathf.Clamp01(Vector4.Dot(at - from, span) / span.sqrMagnitude);
            return (from + span * t - at).magnitude < TintTolerance;
        }

        private static bool Near(Color a, Color b) => ((Vector4)a - (Vector4)b).magnitude < TintTolerance;

        // The red dot: drawn, untinted, in front of the lines, and the same size and place as them so it sits in the icon.
        private static void ExpectDot(Harness h, SpriteRenderer marker, string state)
        {
            SpriteRenderer dot = TeleporterDot(marker);
            if (!dot || !dot.sprite || dot.sprite.name != IconPrefix + "teleporter_dot")
            {
                throw h.Fail($"the red dot over the teleporter marker while {state}, not {(dot && dot.sprite ? dot.sprite.name : "none")}");
            }
            // The game hides the in-view marker, lines and all, while the teleporter is off screen: the dot shows with them.
            if (!dot.enabled || dot.gameObject.activeInHierarchy != marker.gameObject.activeInHierarchy)
            {
                throw h.Fail($"the teleporter marker's dot {(dot.gameObject.activeInHierarchy ? "shown" : "hidden")} while its lines " +
                             $"are {(marker.gameObject.activeInHierarchy ? "shown" : "hidden")}, {state}");
            }
            if (dot.color != Color.white) throw h.Fail($"the teleporter marker's dot tinted {dot.color} while {state}");
            if (dot.sortingLayerID != marker.sortingLayerID || dot.sortingOrder <= marker.sortingOrder)
            {
                throw h.Fail($"the dot drawn at order {dot.sortingOrder}, not over the lines' {marker.sortingOrder}, while {state}");
            }
            // Sprite bounds trim to the drawn pixels, so the dot's would be smaller anyway: the sprites' rects, scale and
            // pivot, and the dot's place on the lines, are what line them up.
            Sprite lines = marker.sprite, spot = dot.sprite;
            bool aligned = lines.rect == spot.rect && Mathf.Approximately(lines.pixelsPerUnit, spot.pixelsPerUnit) &&
                           lines.pivot == spot.pivot && dot.transform.parent == marker.transform &&
                           dot.transform.localPosition == Vector3.zero && dot.transform.localScale == Vector3.one;
            if (!aligned)
            {
                throw h.Fail($"the dot's sprite ({spot.rect}, {spot.pixelsPerUnit} px per unit, at {dot.transform.localPosition}) " +
                             $"doesn't line up with the lines' ({lines.rect}, {lines.pixelsPerUnit}) while {state}");
            }
        }

        private static SpriteRenderer TeleporterDot(SpriteRenderer marker)
        {
            foreach (SpriteRenderer child in marker.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (child != marker) return child;
            }
            return null;
        }

        // A ping of the ground shows the pin, with its drop shadow, at the game's marker's size and place, in the
        // marker's own color. With GroundPingPin off, the game's running figure in its color.
        private static IEnumerator GroundPing(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.GroundPingPin, true);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            Vector3 spot = Harness.LocalBody.footPosition + Harness.LocalBody.transform.forward * GroundPingDistance;
            // As AttemptPing does on a hit with nothing to name: a ping of the ground.
            pinger.SetCurrentPing(new PingerController.PingInfo { active = true, origin = spot, normal = Vector3.up });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = GroundPingRenderer()) && renderer.sprite &&
                                       renderer.sprite.name == IconPrefix + PinIcon,
                () => $"the pin on the ground ping, not {(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} " +
                      h.Diagnosis(), IconTimeout);
            Sprite pin = renderer.sprite;
            Color pinColor = renderer.color;
            if (!ObjectIcons.HasShadow(pin.texture)) throw h.Fail($"the pin ({pin.texture.name}) has no drop shadow");

            h.SetConfig(SevenUIPlugin.Settings.GroundPingPin, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's marker on the ground ping with GroundPingPin off, not {renderer.sprite.name}", IconTimeout);
            if (pinColor != renderer.color) throw h.Fail($"the pin was {pinColor}, the game's marker {renderer.color}");
            if (renderer.color == Color.white) throw h.Fail("the game's marker wasn't given back its color");
            float sizeError = Mathf.Abs(renderer.sprite.bounds.size.x - pin.bounds.size.x);
            if (sizeError > 0.001f * pin.bounds.size.x)
            {
                throw h.Fail($"the pin is {pin.bounds.size.x:0.###} wide in the world, the game's marker " +
                             $"{renderer.sprite.bounds.size.x:0.###}");
            }
            h.Log($"ground ping: the game's {renderer.sprite.name}, pin {pin.bounds.size.x:0.###} wide, in {pinColor}");
            h.SetConfig(SevenUIPlugin.Settings.GroundPingPin, true);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + PinIcon,
                () => $"the pin with GroundPingPin back on, not {renderer.sprite.name}", IconTimeout);
        }

        // A ping of an enemy shows the lock-on reticle, with its drop shadow, at the game's marker's size, in the marker's
        // own red. With EnemyPingReticle off, the game's crossed swords in that red.
        private static IEnumerator EnemyPing(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            h.SetConfig(SevenUIPlugin.Settings.EnemyPingReticle, true);
            CharacterBody monster = null;
            yield return h.Spawned<CharacterBody>($"{Commands.SpawnAi} {GameNames.ExecutableMonster} 1", found => monster = found);
            h.OnCleanup(() =>
            {
                if (monster && monster.healthComponent && monster.healthComponent.alive) monster.healthComponent.Suicide();
            });
            yield return h.Until(() => monster && monster.GetComponent<NetworkIdentity>(), "the monster's NetworkIdentity");
            // Out of the ground, where the marker shows over it, for the screenshot.
            EntityStateMachine monsterBody = EntityStateMachine.FindByCustomName(monster.gameObject, MonsterBodyMachine);
            yield return h.Until(() => !monster || !monsterBody || monsterBody.IsInMainState(), "the monster out of the ground",
                MonsterSpawnTimeout);
            foreach (RoR2.CharacterAI.BaseAI ai in monster.master.GetComponents<RoR2.CharacterAI.BaseAI>())
            {
                ai.enabled = false;
            }
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = monster.corePosition, normal = Vector3.up,
                targetNetworkIdentity = monster.GetComponent<NetworkIdentity>(),
            });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = EnemyPingRenderer()) && renderer.sprite &&
                                       renderer.sprite.name == IconPrefix + ReticleIcon,
                () => $"the reticle on the enemy ping, not {(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} " +
                      h.Diagnosis(), IconTimeout);
            Sprite reticle = renderer.sprite;
            Color reticleColor = renderer.color;
            if (!ObjectIcons.HasShadow(reticle.texture)) throw h.Fail($"the reticle ({reticle.texture.name}) has no drop shadow");
            if (reticleColor == Color.white) throw h.Fail("the reticle lost the ping's red");
            // The ping grows in as it appears.
            yield return h.Wait(PingSettleSeconds);
            yield return h.Screenshot("reticle");

            h.SetConfig(SevenUIPlugin.Settings.EnemyPingReticle, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's marker on the enemy ping with EnemyPingReticle off, not {renderer.sprite.name}", IconTimeout);
            if (renderer.sprite.name != EnemyGameSprite) throw h.Fail($"the game's marker is {renderer.sprite.name}, not {EnemyGameSprite}");
            if (reticleColor != renderer.color) throw h.Fail($"the reticle was {reticleColor}, the game's marker {renderer.color}");
            float sizeError = Mathf.Abs(renderer.sprite.bounds.size.x - reticle.bounds.size.x);
            if (sizeError > 0.001f * reticle.bounds.size.x)
            {
                throw h.Fail($"the reticle is {reticle.bounds.size.x:0.###} wide in the world, the game's marker " +
                             $"{renderer.sprite.bounds.size.x:0.###}");
            }
            yield return h.Screenshot("game");
            h.Log($"enemy ping: the game's {renderer.sprite.name}, reticle {reticle.bounds.size.x:0.###} wide, in {reticleColor}");
            h.SetConfig(SevenUIPlugin.Settings.EnemyPingReticle, true);
            yield return h.Until(() => renderer.sprite.name == IconPrefix + ReticleIcon,
                () => $"the reticle with EnemyPingReticle back on, not {renderer.sprite.name}", IconTimeout);
        }

        // A Radar Scanner marker's edge arrow (PoiPositionIndicator's chevrons) shows SevenUI's arrow at the game's
        // chevron's width, keeping the game's tint; with EdgeArrows off, the game's chevrons.
        private static IEnumerator EdgeArrows(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.EdgeArrows, true);
            SpecialObjectAttributes shrine = null;
            yield return DrifterBag.Spawn(h, GameNames.ShrineOfChance, found => shrine = found);
            if (!shrine) throw h.Fail($"{GameNames.ShrineOfChance} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(shrine));
            GameObject target = shrine.transform.root.gameObject;
            ChestRevealer.RevealedObject.RevealObject(target, RevealSeconds);
            h.OnCleanup(() =>
            {
                if (target && target.GetComponent<ChestRevealer.RevealedObject>())
                {
                    Object.Destroy(target.GetComponent<ChestRevealer.RevealedObject>());
                }
            });
            PositionIndicator indicator = null;
            yield return h.Until(() => (indicator = MarkerIndicator(target)) && indicator.outsideViewObject,
                () => $"a radar marker with an edge arrow on {target.name} {h.Diagnosis()}", IconTimeout);
            List<SpriteRenderer> arrows = new List<SpriteRenderer>();
            indicator.outsideViewObject.GetComponentsInChildren(true, arrows);
            if (arrows.Count == 0) throw h.Fail("the radar marker's edge arrow has no sprites");
            yield return h.Until(() => arrows.TrueForAll(arrow => arrow.sprite && arrow.sprite.name == IconPrefix + ArrowIcon),
                () => $"SevenUI's arrow on every edge sprite, not {SpriteNames(arrows)}", IconTimeout);
            var icons = new Dictionary<SpriteRenderer, Sprite>();
            foreach (SpriteRenderer arrow in arrows)
            {
                icons[arrow] = arrow.sprite;
                if (arrow.color == Color.white) throw h.Fail($"the edge arrow {arrow.name} lost the game's tint");
            }

            h.SetConfig(SevenUIPlugin.Settings.EdgeArrows, false);
            yield return h.Until(() => arrows.TrueForAll(arrow => !arrow.sprite.name.StartsWith(IconPrefix)),
                () => $"the game's chevrons with EdgeArrows off, not {SpriteNames(arrows)}", IconTimeout);
            foreach (SpriteRenderer arrow in arrows)
            {
                float error = Mathf.Abs(arrow.sprite.bounds.size.x - icons[arrow].bounds.size.x);
                if (error > 0.001f * arrow.sprite.bounds.size.x)
                {
                    throw h.Fail($"the edge arrow {arrow.name} is {icons[arrow].bounds.size.x:0.###} wide, the game's " +
                                 $"{arrow.sprite.bounds.size.x:0.###}");
                }
            }
            h.Log($"edge arrows: {arrows.Count} sprites, the game's {SpriteNames(arrows)}");
            h.SetConfig(SevenUIPlugin.Settings.EdgeArrows, true);
            yield return h.Until(() => arrows.TrueForAll(arrow => arrow.sprite.name == IconPrefix + ArrowIcon),
                () => $"SevenUI's arrow with EdgeArrows back on, not {SpriteNames(arrows)}", IconTimeout);
        }

        // A drone's card carries SevenUI's dead mark, untinted, and shows it once the drone dies; with DeadAllyMark off,
        // the game's red X.
        private static IEnumerator DeadMark(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DeadAllyMark, true);
            yield return Allies.SetAsideOwn(h);
            List<CharacterMaster> drones = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, 1, drones);
            CharacterMaster drone = drones[0];
            Image dead = null;
            yield return h.Until(() => (dead = DeadImage(h, drone)) && dead.sprite && dead.sprite.name == IconPrefix + DeadIcon,
                () => $"SevenUI's dead mark on the drone's card, not {(dead && dead.sprite ? dead.sprite.name : "nothing")} " +
                      h.Diagnosis(), IconTimeout);
            if (dead.color != Color.white) throw h.Fail($"the dead mark is tinted {dead.color}");

            h.SetConfig(SevenUIPlugin.Settings.DeadAllyMark, false);
            yield return h.Until(() => !dead.sprite.name.StartsWith(IconPrefix),
                () => $"the game's dead mark with DeadAllyMark off, not {dead.sprite.name}", IconTimeout);
            if (dead.color == Color.white) throw h.Fail("the game's dead mark wasn't given back its color");
            h.Log($"dead mark: the game's {dead.sprite.name} in {dead.color}");
            h.SetConfig(SevenUIPlugin.Settings.DeadAllyMark, true);
            yield return h.Until(() => dead.sprite.name == IconPrefix + DeadIcon,
                () => $"SevenUI's dead mark with DeadAllyMark back on, not {dead.sprite.name}", IconTimeout);

            drone.GetBody().healthComponent.Suicide();
            yield return h.Until(() => dead && dead.enabled && dead.gameObject.activeInHierarchy &&
                                       dead.sprite.name == IconPrefix + DeadIcon,
                () => $"SevenUI's dead mark shown on the dead drone's card {h.Diagnosis()}", DeathTimeout);
            yield return h.Screenshot("dead_mark");
        }

        // A drone given an item shows the game's upgrade badge on its card (CharacterBody.CheckDroneHasItems sets
        // BodyFlags.DroneHasItems, as the Drone Upgrade Station's items do); SevenUI's arrow is drawn in its place,
        // untinted and keeping its shape, and the game's comes back with DroneUpgradeMark off.
        private static IEnumerator DroneUpgrade(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DroneUpgradeMark, true);
            yield return Allies.SetAsideOwn(h);
            List<CharacterMaster> drones = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, 1, drones);
            CharacterMaster drone = drones[0];
            ItemIndex item = ItemCatalog.FindItemIndex(GameNames.Syringe);
            if (item == ItemIndex.None) throw h.Fail($"no item named {GameNames.Syringe}");
            drone.inventory.GiveItemPermanent(item);
            Image badge = null;
            yield return h.Until(() => (badge = DroneUpgradeImage(h, drone)) && badge.gameObject.activeInHierarchy &&
                                       badge.sprite && badge.sprite.name == IconPrefix + DroneUpgradeIcon,
                () => $"SevenUI's upgrade arrow on the drone's card, not " +
                      $"{(badge && badge.sprite ? badge.sprite.name : "nothing")} (shown: {badge && badge.gameObject.activeInHierarchy}) " +
                      h.Diagnosis(), IconTimeout);
            if (badge.color != Color.white) throw h.Fail($"the upgrade arrow is tinted {badge.color}");
            if (!badge.preserveAspect) throw h.Fail("the upgrade arrow is stretched to the game's badge's shape");

            h.SetConfig(SevenUIPlugin.Settings.DroneUpgradeMark, false);
            yield return h.Until(() => !badge.sprite.name.StartsWith(IconPrefix),
                () => $"the game's upgrade badge with DroneUpgradeMark off, not {badge.sprite.name}", IconTimeout);
            h.Log($"upgrade badge: the game's {badge.sprite.name}");
            h.SetConfig(SevenUIPlugin.Settings.DroneUpgradeMark, true);
            yield return h.Until(() => badge.sprite.name == IconPrefix + DroneUpgradeIcon,
                () => $"SevenUI's upgrade arrow with DroneUpgradeMark back on, not {badge.sprite.name}", IconTimeout);
            yield return h.Screenshot("drone_upgrade");
        }

        // As Operator (DroneTech in code) with a Gunner, a Healing and a Transport Drone of its own: each slot of the
        // queue over the utility skill shows SevenUI's icon for its drone's kind (from the drone's DroneDef), in the
        // kind's color or grey while the drone isn't ready, on a rounded cell and without the game's outline; with
        // OperatorQueue off each slot is the game's again (its icon and color, its outline, its cell), and on again
        // SevenUI's. Which drone a slot is for is read from the portrait the game put in it. Skipped without the
        // expansion. A drone that isn't ready is checked only if the game happens to show one.
        private static IEnumerator OperatorQueue(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.OperatorQueue, true);
            yield return h.TurnInto(GameNames.DroneTech);
            yield return Allies.SetAsideOwn(h);
            List<CharacterMaster> drones = new List<CharacterMaster>();
            foreach (string master in OperatorQueueMasters)
            {
                yield return Allies.SummonDrones(h, master, 1, drones);
            }
            CharacterBody body = Harness.LocalBody;
            DroneTechController controller = body.GetComponent<DroneTechController>();
            DroneTechSurvivorUIController ui = body.GetComponent<DroneTechSurvivorUIController>();
            if (!controller || !ui) throw h.Fail("Operator has no drone controller or queue display");
            yield return h.Until(() => OperatorQueueProblem(controller, ui, true) == null,
                () => OperatorQueueProblem(controller, ui, true) + " " + h.Diagnosis(), OperatorQueueTimeout);
            LogOperatorCell(h, ui);
            yield return h.Screenshot("operator_queue");

            h.SetConfig(SevenUIPlugin.Settings.OperatorQueue, false);
            yield return h.Until(() => OperatorQueueProblem(controller, ui, false) == null,
                () => "with OperatorQueue off, " + OperatorQueueProblem(controller, ui, false), OperatorQueueTimeout);
            yield return h.Screenshot("operator_queue_game");
            h.SetConfig(SevenUIPlugin.Settings.OperatorQueue, true);
            yield return h.Until(() => OperatorQueueProblem(controller, ui, true) == null,
                () => "with OperatorQueue back on, " + OperatorQueueProblem(controller, ui, true), OperatorQueueTimeout);
        }

        // What is wrong with the queue's slots for the look expected, or null when all three show a drone as expected.
        private static string OperatorQueueProblem(DroneTechController controller, DroneTechSurvivorUIController ui, bool sevenUI)
        {
            float? firstRight = null;
            List<Vector2> spans = new List<Vector2>();
            ChildLocator overlay = ui.overlayInstanceChildLocator;
            if (!overlay) return "no queue display";
            Transform queueTransform = overlay.FindChild("Secondary Queue");
            ChildLocator queue = queueTransform ? queueTransform.GetComponent<ChildLocator>() : null;
            if (!queue) return "no Secondary Queue in the display";
            for (int i = 0; i < OperatorQueueMasters.Length; i++)
            {
                Transform slotTransform = queue.FindChild("Drone " + (i + 1));
                ChildLocator slot = slotTransform ? slotTransform.GetComponent<ChildLocator>() : null;
                RawImage type = Part<RawImage>(slot, "Type");
                RawImage portrait = Part<RawImage>(slot, "Icon");
                RawImage outline = Part<RawImage>(slot, "Outline");
                // The visible cell is the image masking the icon; the locator's "Content" is the slot's clear click target.
                Image content = type && type.transform.parent ? type.transform.parent.GetComponent<Image>() : null;
                if (!type || !portrait || !content) return $"slot {i + 1} is missing its parts";
                if (!portrait.gameObject.activeSelf || !portrait.texture) return $"slot {i + 1} shows no drone";
                DroneInfo drone = controller.AllDrones.Find(info => info.characterBody && info.characterBody.portraitIcon == portrait.texture);
                if (drone == null) return $"slot {i + 1} shows {portrait.texture.name}, the portrait of none of the player's drones";
                bool ready = controller.DroneQueue.Contains(drone);
                string name = $"slot {i + 1} ({drone.characterBody.name}, {drone.type}, {(ready ? "ready" : "not ready")})";
                if (sevenUI)
                {
                    string icon = IconPrefix + (drone.type == DroneType.Combat ? "operator_combat"
                        : drone.type == DroneType.Healing ? "operator_healing" : "operator_utility");
                    Color color = !ready ? Palette.HeaderSubtle
                        : drone.type == DroneType.Combat ? Palette.CountLegendary
                        : drone.type == DroneType.Healing ? Palette.Health : Palette.CountVoid;
                    if (!type.gameObject.activeSelf || !type.texture || type.texture.name != icon)
                    {
                        return $"{name} shows {(type.texture ? type.texture.name : "no icon")} (shown: {type.gameObject.activeSelf}), not {icon}";
                    }
                    if (!Close(type.color, color)) return $"{name}'s icon is {type.color}, not {color}";
                    if (content.sprite != FlatSprite.Rounded) return $"{name}'s cell is {(content.sprite ? content.sprite.name : "no sprite")}, not rounded";
                    if (outline && outline.color.a > 0f) return $"{name} still has the game's outline, {outline.color}";
                    // The cells end at one right edge on screen, within a pixel: the HUD's camera sees the cluster at a
                    // slant, so edges level in the canvas can be pixels apart on screen.
                    float right = ScreenRight(content);
                    spans.Add(new Vector2(OperatorScreenCorners[0].y, OperatorScreenCorners[1].y));
                    if (firstRight == null)
                    {
                        firstRight = right;
                    }
                    else if (Mathf.Abs(right - firstRight.Value) > OperatorAlignPixels)
                    {
                        return $"{name}'s right edge is at screen x {right:F1}, not slot 1's {firstRight.Value:F1}";
                    }
                    string marker = MarkerProblem(slotTransform, content, i == 0);
                    if (marker != null) return $"{name} {marker}";
                    continue;
                }
                if (content.sprite == FlatSprite.Rounded) return $"{name}'s cell is still SevenUI's rounded one";
                Transform leftMarker = slotTransform.Find(SevenUI.OperatorQueue.MarkerName);
                if (leftMarker && leftMarker.gameObject.activeInHierarchy) return $"{name} still shows SevenUI's marker";
                if (!ready)
                {
                    if (type.gameObject.activeSelf) return $"{name} shows an icon, which the game hides for a drone not ready";
                    if (outline && !Close(outline.color, ui.UnReadyColor)) return $"{name}'s outline is {outline.color}, not {ui.UnReadyColor}";
                    continue;
                }
                Texture gameIcon = drone.type == DroneType.Combat ? ui.DamageIcon : drone.type == DroneType.Healing ? ui.HealingIcon : ui.UtilityIcon;
                Color gameColor = drone.type == DroneType.Combat ? ui.DamageColor : drone.type == DroneType.Healing ? ui.HealingColor : ui.UtilityColor;
                if (type.texture != gameIcon) return $"{name} shows {(type.texture ? type.texture.name : "no icon")}, not the game's {gameIcon.name}";
                if (!Close(type.color, gameColor)) return $"{name}'s icon is {type.color}, not the game's {gameColor}";
                if (outline && !Close(outline.color, gameColor)) return $"{name}'s outline is {outline.color}, not the game's {gameColor}";
            }
            // The cells stack upward from slot 1 with one gap between each pair, within a pixel on screen.
            for (int i = 2; i < spans.Count; i++)
            {
                float lower = spans[i - 1].x - spans[i - 2].y;
                float upper = spans[i].x - spans[i - 1].y;
                if (lower <= 0f || Mathf.Abs(upper - lower) > OperatorAlignPixels)
                {
                    return $"the gap over slot {i} is {upper:F1} pixels and over slot {i - 1} {lower:F1}, not one gap";
                }
            }
            return null;
        }

        // The selected drone's marker (the first slot only, where the game draws its pointer): an accent bar, shown,
        // left of the cell on screen and centered on it within a pixel, with the game's pointer hidden. Null when so.
        private static string MarkerProblem(Transform slot, Image cell, bool selected)
        {
            Transform found = slot.Find(SevenUI.OperatorQueue.MarkerName);
            Image marker = found ? found.GetComponent<Image>() : null;
            if (!selected) return marker && marker.gameObject.activeInHierarchy ? "shows the selected drone's marker" : null;
            if (!marker || !marker.gameObject.activeInHierarchy) return "shows no marker for the selected drone";
            if (!Close(marker.color, Palette.Accent)) return $"has its marker in {marker.color}, not the accent";
            Transform pointer = slot.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == "Pointer");
            Image pointerImage = pointer ? pointer.GetComponent<Image>() : null;
            if (pointerImage && pointerImage.color.a > 0f) return $"still shows the game's pointer, {pointerImage.color}";
            ScreenRight(cell);
            float cellLeft = (OperatorScreenCorners[0].x + OperatorScreenCorners[1].x) / 2f;
            float cellMiddle = (OperatorScreenCorners[0].y + OperatorScreenCorners[1].y) / 2f;
            float markerRight = ScreenRight(marker);
            float markerMiddle = (OperatorScreenCorners[0].y + OperatorScreenCorners[1].y) / 2f;
            if (markerRight >= cellLeft) return $"has its marker reaching x {markerRight:F1}, not left of the cell at {cellLeft:F1}";
            if (Mathf.Abs(markerMiddle - cellMiddle) > OperatorAlignPixels)
            {
                return $"has its marker's middle at y {markerMiddle:F1}, not the cell's {cellMiddle:F1}";
            }
            return null;
        }

        private static float ScreenRight(Graphic graphic)
        {
            Canvas canvas = graphic.canvas;
            Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            graphic.rectTransform.GetWorldCorners(OperatorCorners);
            for (int i = 0; i < 4; i++)
            {
                OperatorScreenCorners[i] = RectTransformUtility.WorldToScreenPoint(camera, OperatorCorners[i]);
            }
            return (OperatorScreenCorners[2].x + OperatorScreenCorners[3].x) / 2f;
        }

        // Each slot's parts as drawn (paths, rects, scales, colors), for a look that only shows on screen.
        private static void LogOperatorCell(Harness h, DroneTechSurvivorUIController ui)
        {
            ChildLocator queue = ui.overlayInstanceChildLocator.FindChild("Secondary Queue").GetComponent<ChildLocator>();
            for (int i = 1; i <= 3; i++)
            {
                Transform slot = queue.FindChild("Drone " + i);
                h.Log($"operator slot {i}: {slot.name} rect {((RectTransform)slot).rect.size} scale {slot.localScale}");
                foreach (Graphic graphic in slot.GetComponentsInChildren<Graphic>(true))
                {
                    RectTransform rect = graphic.rectTransform;
                    h.Log($"  {Path(rect, slot)} {graphic.GetType().Name} active {graphic.gameObject.activeInHierarchy} rect {rect.rect.size} " +
                          $"at {rect.anchoredPosition} scale {rect.localScale} color {graphic.color} mask {graphic.GetComponent<Mask>() != null}");
                }
            }
        }

        private static string Path(Transform part, Transform root)
        {
            string path = part.name;
            for (Transform at = part.parent; at && at != root; at = at.parent) path = at.name + "/" + path;
            return path;
        }

        private static T Part<T>(ChildLocator parts, string entry) where T : Component
        {
            Transform part = parts ? parts.FindChild(entry) : null;
            return part ? part.GetComponent<T>() : null;
        }

        private static bool Close(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < TintTolerance && Mathf.Abs(a.g - b.g) < TintTolerance &&
            Mathf.Abs(a.b - b.b) < TintTolerance && Mathf.Abs(a.a - b.a) < TintTolerance;

        private static Image DroneUpgradeImage(Harness h, CharacterMaster master)
        {
            foreach (AllyCardController card in AllyCardChecks.Cards(h))
            {
                if (card && card.sourceMaster == master && card.droneItemIndicatorObj)
                {
                    return card.droneItemIndicatorObj.GetComponent<Image>();
                }
            }
            return null;
        }

        private static Image DeadImage(Harness h, CharacterMaster master)
        {
            foreach (AllyCardController card in AllyCardChecks.Cards(h))
            {
                if (card && card.sourceMaster == master && card.healthBar) return card.healthBar.deadImage;
            }
            return null;
        }

        private static SpriteRenderer EnemyPingRenderer()
        {
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (!ping || ping.pingType != PingIndicator.PingType.Enemy || ping.enemyPingGameObjects == null) continue;
                foreach (GameObject marker in ping.enemyPingGameObjects)
                {
                    SpriteRenderer renderer = marker ? marker.GetComponent<SpriteRenderer>() : null;
                    if (renderer && renderer.gameObject.activeInHierarchy) return renderer;
                }
            }
            return null;
        }

        private static SpriteRenderer GroundPingRenderer()
        {
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (!ping || ping.pingType != PingIndicator.PingType.Default || ping.defaultPingGameObjects == null) continue;
                foreach (GameObject marker in ping.defaultPingGameObjects)
                {
                    SpriteRenderer renderer = marker ? marker.GetComponent<SpriteRenderer>() : null;
                    if (renderer && renderer.gameObject.activeInHierarchy) return renderer;
                }
            }
            return null;
        }

        private static PositionIndicator MarkerIndicator(GameObject target)
        {
            foreach (PositionIndicator indicator in PositionIndicator.instancesList)
            {
                if (indicator && indicator.targetTransform == target.transform) return indicator;
            }
            return null;
        }

        private static string SpriteNames(List<SpriteRenderer> renderers)
        {
            List<string> names = new List<string>();
            foreach (SpriteRenderer renderer in renderers)
            {
                names.Add(renderer && renderer.sprite ? renderer.sprite.name : "none");
            }
            return string.Join(", ", names);
        }

        // Where the game would show its question mark, SevenUI's shows: on the ping of an object SevenUI has no icon for
        // and the game marks with the question mark, and on an ally card whose body has no portrait. Every vanilla
        // object the game marks so has an icon of SevenUI's, so a barrel is renamed and given the question mark as its
        // own ping icon; a summoned drone is given it as its portrait, as BodyCatalog does for a body without one.
        private static IEnumerator QuestionMark(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            Sprite gameSprite = Addressables.LoadAssetAsync<Sprite>(GameQuestionMarkKey).WaitForCompletion();
            Texture2D gameTexture = Addressables.LoadAssetAsync<Texture2D>(GameQuestionMarkKey).WaitForCompletion();
            if (!gameSprite || !gameTexture) throw h.Fail($"no {GameQuestionMarkKey} to load");
            string expected = IconPrefix + "unknown";

            // A barrel: renamed, nothing else about it leads to an icon of SevenUI's (a chest has a picker, the item's).
            SpecialObjectAttributes barrel = null;
            yield return DrifterBag.Spawn(h, GameNames.Barrel, found => barrel = found);
            if (!barrel) throw h.Fail($"{GameNames.Barrel} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(barrel));
            GameObject target = barrel.transform.root.gameObject;
            target.name = UnlistedObjectName;
            PingInfoProvider provider = target.GetComponent<PingInfoProvider>() ?? target.AddComponent<PingInfoProvider>();
            provider.pingIconOverride = gameSprite;
            NetworkIdentity identity = target.GetComponent<NetworkIdentity>();
            if (!identity) throw h.Fail($"{target.name} has no NetworkIdentity to ping");
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = target.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
            });
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = PingRenderer(target)) && renderer.sprite,
                () => $"a ping of {target.name} {h.Diagnosis()}", IconTimeout);
            yield return h.Until(() => renderer.sprite.name == expected,
                () => $"SevenUI's question mark on the ping, not {renderer.sprite.name} {h.Diagnosis()}", IconTimeout);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => renderer.sprite.name == gameSprite.name,
                () => $"the game's question mark on the ping with PingIcons off, not {renderer.sprite.name}", IconTimeout);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            pinger.SetCurrentPing(new PingerController.PingInfo { active = false });

            List<CharacterMaster> drones = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, 1, drones);
            CharacterBody body = null;
            yield return h.Until(() => body = drones[0] ? drones[0].GetBody() : null, () => "the drone's body", IconTimeout);
            Texture portrait = body.portraitIcon;
            h.OnCleanup(() =>
            {
                if (body) body.portraitIcon = portrait;
            });
            body.portraitIcon = gameTexture;
            RawImage image = null;
            yield return h.Until(() => (image = AllyCardPortrait(h, drones[0])) && image.texture && image.texture.name == expected,
                () => $"SevenUI's question mark on the drone's card, not {(image && image.texture ? image.texture.name : "none")} " +
                      h.Diagnosis(), IconTimeout);
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.Until(() => (image = AllyCardPortrait(h, drones[0])) && image.texture && image.texture.name == gameTexture.name,
                () => $"the game's question mark on the drone's card with FlatPanels off, not " +
                      $"{(image && image.texture ? image.texture.name : "none")}", IconTimeout);
        }

        private static RawImage AllyCardPortrait(Harness h, CharacterMaster master)
        {
            foreach (AllyCardController card in SevenUIChecks.HudRoot(h).GetComponentsInChildren<AllyCardController>())
            {
                if (card.sourceMaster == master) return card.portraitIconImage;
            }
            return null;
        }

        private static string CardTexture(Harness h)
        {
            BaggedCardController card = DrifterBag.FindCard(h);
            return card && card.portraitIconImage && card.portraitIconImage.texture ? card.portraitIconImage.texture.name : null;
        }

        // Dropped items, and the gem color each one's bag should take: its tier's as SevenUI shows it.
        private static readonly (string Name, Color Tier)[] ItemTierCases =
        {
            (GameNames.Syringe, Palette.Text),
            (GameNames.Knurl, Palette.CountBoss),
            (GameNames.Fruit, Palette.Equipment),
        };

        // A ping of a dropped item shows the bag with its gem in the item's tier color, a different icon per tier.
        // A drop of each tier and an equipment: its outline in SevenUI's shade of the tier, the game's color with
        // WorldItemOutlines off, and the shade again when turned back on; a drop whose pickup changes takes the new shade.
        private static IEnumerator WorldOutlines(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.WorldItemOutlines, true);
            List<GenericPickupController> drops = new List<GenericPickupController>();
            foreach (PickupIndex index in WorldOutlineChecks.TierPickups())
            {
                GenericPickupController drop = h.SpawnPickup(GameNames.Syringe);
                drop.Network_pickupState = new UniquePickup(index);
                h.OnCleanup(() =>
                {
                    if (drop) Object.Destroy(drop.gameObject);
                });
                drops.Add(drop);
            }
            if (drops.Count < 2) throw h.Fail("fewer than two tiers of pickup could be dropped");
            foreach (bool shaded in new[] { true, false, true })
            {
                h.SetConfig(SevenUIPlugin.Settings.WorldItemOutlines, shaded);
                foreach (GenericPickupController drop in drops)
                {
                    yield return h.Until(() => WorldOutlineChecks.OutlineProblem(drop, shaded) == null,
                        () => $"{WorldOutlineChecks.OutlineProblem(drop, shaded)} {h.Diagnosis()}");
                }
            }
            // The first drop becomes the last one's pickup, as a reroll does.
            drops[0].Network_pickupState = drops[drops.Count - 1].Network_pickupState;
            yield return h.Until(() => WorldOutlineChecks.OutlineProblem(drops[0], true) == null,
                () => $"after its pickup changed, {WorldOutlineChecks.OutlineProblem(drops[0], true)} {h.Diagnosis()}");
            h.Log($"{drops.Count} drops outlined in SevenUI's shades");
        }

        private static IEnumerator ItemTier(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            foreach ((string name, Color tier) in ItemTierCases)
            {
                GenericPickupController pickup = h.SpawnPickup(name);
                h.OnCleanup(() =>
                {
                    if (pickup) Object.Destroy(pickup.gameObject);
                });
                GameObject target = pickup.gameObject;
                NetworkIdentity identity = target.GetComponent<NetworkIdentity>();
                if (!identity) throw h.Fail($"{target.name} has no NetworkIdentity to ping");
                pinger.SetCurrentPing(new PingerController.PingInfo
                {
                    active = true, origin = target.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
                });
                string expected = IconPrefix + ObjectIcons.Tinted(ObjectIcons.ItemIcon, tier);
                SpriteRenderer renderer = null;
                yield return h.Until(() => (renderer = PingRenderer(target)) && renderer.sprite && renderer.sprite.name == expected,
                    () => $"{expected} on a ping of {name}, not " +
                          $"{(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} {h.Diagnosis()}", IconTimeout);
                h.Log($"{name} -> {renderer.sprite.name}");
                pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
                Object.Destroy(target);
                yield return null;
            }
        }

        // A ping of a dropped temporary item shows the bag with an hourglass, of an ethereal one the bag with the
        // ethereal mark, each with the tier gem; a dropped lunar coin shows the coin. Made by setting the synced pickup
        // state of a spawned Syringe, as the game's own drops of these carry it.
        private static IEnumerator ItemKinds(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            PickupIndex syringe = PickupCatalog.FindPickupIndex(ItemCatalog.FindItemIndex(GameNames.Syringe));
            MiscPickupDef coin = RoR2Content.MiscPickups.LunarCoin;
            if (!coin) throw h.Fail("the game has no lunar coin pickup");
            // The coin first: ColoredPingChat's hook throws on it and keeps the coin as the last pinged pickup, so every
            // later ping of an object throws too until another item is pinged. The items after it clear that.
            (string Kind, UniquePickup State, string Expected)[] cases =
            {
                ("lunar coin", new UniquePickup(PickupCatalog.FindPickupIndex(coin.miscPickupIndex)), ObjectIcons.LunarCoinIcon),
                ("temporary", new UniquePickup(syringe) { decayValue = 1f },
                    ObjectIcons.Tinted(ObjectIcons.TempItemIcon, Palette.Text)),
                ("ethereal", new UniquePickup(syringe) { isRental = true },
                    ObjectIcons.Tinted(ObjectIcons.EtherealItemIcon, Palette.Text)),
            };
            foreach ((string kind, UniquePickup state, string icon) in cases)
            {
                GenericPickupController pickup = h.SpawnPickup(GameNames.Syringe);
                h.OnCleanup(() =>
                {
                    if (pickup) Object.Destroy(pickup.gameObject);
                });
                pickup.Network_pickupState = state;
                GameObject target = pickup.gameObject;
                NetworkIdentity identity = target.GetComponent<NetworkIdentity>();
                if (!identity) throw h.Fail($"{target.name} has no NetworkIdentity to ping");
                try
                {
                    pinger.SetCurrentPing(new PingerController.PingInfo
                    {
                        active = true, origin = target.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
                    });
                }
                catch (System.NullReferenceException exception) when (exception.StackTrace.Contains("PingChat"))
                {
                    // ColoredPingChat's RebuildPing hook reads the pinged pickup's item sprite, which a lunar coin
                    // hasn't, after the game has built the ping; the ping stands and SevenUI's icon is still checked.
                    h.Log($"ColoredPingChat threw on the {kind} ping: {exception.Message}");
                }
                string expected = IconPrefix + icon;
                SpriteRenderer renderer = null;
                yield return h.Until(() => (renderer = PingRenderer(target)) && renderer.sprite && renderer.sprite.name == expected,
                    () => $"{expected} on a ping of a {kind} pickup, not " +
                          $"{(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} {h.Diagnosis()}", IconTimeout);
                if (!ObjectIcons.Texture(icon)) throw h.Fail($"the {icon} icon is missing from the DLL");
                h.Log($"{kind} -> {renderer.sprite.name}");
                yield return h.Screenshot("item_kind_" + kind.Replace(' ', '_'));
                pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
                Object.Destroy(target);
                yield return null;
            }
        }

        // A ping of a printer shows the printer icon drawn as the game draws its pings: in the ping prefab's material
        // and scale, untinted. Other mods restyle a shop's or printer's ping (ColoredPingChat gives it the item's icon
        // with its own shader, which drew SevenUI's icon yellow); SevenUI's icon takes the game's look back.
        private static IEnumerator PrinterPing(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
            SpecialObjectAttributes printer = null;
            yield return DrifterBag.Spawn(h, GameNames.Printer, found => printer = found);
            if (!printer) throw h.Fail($"{GameNames.Printer} spawned nothing");
            h.OnCleanup(() => DrifterBag.Discard(printer));
            GameObject target = printer.transform.root.gameObject;
            NetworkIdentity identity = target.GetComponent<NetworkIdentity>();
            if (!identity) throw h.Fail($"{target.name} has no NetworkIdentity to ping");
            // As for a multishop terminal: the ping names the printer's item, so wait for it.
            ShopTerminalBehavior shop = target.GetComponent<ShopTerminalBehavior>();
            yield return h.Until(() => shop && shop.CurrentPickup().pickupIndex.isValid, () => $"an item in {target.name}",
                IconTimeout);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            pinger.SetCurrentPing(new PingerController.PingInfo
            {
                active = true, origin = target.transform.position, normal = Vector3.up, targetNetworkIdentity = identity,
            });
            string expected = IconPrefix + ObjectIcons.Tinted(ObjectIcons.PrinterIcon, Palette.Text);
            SpriteRenderer renderer = null;
            yield return h.Until(() => (renderer = PingRenderer(target)) && renderer.sprite && renderer.sprite.name == expected,
                () => $"{expected} on the ping of {target.name}, not " +
                      $"{(renderer && renderer.sprite ? renderer.sprite.name : "nothing")} {h.Diagnosis()}", IconTimeout);
            yield return null;
            h.Log($"printer ping: shader {renderer.sharedMaterial.shader.name}, scale {renderer.transform.localScale}, " +
                  $"tint {renderer.color}");
            string look = GamePingLook(renderer);
            if (look != null) throw h.Fail($"the ping of {target.name}: {look}");
            yield return h.Screenshot("printer_ping");
        }

        // How a ping's icon differs from the game's ping prefab's (material shader, scale) or isn't drawn untinted;
        // null if it doesn't.
        private static string GamePingLook(SpriteRenderer renderer)
        {
            GameObject prefab = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Common/PingIndicator.prefab")
                .WaitForCompletion();
            PingIndicator ping = prefab ? prefab.GetComponent<PingIndicator>() : null;
            SpriteRenderer template = ping ? ping.interactablePingGameObjects[0].GetComponent<SpriteRenderer>() : null;
            if (!template) return "the game's ping prefab has no object icon to compare with";
            if (renderer.sharedMaterial.shader != template.sharedMaterial.shader)
            {
                return $"drawn with {renderer.sharedMaterial.shader.name}, not the game's {template.sharedMaterial.shader.name}";
            }
            if (renderer.transform.localScale != template.transform.localScale)
            {
                return $"scaled {renderer.transform.localScale}, not the game's {template.transform.localScale}";
            }
            if (renderer.color != Color.white) return $"tinted {renderer.color}";
            return null;
        }

        private static SpriteRenderer PingRenderer(GameObject target)
        {
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (ping && ping.pingTarget == target && ping.interactablePingGameObjects.Length > 0)
                {
                    return ping.interactablePingGameObjects[0].GetComponent<SpriteRenderer>();
                }
            }
            return null;
        }

        private static SpriteRenderer MarkerRenderer(GameObject target)
        {
            foreach (PositionIndicator indicator in PositionIndicator.instancesList)
            {
                if (indicator && indicator.targetTransform == target.transform && indicator.insideViewObject)
                {
                    return indicator.insideViewObject.GetComponent<SpriteRenderer>();
                }
            }
            return null;
        }
    }
}
