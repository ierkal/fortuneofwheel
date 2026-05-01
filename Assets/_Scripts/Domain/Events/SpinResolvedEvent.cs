using Game.Domain.Wheels;

namespace Game.Domain.Events
{
    public readonly struct SpinResolvedEvent
    {
        public int ZoneNumber { get; }
        public WheelTier Tier { get; }
        public int SliceIndex { get; }
        public bool IsBomb { get; }

        public SpinResolvedEvent(int zoneNumber, WheelTier tier, int sliceIndex, bool isBomb)
        {
            ZoneNumber = zoneNumber;
            Tier = tier;
            SliceIndex = sliceIndex;
            IsBomb = isBomb;
        }
    }
}