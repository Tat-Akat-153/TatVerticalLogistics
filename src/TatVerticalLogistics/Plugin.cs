using System;
using BepInEx;
using HarmonyLib;

namespace TatVerticalLogistics
{
    [BepInPlugin(Guid, Name, Version)]
    internal sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "io.github.tat-akat-153.tatverticallogistics";
        public const string Name = "Tat Vertical Logistics";
        public const string Version = "3.1.0";

        internal static new ModConfig Config;
        private static bool compatibilityWarned;
        private Harmony harmony;

        private void Awake()
        {
            Log.Init(Logger);
            Config = new ModConfig();
            Config.Bind(base.Config);
            Log.Verbose = Config.VerboseLogging.Value;
            Config.VerboseLogging.SettingChanged += OnVerboseLoggingChanged;
            Config.RememberedMode.SettingChanged += OnRememberedModeChanged;

            harmony = new Harmony(Guid);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo(Name + " " + Version +
                               " loaded. RememberedMode=" + Config.RememberedMode.Value +
                               ", initial default=" + BeltRoutingPolicy.InitialRememberedMode +
                               ", tech=" + BeltRoutingPolicy.SlopeLimitTechId);
            }
            catch (Exception ex)
            {
                // Keep the game and the rest of BepInEx alive after a game update changes one
                // patched method. Failed patches are absent; no geometry replacement is installed
                // unless its native entry point matched.
                Logger.LogError("Some belt routing patches could not be applied. " +
                                "Vanilla belt construction remains available. " + ex);
            }
        }

        private static void OnVerboseLoggingChanged(object sender, EventArgs e)
        {
            Log.Verbose = Config.VerboseLogging.Value;
        }

        private static void OnRememberedModeChanged(object sender, EventArgs e)
        {
            BeltRouteSession.OnConfiguredModeChanged(Config.RememberedMode.Value);
        }

        private void OnDestroy()
        {
            try
            {
                Config.VerboseLogging.SettingChanged -= OnVerboseLoggingChanged;
                BeltRouteSession.ResetTool();
                harmony?.UnpatchSelf();
            }
            catch { /* Unity teardown. */ }
        }

        internal static void ReportCompatibility(string operation, Exception ex)
        {
            Log.Debug("Compatibility guard while trying to " + operation + ": " + ex);
            if (compatibilityWarned) return;
            compatibilityWarned = true;
            Log.Warning("This game version may have changed the belt build API. " +
                        "Vanilla routing was retained for the affected operation (" + operation +
                        "). Please update the mod or attach BepInEx/LogOutput.log to an issue.");
        }
    }
}
