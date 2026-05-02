using Game.Domain.Events;

namespace Game.Core.States
{
    public sealed class RevealingState : IGameState
    {
        private readonly GameStateMachine _machine;
        private SubscriptionScope _subs;

        public RevealingState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            _machine.Context.Session.ApplyReward(_machine.Context.PendingSpin.Reward);
            _machine.Context.PendingSpin = default;

            _subs = new SubscriptionScope(_machine.Context.Bus);
            _subs.Subscribe<RevealAnimationCompletedEvent>(OnAnimationCompleted);
        }

        public void Exit()
        {
            _subs?.Dispose();
            _subs = null;
        }

        public void Tick(float deltaTime) { }

        private void OnAnimationCompleted(RevealAnimationCompletedEvent _)
        {
            _machine.ChangeState<ZoneTransitionState>();
        }
    }
}