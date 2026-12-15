using System;
using System.IO;
using BepInEx.Configuration;
using Xunit;

namespace TatVerticalLogistics.Tests
{
    public class ConfigPersistenceTests
    {
        [Fact]
        public void RememberedModeSurvivesConfigReloadAndLegacyKeysAreInert()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "tat-vertical-config-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "BepInEx.cfg");

            try
            {
                File.WriteAllText(path,
                    "[General]\n" +
                    "DefaultMode = AutoLong\n" +
                    "LongBeltDistance = 24\n" +
                    "MinimumHeightDifference = 0.35\n" +
                    "VerticalFirstByDefault = true\n\n" +
                    "[Controls]\n" +
                    "ToggleAutomaticRouting = Ctrl + LeftAlt + V\n" +
                    "ToggleVerticalFirst = Ctrl + LeftAlt + V\n" +
                    "CycleRouteMode = Tab\n");

                var first = new ModConfig();
                first.Bind(new ConfigFile(path, false));
                Assert.Equal(BeltRouteMode.Ramp, first.RememberedMode.Value);

                foreach (var mode in new[]
                {
                    BeltRouteMode.VerticalThenHorizontal,
                    BeltRouteMode.HorizontalThenVertical,
                    BeltRouteMode.Ramp
                })
                {
                    first.RememberedMode.Value = mode;

                    // A new ConfigFile/ModConfig pair simulates reopening the game and reading
                    // the saved value from disk rather than reusing in-memory state.
                    var reloaded = new ModConfig();
                    reloaded.Bind(new ConfigFile(path, false));
                    Assert.Equal(mode, reloaded.RememberedMode.Value);
                    first = reloaded;
                }
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch (IOException) { /* Temp cleanup is best-effort. */ }
                catch (UnauthorizedAccessException) { /* Temp cleanup is best-effort. */ }
            }
        }
    }
}
