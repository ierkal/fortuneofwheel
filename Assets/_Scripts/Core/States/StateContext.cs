using System;
using Game.Domain;
using Game.Domain.Events;
using Game.Domain.Wheels;

namespace Game.Core.States
{
    public sealed class StateContext
    {
        public GameSession Session { get; }
        public IEventBus Bus { get; }

        public SpinResult PendingSpin { get; set; }

        public StateContext(GameSession session, IEventBus bus)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            Bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }
    }
}