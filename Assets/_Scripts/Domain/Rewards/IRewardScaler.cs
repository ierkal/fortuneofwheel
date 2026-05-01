using Game.Domain.Wheels;

namespace Game.Domain.Rewards
{
    public interface IRewardScaler
    {
        Reward Scale(SliceData slice, int zoneNumber);
    }
}