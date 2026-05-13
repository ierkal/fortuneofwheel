using System;
using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Domain.Zones
{
    public sealed class ZoneTierResolver : IZoneTierResolver
    {
        private readonly TierEntry[] _overrides;
        private readonly Wheel _defaultWheel;

        public ZoneTierResolver(IReadOnlyList<TierEntry> overrides, Wheel defaultWheel)
        {
            if (overrides == null)
            {
                throw new ArgumentNullException(nameof(overrides));
            }
            if (defaultWheel == null)
            {
                throw new ArgumentNullException(nameof(defaultWheel));
            }

            _overrides = new TierEntry[overrides.Count];
            for (int i = 0; i < overrides.Count; i++)
            {
                _overrides[i] = overrides[i];
            }
            _defaultWheel = defaultWheel;
        }

        public Wheel Resolve(int zoneNumber, ISet<int> revivedZones)
        {
            if (zoneNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(zoneNumber), zoneNumber, "Zone number must be 1 or greater.");
            }
            if (revivedZones == null)
            {
                throw new ArgumentNullException(nameof(revivedZones));
            }

            for (int i = 0; i < _overrides.Length; i++)
            {
                if (_overrides[i].Matches(zoneNumber, revivedZones)) return _overrides[i].Wheel;
            }
            return _defaultWheel;
        }
    }
}