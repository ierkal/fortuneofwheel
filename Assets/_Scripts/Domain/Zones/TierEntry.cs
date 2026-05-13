using System;
using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Domain.Zones
{
    public readonly struct TierEntry
    {
        public Wheel Wheel { get; }
        public TierTriggerType Trigger { get; }
        public int TriggerParam { get; }

        public TierEntry(Wheel wheel, TierTriggerType trigger, int triggerParam)
        {
            Wheel = wheel ?? throw new ArgumentNullException(nameof(wheel));
            Trigger = trigger;
            TriggerParam = triggerParam;
        }

        public bool Matches(int zoneNumber, ISet<int> revivedZones)
        {
            switch (Trigger)
            {
                case TierTriggerType.OnRevived:
                    return revivedZones.Contains(zoneNumber);
                case TierTriggerType.OnZoneEquals:
                    return zoneNumber == TriggerParam;
                case TierTriggerType.EveryN:
                    return TriggerParam > 0 && zoneNumber % TriggerParam == 0;
                default:
                    return false;
            }
        }
    }
}
