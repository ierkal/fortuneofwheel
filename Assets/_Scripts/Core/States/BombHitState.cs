namespace Game.Core.States
{
    public sealed class BombHitState : IGameState
    {
        private readonly GameStateMachine _machine;

        public BombHitState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            _machine.Context.Session.ApplyBomb();
            _machine.Context.PendingSpin = default;
        }

        public void Exit() { }
        public void Tick(float deltaTime) { }
    }
}