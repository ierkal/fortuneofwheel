using System;
using Game.Domain.Wheels;

namespace Game.Domain.Rewards
{
    public sealed class RewardScaler : IRewardScaler
    {
        public Reward Scale(SliceData slice, int zoneNumber)
        {
            if (slice == null)
            {
                throw new ArgumentNullException(nameof(slice));
            }
            if (zoneNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(zoneNumber),
                    zoneNumber,
                    "Zone number must be 1 or greater.");
            }

            int amount = slice.BaseAmount + (zoneNumber - 1) * slice.GrowthPerZone;
            return new Reward(slice.RewardId, amount);
        }
    }
}