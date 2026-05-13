using Game.Domain.Wheels;

namespace Game.Domain.Events
{
    public readonly struct ZoneChangedEvent
    {
        public int PreviousZone { get; }
        public int NewZone { get; }
        public Wheel NewWheel { get; }

        public ZoneChangedEvent(int previousZone, int newZone, Wheel newWheel)
        {
            PreviousZone = previousZone;
            NewZone = newZone;
            NewWheel = newWheel;
        }
    }
}
