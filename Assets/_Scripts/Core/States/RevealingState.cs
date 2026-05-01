namespace Game.Core.States
{
    public sealed class RevealingState : IGameState
    {
        private readonly GameStateMachine _machine;

        public RevealingState(GameStateMachine machine)
        {
            _machine = machine;
        }

        public void Enter()
        {
            _machine.Context.Session.ApplyReward(_machine.Context.PendingSpin.Reward);
            _machine.Context.PendingSpin = default;
            _machine.ChangeState<ZoneTransitionState>();
        }

        public void Exit() { }
        public void Tick(float deltaTime) { }
    }
}