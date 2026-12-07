using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace SevenUI.Tests
{
    // Drifter's bag display as SevenUI's panel (BagPanel): what she carries shows over M1 to R with its icon, name,
    // weight and durability (health for a creature), read from the same sources as the game's display, which stays
    // under it invisible; the game's display comes back with the setting off; and the panel goes when what she
    // carries is thrown.
    internal static class BagPanelScenarios
    {
        private const float PanelTimeout = 3f;
        // In the design canvas's pixels: how far the panel may sit from its place over the slots.
        private const float PlaceTolerance = 1.5f;
        private const string IconPrefix = "SevenUI_";
        private const int LowDurability = 2;
        private const float ColorTolerance = 0.02f;
        private const float PixelTolerance = 0.05f;
        private const string BodyStateMachine = "Body";
        private const float SpawnTimeout = 10f;
        private const float ClearSeconds = 1f;
        private const string NoEnemies = "no_enemies";
        private const float MonsterHealthFraction = 0.2f;
        // How long the throw (the skill that replaces Repossess while the bag is full) may take to empty the bag.
        private const float ThrowTimeout = 8f;

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "bag_panel_object", Stages.TitanicPlains, Objects);
            yield return new Scenario(1, "bag_panel_creature", Stages.TitanicPlains, Creature);
            yield return new Scenario(1, "bag_panel_throw", Stages.TitanicPlains, Throw);
        }

        // A chest: medium weight, a pip per smack, red pips at the game's low mark; a Shrine of Chance: heavy. The game's
        // display is invisible under the panel, and back with DrifterBagPanel off.
        private static IEnumerator Objects(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, true);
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

            SpecialObjectAttributes chest = null;
            yield return DrifterBag.Spawn(h, GameNames.SmallChest, found => chest = found);
            if (!chest) throw h.Fail($"{GameNames.SmallChest} spawned nothing the bag takes");
            h.OnCleanup(() => DrifterBag.Discard(chest));
            string problem = null;
            yield return DrifterBag.Grab(h, repossess, bag, chest, reason => problem = reason);
            if (problem != null) throw h.Skip($"the chest wasn't grabbed: {problem}");

            BagPanel panel = null;
            yield return h.Until(() => (panel = Panel()) != null && panel.Name.text == DrifterBag.FindCard(h).nameLabel.text,
                () => $"the bag panel naming {chest.bestName} {h.Diagnosis()}", PanelTimeout);
            ExpectIcon(h, panel, "chest");
            ExpectWeight(h, panel, bag.baggedMass, "Medium");
            ExpectDurability(h, panel, chest, "Durability");
            ExpectPlace(h, panel);
            ExpectGameHidden(h, panel.Card, true);

            // Server state; the runner is the host. At the game's low mark the pips left turn red.
            chest.Networkdurability = LowDurability;
            yield return h.Until(() => panel.Count.text.Contains(LowDurability.ToString()),
                () => $"the count at {LowDurability}, not '{panel.Count.text}'", PanelTimeout);
            ExpectDurability(h, panel, chest, "Durability");
            if (!Near(panel.Pips[0].color, Palette.CountLegendary)) throw h.Fail($"the pips left are {panel.Pips[0].color}, not red");

            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, false);
            yield return h.Until(() => Panel() == null && !panel.Holder, "the bag panel gone with DrifterBagPanel off", PanelTimeout);
            ExpectGameHidden(h, DrifterBag.FindCard(h), false);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, true);
            yield return h.Until(() => (panel = Panel()) != null, "the bag panel back with DrifterBagPanel on", PanelTimeout);
            ExpectGameHidden(h, panel.Card, true);
            yield return DrifterBag.Empty(h, repossess, bag);
            DrifterBag.Discard(chest);
            yield return h.Until(() => Panel() == null, "the bag panel gone with the bag empty", PanelTimeout);

            SpecialObjectAttributes shrine = null;
            yield return DrifterBag.Spawn(h, GameNames.ShrineOfChance, found => shrine = found);
            if (!shrine) throw h.Fail($"{GameNames.ShrineOfChance} spawned nothing the bag takes");
            h.OnCleanup(() => DrifterBag.Discard(shrine));
            yield return DrifterBag.Grab(h, repossess, bag, shrine, reason => problem = reason);
            if (problem != null) throw h.Skip($"the Shrine of Chance wasn't grabbed: {problem}");
            yield return h.Until(() => (panel = Panel()) != null && panel.Name.text == DrifterBag.FindCard(h).nameLabel.text,
                () => $"the bag panel naming {shrine.bestName} {h.Diagnosis()}", PanelTimeout);
            ExpectIcon(h, panel, "chance");
            ExpectWeight(h, panel, bag.baggedMass, "Heavy");
            ExpectDurability(h, panel, shrine, "Durability");
            yield return DrifterBag.Empty(h, repossess, bag);
        }

        // A Lemurian at low health: its portrait, its weight, its health as a bar with red at the game's low-health line.
        private static IEnumerator Creature(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagIcons, true);
            yield return ScreenshotScenarios.TurnInto(h, GameNames.Drifter);
            CharacterBody body = Harness.LocalBody;
            DrifterBagController bag = body.GetComponent<DrifterBagController>();
            if (!bag) throw h.Fail("the Drifter has no DrifterBagController");
            h.OnCleanup(() =>
            {
                if (bag && bag.bagFull) bag.ResetBaggedObject();
            });
            // The stage's own monsters would be grabbed in its place, so they are stopped and cleared.
            h.Cmd($"{NoEnemies} 1");
            h.OnCleanup(() => h.Cmd($"{NoEnemies} 0"));
            h.Cmd(Commands.KillAll);
            yield return h.Wait(ClearSeconds);
            CharacterBody monster = null;
            yield return h.Spawned<CharacterBody>($"{Commands.SpawnAi} {GameNames.ExecutableMonster} 1", found => monster = found);
            h.OnCleanup(() =>
            {
                if (monster && monster.healthComponent && monster.healthComponent.alive) monster.healthComponent.Suicide();
            });
            yield return h.Until(() => monster && monster.inventory, "the Lemurian's inventory");
            EntityStateMachine monsterBody = EntityStateMachine.FindByCustomName(monster.gameObject, BodyStateMachine);
            yield return h.Until(() => !monster || !monsterBody || monsterBody.IsInMainState(), "the Lemurian out of the ground",
                SpawnTimeout);
            foreach (RoR2.CharacterAI.BaseAI ai in monster.master.GetComponents<RoR2.CharacterAI.BaseAI>())
            {
                ai.enabled = false;
            }
            // Server state; the runner is the host.
            monster.healthComponent.Networkhealth = monster.healthComponent.fullHealth * MonsterHealthFraction;
            if (!monster.healthComponent.alive) throw h.Fail("the Lemurian was gone before Drifter could bag it");
            yield return DrifterBag.Put(h, body, bag, monster.gameObject, Util.GetBestBodyName(monster.gameObject));

            BagPanel panel = null;
            yield return h.Until(() => (panel = Panel()) != null && panel.DetailLabel.text == "Health",
                () => $"the bag panel showing the Lemurian's health {h.Diagnosis()}", PanelTimeout);
            if (panel.Icon.texture != monster.portraitIcon)
            {
                throw h.Fail($"the panel shows {(panel.Icon.texture ? panel.Icon.texture.name : "no icon")}, not the Lemurian's portrait");
            }
            ExpectWeight(h, panel, bag.baggedMass, BagPanel.WeightWord(bag.baggedMass));
            if (!panel.ShowsBar || panel.ShownPips != 0) throw h.Fail("a creature's health as pips, not a bar");
            int health = Mathf.CeilToInt(monster.healthComponent.combinedHealth);
            if (!panel.Count.text.Contains(health.ToString())) throw h.Fail($"the count '{panel.Count.text}', not {health}");
            if (!Near(panel.BarFill.color, Palette.CountLegendary)) throw h.Fail($"the low health bar is {panel.BarFill.color}, not red");
            ExpectPlace(h, panel);
        }

        // What she carries thrown with the skill, not reset: the panel goes with the game's display and leaves nothing
        // behind under the HUD; the next thing grabbed (a barrel, light) gets a panel of its own showing it, and goes
        // the same way when thrown.
        private static IEnumerator Throw(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.DrifterBagPanel, true);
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

            var kinds = new (string Card, string Icon)[] { (GameNames.SmallChest, "chest"), (GameNames.Barrel, "barrel") };
            foreach (var kind in kinds)
            {
                SpecialObjectAttributes target = null;
                yield return DrifterBag.Spawn(h, kind.Card, found => target = found);
                if (!target) throw h.Fail($"{kind.Card} spawned nothing the bag takes");
                h.OnCleanup(() => DrifterBag.Discard(target));
                string problem = null;
                yield return DrifterBag.Grab(h, repossess, bag, target, reason => problem = reason);
                if (problem != null) throw h.Skip($"{kind.Card} wasn't grabbed: {problem}");

                BagPanel panel = null;
                yield return h.Until(() => (panel = Panel()) != null && panel.Name.text == DrifterBag.FindCard(h).nameLabel.text,
                    () => $"the bag panel naming {target.bestName} {h.Diagnosis()}", PanelTimeout);
                if (PanelCount(h) != 1) throw h.Fail($"{PanelCount(h)} bag panels under the HUD with {target.bestName} in the bag");
                ExpectIcon(h, panel, kind.Icon);
                ExpectWeight(h, panel, bag.baggedMass, BagPanel.WeightWord(bag.baggedMass));
                ExpectDurability(h, panel, target, "Durability");
                ExpectPlace(h, panel);

                if (repossess.activationState.stateType != typeof(EntityStates.Drifter.EmptyBag))
                {
                    throw h.Fail($"with the bag full the skill runs {repossess.activationState.stateType?.Name}, not the throw");
                }
                yield return h.Until(() => repossess.CanExecute(), "the throw ready", ThrowTimeout);
                if (!repossess.ExecuteIfReady()) throw h.Fail("the throw didn't start");
                yield return h.Until(() => !bag.bagFull, () => $"{target.bestName} thrown out of the bag {h.Diagnosis()}", ThrowTimeout);
                yield return h.Until(() => Panel() == null && PanelCount(h) == 0,
                    () => $"the bag panel gone after the throw, not {PanelCount(h)} left under the HUD", PanelTimeout);
                yield return DrifterBag.ExpectCardGone(h, $"{target.bestName} thrown");
                h.Log($"{target.bestName} thrown: the panel went with the game's display");
                DrifterBag.Discard(target);
            }
        }

        // Every panel holder under the HUD, live or left behind.
        private static int PanelCount(Harness h)
        {
            int count = 0;
            foreach (RectTransform rect in SevenUIChecks.HudRoot(h).GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == BagPanel.HolderName) count++;
            }
            return count;
        }

        private static BagPanel Panel()
        {
            SevenUIController controller = SevenUIChecks.Controller;
            if (!controller) return null;
            foreach (BagPanel panel in controller.BagPanels.Panels)
            {
                if (panel.Alive && panel.Holder.gameObject.activeInHierarchy) return panel;
            }
            return null;
        }

        private static void ExpectIcon(Harness h, BagPanel panel, string key)
        {
            string name = panel.Icon.texture ? panel.Icon.texture.name : "none";
            if (name != IconPrefix + key) throw h.Fail($"the panel's icon is {name}, not {IconPrefix + key}");
        }

        private static void ExpectWeight(Harness h, BagPanel panel, float mass, string word)
        {
            if (panel.Weight.text != word) throw h.Fail($"mass {mass} shown as '{panel.Weight.text}', not '{word}'");
            Color expected = BagPanel.WeightColor(mass);
            if (!Near(panel.Weight.color, expected) || !Near(panel.WeightGlyph.color, expected))
            {
                throw h.Fail($"mass {mass} colored {panel.Weight.color}, not {expected}");
            }
            h.Log($"weight: mass {mass} shows '{word}'");
        }

        // The pips sit on whole screen pixels with every gap the same number of pixels, as the Karma row's segments do:
        // the design's 2px gap is 2.67 pixels at 1440p, which drew 2 or 3 wide before.
        private static void ExpectEvenPips(Harness h, BagPanel panel)
        {
            Camera eye = PixelSpans.Eye(panel.Pips[0]);
            List<Rect> boxes = panel.Pips.Take(panel.ShownPips)
                .Select(pip => CanvasLayoutChecks.OnScreen(eye, pip.rectTransform)).OrderBy(box => box.xMin).ToList();
            string pixels = string.Join(", ", boxes.Select(box => $"{box.xMin:F2}..{box.xMax:F2}"));
            bool Whole(float x) => Mathf.Abs(x - Mathf.Round(x)) <= PixelTolerance;
            if (boxes.Any(box => !Whole(box.xMin) || !Whole(box.xMax))) throw h.Fail($"pip edges off whole pixels: {pixels}");
            List<float> gaps = new List<float>();
            for (int i = 1; i < boxes.Count; i++)
            {
                gaps.Add(boxes[i].xMin - boxes[i - 1].xMax);
            }
            if (gaps.Any(gap => gap < 1f - PixelTolerance || Mathf.Abs(gap - gaps[0]) > PixelTolerance))
            {
                throw h.Fail($"pip gaps differ: {string.Join(", ", gaps.Select(gap => gap.ToString("F2")))} px ({pixels})");
            }
            h.Log($"{boxes.Count} pips, gaps of {(gaps.Count > 0 ? gaps[0] : 0f):F0} px");
        }

        // One pip per smack it can take, the ones left lit, and the count beside its label.
        private static void ExpectDurability(Harness h, BagPanel panel, SpecialObjectAttributes target, string label)
        {
            if (panel.DetailLabel.text != label) throw h.Fail($"the label '{panel.DetailLabel.text}', not '{label}'");
            if (panel.ShownPips != target.maxDurability)
            {
                throw h.Fail($"{panel.ShownPips} pips for {target.maxDurability} durability");
            }
            int lit = 0;
            for (int i = 0; i < panel.ShownPips; i++)
            {
                if (!Near(panel.Pips[i].color, Palette.Trough)) lit++;
            }
            if (lit != target.durability) throw h.Fail($"{lit} pips lit for {target.durability} durability left");
            if (!panel.Count.text.Contains($">{target.durability}<") || !panel.Count.text.Contains($" / {target.maxDurability}"))
            {
                throw h.Fail($"the count '{panel.Count.text}' for {target.durability} of {target.maxDurability}");
            }
            h.Log($"durability {target.durability} of {target.maxDurability}: {lit} pips lit");
            ExpectEvenPips(h, panel);
        }

        // Its left edge on M1's, its right edge on R's, and its bottom the gap above them.
        private static void ExpectPlace(Harness h, BagPanel panel)
        {
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            RectTransform first = (RectTransform)hud.skillIcons[0].transform;
            RectTransform last = (RectTransform)hud.skillIcons[3].transform;
            RectTransform holder = panel.Holder;
            Rect slot = InHolder(holder, first);
            Rect end = InHolder(holder, last);
            Rect box = holder.rect;
            float bottomGap = box.yMin - slot.yMax;
            if (Mathf.Abs(box.xMin - slot.xMin) > PlaceTolerance || Mathf.Abs(box.xMax - end.xMax) > PlaceTolerance ||
                Mathf.Abs(bottomGap - BagPanel.RowGap) > PlaceTolerance)
            {
                throw h.Fail($"the panel spans {box.xMin:0.#} to {box.xMax:0.#}, {bottomGap:0.#} above the slots; the slots span " +
                             $"{slot.xMin:0.#} to {end.xMax:0.#} and the gap is {BagPanel.RowGap}");
            }
            if (Mathf.Abs(slot.width - SkillRow.SlotSize) > PlaceTolerance)
            {
                throw h.Fail($"a slot is {slot.width:0.#} of the panel's pixels wide, not {SkillRow.SlotSize}");
            }
        }

        private static Rect InHolder(RectTransform holder, RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = holder.InverseTransformPoint(corners[0]);
            Vector3 max = holder.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The game's display: each of its parts faded out under the panel, or all shown.
        private static void ExpectGameHidden(Harness h, BaggedCardController card, bool hidden)
        {
            if (!card) throw h.Fail("no bag display");
            RectTransform overlay = BagPanel.OverlayOf(card);
            foreach (Transform child in overlay)
            {
                if (child.name == BagPanel.HolderName) continue;
                CanvasGroup group = child.GetComponent<CanvasGroup>();
                float alpha = group ? group.alpha : 1f;
                if (hidden ? alpha > 0f : alpha < 1f)
                {
                    throw h.Fail($"the game's {child.name} at alpha {alpha} {(hidden ? "under the panel" : "with the panel off")}");
                }
            }
        }

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance && Mathf.Abs(a.b - b.b) < ColorTolerance;
    }
}
