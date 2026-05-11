using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Domain;
using Game.Domain.Events;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Tests.EditMode
{
    public class GameSessionTests
    {

        private static readonly RewardId Grenade = new RewardId("grenade");
        private static readonly RewardId Knife   = new RewardId("knife");
        private static readonly RewardId GoldId  = new RewardId("gold");
        private static readonly RewardId CashId  = new RewardId("cash");
        private static readonly RewardId BombId  = new RewardId("bomb");

        private static int GoldCostOf(GameSession session)
        {
            IReadOnlyList<Reward> cost = session.ReviveCost;
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].Id == GoldId) return cost[i].Amount;
            }
            return 0;
        }


        [Test]
        public void NewSession_StartsAtZone1WithZeroCurrencyAndEmptyInventory()
        {
            GameSession session = MakeSession();

            Assert.AreEqual(1, session.CurrentZone);
            Assert.AreEqual(0, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(0, session.Inventory.GetCount(CashId));
            Assert.AreEqual(0, session.Inventory.Entries.Count);
            Assert.AreEqual(0, session.RevivedZoneCount);
        }

        [Test]
        public void CurrentTier_AtZone1_IsBronze()
        {
            GameSession session = MakeSession();
            Assert.AreEqual(WheelTier.Bronze, session.CurrentTier);
        }

        [Test]
        public void CurrentTier_AtZone5_IsSilver()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 5);
            Assert.AreEqual(WheelTier.Silver, session.CurrentTier);
        }

        [Test]
        public void CurrentTier_AtZone30_IsGold()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 30);
            Assert.AreEqual(WheelTier.Gold, session.CurrentTier);
        }


        [Test]
        public void Spin_FiresSpinStartedAndSpinResolvedEvents()
        {
            GameSession session = MakeSession();
            bool startedFired = false;
            bool resolvedFired = false;
            session.SpinStarted += _ => startedFired = true;
            session.SpinResolved += _ => resolvedFired = true;

            session.Spin();

            Assert.IsTrue(startedFired, "SpinStarted did not fire.");
            Assert.IsTrue(resolvedFired, "SpinResolved did not fire.");
        }

        [Test]
        public void Spin_OnRewardSlice_ReturnsRewardResult()
        {
            Wheel wheel = WheelWithSingleWeightedSlice(
                weightedIndex: 0,
                slice: NewSlice(Grenade, baseAmount: 5, growth: 0));
            GameSession session = MakeSession(bronzeWheel: wheel);

            SpinResult result = session.Spin();

            Assert.IsFalse(result.IsBomb);
            Assert.AreEqual(Grenade, result.Reward.Id);
            Assert.AreEqual(5, result.Reward.Amount);
        }

        [Test]
        public void Spin_OnBombSlice_ReturnsBombResult()
        {
            Wheel wheel = WheelWithSingleWeightedSlice(
                weightedIndex: 3,
                slice: NewSlice(BombId, baseAmount: 0, growth: 0, isBomb: true));
            GameSession session = MakeSession(bronzeWheel: wheel);

            SpinResult result = session.Spin();

            Assert.IsTrue(result.IsBomb);
            Assert.AreEqual(3, result.SliceIndex);
        }

        [Test]
        public void Spin_AppliesRewardScalingAtCurrentZone()
        {
            Wheel wheel = WheelWithSingleWeightedSlice(
                weightedIndex: 0,
                slice: NewSlice(Grenade, baseAmount: 2, growth: 3));
            GameSession session = MakeSession(bronzeWheel: wheel);
            AdvanceTo(session, zone: 5);

            session = MakeSession(bronzeWheel: wheel, silverWheel: wheel, goldWheel: wheel);
            AdvanceTo(session, zone: 5);

            SpinResult result = session.Spin();

            Assert.AreEqual(14, result.Reward.Amount);
        }
        [Test]
        public void ApplyReward_WithItemReward_AddsToInventoryAndFiresEvents()
        {
            GameSession session = MakeSession();
            RevealedEvent? revealedSeen = null;
            InventoryChangedEvent? inventorySeen = null;
            session.Revealed += e => revealedSeen = e;
            session.InventoryChanged += e => inventorySeen = e;

            session.ApplyReward(new Reward(Grenade, 3));

            Assert.AreEqual(3, session.Inventory.GetCount(Grenade));
            Assert.IsTrue(revealedSeen.HasValue);
            Assert.AreEqual(Grenade, revealedSeen.Value.Reward.Id);
            Assert.IsTrue(inventorySeen.HasValue);
            Assert.AreEqual(3, inventorySeen.Value.Delta);
            Assert.AreEqual(3, inventorySeen.Value.NewTotal);
        }

        [Test]
        public void ApplyReward_WithGoldId_IncreasesInventoryGoldCount()
        {
            GameSession session = MakeSession();
            InventoryChangedEvent? seen = null;
            session.InventoryChanged += e => seen = e;

            session.ApplyReward(new Reward(GoldId, 50));

            Assert.AreEqual(50, session.Inventory.GetCount(GoldId));
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(GoldId, seen.Value.Id);
            Assert.AreEqual(50, seen.Value.NewTotal);
        }

        [Test]
        public void ApplyReward_WithCashId_IncreasesInventoryCashCount()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(CashId, 200));

            Assert.AreEqual(200, session.Inventory.GetCount(CashId));
        }

        [Test]
        public void ApplyReward_AccumulatesGoldAcrossMultipleApplications()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(GoldId, 30));
            session.ApplyReward(new Reward(GoldId, 70));
            Assert.AreEqual(100, session.Inventory.GetCount(GoldId));
        }


        [Test]
        public void ApplyBomb_FiresBombHitEventWithCurrentZone()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 7);
            BombHitEvent? seen = null;
            session.BombHit += e => seen = e;

            session.ApplyBomb();

            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(7, seen.Value.ZoneNumber);
        }

        [Test]
        public void ApplyBomb_DoesNotChangeState()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(GoldId, 100));
            AdvanceTo(session, zone: 3);

            session.ApplyBomb();

            Assert.AreEqual(3, session.CurrentZone);
            Assert.AreEqual(100, session.Inventory.GetCount(GoldId));
        }

        [Test]
        public void AdvanceZone_IncrementsCurrentZoneAndFiresEvent()
        {
            GameSession session = MakeSession();
            ZoneChangedEvent? seen = null;
            session.ZoneChanged += e => seen = e;

            session.AdvanceZone();

            Assert.AreEqual(2, session.CurrentZone);
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(1, seen.Value.PreviousZone);
            Assert.AreEqual(2, seen.Value.NewZone);
        }

        [Test]
        public void AdvanceZone_ToZone5_NewTierIsSilver()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 4);
            ZoneChangedEvent? seen = null;
            session.ZoneChanged += e => seen = e;

            session.AdvanceZone();

            Assert.AreEqual(WheelTier.Silver, seen.Value.NewTier);
        }

        [Test]
        public void TryRevive_WithEnoughGold_DeductsGoldAndMarksZoneAndFiresEvent()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50));
            session.ApplyReward(new Reward(GoldId, 80));
            AdvanceTo(session, zone: 7);
            RevivedEvent? seen = null;
            session.Revived += e => seen = e;

            bool revived = session.TryRevive();

            Assert.IsTrue(revived);
            Assert.AreEqual(30, session.Inventory.GetCount(GoldId));
            Assert.IsTrue(session.IsZoneRevived(7));
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(1, seen.Value.Spent.Count);
            Assert.AreEqual(GoldId, seen.Value.Spent[0].Id);
            Assert.AreEqual(50, seen.Value.Spent[0].Amount);
        }

        [Test]
        public void TryRevive_WithoutEnoughGold_ReturnsFalseAndChangesNothing()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50));
            session.ApplyReward(new Reward(GoldId, 30));
            AdvanceTo(session, zone: 7);
            bool eventFired = false;
            session.Revived += _ => eventFired = true;

            bool revived = session.TryRevive();

            Assert.IsFalse(revived);
            Assert.AreEqual(30, session.Inventory.GetCount(GoldId));
            Assert.IsFalse(session.IsZoneRevived(7));
            Assert.IsFalse(eventFired);
        }

        [Test]
        public void TryRevive_MarksCurrentZoneAsSafe()
        {
            GameSession session = MakeSession(reviveCost: new Reward[0]);
            AdvanceTo(session, zone: 7);
            Assert.AreEqual(WheelTier.Bronze, session.CurrentTier);

            session.TryRevive();

            Assert.AreEqual(WheelTier.Silver, session.CurrentTier);
        }

        [Test]
        public void TryRevive_FiresInventoryChangedForGoldDeduction()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50));
            session.ApplyReward(new Reward(GoldId, 80));

            InventoryChangedEvent? seen = null;
            session.InventoryChanged += e => seen = e;

            session.TryRevive();

            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual(GoldId, seen.Value.Id);
            Assert.AreEqual(-50, seen.Value.Delta);
            Assert.AreEqual(30, seen.Value.NewTotal);
        }

        [Test]
        public void TryRevive_IncrementsCostByMultiplierEachUse()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50), reviveCostMultiplier: 1.2f);
            session.ApplyReward(new Reward(GoldId, 1000));

            Assert.AreEqual(50, GoldCostOf(session));
            Assert.IsTrue(session.TryRevive());
            Assert.AreEqual(950, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(60, GoldCostOf(session));

            Assert.IsTrue(session.TryRevive());
            Assert.AreEqual(890, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(72, GoldCostOf(session));

            Assert.IsTrue(session.TryRevive());
            Assert.AreEqual(818, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(86, GoldCostOf(session));
        }

        [Test]
        public void TryRevive_FailedAttempt_DoesNotIncrementCost()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50), reviveCostMultiplier: 1.2f);
            session.ApplyReward(new Reward(GoldId, 30));

            Assert.IsFalse(session.TryRevive());
            Assert.AreEqual(50, GoldCostOf(session));
        }

        [Test]
        public void ResetForRestart_ResetsReviveCostToBase()
        {
            GameSession session = MakeSession(reviveCost: GoldCost(50), reviveCostMultiplier: 1.2f);
            session.ApplyReward(new Reward(GoldId, 200));
            session.TryRevive();
            Assert.AreEqual(60, GoldCostOf(session));

            session.ResetForRestart();

            Assert.AreEqual(50, GoldCostOf(session));
        }

        [Test]
        public void Constructor_WithMultiplierBelowOne_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeSession(reviveCostMultiplier: 0.9f));
        }

        [Test]
        public void Leave_FiresLeftThenGameOverWithLeaveReason()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 12);
            List<string> order = new List<string>();
            session.Left += _ => order.Add("Left");
            session.GameOver += e => order.Add($"GameOver:{e.Reason}:{e.ZoneReached}");

            session.Leave();

            Assert.AreEqual(2, order.Count);
            Assert.AreEqual("Left", order[0]);
            Assert.AreEqual($"GameOver:{GameOverReason.Leave}:12", order[1]);
        }

        [Test]
        public void Leave_DoesNotResetState_StateRemainsUntilRestart()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(Grenade, 5));
            session.ApplyReward(new Reward(GoldId, 100));
            AdvanceTo(session, zone: 8);

            session.Leave();

            Assert.AreEqual(8, session.CurrentZone);
            Assert.AreEqual(100, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(5, session.Inventory.GetCount(Grenade));
        }

        [Test]
        public void Leave_FiresLeaveSummaryEventWithSnapshotIncludingCurrencies()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(Grenade, 5));
            session.ApplyReward(new Reward(GoldId, 100));
            session.ApplyReward(new Reward(CashId, 200));
            AdvanceTo(session, zone: 12);

            LeaveSummaryEvent? captured = null;
            session.LeaveSummary += e => captured = e;

            session.Leave();

            Assert.IsTrue(captured.HasValue);
            Assert.AreEqual(12, captured.Value.ZoneReached);
            Assert.AreEqual(3, captured.Value.Rewards.Count);
        }

        [Test]
        public void Leave_FiresLeaveSummaryBeforeGameOver()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 5);

            List<string> order = new List<string>();
            session.LeaveSummary += _ => order.Add("Summary");
            session.GameOver += _ => order.Add("GameOver");

            session.Leave();

            Assert.AreEqual(2, order.Count);
            Assert.AreEqual("Summary", order[0]);
            Assert.AreEqual("GameOver", order[1]);
        }

        [Test]
        public void ResetForRestart_ResetsStateAndFiresSessionResetEvent()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(Grenade, 5));
            session.ApplyReward(new Reward(GoldId, 100));
            AdvanceTo(session, zone: 8);
            session.Leave();

            bool sessionResetFired = false;
            session.SessionReset += _ => sessionResetFired = true;

            session.ResetForRestart();

            Assert.AreEqual(1, session.CurrentZone);
            Assert.AreEqual(0, session.Inventory.GetCount(GoldId));
            Assert.AreEqual(0, session.Inventory.Entries.Count);
            Assert.IsTrue(sessionResetFired);
        }

        [Test]
        public void GiveUp_StillResetsImmediatelyAndFiresSessionReset()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(Knife, 3));
            AdvanceTo(session, zone: 5);

            bool sessionResetFired = false;
            session.SessionReset += _ => sessionResetFired = true;

            session.GiveUp();

            Assert.AreEqual(1, session.CurrentZone);
            Assert.AreEqual(0, session.Inventory.Entries.Count);
            Assert.IsTrue(sessionResetFired);
        }

        [Test]
        public void GiveUp_FiresGameOverWithBombReasonOnly()
        {
            GameSession session = MakeSession();
            AdvanceTo(session, zone: 4);
            bool leftFired = false;
            GameOverEvent? gameOverSeen = null;
            session.Left += _ => leftFired = true;
            session.GameOver += e => gameOverSeen = e;

            session.GiveUp();

            Assert.IsFalse(leftFired, "GiveUp must NOT fire Left.");
            Assert.IsTrue(gameOverSeen.HasValue);
            Assert.AreEqual(GameOverReason.Bomb, gameOverSeen.Value.Reason);
            Assert.AreEqual(4, gameOverSeen.Value.ZoneReached);
        }

        [Test]
        public void GiveUp_ResetsAllStateToFresh()
        {
            GameSession session = MakeSession();
            session.ApplyReward(new Reward(Knife, 3));
            AdvanceTo(session, zone: 5);

            session.GiveUp();

            Assert.AreEqual(1, session.CurrentZone);
            Assert.AreEqual(0, session.Inventory.Entries.Count);
        }

        [Test]
        public void Constructor_WithMissingTierInWheels_ThrowsArgumentException()
        {
            Dictionary<WheelTier, Wheel> incomplete = new Dictionary<WheelTier, Wheel>
            {
                { WheelTier.Bronze, MakeUniformWheel(WheelTier.Bronze) },
                { WheelTier.Silver, MakeUniformWheel(WheelTier.Silver) }
            };

            Assert.Throws<ArgumentException>(() => new GameSession(
                new SpinResolver(),
                new RewardScaler(),
                new ZoneTierResolver(5, 30),
                new SeededRandomProvider(0),
                incomplete,
                GoldCost(50)));
        }

        [Test]
        public void Constructor_WithNegativeReviveCost_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeSession(reviveCost: new[] { new Reward(GoldId, -1) }));
        }

        private static Reward[] GoldCost(int amount) => new[] { new Reward(GoldId, amount) };

        private static GameSession MakeSession(
            Wheel bronzeWheel = null,
            Wheel silverWheel = null,
            Wheel goldWheel = null,
            Reward[] reviveCost = null,
            float reviveCostMultiplier = 1.0f)
        {
            Dictionary<WheelTier, Wheel> wheels = new Dictionary<WheelTier, Wheel>
            {
                { WheelTier.Bronze, bronzeWheel ?? MakeUniformWheel(WheelTier.Bronze) },
                { WheelTier.Silver, silverWheel ?? MakeUniformWheel(WheelTier.Silver) },
                { WheelTier.Gold,   goldWheel   ?? MakeUniformWheel(WheelTier.Gold) }
            };
            return new GameSession(
                spinResolver: new SpinResolver(),
                rewardScaler: new RewardScaler(),
                zoneTierResolver: new ZoneTierResolver(safeInterval: 5, superInterval: 30),
                random: new SeededRandomProvider(seed: 1),
                wheelsByTier: wheels,
                reviveCost: reviveCost ?? GoldCost(50),
                reviveCostMultiplier: reviveCostMultiplier);
        }

        private static Wheel MakeUniformWheel(WheelTier tier)
        {
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            for (int i = 0; i < Wheel.SliceCount; i++)
            {
                slices.Add(NewSlice(Knife, baseAmount: 1, growth: 0));
            }
            return new Wheel(tier, slices);
        }

        private static Wheel WheelWithSingleWeightedSlice(int weightedIndex, SliceData slice)
        {
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
            for (int i = 0; i < Wheel.SliceCount; i++)
            {
                slices.Add(i == weightedIndex
                    ? slice
                    : NewSlice(Knife, baseAmount: 1, growth: 0, weight: 0));
            }
            slices[weightedIndex] = new SliceData(
                slice.RewardId, slice.BaseAmount, slice.GrowthPerZone,
                weight: 1, slice.IsBomb);
            return new Wheel(WheelTier.Bronze, slices);
        }

        private static SliceData NewSlice(RewardId id, int baseAmount, int growth, int weight = 1, bool isBomb = false)
            => new SliceData(id, baseAmount, growth, weight, isBomb);

        private static void AdvanceTo(GameSession session, int zone)
        {
            while (session.CurrentZone < zone) session.AdvanceZone();
        }

        private sealed class SeededRandomProvider : IRandomProvider
        {
            private readonly Random _random;
            public SeededRandomProvider(int seed) => _random = new Random(seed);
            public int Next(int minInclusive, int maxExclusive)
                => _random.Next(minInclusive, maxExclusive);
        }
    }
}
