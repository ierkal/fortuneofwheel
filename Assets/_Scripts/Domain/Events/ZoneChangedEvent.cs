using Game.Domain.Wheels;

namespace Game.Domain.Events
{
    public readonly struct ZoneChangedEvent
    {
        public int PreviousZone { get; }
        public int NewZone { get; }
        public WheelTier NewTier { get; }

        public ZoneChangedEvent(int previousZone, int newZone, WheelTier newTier)
        {
            PreviousZone = previousZone;
            NewZone = newZone;
            NewTier = newTier;
        }
    }
}