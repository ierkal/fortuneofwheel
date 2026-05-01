using System;
using System.Collections.Generic;

namespace Game.Domain.Wheels
{
    public sealed class Wheel
    {
        public const int SliceCount = 8;

        public WheelTier Tier { get; }
        public IReadOnlyList<SliceData> Slices { get; }

        public Wheel(WheelTier tier, IReadOnlyList<SliceData> slices)
        {
            if (slices == null)
            {
                throw new ArgumentNullException(nameof(slices));
            }
            if (slices.Count != SliceCount)
            {
                throw new ArgumentException(
                    $"Wheel must have exactly {SliceCount} slices, got {slices.Count}.",
                    nameof(slices));
            }

            Tier = tier;
            Slices = slices;
        }
    }
}