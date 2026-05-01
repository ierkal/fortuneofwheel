using System;
using System.Collections.Generic;
using Game.Domain.Wheels;

namespace Game.Core.States
{
    public sealed class GameStateMachine
    {
        private readonly Dictionary<Type, IGameState> _states = new Dictionary<Type, IGameState>();

        public IGameState Current { get; private set; }
        public StateContext Context { get; }

        public event Action<IGameState> StateChanged;

        public GameStateMachine(StateContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #region Registration & transitions

        public void Register<T>(T state) where T : class, IGameState
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            _states[typeof(T)] = state;
        }

        public T Get<T>() where T : class, IGameState
        {
            if (!_states.TryGetValue(typeof(T), out IGameState state))
            {
                throw new InvalidOperationException($"State {typeof(T).Name} is not registered.");
            }
            return (T)state;
        }

        public void ChangeState<T>() where T : class, IGameState
        {
            if (!_states.TryGetValue(typeof(T), out IGameState next))
            {
                throw new InvalidOperationException($"State {typeof(T).Name} is not registered.");
            }
            Current?.Exit();
            Current = next;
            Current.Enter();
            StateChanged?.Invoke(Current);
        }

        public void Tick(float deltaTime)
        {
            Current?.Tick(deltaTime);
        }

        #endregion

        #region External input

        public void RequestSpin()
        {
            if (Current is IdleState)
            {
                ChangeState<SpinningState>();
            }
        }

        public void RequestLeave()
        {
            if (Current is IdleState && IsLeaveAvailable())
            {
                Context.Session.Leave();
                ChangeState<GameOverState>();
            }
        }

        public void RequestRevive()
        {
            if (Current is BombHitState && Context.Session.TryRevive())
            {
                ChangeState<IdleState>();
            }
        }

        public void RequestGiveUp()
        {
            if (Current is BombHitState)
            {
                Context.Session.GiveUp();
                ChangeState<GameOverState>();
            }
        }

        public void RequestRestart()
        {
            if (Current is GameOverState)
            {
                ChangeState<IdleState>();
            }
        }

        #endregion

        #region Private helpers

        private bool IsLeaveAvailable()
        {
            // Leave is only available on safe (Silver) and super (Gold) zones.
            WheelTier tier = Context.Session.CurrentTier;
            return tier == WheelTier.Silver || tier == WheelTier.Gold;
        }

        #endregion
    }
}