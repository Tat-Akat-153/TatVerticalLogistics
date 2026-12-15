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
        public const string Version = "3.0.0";

        internal static new ModConfig Config;
        private static bool compatibilityWarned;
        private Harmony harmony;
        private DefaultBeltRouteMode lastEnabledMode = DefaultBeltRouteMode.AutoLong;

        private void Awake()
        {
            Log.Init(Logger);
            Config = new ModConfig();
            Config.Bind(base.Config);
            Log.Verbose = Config.VerboseLogging.Value;
            if (Config.AutomaticEnabled) lastEnabledMode = Config.DefaultMode.Value;

            Config.VerboseLogging.SettingChanged += OnVerboseLoggingChanged;
            Config.DefaultMode.SettingChanged += OnDefaultModeChanged;

            harmony = new Harmony(Guid);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo(Name + " " + Version +
                               " loaded. DefaultMode=" + Config.DefaultMode.Value +
                               ", LongBeltDistance=" + Config.LongBeltDistance.Value +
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

        private void Update()
        {
            try
            {
                if (Config == null) return;

                if (BeltRouteSession.HandleConfiguredCycleKey()) return;

                if (Config.ToggleKey.Value.IsDown())
                {
                    if (Config.AutomaticEnabled)
                    {
                        lastEnabledMode = Config.DefaultMode.Value;
                        Config.DefaultMode.Value = DefaultBeltRouteMode.Disabled;
                    }
                    else
                    {
                        Config.DefaultMode.Value = lastEnabledMode == DefaultBeltRouteMode.Disabled
                            ? DefaultBeltRouteMode.AutoLong
                            : lastEnabledMode;
                    }

                    bool enabled = Config.AutomaticEnabled;
                    string text = enabled
                        ? "自动传送带布线：" + Config.DefaultMode.Value + " / Automatic belt routing ON"
                        : "自动传送带布线：关闭 / Automatic belt routing OFF";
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

        private static void OnDefaultModeChanged(object sender, EventArgs e)
        {
            BeltRouteSession.ConfigurationChanged();
            Log.Info("Automatic belt routing default changed to " + Config.DefaultMode.Value + ".");
        }

        private void OnDestroy()
        {
            try
            {
                Config.VerboseLogging.SettingChanged -= OnVerboseLoggingChanged;
                Config.DefaultMode.SettingChanged -= OnDefaultModeChanged;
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
