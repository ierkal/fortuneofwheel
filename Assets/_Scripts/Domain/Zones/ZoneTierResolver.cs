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
            if (revivedZones.Contains(zoneNumber)) return WheelTier.Silver;
            if (zoneNumber == 1) return WheelTier.Silver;         
            if (zoneNumber % _superInterval == 0) return WheelTier.Gold;
            if (zoneNumber % _safeInterval == 0) return WheelTier.Silver;
            
            return WheelTier.Bronze;
        }
    }
}