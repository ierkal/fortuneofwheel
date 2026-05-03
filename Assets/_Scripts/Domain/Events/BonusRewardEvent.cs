using Game.Domain.Rewards;

namespace Game.Domain.Events
{
    public readonly struct BonusRewardEvent
    {
        public int ZoneNumber { get; }
        public RewardId RewardId { get; }

        public BonusRewardEvent(int zoneNumber, RewardId rewardId)
        {
            ZoneNumber = zoneNumber;
            RewardId = rewardId;
        }
    }
}