using BepInEx.Configuration;

namespace TatVerticalLogistics
{
    public sealed class ModConfig
    {
        public ConfigEntry<BeltRouteMode> RememberedMode;
        public ConfigEntry<bool> VerboseLogging;

        public void Bind(ConfigFile config)
        {
            // Legacy v2/v3.0 automatic-mode keys may remain in the TOML file as orphaned values.
            // They are deliberately not bound or read: RememberedMode is the sole authoritative
            // route selection and its initial value is Ramp.
            RememberedMode = config.Bind("General", "RememberedMode",
                BeltRoutingPolicy.InitialRememberedMode,
                new ConfigDescription(
                    "The route used for every new belt drag. Tab during a drag cycles Ramp, " +
                    "VerticalThenHorizontal and HorizontalThenVertical and immediately saves " +
                    "the selected mode here. The initial default is Ramp. Direct edits apply " +
                    "to the next drag, not the drag currently being previewed. Allowed values: " +
                    "Ramp, VerticalThenHorizontal, HorizontalThenVertical. Invalid values fall " +
                    "back to Ramp."));

            VerboseLogging = config.Bind("Diagnostics", "VerboseLogging", false,
                "Write detailed routing and compatibility diagnostics to BepInEx/LogOutput.log.");
        }
    }
}
