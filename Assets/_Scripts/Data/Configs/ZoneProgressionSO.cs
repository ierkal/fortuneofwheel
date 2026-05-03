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

        [Header("Tier colors (zone strip)")]
        [SerializeField] private TierColors _bronzeColors = new TierColors
        {
            Background = new Color(1f, 1f, 1f, 1f),
            Text = new Color(0f, 0f, 0f, 1f)
        };
        [SerializeField] private TierColors _silverColors = new TierColors
        {
            Background = new Color(0x2B / 255f, 0xFF / 255f, 0x0D / 255f, 1f),
            Text = new Color(0x16 / 255f, 0x7E / 255f, 0x00 / 255f, 1f)
        };
        [SerializeField] private TierColors _goldColors = new TierColors
        {
            Background = new Color(0xFF / 255f, 0xA2 / 255f, 0x23 / 255f, 1f),
            Text = new Color(0xFF / 255f, 0xCF / 255f, 0x00 / 255f, 1f)
        };

        public TierColors GetColorsForTier(WheelTier tier)
        {
            switch (tier)
            {
                case WheelTier.Silver: return _silverColors;
                case WheelTier.Gold:   return _goldColors;
                default:               return _bronzeColors;
            }
        }

        [System.Serializable]
        public struct TierColors
        {
            public Color Background;
            public Color Text;
        }
        
        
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