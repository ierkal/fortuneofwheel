using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Tests.EditMode
{
    public class ZoneTierResolverTests
    {
        // Boundary table — every interesting zone number for safe=5, super=30.
        [TestCase(1,  ExpectedResult = WheelTier.Bronze)]
        [TestCase(2,  ExpectedResult = WheelTier.Bronze)]
        [TestCase(4,  ExpectedResult = WheelTier.Bronze)]
        [TestCase(5,  ExpectedResult = WheelTier.Silver)]   // first safe
        [TestCase(6,  ExpectedResult = WheelTier.Bronze)]
        [TestCase(10, ExpectedResult = WheelTier.Silver)]
        [TestCase(15, ExpectedResult = WheelTier.Silver)]
        [TestCase(25, ExpectedResult = WheelTier.Silver)]
        [TestCase(29, ExpectedResult = WheelTier.Bronze)]
        [TestCase(30, ExpectedResult = WheelTier.Gold)]     // first super; gold beats silver
        [TestCase(31, ExpectedResult = WheelTier.Bronze)]
        [TestCase(35, ExpectedResult = WheelTier.Silver)]
        [TestCase(60, ExpectedResult = WheelTier.Gold)]
        [TestCase(90, ExpectedResult = WheelTier.Gold)]
        public WheelTier Resolve_ReturnsCorrectTier_ForUnrevivedZones(int zoneNumber)
        {
            ZoneTierResolver resolver = new ZoneTierResolver(safeInterval: 5, superInterval: 30);
            return resolver.Resolve(zoneNumber, new HashSet<int>());
        }

        [Test]
        public void Resolve_RevivedZone_ReturnsSilver_EvenIfBronzeNormally()
        {
            ZoneTierResolver resolver = new ZoneTierResolver(5, 30);
            HashSet<int> revived = new HashSet<int> { 7 };

            Assert.AreEqual(WheelTier.Silver, resolver.Resolve(7, revived));
        }

        [Test]
        public void Resolve_RevivedZone_ReturnsSilver_EvenIfGoldNormally()
        {
            // Player got bombed at zone 30, revived; zone 30 is now safe.
            ZoneTierResolver resolver = new ZoneTierResolver(5, 30);
            HashSet<int> revived = new HashSet<int> { 30 };

            Assert.AreEqual(WheelTier.Silver, resolver.Resolve(30, revived));
        }

        [Test]
        public void Resolve_RevivedSetIsEmpty_DoesNotAffectResult()
        {
            ZoneTierResolver resolver = new ZoneTierResolver(5, 30);
            Assert.AreEqual(WheelTier.Silver, resolver.Resolve(5, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithCustomIntervals_RespectsConfiguration()
        {
            // Designers might tune safe=4, super=20 someday.
            ZoneTierResolver resolver = new ZoneTierResolver(safeInterval: 4, superInterval: 20);

            Assert.AreEqual(WheelTier.Silver, resolver.Resolve(4,  new HashSet<int>()));
            Assert.AreEqual(WheelTier.Bronze, resolver.Resolve(5,  new HashSet<int>()));
            Assert.AreEqual(WheelTier.Gold,   resolver.Resolve(20, new HashSet<int>()));
            Assert.AreEqual(WheelTier.Gold,   resolver.Resolve(40, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithZoneZero_ThrowsArgumentOutOfRangeException()
        {
            ZoneTierResolver resolver = new ZoneTierResolver(5, 30);
            Assert.Throws<ArgumentOutOfRangeException>(
                () => resolver.Resolve(0, new HashSet<int>()));
        }

        [Test]
        public void Resolve_WithNullRevivedZones_ThrowsArgumentNullException()
        {
            ZoneTierResolver resolver = new ZoneTierResolver(5, 30);
            Assert.Throws<ArgumentNullException>(
                () => resolver.Resolve(1, null));
        }

        [Test]
        public void Constructor_WithZeroSafeInterval_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ZoneTierResolver(safeInterval: 0, superInterval: 30));
        }

        [Test]
        public void Constructor_WithZeroSuperInterval_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ZoneTierResolver(safeInterval: 5, superInterval: 0));
        }
    }
}