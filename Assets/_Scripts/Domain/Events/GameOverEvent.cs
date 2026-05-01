namespace Game.Domain.Events
{
    public readonly struct GameOverEvent
    {
        public int ZoneReached { get; }
        public GameOverReason Reason { get; }

        public GameOverEvent(int zoneReached, GameOverReason reason)
        {
            ZoneReached = zoneReached;
            Reason = reason;
        }
    }
}