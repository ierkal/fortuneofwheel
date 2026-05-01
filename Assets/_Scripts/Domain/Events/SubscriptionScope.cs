using System;
using System.Collections.Generic;

namespace Game.Domain.Events
{
    public sealed class SubscriptionScope : IDisposable
    {
        private readonly IEventBus _bus;
        private readonly List<Action> _unsubscribers = new List<Action>();

        public SubscriptionScope(IEventBus bus)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            _bus.Subscribe(handler);
            _unsubscribers.Add(() => _bus.Unsubscribe(handler));
        }

        public void Dispose()
        {
            for (int i = _unsubscribers.Count - 1; i >= 0; i--)
            {
                _unsubscribers[i]();
            }
            _unsubscribers.Clear();
        }
    }
}