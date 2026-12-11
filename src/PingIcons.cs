using System.Collections.Generic;
using System.Text;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace SevenUI
{
    // Shows SevenUI's object icons (ObjectIcons) on pings of objects and on the Radar Scanner's markers, in place of
    // the game's shared icons, and on the teleporter's own marker. They are world-space sprites the game sets once: a
    // ping's in RebuildPing, from PingIndicator.GetInteractableIcon; a radar marker's when ChestRevealer.RevealedObject
    // spawns its PoiPositionIndicator; the teleporter's in its TeleporterChargingPositionIndicator prefab. This puts the
    // icon back each frame the game has changed it, at the size of the game's sprite, and puts the game's back when
    // turned off. A ping of the ground ("wants to move here") gets SevenUI's map pin in place of the game's running
    // figure. Static and shared by every HUD, like the pings.
    internal static class PingIcons
    {
        private sealed class Swap
        {
            public GameObject Target;
            public Sprite Original;
            public Sprite Icon;
            public Color OriginalColor;
            // Whether the game's tint stays: the teleporter's marker is recolored each frame by its charge state.
            public bool KeepTint;
            // The teleporter's red dot, a child sprite the game doesn't tint; null for other icons.
            public GameObject Overlay;
        }

        // The teleporter's marker: its lines drawn white so the game's tint by charge state colors them
        // (ChargeIndicatorController: red, white while charging, blue once charged), and its red dot drawn over them on a
        // sprite of its own, which the game doesn't know to tint.
        private const string TeleporterMarkerIcon = "teleporter_mono";
        private const string TeleporterDotIcon = "teleporter_dot";
        private const string OverlayName = "SevenUI_TeleporterDot";
        // The child of TeleporterChargingPositionIndicator that holds the teleporter's icon; the other tinted sprite is
        // the arrow shown when it is off screen.
        private const string TeleporterSpriteName = "TeleporterSprite";
        // The ground ping's marker, drawn in the color the game gave its marker (the prefab's green).
        private const string MovePinIcon = "ping_pin";
        // The game's marker for a ground ping, one of PingIndicator.defaultPingGameObjects.
        private const string MoveSpriteName = "texSprintIcon";
        // An enemy ping's marker: SevenUI's lock-on reticle, white so the game's red tint colors it, in place of the
        // game's crossed swords (texAttackIcon, PingIndicator.enemyPingGameObjects' "Enemy").
        private const string EnemyReticleIcon = "ping_target";
        private const string EnemySpriteName = "texAttackIcon";

        private static readonly Dictionary<SpriteRenderer, Swap> swaps = new Dictionary<SpriteRenderer, Swap>();
        // Every position indicator looked at, and whether it is a radar marker (its target carries a RevealedObject).
        // Other indicators (allies, bosses) are left alone; the teleporter's is found through the teleporter.
        private static readonly Dictionary<PositionIndicator, bool> radarMarkers = new Dictionary<PositionIndicator, bool>();
        private static readonly List<SpriteRenderer> dead = new List<SpriteRenderer>();
        private static readonly List<PositionIndicator> deadIndicators = new List<PositionIndicator>();
        // The game's ping prefab, which PingerController instantiates for each ping (through LegacyResourcesAPI's
        // "Prefabs/PingIndicator", this asset): its object icon's material and scale. Another mod can change both on a
        // ping's sprite renderer (ColoredPingChat gives a printer's or shop terminal's ping the item's icon with its own
        // shader, which drew SevenUI's icon yellow, and a smaller scale), so a ping showing SevenUI's icon gets the
        // game's back.
        private const string PingPrefabKey = "RoR2/Base/Common/PingIndicator.prefab";
        private static Material pingIconMaterial;
        private static Vector3 pingIconScale;
        private static bool pingPrefabRead;
        private static int lastFrame = -1;
        private static bool lastGameKinds;
        private static bool lastMovePin;
        private static bool lastEnemyReticle;

        public static int Count => swaps.Count;

        // Called by each HUD's controller every frame; the work runs once a frame. With radarGameKinds, a radar marker
        // shows only the kind of object the game's marker shows (ObjectIcons.KindKeyFor), as the scanner reveals objects
        // through walls; pings keep each object's own icon. movePin shows the pin on pings of the ground, enemyReticle the
        // reticle on pings of enemies.
        public static void Update(bool enabled, bool radarGameKinds, bool movePin, bool enemyReticle)
        {
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            if (!enabled || radarGameKinds != lastGameKinds || movePin != lastMovePin || enemyReticle != lastEnemyReticle)
            {
                // Turned off, or what is shown changes: put the game's back, and pick them again below.
                RestoreAll();
                lastGameKinds = radarGameKinds;
                lastMovePin = movePin;
                lastEnemyReticle = enemyReticle;
                if (!enabled) return;
            }
            foreach (PingIndicator ping in PingIndicator.instancesList)
            {
                if (!ping) continue;
                if (ping.pingType == PingIndicator.PingType.Default)
                {
                    if (movePin) ShowMarker(ping.defaultPingGameObjects, ping.gameObject, MoveSpriteName, MovePinIcon);
                    continue;
                }
                if (ping.pingType == PingIndicator.PingType.Enemy)
                {
                    if (enemyReticle) ShowMarker(ping.enemyPingGameObjects, ping.gameObject, EnemySpriteName, EnemyReticleIcon);
                    continue;
                }
                if (ping.pingType != PingIndicator.PingType.Interactable || !ping.pingTarget) continue;
                GameObject[] objects = ping.interactablePingGameObjects;
                if (objects == null || objects.Length == 0 || !objects[0]) continue;
                SpriteRenderer icon = objects[0].GetComponent<SpriteRenderer>();
                Show(icon, ping.pingTarget);
                if (icon && swaps.TryGetValue(icon, out Swap swap) && swap.Icon && icon.sprite == swap.Icon)
                {
                    MatchGamePing(icon);
                }
            }
            foreach (PositionIndicator indicator in PositionIndicator.instancesList)
            {
                if (!indicator || !indicator.targetTransform || !IsRadarMarker(indicator)) continue;
                if (!indicator.insideViewObject) continue;
                Show(indicator.insideViewObject.GetComponent<SpriteRenderer>(), indicator.targetTransform.gameObject,
                    null, radarGameKinds);
            }
            ShowTeleporterMarker();
            Prune();
        }

        // Gives a ping's object icon the game's own material and scale, if another mod changed them.
        private static void MatchGamePing(SpriteRenderer renderer)
        {
            if (!pingPrefabRead)
            {
                pingPrefabRead = true;
                GameObject loaded = Addressables.LoadAssetAsync<GameObject>(PingPrefabKey).WaitForCompletion();
                PingIndicator prefab = loaded ? loaded.GetComponent<PingIndicator>() : null;
                GameObject[] objects = prefab ? prefab.interactablePingGameObjects : null;
                SpriteRenderer template = objects != null && objects.Length > 0 && objects[0]
                    ? objects[0].GetComponent<SpriteRenderer>() : null;
                if (template)
                {
                    pingIconMaterial = template.sharedMaterial;
                    pingIconScale = template.transform.localScale;
                }
                else
                {
                    SevenUIPlugin.Log.LogWarning("The game's ping prefab has no object icon; other mods' changes to it stay");
                }
            }
            if (!pingIconMaterial) return;
            if (renderer.sharedMaterial != pingIconMaterial && renderer.sharedMaterial &&
                renderer.sharedMaterial.shader != pingIconMaterial.shader)
            {
                renderer.sharedMaterial = pingIconMaterial;
            }
            if (renderer.transform.localScale != pingIconScale) renderer.transform.localScale = pingIconScale;
        }

        // The game turns its marker on for a ground or enemy ping (RebuildPing); a pooled ping keeps the icon it was
        // given.
        private static void ShowMarker(GameObject[] objects, GameObject ping, string gameSprite, string icon)
        {
            if (objects == null) return;
            foreach (GameObject marker in objects)
            {
                SpriteRenderer renderer = marker ? marker.GetComponent<SpriteRenderer>() : null;
                if (!renderer || !renderer.sprite) continue;
                if (renderer.sprite.name == gameSprite || swaps.ContainsKey(renderer))
                {
                    Show(renderer, ping, icon);
                }
            }
        }

        private static bool IsRadarMarker(PositionIndicator indicator)
        {
            if (radarMarkers.TryGetValue(indicator, out bool radar)) return radar;
            radar = indicator.targetTransform.GetComponent<ChestRevealer.RevealedObject>();
            radarMarkers[indicator] = radar;
            return radar;
        }

        // The marker the teleporter shows once found or pinged, made inactive until then (TeleporterInteraction.Awake).
        private static void ShowTeleporterMarker()
        {
            TeleporterInteraction teleporter = TeleporterInteraction.instance;
            if (!teleporter || !teleporter.teleporterPositionIndicator) return;
            ChargeIndicatorController charge = teleporter.teleporterChargeIndicatorController;
            if (!charge || charge.iconSprites == null) return;
            foreach (SpriteRenderer renderer in charge.iconSprites)
            {
                if (renderer && renderer.name == TeleporterSpriteName)
                {
                    Show(renderer, teleporter.gameObject, TeleporterMarkerIcon);
                }
            }
        }

        private static void Show(SpriteRenderer renderer, GameObject target, string keyOverride = null, bool gameKind = false)
        {
            if (!renderer) return;
            // Done while the renderer still shows what was put there last: the icon, or the game's sprite for an
            // object that keeps it.
            if (swaps.TryGetValue(renderer, out Swap swap) && swap.Target == target &&
                renderer.sprite == (swap.Icon ? swap.Icon : swap.Original)) return;
            // The game has set its sprite (again): keep it to restore, and pick the icon for this target.
            if (swap != null) DestroyOverlay(swap);
            Sprite original = renderer.sprite;
            string key = keyOverride ?? (gameKind ? ObjectIcons.KindKeyFor(original) : ObjectIcons.KeyFor(target));
            // An object SevenUI has no icon for, which the game marks with its question mark, gets SevenUI's.
            if (key == null && ObjectIcons.IsGameQuestionMark(original)) key = ObjectIcons.QuestionMarkIcon;
            // The teleporter's marker and the ground and enemy pings' markers keep their own sprite's size (and the pin
            // its place); every other icon is the same size.
            bool pin = key == MovePinIcon || key == EnemyReticleIcon;
            bool keepTint = key == TeleporterMarkerIcon || pin;
            bool ownSize = keepTint && original;
            float width = ownSize ? original.bounds.size.x : ObjectIcons.IconWorldWidth;
            Vector2 pivot = pin ? ObjectIcons.PivotOf(original) : new Vector2(0.5f, 0.5f);
            swap = new Swap
            {
                // Every icon has a hard drop shadow so its thin lines hold up on a bright sky. The game's tint on the
                // teleporter's marker and the pin multiplies the shadow's black, so it stays black under their color.
                Target = target, Original = original,
                Icon = ObjectIcons.IconSprite(ObjectIcons.Shadowed(key), width, pivot),
                OriginalColor = renderer.color, KeepTint = keepTint,
            };
            swaps[renderer] = swap;
            if (SevenUIPlugin.Settings.DebugLogging.Value)
            {
                SevenUIPlugin.Log.LogInfo($"Ping icon: {target.name} -> {(swap.Icon ? swap.Icon.name : "game's icon")} " +
                                          $"(was {(original ? original.name : "none")}, tint {renderer.color})");
            }
            if (!swap.Icon) return;
            renderer.sprite = swap.Icon;
            // The radar marker's prefab tints its sprite yellow, which would color the icon's detail; drawn untinted.
            // The pin and the reticle, all one color, keep the ping's tint like the game's own markers.
            if (!swap.KeepTint) renderer.color = Color.white;
            if (key == TeleporterMarkerIcon) swap.Overlay = AddOverlay(renderer, ObjectIcons.IconSprite(ObjectIcons.Shadowed(TeleporterDotIcon), width));
        }

        // A sprite drawn just over the renderer's, at the same place and size, in its own (white) color.
        private static GameObject AddOverlay(SpriteRenderer renderer, Sprite sprite)
        {
            if (!sprite) return null;
            GameObject overlay = new GameObject(OverlayName);
            overlay.layer = renderer.gameObject.layer;
            overlay.transform.SetParent(renderer.transform, false);
            SpriteRenderer dot = overlay.AddComponent<SpriteRenderer>();
            dot.sprite = sprite;
            dot.sharedMaterial = renderer.sharedMaterial;
            dot.sortingLayerID = renderer.sortingLayerID;
            dot.sortingOrder = renderer.sortingOrder + 1;
            return overlay;
        }

        private static void DestroyOverlay(Swap swap)
        {
            if (swap.Overlay) Object.Destroy(swap.Overlay);
            swap.Overlay = null;
        }

        private static void RestoreAll()
        {
            if (swaps.Count == 0) return;
            foreach (KeyValuePair<SpriteRenderer, Swap> pair in swaps)
            {
                DestroyOverlay(pair.Value);
                if (pair.Key && pair.Value.Icon && pair.Key.sprite == pair.Value.Icon)
                {
                    pair.Key.sprite = pair.Value.Original;
                    if (!pair.Value.KeepTint) pair.Key.color = pair.Value.OriginalColor;
                }
            }
            swaps.Clear();
            radarMarkers.Clear();
        }

        // Forgets renderers and indicators the game has destroyed (pings and markers are pooled or short-lived).
        private static void Prune()
        {
            foreach (SpriteRenderer renderer in swaps.Keys)
            {
                if (!renderer) dead.Add(renderer);
            }
            foreach (SpriteRenderer renderer in dead)
            {
                swaps.Remove(renderer);
            }
            dead.Clear();
            if (radarMarkers.Count <= PositionIndicator.instancesList.Count * 2) return;
            foreach (PositionIndicator indicator in radarMarkers.Keys)
            {
                if (!indicator || !indicator.isActiveAndEnabled) deadIndicators.Add(indicator);
            }
            foreach (PositionIndicator indicator in deadIndicators)
            {
                radarMarkers.Remove(indicator);
            }
            deadIndicators.Clear();
        }

        public static void Describe(StringBuilder output)
        {
            output.AppendLine($"  ping and radar icons: {swaps.Count} (ground pin {(lastMovePin ? "on" : "off")})");
            foreach (KeyValuePair<SpriteRenderer, Swap> pair in swaps)
            {
                if (!pair.Key) continue;
                output.AppendLine($"    {(pair.Value.Target ? pair.Value.Target.name : "gone")}: " +
                                  $"{(pair.Value.Icon ? pair.Value.Icon.name : "game's icon")} tint {pair.Key.color}");
            }
        }
    }
}
