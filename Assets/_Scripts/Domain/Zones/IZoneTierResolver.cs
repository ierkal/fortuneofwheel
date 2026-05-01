using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Domain.Zones
{
    public interface IZoneTierResolver
    {
        WheelTier Resolve(int zoneNumber, ISet<int> revivedZones);
    }
}