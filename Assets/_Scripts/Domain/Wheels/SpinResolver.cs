using System;

namespace Game.Domain.Wheels
{
    public sealed class SpinResolver : ISpinResolver
    {
        public int Resolve(Wheel wheel, IRandomProvider random)
        {
            if (wheel == null)
            {
                throw new ArgumentNullException(nameof(wheel));
            }
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            int[] weights = new int[wheel.Slices.Count];
            for (int i = 0; i < wheel.Slices.Count; i++)
            {
                weights[i] = wheel.Slices[i].Weight;
            }

            return WeightedRandomPicker.PickIndex(weights, random);
        }
    }
}