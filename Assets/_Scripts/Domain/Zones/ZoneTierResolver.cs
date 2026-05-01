using System;
using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Domain.Zones
{
    public sealed class ZoneTierResolver : IZoneTierResolver
    {
        private readonly int _safeInterval;
        private readonly int _superInterval;

        public ZoneTierResolver(int safeInterval, int superInterval)
        {
            if (safeInterval < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(safeInterval), safeInterval,
                    "Safe interval must be 1 or greater.");
            }
            if (superInterval < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(superInterval), superInterval,
                    "Super interval must be 1 or greater.");
            }

            _safeInterval = safeInterval;
            _superInterval = superInterval;
        }

        public WheelTier Resolve(int zoneNumber, ISet<int> revivedZones)
        {
            if (zoneNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(zoneNumber), zoneNumber,
                    "Zone number must be 1 or greater.");
            }
            if (revivedZones == null)
            {
                throw new ArgumentNullException(nameof(revivedZones));
            }

            // Order matters. A revived zone overrides everything else
            // (the player already paid the revive cost; don't punish again).
            // Gold beats Silver because every multiple of 30 is also a
            // multiple of 5; we want zone 30 to be Gold, not Silver.
            if (revivedZones.Contains(zoneNumber)) return WheelTier.Silver;
            if (zoneNumber % _superInterval == 0)  return WheelTier.Gold;
            if (zoneNumber % _safeInterval == 0)   return WheelTier.Silver;
            return WheelTier.Bronze;
        }
    }
}