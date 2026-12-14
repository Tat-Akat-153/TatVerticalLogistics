using HarmonyLib;

namespace TatVerticalLogistics.Machine
{
    /// <summary>
    /// Uses the vanilla BuildingParameters int[] channel. The first two ints are a magic marker
    /// and protocol version; the third is the watt value split into high/low ints.
    /// </summary>
    internal static class LoadBankClipboard
    {
        public const int ParamMagic = 0x54564C42; // TVLB - unchecked constant is intentional
        public const int ParamVersion = 1;
        public const int ParamCount = 4;

        public static int[] Encode(long watts)
        {
            unchecked
            {
                return new[] { ParamMagic, ParamVersion, (int)(watts >> 32), (int)(watts & 0xFFFFFFFFL) };
            }
        }

        public static bool TryDecode(int[] parameters, out long watts)
        {
            watts = 0;
            if (parameters == null || parameters.Length < ParamCount) return false;
            if (parameters[0] != ParamMagic || parameters[1] != ParamVersion) return false;
            unchecked
            {
                watts = ((long)parameters[2] << 32) | (uint)parameters[3];
            }
            return watts >= 0 && watts <= PowerMath.HardMaxWatts;
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.CopyFromFactoryObject))]
    internal static class LoadBankCopyPatch
    {
        private static void Postfix(ref BuildingParameters __instance, int objectId, PlanetFactory factory, bool __result)
        {
            if (!__result || !LoadBankController.IsLoad(factory, objectId)) return;
            __instance.parameters = LoadBankClipboard.Encode(LoadBankController.TargetWatts(factory, objectId));
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.PasteToFactoryObject))]
    internal static class LoadBankPastePatch
    {
        private static void Prefix(ref BuildingParameters __instance, int objectId, PlanetFactory factory)
        {
            if (!LoadBankController.IsLoad(factory, objectId)) return;
            if (LoadBankClipboard.TryDecode(__instance.parameters, out long watts))
            {
                Plugin.Power.Set(factory.planet.id, objectId, watts);
                LoadBankController.Apply(factory, objectId);
            }
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.ToParamsArray))]
    internal static class LoadBankToParamsPatch
    {
        private static void Postfix(ref BuildingParameters __instance, ref int[] _parameters, ref int _paramCount)
        {
            if (!LoadBankClipboard.TryDecode(__instance.parameters, out long watts)) return;
            var data = LoadBankClipboard.Encode(watts);
            if (_parameters == null || _parameters.Length < data.Length) _parameters = new int[data.Length];
            System.Array.Copy(data, _parameters, data.Length);
            _paramCount = data.Length;
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.FromParamsArray))]
    internal static class LoadBankFromParamsPatch
    {
        private static void Postfix(ref BuildingParameters __instance, int[] _parameters)
        {
            if (LoadBankClipboard.TryDecode(_parameters, out long watts))
                __instance.parameters = LoadBankClipboard.Encode(watts);
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.CopyFromBuildPreview))]
    internal static class LoadBankCopyPreviewPatch
    {
        private static void Postfix(ref BuildingParameters __instance, BuildPreview bp)
        {
            if (bp?.desc == null || ContentRegistry.RuntimeItemId <= 0 || bp.item == null) return;
            if (bp.item.ID != ContentRegistry.RuntimeItemId) return;
            if (LoadBankClipboard.TryDecode(bp.parameters, out long watts))
                __instance.parameters = LoadBankClipboard.Encode(watts);
        }
    }

    [HarmonyPatch(typeof(BuildingParameters), nameof(BuildingParameters.ApplyPrebuildParametersToEntity))]
    internal static class LoadBankPrebuildPatch
    {
        private static void Postfix(int entityId, int[] parameters, PlanetFactory factory)
        {
            if (!LoadBankController.IsLoad(factory, entityId)) return;
            if (LoadBankClipboard.TryDecode(parameters, out long watts))
            {
                Plugin.Power.Set(factory.planet.id, entityId, watts);
                LoadBankController.Apply(factory, entityId);
            }
        }
    }
}
