using Game.Domain.Wheels;

namespace Game.Core.States
{
    public sealed class SpinningState : IGameState
    {
        private readonly GameStateMachine _machine;

        public SpinningState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            SpinResult result = _machine.Context.Session.Spin();
            _machine.Context.PendingSpin = result;

            if (result.IsBomb)
            {
                _machine.ChangeState<BombHitState>();
            }
            else
            {
                _machine.ChangeState<RevealingState>();
            }
        }

        public void Exit() { }
        public void Tick(float deltaTime) { }
    }
}