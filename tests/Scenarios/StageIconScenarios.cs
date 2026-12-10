using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ModTestRunner;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace SevenUI.Tests
{
    // Every pingable object placed or spawned on a stage gets an icon of SevenUI's own on its ping, not the question
    // mark. A ping targets the object holding the hit collider's NetworkIdentity, so each such object with an
    // interaction is looked up as PingIcons does: ObjectIcons.KeyFor by its name and parts, and, without a key, the
    // question mark when the game's own icon is its question mark (PingIndicator.GetInteractableIcon, which only
    // loads a sprite). Visits many stages, so its suite runs only when named.
    internal static class StageIconScenarios
    {
        // Stages with altars, shrines and stage-specific objects, across the base game and DLCs.
        private static readonly string[] StageNames =
        {
            "golemplains", "golemplains2", "blackbeach", "blackbeach2", "foggyswamp", "goolake", "ancientloft",
            "frozenwall", "wispgraveyard", "dampcavesimple", "shipgraveyard", "rootjungle", "skymeadow",
            "habitatfall", "helminthroost", "lakes", "lakesnight", "lemuriantemple", "ironalluvium2", "nest",
        };

        // Time for the stage's director to place its objects after the stage starts.
        private const float SettleSeconds = 3f;

        public static IEnumerable<Scenario> All()
        {
            foreach (string stage in StageNames)
            {
                yield return new Scenario(1, "stage_icons_" + stage, stage, h => NoQuestionMarks(h, stage));
            }
        }

        private static IEnumerator NoQuestionMarks(Harness h, string stage)
        {
            yield return h.Wait(SettleSeconds);
            Dictionary<string, int> questionMarks = new Dictionary<string, int>();
            Dictionary<string, string> icons = new Dictionary<string, string>();
            foreach (NetworkIdentity identity in Object.FindObjectsOfType<NetworkIdentity>())
            {
                GameObject target = identity.gameObject;
                if (!target.activeInHierarchy || target.GetComponent<IInteractable>() == null) continue;
                if (target.GetComponent<CharacterBody>()) continue;
                // A seat inside another object (the Drone Combiner's) has no collider of its own, so a ping lands on
                // the object around it, and it never shows on the Radar Scanner (VehicleSeat.ShouldShowOnScanner).
                if (target.GetComponent<VehicleSeat>()) continue;
                string key = ObjectIcons.KeyFor(target);
                string name = ObjectIcons.PrefabName(target.name);
                if (key == null && ObjectIcons.IsGameQuestionMark(PingIndicator.GetInteractableIcon(target)))
                {
                    questionMarks.TryGetValue(name, out int count);
                    questionMarks[name] = count + 1;
                    continue;
                }
                icons[name] = key ?? "game's icon";
            }
            h.Log($"{stage}: {string.Join(", ", icons.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key} -> {pair.Value}"))}");
            if (questionMarks.Count > 0)
            {
                throw h.Fail($"{stage}: pings would show the question mark on " +
                             string.Join(", ", questionMarks.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key} (x{pair.Value})")));
            }
        }
    }
}
