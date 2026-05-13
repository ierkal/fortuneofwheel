using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Domain.Wheels;

namespace Game.Data.Wheels
{
    [CreateAssetMenu(menuName = "Game/Wheel Config", fileName = "WheelConfig")]
    public sealed class WheelConfigSO : ScriptableObject
    {
        [Header("Slices")]
        [SerializeField] private WheelSliceConfig[] _slices = new WheelSliceConfig[Wheel.SliceCount];

        [Header("Zone Tier colors")]
        [SerializeField] private TierColors _colors = new TierColors
        {
            ActiveBackground = Color.white,
            ActiveText = Color.black
        };
        [SerializeField] private Color _inactiveTextColor = Color.white;

        [Header("Tier rules")]
        [Tooltip("Player can press 'Leave' while standing on this tier.")]
        [SerializeField] private bool _canLeaveFrom = false;

        [NonSerialized] private Wheel _cachedWheel;

        public IReadOnlyList<WheelSliceConfig> Slices => _slices;
        public TierColors Colors => _colors;
        public Color InactiveTextColor => _inactiveTextColor;
        public bool CanLeaveFrom => _canLeaveFrom;

        // Identity-stable wheel: same SO -> same Wheel reference for the session.
        public Wheel CachedWheel
        {
            get
            {
                if (_cachedWheel == null) _cachedWheel = BuildWheel();
                return _cachedWheel;
            }
        }

        public Wheel ToWheel() => BuildWheel();

        private Wheel BuildWheel()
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
            return new Wheel(_canLeaveFrom, domainSlices);
        }

        private void OnValidate()
        {
            if (_slices == null || _slices.Length != Wheel.SliceCount)
            {
                Array.Resize(ref _slices, Wheel.SliceCount);
            }
            _cachedWheel = null;
        }
    }
}
