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
        public void ChangeState_ToUnregisteredType_ThrowsInvalidOperationException()
        {
            GameStateMachine machine = MakeMachineWithoutGameOverState(rewardOnSpin: true);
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
    
            Assert.IsInstanceOf<SpinningState>(machine.Current);
            Assert.AreEqual(typeof(SpinningState), visited[0]);

            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            Assert.IsInstanceOf<RevealingState>(machine.Current);
            Assert.AreEqual(typeof(RevealingState), visited[1]);

            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());

            Assert.IsInstanceOf<ZoneTransitionState>(machine.Current,
                "ZoneTransitionState now waits for ZoneTransitionAnimationCompletedEvent.");
            Assert.AreEqual(typeof(ZoneTransitionState), visited[2]);

            machine.Context.Bus.Publish(new ZoneTransitionAnimationCompletedEvent());

            Assert.AreEqual(typeof(IdleState), visited[3]);
            Assert.AreEqual(initialZone + 1, machine.Context.Session.CurrentZone);
        }
// ---------- RevealingState wait semantics ----------

        [Test]
        public void RevealingState_BeforeAnimationEvent_StaysInRevealingState()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            // Now in RevealingState, do NOT publish RevealAnimationCompletedEvent.

            Assert.IsInstanceOf<RevealingState>(machine.Current);
            Assert.AreEqual(1, machine.Context.Session.CurrentZone,
                "Zone must NOT advance until the reveal animation completes.");
        }

        [Test]
        public void RevealingState_AppliesRewardOnEnterNotOnAnimationComplete()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            int initialItems = machine.Context.Session.Inventory.Entries.Count;

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            // Now in RevealingState. Reward should ALREADY be applied
            // (we apply on Enter, not on animation completion).

            Assert.AreEqual(initialItems + 1, machine.Context.Session.Inventory.Entries.Count,
                "Reward must be applied when entering RevealingState, not when the animation completes.");
        }

        [Test]
        public void RevealingState_AfterExit_LateAnimationEventIsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            // Now in RevealingState. Force exit by publishing the reveal event.
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());
            // Now in IdleState (after ZoneTransition pass-through).

            // A late, duplicate reveal event must be ignored — RevealingState
            // already disposed its subscription on Exit.
            Type currentBefore = machine.Current.GetType();
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());

            Assert.AreEqual(currentBefore, machine.Current.GetType(),
                "Late RevealAnimationCompletedEvent must not affect FSM after RevealingState exits.");
        }
        [Test]
        public void RequestSpin_OnBombSlice_WaitsForAnimationThenLandsInBombHitState()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();

            Assert.IsInstanceOf<SpinningState>(machine.Current);

            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        [Test]
        public void RequestSpin_OutsideIdle_IsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();
            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent()); // ← drives Spinning → BombHit

            Assert.IsInstanceOf<BombHitState>(machine.Current);
            machine.RequestSpin();
            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        // ---------- bomb / revive / give up ----------

        [Test]
        public void RequestRevive_WithEnoughGold_TransitionsToIdleAndMarksZoneSafe()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false, reviveCost: 50);
            machine.Context.Session.ApplyReward(new Reward(GoldId, 100));
            machine.ChangeState<IdleState>();
            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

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
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            machine.RequestRevive();

            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        [Test]
        public void RequestGiveUp_TransitionsToIdleAndResetsSession()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.Context.Session.ApplyReward(new Reward(Knife, 5));
            machine.ChangeState<IdleState>();
            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            machine.RequestGiveUp();

            Assert.IsInstanceOf<IdleState>(machine.Current);
            Assert.AreEqual(1, machine.Context.Session.CurrentZone);
            Assert.AreEqual(0, machine.Context.Session.Inventory.Entries.Count);
        }
        [Test]
        public void RequestGiveUp_FiresSessionResetEvent()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false);
            machine.ChangeState<IdleState>();
            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            bool sessionResetFired = false;
            machine.Context.Bus.Subscribe<SessionResetEvent>(_ => sessionResetFired = true);

            machine.RequestGiveUp();

            Assert.IsTrue(sessionResetFired,
                "GiveUp must publish SessionResetEvent so views can clear their state.");
        }

        // ---------- leave ----------

        [Test]
        public void RequestLeave_OnBronzeZone_IsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestLeave();

            Assert.IsInstanceOf<IdleState>(machine.Current);
        }

        [Test]
        public void RequestLeave_OnSilverZone_TransitionsToGameOver()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            for (int i = 0; i < 4; i++)
            {
                machine.Context.Session.AdvanceZone();
            }
            machine.ChangeState<IdleState>();

            machine.RequestLeave();

            Assert.IsInstanceOf<GameOverState>(machine.Current);
        }
