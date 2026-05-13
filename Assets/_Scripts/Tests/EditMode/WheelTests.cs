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
        public void Constructor_WithExactSliceCount_StoresSlicesAndCanLeaveFrom()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount);

            Wheel wheel = new Wheel(canLeaveFrom: true, slices);

            Assert.IsTrue(wheel.CanLeaveFrom);
            Assert.AreEqual(Wheel.SliceCount, wheel.Slices.Count);
        }

        [Test]
        public void Constructor_WithCanLeaveFromFalse_StoresFlag()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount);

            Wheel wheel = new Wheel(canLeaveFrom: false, slices);

            Assert.IsFalse(wheel.CanLeaveFrom);
        }

        [Test]
        public void Constructor_WithFewerSlices_ThrowsArgumentException()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount - 1);

            Assert.Throws<ArgumentException>(
                () => new Wheel(canLeaveFrom: true, slices));
        }

        [Test]
        public void Constructor_WithMoreSlices_ThrowsArgumentException()
        {
            List<SliceData> slices = MakeUniformSlices(Wheel.SliceCount + 1);

            Assert.Throws<ArgumentException>(
                () => new Wheel(canLeaveFrom: true, slices));
        }

        [Test]
        public void Constructor_WithNullSlices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new Wheel(canLeaveFrom: false, null));
        }

        [Test]
        public void StripBombs_ReplacesAllBombSlicesWithFirstNonBomb()
        {
            RewardId knife = new RewardId("knife");
            RewardId bomb = new RewardId("bomb");
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            slices.Add(new SliceData(bomb, 0, 0, 1, isBomb: true));
            slices.Add(new SliceData(knife, 2, 0, 1, isBomb: false));
            for (int i = 2; i < Wheel.SliceCount; i++)
            {
                slices.Add(new SliceData(bomb, 0, 0, 1, isBomb: true));
            }

            Wheel wheel = new Wheel(canLeaveFrom: false, slices);
            wheel.StripBombs();

            for (int i = 0; i < wheel.Slices.Count; i++)
            {
                Assert.IsFalse(wheel.Slices[i].IsBomb, $"Slice {i} should not be a bomb after StripBombs.");
            }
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
