using Game.Domain.Rewards;

namespace Game.Domain.Events
{
    public readonly struct RevealedEvent
    {
        public int ZoneNumber { get; }
        public Reward Reward { get; }

        public RevealedEvent(int zoneNumber, Reward reward)
        {
            ZoneNumber = zoneNumber;
            Reward = reward;
        }
    }
}