using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Domain.Rewards;
using Game.Domain.Wheels;

namespace Game.Tests.EditMode
{
    public class SpinResolverTests
    {
        [Test]
        public void Resolve_WithValidWheel_ReturnsIndexInRange()
        {
            Wheel wheel = MakeWheel(uniformWeight: 1);
            SpinResolver resolver = new SpinResolver();
            SeededRandomProvider random = new SeededRandomProvider(seed: 42);

            for (int i = 0; i < 1000; i++)
            {
                int index = resolver.Resolve(wheel, random);
                Assert.That(index, Is.InRange(0, Wheel.SliceCount - 1));
            }
        }

        [Test]
        public void Resolve_WithSkewedWeights_FavorsHighWeightSlice()
        {
            // Slice 0 has weight 90, the other 7 have weight 1 each.
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            slices.Add(MakeSlice(weight: 90));
            for (int i = 1; i < Wheel.SliceCount; i++)
            {
                slices.Add(MakeSlice(weight: 1));
            }
            Wheel wheel = new Wheel(WheelTier.Bronze, slices);
            SpinResolver resolver = new SpinResolver();
            SeededRandomProvider random = new SeededRandomProvider(seed: 1);

            int hitsZero = 0;
            const int rolls = 1000;
            for (int i = 0; i < rolls; i++)
            {
                if (resolver.Resolve(wheel, random) == 0) hitsZero++;
            }

            // Slice 0 has 90/97 ≈ 92.7% probability. Expect well over half.
            Assert.Greater(hitsZero, rolls / 2,
                $"Slice 0 hit {hitsZero}/{rolls}, expected majority.");
        }

        [Test]
        public void Resolve_WithSameSeed_IsDeterministic()
        {
            Wheel wheel = MakeWheel(uniformWeight: 3);
            SpinResolver resolver = new SpinResolver();
            SeededRandomProvider rngA = new SeededRandomProvider(seed: 99);
            SeededRandomProvider rngB = new SeededRandomProvider(seed: 99);

            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(
                    resolver.Resolve(wheel, rngA),
                    resolver.Resolve(wheel, rngB));
            }
        }

        [Test]
        public void Resolve_WithNullWheel_ThrowsArgumentNullException()
        {
            SpinResolver resolver = new SpinResolver();
            Assert.Throws<ArgumentNullException>(
                () => resolver.Resolve(null, new SeededRandomProvider(0)));
        }

        [Test]
        public void Resolve_WithNullRandom_ThrowsArgumentNullException()
        {
            SpinResolver resolver = new SpinResolver();
            Assert.Throws<ArgumentNullException>(
                () => resolver.Resolve(MakeWheel(1), null));
        }

        // ----- helpers -----

        private static Wheel MakeWheel(int uniformWeight)
        {
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            for (int i = 0; i < Wheel.SliceCount; i++)
            {
                slices.Add(MakeSlice(weight: uniformWeight));
            }
            return new Wheel(WheelTier.Bronze, slices);
        }

        private static SliceData MakeSlice(int weight) => new SliceData(
            rewardId: new RewardId("test"),
            baseAmount: 1,
            growthPerZone: 0,
            weight: weight,
            isBomb: false);

        private sealed class SeededRandomProvider : IRandomProvider
        {
            private readonly Random _random;
            public SeededRandomProvider(int seed) => _random = new Random(seed);
            public int Next(int minInclusive, int maxExclusive)
                => _random.Next(minInclusive, maxExclusive);
        }
    }
}