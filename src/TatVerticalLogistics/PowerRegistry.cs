using System;
using System.Collections.Generic;
using System.IO;

namespace TatVerticalLogistics
{
    [Serializable]
    public sealed class LoadSetting
    {
        public long Watts;
    }

    /// <summary>
    /// Save format is versioned and keyed by planet + entity. Entity IDs are not stable across
    /// factory rebuilds, so proto/powerCon validation occurs before a saved value is applied.
    /// </summary>
    public sealed class PowerRegistry
    {
        public const int SaveMagic = 0x54564C50; // TVLP
        public const int SaveVersion = 1;

        private readonly Dictionary<FactoryKey, long> values = new Dictionary<FactoryKey, long>();
        private readonly Dictionary<int, Dictionary<int, long>> pendingByPlanet = new Dictionary<int, Dictionary<int, long>>();
        private long defaultWatts = 1_000_000;
        private long maxWatts = PowerMath.DefaultMaxWatts;

        public int Count => values.Count;

        public void Configure(long defaultPower, long maximum)
        {
            defaultWatts = Math.Max(0, defaultPower);
            maxWatts = Math.Max(60, maximum);
        }

        public static FactoryKey MakeKey(int planetId, int entityId) => new FactoryKey(planetId, entityId);

        public long Get(int planetId, int entityId)
        {
            return values.TryGetValue(MakeKey(planetId, entityId), out long watts) ? watts : defaultWatts;
        }

        public bool TryGet(int planetId, int entityId, out long watts)
        {
            return values.TryGetValue(MakeKey(planetId, entityId), out watts);
        }

        public void Set(int planetId, int entityId, long watts)
        {
            watts = PowerMath.ClampWatts(watts, 0, maxWatts);
            values[MakeKey(planetId, entityId)] = watts;
        }

        public void Remove(int planetId, int entityId)
        {
            values.Remove(MakeKey(planetId, entityId));
        }

        public void Clear()
        {
            values.Clear();
            pendingByPlanet.Clear();
        }

        public void SetPending(int planetId, int entityId, long watts)
        {
            if (!pendingByPlanet.TryGetValue(planetId, out var map))
            {
                map = new Dictionary<int, long>();
                pendingByPlanet[planetId] = map;
            }
            map[entityId] = watts;
        }

        public bool TakePending(int planetId, int entityId, out long watts)
        {
            if (pendingByPlanet.TryGetValue(planetId, out var map) && map.TryGetValue(entityId, out watts))
            {
                map.Remove(entityId);
                if (map.Count == 0) pendingByPlanet.Remove(planetId);
                return true;
            }
            watts = 0;
            return false;
        }

        public void PrunePlanet(int planetId, Func<int, bool> alive)
        {
            var obsolete = new List<FactoryKey>();
            foreach (var pair in values)
            {
                if (pair.Key.PlanetId == planetId && !alive(pair.Key.EntityId)) obsolete.Add(pair.Key);
            }
            foreach (var key in obsolete) values.Remove(key);
        }

        public void Export(BinaryWriter w)
        {
            w.Write(SaveMagic);
            w.Write(SaveVersion);
            w.Write(values.Count);
            foreach (var pair in values)
            {
                w.Write(pair.Key.PlanetId);
                w.Write(pair.Key.EntityId);
                w.Write(pair.Value);
            }
        }

        public void Import(BinaryReader r)
        {
            values.Clear();
            int magic = r.ReadInt32();
            if (magic != SaveMagic) throw new InvalidDataException("Invalid TatVerticalLogistics power save header.");
            int version = r.ReadInt32();
            if (version != 1) throw new InvalidDataException("Unsupported TatVerticalLogistics save version " + version);
            int count = r.ReadInt32();
            if (count < 0 || count > 2_000_000) throw new InvalidDataException("Unreasonable power setting count: " + count);
            for (int i = 0; i < count; i++)
            {
                int planetId = r.ReadInt32();
                int entityId = r.ReadInt32();
                long watts = r.ReadInt64();
                if (planetId <= 0 || entityId <= 0 || watts < 0 || watts > PowerMath.HardMaxWatts) continue;
                values[MakeKey(planetId, entityId)] = PowerMath.ClampWatts(watts, 0, maxWatts);
            }
        }

        public void ImportLegacyOrEmpty()
        {
            values.Clear();
            pendingByPlanet.Clear();
        }
    }

    public readonly struct FactoryKey : IEquatable<FactoryKey>
    {
        public readonly int PlanetId;
        public readonly int EntityId;

        public FactoryKey(int planetId, int entityId)
        {
            PlanetId = planetId;
            EntityId = entityId;
        }

        public bool Equals(FactoryKey other) => PlanetId == other.PlanetId && EntityId == other.EntityId;
        public override bool Equals(object obj) => obj is FactoryKey other && Equals(other);
        public override int GetHashCode() => unchecked(PlanetId * 397 ^ EntityId);
    }
}
