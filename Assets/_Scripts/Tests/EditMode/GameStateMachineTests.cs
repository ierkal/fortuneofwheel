using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Core.States;
using Game.Domain;
using Game.Domain.Events;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Tests.EditMode
{
    public class GameStateMachineTests
    {
        private static readonly RewardId GoldId = new RewardId("gold");
        private static readonly RewardId CashId = new RewardId("cash");
        private static readonly RewardId BombId = new RewardId("bomb");
        private static readonly RewardId Knife  = new RewardId("knife");

        // ---------- registration ----------

        [Test]
        public void ChangeState_ToUnregisteredState_ThrowsInvalidOperationException()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            Assert.Throws<InvalidOperationException>(() => machine.ChangeState<GameOverState>());
        }

        [Test]
        public void Register_AllStates_AllowsTransitions()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            Assert.DoesNotThrow(() => machine.ChangeState<IdleState>());
        }

        [Test]
        public void StateChanged_FiresOnTransition()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            List<Type> visited = new List<Type>();
            machine.StateChanged += s => visited.Add(s.GetType());

            machine.ChangeState<IdleState>();

            Assert.AreEqual(1, visited.Count);
            Assert.AreEqual(typeof(IdleState), visited[0]);
        }

        // ---------- normal flow ----------

        [Test]
        public void RequestSpin_OnRewardSlice_FlowsThroughToIdleAtNextZone()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();
            int initialZone = machine.Context.Session.CurrentZone;

            List<Type> visited = new List<Type>();
            machine.StateChanged += s => visited.Add(s.GetType());

            machine.RequestSpin();

            // Spinning → Revealing → ZoneTransition → Idle
            Assert.AreEqual(typeof(SpinningState),       visited[0]);
            Assert.AreEqual(typeof(RevealingState),      visited[1]);
            Assert.AreEqual(typeof(ZoneTransitionState), visited[2]);
            Assert.AreEqual(typeof(IdleState),           visited[3]);
            Assert.AreEqual(initialZone + 1, machine.Context.Session.CurrentZone);
        }

        [Test]
        public void RequestSpin_OnBombSlice_LandsInBombHitState()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();

            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        [Test]
        public void RequestSpin_OutsideIdle_IsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();
            machine.RequestSpin(); // → BombHitState

            // Now in BombHitState; spinning should be ignored.
            Assert.IsInstanceOf<BombHitState>(machine.Current);
            machine.RequestSpin();
            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        // ---------- bomb / revive / give up ----------

        [Test]
        public void RequestRevive_WithEnoughGold_TransitionsToIdleAndMarksZoneSafe()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false, reviveCost: 50);
            // Give the session enough gold first
            machine.Context.Session.ApplyReward(new Reward(GoldId, 100));
            machine.ChangeState<IdleState>();
            machine.RequestSpin(); // → BombHitState

            machine.RequestRevive();

            Assert.IsInstanceOf<IdleState>(machine.Current);
            Assert.AreEqual(50, machine.Context.Session.Gold);
            Assert.IsTrue(machine.Context.Session.IsZoneRevived(machine.Context.Session.CurrentZone));
        }

        [Test]
        public void RequestRevive_WithoutEnoughGold_StaysInBombHit()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false, reviveCost: 100);
            machine.ChangeState<IdleState>();
            machine.RequestSpin();

            machine.RequestRevive();

            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        [Test]
        public void RequestGiveUp_TransitionsToGameOverAndResetsSession()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.Context.Session.ApplyReward(new Reward(Knife, 5));
            machine.ChangeState<IdleState>();
            machine.RequestSpin();

            machine.RequestGiveUp();

            Assert.IsInstanceOf<GameOverState>(machine.Current);
            Assert.AreEqual(1, machine.Context.Session.CurrentZone);
            Assert.AreEqual(0, machine.Context.Session.Inventory.Entries.Count);
        }

        // ---------- leave ----------

        [Test]
        public void RequestLeave_OnBronzeZone_IsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();
            // Currently zone 1 = Bronze. Leave should be unavailable.

            machine.RequestLeave();

            Assert.IsInstanceOf<IdleState>(machine.Current);
        }

        [Test]
        public void RequestLeave_OnSilverZone_TransitionsToGameOver()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            // Advance to zone 5 (Silver).
            for (int i = 0; i < 4; i++)
            {
                machine.Context.Session.AdvanceZone();
            }
            machine.ChangeState<IdleState>();

            machine.RequestLeave();

            Assert.IsInstanceOf<GameOverState>(machine.Current);
        }

        [Test]
        public void RequestLeave_OnGoldZone_TransitionsToGameOver()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            for (int i = 0; i < 29; i++)
            {
                machine.Context.Session.AdvanceZone();
            }
            // Now at zone 30 = Gold.
            machine.ChangeState<IdleState>();

            machine.RequestLeave();

            Assert.IsInstanceOf<GameOverState>(machine.Current);
        }

        // ---------- restart ----------

        [Test]
        public void RequestRestart_FromGameOver_ReturnsToIdle()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();
            machine.RequestSpin();
            machine.RequestGiveUp();
            // Now in GameOverState

            machine.RequestRestart();

            Assert.IsInstanceOf<IdleState>(machine.Current);
        }

        // ===========================================================
        //  Helpers
        // ===========================================================

        private static GameStateMachine MakeMachine(bool rewardOnSpin, int reviveCost = 50)
        {
            // Build a deterministic wheel where slot 0 has all the weight.
            // If rewardOnSpin == true, slot 0 is a knife reward.
            // If false, slot 0 is the bomb.
            SliceData targetSlice = rewardOnSpin
                ? new SliceData(Knife, 1, 0, 1, false)
                : new SliceData(BombId, 0, 0, 1, true);

            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount) { targetSlice };
            for (int i = 1; i < Wheel.SliceCount; i++)
            {
                slices.Add(new SliceData(Knife, 1, 0, 0, false)); // weight 0 → never picked
            }

            Dictionary<WheelTier, Wheel> wheels = new Dictionary<WheelTier, Wheel>
            {
                { WheelTier.Bronze, new Wheel(WheelTier.Bronze, slices) },
                { WheelTier.Silver, new Wheel(WheelTier.Silver, slices) },
                { WheelTier.Gold,   new Wheel(WheelTier.Gold,   slices) }
            };

            GameSession session = new GameSession(
                spinResolver: new SpinResolver(),
                rewardScaler: new RewardScaler(),
                zoneTierResolver: new ZoneTierResolver(5, 30),
                random: new SeededRandomProvider(0),
                wheelsByTier: wheels,
                goldRewardId: GoldId,
                cashRewardId: CashId,
                reviveCostGold: reviveCost);

            EventBus bus = new EventBus();
            StateContext context = new StateContext(session, bus);
            GameStateMachine machine = new GameStateMachine(context);

            machine.Register(new IdleState());
            machine.Register(new SpinningState(machine));
            machine.Register(new RevealingState(machine));
            machine.Register(new ZoneTransitionState(machine));
            machine.Register(new BombHitState(machine));
            machine.Register(new GameOverState());

            return machine;
        }

        private sealed class SeededRandomProvider : IRandomProvider
        {
            private readonly Random _random;
            public SeededRandomProvider(int seed) => _random = new Random(seed);
            public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
        }
    }
}