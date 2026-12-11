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
using Object = UnityEngine.Object;

namespace SevenUI.Tests
{
    // The Remote Operation drone picker (DLC3), restyled as the Drone Scrapper's is (N2, design A). The game shows it
    // while dead and spectating; here it is opened with the game's cheat command, which shows the same panel for the
    // local user. Part of the pickers suite (PickerScenarios.All).
    internal static class RemoteOperationScenarios
    {
        private const string OpenCommand = "remote_operation";
        // Enough for the cheapest drones on the first stage and not the dearest.
        private const int Money = 60;
        private const float OpenTimeout = 5f;
        private const float SettleSeconds = 0.6f;

        public static IEnumerable<Scenario> All()
        {
            yield return new Scenario(1, "picker_remote_operation", Stages.TitanicPlains, Opened);
            yield return new Scenario(1, "picker_remote_operation_flat_panels_off", Stages.TitanicPlains, FlatPanelsOff);
        }

        private static IEnumerator Open(Harness h, Action<RemoteOperationDronePickerPanel> found)
        {
            if (Run.instance.availableRemoteOpDroneList.Count == 0) throw h.Skip("the run has no remote-op drones");
            h.Cmd($"{Commands.GiveMoney} {Money}");
            h.Cmd(OpenCommand);
            RemoteOperationDronePickerPanel panel = null;
            yield return h.Until(() => panel = Object.FindObjectOfType<RemoteOperationDronePickerPanel>(), "the Remote Operation panel", OpenTimeout);
            h.OnCleanup(() =>
            {
                if (panel) Object.Destroy(panel.gameObject);
            });
            found(panel);
        }

        private static PickerPanel Styled(RemoteOperationDronePickerPanel opened)
        {
            SevenUIController controller = SevenUIChecks.Controller;
            return controller ? controller.DroneScrapper.Panels.FirstOrDefault(panel => panel.Alive && panel.Component == opened) : null;
        }

        // The drones in the game's order (by tier, then cost), as the Drone Scrapper's grid of slots.
        private static IEnumerator Opened(Harness h)
        {
            RemoteOperationDronePickerPanel opened = null;
            yield return Open(h, found => opened = found);
            int count = Run.instance.availableRemoteOpDroneList.Count;
            yield return h.Until(() => Styled(opened) is PickerPanel panel && panel.Styled && DroneScrapperScenarios.AsDesigned(panel, count, false) == null,
                () => Styled(opened) is PickerPanel panel ? DroneScrapperScenarios.AsDesigned(panel, count, false) ?? "the panel is not restyled yet"
                    : "the panel is not restyled", OpenTimeout);
            PickerPanel styled = Styled(opened);
            DroneIndex[] order = Run.instance.availableRemoteOpDroneList
                .OrderBy(index => DroneCatalog.GetDroneDef(index)?.tier)
                .ThenBy(index => DroneCatalog.GetDroneDef(index)?.remoteOpCost ?? 0)
                .ToArray();
            for (int i = 0; i < count; i++)
            {
                DroneDef shown = styled.Buttons[i].Entry?.Drone;
                if (!shown || shown.droneIndex != order[i])
                {
                    throw h.Fail($"slot {i} shows {(shown ? shown.name : "no drone")}, not the game's {DroneCatalog.GetDroneDef(order[i])?.name}");
                }
            }
            yield return h.Until(() => SlotsProblem(styled) == null, () => SlotsProblem(styled), OpenTimeout);
            h.Log($"Remote Operation: {count} drones, {styled.Buttons.Count(option => option.Button.interactable)} can be picked");
            yield return h.Wait(SettleSeconds);
            yield return h.Screenshot("sevenui");
        }

