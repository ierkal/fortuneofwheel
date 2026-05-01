namespace Game.Domain.Events
{
    public readonly struct BombHitEvent
    {
        public int ZoneNumber { get; }

        public BombHitEvent(int zoneNumber)
        {
            ZoneNumber = zoneNumber;
        }
    }
}