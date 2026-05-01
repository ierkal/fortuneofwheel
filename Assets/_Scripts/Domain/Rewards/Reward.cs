namespace Game.Domain.Rewards
{
    public readonly struct Reward
    {
        public RewardId Id { get; }
        public int Amount { get; }

        public Reward(RewardId id, int amount)
        {
            Id = id;
            Amount = amount;
        }
    }
}