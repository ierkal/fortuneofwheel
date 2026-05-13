using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Domain.Zones
{
    public interface IZoneTierResolver
    {
        Wheel Resolve(int zoneNumber, ISet<int> revivedZones);
    }
}
