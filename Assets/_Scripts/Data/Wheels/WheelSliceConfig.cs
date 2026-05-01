using System;
using UnityEngine;
using Game.Data.Rewards;
using Game.Domain.Wheels;

namespace Game.Data.Wheels
{
    [Serializable]
    public struct WheelSliceConfig
    {
        [SerializeField] private RewardSO _reward;
        [SerializeField, Min(0)] private int _baseAmount;
        [SerializeField, Min(0)] private int _growthPerZone;
        [SerializeField, Min(0)] private int _weight;
        [SerializeField] private bool _isBomb;

        public RewardSO Reward => _reward;
        public int BaseAmount => _baseAmount;
        public int GrowthPerZone => _growthPerZone;
        public int Weight => _weight;
        public bool IsBomb => _isBomb;

        public SliceData ToSliceData()
        {
            if (_reward == null)
            {
                throw new InvalidOperationException(
                    "WheelSliceConfig has no reward configured.");
            }
            return new SliceData(_reward.Id, _baseAmount, _growthPerZone, _weight, _isBomb);
        }
    }
}