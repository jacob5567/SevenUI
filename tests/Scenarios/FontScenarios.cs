using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;

namespace SevenUI.Tests
{
    // The BarlowFont setting: HUD text is drawn in Barlow (the run timer in Barlow Condensed), including text the HUD
    // gains later, and goes back to the game's font when the setting is turned off. Also the BarlowPingNames and
    // MonospaceDamageNumbers settings.
    internal static class FontScenarios
    {
        // Any hit that procs: the lenses do the killing.
        private const float FakeNumbersHit = 10f;
        // How far a line's middle may sit from its capitals' middle, as a share of the font's size.
        private const float CapitalsTolerance = 0.005f;
        // How far ahead of the player the ground is pinged, and how long its name may take to change font.
        private const float PingDistance = 5f;
        private const float PingTimeout = 3f;
        private const string PingNameFontName = "Barlow SemiBold";
        private const string CostFontName = "Barlow Condensed Bold";
        private const string CoinSpritesName = "SevenUICoins";
        // A lunar coin cost is drawn with the coin's sprite (COST_LUNARCOIN_FORMAT), which must stay.
        private const string SpriteTag = "<sprite";

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "hud_text_uses_barlow", Stages.TitanicPlains, HudTextUsesBarlow);
            yield return new Scenario(1, "barlow_lines_centered_on_capitals", Stages.TitanicPlains, BarlowLinesCenteredOnCapitals);
            yield return new Scenario(1, "new_item_icons_use_barlow", Stages.TitanicPlains, NewItemIconsUseBarlow);
            yield return new Scenario(1, "timer_uses_barlow_condensed", Stages.TitanicPlains, TimerUsesBarlowCondensed);
            yield return new Scenario(1, "level_uses_barlow_condensed", Stages.TitanicPlains, LevelUsesBarlowCondensed);
            yield return new Scenario(1, "sleeping_text_keeps_barlow", Stages.TitanicPlains, SleepingTextKeepsBarlow);
            yield return new Scenario(1, "damage_numbers_use_monospace", Stages.TitanicPlains, DamageNumbersUseMonospace);
            yield return new Scenario(1, "damage_numbers_narrowed_on_next_stage", Stages.TitanicPlains, DamageNumbersNarrowedOnNextStage);
            yield return new Scenario(1, "lens_fake_numbers_narrowed", Stages.TitanicPlains, LensFakeNumbersNarrowed);
            yield return new Scenario(1, "turning_off_restores_game_font", Stages.TitanicPlains, TurningOffRestoresGameFont);
            yield return new Scenario(1, "lookingglass_stats_use_barlow", Stages.TitanicPlains, LookingGlassStatsUseBarlow);
            yield return new Scenario(1, "ping_name_uses_barlow", Stages.TitanicPlains, PingNameUsesBarlow);
            yield return new Scenario(1, "cost_uses_barlow_condensed", Stages.TitanicPlains, CostUsesBarlowCondensed);
        }

        private static IEnumerator HudTextUsesBarlow(Harness h)
        {
            yield return h.ExpectHudBarlow();
        }

        // Every Barlow font the HUD's text uses, and its bold and italic, has its line's middle on its capitals' middle,
        // so text centered by its line, or sized to it, centers its letters (FontBaker.CenterOnCapitals).
        private static IEnumerator BarlowLinesCenteredOnCapitals(Harness h)
        {
            yield return h.ExpectHudBarlow();
            HashSet<TMP_FontAsset> fonts = new HashSet<TMP_FontAsset>();
            foreach (TMP_Text text in SevenUIChecks.HudRoot(h).GetComponentsInChildren<TMP_Text>(true))
            {
                if (!text.font || !text.font.name.StartsWith("Barlow")) continue;
                fonts.Add(text.font);
                foreach (TMP_FontWeightPair pair in text.font.fontWeightTable ?? new TMP_FontWeightPair[0])
                {
                    if (pair.regularTypeface) fonts.Add(pair.regularTypeface);
                    if (pair.italicTypeface) fonts.Add(pair.italicTypeface);
                }
            }
            if (fonts.Count == 0) throw h.Fail("no HUD text uses Barlow");
            List<string> off = new List<string>();
            foreach (TMP_FontAsset font in fonts)
            {
                UnityEngine.TextCore.FaceInfo face = font.faceInfo;
                float lineMiddle = (face.ascentLine + face.descentLine) / 2f;
                float capitalsMiddle = face.capLine / 2f;
                if (Mathf.Abs(lineMiddle - capitalsMiddle) > CapitalsTolerance * face.pointSize)
                {
                    off.Add($"{font.name}: line middle {lineMiddle:0.##}, capitals' middle {capitalsMiddle:0.##} of {face.pointSize}");
                }
            }
            if (off.Count > 0) throw h.Fail($"Barlow lines not centered on their capitals: {string.Join("; ", off)}");
            h.Log($"{fonts.Count} Barlow fonts centered on their capitals: {string.Join(", ", fonts.Select(font => font.name))}");
        }

        // Stacked items add item icons with stack counts, which are created after the HUD was first restyled.
        private static IEnumerator NewItemIconsUseBarlow(Harness h)
        {
            yield return h.ExpectHudBarlow();
            h.Cmd($"{Commands.GiveItem} {GameNames.Syringe} 3");
            h.Cmd($"{Commands.GiveItem} {GameNames.Hoof} 2");
            yield return h.Wait(0.5f);
            yield return h.ExpectHudBarlow();
        }

        private static IEnumerator TimerUsesBarlowCondensed(Harness h)
        {
            yield return h.ExpectTimerCondensed();
        }

        private static IEnumerator LevelUsesBarlowCondensed(Harness h)
        {
            yield return h.ExpectLevelCondensed();
        }

        private static IEnumerator SleepingTextKeepsBarlow(Harness h)
        {
            yield return h.ExpectSleepingTextBarlow();
        }

        private static IEnumerator DamageNumbersUseMonospace(Harness h)
        {
            yield return h.ExpectDamageNumbersMonospace(true);
            h.SetConfig(SevenUIPlugin.Settings.MonospaceDamageNumbers, false);
            yield return h.ExpectDamageNumbersMonospace(false);
            h.SetConfig(SevenUIPlugin.Settings.MonospaceDamageNumbers, true);
            yield return h.ExpectDamageNumbersMonospace(true);
        }

        // Each stage makes a new damage number manager, whose particle is the game's width again, while the shared
        // material keeps the mod's sheet: the stretched digits would draw wide in square cells.
        private static IEnumerator DamageNumbersNarrowedOnNextStage(Harness h)
        {
            yield return h.ExpectDamageNumbersMonospace(true);
            DamageNumberManager before = DamageNumberManager.instance;
            yield return h.GoTo(Stages.DistantRoost);
            yield return h.Until(() => DamageNumberManager.instance && DamageNumberManager.instance != before,
                "a new damage number manager on the next stage");
            yield return h.ExpectDamageNumbersMonospace(true);
        }

        // Lost Seer's Lenses' execute effect bursts fake crit numbers with the damage numbers' material, from a
        // particle system of its own: narrowed with the real numbers, and back to the game's width with them.
        private static IEnumerator LensFakeNumbersNarrowed(Harness h)
        {
            LensInstakills.GiveLenses(h);
            yield return InstakillShowsFakeNumbers(h, true);
            h.SetConfig(SevenUIPlugin.Settings.MonospaceDamageNumbers, false);
            yield return h.ExpectDamageNumbersMonospace(false);
            yield return InstakillShowsFakeNumbers(h, false);
        }

        private static IEnumerator InstakillShowsFakeNumbers(Harness h, bool monospace)
        {
            List<CharacterBody> lemurians = new List<CharacterBody>();
            yield return LensInstakills.SpawnLemurians(h, 1, lemurians);
            LensInstakills.Hit(lemurians[0], FakeNumbersHit, false);
            yield return h.ExpectFakeNumbersFit(monospace);
        }

        private static IEnumerator TurningOffRestoresGameFont(Harness h)
        {
            yield return h.ExpectHudBarlow();
            h.SetConfig(SevenUIPlugin.Settings.BarlowFont, false);
            yield return h.ExpectHudGameFont();
            h.SetConfig(SevenUIPlugin.Settings.BarlowFont, true);
            yield return h.ExpectHudBarlow();
        }

        // The name over a ping is drawn in Barlow SemiBold with the chat's drop shadow (TMP's underlay) and no outline
        // (PingNameFont), and goes back to the game's font and material with BarlowPingNames off.
        private static IEnumerator PingNameUsesBarlow(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.BarlowPingNames, true);
            PingerController pinger = Harness.LocalBody.master.playerCharacterMasterController.pingerController;
            h.OnCleanup(() =>
            {
                if (pinger) pinger.SetCurrentPing(new PingerController.PingInfo { active = false });
            });
            Vector3 spot = Harness.LocalBody.footPosition + Harness.LocalBody.transform.forward * PingDistance;
            // As AttemptPing does on a hit with nothing to name: a ping of the ground.
            pinger.SetCurrentPing(new PingerController.PingInfo { active = true, origin = spot, normal = Vector3.up });
            TMP_Text name = null;
            yield return h.Until(() => (name = PingName()) && name.font && name.font.name == PingNameFontName,
                () => $"the ping's name in {PingNameFontName}, not {(name && name.font ? name.font.name : "nothing")}",
                PingTimeout);
            Material material = name.fontSharedMaterial;
            if (!material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay))
            {
                throw h.Fail($"the ping's name has no drop shadow ({material.name})");
            }
            if (material.IsKeywordEnabled(ShaderUtilities.Keyword_Outline) ||
                material.HasProperty(ShaderUtilities.ID_OutlineWidth) && material.GetFloat(ShaderUtilities.ID_OutlineWidth) > 0f)
            {
                throw h.Fail($"the ping's name keeps the game's outline ({material.name})");
            }
            h.Log($"ping name \"{name.text}\" in {name.font.name}, {material.name}");

            h.SetConfig(SevenUIPlugin.Settings.BarlowPingNames, false);
            yield return h.Until(() => !name.font.name.StartsWith(Texts.BarlowFontPrefix),
                () => $"the ping's name back in the game's font with BarlowPingNames off, not {name.font.name}", PingTimeout);
            h.SetConfig(SevenUIPlugin.Settings.BarlowPingNames, true);
            yield return h.Until(() => name.font.name == PingNameFontName,
                () => $"the ping's name in Barlow again, not {name.font.name}", PingTimeout);
        }

        // The cost over a chest and a Lunar Pod is drawn in Barlow Condensed Bold (CostHologramFont), the pod's with its
        // coin sprite still in the text, and goes back to the game's font with BarlowCosts off.
        private static IEnumerator CostUsesBarlowCondensed(Harness h)
        {
            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, true);
            PurchaseInteraction chest = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.SmallChest}", found => chest = found);
            yield return h.StandBefore(chest.gameObject);
            TMP_Text cost = null;
            yield return h.Until(() => (cost = CostText(chest.gameObject)) && cost.font && cost.font.name == CostFontName,
                () => $"the chest's cost in {CostFontName}, not {(cost && cost.font ? cost.font.name : "no cost shown")} {h.Diagnosis()}",
                PingTimeout);
            h.Log($"chest cost \"{cost.text}\" in {cost.font.name}, {cost.fontSharedMaterial.name}");
            string flat = CostMaterialProblem(cost);
            if (flat != null) throw h.Fail($"the chest's cost {flat}");

            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, false);
            yield return h.Until(() => cost && cost.font.name.StartsWith(GameNames.GameFontPrefix),
                () => $"the chest's cost back in the game's font with BarlowCosts off, not {(cost ? cost.font.name : "gone")}",
                PingTimeout);
            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, true);
            yield return h.Until(() => cost && cost.font.name == CostFontName,
                () => $"the chest's cost in Barlow again, not {(cost ? cost.font.name : "gone")}", PingTimeout);

            PurchaseInteraction pod = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.LunarPod}", found => pod = found);
            yield return h.StandBefore(pod.gameObject);
            TMP_Text podCost = null;
            yield return h.Until(() => (podCost = CostText(pod.gameObject)) && podCost.font && podCost.font.name == CostFontName &&
                                       podCost.text.Contains(SpriteTag),
                () => $"the Lunar Pod's cost in {CostFontName} with its coin, not " +
                      $"{(podCost && podCost.font ? $"\"{podCost.text}\" in {podCost.font.name}" : "no cost shown")}",
                PingTimeout);
            h.Log($"Lunar Pod cost \"{podCost.text}\" in {podCost.font.name}, {podCost.fontSharedMaterial.name}");
            flat = CostMaterialProblem(podCost);
            if (flat != null) throw h.Fail($"the Lunar Pod's cost {flat}");
            // SevenUI's coin, as in the money row, at the game's coin's place: the text draws it from SevenUI's sprites,
            // which hold the coin itself (not only fall back to the game's). TMP leaves textInfo.spriteCount at 0 for
            // this text, so the sprite is found among its characters.
            yield return h.Until(() => podCost && podCost.spriteAsset && podCost.spriteAsset.name == CoinSpritesName,
                () => $"the Lunar Pod's cost draws its coin from {(podCost && podCost.spriteAsset ? podCost.spriteAsset.name : "the default sprites")}, " +
                      $"not {CoinSpritesName}", PingTimeout);
            TMP_SpriteAsset holder = TMP_SpriteAsset.SearchForSpriteByHashCode(podCost.spriteAsset,
                TMP_TextUtilities.GetSimpleHashCode("LunarCoin"), true, out int coinIndex);
            if (holder != podCost.spriteAsset) throw h.Fail($"the Lunar Pod's coin comes from {(holder ? holder.name : "nowhere")}, not {CoinSpritesName}");
            podCost.ForceMeshUpdate();
            bool drawsCoin = false;
            for (int i = 0; i < podCost.textInfo.characterCount; i++)
            {
                if (podCost.textInfo.characterInfo[i].elementType == TMP_TextElementType.Sprite) drawsCoin = true;
            }
            if (!drawsCoin) throw h.Fail($"the Lunar Pod's cost \"{podCost.text}\" draws no coin");
            yield return h.Screenshot("cost_barlow");

            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, false);
            yield return h.Until(() => podCost && podCost.font.name.StartsWith(GameNames.GameFontPrefix) &&
                                       (!podCost.spriteAsset || podCost.spriteAsset.name != CoinSpritesName),
                () => $"the Lunar Pod's cost back in the game's font and coin with BarlowCosts off, not " +
                      $"{(podCost ? $"{podCost.font.name}, sprites {(podCost.spriteAsset ? podCost.spriteAsset.name : "default")}" : "gone")}",
                PingTimeout);
            h.SetConfig(SevenUIPlugin.Settings.BarlowCosts, true);
        }

        // What makes a cost's material differ from the design's flat letters with a hard drop shadow (the hologram's
        // dilate and glow made Barlow heavy, and its glow filled each letter's box), or null.
        private static string CostMaterialProblem(TMP_Text cost)
        {
            Material material = cost.fontSharedMaterial;
            if (!material) return "has no material";
            if (material.IsKeywordEnabled(ShaderUtilities.Keyword_Glow)) return $"still glows ({material.name})";
            if (material.HasProperty(ShaderUtilities.ID_FaceDilate) && material.GetFloat(ShaderUtilities.ID_FaceDilate) != 0f)
            {
                return $"is thickened by {material.GetFloat(ShaderUtilities.ID_FaceDilate)} ({material.name})";
            }
            if (!material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay)) return $"has no drop shadow ({material.name})";
            if (material.HasProperty(ShaderUtilities.ID_UnderlayDilate) && material.GetFloat(ShaderUtilities.ID_UnderlayDilate) != 0f)
            {
                return $"has a grown shadow, {material.GetFloat(ShaderUtilities.ID_UnderlayDilate)} ({material.name})";
            }
            return null;
        }

        // The cost hologram over an object, once a player is near enough for its projector to show one.
        private static TMP_Text CostText(GameObject target)
        {
            RoR2.Hologram.HologramProjector projector = target.GetComponent<RoR2.Hologram.HologramProjector>();
            GameObject shown = projector ? projector.hologramContentInstance : null;
            CostHologramContent content = shown ? shown.GetComponent<CostHologramContent>() : null;
            return content ? content.targetTextMesh : null;
        }

        private static TMP_Text PingName()
        {
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (ping && ping.pingType == PingIndicator.PingType.Default && ping.pingText && ping.pingText.enabled)
                {
                    return ping.pingText;
                }
            }
            return null;
        }

        // LookingGlass copies the objective panel for its stats, so the copy must end up in Barlow too.
        private static IEnumerator LookingGlassStatsUseBarlow(Harness h)
        {
            Transform panel = null;
            yield return h.WaitForLookingGlassPanel(found => panel = found);
            yield return h.ExpectAllBarlow(panel, "LookingGlass's stats panel");
        }
    }
}
