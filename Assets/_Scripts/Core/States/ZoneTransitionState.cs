using Game.Domain.Events;

namespace Game.Core.States
{
    public sealed class ZoneTransitionState : IGameState
    {
        private readonly GameStateMachine _machine;
        private SubscriptionScope _subs;

        public ZoneTransitionState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            _machine.Context.Session.AdvanceZone();

            _subs = new SubscriptionScope(_machine.Context.Bus);
            _subs.Subscribe<ZoneTransitionAnimationCompletedEvent>(OnAnimationCompleted);
        }

        public void Exit()
        {
            _subs?.Dispose();
            _subs = null;
        }

        public void Tick(float deltaTime) { }

        private void OnAnimationCompleted(ZoneTransitionAnimationCompletedEvent _)
        {
            _machine.ChangeState<IdleState>();
        }
    }
}