using Game.Domain.Wheels;

namespace Game.Domain.Events
{
    public readonly struct SpinResolvedEvent
    {
        public int ZoneNumber { get; }
        public Wheel Wheel { get; }
        public int SliceIndex { get; }
        public bool IsBomb { get; }

        public SpinResolvedEvent(int zoneNumber, Wheel wheel, int sliceIndex, bool isBomb)
        {
            ZoneNumber = zoneNumber;
            Wheel = wheel;
            SliceIndex = sliceIndex;
            IsBomb = isBomb;
        }
    }
}
