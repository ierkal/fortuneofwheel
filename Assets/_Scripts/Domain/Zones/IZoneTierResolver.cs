using System.Collections.Generic;
using Game.Domain.Wheel;

namespace Game.Domain.Zones
{
    public interface IZoneTierResolver
    {
        WheelTier Resolve(int zoneNumber, ISet<int> revivedZones);
    }
}