// ---------- SpinningState wait semantics ----------

        [Test]
        public void SpinningState_BeforeAnimationEvent_StaysInSpinningState()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            // Don't publish the animation event yet.

            Assert.IsInstanceOf<SpinningState>(machine.Current);
            Assert.AreEqual(1, machine.Context.Session.CurrentZone,
                "Zone must NOT advance until the animation completes.");
        }

        [Test]
        public void SpinningState_AfterRevive_FreshSubscriptionTriggersTransition()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: false, reviveCost: 50);
            machine.Context.Session.ApplyReward(new Reward(GoldId, 100));
            machine.ChangeState<IdleState>();

            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            machine.RequestRevive();           

            machine.RequestSpin();
            Assert.IsInstanceOf<SpinningState>(machine.Current);
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            Assert.IsInstanceOf<BombHitState>(machine.Current);
        }

        [Test]
        public void SpinningState_AfterExit_LateAnimationEventIsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            machine.ChangeState<IdleState>();

            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());

            Assert.IsInstanceOf<IdleState>(machine.Current,
                "Late SpinAnimationCompletedEvent must be ignored after SpinningState exits.");
        }
        [Test]
        public void RequestLeave_OnGoldZone_TransitionsToGameOver()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            for (int i = 0; i < 29; i++)
            {
                machine.Context.Session.AdvanceZone();
            }
            machine.ChangeState<IdleState>();

            machine.RequestLeave();

            Assert.IsInstanceOf<GameOverState>(machine.Current);
        }

        // ---------- restart ----------

        [Test]
        public void RequestRestart_FromGameOver_ReturnsToIdle()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            for (int i = 0; i < 4; i++)
            {
                machine.Context.Session.AdvanceZone();
            }
            machine.ChangeState<IdleState>();
            machine.RequestLeave(); // → GameOverState

            machine.RequestRestart();

            Assert.IsInstanceOf<IdleState>(machine.Current);
            Assert.AreEqual(1, machine.Context.Session.CurrentZone);
        }

        // ===========================================================
        //  Helpers
        // ===========================================================

        private static GameStateMachine MakeMachine(bool rewardOnSpin, int reviveCost = 50)
        {
            GameStateMachine machine = MakeMachineCore(rewardOnSpin, reviveCost);
            machine.Register(new IdleState());
            machine.Register(new SpinningState(machine));
            machine.Register(new RevealingState(machine));
            machine.Register(new ZoneTransitionState(machine));
            machine.Register(new BombHitState(machine));
            machine.Register(new GameOverState());
            return machine;
        }

        // Used by tests that want to verify behavior when GameOverState is missing.
        private static GameStateMachine MakeMachineWithoutGameOverState(bool rewardOnSpin)
        {
            GameStateMachine machine = MakeMachineCore(rewardOnSpin, reviveCost: 50);
            machine.Register(new IdleState());
            machine.Register(new SpinningState(machine));
            machine.Register(new RevealingState(machine));
            machine.Register(new ZoneTransitionState(machine));
            machine.Register(new BombHitState(machine));
            return machine;
        }

        private static GameStateMachine MakeMachineCore(bool rewardOnSpin, int reviveCost)
        {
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
            return new GameStateMachine(context);
        }
        [Test]
        public void StateChanged_FiresOnceForEachIntermediateStateInChain()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            List<Type> visited = new List<Type>();
            machine.StateChanged += s => visited.Add(s.GetType());

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());
            machine.Context.Bus.Publish(new ZoneTransitionAnimationCompletedEvent()); // ← new

            Assert.AreEqual(4, visited.Count);
            Assert.AreEqual(typeof(SpinningState),       visited[0]);
            Assert.AreEqual(typeof(RevealingState),      visited[1]);
            Assert.AreEqual(typeof(ZoneTransitionState), visited[2]);
            Assert.AreEqual(typeof(IdleState),           visited[3]);
        }
        // ---------- ZoneTransitionState wait semantics ----------

        [Test]
        public void ZoneTransitionState_BeforeAnimationEvent_StaysInZoneTransitionState()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());
            // Now in ZoneTransitionState, do NOT publish ZoneTransitionAnimationCompletedEvent.

            Assert.IsInstanceOf<ZoneTransitionState>(machine.Current);
        }

        [Test]
        public void ZoneTransitionState_AdvancesZoneOnEnterNotOnAnimationComplete()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();
            int initialZone = machine.Context.Session.CurrentZone;

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());
            // Now in ZoneTransitionState. Zone should ALREADY be advanced
            // (we advance on Enter, not on animation completion).

            Assert.AreEqual(initialZone + 1, machine.Context.Session.CurrentZone,
                "Zone must advance when entering ZoneTransitionState, not when the animation completes.");
        }

        [Test]
        public void ZoneTransitionState_AfterExit_LateAnimationEventIsIgnored()
        {
            GameStateMachine machine = MakeMachine(rewardOnSpin: true);
            machine.ChangeState<IdleState>();

            machine.RequestSpin();
            machine.Context.Bus.Publish(new SpinAnimationCompletedEvent());
            machine.Context.Bus.Publish(new RevealAnimationCompletedEvent());
            // Now in ZoneTransitionState. Force exit by publishing the event.
            machine.Context.Bus.Publish(new ZoneTransitionAnimationCompletedEvent());
            // Now in IdleState.

            Type currentBefore = machine.Current.GetType();
            machine.Context.Bus.Publish(new ZoneTransitionAnimationCompletedEvent());

            Assert.AreEqual(currentBefore, machine.Current.GetType(),
                "Late ZoneTransitionAnimationCompletedEvent must not affect FSM after ZoneTransitionState exits.");
        }
        private sealed class SeededRandomProvider : IRandomProvider
        {
            private readonly Random _random;
            public SeededRandomProvider(int seed) => _random = new Random(seed);
            public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
        }
    }
}