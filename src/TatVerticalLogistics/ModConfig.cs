using BepInEx.Configuration;
using UnityEngine;

namespace TatVerticalLogistics
{
    public sealed class ModConfig
    {
        public ConfigEntry<bool> VerticalFirst;
        public ConfigEntry<float> HeightThreshold;
        public ConfigEntry<KeyboardShortcut> ToggleKey;
        public ConfigEntry<bool> VerboseLogging;

        public void Bind(ConfigFile config)
        {
            VerticalFirst = config.Bind("General", "VerticalFirstByDefault", true,
                "After Super Magnetic Field Generator unlocks unrestricted belt slopes, use the game's vertical-first routing by default for height-changing belt drags.");

            HeightThreshold = config.Bind("General", "MinimumHeightDifference", 0.35f,
                new ConfigDescription(
                    "Minimum endpoint height difference in metres before vertical-first routing is requested. Flat and ordinary same-height connections are untouched.",
                    new AcceptableValueRange<float>(0.05f, 20f)));

            ToggleKey = config.Bind("Controls", "ToggleVerticalFirst",
                new KeyboardShortcut(KeyCode.V, KeyCode.LeftControl, KeyCode.LeftAlt),
                "Toggle the automatic default for subsequent belt previews. Default: Ctrl+LeftAlt+V. Tab still switches the current drag between vertical-first and the previous ramp style.");

            VerboseLogging = config.Bind("Diagnostics", "VerboseLogging", false,
                "Write detailed patch/routing diagnostics to BepInEx/LogOutput.log. Useful for compatibility reports.");
        }
    }
}
