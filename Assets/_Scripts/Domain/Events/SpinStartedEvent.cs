using Game.Domain.Wheels;

namespace Game.Domain.Events
{
    public readonly struct SpinStartedEvent
    {
        public int ZoneNumber { get; }
        public Wheel Wheel { get; }

        public SpinStartedEvent(int zoneNumber, Wheel wheel)
        {
            ZoneNumber = zoneNumber;
            Wheel = wheel;
        }
    }
}
