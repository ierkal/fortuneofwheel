using Game.Domain.Events;
using Game.Domain.Wheels;

namespace Game.Core.States
{
    public sealed class SpinningState : IGameState
    {
        private readonly GameStateMachine _machine;
        private SubscriptionScope _subs;

        public SpinningState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            SpinResult result = _machine.Context.Session.Spin();
            _machine.Context.PendingSpin = result;

            _subs = new SubscriptionScope(_machine.Context.Bus);
            _subs.Subscribe<SpinAnimationCompletedEvent>(OnAnimationCompleted);
        }

        public void Exit()
        {
            _subs?.Dispose();
            _subs = null;
        }

        public void Tick(float deltaTime) { }

        private void OnAnimationCompleted(SpinAnimationCompletedEvent _)
        {
            SpinResult result = _machine.Context.PendingSpin;
            if (result.IsBomb)
            {
                _machine.ChangeState<BombHitState>();
            }
            else
            {
                _machine.ChangeState<RevealingState>();
            }
        }
    }
}