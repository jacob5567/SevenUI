using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using RiskOfOptions;
using RiskOfOptions.Options;
using UnityEngine;

namespace SevenUI
{
    // Every RiskOfOptions type is touched only inside NoInlining methods, so the mod loads fine without it.
    internal static class RiskOfOptionsCompat
    {
        public const string GUID = "com.rune580.riskofoptions";
        private const string IconResource = "SevenUI.icon.png";

        public static bool Enabled => Chainloader.PluginInfos.ContainsKey(GUID);

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Register(PluginConfig settings)
        {
            ModSettingsManager.SetModDescription(
                "A flat, translucent HUD in the Barlow font, with a new scoreboard, tooltips, item pickers and object icons.");
            Sprite icon = LoadIcon();
            if (icon)
            {
                ModSettingsManager.SetModIcon(icon);
            }

            ModSettingsManager.AddOption(new CheckBoxOption(settings.BarlowFont));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.MonospaceDamageNumbers));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.BarlowPingNames));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.BarlowCosts));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.FlatPanels));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.TightMargins));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ScoreboardBesideRunInfo));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.EquipmentDeck));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.RestyleItemPickers));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.CompactAllyCards));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.GroupAllyCards));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.LevelHud));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ScoreboardDetailPanel));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ScoreboardTabs));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ScoreboardAllies));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.RestylePauseMenu));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.RestyleTooltips));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.TimerHundredths));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ShowHealthRegen));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DrifterBagPanel));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DrifterBagIcons));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.PingIcons));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.RadarGameKinds));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.InspectIcons));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.GroundPingPin));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.EnemyPingReticle));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.EdgeArrows));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DeadAllyMark));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DroneUpgradeMark));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.OperatorQueue));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.IconRimShades));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.WorldItemOutlines));

            // The options menu groups these under a "Debug" header, named after their config section.
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DebugLogging));
            ModSettingsManager.AddOption(new KeyBindOption(settings.DumpKey));
        }

        // The Thunderstore icon, embedded in the DLL by the csproj.
        private static Sprite LoadIcon()
        {
            byte[] bytes = UiFactory.ReadResource(IconResource);
            if (bytes == null) return null;
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes)) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
