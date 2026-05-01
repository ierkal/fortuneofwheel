using System;
using NUnit.Framework;
using Game.Domain.Wheels;

namespace Game.Tests.EditMode
{
    public class WeightedRandomPickerTests
    {
        [Test]
        public void PickIndex_WithUniformWeights_DistributesAcrossAllIndices()
        {
            int[] weights = { 1, 1, 1, 1, 1, 1, 1, 1 };
            int[] counts = new int[weights.Length];
            SeededRandomProvider random = new SeededRandomProvider(seed: 42);
            const int rolls = 8000;

            for (int i = 0; i < rolls; i++)
            {
                int picked = WeightedRandomPicker.PickIndex(weights, random);
                counts[picked]++;
            }

            // Uniform weights, 8000 rolls, 8 buckets → expect ~1000 each.
            // Allow ±15% to keep the test non-flaky.
            int expected = rolls / weights.Length;
            int min = (int)(expected * 0.85);
            int max = (int)(expected * 1.15);
            for (int i = 0; i < counts.Length; i++)
            {
                Assert.That(counts[i], Is.InRange(min, max),
                    $"Bucket {i} got {counts[i]} hits, expected [{min},{max}].");
            }
        }

        [Test]
        public void PickIndex_WithZeroWeightSlice_NeverPicksThatSlice()
        {
            int[] weights = { 1, 0, 1, 1 };
            SeededRandomProvider random = new SeededRandomProvider(seed: 1);

            for (int i = 0; i < 1000; i++)
            {
                int picked = WeightedRandomPicker.PickIndex(weights, random);
                Assert.AreNotEqual(1, picked,
                    $"Picked zero-weight index on iteration {i}.");
            }
        }

        [Test]
        public void PickIndex_WithSkewedWeights_FavorsHigherWeight()
        {
            int[] weights = { 90, 10 };
            SeededRandomProvider random = new SeededRandomProvider(seed: 7);
            int hitsZero = 0;
            int hitsOne = 0;
            const int rolls = 1000;

            for (int i = 0; i < rolls; i++)
            {
                int picked = WeightedRandomPicker.PickIndex(weights, random);
                if (picked == 0) hitsZero++;
                else hitsOne++;
            }

            Assert.Greater(hitsZero, hitsOne * 5,
                $"Expected index 0 to dominate: hits=[{hitsZero}, {hitsOne}].");
        }

        [Test]
        public void PickIndex_WithSameSeed_ProducesIdenticalSequence()
        {
            int[] weights = { 1, 2, 3, 4, 5 };
            SeededRandomProvider rngA = new SeededRandomProvider(seed: 12345);
            SeededRandomProvider rngB = new SeededRandomProvider(seed: 12345);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(
                    WeightedRandomPicker.PickIndex(weights, rngA),
                    WeightedRandomPicker.PickIndex(weights, rngB),
                    $"Diverged at iteration {i}.");
            }
        }

        [Test]
        public void PickIndex_WithNullWeights_ThrowsArgumentNullException()
        {
            SeededRandomProvider random = new SeededRandomProvider(0);
            Assert.Throws<ArgumentNullException>(
                () => WeightedRandomPicker.PickIndex(null, random));
        }

        [Test]
        public void PickIndex_WithNullRandom_ThrowsArgumentNullException()
        {
            int[] weights = { 1, 1 };
            Assert.Throws<ArgumentNullException>(
                () => WeightedRandomPicker.PickIndex(weights, null));
        }

        [Test]
        public void PickIndex_WithEmptyWeights_ThrowsArgumentException()
        {
            int[] weights = new int[0];
            SeededRandomProvider random = new SeededRandomProvider(0);
            Assert.Throws<ArgumentException>(
                () => WeightedRandomPicker.PickIndex(weights, random));
        }

        [Test]
        public void PickIndex_WithAllZeroWeights_ThrowsArgumentException()
        {
            int[] weights = { 0, 0, 0 };
            SeededRandomProvider random = new SeededRandomProvider(0);
            Assert.Throws<ArgumentException>(
                () => WeightedRandomPicker.PickIndex(weights, random));
        }

        [Test]
        public void PickIndex_WithNegativeWeight_ThrowsArgumentException()
        {
            int[] weights = { 1, -1, 1 };
            SeededRandomProvider random = new SeededRandomProvider(0);
            Assert.Throws<ArgumentException>(
                () => WeightedRandomPicker.PickIndex(weights, random));
        }

        // Test-only helper: deterministic IRandomProvider for reproducible tests.
        // Lives inside the test class because no production code needs it.
        private sealed class SeededRandomProvider : IRandomProvider
        {
            private readonly Random _random;
            public SeededRandomProvider(int seed) => _random = new Random(seed);
            public int Next(int minInclusive, int maxExclusive)
                => _random.Next(minInclusive, maxExclusive);
        }
    }
}