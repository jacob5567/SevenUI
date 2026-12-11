using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SevenUI.Tests
{
    // The FlatPanels setting: the top-right panels are flat, the run info shows the mod's difficulty bar, the objective
    // panel has a header strip, the top bars take the design canvas's width, TightMargins moves the corners to the
    // canvas's margins, and turning it off brings back the game's panels, widths and margins. LookingGlass's copy of the
    // objective panel shows its stats in two columns.
    internal static class PanelScenarios
    {
        private const float GridTolerance = 0.01f;
        private const float RepairSeconds = 1f;
        // Between the trade's taking and giving, as the cauldron takes the items before it gives.
        private const float TradeGapSeconds = 0.5f;
        // Plenty for a small chest at any difficulty or stage count the tests reach.
        private const int ChestMoney = 1000;
        // The game counts the shown amount up over about this long.
        private const float CountUpSeconds = 3f;
        // Long enough for the pause menu to pan and fade in before its screenshot.
        private const float PauseSettleSeconds = 0.6f;
        private const float PauseTolerance = 1f;
        // Long enough for the HUD to follow a changed special or buff, so a count that wrongly shows has appeared.
        private const float DesperadoSettleSeconds = 0.5f;
        // Long enough for the chat's input to fade in before its screenshot.
        private const float ChatSettleSeconds = 0.3f;
        // How long a pushed notification can wait behind others in the queue, and how long it takes to fade in.
        private const float NotificationShownTimeout = 30f;
        private const float NotificationFadeInSeconds = 0.5f;
        // The Trial of Infernal Greed's texts.
        private const string TrialNameToken = "QUEST_TRIAL_SADISMMONEY_NAME";
        private const string TrialDescriptionToken = "QUEST_TRIAL_SADISMMONEY_DESC";
        private const float TrialNotificationSeconds = 2f;
        // The health bar fits about a dozen buff slots across.
        private const int ManyBuffs = 20;
        private const int MarkedStacks = 3;
        private const int StackedBuffCount = 3;
        private const int AllyCount = 2;
        // One, so its card keeps the game's health bar: allies of one kind share a card with a bar split per ally.
        private const int ProtectionAllyCount = 1;
        // Long enough for the Functional Coupler to add its equipment set.
        private const float DeckSettleSeconds = 0.5f;
        // Two Couplers: three equipment, the one in use and two in the deck.
        private const int DeckCouplers = 2;
        // In the design canvas's pixels on its 1080-pixel-high screen.
        private const float DeckTolerance = 2f;
        private const float DeckCanvasHeight = 1080f;
        // The badge's side as a share of the slot's (34 of 90), to within a tenth of the slot.
        private const float BadgeShare = 34f / 90f;
        private const float BadgeShareTolerance = 0.04f;
        // The next equipment's recharge, long enough to read the ring and seconds, and the most a grey icon's red may be.
        private const float RechargeSeconds = 30f;
        private const float RechargeGreyMax = 0.9f;
        // Enough lone allies past the compact rows to need the more row, whatever the room above the chat.
        private const int MaxOverflowPairs = 20;
        private const int GroupedDroneCount = 3;
        // Barrier decays, so plenty for both looks' checks.
        private const float ProtectionBarrierShare = 0.8f;

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "hud_faces_screen", Stages.TitanicPlains, HudFacesScreen);
            yield return new Scenario(1, "tight_margins_switch", Stages.TitanicPlains, TightMarginsSwitch);
            yield return new Scenario(1, "run_info_is_flat", Stages.TitanicPlains, RunInfoIsFlat);
            yield return new Scenario(1, "eclipse_and_karma_shown", Stages.TitanicPlains, EclipseAndKarmaShown);
            yield return new Scenario(1, "artifacts_in_run_info", Stages.TitanicPlains, ArtifactsInRunInfo);
            yield return new Scenario(1, "objective_panel_is_flat", Stages.TitanicPlains, ObjectivePanelIsFlat);
            yield return new Scenario(1, "player_bars_are_flat", Stages.TitanicPlains, PlayerBarsAreFlat);
            yield return new Scenario(1, "buffs_wrap_in_rows", Stages.TitanicPlains, BuffsWrapInRows);
            yield return new Scenario(1, "skill_slots_are_flat", Stages.TitanicPlains, SkillSlotsAreFlat);
            yield return new Scenario(1, "notification_icons_in_slot", Stages.TitanicPlains, NotificationIconsInSlot);
            yield return new Scenario(1, "notification_icons_in_slot_drone_tech", Stages.TitanicPlains, DroneTechNotificationIconsInSlot);
            yield return new Scenario(1, "transformation_notification_blend", Stages.TitanicPlains, TransformationNotificationBlend);
            yield return new Scenario(1, "void_transformation_notification_blend", Stages.TitanicPlains,
                VoidTransformationNotificationBlend);
            yield return new Scenario(1, "stocks_in_slot_corners", Stages.TitanicPlains, StocksInSlotCorners);
            yield return new Scenario(1, "ally_cards_not_compact", Stages.TitanicPlains, AllyCardsNotCompact);
            yield return new Scenario(1, "ally_cards_not_grouped", Stages.TitanicPlains, AllyCardsNotGrouped);
            yield return new Scenario(1, "hud_lean_kept", Stages.TitanicPlains, HudLeanKept);
            yield return new Scenario(1, "next_equipment_deck_swaps", Stages.TitanicPlains, NextEquipmentDeckSwaps);
            yield return new Scenario(1, "equipment_deck_shows_with_empty_next", Stages.TitanicPlains, DeckShowsWithEmptyNext);
            yield return new Scenario(1, "equipment_deck_keys_clear_of_drones", Stages.TitanicPlains, DeckKeysClearOfDrones);
            yield return new Scenario(1, "equipment_deck_keys_clear_of_bag", Stages.TitanicPlains, DeckKeysClearOfBag);
            yield return new Scenario(1, "ntormat_pages_follow_key_item", Stages.TitanicPlains, NtormatPagesFollowKeyItem);
            yield return new Scenario(1, "top_is_flat", Stages.TitanicPlains, TopIsFlat);
            yield return new Scenario(1, "item_icons_are_flat", Stages.TitanicPlains, ItemIconsAreFlat);
            yield return new Scenario(1, "item_icon_rims", Stages.TitanicPlains, ItemIconRims);
            yield return new Scenario(1, "item_count_clear_of_marks", Stages.TitanicPlains, ItemCountClearOfMarks);
            yield return new Scenario(1, "item_bar_icons_on_one_grid", Stages.TitanicPlains, ItemBarIconsOnOneGrid);
            yield return new Scenario(1, "prompt_is_flat", Stages.TitanicPlains, PromptIsFlat);
            yield return new Scenario(1, "prompt_as_canvas", Stages.TitanicPlains, PromptAsCanvas);
            yield return new Scenario(1, "prompt_strip_health", Stages.TitanicPlains, PromptStripHealth);
            yield return new Scenario(1, "prompt_strip_equipment", Stages.TitanicPlains, PromptStripEquipment);
            yield return new Scenario(1, "prompt_strip_free", Stages.TitanicPlains, PromptStripFree);
            yield return new Scenario(1, "prompt_lunar_cost", Stages.TitanicPlains, PromptLunarCost);
            yield return new Scenario(1, "lunar_coin_flat", Stages.TitanicPlains, LunarCoinFlat);
            yield return new Scenario(1, "scoreboard_and_chat_are_flat", Stages.TitanicPlains, ScoreboardAndChatAreFlat);
            yield return new Scenario(1, "chat_input_outlined", Stages.TitanicPlains, ChatInputOutlined);
            yield return new Scenario(1, "pause_menu_as_canvas", Stages.TitanicPlains, PauseMenuAsCanvas);
            yield return new Scenario(1, "pause_menu_follows_flat_panels", Stages.TitanicPlains, PauseMenuFollowsFlatPanels);
            yield return new Scenario(1, "pause_menu_setting_off", Stages.TitanicPlains, PauseMenuSettingOff);
            yield return new Scenario(1, "timer_hundredths_setting", Stages.TitanicPlains, TimerHundredthsSetting);
            yield return new Scenario(1, "karma_dashes_even", Stages.TitanicPlains, KarmaDashesEven);
            yield return new Scenario(1, "health_regen_setting", Stages.TitanicPlains, HealthRegenSetting);
            yield return new Scenario(1, "hud_settles", Stages.TitanicPlains, HudSettles);
            yield return new Scenario(1, "protection_striped_on_player", Stages.TitanicPlains, ProtectionStripedOnPlayer);
            yield return new Scenario(1, "protection_tinted_with_infusion", Stages.TitanicPlains, ProtectionTintedWithInfusion);
            yield return new Scenario(1, "protection_striped_on_allies", Stages.TitanicPlains, ProtectionStripedOnAllies);
            yield return new Scenario(1, "ally_cards_keep_above_chat", Stages.TitanicPlains, AllyCardsKeepAboveChat);
            yield return new Scenario(1, "turning_off_restores_panels", Stages.TitanicPlains, TurningOffRestoresPanels);
            yield return new Scenario(1, "desperado_count_follows_stacks", Stages.TitanicPlains, DesperadoCountFollowsStacks);
            yield return new Scenario(1, "desperado_count_hidden_with_lights_out", Stages.TitanicPlains,
                DesperadoCountHiddenWithLightsOut);
            yield return new Scenario(1, "desperado_count_hidden_for_other_survivors", Stages.TitanicPlains,
                DesperadoCountHiddenForOtherSurvivors);
            yield return new Scenario(1, "lookingglass_stats_in_columns", Stages.TitanicPlains, LookingGlassStatsInColumns);
        }

        private static IEnumerator HudFacesScreen(Harness h)
        {
            yield return h.ExpectHudLevel();
        }

        // With TimerHundredths on, the run timer shows the game's hundredths and still ends left of the stage text; off
        // again, they are gone. Both with no restart.
        private static IEnumerator TimerHundredthsSetting(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.OnCleanup(() => h.SetConfig(settings.TimerHundredths, false));
            yield return h.ExpectHudLevel();
            h.SetConfig(settings.TimerHundredths, true);
            yield return h.ExpectTimerHundredths(true);
            yield return h.Screenshot("timer_hundredths_on");
            h.SetConfig(settings.TimerHundredths, false);
            yield return h.ExpectTimerHundredths(false);
        }

        // With ShowHealthRegen off, the regeneration text beside the health numbers is empty while the numbers stay; on
        // again, it comes back. Both with no restart.
        private static IEnumerator HealthRegenSetting(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.OnCleanup(() => h.SetConfig(settings.ShowHealthRegen, true));
            yield return h.ExpectHudLevel();
            h.SetConfig(settings.ShowHealthRegen, false);
            yield return h.ExpectHealthRegen(false);
            h.SetConfig(settings.ShowHealthRegen, true);
            yield return h.ExpectHealthRegen(true);
        }

        // Both ways; the top bars keep the canvas's width either way.
        private static IEnumerator TightMarginsSwitch(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.TightMargins, true);
            yield return h.ExpectHudAtCanvasMargins();
            yield return h.ExpectTopBarsAtCanvasWidth();
            h.SetConfig(SevenUIPlugin.Settings.TightMargins, false);
            yield return h.ExpectHudAtGameMargins();
            yield return h.ExpectTopBarsAtCanvasWidth();
        }

        // Each Eclipse level by name, the longest with Karma at its highest, and Karma turned off again. A run starts
        // with Karma on when the lobby's starting Karma rule is set, so it is turned off first.
        private static IEnumerator EclipseAndKarmaShown(Harness h)
        {
            RunSetUp.SetKarma(h, RunSetUp.KarmaOff);
            for (DifficultyIndex eclipse = DifficultyIndex.Eclipse1; eclipse <= DifficultyIndex.Eclipse8; eclipse++)
            {
                RunSetUp.SetDifficulty(h, eclipse);
                yield return h.ExpectDifficultyAndKarmaShown(RunSetUp.KarmaOff);
            }
            RunSetUp.SetKarma(h, KarmaManager.maxKarma);
            yield return h.ExpectDifficultyAndKarmaShown(KarmaManager.maxKarma);
            RunSetUp.SetKarma(h, 1);
            yield return h.ExpectDifficultyAndKarmaShown(1);
            RunSetUp.SetKarma(h, RunSetUp.KarmaOff);
            yield return h.ExpectDifficultyAndKarmaShown(RunSetUp.KarmaOff);
        }

        // With Karma on, the gaps between the Karma row's segments are as wide on the screen, each a whole number of
        // pixels, and the segments are within a pixel of each other. Sets Karma itself and puts it back.
        private static IEnumerator KarmaDashesEven(Harness h)
        {
            RunSetUp.SetKarma(h, 3);
            yield return h.ExpectDifficultyAndKarmaShown(3);
            string look = null;
            yield return h.Until(
                () =>
                {
                    DifficultyBarController bar = UnityEngine.Object.FindObjectOfType<DifficultyBarController>();
                    RectTransform row = bar ? bar.transform.Find(KarmaRow.RowName) as RectTransform : null;
                    if (!row || !row.gameObject.activeInHierarchy) return false;
                    Camera eye = PixelSpans.Eye(row);
                    List<Rect> spans = row.GetComponentsInChildren<Image>()
                        .Where(image => image.name == KarmaRow.SegmentName)
                        .Select(image => CanvasLayoutChecks.OnScreen(eye, image.rectTransform))
                        .OrderBy(rect => rect.xMin).ToList();
                    if (spans.Count != KarmaManager.maxKarma) return false;
                    List<float> gaps = new List<float>();
                    for (int i = 1; i < spans.Count; i++)
                    {
                        gaps.Add(spans[i].xMin - spans[i - 1].xMax);
                    }
                    float narrowest = spans.Min(rect => rect.width);
                    float widest = spans.Max(rect => rect.width);
                    look = $"gaps {string.Join(", ", gaps.Select(gap => gap.ToString("0.##")))}, widths " +
                           $"{string.Join(", ", spans.Select(rect => rect.width.ToString("0.##")))}";
                    return gaps.All(gap => Mathf.Abs(gap - gaps[0]) < 0.05f && Mathf.Abs(gap - Mathf.Round(gap)) < 0.05f) &&
                           gaps[0] >= 1f && widest - narrowest <= 1.05f && narrowest >= 1f;
                },
                () => $"the Karma row's segments on whole pixels with equal gaps ({look}) {h.Diagnosis()}");
            RunSetUp.SetKarma(h, RunSetUp.KarmaOff);
            yield return h.ExpectDifficultyAndKarmaShown(RunSetUp.KarmaOff);
        }

        // Artifacts whose effects wait for a stage, a spawn or a death, so turning them on mid-stage leaves the test's
        // player alone (unlike Glass's health or Death's shared fate). Read when a scenario runs, after the content
        // has loaded.
        private static ArtifactDef[] FewArtifacts() => new[]
        {
            RoR2Content.Artifacts.Command, RoR2Content.Artifacts.Sacrifice, RoR2Content.Artifacts.Swarms,
        };

        // More than the seven that fit at full size, so the icons shrink.
        private static ArtifactDef[] ManyArtifacts() => FewArtifacts().Concat(new[]
        {
            RoR2Content.Artifacts.EliteOnly, RoR2Content.Artifacts.Bomb, RoR2Content.Artifacts.WeakAssKnees,
            RoR2Content.Artifacts.WispOnDeath, RoR2Content.Artifacts.SingleMonsterType, RoR2Content.Artifacts.MixEnemy,
            RoR2Content.Artifacts.FriendlyFire, RoR2Content.Artifacts.RandomSurvivorOnRespawn,
        }).ToArray();

        // The artifacts in a row of the run info, under Karma's while it shows, shrinking to stay on one line, and
        // gone with the last artifact.
        private static IEnumerator ArtifactsInRunInfo(Harness h)
        {
            RunSetUp.SetKarma(h, RunSetUp.KarmaOff);
            RunSetUp.SetArtifacts(h);
            yield return h.ExpectArtifactsShown(0);
            RunSetUp.SetArtifacts(h, FewArtifacts());
            yield return h.ExpectArtifactsShown(FewArtifacts().Length);
            yield return h.Screenshot("few");
            RunSetUp.SetKarma(h, 2);
            yield return h.ExpectDifficultyAndKarmaShown(2);
            yield return h.ExpectArtifactsShown(FewArtifacts().Length);
            yield return h.Screenshot("with_karma");
            RunSetUp.SetArtifacts(h, ManyArtifacts());
            yield return h.ExpectArtifactsShown(ManyArtifacts().Length);
            yield return h.Screenshot("many");
            RunSetUp.SetArtifacts(h);
            yield return h.ExpectArtifactsShown(0);
        }

        // The canvas's run info has no Karma or artifacts row; a run started with either lobby rule set would show one.
        private static IEnumerator RunInfoIsFlat(Harness h)
        {
            RunSetUp.SetKarma(h, RunSetUp.KarmaOff);
            RunSetUp.SetArtifacts(h);
            yield return h.ExpectRunInfoFlat();
            yield return h.ExpectRunInfoAsCanvas();
            yield return h.ExpectRunInfoCanvasHeight();
        }

        // More max health changes both numbers, so the text has to keep up after the switch from sprite digits.
        private static IEnumerator PlayerBarsAreFlat(Harness h)
        {
            yield return h.ExpectPlayerBarsFlat();
            yield return h.ExpectPlayerBarsAsCanvas();
            h.Cmd($"{Commands.GiveItem} {GameNames.Knurl} 1");
            yield return h.Wait(0.5f);
            yield return h.ExpectPlayerBarsFlat();
        }

        // More buffs than fit on one row of the health bar's width, then the game's look and back.
        private static IEnumerator BuffsWrapInRows(Harness h)
        {
            GiveBuffs(h, ManyBuffs);
            GiveStacks(h, StackedBuffCount);
            yield return h.ExpectBuffsInRows(2);
            yield return h.ExpectBuffPicturesFillSquares();
            yield return h.ExpectBuffCountsInCorner();
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.ExpectBuffsInGameRow();
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            yield return h.ExpectBuffsInRows(2);
        }

        // The item bar's icons stay on one grid at one size. With a full bar, a Lunar Cauldron's trade (three items taken
        // in one frame, a green given after) leaves every icon alike. Then an icon the game left at another size and place
        // (as it can after the bar's width changes; see ItemBarRepair), made here by hand as the new icon appears, is put
        // back on the grid by SevenUI within a few frames.
        private static IEnumerator ItemBarIconsOnOneGrid(Harness h)
        {
            const int Held = 24;
            const int Traded = 3;
            const float WrongScale = 1.25f;
            Inventory inventory = Harness.LocalBody.inventory;
            ItemDef[] whites = ItemCatalog.allItemDefs
                .Where(item => item.tier == ItemTier.Tier1 && !item.hidden && !item.ContainsTag(ItemTag.WorldUnique) && inventory.GetItemCountPermanent(item) == 0)
                .Take(Held).ToArray();
            ItemDef[] greens = ItemCatalog.allItemDefs
                .Where(item => item.tier == ItemTier.Tier2 && !item.hidden && !item.ContainsTag(ItemTag.WorldUnique) && inventory.GetItemCountPermanent(item) == 0)
                .Take(2).ToArray();
            if (whites.Length < Held || greens.Length < 2) throw h.Skip($"the game has {whites.Length} white and {greens.Length} green items to give");
            List<ItemDef> given = new List<ItemDef>();
            h.OnCleanup(() =>
            {
                foreach (ItemDef item in given)
                {
                    if (inventory && inventory.GetItemCountPermanent(item) > 0) inventory.RemoveItemPermanent(item);
                }
            });
            foreach (ItemDef item in whites)
            {
                inventory.GiveItemPermanent(item);
                given.Add(item);
            }
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            ItemInventoryDisplay bar = hud.itemInventoryDisplay;
            string problem = null;
            yield return h.Until(() => (problem = OffGrid(bar, Held)) == null, () => $"the bar with {Held} items: {problem}");

            // The cauldron's trade.
            for (int i = 0; i < Traded; i++)
            {
                inventory.RemoveItemPermanent(whites[i]);
            }
            yield return h.Wait(TradeGapSeconds);
            inventory.GiveItemPermanent(greens[0]);
            given.Add(greens[0]);
            int count = Held - Traded + 1;
            yield return h.Until(() => (problem = OffGrid(bar, count)) == null, () => $"the bar after a cauldron's trade: {problem}");
            yield return h.Screenshot("item_bar_after_trade");

            // An icon left at another size, as the game can leave the newest one.
            inventory.GiveItemPermanent(greens[1]);
            given.Add(greens[1]);
            count++;
            yield return h.Until(() => bar.GetComponentsInChildren<ItemIcon>().Length == count, $"the bar's {count}th icon");
            RectTransform newest = bar.GetComponentsInChildren<ItemIcon>().Last().rectTransform;
            newest.localScale *= WrongScale;
            newest.localPosition += new Vector3(newest.rect.width, -newest.rect.height, 0f);
            yield return h.Until(() => (problem = OffGrid(bar, count)) == null, () => $"an icon left off the grid wasn't put back: {problem}", RepairSeconds);
        }

        // Null when the bar shows this many icons, all at one scale, each a whole number of icon widths from the first
        // across and down (the game's grid); otherwise what differs.
        private static string OffGrid(ItemInventoryDisplay bar, int count)
        {
            ItemIcon[] icons = bar.GetComponentsInChildren<ItemIcon>();
            if (icons.Length != count) return $"{icons.Length} icons, not {count}";
            Vector3 scale = icons[0].rectTransform.localScale;
            float size = bar.itemIconPrefabWidth * scale.x;
            Vector3 first = icons[0].rectTransform.localPosition;
            for (int i = 1; i < icons.Length; i++)
            {
                RectTransform icon = icons[i].rectTransform;
                if (Mathf.Abs(icon.localScale.x - scale.x) > GridTolerance) return $"icon {i} is at scale {icon.localScale.x:0.###}, the first at {scale.x:0.###}";
                Vector3 offset = (icon.localPosition - first) / size;
                if (Mathf.Abs(offset.x - Mathf.Round(offset.x)) > GridTolerance || Mathf.Abs(offset.y - Mathf.Round(offset.y)) > GridTolerance)
                    return $"icon {i} is {offset.x:0.##} by {offset.y:0.##} icons from the first, off the grid";
            }
            return null;
        }

        // With temporary and Ethereal (rented) stacks held, each slot's count sits in its top-right corner, clear of the
        // game's cooldown ring and Ethereal mark at the bottom right. Stacks given on the host and taken back at cleanup.
        private static IEnumerator ItemCountClearOfMarks(Harness h)
        {
            Inventory inventory = Harness.LocalBody.inventory;
            ItemIndex temporary = RoR2Content.Items.Hoof.itemIndex;
            ItemIndex rented = RoR2Content.Items.Mushroom.itemIndex;
            inventory.GiveItemTemp(temporary, MarkedStacks);
            inventory.GiveItemRented(rented, MarkedStacks);
            h.OnCleanup(() =>
            {
                if (!inventory) return;
                inventory.RemoveItemTemp(temporary, MarkedStacks);
                inventory.RemoveItemRented(rented, MarkedStacks);
            });
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            string problem = null;
            yield return h.Until(() =>
            {
                ItemIcon[] icons = hud.itemInventoryDisplay.GetComponentsInChildren<ItemIcon>()
                    .Where(icon => icon.itemIndex == temporary || icon.itemIndex == rented).ToArray();
                if (icons.Length < 2)
                {
                    problem = $"{icons.Length} of the 2 marked items in the bar";
                    return false;
                }
                foreach (ItemIcon icon in icons)
                {
                    TMP_Text count = icon.stackText;
                    Image mark = icon.itemIndex == temporary ? icon.durationImage : icon.rentalImage;
                    if (!count || count.text != MarkedStacks.ToString() || count.alignment != TextAlignmentOptions.TopRight)
                    {
                        problem = $"{icon.itemIndex}'s count \"{(count ? count.text : "-")}\" aligned {(count ? count.alignment.ToString() : "-")}";
                        return false;
                    }
                    if (!mark || !mark.isActiveAndEnabled)
                    {
                        problem = $"{icon.itemIndex}'s mark isn't shown";
                        return false;
                    }
                    Rect digits = WorldRect(count.rectTransform, count.textBounds);
                    Rect markBox = WorldRect(mark.rectTransform, new Bounds(mark.rectTransform.rect.center, mark.rectTransform.rect.size));
                    if (digits.Overlaps(markBox))
                    {
                        problem = $"{icon.itemIndex}'s count {digits} overlaps its mark {markBox}";
                        return false;
                    }
                }
                problem = null;
                return true;
            }, () => $"the counts of a temporary and an Ethereal stack clear of their marks: {problem}");
            yield return h.Screenshot("marks");
        }

        // A box in the rect's local space, in world space.
        private static Rect WorldRect(RectTransform rect, Bounds local)
        {
            Vector3 min = rect.TransformPoint(local.min);
            Vector3 max = rect.TransformPoint(local.max);
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        // Distinct shown buffs that aren't elite auras, each taken off again at cleanup. The runner is the host.
        private static void GiveBuffs(Harness h, int count)
        {
            CharacterBody body = Harness.LocalBody;
            foreach (BuffIndex buff in BuffCatalog.nonHiddenBuffIndices
                         .Where(index => BuffCatalog.GetBuffDef(index) is BuffDef def && def.iconSprite && !def.isElite &&
                                         !body.HasBuff(index))
                         .Take(count))
            {
                body.AddBuff(buff);
                h.OnCleanup(() =>
                {
                    if (!body) return;
                    body.RemoveBuff(buff);
                });
            }
        }

        // Stacks of one stacking buff the player doesn't have, counted as stacks, taken off again at cleanup.
        private static void GiveStacks(Harness h, int stacks)
        {
            CharacterBody body = Harness.LocalBody;
            BuffIndex buff = BuffCatalog.nonHiddenBuffIndices.Where(index =>
                    BuffCatalog.GetBuffDef(index) is BuffDef def && def.iconSprite && !def.isElite && def.canStack &&
                    def.stackingDisplayMethod != BuffDef.StackingDisplayMethod.Percentage && def.displayOffset == 0 &&
                    !body.HasBuff(index))
                .DefaultIfEmpty(BuffIndex.None).First();
            if (buff == BuffIndex.None) throw h.Skip("no stacking buff to give");
            for (int i = 0; i < stacks; i++)
            {
                body.AddBuff(buff);
            }
            h.OnCleanup(() =>
            {
                if (!body) return;
                body.SetBuffCount(buff, 0);
            });
        }

        // As Bandit with Desperado: nothing at no stacks, then the buff's icon and count over the special slot, and nothing again
        // once the stacks are gone. Shot with 12 stacks. The buff is set on the host's body, as a kill would.
        private static IEnumerator DesperadoCountFollowsStacks(Harness h)
        {
            yield return h.TurnInto(GameNames.Bandit);
            CharacterBody body = Harness.LocalBody;
            DesperadoChecks.EquipSpecial(h, body, DesperadoChecks.Desperado);
            DesperadoChecks.SetStacks(h, body, 0);
            yield return h.ExpectCountHidden("at no stacks");
            foreach (int stacks in new[] { DesperadoChecks.OneStack, DesperadoChecks.FiveStacks, DesperadoChecks.ManyStacks })
            {
                DesperadoChecks.SetStacksNow(body, stacks);
                yield return h.ExpectCountShows(stacks);
            }
            yield return h.Screenshot("desperado_count");
            DesperadoChecks.SetStacksNow(body, 0);
            yield return h.ExpectCountHidden("with the stacks removed");
        }

        // The buff stays on while the special is Lights Out, which ignores it, so the count stays hidden, and shows when
        // the special is Desperado again.
        private static IEnumerator DesperadoCountHiddenWithLightsOut(Harness h)
        {
            yield return h.TurnInto(GameNames.Bandit);
            CharacterBody body = Harness.LocalBody;
            DesperadoChecks.SetStacks(h, body, DesperadoChecks.FiveStacks);
            Action takeOff = DesperadoChecks.EquipSpecial(h, body, DesperadoChecks.LightsOut);
            yield return h.Wait(DesperadoSettleSeconds);
            yield return h.ExpectCountHidden("with Lights Out equipped and the buff on");
            takeOff();
            DesperadoChecks.EquipSpecial(h, body, DesperadoChecks.Desperado);
            yield return h.ExpectCountShows(DesperadoChecks.FiveStacks);
        }

        // The buff on a survivor without Desperado (the player's own body, Commando) shows nothing.
        private static IEnumerator DesperadoCountHiddenForOtherSurvivors(Harness h)
        {
            yield return h.TurnInto(GameNames.Commando);
            DesperadoChecks.SetStacks(h, Harness.LocalBody, DesperadoChecks.FiveStacks);
            yield return h.Wait(DesperadoSettleSeconds);
            yield return h.ExpectCountHidden("on Commando with the buff on");
        }

        private static IEnumerator SkillSlotsAreFlat(Harness h)
        {
            yield return h.ExpectSkillSlotsFlat();
            yield return h.ExpectExtraKeysPlain();
            yield return h.ExpectExtraIconsFlat();
            yield return h.ExpectTutorialPopupsFlat();
            yield return h.ExpectSlotsSkillSized();
            yield return h.ExpectSkillRowAsCanvas();
            yield return h.ExpectUtilityAreaFollowsRow();
        }

        // A Winnowing trial's notification and a repaired drone's, which the game draws from prefabs of their own with
        // the icon in a frame; the trial's strip in the lime of the trial's icon, the drone's in its kind's color. Pushed
        // straight to the local player's queue, which shows them in turn; the trial's for a short while, so the drone's
        // follows soon.
        // As Commando, whose notifications are the game's plain ones.
        private static IEnumerator NotificationIconsInSlot(Harness h)
        {
            yield return h.TurnInto(GameNames.Commando);
            yield return NotificationsInSlot(h);
        }

        // As Operator, whose drone notification also shows the command the drone can be given (when the player's
        // secondary is Command: Activate), the one that stretched the panel past 500px. Shot with the mod's look and
        // the game's.
        private static IEnumerator DroneTechNotificationIconsInSlot(Harness h)
        {
            yield return h.TurnInto(GameNames.DroneTech);
            yield return NotificationsInSlot(h);
            yield return h.CaptureLooks();
        }

        private static IEnumerator NotificationsInSlot(Harness h)
        {
            CharacterMaster master = Harness.LocalBody.master;
            CharacterMasterNotificationQueue.PushTrialNotification(master, new TrialVariantEventRelay.TrialVariantNotificationInfo
            {
                nameToken = TrialNameToken,
                descriptionToken = TrialDescriptionToken,
            }, TrialNotificationSeconds);
            yield return h.ExpectNotificationAsCanvas(Palette.Trial, TrialNameToken);
            DroneIndex drone = DroneCatalog.GetDroneIndexFromBodyIndex(BodyCatalog.FindBodyIndex(GameNames.GunnerDroneBody));
            if (drone == DroneIndex.None) throw h.Skip("no drone for the Gunner Drone's body");
            CharacterMasterNotificationQueue.PushDroneNotification(master, drone);
            DroneDef droneDef = DroneCatalog.GetDroneDef(drone);
            yield return h.ExpectNotificationAsCanvas(GameColors.ToCanvas(ColorCatalog.GetColor(droneDef.color)), droneDef.nameToken);
        }

        // AtG Missile Mk. 1 turning into Plasma Shrimp, pushed straight to the local player's queue: green to void. Once
        // as the generic notification, whose old icon sits in the icon area's row, and once as the corruption's, whose
        // old icon sits in a void frame of its own. The screenshot is taken before the check, so a failure has one.
        private static IEnumerator TransformationNotificationBlend(Harness h)
        {
            yield return TransformationBlend(h, CharacterMasterNotificationQueue.TransformationType.Default, "transformation");
        }

        private static IEnumerator VoidTransformationNotificationBlend(Harness h)
        {
            yield return TransformationBlend(h, CharacterMasterNotificationQueue.TransformationType.ContagiousVoid,
                "void_transformation");
        }

        private static IEnumerator TransformationBlend(Harness h, CharacterMasterNotificationQueue.TransformationType type,
            string screenshot)
        {
            ItemDef missile = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(GameNames.AtgMissileItem));
            ItemDef shrimp = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(GameNames.PlasmaShrimpItem));
            if (!missile || !shrimp) throw h.Skip("no AtG Missile Mk. 1 or Plasma Shrimp");
            CharacterMasterNotificationQueue.PushItemTransformNotification(Harness.LocalBody.master, missile.itemIndex,
                shrimp.itemIndex, type);
            yield return h.Until(() => SevenUIChecks.HudRoot(h).GetComponentsInChildren<GenericNotification>()
                    .Any(shown => shown.titleText && shown.titleText.token == shrimp.nameToken),
                $"the {shrimp.nameToken} transformation showing", NotificationShownTimeout);
            yield return h.Wait(NotificationFadeInSeconds);
            yield return h.Screenshot(screenshot);
            yield return h.ExpectTransformationAsCanvas(shrimp.nameToken, Palette.CountUncommon, Palette.CountVoid);
        }

        // Foreign Fruit with a Fuel Cell, so the slot shows its stock, and a Backup Magazine, so the secondary skill
        // shows its own, taken away at cleanup. Server methods; the runner is the host.
        // With two Functional Couplers and an equipment in each of the three sets, the deck shows inside the equipment
        // slot: three pips, one per set, with the set in use filled, the player's Interact and Equipment keys top right,
        // and the next equipment, as the game's own (hidden) alternate slot shows it, in a round badge bottom left.
        // While it recharges the badge's icon is grey with its seconds and its ring fills. Swapping plays the trade,
        // moves the filled pip one right and the badge shows the one after; with the panels off the game's slot shows
        // again.
        private static IEnumerator NextEquipmentDeckSwaps(Harness h)
        {
            EquipmentDef[] held = { RoR2Content.Equipment.Fruit, RoR2Content.Equipment.Blackhole, RoR2Content.Equipment.CommandMissile };
            yield return GiveDeck(h, held);
            Inventory inventory = Harness.LocalBody.inventory;

            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            EquipmentIcon main = hud.equipmentIcons.FirstOrDefault(icon => icon && !icon.displayAlternateEquipment);
            EquipmentIcon alternate = hud.equipmentIcons.FirstOrDefault(icon => icon && icon.displayAlternateEquipment);
            if (!main || !alternate) throw h.Fail("the HUD has no alternate equipment slot");
            // Fruit in use; the Cube next, then the Missile Launcher.
            yield return h.Until(() => DeckProblem(h, main, alternate, held.Length) == null,
                () => $"{DeckProblem(h, main, alternate, held.Length)} {h.Diagnosis()}");
            yield return h.Screenshot("deck");
            Texture cubeBadge = Badge(h).texture;

            // The Cube recharging: its badge icon grey with the seconds left, the ring filling.
            EquipmentLocation nextPlace = inventory.activeEquipmentLocation;
            nextPlace.set = (uint)((nextPlace.set + 1) % inventory.accessibleEquipmentSetCount);
            inventory.SetEquipment(new EquipmentState(held[1].equipmentIndex, Run.FixedTimeStamp.now + RechargeSeconds, 0), in nextPlace);
            yield return h.Until(() => RechargeProblem(h, alternate) == null,
                () => $"{RechargeProblem(h, alternate)} {h.Diagnosis()}");
            yield return h.Screenshot("deck_recharging");
            // Ready again: SetEquipmentIndex with the same equipment changes nothing, so the state is set whole.
            inventory.SetEquipment(new EquipmentState(held[1].equipmentIndex, Run.FixedTimeStamp.now, 1), in nextPlace);
            yield return h.Until(() => h.FindUnderHud(EquipmentDeck.Name).Find(EquipmentDeck.BadgeName + "/" + EquipmentDeck.ProgressName) is Transform ring &&
                                       !ring.gameObject.activeSelf,
                "the ring gone once the Cube is ready");

            inventory.DispatchSwitchToNextEquipmentInSet();
            yield return h.Until(() => h.FindUnderHud(EquipmentDeck.SwapName) is Transform swap && swap.gameObject.activeSelf,
                "the swap playing");
            yield return h.Screenshot("swapping");
            // The Cube in use, so the filled pip has moved one right; the Missile Launcher next, then the Fruit.
            yield return h.Until(() => DeckProblem(h, main, alternate, held.Length) == null && Badge(h).texture != cubeBadge &&
                                       !h.FindUnderHud(EquipmentDeck.SwapName).gameObject.activeSelf,
                () => $"after the swap, {DeckProblem(h, main, alternate, held.Length) ?? (Badge(h).texture == cubeBadge ? "the badge still shows the Cube" : "the swap still plays")} {h.Diagnosis()}");

            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.Until(() => !h.FindUnderHud(EquipmentDeck.Name) &&
                                       (!alternate.GetComponent<CanvasGroup>() || alternate.GetComponent<CanvasGroup>().alpha >= 1f),
                () => $"with the panels off, the deck is still there or the game's slot hidden {h.Diagnosis()}");
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            yield return h.Until(() => DeckProblem(h, main, alternate, held.Length) == null,
                () => $"with the panels back on, {DeckProblem(h, main, alternate, held.Length)} {h.Diagnosis()}");

            h.SetConfig(SevenUIPlugin.Settings.EquipmentDeck, false);
            yield return null;
            yield return h.Until(() => !h.FindUnderHud(EquipmentDeck.Name) &&
                                       (!alternate.GetComponent<CanvasGroup>() || alternate.GetComponent<CanvasGroup>().alpha >= 1f),
                () => $"with EquipmentDeck off, the deck is still there or the game's slot hidden {h.Diagnosis()}");
            h.SetConfig(SevenUIPlugin.Settings.EquipmentDeck, true);
            yield return h.Until(() => DeckProblem(h, main, alternate, held.Length) == null,
                () => $"with EquipmentDeck back on, {DeckProblem(h, main, alternate, held.Length)} {h.Diagnosis()}");
        }

        // With Couplers but one equipment, in the set in use, and the other sets empty, the deck still shows, as the
        // game's alternate slot does: its keys and a pip per set, and the badge an empty disc.
        private static IEnumerator DeckShowsWithEmptyNext(Harness h)
        {
            yield return GiveDeck(h, new[] { RoR2Content.Equipment.Fruit });
            Inventory inventory = Harness.LocalBody.inventory;
            int sets = inventory.accessibleEquipmentSetCount;
            EquipmentLocation active = inventory.activeEquipmentLocation;
            for (int k = 1; k < sets; k++)
            {
                EquipmentLocation place = active;
                place.set = (uint)((active.set + k) % sets);
                EquipmentIndex before = inventory.GetEquipment(in place).equipmentIndex;
                h.OnCleanup(() =>
                {
                    if (inventory)
                    {
                        inventory.SetEquipmentIndex(before, in place);
                    }
                });
                inventory.SetEquipmentIndex(EquipmentIndex.None, in place);
            }
            yield return h.Until(() => EmptyNextProblem(h, sets) == null, () => $"{EmptyNextProblem(h, sets)} {h.Diagnosis()}");
            yield return h.Screenshot("deck_empty_next");
        }

        private static string EmptyNextProblem(Harness h, int sets)
        {
            Transform deck = h.FindUnderHud(EquipmentDeck.Name);
            if (!deck || !deck.gameObject.activeInHierarchy) return "no deck shows";
            Transform keys = deck.Find(EquipmentDeck.KeysName);
            if (!keys || !keys.gameObject.activeInHierarchy) return "no keys";
            int pips = 0;
            for (int i = 0; i < EquipmentDeck.PipCap; i++)
            {
                Transform pip = deck.Find(EquipmentDeck.PipName + i);
                if (pip && pip.gameObject.activeInHierarchy)
                {
                    pips++;
                }
            }
            if (pips != Mathf.Min(sets, EquipmentDeck.PipCap)) return $"{pips} pips show, not {sets}";
            RawImage icon = Badge(h);
            if (!icon || !icon.gameObject.activeInHierarchy) return "no badge";
            if (icon.color.a > 0f) return "the badge shows an icon with nothing next";
            return null;
        }

        // Gives two Functional Couplers and puts the equipment in the active slot and the sets after it, so the deck shows
        // the second next and the third behind it; all taken back at cleanup. Skipped without Alloyed Collective.
        internal static IEnumerator GiveDeck(Harness h, EquipmentDef[] held)
        {
            Inventory inventory = Harness.LocalBody.inventory;
            ItemDef coupler = DLC3Content.Items.ExtraEquipment;
            h.OnCleanup(() =>
            {
                if (inventory && inventory.GetItemCountPermanent(coupler) > 0)
                {
                    inventory.RemoveItemPermanent(coupler, inventory.GetItemCountPermanent(coupler));
                }
            });
            inventory.GiveItemPermanent(coupler, DeckCouplers);
            yield return h.Wait(DeckSettleSeconds);
            if (inventory.accessibleEquipmentSetCount < DeckCouplers + 1) throw h.Skip("the Functional Coupler needs Alloyed Collective");
            EquipmentLocation active = inventory.activeEquipmentLocation;
            EquipmentLocation[] places = new EquipmentLocation[held.Length];
            EquipmentIndex[] before = new EquipmentIndex[held.Length];
            for (int i = 0; i < held.Length; i++)
            {
                places[i] = active;
                places[i].set = (uint)((active.set + i) % inventory.accessibleEquipmentSetCount);
                before[i] = inventory.GetEquipment(in places[i]).equipmentIndex;
            }
            h.OnCleanup(() =>
            {
                if (!inventory) return;
                for (int i = 0; i < held.Length; i++)
                {
                    inventory.SetEquipmentIndex(before[i], in places[i]);
                }
            });
            for (int i = 0; i < held.Length; i++)
            {
                inventory.SetEquipmentIndex(held[i].equipmentIndex, in places[i]);
            }
        }

        // As Operator (DroneTech in code), whose queue of drones hangs over the utility area: the deck's "E+Q" keys, inside
        // the equipment slot's top right corner, end clear of every drone slot, under the defaults and each combination
        // of tight margins and the level HUD.
        private static IEnumerator DeckKeysClearOfDrones(Harness h)
        {
            yield return ScreenshotScenarios.TurnInto(h, GameNames.DroneTech);
            yield return GiveDeck(h, new[] { RoR2Content.Equipment.Fruit, RoR2Content.Equipment.Blackhole });
            yield return h.Until(() => DroneSlots(h).Count > 0 && DeckKeys(h).Count == 3,
                () => $"Operator's drone slots ({DroneSlots(h).Count}) and the deck's three keys ({DeckKeys(h).Count}) {h.Diagnosis()}");
            yield return ExpectKeysClear(h, "Operator's drone slots", () => DroneSlots(h).Select(slot => CanvasSizeChecks.Box(h, slot)));
        }

        // As Drifter with something in her bag, whose card hangs over the utility area: the deck's keys end clear of the
        // card.
        private static IEnumerator DeckKeysClearOfBag(Harness h)
        {
            yield return ScreenshotScenarios.TurnInto(h, GameNames.Drifter);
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
            SpecialObjectAttributes target = null;
            foreach (string kind in DrifterBag.Kinds)
            {
                SpecialObjectAttributes spawned = null;
                yield return DrifterBag.Spawn(h, kind, found => spawned = found);
                if (!spawned) continue;
                h.OnCleanup(() => DrifterBag.Discard(spawned));
                string problem = null;
                yield return DrifterBag.Grab(h, repossess, bag, spawned, reason => problem = reason);
                if (problem == null)
                {
                    target = spawned;
                    break;
                }
            }
            if (!target) throw h.Skip("nothing could be put in the Drifter's bag");
            yield return GiveDeck(h, new[] { RoR2Content.Equipment.Fruit, RoR2Content.Equipment.Blackhole });
            yield return h.Until(() => DrifterBag.FindCard(h) && DeckKeys(h).Count == 3,
                () => $"the bag's card and the deck's three keys ({DeckKeys(h).Count}) {h.Diagnosis()}");
            yield return ExpectKeysClear(h, "the bag's card",
                () => new[] { CanvasSizeChecks.Box(h, (RectTransform)DrifterBag.FindCard(h).transform) });
        }

        private static List<RectTransform> DroneSlots(Harness h)
        {
            Transform area = SevenUIChecks.HudRoot(h).Find(GameNames.UtilityArea);
            if (!area) return new List<RectTransform>();
            return area.GetComponentsInChildren<RectTransform>(false)
                .Where(slot => slot.name.StartsWith(GameNames.DroneSlot) && slot.GetComponentInParent<Canvas>() &&
                               slot.rect.width > 0f && CanvasSizeChecks.Box(h, slot).width > 0f)
                .ToList();
        }

        private static List<TMP_Text> DeckKeys(Harness h)
        {
            Transform keys = h.FindUnderHud(EquipmentDeck.Name)?.Find(EquipmentDeck.KeysName);
            return keys && keys.gameObject.activeInHierarchy
                ? keys.GetComponentsInChildren<TMP_Text>(false).Where(text => text.textInfo != null && text.textInfo.characterCount > 0).ToList()
                : new List<TMP_Text>();
        }

        // The keys' drawn text, from the first glyph's left edge to the last one's right, in canvas pixels on screen.
        private static Rect KeysTextBox(Harness h)
        {
            Camera camera = CanvasLayoutChecks.HudCamera(SevenUIChecks.HudRoot(h));
            float unit = CanvasLayoutChecks.ScreenOf(camera).height / CanvasSizeChecks.CanvasHeight;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (TMP_Text text in DeckKeys(h))
            {
                Bounds bounds = text.textBounds;
                foreach (Vector3 corner in new[] { bounds.min, bounds.max, new Vector3(bounds.min.x, bounds.max.y), new Vector3(bounds.max.x, bounds.min.y) })
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(corner)) / unit;
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The keys' text overlaps none of the other display's boxes, under each combination of tight margins and the
        // level HUD. Logs the gap left of the keys, and shoots each combination.
        private static IEnumerator ExpectKeysClear(Harness h, string what, Func<IEnumerable<Rect>> boxes)
        {
            List<string> overlaps = new List<string>();
            foreach (ScreenshotScenarios.LayoutCombo combo in ScreenshotScenarios.LayoutCombos)
            {
                yield return ScreenshotScenarios.SetLayout(h, combo);
                yield return h.Wait(DeckSettleSeconds);
                Rect keys = KeysTextBox(h);
                List<Rect> others = boxes().ToList();
                float gap = others.Where(box => box.yMax > keys.yMin && box.yMin < keys.yMax)
                    .Select(box => keys.xMin - box.xMax)
                    .DefaultIfEmpty(float.PositiveInfinity)
                    .Min();
                h.Log($"{combo.Label}: keys {keys.xMin:F1}..{keys.xMax:F1} x {keys.yMin:F1}..{keys.yMax:F1}, " +
                      $"gap to {what} {gap:F1} canvas px");
                if (others.Any(box => box.Overlaps(keys)))
                {
                    overlaps.Add($"{combo.Label} (gap {gap:F1})");
                }
                yield return h.Screenshot("keys_" + combo.Label);
            }
            yield return ScreenshotScenarios.SetLayout(h, ScreenshotScenarios.LayoutCombos[0]);
            if (overlaps.Count > 0) throw h.Fail($"the deck's keys overlap {what}: {string.Join(", ", overlaps)}");
        }

        private static RawImage Badge(Harness h) =>
            h.FindUnderHud(EquipmentDeck.Name)?.Find(EquipmentDeck.BadgeName + "/Face/" + EquipmentDeck.IconName)?.GetComponent<RawImage>();

        // Null when the badge is grey with the seconds left and its ring is on, filled partway or not at all.
        private static string RechargeProblem(Harness h, EquipmentIcon alternate)
        {
            Transform badge = h.FindUnderHud(EquipmentDeck.Name)?.Find(EquipmentDeck.BadgeName);
            RawImage icon = Badge(h);
            if (!badge || !icon) return "no badge";
            Transform seconds = badge.Find("Face/Cooldown");
            TMP_Text text = seconds ? seconds.GetComponent<TMP_Text>() : null;
            if (!text || !text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text)) return "the badge shows no seconds left";
            if (text.text != alternate.cooldownText.text) return $"the badge reads '{text.text}', the game's slot '{alternate.cooldownText.text}'";
            if (icon.color.r > RechargeGreyMax || icon.color != alternate.iconImage.color) return $"the badge's icon {icon.color} isn't the game's grey {alternate.iconImage.color}";
            Image ring = badge.Find(EquipmentDeck.ProgressName)?.GetComponent<Image>();
            if (!ring || !ring.gameObject.activeInHierarchy) return "the ring isn't on while recharging";
            if (ring.color != Palette.Equipment) return $"the ring is {ring.color}, not the equipment's orange";
            if (ring.type != Image.Type.Filled || ring.fillAmount < 0f || ring.fillAmount >= 1f) return $"the ring's fill {ring.fillAmount:0.##} isn't partway";
            return null;
        }

        // Null when the deck's parts all sit inside the equipment slot's square: the given number of pips, the first
        // filled in the equipment's orange, the second outlined in the text's color and the rest dimmer; three key
        // labels ("Interact", "+", "Equipment") in the top right corner; and a round badge in the bottom left whose
        // icon is the alternate slot's.
        private static string DeckProblem(Harness h, EquipmentIcon main, EquipmentIcon alternate, int pipCount)
        {
            Transform deck = h.FindUnderHud(EquipmentDeck.Name);
            if (!deck || !deck.gameObject.activeInHierarchy) return "no deck shows";
            RawImage icon = Badge(h);
            if (!alternate.iconImage.texture) return "the game's alternate slot has no icon yet";
            if (!icon || icon.texture != alternate.iconImage.texture) return "the badge's icon isn't the alternate slot's";

            Camera camera = CanvasLayoutChecks.HudCamera(SevenUIChecks.HudRoot(h));
            Rect screen = CanvasLayoutChecks.ScreenOf(camera);
            float tolerance = DeckTolerance * screen.height / DeckCanvasHeight;
            Rect slot = CanvasLayoutChecks.OnScreen(camera, (RectTransform)main.displayRoot.transform);
            Rect inside = Rect.MinMaxRect(slot.xMin - tolerance, slot.yMin - tolerance, slot.xMax + tolerance, slot.yMax + tolerance);

            List<Image> pips = new List<Image>();
            for (int i = 0; i < EquipmentDeck.PipCap; i++)
            {
                Image pip = deck.Find(EquipmentDeck.PipName + i)?.GetComponent<Image>();
                if (pip && pip.gameObject.activeInHierarchy)
                {
                    pips.Add(pip);
                }
            }
            if (pips.Count != pipCount) return $"{pips.Count} pips show, not {pipCount}";
            for (int i = 0; i < pips.Count; i++)
            {
                Rect box = CanvasLayoutChecks.OnScreen(camera, pips[i].rectTransform);
                if (!Contains(inside, box)) return $"pip {i} {box} isn't inside the slot {slot}";
                if (box.center.x > slot.center.x || box.center.y < slot.center.y) return $"pip {i} {box} isn't in the slot's top left";
                if (i > 0 && box.center.x <= CanvasLayoutChecks.OnScreen(camera, pips[i - 1].rectTransform).center.x) return $"pip {i} isn't right of pip {i - 1}";
            }
            // A pip per set in the game's order: the set in use filled, the one after it outlined, wrapping.
            int active = (int)Harness.LocalBody.inventory.activeEquipmentLocation.set;
            int next = (active + 1) % pips.Count;
            for (int i = 0; i < pips.Count; i++)
            {
                if (i == active)
                {
                    if (pips[i].color != Palette.Equipment || pips[i].sprite != FlatIcons.Disc) return $"pip {i}, the set in use, isn't filled in the equipment's orange";
                }
                else if (i == next)
                {
                    if (pips[i].color != Palette.Text || pips[i].sprite != FlatIcons.PipRing) return $"pip {i}, the next set, isn't outlined in the text's color";
                }
                else if (pips[i].sprite != FlatIcons.PipRing || pips[i].color.a >= Palette.Text.a)
                {
                    return $"pip {i} isn't a dim outline";
                }
            }

            Rect badge = CanvasLayoutChecks.OnScreen(camera, icon.rectTransform);
            if (!Contains(inside, badge)) return $"the badge {badge} isn't inside the slot {slot}";
            if (badge.center.x > slot.center.x || badge.center.y > slot.center.y) return $"the badge {badge} isn't in the slot's bottom left";
            if (Mathf.Abs(badge.width - badge.height) > tolerance || Mathf.Abs(badge.width / slot.width - BadgeShare) > BadgeShareTolerance)
            {
                return $"the badge {badge} isn't a {BadgeShare:0.##} share of the slot's side {slot.width:0}";
            }
            if (!icon.GetComponentInParent<Mask>()) return "the badge's icon isn't clipped to its circle";

            RectTransform keys = deck.Find(EquipmentDeck.KeysName) as RectTransform;
            if (!keys || !keys.gameObject.activeInHierarchy) return "no keys";
            TMP_Text[] labels = keys.GetComponentsInChildren<TMP_Text>();
            if (labels.Length != 3 || labels.Any(label => string.IsNullOrEmpty(label.text)) || labels[1].text != "+")
            {
                return $"the keys read '{string.Join("', '", labels.Select(label => label.text))}'";
            }
            foreach (TMP_Text label in labels)
            {
                Rect box = CanvasLayoutChecks.OnScreen(camera, label.rectTransform);
                if (!Contains(inside, box)) return $"the key '{label.text}' {box} isn't inside the slot {slot}";
                if (box.center.x < slot.center.x || box.center.y < slot.center.y) return $"the key '{label.text}' {box} isn't in the slot's top right";
            }
            return null;
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin && inner.xMax <= outer.xMax && inner.yMin >= outer.yMin && inner.yMax <= outer.yMax;

        private static IEnumerator StocksInSlotCorners(Harness h)
        {
            Inventory inventory = Harness.LocalBody.inventory;
            EquipmentLocation slot = inventory.activeEquipmentLocation;
            EquipmentIndex before = inventory.currentEquipmentIndex;
            h.OnCleanup(() =>
            {
                if (!inventory) return;
                inventory.RemoveItemPermanent(RoR2Content.Items.EquipmentMagazine);
                inventory.RemoveItemPermanent(RoR2Content.Items.SecondarySkillMagazine);
                inventory.SetEquipmentIndex(before, in slot);
            });
            inventory.SetEquipmentIndex(RoR2Content.Equipment.Fruit.equipmentIndex, in slot);
            inventory.GiveItemPermanent(RoR2Content.Items.EquipmentMagazine);
            inventory.GiveItemPermanent(RoR2Content.Items.SecondarySkillMagazine);
            yield return h.ExpectStocksAsCanvas();
        }

        private static IEnumerator NtormatPagesFollowKeyItem(Harness h)
        {
            yield return h.GiveNtormat();
            yield return h.ExpectKeyItemDividedAsCanvas();
            yield return h.ExpectNtormatPagesFollowSlot();
        }

        // Money changes the amount's width, so its panel has to be refitted.
        private static IEnumerator TopIsFlat(Harness h)
        {
            yield return h.ExpectTopFlat();
            yield return h.ExpectTopBarsAtCanvasWidth();
            yield return h.ExpectBossBarAsCanvas();
            yield return h.ExpectCurrenciesInRow();
            h.Cmd($"{Commands.GiveMoney} {ChestMoney}");
            yield return h.Wait(CountUpSeconds);
            yield return h.ExpectCurrenciesInRow();
        }

        // The lunar coins' sign alone, so a profile without coins skips only this.
        private static IEnumerator LunarCoinFlat(Harness h)
        {
            yield return h.ExpectLunarCoinFlat();
        }

        // A stack and a single item, then more of the single item, so a count appears on an icon already restyled.
        private static IEnumerator ItemIconsAreFlat(Harness h)
        {
            h.Cmd($"{Commands.GiveItem} {GameNames.Syringe} 3");
            h.Cmd($"{Commands.GiveItem} {GameNames.Hoof} 1");
            yield return h.Wait(0.5f);
            yield return h.ExpectItemIconsFlat();
            h.Cmd($"{Commands.GiveItem} {GameNames.Hoof} 1");
            yield return h.Wait(0.5f);
            yield return h.ExpectItemIconsFlat();
        }

        // One item of each tier on the item bar: each icon shows SevenUI's copy of its picture, its rim in the tier's shade
        // (the first painted pixel in from the left, at mid height, has the shade's hue); with IconRimShades off the
        // game's pictures come back, and SevenUI's with it on again.
        private static IEnumerator ItemIconRims(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            h.SetConfig(SevenUIPlugin.Settings.IconRimShades, true);
            foreach (string item in RimItems)
            {
                h.Cmd($"{Commands.GiveItem} {item} 1");
            }
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            foreach (bool shaded in new[] { true, false, true })
            {
                h.SetConfig(SevenUIPlugin.Settings.IconRimShades, shaded);
                yield return h.Until(() => RimProblem(hud, shaded) == null, () => $"{RimProblem(hud, shaded)} {h.Diagnosis()}");
            }
            // The item bar each way, for a look: the game's rims, then SevenUI's.
            foreach ((bool shaded, string label) in new[] { (false, "game"), (true, "sevenui") })
            {
                h.SetConfig(SevenUIPlugin.Settings.IconRimShades, shaded);
                yield return h.Until(() => RimProblem(hud, shaded) == null, () => $"{RimProblem(hud, shaded)} {h.Diagnosis()}");
                yield return h.Wait(0.3f);
                yield return h.Screenshot(label);
            }
        }

        private static readonly string[] RimItems = { GameNames.Syringe, "Feather", "Behemoth", GameNames.Knurl, "LunarDagger" };
        private const float RimHueTolerance = 0.12f;

        private static string RimProblem(HUD hud, bool shaded)
        {
            ItemIcon[] icons = hud.itemInventoryDisplay.GetComponentsInChildren<ItemIcon>();
            if (icons.Length < RimItems.Length) return $"the item bar has {icons.Length} icons, not {RimItems.Length}";
            foreach (ItemIcon icon in icons)
            {
                ItemDef item = ItemCatalog.GetItemDef(icon.itemIndex);
                Texture picture = icon.image ? icon.image.texture : null;
                if (!item || !picture) return $"an icon has no item or picture yet";
                bool ours = IconRims.IsOurs(picture);
                if (ours != shaded) return $"{item.name}'s icon shows {(ours ? "SevenUI's" : "the game's")} picture {picture.name}";
                if (!shaded) continue;
                Color shade = GameColors.OfTier(item.tier, Color.clear);
                Texture2D readable = (Texture2D)picture;
                int y = readable.height / 2;
                for (int x = 0; x < readable.width; x++)
                {
                    Color pixel = readable.GetPixel(x, y);
                    if (pixel.a < 0.5f) continue;
                    if (!SameHue(pixel, shade))
                    {
                        return $"{item.name}'s rim at ({x}, {y}) is #{ColorUtility.ToHtmlStringRGB(pixel)}, not a shade of " +
                               $"#{ColorUtility.ToHtmlStringRGB(shade)}";
                    }
                    break;
                }
            }
            return null;
        }

        // The same color up to brightness: each channel's share of the brightest.
        private static bool SameHue(Color a, Color b)
        {
            float ma = Mathf.Max(a.r, Mathf.Max(a.g, a.b));
            float mb = Mathf.Max(b.r, Mathf.Max(b.g, b.b));
            if (ma <= 0f || mb <= 0f) return false;
            return Mathf.Abs(a.r / ma - b.r / mb) < RimHueTolerance && Mathf.Abs(a.g / ma - b.g / mb) < RimHueTolerance &&
                   Mathf.Abs(a.b / ma - b.b / mb) < RimHueTolerance;
        }

        private static IEnumerator PromptIsFlat(Harness h)
        {
            yield return h.ExpectPromptFlat();
        }

        // The game shows no action for a chest the player can't afford, only Inspect.
        private static IEnumerator PromptAsCanvas(Harness h)
        {
            h.Cmd($"{Commands.GiveMoney} {ChestMoney}");
            PurchaseInteraction chest = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.SmallChest}", found => chest = found);
            yield return h.StandBefore(chest.gameObject);
            yield return h.ExpectPromptAsCanvas();
            yield return h.ExpectPromptKeys();
            yield return h.ExpectPromptStrip(Palette.Money, "money");
        }

        // The Shrine of Blood costs health, in the health's red.
        private static IEnumerator PromptStripHealth(Harness h)
        {
            PurchaseInteraction shrine = h.SpawnPrefab<PurchaseInteraction>(GameNames.ShrineOfBlood);
            yield return h.StandBefore(shrine.gameObject);
            yield return h.ExpectPromptStrip(Palette.Debuff, "health");
        }

        // An equipment on the ground is named in plain text ("Get Foreign Fruit"); the strip takes its tier's orange.
        // The player holds one first: walking into an equipment picks it up while the equipment slot is empty
        // (GenericPickupController.OnTriggerStay), and the prompt only shows for one left on the ground.
        private static IEnumerator PromptStripEquipment(Harness h)
        {
            h.Cmd($"{Commands.GiveEquipment} {GameNames.Fruit}");
            yield return h.Until(() => Harness.LocalBody.inventory.EquipmentSetFull(), "the player holding an equipment");
            GenericPickupController pickup = h.SpawnPickup(GameNames.Fruit);
            yield return h.StandBefore(pickup.gameObject);
            yield return h.ExpectPromptStrip(Palette.Equipment, "equipment");
            yield return h.ExpectPromptKeys();
        }

        // A Lunar Pod's cost: the flat coin before the number, in the coins' blue, as is the strip. Lunar coins are kept
        // in the player's profile, so the test uses the profile's own and skips without one rather than adding any.
        private static IEnumerator PromptLunarCost(Harness h)
        {
            NetworkUser user = NetworkUser.readOnlyLocalPlayersList.FirstOrDefault();
            if (!user || user.lunarCoins < 1) throw h.Skip("the profile has no lunar coin, which the Lunar Pod's prompt needs");
            PurchaseInteraction pod = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.LunarPod}", found => pod = found);
            yield return h.StandBefore(pod.gameObject);
            yield return h.ExpectPromptStrip(Palette.LunarCoin, "lunar coins");
            yield return h.ExpectPromptCoin();
        }

        // Activating the teleporter costs nothing, so the strip is the accent.
        private static IEnumerator PromptStripFree(Harness h)
        {
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            if (!teleporter) throw h.Skip("no teleporter on this stage");
            yield return h.StandBefore(teleporter.gameObject);
            yield return h.ExpectPromptStrip(Palette.Accent, "a free action");
        }

        // At full health one-shot protection covers a tenth of the player's bar: in green stripes under the barrier, and
        // in the game's own with the mod's look off, as the game draws it.
        private static IEnumerator ProtectionStripedOnPlayer(Harness h)
        {
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            // A barrier, drawn over the stripes. A server method; the runner is the host.
            HealthComponent health = Harness.LocalBody.healthComponent;
            health.AddBarrier(health.fullCombinedHealth * ProtectionBarrierShare);
            yield return ProtectionBothLooks(h, () => new[] { hud.healthBar }, "the player's");
        }

        // Infusion turns the game's health red; the stripes follow it rather than staying green.
        private static IEnumerator ProtectionTintedWithInfusion(Harness h)
        {
            HUD hud = SevenUIChecks.HudRoot(h).GetComponent<HUD>();
            h.Cmd($"{Commands.GiveItem} {GameNames.Infusion} 1");
            yield return h.ExpectProtectionTinted(hud.healthBar, "the player's");
            yield return h.Screenshot("infusion");
        }

        // Grouping off: a kind's shared card draws a segment per ally in place of the game's bar, so an ally of a kind
        // already following the player would leave no bar to check.
        private static IEnumerator ProtectionStripedOnAllies(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.GroupAllyCards, false);
            yield return Allies.BuyDrones(h, ProtectionAllyCount);
            yield return ProtectionBothLooks(h,
                () => SevenUIChecks.HudRoot(h).GetComponentsInChildren<AllyCardController>().Select(card => card.healthBar),
                "the ally cards'");
        }

        // The ally cards keep above the chat, allies of one kind always sharing a card. Healing Drones each following a
        // Gunner Drone of their own keep a card each, while the Gunner Drones share one: at the game's size while all
        // the cards fit, the Healing Drones' cards as compact rows once the next card would reach the chat (the shared
        // card keeping its size and segments), and once even that is too tall, the cards that fit and a "+N more" row
        // for the rest. With the panels off every card shows at the game's size; dropping allies brings the cards back.
        // Allies left by earlier scenarios count, so the allies summoned are however many each step needs.
        private static IEnumerator AllyCardsKeepAboveChat(Harness h)
        {
            // Counted before any ally is summoned: a new ally's card comes a frame or more after its body.
            int before = AllyCardChecks.Cards(h).Count;
            List<CharacterMaster> allies = new List<CharacterMaster>();
            int Total() => before + allies.Count;
            AllyCardChecks.Layout layout = null;
            bool Settled(System.Func<AllyCardChecks.Layout, bool> expected)
            {
                layout = AllyCardChecks.Measure(h);
                return layout.Cards == Total() && layout.Problem == null && expected(layout);
            }
            string Look() => $"{layout?.Cards} cards of {Total()} in {layout?.Kinds} kinds, compact={layout?.Compact}, " +
                             $"{layout?.HiddenAllies} under the more row: {layout?.Problem ?? "as the rules say"} {h.Diagnosis()}";

            yield return Allies.SummonLoneAllies(h, 1, allies);
            yield return h.Until(() => Settled(_ => true), Look);
            int fullFit = Mathf.FloorToInt(AllyCardChecks.Room(h) / AllyCardChecks.GameHeight + 0.01f);
            // Allies left by earlier scenarios may already need more room than full-size cards have.
            bool roomy = layout.Kinds <= fullFit;
            if (roomy)
            {
                yield return Allies.SummonLoneAllies(h, fullFit - layout.Kinds, allies);
                yield return h.Until(() => Settled(now => !now.Compact && now.Kinds == fullFit), () => $"every card at the game's size: {Look()}");
            }
            int keep = allies.Count;

            yield return Allies.SummonLoneAllies(h, 1, allies);
            yield return h.Until(() => Settled(now => now.Compact && now.HiddenAllies == 0), () => $"lone allies compact: {Look()}");
            yield return h.Screenshot("compact");

            for (int added = 0; added < MaxOverflowPairs && layout.HiddenAllies == 0; added++)
            {
                yield return Allies.SummonLoneAllies(h, 1, allies);
                yield return h.Until(() => Settled(_ => true), Look);
            }
            yield return h.Until(() => Settled(now => now.HiddenAllies > 0), () => $"a more row: {Look()}");
            yield return h.Screenshot("more");

            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.Until(() => AllyCardChecks.GameLook(h, Total()) == null,
                () => $"with the panels off, {AllyCardChecks.GameLook(h, Total())} {h.Diagnosis()}");
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            yield return h.Until(() => Settled(now => now.HiddenAllies > 0), () => $"with the panels back on: {Look()}");

            if (!roomy) yield break;
            List<CharacterMaster> dropped = allies.Skip(keep).ToList();
            Allies.Remove(dropped);
            allies.RemoveAll(dropped.Contains);
            yield return h.Until(() => Settled(now => !now.Compact && now.HiddenAllies == 0), () => $"with the allies dropped: {Look()}");
        }

        // CompactAllyCards off keeps every card at the game's height and folds none into "+N more", with allies enough
        // that the cards would otherwise fold; on again folds them as before.
        private static IEnumerator AllyCardsNotCompact(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            List<CharacterMaster> allies = new List<CharacterMaster>();
            AllyCardChecks.Layout layout = AllyCardChecks.Measure(h);
            for (int added = 0; added < MaxOverflowPairs && layout.HiddenAllies == 0; added++)
            {
                yield return Allies.SummonLoneAllies(h, 1, allies);
                yield return h.Until(() => (layout = AllyCardChecks.Measure(h)).Problem == null, () => $"cards settled: {layout.Problem}");
            }
            yield return h.Until(() => (layout = AllyCardChecks.Measure(h)).Problem == null && layout.HiddenAllies > 0,
                () => $"a more row before turning the setting off: {layout.Problem ?? "none"} {h.Diagnosis()}");
            h.SetConfig(settings.CompactAllyCards, false);
            h.OnCleanup(() => h.SetConfig(settings.CompactAllyCards, true));
            string problem = null;
            yield return h.Until(() => (problem = AllyCardChecks.FullSize(h)) == null,
                () => $"with CompactAllyCards off, {problem} {h.Diagnosis()}");
            yield return h.Screenshot("off");
            h.SetConfig(settings.CompactAllyCards, true);
            yield return h.Until(() => (layout = AllyCardChecks.Measure(h)).Problem == null && layout.HiddenAllies > 0,
                () => $"with CompactAllyCards back on: {layout.Problem ?? "no more row"} {h.Diagnosis()}");
        }

        // GroupAllyCards off gives every ally a card of its own with the game's name and bar, no count or segments, still
        // compact and folded under "+N more" as the room needs (allies left by earlier scenarios may fill it); on again
        // shares one card among the Gunner Drones.
        private static IEnumerator AllyCardsNotGrouped(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            int before = AllyCardChecks.Cards(h).Count;
            List<CharacterMaster> allies = new List<CharacterMaster>();
            yield return Allies.SummonDrones(h, Allies.GunnerDroneMaster, GroupedDroneCount, allies);
            yield return h.Until(() => AllyCardChecks.Cards(h).Count == before + GroupedDroneCount && AllyCardChecks.Grouped(h),
                () => $"the drones' cards shared before turning the setting off {h.Diagnosis()}");
            h.SetConfig(settings.GroupAllyCards, false);
            h.OnCleanup(() => h.SetConfig(settings.GroupAllyCards, true));
            AllyCardChecks.Layout layout = null;
            yield return h.Until(() => (layout = AllyCardChecks.Measure(h, false)).Problem == null && !AllyCardChecks.Grouped(h),
                () => $"with GroupAllyCards off, {layout?.Problem ?? "a count or segments remain"} {h.Diagnosis()}");
            yield return h.Screenshot("off");
            h.SetConfig(settings.GroupAllyCards, true);
            yield return h.Until(() => AllyCardChecks.Grouped(h), () => $"with GroupAllyCards back on, the cards are shared {h.Diagnosis()}");
        }

        // LevelHud off brings back the game's lean of the corners while everything else stays flat; the skill row and the
        // margins, which are measured through the camera, still sit as on the canvas. On again levels the HUD.
        private static IEnumerator HudLeanKept(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, true);
            h.SetConfig(settings.TightMargins, true);
            h.SetConfig(settings.LevelHud, false);
            h.OnCleanup(() => h.SetConfig(settings.LevelHud, true));
            yield return h.ExpectHudTilted();
            yield return h.ExpectSkillRowAsCanvasTilted();
            yield return h.ExpectHudAtCanvasMargins();
            yield return h.Screenshot("skill_row");
            yield return h.Screenshot("corners");
            h.SetConfig(settings.LevelHud, true);
            yield return h.ExpectHudLevel();
        }

        private static IEnumerator ProtectionBothLooks(Harness h, System.Func<IEnumerable<HealthBar>> bars, string whose)
        {
            yield return h.ExpectProtectionStriped(bars, whose, true);
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.ExpectProtectionStriped(bars, whose, false);
        }

        private static IEnumerator ScoreboardAndChatAreFlat(Harness h)
        {
            yield return h.ExpectOverlaysFlat();
        }

        private static IEnumerator HudSettles(Harness h)
        {
            yield return h.ExpectHudSettles();
        }

        // The chat's input, opened as the chat key does: outlined with the accent strip while typing, and the outline
        // and strip gone with the field once it closes.
        private static IEnumerator ChatInputOutlined(Harness h)
        {
            SevenUIController controller = SevenUIChecks.Controller;
            ChatBox chat = controller ? controller.GetComponentInChildren<ChatBox>(true) : null;
            if (!chat) throw h.Fail($"the HUD has no chat box {h.Diagnosis()}");
            chat.SetShowInput(true);
            h.OnCleanup(() =>
            {
                if (chat)
                {
                    chat.SetShowInput(false);
                }
            });
            yield return h.ExpectChatInputOutlined(true);
            yield return h.Wait(ChatSettleSeconds);
            yield return h.Screenshot("typing");
            chat.SetShowInput(false);
            yield return h.ExpectChatInputOutlined(false);
        }

        // The pause menu, opened as Escape does: the title and the run's line over one centered stack of outlined
        // buttons, the quits side by side under it; and gone again once it closes.
        private static IEnumerator PauseMenuAsCanvas(Harness h)
        {
            PauseManager.TogglePauseScreen();
            h.OnCleanup(() =>
            {
                if (PauseManager.PauseScreenIsOpen())
                {
                    PauseManager.ClosePauseScreen(true);
                }
            });
            string difficulty = RunInfoText.Name(DifficultyCatalog.GetDifficultyDef(Run.instance.selectedDifficulty));
            yield return h.Until(() => PauseMenuLook(difficulty) == null, () => $"{PauseMenuLook(difficulty)} {h.Diagnosis()}");
            yield return h.Wait(PauseSettleSeconds);
            yield return h.Screenshot("paused");
            PauseManager.ClosePauseScreen(true);
            yield return h.Until(() => PauseScreenController.instancesList.Count == 0, () => $"the pause menu is still open {h.Diagnosis()}");
        }

        // The menu left open while FlatPanels goes off and on: the game's look comes back on it, then the mod's again.
        private static IEnumerator PauseMenuFollowsFlatPanels(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.DebugLogging, true);
            PauseManager.TogglePauseScreen();
            h.OnCleanup(() =>
            {
                if (PauseManager.PauseScreenIsOpen())
                {
                    PauseManager.ClosePauseScreen(true);
                }
            });
            string difficulty = RunInfoText.Name(DifficultyCatalog.GetDifficultyDef(Run.instance.selectedDifficulty));
            yield return h.Until(() => PauseMenuLook(difficulty) == null, () => $"{PauseMenuLook(difficulty)} {h.Diagnosis()}");
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            // BarlowFont is on (the suite requires it), so the menu keeps Barlow when only the panels go.
            yield return h.Until(() => PauseMenuVanillaLook() == null && PauseMenuFontProblem() == null,
                () => $"with the panels off, {PauseMenuVanillaLook() ?? PauseMenuFontProblem()} {h.Diagnosis()}");
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            yield return h.Until(() => PauseMenuLook(difficulty) == null, () => $"with the panels back on, {PauseMenuLook(difficulty)} {h.Diagnosis()}");
            PauseManager.ClosePauseScreen(true);
            yield return h.Until(() => PauseScreenController.instancesList.Count == 0, () => $"the pause menu is still open {h.Diagnosis()}");
        }

        // The menu left open while RestylePauseMenu goes off and on: the game's look comes back on it, then the mod's again.
        private static IEnumerator PauseMenuSettingOff(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            PauseManager.TogglePauseScreen();
            h.OnCleanup(() =>
            {
                if (PauseManager.PauseScreenIsOpen())
                {
                    PauseManager.ClosePauseScreen(true);
                }
            });
            string difficulty = RunInfoText.Name(DifficultyCatalog.GetDifficultyDef(Run.instance.selectedDifficulty));
            yield return h.Until(() => PauseMenuLook(difficulty) == null, () => $"{PauseMenuLook(difficulty)} {h.Diagnosis()}");
            h.SetConfig(settings.RestylePauseMenu, false);
            h.OnCleanup(() => h.SetConfig(settings.RestylePauseMenu, true));
            // BarlowFont is on (the suite requires it), so the menu keeps Barlow when only the restyle goes.
            yield return h.Until(() => PauseMenuVanillaLook() == null && PauseMenuFontProblem() == null,
                () => $"with RestylePauseMenu off, {PauseMenuVanillaLook() ?? PauseMenuFontProblem()} {h.Diagnosis()}");
            yield return h.Wait(PauseSettleSeconds);
            yield return h.Screenshot("pause_off");
            h.SetConfig(settings.RestylePauseMenu, true);
            yield return h.Until(() => PauseMenuLook(difficulty) == null, () => $"with RestylePauseMenu back on, {PauseMenuLook(difficulty)} {h.Diagnosis()}");
            PauseManager.ClosePauseScreen(true);
            yield return h.Until(() => PauseScreenController.instancesList.Count == 0, () => $"the pause menu is still open {h.Diagnosis()}");
        }

        // Null once the open menu has none of the mod's objects and its buttons and panels are the game's again.
        private static string PauseMenuVanillaLook()
        {
            PauseScreenController menu = PauseScreenController.instancesList.Count > 0 ? PauseScreenController.instancesList[0] : null;
            Transform options = menu && menu.mainPanel ? menu.mainPanel.Find(PauseScreenStyler.OptionsName) : null;
            if (!options) return "no pause menu is open";
            if (options.Find(PauseScreenStyler.TitleName)) return "the menu still has the mod's title";
            if (options.Find(PauseScreenStyler.RunLineName)) return "the menu still has the mod's run line";
            Image optionsImage = options.GetComponent<Image>();
            // The game's own image may be off in vanilla, so compare with what the mod saw before styling it.
            if (optionsImage && PauseScreenStyler.OriginalOptionsEnabled.HasValue && optionsImage.enabled != PauseScreenStyler.OriginalOptionsEnabled.Value)
            {
                return $"the options panel's image is {optionsImage.enabled}, not the game's {PauseScreenStyler.OriginalOptionsEnabled.Value}";
            }
            Image mainImage = menu.mainPanel.GetComponent<Image>();
            if (mainImage && PauseScreenStyler.OriginalMainPanelEnabled.HasValue && mainImage.enabled != PauseScreenStyler.OriginalMainPanelEnabled.Value)
            {
                return $"the main panel's image is {mainImage.enabled}, not the game's {PauseScreenStyler.OriginalMainPanelEnabled.Value}";
            }
            VerticalLayoutGroup stack = options.GetComponent<VerticalLayoutGroup>();
            if (stack && !stack.enabled) return "the options stack's layout is still off";
            foreach (Transform child in options)
            {
                HGButton button = child.GetComponent<HGButton>();
                if (!button) continue;
                if (child.Find("SevenUIPauseOutline")) return $"{child.name} still has the mod's outline";
                if (button.image && !button.image.sprite) return $"{child.name}'s face has no sprite";
            }
            return null;
        }

        // Null while the open menu's button labels are in Barlow, as they stay while BarlowFont is on.
        private static string PauseMenuFontProblem()
        {
            PauseScreenController menu = PauseScreenController.instancesList.Count > 0 ? PauseScreenController.instancesList[0] : null;
            Transform options = menu && menu.mainPanel ? menu.mainPanel.Find(PauseScreenStyler.OptionsName) : null;
            if (!options) return "no pause menu is open";
            foreach (TMP_Text text in options.GetComponentsInChildren<TMP_Text>())
            {
                if (text.font && !text.font.name.StartsWith(Texts.BarlowFontPrefix)) return $"{text.name} is in {text.font.name}, not Barlow";
            }
            return null;
        }

        // Null once the menu is laid out as the design's, otherwise what isn't.
        private static string PauseMenuLook(string difficulty)
        {
            PauseScreenController menu = PauseScreenController.instancesList.Count > 0 ? PauseScreenController.instancesList[0] : null;
            Transform options = menu && menu.mainPanel ? menu.mainPanel.Find(PauseScreenStyler.OptionsName) : null;
            if (!options) return "no pause menu is open";
            TMP_Text title = options.Find(PauseScreenStyler.TitleName)?.GetComponent<TMP_Text>();
            TMP_Text run = options.Find(PauseScreenStyler.RunLineName)?.GetComponent<TMP_Text>();
            if (!title || string.IsNullOrEmpty(title.text)) return "the pause menu has no title";
            if (!run || !run.text.Contains(difficulty)) return $"the pause menu's run line is '{(run ? run.text : "")}', without '{difficulty}'";
            // The HUD timer's digit cells fit its own font; copied into the run line they spaced its digits unevenly. The
            // run line's own cells fit its font, and keep the time one width as it counts, as it does behind the menu in
            // a multiplayer run, where the game doesn't pause.
            float cell = PauseScreenStyler.DigitCell(run.font);
            if (cell <= 0f) return $"the run line's font {(run.font ? run.font.name : "none")} has no digit width";
            if (run.text.Contains("<mspace=0.46em>")) return $"the pause menu's run line keeps the timer's digit spacing: '{run.text}'";
            if (!run.text.Contains("<mspace=")) return $"the pause menu's run time has no fixed-width digits: '{run.text}'";
            // The whole line with the time's digits all 1s, then all 8s (the narrowest and widest): the same width.
            System.Text.RegularExpressions.Regex timed = new System.Text.RegularExpressions.Regex("(<mspace=[^>]*>)([0-9]+)(</mspace>)");
            string ones = timed.Replace(run.text, match => match.Groups[1].Value + new string('1', match.Groups[2].Length) + match.Groups[3].Value);
            string eights = timed.Replace(run.text, match => match.Groups[1].Value + new string('8', match.Groups[2].Length) + match.Groups[3].Value);
            float narrow = run.GetPreferredValues(ones).x;
            float wide = run.GetPreferredValues(eights).x;
            if (Mathf.Abs(narrow - wide) > 0.01f) return $"the run line is {narrow:0.##} wide with the time in 1s and {wide:0.##} in 8s";
            // Each cell holds the font's widest digit, bold, so no two digits touch.
            float eight = run.GetPreferredValues("<b>8</b>!").x - run.GetPreferredValues("!").x;
            float celled = run.GetPreferredValues(PauseScreenStyler.FixedDigits("8", run.font) + "!").x - run.GetPreferredValues("!").x;
            if (celled < eight - 0.5f) return $"the digit cells ({cell:0.###}em) are narrower than the font's bold 8: {celled:0.##} against {eight:0.##}";
            List<RectTransform> stacked = new List<RectTransform>();
            HashSet<float> widths = new HashSet<float>();
            List<RectTransform> quits = new List<RectTransform>();
            foreach (Transform child in options)
            {
                HGButton button = child.GetComponent<HGButton>();
                if (!button || !child.gameObject.activeSelf) continue;
                Image face = button.image;
                if (!face || face.sprite || !Near(face.color, Palette.Panel) && !Near(face.color, Palette.HoverFace))
                    return $"{child.name} keeps the game's face";
                if (!child.Find("SevenUIPauseOutline")) return $"{child.name} has no outline";
                foreach (PixelOutline outline in child.GetComponentsInChildren<PixelOutline>().Where(outline => outline.enabled))
                {
                    string uneven = CanvasLayoutChecks.PixelOutlineProblem(outline);
                    if (uneven != null) return $"{child.name}'s outline: {uneven}";
                    widths.Add(outline.DrawnWidth);
                }
                LanguageTextMeshController language = child.GetComponent<LanguageTextMeshController>();
                bool quit = language && System.Array.IndexOf(PauseScreenStyler.QuitTokens, language.token) >= 0;
                (quit ? quits : stacked).Add((RectTransform)child);
            }
            if (stacked.Count == 0) return "the pause menu shows no buttons";
            if (widths.Count > 1) return $"the buttons' outlines are {string.Join(", ", widths)} pixels wide, not all one width";
            for (int i = 0; i < stacked.Count; i++)
            {
                RectTransform rect = stacked[i];
                if (Mathf.Abs(rect.rect.width - PauseScreenStyler.ButtonWidth) > PauseTolerance) return $"{rect.name} is {rect.rect.width:0} wide";
                if (Mathf.Abs(rect.anchoredPosition.x) > PauseTolerance) return $"{rect.name} isn't centered";
                if (i > 0 && rect.anchoredPosition.y >= stacked[i - 1].anchoredPosition.y) return $"{rect.name} isn't under {stacked[i - 1].name}";
            }
            float lastBottom = stacked[stacked.Count - 1].anchoredPosition.y - stacked[stacked.Count - 1].rect.height;
            foreach (RectTransform quit in quits)
            {
                if (Mathf.Abs(quit.anchoredPosition.y - quits[0].anchoredPosition.y) > PauseTolerance) return "the quits aren't in one row";
                if (quit.anchoredPosition.y > lastBottom) return $"{quit.name} isn't under the stack";
            }
            float titleBottom = title.rectTransform.anchoredPosition.y - title.rectTransform.rect.height;
            if (titleBottom < run.rectTransform.anchoredPosition.y - PauseTolerance) return "the run line overlaps the title";
            return null;
        }

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.01f;

        private static IEnumerator ObjectivePanelIsFlat(Harness h)
        {
            yield return h.ExpectObjectivePanelFlat();
            yield return h.ExpectObjectiveRowsAsCanvas();
            yield return h.ExpectObjectiveTextCentered();
            yield return h.ExpectObjectiveIconsDropped();
            yield return h.ExpectObjectiveBoxesFlat();
        }

        private static IEnumerator TurningOffRestoresPanels(Harness h)
        {
            h.Cmd($"{Commands.GiveItem} {GameNames.Syringe} 2");
            yield return h.Wait(0.5f);
            yield return h.ExpectRunInfoFlat();
            yield return h.ExpectObjectivePanelFlat();
            yield return h.ExpectPlayerBarsFlat();
            yield return h.ExpectSkillSlotsFlat();
            yield return h.ExpectHudLevel();
            yield return h.ExpectTopFlat();
            yield return h.ExpectItemIconsFlat();
            yield return h.ExpectPromptFlat();
            yield return h.ExpectOverlaysFlat();
            yield return h.ExpectTopBarsAtCanvasWidth();
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, false);
            yield return h.ExpectRunInfoVanilla();
            yield return h.ExpectObjectivePanelVanilla();
            yield return h.ExpectPlayerBarsVanilla();
            yield return h.ExpectSkillSlotsVanilla();
            yield return h.ExpectHudTilted();
            yield return h.ExpectTopVanilla();
            yield return h.ExpectItemIconsVanilla();
            yield return h.ExpectPromptVanilla();
            yield return h.ExpectOverlaysVanilla();
            yield return h.ExpectTopBarsAtGameWidth();
            h.SetConfig(SevenUIPlugin.Settings.FlatPanels, true);
            yield return h.ExpectRunInfoFlat();
            yield return h.ExpectObjectivePanelFlat();
            yield return h.ExpectPlayerBarsFlat();
            yield return h.ExpectSkillSlotsFlat();
            yield return h.ExpectHudLevel();
            yield return h.ExpectTopFlat();
            yield return h.ExpectItemIconsFlat();
            yield return h.ExpectPromptFlat();
            yield return h.ExpectOverlaysFlat();
            yield return h.ExpectTopBarsAtCanvasWidth();
        }

        // LookingGlass copies the objective panel for its stats, header strip and all if the copy is made after the
        // restyle, so the copy must lose the strip and the header's spaced capitals.
        private static IEnumerator LookingGlassStatsInColumns(Harness h)
        {
            Transform panel = null;
            yield return h.WaitForLookingGlassPanel(found => panel = found);
            yield return h.ExpectStatsInColumns(panel);
        }
    }
}
