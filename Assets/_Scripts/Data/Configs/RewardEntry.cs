using System;
using UnityEngine;
using Game.Data.Rewards;
using Game.Domain.Rewards;

namespace Game.Data.Configs
{
    [Serializable]
    public struct RewardEntry
    {
        [SerializeField] private RewardSO _reward;
        [SerializeField, Min(0)] private int _amount;

        public RewardSO Reward => _reward;
        public int Amount => _amount;

        public bool IsValid => _reward != null;

        public Reward ToReward() => new Reward(_reward.Id, _amount);
    }
}
