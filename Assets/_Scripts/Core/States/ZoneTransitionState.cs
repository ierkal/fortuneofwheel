namespace Game.Core.States
{
    public sealed class ZoneTransitionState : IGameState
    {
        private readonly GameStateMachine _machine;

        public ZoneTransitionState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            _machine.Context.Session.AdvanceZone();
            _machine.ChangeState<IdleState>();
        }

        public void Exit() { }
        public void Tick(float deltaTime) { }
    }
}