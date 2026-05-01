using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Domain.Wheels;

namespace Game.Data.Wheels
{
    [CreateAssetMenu(menuName = "Game/Wheel Config", fileName = "WheelConfig")]
    public sealed class WheelConfigSO : ScriptableObject
    {
        [SerializeField] private WheelTier _tier;
        [SerializeField] private WheelSliceConfig[] _slices = new WheelSliceConfig[Wheel.SliceCount];

        public WheelTier Tier => _tier;
        public IReadOnlyList<WheelSliceConfig> Slices => _slices;

        public Wheel ToWheel()
        {
            if (_slices == null || _slices.Length != Wheel.SliceCount)
            {
                throw new InvalidOperationException(
                    $"WheelConfigSO '{name}' has {_slices?.Length ?? 0} slices, expected {Wheel.SliceCount}.");
            }

            SliceData[] domainSlices = new SliceData[Wheel.SliceCount];
            for (int i = 0; i < _slices.Length; i++)
            {
                try
                {
                    domainSlices[i] = _slices[i].ToSliceData();
                }
                catch (InvalidOperationException ex)
                {
                    throw new InvalidOperationException(
                        $"WheelConfigSO '{name}' slice [{i}]: {ex.Message}", ex);
                }
            }
            return new Wheel(_tier, domainSlices);
        }

        private void OnValidate()
        {
            // Editor-time guard: enforce exactly 8 slices.
            if (_slices == null || _slices.Length != Wheel.SliceCount)
            {
                Array.Resize(ref _slices, Wheel.SliceCount);
            }
        }
    }
}