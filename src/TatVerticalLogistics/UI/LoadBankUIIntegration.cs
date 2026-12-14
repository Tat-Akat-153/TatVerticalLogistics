using HarmonyLib;

namespace TatVerticalLogistics.UI
{
    [HarmonyPatch(typeof(UIGame), "OnPlayerInspecteeChange")]
    internal static class LoadBankInspectPatch
    {
        private static void Postfix(UIGame __instance, EObjectType objType, int objId)
        {
            if (!ContentRegistry.Ready || objType != EObjectType.Entity || objId <= 0) return;
            try
            {
                var factory = GameMain.mainPlayer != null ? GameMain.mainPlayer.factory : null;
                if (factory == null && GameMain.data != null) factory = GameMain.data.localLoadedPlanetFactory;
                if (factory != null && Machine.LoadBankController.IsLoad(factory, objId))
                {
                    if (Plugin.UI == null) Plugin.UI = new LoadBankWindow();
                    Plugin.UI.OpenForEntity(factory, objId, false);
                }
                else Plugin.UI?.Close();
            }
            catch (System.Exception ex) { Log.Debug("Inspection UI skipped: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(UIEntityBriefInfo), nameof(UIEntityBriefInfo.SetInfo))]
    internal static class LoadBankBriefInfoPatch
    {
        private static void Postfix(UIEntityBriefInfo __instance, PlanetFactory _factory, int _entityId)
        {
            if (!Plugin.Config.ShowCompactStatus.Value || !Machine.LoadBankController.IsLoad(_factory, _entityId)) return;
            // The native brief continues to show real requiredEnergy. We only append a clear target
            // and avoid modifying the shared PrefabDesc or replacing the power calculation.
            if (__instance.powerText != null)
            {
                long watts = Machine.LoadBankController.TargetWatts(_factory, _entityId);
                __instance.powerText.text += "\n目标 / Target: " + PowerMath.FormatWatts(watts);
            }
        }
    }
}
