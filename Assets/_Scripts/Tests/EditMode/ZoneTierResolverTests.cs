using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Tests.EditMode
{
    public class ZoneTierResolverTests
    {
        // Fixture: standard 3-tier progression with safe=5, super=30, zone1=silver, revived=silver, default=bronze.
        private Wheel _bronze;
        private Wheel _silver;
        private Wheel _gold;
        private ZoneTierResolver _resolver;

        [SetUp]
        public void Setup()
        {
            _bronze = MakeWheel(canLeaveFrom: false);
            _silver = MakeWheel(canLeaveFrom: true);
            _gold = MakeWheel(canLeaveFrom: true);
            _resolver = new ZoneTierResolver(StandardOverrides(_silver, _gold), _bronze);
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(10)]
        [TestCase(15)]
        [TestCase(25)]
        [TestCase(35)]
        public void Resolve_SafeIntervals_AndZone1_ReturnSilver(int zoneNumber)
        {
            Assert.AreSame(_silver, _resolver.Resolve(zoneNumber, new HashSet<int>()));
        }

        [TestCase(2)]
        [TestCase(4)]
        [TestCase(6)]
        [TestCase(29)]
        [TestCase(31)]
        public void Resolve_NonIntervalZones_ReturnBronze(int zoneNumber)
        {
            Assert.AreSame(_bronze, _resolver.Resolve(zoneNumber, new HashSet<int>()));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(90)]
        public void Resolve_SuperIntervals_ReturnGold(int zoneNumber)
        {
            Assert.AreSame(_gold, _resolver.Resolve(zoneNumber, new HashSet<int>()));
        }

        [Test]
        public void Resolve_RevivedZone_ReturnsSilver_EvenIfBronzeNormally()
        {
            HashSet<int> revived = new HashSet<int> { 7 };
            Assert.AreSame(_silver, _resolver.Resolve(7, revived));
        }

        [Test]
        public void Resolve_RevivedZone_ReturnsSilver_EvenIfGoldNormally()
        {
            HashSet<int> revived = new HashSet<int> { 30 };
            Assert.AreSame(_silver, _resolver.Resolve(30, revived));
        }

        [Test]
        public void Resolve_RevivedSetIsEmpty_DoesNotAffectResult()
        {
            Assert.AreSame(_silver, _resolver.Resolve(5, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithCustomIntervals_RespectsConfiguration()
        {
            Wheel bronze = MakeWheel(canLeaveFrom: false);
            Wheel silver = MakeWheel(canLeaveFrom: true);
            Wheel gold = MakeWheel(canLeaveFrom: true);

            TierEntry[] overrides = new[]
            {
                new TierEntry(silver, TierTriggerType.OnRevived, 0),
                new TierEntry(silver, TierTriggerType.OnZoneEquals, 1),
                new TierEntry(gold, TierTriggerType.EveryN, 20),
                new TierEntry(silver, TierTriggerType.EveryN, 4),
            };
            ZoneTierResolver resolver = new ZoneTierResolver(overrides, bronze);

            Assert.AreSame(silver, resolver.Resolve(4, new HashSet<int>()));
            Assert.AreSame(bronze, resolver.Resolve(5, new HashSet<int>()));
            Assert.AreSame(gold,   resolver.Resolve(20, new HashSet<int>()));
            Assert.AreSame(gold,   resolver.Resolve(40, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithEmptyOverrides_AlwaysReturnsDefault()
        {
            ZoneTierResolver resolver = new ZoneTierResolver(Array.Empty<TierEntry>(), _bronze);
            Assert.AreSame(_bronze, resolver.Resolve(1, new HashSet<int>()));
            Assert.AreSame(_bronze, resolver.Resolve(42, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithZoneZero_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _resolver.Resolve(0, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithNullRevivedZones_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => _resolver.Resolve(1, null));
        }

        [Test]
        public void Constructor_WithNullOverrides_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ZoneTierResolver(null, _bronze));
        }

        [Test]
        public void Constructor_WithNullDefaultWheel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ZoneTierResolver(Array.Empty<TierEntry>(), null));
        }

        internal static TierEntry[] StandardOverrides(Wheel silver, Wheel gold)
        {
            return new[]
            {
                new TierEntry(silver, TierTriggerType.OnRevived, 0),
                new TierEntry(silver, TierTriggerType.OnZoneEquals, 1),
                new TierEntry(gold, TierTriggerType.EveryN, 30),
                new TierEntry(silver, TierTriggerType.EveryN, 5),
            };
        }

        internal static Wheel MakeWheel(bool canLeaveFrom)
        {
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            for (int i = 0; i < Wheel.SliceCount; i++)
            {
                slices.Add(new SliceData(
                    new RewardId("test"), 1, 0, 1, isBomb: false));
            }
            return new Wheel(canLeaveFrom, slices);
        }
    }
}