using System.Collections;
using System.Collections.Generic;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace SevenUI.Tests
{
    // SevenUI's object icons (ObjectIcons): on Drifter's bag card (BagIconsStyler), on a ping and on a Radar Scanner marker
    // (PingIcons), each shown for the object's kind, and the game's icon back with its setting off.
    internal static class ObjectIconScenarios
    {
        private const string IconPrefix = "SevenUI_";
        private const float IconTimeout = 3f;
        private const float RevealSeconds = 30f;
        private const float TintSettleSeconds = 0.2f;
        private const string TeleporterSprite = "TeleporterSprite";
        private const int MultishopTerminals = 3;
        private const string TerminalIcon = "terminal";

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
            yield return new Scenario(1, "object_icons_teleporter", Stages.TitanicPlains, Teleporter);
        }

        // As Drifter: each kind grabbed shows its icon on the bag card; with DrifterBagIcons off the card shows the
        // game's icon, and its own again when turned back on.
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

        // A ping of a chest shows the chest icon at the game's sprite's size; with PingIcons off, the game's sprite.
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
        }

        // A Radar Scanner marker on a Shrine of Chance shows its icon (the reveal the scanner's pulse makes, on one object).
        private static IEnumerator Radar(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, true);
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
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's icon on the radar marker with PingIcons off, not {renderer.sprite.name}", IconTimeout);
        }

        // The teleporter's marker, shown once the teleporter is found (made active here as discovery does), shows the
        // teleporter all in white, still tinted by the game by its charge state; the game's icon with PingIcons off.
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
            h.SetConfig(SevenUIPlugin.Settings.PingIcons, false);
            yield return h.Until(() => !renderer.sprite.name.StartsWith(IconPrefix),
                () => $"the game's icon on the teleporter marker with PingIcons off, not {renderer.sprite.name}", IconTimeout);
            yield return h.Until(() => !TeleporterDot(renderer),
                () => "the teleporter marker's red dot gone with PingIcons off", IconTimeout);
        }

        private static SpriteRenderer TeleporterDot(SpriteRenderer marker)
        {
            foreach (SpriteRenderer child in marker.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (child != marker) return child;
            }
            return null;
        }

        private static string CardTexture(Harness h)
        {
            BaggedCardController card = DrifterBag.FindCard(h);
            return card && card.portraitIconImage && card.portraitIconImage.texture ? card.portraitIconImage.texture.name : null;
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
