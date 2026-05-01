namespace Game.Domain.Events
{
    public readonly struct RevivedEvent
    {
        public int ZoneNumber { get; }
        public int GoldSpent { get; }
        public int GoldRemaining { get; }

        public RevivedEvent(int zoneNumber, int goldSpent, int goldRemaining)
        {
            ZoneNumber = zoneNumber;
            GoldSpent = goldSpent;
            GoldRemaining = goldRemaining;
        }
    }
}