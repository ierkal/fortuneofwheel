using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data.Wheels;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Data.Configs
{
    [CreateAssetMenu(menuName = "Game/Zone Progression", fileName = "ZoneProgression")]
    public sealed class ZoneProgressionSO : ScriptableObject
    {
        [Serializable]
        public sealed class OverrideEntry
        {
            [Tooltip("Tier wheel this rule selects.")]
            public WheelConfigSO Config;

            [Tooltip("Condition under which this rule fires.")]
            public TierTriggerType Trigger;

            [Tooltip("EveryN: interval (5 = every 5th zone). OnZoneEquals: the exact zone number. Ignored for OnRevived.")]
            public int TriggerParam;
        }

        [Tooltip("Rules tried in order (top-down). First match wins.")]
        [SerializeField] private OverrideEntry[] _overrides;

        [Tooltip("Catch-all wheel used when no override matches.")]
        [SerializeField] private WheelConfigSO _defaultConfig;

        [NonSerialized] private ZoneTierResolver _cachedResolver;
        private static readonly HashSet<int> EmptyRevived = new HashSet<int>();

        public IReadOnlyList<OverrideEntry> Overrides => _overrides;
        public WheelConfigSO DefaultConfig => _defaultConfig;
        public Wheel DefaultWheel => _defaultConfig != null ? _defaultConfig.CachedWheel : null;

        public IReadOnlyList<TierEntry> BuildOverrideEntries()
        {
            ValidateEntries();
            TierEntry[] result = new TierEntry[_overrides.Length];
            for (int i = 0; i < _overrides.Length; i++)
            {
                OverrideEntry e = _overrides[i];
                result[i] = new TierEntry(e.Config.CachedWheel, e.Trigger, e.TriggerParam);
            }
            return result;
        }

        public WheelConfigSO ResolveConfig(Wheel wheel)
        {
            if (wheel == null) return null;
            if (_defaultConfig != null && ReferenceEquals(_defaultConfig.CachedWheel, wheel))
            {
                return _defaultConfig;
            }
            if (_overrides == null) return null;
            for (int i = 0; i < _overrides.Length; i++)
            {
                OverrideEntry e = _overrides[i];
                if (e?.Config == null) continue;
                if (ReferenceEquals(e.Config.CachedWheel, wheel)) return e.Config;
            }
            return null;
        }

        public WheelConfigSO ResolveConfigForZone(int zone, ISet<int> revivedZones = null)
        {
            if (_cachedResolver == null)
            {
                _cachedResolver = new ZoneTierResolver(BuildOverrideEntries(), DefaultWheel);
            }
            Wheel w = _cachedResolver.Resolve(zone, revivedZones ?? EmptyRevived);
            return ResolveConfig(w);
        }

        public int CountZonesMatching(WheelConfigSO target, int fromZoneInclusive, int toZoneInclusive)
        {
            if (target == null) return 0;
            int count = 0;
            for (int z = fromZoneInclusive; z <= toZoneInclusive; z++)
            {
                if (ResolveConfigForZone(z) == target) count++;
            }
            return count;
        }

        public int? FindNextZoneMatching(WheelConfigSO target, int fromZoneExclusive, int maxLookahead = 10000)
        {
            if (target == null) return null;
            int end = fromZoneExclusive + maxLookahead;
            for (int z = fromZoneExclusive + 1; z <= end; z++)
            {
                if (ResolveConfigForZone(z) == target) return z;
            }
            return null;
        }

        public IReadOnlyList<WheelConfigSO> UniqueConfigs()
        {
            List<WheelConfigSO> result = new List<WheelConfigSO>();
            if (_defaultConfig != null) result.Add(_defaultConfig);
            if (_overrides != null)
            {
                for (int i = 0; i < _overrides.Length; i++)
                {
                    WheelConfigSO cfg = _overrides[i]?.Config;
                    if (cfg == null) continue;
                    if (!result.Contains(cfg)) result.Add(cfg);
                }
            }
            return result;
        }

        private void ValidateEntries()
        {
            if (_defaultConfig == null)
            {
                throw new InvalidOperationException(
                    $"ZoneProgressionSO '{name}' has no _defaultConfig assigned.");
            }
            if (_overrides == null) return;
            for (int i = 0; i < _overrides.Length; i++)
            {
                OverrideEntry e = _overrides[i];
                if (e == null)
                {
                    throw new InvalidOperationException(
                        $"ZoneProgressionSO '{name}' override [{i}] is null.");
                }
                if (e.Config == null)
                {
                    throw new InvalidOperationException(
                        $"ZoneProgressionSO '{name}' override [{i}] has no WheelConfigSO assigned.");
                }
            }
        }

        private void OnValidate()
        {
            _cachedResolver = null;
        }
    }
}