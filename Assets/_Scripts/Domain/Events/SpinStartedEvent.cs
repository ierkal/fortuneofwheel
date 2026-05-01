using Game.Domain.Wheel;

namespace Game.Domain.Events
{
    public readonly struct SpinStartedEvent
    {
        public int ZoneNumber { get; }
        public WheelTier Tier { get; }

        public SpinStartedEvent(int zoneNumber, WheelTier tier)
        {
            ZoneNumber = zoneNumber;
            Tier = tier;
        }
    }
}