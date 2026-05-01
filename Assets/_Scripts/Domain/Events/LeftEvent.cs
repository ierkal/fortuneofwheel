namespace Game.Domain.Events
{
    public readonly struct LeftEvent
    {
        public int ZoneReached { get; }

        public LeftEvent(int zoneReached)
        {
            ZoneReached = zoneReached;
        }
    }
}