using Game.Domain.Rewards;

namespace Game.Domain.Wheels
{
    public readonly struct SpinResult
    {
        public int SliceIndex { get; }
        public bool IsBomb { get; }
        public Reward Reward { get; }

        private SpinResult(int sliceIndex, bool isBomb, Reward reward)
        {
            SliceIndex = sliceIndex;
            IsBomb = isBomb;
            Reward = reward;
        }

        public static SpinResult Bomb(int sliceIndex)
            => new SpinResult(sliceIndex, isBomb: true, reward: default);

        public static SpinResult ForReward(int sliceIndex, Reward reward)
            => new SpinResult(sliceIndex, isBomb: false, reward: reward);
    }
}