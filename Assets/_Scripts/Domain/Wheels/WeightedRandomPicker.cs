using System;
using System.Collections.Generic;

namespace Game.Domain.Wheels
{

    public static class WeightedRandomPicker
    {
        public static int PickIndex(IReadOnlyList<int> weights, IRandomProvider random)
        {
            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            if (weights.Count == 0)
            {
                throw new ArgumentException("Weights cannot be empty.", nameof(weights));
            }

            int totalWeight = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                int weight = weights[i];
                if (weight < 0)
                {
                    throw new ArgumentException(
                        $"Weight at index {i} is negative ({weight}).",
                        nameof(weights));
                }
                totalWeight += weight;
            }

            if (totalWeight == 0)
            {
                throw new ArgumentException(
                    "Total weight is zero; no slice can be picked.",
                    nameof(weights));
            }

            int roll = random.Next(0, totalWeight);  // [0, totalWeight)
            int cumulative = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                cumulative += weights[i];
                if (roll < cumulative)
                {
                    return i;
                }
            }

            // Unreachable: roll < totalWeight guarantees we return inside the loop.
            throw new InvalidOperationException("WeightedRandomPicker fell through.");
        }
    }
}