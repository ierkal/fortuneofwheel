using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data.Wheels;
using Game.Domain.Wheels;

namespace Game.Data.Configs
{
    [CreateAssetMenu(menuName = "Game/Zone Progression", fileName = "ZoneProgression")]
    public sealed class ZoneProgressionSO : ScriptableObject
    {
        [SerializeField, Min(1)] private int _safeInterval = 5;
        [SerializeField, Min(1)] private int _superInterval = 30;
        [SerializeField] private WheelConfigSO _bronzeWheel;
        [SerializeField] private WheelConfigSO _silverWheel;
        [SerializeField] private WheelConfigSO _goldWheel;

        public int SafeInterval => _safeInterval;
        public int SuperInterval => _superInterval;
        public WheelConfigSO BronzeWheel => _bronzeWheel;
        public WheelConfigSO SilverWheel => _silverWheel;
        public WheelConfigSO GoldWheel => _goldWheel;

        public IReadOnlyDictionary<WheelTier, Wheel> BuildWheelsByTier()
        {
            ValidateReferences();
            return new Dictionary<WheelTier, Wheel>
            {
                { WheelTier.Bronze, _bronzeWheel.ToWheel() },
                { WheelTier.Silver, _silverWheel.ToWheel() },
                { WheelTier.Gold,   _goldWheel.ToWheel() }
            };
        }

        private void ValidateReferences()
        {
            if (_bronzeWheel == null)
                throw new InvalidOperationException(
                    $"ZoneProgressionSO '{name}' is missing BronzeWheel reference.");
            if (_silverWheel == null)
                throw new InvalidOperationException(
                    $"ZoneProgressionSO '{name}' is missing SilverWheel reference.");
            if (_goldWheel == null)
                throw new InvalidOperationException(
                    $"ZoneProgressionSO '{name}' is missing GoldWheel reference.");

            if (_bronzeWheel.Tier != WheelTier.Bronze)
                throw new InvalidOperationException(
                    $"BronzeWheel slot in '{name}' references a wheel with tier {_bronzeWheel.Tier}.");
            if (_silverWheel.Tier != WheelTier.Silver)
                throw new InvalidOperationException(
                    $"SilverWheel slot in '{name}' references a wheel with tier {_silverWheel.Tier}.");
            if (_goldWheel.Tier != WheelTier.Gold)
                throw new InvalidOperationException(
                    $"GoldWheel slot in '{name}' references a wheel with tier {_goldWheel.Tier}.");
        }
    }
}