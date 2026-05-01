using Game.Domain.Rewards;

namespace Game.Domain.Wheels
{
    public sealed class SliceData
    {
        public RewardId RewardId { get; }
        public int BaseAmount { get; }
        public int GrowthPerZone { get; }
        public int Weight { get; }
        public bool IsBomb { get; }

        public SliceData(
            RewardId rewardId,
            int baseAmount,
            int growthPerZone,
            int weight,
            bool isBomb)
        {
            RewardId = rewardId;
            BaseAmount = baseAmount;
            GrowthPerZone = growthPerZone;
            Weight = weight;
            IsBomb = isBomb;
        }
    }
}