        // Design A: a drone the player can pick has its cost in the money's color; one they can't afford is faded with
        // its cost in red; one they haven't discovered keeps the game's black silhouette and shows no cost.
        private static string SlotsProblem(PickerPanel panel)
        {
            if (!panel.Alive) return "the panel closed";
            for (int i = 0; i < panel.Buttons.Count; i++)
            {
                MPButton button = panel.Buttons[i].Button;
                ChildLocator parts = button.GetComponent<ChildLocator>();
                RawImage icon = parts ? parts.FindChild("Icon").GetComponent<RawImage>() : null;
                TMP_Text cost = parts ? parts.FindChild("Text").GetComponent<TMP_Text>() : null;
                if (!icon || !cost) return $"slot {i} has no icon or cost";
                string name = panel.Buttons[i].Entry?.Name;
                if (string.IsNullOrEmpty(cost.text))
                {
                    if (button.interactable) continue;
                    if (icon.color.r > 0.01f || icon.color.a < 0.99f) return $"undiscovered {name}'s silhouette is {icon.color}, not the game's black";
                    continue;
                }
                if (cost.fontSize > 15f * PickerPanel.Canvas + 0.01f) return $"{name}'s cost is {cost.fontSize:0.#} large";
                if (cost.alignment != TextAlignmentOptions.BottomRight) return $"{name}'s cost is aligned {cost.alignment}";
                Color want = button.interactable ? Palette.Money : Palette.Debuff;
                if (!SevenUIChecks.Near(cost.color, want)) return $"{name}'s cost is {cost.color}, not {want}";
                if (!button.interactable && (icon.color.r < 0.99f || Mathf.Abs(icon.color.a - 0.35f) > 0.01f))
                {
                    return $"unaffordable {name}'s icon is {icon.color}, not faded white";
                }
                if (button.interactable && icon.color != Color.white) return $"{name}'s icon is {icon.color}, not white";
            }
            return null;
        }

        // With FlatPanels off the panel is the game's, and turning it on and off again puts every part back as it was.
        private static IEnumerator FlatPanelsOff(Harness h)
        {
            PluginConfig settings = SevenUIPlugin.Settings;
            h.SetConfig(settings.FlatPanels, false);
            h.OnCleanup(() => h.SetConfig(settings.FlatPanels, true));
            RemoteOperationDronePickerPanel opened = null;
            yield return Open(h, found => opened = found);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it opened");
            string marks = DroneScrapperScenarios.Marks(opened);
            if (marks.Length > 0) throw h.Fail($"with FlatPanels off, the panel has the mod's {marks}");
            if (Styled(opened) != null) throw h.Fail("with FlatPanels off, the panel is restyled");
            Dictionary<string, string> game = DroneScrapperScenarios.Snapshot(opened);
            yield return h.Screenshot("off");

            h.SetConfig(settings.FlatPanels, true);
            int count = Run.instance.availableRemoteOpDroneList.Count;
            yield return h.Until(() => Styled(opened) is PickerPanel panel && panel.Styled && DroneScrapperScenarios.AsDesigned(panel, count, false) == null,
                () => Styled(opened) is PickerPanel panel ? $"with FlatPanels on: {DroneScrapperScenarios.AsDesigned(panel, count, false) ?? "not restyled"}"
                    : "with FlatPanels on the panel is not restyled", OpenTimeout);
            yield return h.Wait(SettleSeconds);

            h.SetConfig(settings.FlatPanels, false);
            yield return h.Wait(SettleSeconds);
            if (!opened) throw h.Fail("the game closed the panel as it went back to its own look");
            marks = DroneScrapperScenarios.Marks(opened);
            if (marks.Length > 0) throw h.Fail($"back in the game's look the panel still has the mod's {marks}");
            Dictionary<string, string> back = DroneScrapperScenarios.Snapshot(opened);
            string differs = string.Join("; ", game.Keys.Where(key => !back.TryGetValue(key, out string now) || now != game[key])
                .Take(8).Select(key => $"{key}: {game[key]} became {(back.TryGetValue(key, out string value) ? value : "missing")}"));
            if (differs.Length > 0) throw h.Fail($"back in the game's look, parts differ from the game's own: {differs}");
            if (back.Count != game.Count) throw h.Fail($"the panel has {back.Count} parts, the game's look had {game.Count}");
        }
    }
}
