using System;
using System.Collections.Generic;

namespace Game.Domain.Wheels
{
    public sealed class Wheel
    {
        public const int SliceCount = 8;

        private readonly SliceData[] _slices;

        public bool CanLeaveFrom { get; }
        public IReadOnlyList<SliceData> Slices => _slices;

        public Wheel(bool canLeaveFrom, IReadOnlyList<SliceData> slices)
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

            CanLeaveFrom = canLeaveFrom;
            _slices = new SliceData[SliceCount];
            for (int i = 0; i < SliceCount; i++)
            {
                _slices[i] = slices[i];
            }
        }

        public void StripBombs()
        {
            SliceData replacement = null;
            for (int i = 0; i < _slices.Length; i++)
            {
                if (!_slices[i].IsBomb) { replacement = _slices[i]; break; }
            }
            if (replacement == null) return;

            for (int i = 0; i < _slices.Length; i++)
            {
                if (_slices[i].IsBomb) _slices[i] = replacement;
            }
        }
    }
}
