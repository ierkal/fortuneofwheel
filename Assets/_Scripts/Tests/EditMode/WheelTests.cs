using System;
using System.Collections.Generic;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class WheelTests
    {
        [Test]
        public void Constructor_WithExactSliceCount_StoresSlicesAndTier()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount);

            Wheel wheel = new Wheel(WheelTier.Bronze, slices);

            Assert.AreEqual(WheelTier.Bronze, wheel.Tier);
            Assert.AreEqual(Wheel.SliceCount, wheel.Slices.Count);
        }

        [Test]
        public void Constructor_WithFewerSlices_ThrowsArgumentException()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount - 1);

            Assert.Throws<ArgumentException>(
                () => new Wheel(WheelTier.Silver, slices));
        }

        [Test]
        public void Constructor_WithMoreSlices_ThrowsArgumentException()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount + 1);

            Assert.Throws<ArgumentException>(
                () => new Wheel(WheelTier.Gold, slices));
        }

        [Test]
        public void Constructor_WithNullSlices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new Wheel(WheelTier.Bronze, null));
        }

        private static List<SliceData> MakeUniformSlices(int count)
        {
            List<SliceData> list = new List<SliceData>(count);
            for (int i = 0; i < count; i++)
            {
                list.Add(new SliceData(
                    rewardId: new RewardId("test_reward"),
                    baseAmount: 1,
                    growthPerZone: 0,
                    weight: 1,
                    isBomb: false));
            }
            return list;
        }
    }
}