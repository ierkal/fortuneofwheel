using System;
using NUnit.Framework;
using Game.Domain.Rewards;
using Game.Domain.Wheels;

namespace Game.Tests.EditMode
{
    public class RewardScalerTests
    {
        [TestCase(1,  ExpectedResult = 5)]    // base only
        [TestCase(2,  ExpectedResult = 7)]    // base + 1*growth
        [TestCase(10, ExpectedResult = 23)]   // base + 9*growth
        [TestCase(100,ExpectedResult = 203)]  // base + 99*growth
        public int Scale_AtZone_ReturnsLinearAmount(int zoneNumber)
        {
            SliceData slice = new SliceData(
                rewardId: new RewardId("m4"),
                baseAmount: 5,
                growthPerZone: 2,
                weight: 1,
                isBomb: false);
            RewardScaler scaler = new RewardScaler();

            return scaler.Scale(slice, zoneNumber).Amount;
        }

        [Test]
        public void Scale_PreservesRewardId()
        {
            RewardId id = new RewardId("knife");
            SliceData slice = new SliceData(id, 1, 1, 1, false);
            RewardScaler scaler = new RewardScaler();

            Reward reward = scaler.Scale(slice, 5);

            Assert.AreEqual(id, reward.Id);
        }

        [Test]
        public void Scale_WithGrowthZero_AlwaysReturnsBaseAmount()
        {
            SliceData slice = new SliceData(new RewardId("x"), 7, 0, 1, false);
            RewardScaler scaler = new RewardScaler();

            for (int zone = 1; zone <= 100; zone++)
            {
                Assert.AreEqual(7, scaler.Scale(slice, zone).Amount);
            }
        }

        [Test]
        public void Scale_WithZoneZero_ThrowsArgumentOutOfRangeException()
        {
            SliceData slice = new SliceData(new RewardId("x"), 1, 1, 1, false);
            RewardScaler scaler = new RewardScaler();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => scaler.Scale(slice, 0));
        }

        [Test]
        public void Scale_WithNullSlice_ThrowsArgumentNullException()
        {
            RewardScaler scaler = new RewardScaler();
            Assert.Throws<ArgumentNullException>(
                () => scaler.Scale(null, 1));
        }
    }
}