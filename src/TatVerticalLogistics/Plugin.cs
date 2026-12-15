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
        public const string Version = "2.0.0";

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
            Config.VerticalFirst.SettingChanged += OnVerticalFirstChanged;

            harmony = new Harmony(Guid);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo(Name + " " + Version +
                               " loaded. Vertical-first=" + Config.VerticalFirst.Value +
                               ", tech=" + BeltRoutingPolicy.SlopeLimitTechId);
            }
            catch (Exception ex)
            {
                // Keep the game and the rest of BepInEx alive even after a game update changes
                // one patched method. Failed patches are simply absent; no path replacement is
                // installed unless its native entry point matched.
                Logger.LogError("Some vertical-first belt patches could not be applied. " +
                                "Vanilla belt construction remains available. " + ex);
            }
        }

        private void Update()
        {
            try
            {
                if (Config.ToggleKey.Value.IsDown())
                {
                    Config.VerticalFirst.Value = !Config.VerticalFirst.Value;
                    string text = Config.VerticalFirst.Value
                        ? "垂直优先：开启 / Vertical-first belts: ON"
                        : "垂直优先：关闭 / Vertical-first belts: OFF";
                    Logger.LogInfo(text);
                    try { UIRealtimeTip.Popup(text, true, 0); }
                    catch { /* The log entry is the fallback notification. */ }
                }
            }
            catch (Exception ex)
            {
                Log.Debug("Hotkey update: " + ex.Message);
            }
        }

        private static void OnVerboseLoggingChanged(object sender, EventArgs e)
        {
            Log.Verbose = Config.VerboseLogging.Value;
        }

        private static void OnVerticalFirstChanged(object sender, EventArgs e)
        {
            BeltRouteSession.FeatureToggled(Config.VerticalFirst.Value);
            Log.Info("Vertical-first routing default " + (Config.VerticalFirst.Value ? "enabled." : "disabled."));
        }

        private void OnDestroy()
        {
            try
            {
                Config.VerboseLogging.SettingChanged -= OnVerboseLoggingChanged;
                Config.VerticalFirst.SettingChanged -= OnVerticalFirstChanged;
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
