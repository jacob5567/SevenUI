using System;
using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace SevenUI
{
    // SevenUI's icons for world objects (chests, shrines, drones, pickers...), shown on Drifter's bag card and on pings
    // and the Radar Scanner's markers in place of the game's few shared icons. Maps an object to its icon by its
    // prefab's name, then by the components the game itself sorts pings by (PingIndicator.GetInteractableIcon), and
    // loads the icons embedded in the DLL (drawn by tools/render_object_icons.py) once, when first needed.
    internal static class ObjectIcons
    {
        private const string ResourcePrefix = "SevenUI.objecticons.";
        // The game's question mark: the ping icon of objects it doesn't sort (PingIndicator.GetInteractableIcon) and the
        // portrait of bodies without one (BodyCatalog gives them its default). SevenUI shows its own in its place.
        private const string GameQuestionMark = "texMysteryIcon";
        public const string QuestionMarkIcon = "unknown";
        private const string CloneSuffix = "(Clone)";
        // A tinted icon's key: the plain icon's key, then this and the tint as RRGGBB ("item#7FD07F"). It is drawn from
        // <key>_base (white lines) with <key>_accent over it in the tint (tools/render_object_icons.py, LAYERED).
        private const char TintSeparator = '#';
        private const string BaseLayer = "_base";
        private const string AccentLayer = "_accent";
        // A world icon's key (Shadowed): the icon's key, then this. It is drawn with a hard drop shadow, black at 66%
        // and offset down and right by 2/72 of its width (2 px at 72 px, about a nearby ping), the same shadow as the
        // costs (FontLibrary.HardShadow), so its thin lines hold up on a bright sky.
        private const string ShadowSuffix = "~shadow";
        private const string ShadowTextureMark = " (shadow)";
        private const float ShadowOffsetShare = 2f / 72f;
        private static readonly Color32 ShadowColor = new Color32(0, 0, 0, 168);
        public const string ItemIcon = "item";
        // A dropped temporary item's bag (an hourglass in its corner) and an ethereal one's (the game's ethereal mark, a
        // triangle onto a flat diamond), each with the tier gem; and a dropped lunar coin (Jacob, 2026-12-10).
        public const string TempItemIcon = "item_temp";
        public const string EtherealItemIcon = "item_ethereal";
        public const string LunarCoinIcon = "lunarcoin";
        public const string PrinterIcon = "printer";
        // The world width of the game's outlined ping icons (chest, shrine, drone, item: 256 px at 100 px per unit).
        // Every object icon is shown this size, whatever the game's own sprite was: its barrel icon is a third of it
        // (128 px at 150) and its question mark half (64 px at 50), which drew those objects' icons, lines included,
        // that much smaller.
        public const float IconWorldWidth = 2.56f;

        // Exact prefab names (without "(Clone)"), checked first.
        private static readonly Dictionary<string, string> ByName = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Barrel1", "barrel" },
            { "EquipmentBarrel", "eqbarrel" },
            { "CasinoChest", "chest" },
            { "MimicBody", "chest" },
            { "MimicLogbookBody", "chest" },
            { "HollowChestFree", "reliquary" },
            { "FreeChestMultiShop", "multishop" },
            { "ScavBackpack", "sack" },
            { "ScavLunarBackpack", "sack" },
            { "Turret1Broken", "turret" },
            // The printers, with a square in the color of the tier each takes (Jacob, 2026-12-08). A modded printer named
            // Duplicator... gets the plain printer, from the prefix below.
            { "Duplicator", Tinted(PrinterIcon, Palette.Text) },
            { "DuplicatorLarge", Tinted(PrinterIcon, Palette.CountUncommon) },
            { "DuplicatorMilitary", Tinted(PrinterIcon, Palette.CountLegendary) },
            { "DuplicatorWild", Tinted(PrinterIcon, Palette.CountBoss) },
            { "Scrapper", "scrapper" },
            // The Drone Scrapper (DLC3), its own: the model's funnel with its grinder teeth (Jacob, 2026-12-10).
            { "DroneScrapper", "dronescrapper" },
            { "DrifterHoard", "scrapper" },
            { "DroneAssemblyStation", "printer" },
            { "DroneCombinerStation", "printer" },
            { "LunarChest", "lunar" },
            { "HallowingShrineBase", "lunar" },
            { "BetterHallowingShrineBase", "lunar" },
            { "VoidChest", "void" },
            { "VoidTriple", "void" },
            { "Geode", "geode" },
            { "ShrineColossusAccess", "shaping" },
            { "RadarTower", "radio" },
            { "LemurianEgg", "egg" },
            { "TemporaryItemsShopTerminal", "temp" },
            { "WakeAltar", "sepulcher" },
            { "WakeAltarPage", "sepulcher" },
            { "JunkCubePrefab", "junk" },
            { "PeaceFlower", "peace" },
            { "ShrineCompulsion", "compulsion" },
            { "ShrineCombatCollective", "collective" },
            { "ShrineCatastrophe", "descent" },
            { "ShrineHealing", "woods" },
            { "ShrineGoldshoresAccess", "goldaltar" },
            { "GoldshoresBeacon", "geode" },
            { "TripleDroneShop", "droneshop" },
            // Each of the shop's three terminals, which the Radar Scanner marks and a ping can target on its own.
            { "TripleDroneShopTerminal", "drone" },
            { "GLPressurePlate", "plate" },
            { "Sconce", "sconce" },
            { "HallowedCauldron", "hallowcauldron" },
            { "HallowedCauldron2", "hallowcauldron" },
            { "BetterCauldron", "hallowcauldron" },
            { "PageDieCauldron", "hallowcauldron" },
            { "MoonBatteryBlood", "pillar" },
            { "MoonBatteryDesign", "pillar" },
            { "MoonBatteryMass", "pillar" },
            { "MoonBatterySoul", "pillar" },
            { "SurvivorPod", "pod" },
            { "SurvivorPodBatteryPanel", "pod" },
            { "FrogInteractable", "frog" },
            { "NewtStatue", "newt" },
            { "TrialGong", "gong" },
            // The Eclipse Zero Vending Machine lands as its projectile.
            { "VendingMachine", "vending" },
            { "VendingMachineProjectile", "vending" },
            { "ChefWok", "wok" },
            { "ChefWok, WhitesAndGreens", "wok" },
            { "InfiniteTowerSafeWard", "focus" },
            { "InfiniteTowerSafeWardAwaitingInteraction", "focus" },
            { "NullSafeWard", "cellvent" },
            { "ChampRushAltar", "altar" },
            { "DeepVoidPortalBattery", "voidsignal" },
            { "Access Codes Node", "node" },
            // Portals: one shared icon. Not DDOS_Portal, an attack.
            { "DeepVoidPortal", "portal" },
            { "CompExchangePortal", "portal" },
            { "SolutionalHauntPortal", "portal" },
            { "SolusWebPortal", "portal" },
            { "HardwareProgPortal", "portal" },
            { "ChampRushPortal", "portal" },
            { "ChampRushExitPortal", "portal" },
            { "Champrush_DoorPortal", "portal" },
            { "EyePortal", "portal" },
            { "VoidOutroPortal", "portal" },
            { "PM DestinationPortal", "portal" },
            // Objects with no drawing of their own show the question mark (Jacob, 2026-12-07): the Defunct Unit, the
            // Lost Backpack, the Ritual Dagger, the locked survivors and the broken robots.
            { "FriendUnitUnlockInteractable", "unknown" },
            { "DrifterBagChest", "unknown" },
            { "ChaosModeActivator", "unknown" },
            { "LockedMage", "unknown" },
            { "LockedDrifter", "unknown" },
            { "LockedNullifier", "unknown" },
            { "BrokenHAND", "unknown" },
            { "TreebotUnlockInteractable", "unknown" },
            // The pickers' prefabs (GenericPickupController.CreatePickupInfo.prefabOverride).
            { "OptionPickup", "voidpot" },
            { "FragmentPotentialPickup", "fragment" },
            { "CursedPotentialPickup", "cursedpot" },
            { "HallowedGroupPotentialPickup", "hallowpot" },
            { "WakePotentialPickup", "hallowpot" },
            { "TrialPotentialBlessingPickup", "hallowpot" },
            { "TrialPotentialInitialPickup", "hallowpot" },
            { "UltimaPotentialPickup", "hallowpot" },
            { "CommandCube", "command" },
        };

        // Name prefixes, in order: a longer prefix that shares a start with a shorter one comes first
        // (LockboxVoid before Lockbox, ShrineCombatCollective is exact above). Variants such as "ShrineBloodSnowy Variant"
        // and "Chest1StealthedVariant" share their base's prefix.
        private static readonly (string Prefix, string Key)[] ByPrefix =
        {
            ("LockboxVoid", "encrusted"),
            // Newt altars placed in a scene by hand carry their spot in the name (Verdant Falls: NewtStatueWaterfall,
            // NewtStatueCaveWall, NewtStatueShipParts).
            ("NewtStatue", "newt"),
            ("Lockbox", "lockbox"),
            ("Chest", "chest"),
            ("CategoryChest", "chest"),
            ("TrialCategoryChest", "chest"),
            ("GoldChest", "chest"),
            ("TripleShop", "multishop"),
            ("TrialTripleShop", "multishop"),
            // One terminal of a multishop (pinged or marked on its own; Drifter can only bag the whole shop).
            ("MultiShop", "terminal"),
            ("TrialMultiShop", "terminal"),
            ("Duplicator", "printer"),
            // The Charity Node (DLC3) is built on the scrapper's model, but isn't one; the question mark (Jacob, 2026-12-10).
            ("SolusVendorShrine", QuestionMarkIcon),
            ("ShrineChance", "chance"),
            ("ShrineBlood", "blood"),
            ("ShrineCombat", "combat"),
            ("ShrineBoss", "mountain"),
            ("ShrineRestack", "order"),
            ("ShrineCleanse", "cleanse"),
            ("ShrineHalcyonite", "halcyon"),
            ("WakeGrave", "grave"),
            ("Teleporter", "teleporter"),
            ("LunarCauldron", "lunarcauldron"),
            // The Solus objects (Alloy Collective) share a drum base.
            ("CoinSlotStatue", "coffer"),
            ("PowerPedestal_Cube", "matrix"),
            ("PowerCubeVault", "matrix"),
            ("PowerPedestal_Orb", "ocular"),
            ("PowerOrbVault", "ocular"),
            ("PowerPedestal_Pyramid", "sentry"),
            ("PowerPyramidVault", "sentry"),
            ("AccessCodesNode", "node"),
            ("PortalDialer", "dialer"),
            ("Portal", "portal"),
            ("LunarTeleporter", "teleporter"),
        };

        // Objects that keep the game's icon: the Sacrificial Dagger (the Wake's, not the Ritual Dagger) and the Solus Distributor (Jacob, 2026-12-05).
        private static readonly HashSet<string> KeepGameIcon = new HashSet<string>(StringComparer.Ordinal)
        {
            "WakeStop", "MinePodBody", "MinePodLogbookBody",
        };

        // The game's own marker sprites, by name, as PingIndicator.GetInteractableIcon picks them from Textures/MiscIcons,
        // and the icon shown for each when the Radar Scanner's markers may show only what the game's do (RadarGameKinds):
        // every shrine one icon, drones and turrets one, every purchase (chests, the equipment barrel...) the chest, and
        // the question mark for the rest.
        public static readonly Dictionary<string, string> GameKindIcons = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { GameQuestionMark, QuestionMarkIcon },
            { "texBarrelIcon", "barrel" },
            { "texShrineIconOutlined", "shrine" },
            { "texInventoryIconOutlined", "chest" },
            { "texLootIconOutlined", ItemIcon },
            { "texDroneIconOutlined", "drone" },
            { "texTeleporterIconOutlined", "teleporter" },
        };

        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        // The icon's key for an object, or null to keep the game's icon (creatures, and anything not listed).
        public static string KeyFor(GameObject target)
        {
            if (!target) return null;
            string name = PrefabName(target.name);
            if (KeepGameIcon.Contains(name)) return null;
            if (ByName.TryGetValue(name, out string key)) return key;
            foreach ((string prefix, string prefixKey) in ByPrefix)
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal)) return prefixKey;
            }
            if (name.EndsWith("DroneBroken", StringComparison.Ordinal) || name.EndsWith("DroneBrokenBody", StringComparison.Ordinal))
            {
                return "drone";
            }
            // A portal altar under any other name: the newt altar opens the Bazaar's (blue) portal, the gold altar the
            // Gilded Coast's.
            PortalStatueBehavior statue = target.GetComponent<PortalStatueBehavior>();
            if (statue)
            {
                return statue.portalType == PortalStatueBehavior.PortalType.Shop ? "newt"
                    : statue.portalType == PortalStatueBehavior.PortalType.Goldshores ? "goldaltar" : null;
            }
            // The game's own sorting, for anything else (modded objects, objects added in an update).
            if (name.Contains("Shrine")) return "shrine";
            GenericPickupController pickup = target.GetComponent<GenericPickupController>();
            if (pickup) return PickupKey(pickup);
            if (target.GetComponent<PickupPickerController>()) return ItemIcon;
            if (target.GetComponent<SummonMasterBehavior>()) return "drone";
            if (target.GetComponent<TeleporterInteraction>()) return "teleporter";
            return null;
        }

        // A key for the icon drawn in a tint: the plain icon's lines with its accent in that color.
        public static string Tinted(string key, Color tint) => key + TintSeparator + ColorUtility.ToHtmlStringRGB(tint);

        // A key for the icon drawn with its drop shadow, for icons over the world (pings and radar markers).
        public static string Shadowed(string key) => key == null || key.EndsWith(ShadowSuffix, StringComparison.Ordinal)
            ? key : key + ShadowSuffix;

        // Whether a texture is an icon drawn with its drop shadow.
        public static bool HasShadow(Texture texture) => texture && texture.name.EndsWith(ShadowTextureMark, StringComparison.Ordinal);

        // A dropped item's bag with its gem in the tier's color as SevenUI shows it (the pickup's base color through
        // GameColors), marked if the item is temporary or ethereal; a lunar coin's own icon. The pickup is synced
        // (GenericPickupController's pickup state is a SyncVar, its decay value and rental flag included), and the game
        // shows all of it anyway: the tier by the item's color and beam, temporary and ethereal in the ping's text. With
        // no pickup yet, the plain bag.
        public static string PickupKey(GenericPickupController pickup)
        {
            if (!pickup) return ItemIcon;
            UniquePickup state = pickup.pickup;
            PickupDef def = PickupCatalog.GetPickupDef(state.pickupIndex);
            if (def == null) return ItemIcon;
            MiscPickupDef coin = RoR2Content.MiscPickups.LunarCoin;
            if (coin && def.miscPickupIndex == coin.miscPickupIndex) return LunarCoinIcon;
            // The game never makes an item both temporary and ethereal (UniquePickup's own note).
            string bag = state.isTempItem ? TempItemIcon : state.isRental ? EtherealItemIcon : ItemIcon;
            return Tinted(bag, GameColors.ToCanvas(def.baseColor));
        }

        // The icon for the kind the game's marker sprite shows, or null to keep the game's sprite: an object's own ping
        // icon (PingInfoProvider.pingIconOverride) is already the game's choice.
        public static string KindKeyFor(Sprite gameSprite)
        {
            if (!gameSprite) return null;
            return GameKindIcons.TryGetValue(gameSprite.name, out string kind) ? kind : null;
        }

        // Whether a game sprite or texture is the game's question mark.
        public static bool IsGameQuestionMark(UnityEngine.Object asset) => asset && asset.name == GameQuestionMark;

        // The portrait to show for a body's: SevenUI's question mark in place of the game's, otherwise the body's own.
        public static Texture Portrait(Texture gamePortrait)
        {
            if (!IsGameQuestionMark(gamePortrait)) return gamePortrait;
            Texture2D own = Texture(QuestionMarkIcon);
            return own ? own : gamePortrait;
        }

        // The prefab's name: Unity names a spawned copy "<prefab>(Clone)", and a stage's own copies placed in the
        // editor are often "<prefab> (1)", "<prefab> (2)"... (e.g. "ShrineCombatCollective (1)", which would otherwise
        // miss its exact name and fall to the ShrineCombat prefix), or "<prefab> 3" ("GLPressurePlate 3",
        // "Access Codes Node 1").
        public static string PrefabName(string name)
        {
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal)) name = name.Substring(0, name.Length - CloneSuffix.Length);
            return StripCopyNumber(name);
        }

        private static string StripCopyNumber(string name)
        {
            bool parens = name.EndsWith(")", StringComparison.Ordinal);
            int last = parens ? name.Length - 2 : name.Length - 1;
            int first = last;
            while (first >= 0 && char.IsDigit(name[first])) first--;
            // first is now the character before the digits: "(" after a space, or the space itself.
            if (first == last) return name;
            if (parens)
            {
                if (first < 1 || name[first] != '(') return name;
                first--;
            }
            if (first <= 0 || name[first] != ' ') return name;
            return name.Substring(0, first);
        }

        // A game sprite's pivot, 0 to 1 across it; the middle for none.
        public static Vector2 PivotOf(Sprite sprite)
        {
            if (!sprite || sprite.rect.width <= 0f || sprite.rect.height <= 0f) return new Vector2(0.5f, 0.5f);
            return new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
        }

        // The icon's texture, loaded from the DLL the first time; null if it is missing.
        public static Texture2D Texture(string key)
        {
            if (key == null) return null;
            if (textures.TryGetValue(key, out Texture2D texture)) return texture;
            texture = Load(key);
            textures[key] = texture;
            return texture;
        }

        // The icon as a sprite worldWidth units wide, for a world-space ping or radar marker. Cached by key and size.
        public static Sprite IconSprite(string key, float worldWidth) => IconSprite(key, worldWidth, new Vector2(0.5f, 0.5f));

        // The same, with its pivot (0 to 1 across the sprite) where a game sprite it replaces had its own, so it sits
        // where that one did.
        public static Sprite IconSprite(string key, float worldWidth, Vector2 pivot)
        {
            Texture2D texture = Texture(key);
            if (!texture) return null;
            float width = worldWidth > 0f ? worldWidth : 1f;
            string cacheKey = key + "@" + width.ToString("R") + "@" + pivot.x.ToString("R") + "," + pivot.y.ToString("R");
            if (sprites.TryGetValue(cacheKey, out Sprite sprite) && sprite) return sprite;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), pivot, texture.width / width);
            // Named for the icon alone, shadow or not: the sprite shows the same icon.
            sprite.name = "SevenUI_" + Unshadowed(key);
            sprites[cacheKey] = sprite;
            return sprite;
        }

        private static string Unshadowed(string key) => key.EndsWith(ShadowSuffix, StringComparison.Ordinal)
            ? key.Substring(0, key.Length - ShadowSuffix.Length) : key;

        // Mipmapped and trilinear, as the icons are drawn small and far below their 128 px.
        private static Texture2D Load(string key)
        {
            string plain = Unshadowed(key);
            bool shadow = plain != key;
            // A shadowed icon is drawn from a readable copy of the plain one, which AddShadow then destroys.
            int separator = plain.IndexOf(TintSeparator);
            Texture2D texture = separator < 0
                ? Decode(plain, !shadow)
                : Compose(plain.Substring(0, separator), plain.Substring(separator + 1), !shadow);
            if (shadow) texture = AddShadow(texture);
            if (!texture) return null;
            texture.name = "SevenUI_" + plain + (shadow ? ShadowTextureMark : "");
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        // The plain icon's base layer with its accent layer over it, the accent's color multiplied by the tint (so a
        // dark edge stays dark). Made once per key; the layers are only read here.
        private static Texture2D Compose(string key, string hex, bool final)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color tint))
            {
                SevenUIPlugin.Log.LogError($"The object icon tint {hex} for {key} isn't a color");
                return null;
            }
            Texture2D lines = Decode(key + BaseLayer, false);
            Texture2D accent = Decode(key + AccentLayer, false);
            try
            {
                if (!lines || !accent) return null;
                if (lines.width != accent.width || lines.height != accent.height)
                {
                    SevenUIPlugin.Log.LogError($"The object icon {key}'s layers differ in size");
                    return null;
                }
                Color32[] under = lines.GetPixels32();
                Color32[] over = accent.GetPixels32();
                Color32 tint32 = tint;
                for (int i = 0; i < under.Length; i++)
                {
                    Color32 top = over[i];
                    if (top.a == 0) continue;
                    top.r = (byte)(top.r * tint32.r / byte.MaxValue);
                    top.g = (byte)(top.g * tint32.g / byte.MaxValue);
                    top.b = (byte)(top.b * tint32.b / byte.MaxValue);
                    under[i] = Over(top, under[i]);
                }
                Texture2D texture = new Texture2D(lines.width, lines.height, TextureFormat.RGBA32, true);
                texture.SetPixels32(under);
                texture.Apply(true, final);
                return texture;
            }
            finally
            {
                if (lines) UnityEngine.Object.Destroy(lines);
                if (accent) UnityEngine.Object.Destroy(accent);
            }
        }

        // The icon over its own shape in the shadow color, moved down and right. The icon art leaves a margin wider than
        // the offset, so the shadow stays inside the texture. Destroys the readable source.
        private static Texture2D AddShadow(Texture2D source)
        {
            if (!source) return null;
            try
            {
                int width = source.width;
                int height = source.height;
                int offset = Mathf.Max(1, Mathf.RoundToInt(width * ShadowOffsetShare));
                Color32[] icon = source.GetPixels32();
                Color32[] result = new Color32[icon.Length];
                for (int y = 0; y < height; y++)
                {
                    // Rows run bottom to top, so the shadow under a pixel comes from the row above it.
                    int fromY = y + offset;
                    for (int x = 0; x < width; x++)
                    {
                        int fromX = x - offset;
                        Color32 shadow = default;
                        if (fromX >= 0 && fromY < height)
                        {
                            shadow = ShadowColor;
                            shadow.a = (byte)(ShadowColor.a * icon[fromY * width + fromX].a / byte.MaxValue);
                        }
                        int i = y * width + x;
                        result[i] = icon[i].a == byte.MaxValue ? icon[i] : Over(icon[i], shadow);
                    }
                }
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
                texture.SetPixels32(result);
                texture.Apply(true, true);
                return texture;
            }
            finally
            {
                UnityEngine.Object.Destroy(source);
            }
        }

        // Straight-alpha "over" of one pixel on another.
        private static Color32 Over(Color32 top, Color32 bottom)
        {
            float topAlpha = top.a / 255f;
            float bottomAlpha = bottom.a / 255f * (1f - topAlpha);
            float alpha = topAlpha + bottomAlpha;
            if (alpha <= 0f) return default;
            return new Color32(
                (byte)Mathf.RoundToInt((top.r * topAlpha + bottom.r * bottomAlpha) / alpha),
                (byte)Mathf.RoundToInt((top.g * topAlpha + bottom.g * bottomAlpha) / alpha),
                (byte)Mathf.RoundToInt((top.b * topAlpha + bottom.b * bottomAlpha) / alpha),
                (byte)Mathf.RoundToInt(alpha * 255f));
        }

        // An embedded PNG; read-only on the GPU unless it is a layer to compose.
        private static Texture2D Decode(string name, bool final)
        {
            byte[] bytes = UiFactory.ReadResource(ResourcePrefix + name + ".png");
            if (bytes == null)
            {
                SevenUIPlugin.Log.LogError($"The object icon {name} is missing from the DLL");
                return null;
            }
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, final);
            if (!texture.LoadImage(bytes, final))
            {
                SevenUIPlugin.Log.LogError($"The object icon {name} couldn't be loaded");
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            return texture;
        }
    }
}
