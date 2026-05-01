using Game.Domain.Rewards;

namespace Game.Domain.Events
{
    public readonly struct InventoryChangedEvent
    {
        public RewardId Id { get; }
        public int Delta { get; }
        public int NewTotal { get; }

        public InventoryChangedEvent(RewardId id, int delta, int newTotal)
        {
            Id = id;
            Delta = delta;
            NewTotal = newTotal;
        }
    }
}