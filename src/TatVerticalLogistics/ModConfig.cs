using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace TatVerticalLogistics
{
    public sealed class ModConfig
    {
        private const string LegacyModeKey = "General|VerticalFirstByDefault";
        private const string LegacyToggleKey = "Controls|ToggleVerticalFirst";
        private const string NewModeKey = "General|DefaultMode";
        private const string NewToggleKey = "Controls|ToggleAutomaticRouting";

        public ConfigEntry<DefaultBeltRouteMode> DefaultMode;
        public ConfigEntry<float> LongBeltDistance;
        public ConfigEntry<float> HeightThreshold;
        public ConfigEntry<KeyboardShortcut> ToggleKey;
        public ConfigEntry<KeyboardShortcut> CycleModeKey;
        public ConfigEntry<bool> VerboseLogging;

        public void Bind(ConfigFile config)
        {
            var existingKeys = ReadExistingKeys(config.ConfigFilePath);

            // Bind legacy entries first so BepInEx parses their persisted values. They are removed
            // after the replacement entries have been created and loaded.
            ConfigEntry<bool> legacyMode = null;
            ConfigEntry<KeyboardShortcut> legacyToggle = null;
            if (existingKeys.Contains(LegacyModeKey))
            {
                legacyMode = config.Bind("General", "VerticalFirstByDefault", true,
                    "Legacy v2 setting; migrated to DefaultMode and removed.");
            }
            if (existingKeys.Contains(LegacyToggleKey))
            {
                legacyToggle = config.Bind("Controls", "ToggleVerticalFirst",
                    new KeyboardShortcut(KeyCode.V, KeyCode.LeftControl, KeyCode.LeftAlt),
                    "Legacy v2 shortcut; migrated to ToggleAutomaticRouting and removed.");
            }

            var initialMode = DefaultBeltRouteMode.AutoLong;
            if (!existingKeys.Contains(NewModeKey) && legacyMode != null)
            {
                // true meant automatic vertical control, not a request to pin every drag to
                // vertical-first. AutoLong is its improved v3 equivalent.
                initialMode = legacyMode.Value
                    ? DefaultBeltRouteMode.AutoLong
                    : DefaultBeltRouteMode.Disabled;
            }

            var initialToggle = legacyToggle != null
                ? legacyToggle.Value
                : new KeyboardShortcut(KeyCode.V, KeyCode.LeftControl, KeyCode.LeftAlt);

            DefaultMode = config.Bind("General", "DefaultMode", initialMode,
                new ConfigDescription(
                    "Routing applied automatically to a new height-changing belt drag after the slope-limit unlock. " +
                    "AutoLong = vertical-first while a route is short, switching permanently to horizontal-first once " +
                    "the current route reaches LongBeltDistance. VerticalThenHorizontal = rise/fall near the start, " +
                    "then run at target height. HorizontalThenVertical = run at starting height, then rise/fall near " +
                    "the end. Ramp = ordinary slope. Disabled = do not take automatic control; manual cycling still works."));

            LongBeltDistance = config.Bind("General", "LongBeltDistance",
                BeltRoutingPolicy.DefaultLongDistanceThreshold,
                new ConfigDescription(
                    "Estimated current belt-route length in metres at which AutoLong switches to horizontal-first. " +
                    "Intermediate path points are included when available; otherwise direct endpoint surface distance " +
                    "is used. Ignored by fixed default modes.",
                    new AcceptableValueRange<float>(
                        BeltRoutingPolicy.MinimumLongDistanceThreshold,
                        BeltRoutingPolicy.MaximumLongDistanceThreshold)));

            HeightThreshold = config.Bind("General", "MinimumHeightDifference", 0.35f,
                new ConfigDescription(
                    "Minimum endpoint height difference in metres before automatic routing is applied. " +
                    "Flat and same-height connections are untouched. Manual Tab selection remains available, " +
                    "but all native slope, port and connection checks still apply.",
                    new AcceptableValueRange<float>(0.05f, 20f)));

            ToggleKey = config.Bind("Controls", "ToggleAutomaticRouting", initialToggle,
                "Toggle automatic routing between the configured DefaultMode and Disabled for subsequent belt previews. " +
                "Default: Ctrl+LeftAlt+V. This does not change the current drag.");

            CycleModeKey = config.Bind("Controls", "CycleRouteMode",
                new KeyboardShortcut(KeyCode.Tab),
                "Cycle the current belt drag through Ramp, Vertical then horizontal, and Horizontal then vertical. " +
                "Default: Tab. With Tab, the game's two-state vertical toggle is replaced by this three-state cycle. " +
                "With another key, that key cycles all three modes and native Tab remains a manual vertical/ramp takeover.");

            VerboseLogging = config.Bind("Diagnostics", "VerboseLogging", false,
                "Write detailed patch/routing diagnostics to BepInEx/LogOutput.log. Useful for compatibility reports.");

            bool removedLegacy = false;
            if (legacyMode != null)
            {
                removedLegacy |= config.Remove(legacyMode.Definition);
            }
            if (legacyToggle != null)
            {
                removedLegacy |= config.Remove(legacyToggle.Definition);
            }
            if (removedLegacy) config.Save();
        }

        private static HashSet<string> ReadExistingKeys(string path)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return keys;
                string section = string.Empty;
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }

                    int equals = line.IndexOf('=');
                    if (equals <= 0 || section.Length == 0) continue;
                    string key = line.Substring(0, equals).Trim();
                    if (key.Length > 0) keys.Add(section + "|" + key);
                }
            }
            catch
            {
                // A locked/malformed config must not prevent game startup. BepInEx's binder
                // still reports parsing failures for entries it can read.
            }
            return keys;
        }

        internal bool AutomaticEnabled =>
            DefaultMode != null && BeltRoutingPolicy.IsAutomaticEnabled(DefaultMode.Value);
    }
}
