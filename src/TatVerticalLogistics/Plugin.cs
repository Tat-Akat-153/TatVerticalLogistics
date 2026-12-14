using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using CommonAPI;
using CommonAPI.Systems;
using CommonAPI.Systems.ModLocalization;
using crecheng.DSPModSave;
using HarmonyLib;
using TatVerticalLogistics.Machine;
using TatVerticalLogistics.Patches;
using TatVerticalLogistics.UI;
using UnityEngine;
using xiaoye97;

namespace TatVerticalLogistics
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("dsp.common-api.CommonAPI", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("me.xiaoye97.plugin.Dyson.LDBTool", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("crecheng.DSPModSave", BepInDependency.DependencyFlags.SoftDependency)]
    [CommonAPISubmoduleDependency(nameof(ProtoRegistry), nameof(LocalizationModule))]
    public sealed class Plugin : BaseUnityPlugin, IModCanSave
    {
        public const string Guid = "io.github.tat-akat-153.tatverticallogistics";
        public const string Name = "Tat Vertical Logistics";
        public const string Version = "1.0.0";

        internal static Plugin Instance;
        internal new static ModConfig Config;
        internal static PowerRegistry Power;
        internal static LoadBankWindow UI;
        internal static Harmony Harmony;
        internal static bool ContentReady;

        private float slowTickTimer;
        private bool postLoadApplied;

        private void Awake()
        {
            Instance = this;
            Log.Init(Logger);
            Config = new ModConfig();
            Config.Bind(base.Config);
            Log.Verbose = Config.VerboseLogging.Value;
            Power = new PowerRegistry();
            Power.Configure(Config.NormalizeDefault(), Config.MaxPowerWatts.Value);
            Config.MaxPowerWatts.SettingChanged += (_, __) =>
            {
                Power.Configure(Config.NormalizeDefault(), Config.MaxPowerWatts.Value);
                if (GameMain.data?.factories != null)
                    foreach (var factory in GameMain.data.factories)
                        if (factory != null) LoadBankController.ApplyAll(factory);
            };
            Config.DefaultPowerWatts.SettingChanged += (_, __) => Power.Configure(Config.NormalizeDefault(), Config.MaxPowerWatts.Value);

            try
            {
                LoadBankAppearance.Generate();
                LDBTool.PreAddDataAction += OnPreAddData;
                LDBTool.PostAddDataAction += OnPostAddData;
                ProtoRegistry.onLoadingFinished += OnProtoRegistryFinished;
                Harmony = new Harmony(Guid);
                Harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo(Name + " " + Version + " initialized. Vertical-first=" + Config.VerticalFirst.Value);
            }
            catch (Exception ex)
            {
                Logger.LogError("Initialization continued in safe mode; some patches may be disabled: " + ex);
            }
        }

        private void OnPreAddData()
        {
            try
            {
                using (ProtoRegistry.StartModLoad(Guid))
                {
                    ContentRegistry.Register();
                }
            }
            catch (Exception ex) { Logger.LogError("Content pre-load failed: " + ex); }
        }

        private void OnPostAddData()
        {
            try { ContentRegistry.FinishLoading(); }
            catch (Exception ex) { Logger.LogError("Content post-load failed: " + ex); }
        }

        private void OnProtoRegistryFinished()
        {
            try { ContentRegistry.FinishLoading(); }
            catch (Exception ex) { Logger.LogWarning("ProtoRegistry finalize: " + ex.Message); }
        }

        private void Update()
        {
            try
            {
                if (Config.ToggleKey.Value.IsDown())
                {
                    Config.VerticalFirst.Value = !Config.VerticalFirst.Value;
                    Logger.LogInfo("Vertical-first routing " + (Config.VerticalFirst.Value ? "enabled" : "disabled") + ".");
                    ShowToast(Config.VerticalFirst.Value ? "垂直优先：开启 / Vertical-first: ON" : "垂直优先：关闭 / Vertical-first: OFF");
                }

                slowTickTimer += Time.unscaledDeltaTime;
                if (slowTickTimer >= 0.5f)
                {
                    slowTickTimer = 0;
                    if (ContentReady && GameMain.data != null && GameMain.data.factories != null)
                    {
                        foreach (var factory in GameMain.data.factories)
                        {
                            if (factory == null) continue;
                            LoadBankController.ApplyAll(factory);
                            LoadBankAppearance.Animate(factory);
                        }
                        if (!postLoadApplied)
                        {
                            postLoadApplied = true;
                            Logger.LogInfo("Load bank settings synchronized after world load; saved entries=" + Power.Count);
                        }
                    }
                }
                UI?.UnityUpdate();
            }
            catch (Exception ex)
            {
                Log.Debug("Update guard: " + ex.Message);
            }
        }

        public static void ShowToast(string text)
        {
            try
            {
                if (GameMain.mainPlayer != null && GameMain.mainPlayer.controller != null &&
                    GameMain.mainPlayer.controller.actionBuild != null &&
                    GameMain.mainPlayer.controller.actionBuild.model != null)
                {
                    GameMain.mainPlayer.controller.actionBuild.model.cursorText = text;
                }
            }
            catch { /* Toast is optional. */ }
        }

        public void Export(BinaryWriter w)
        {
            try { Power.Export(w); }
            catch (Exception ex) { Logger.LogError("Failed to export load-bank settings: " + ex); }
        }

        public void Import(BinaryReader r)
        {
            try
            {
                Power.Import(r);
                postLoadApplied = false;
                Logger.LogInfo("Imported " + Power.Count + " load-bank power settings.");
            }
            catch (EndOfStreamException)
            {
                Power.ImportLegacyOrEmpty();
                Logger.LogWarning("No previous load-bank save data; using defaults.");
            }
            catch (Exception ex)
            {
                Power.ImportLegacyOrEmpty();
                Logger.LogError("Failed to import load-bank settings; defaults will be used: " + ex);
            }
        }

        public void IntoOtherSave()
        {
            Power.Clear();
            LoadBankController.ResetFactoryCache();
            postLoadApplied = false;
            UI?.Close();
        }

        private void OnDestroy()
        {
            try
            {
                LDBTool.PreAddDataAction -= OnPreAddData;
                LDBTool.PostAddDataAction -= OnPostAddData;
                ProtoRegistry.onLoadingFinished -= OnProtoRegistryFinished;
                Harmony?.UnpatchSelf();
                UI?.DestroyWindow();
            }
            catch { /* Unity teardown. */ }
        }
    }
}
