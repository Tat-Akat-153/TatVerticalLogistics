using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TatVerticalLogistics.Machine
{
    /// <summary>
    /// Applies target demand to the native consumer pool. No production component is added,
    /// and no assembler/lab/storage flags are enabled on the custom PrefabDesc.
    /// </summary>
    public static class LoadBankController
    {

        public static bool IsLoad(PlanetFactory factory, int entityId)
        {
            if (factory == null || entityId <= 0 || factory.entityPool == null || entityId >= factory.entityPool.Length) return false;
            EntityData e = factory.entityPool[entityId];
            return e.id == entityId && ContentRegistry.RuntimeItemId > 0 && e.protoId == ContentRegistry.RuntimeItemId;
        }

        public static bool IsConsumer(PlanetFactory factory, int pcId, out int entityId)
        {
            entityId = 0;
            if (factory == null || factory.powerSystem == null || pcId <= 0 ||
                factory.powerSystem.consumerPool == null || pcId >= factory.powerSystem.consumerPool.Length) return false;
            var c = factory.powerSystem.consumerPool[pcId];
            entityId = c.entityId;
            return IsLoad(factory, entityId) && factory.entityPool[entityId].powerConId == pcId;
        }

        public static long TargetWatts(PlanetFactory factory, int entityId)
        {
            if (factory == null || factory.planet == null) return Plugin.Config.NormalizeDefault();
            int planetId = factory.planet.id;
            if (Plugin.Power.TryGet(planetId, entityId, out long saved)) return saved;
            if (Plugin.Power.TakePending(planetId, entityId, out long pending))
            {
                Plugin.Power.Set(planetId, entityId, pending);
                return pending;
            }
            long watts = Plugin.Config.NormalizeDefault();
            Plugin.Power.Set(planetId, entityId, watts);
            return watts;
        }

        public static void Apply(PlanetFactory factory, int entityId)
        {
            if (!IsLoad(factory, entityId)) return;
            int pcId = factory.entityPool[entityId].powerConId;
            if (pcId <= 0 || factory.powerSystem == null || pcId >= factory.powerSystem.consumerPool.Length) return;
            ref PowerConsumerComponent consumer = ref factory.powerSystem.consumerPool[pcId];
            long watts = TargetWatts(factory, entityId);
            long jpt = PowerMath.WattsToJoulesPerTick(watts);

            // Keep work and idle identical. The load is intentionally constant whenever it exists,
            // including an empty assembler would normally have an idle state.
            consumer.workEnergyPerTick = jpt;
            consumer.idleEnergyPerTick = jpt;
            consumer.SetRequiredEnergy(true, 1000);
            if (jpt == 0) consumer.requiredEnergy = 0;
            else if (consumer.requiredEnergy < jpt && consumer.requiredEnergy <= 0) consumer.requiredEnergy = jpt;
        }

        public static void ApplyConsumer(PowerSystem system, int pcId)
        {
            if (system == null || system.factory == null) return;
            Apply(system.factory, system.consumerPool[pcId].entityId);
        }

        private static readonly Dictionary<int, int> lastEntityCounts = new Dictionary<int, int>();
        private static readonly Dictionary<int, List<int>> loadEntitiesByPlanet = new Dictionary<int, List<int>>();

        private static List<int> GetLoadEntities(PlanetFactory factory, bool rebuild)
        {
            int planetId = factory.planet?.id ?? factory.GetHashCode();
            if (!loadEntitiesByPlanet.TryGetValue(planetId, out var ids))
            {
                ids = new List<int>();
                loadEntitiesByPlanet[planetId] = ids;
                rebuild = true;
            }
            if (rebuild)
            {
                ids.Clear();
                for (int entityId = 1; entityId < factory.entityPool.Length; entityId++)
                    if (IsLoad(factory, entityId)) ids.Add(entityId);
                lastEntityCounts[planetId] = factory.entityCursor;
            }
            return ids;
        }

        public static void ApplyAll(PlanetFactory factory)
        {
            if (factory == null || factory.powerSystem == null || factory.entityPool == null) return;
            int planetId = factory.planet?.id ?? factory.GetHashCode();
            lastEntityCounts.TryGetValue(planetId, out int lastCount);
            bool rebuild = lastCount != factory.entityCursor;
            var ids = GetLoadEntities(factory, rebuild);
            foreach (int entityId in ids)
            {
                if (!IsLoad(factory, entityId)) continue;
                EnsureConsumer(factory, entityId);
                Apply(factory, entityId);
            }
        }

        public static void ApplyTickConsumers(PowerSystem system)
        {
            var factory = system?.factory;
            if (factory == null || factory.entityPool == null) return;
            int planetId = factory.planet?.id ?? factory.GetHashCode();
            lastEntityCounts.TryGetValue(planetId, out int lastCount);
            var ids = GetLoadEntities(factory, lastCount != factory.entityCursor);
            foreach (int entityId in ids)
            {
                if (!IsLoad(factory, entityId)) continue;
                int pcId = factory.entityPool[entityId].powerConId;
                if (pcId > 0 && pcId < system.consumerPool.Length) Apply(factory, entityId);
            }
        }

        public static void EnsureConsumer(PlanetFactory factory, int entityId)
        {
            if (!IsLoad(factory, entityId) || factory.powerSystem == null) return;
            ref EntityData entity = ref factory.entityPool[entityId];
            if (entity.powerConId > 0) return;
            long jpt = PowerMath.WattsToJoulesPerTick(TargetWatts(factory, entityId));
            int pcId = factory.powerSystem.NewConsumerComponent(entityId, jpt, jpt);
            entity.powerConId = pcId;
            Log.Info("Registered missing power consumer for load bank entity " + entityId + " pc=" + pcId);
        }

        public static void OnEntityCreated(PlanetFactory factory, int entityId)
        {
            if (!IsLoad(factory, entityId)) return;
            try
            {
                int planetId = factory.planet != null ? factory.planet.id : 0;
                if (Plugin.Power.TakePending(planetId, entityId, out long watts)) Plugin.Power.Set(planetId, entityId, watts);
                EnsureConsumer(factory, entityId);
                Apply(factory, entityId);
                Plugin.UI?.OpenForEntity(factory, entityId, true);
            }
            catch (Exception ex)
            {
                Log.Warning("Load initialization failed for entity " + entityId + ": " + ex.Message);
            }
        }

        public static void ResetFactoryCache()
        {
            lastEntityCounts.Clear();
            loadEntitiesByPlanet.Clear();
        }

        public static void OnEntityRemoved(PlanetFactory factory, int entityId)
        {
            if (factory == null || factory.planet == null) return;
            // The entity is still valid during the pre-remove callback. Avoid deleting settings for
            // an upgrade/replacement: preserve by proto and entity ID only when it is our load.
            if (IsLoad(factory, entityId)) Plugin.Power.Remove(factory.planet.id, entityId);
        }

        public static float SupplyRatio(PlanetFactory factory, int entityId, out long required, out float networkRatio)
        {
            required = 0;
            networkRatio = 0;
            if (!IsLoad(factory, entityId)) return 0;
            int pcId = factory.entityPool[entityId].powerConId;
            if (pcId <= 0 || factory.powerSystem == null || pcId >= factory.powerSystem.consumerPool.Length) return 0;
            var ps = factory.powerSystem;
            var c = ps.consumerPool[pcId];
            required = c.requiredEnergy;
            int network = c.networkId;
            if (network > 0 && network < ps.networkServes.Length) networkRatio = ps.networkServes[network];
            return Mathf.Clamp01(networkRatio);
        }

        public static long ActualWatts(long requiredJpt, float ratio)
        {
            return PowerMath.JoulesPerTickToWatts((long)(requiredJpt * Mathf.Clamp01(ratio)));
        }
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.NewConsumerComponent))]
    internal static class PowerSystemNewConsumerPatch
    {
        private static void Postfix(PowerSystem __instance, int __result)
        {
            try
            {
                if (__result > 0 && __instance.factory != null &&
                    LoadBankController.IsConsumer(__instance.factory, __result, out int entityId))
                {
                    LoadBankController.Apply(__instance.factory, entityId);
                }
            }
            catch (Exception ex) { Log.Debug("NewConsumer sync skipped: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.GameTick))]
    internal static class PowerSystemTickPatch
    {
        private static void Prefix(PowerSystem __instance)
        {
            if (!Plugin.ContentReady || __instance?.factory == null) return;
            try
            {
                LoadBankController.ApplyTickConsumers(__instance);
            }
            catch (Exception ex) { Log.Debug("Power tick sync failed: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.CreateEntityLogicComponents))]
    internal static class FactoryCreateLogicPatch
    {
        private static void Postfix(PlanetFactory __instance, int entityId)
        {
            LoadBankController.OnEntityCreated(__instance, entityId);
        }
    }

    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemoveEntityWithComponents))]
    internal static class FactoryRemoveEntityPatch
    {
        private static void Prefix(PlanetFactory __instance, int id)
        {
            try { LoadBankController.OnEntityRemoved(__instance, id); }
            catch (Exception ex) { Log.Debug("Remove power setting failed: " + ex.Message); }
        }
    }
}
