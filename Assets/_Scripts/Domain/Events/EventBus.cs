using System;
using System.Collections.Generic;

namespace Game.Domain.Events
{
    public sealed class EventBus : IEventBus
    {
        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type type = typeof(T);
            if (_handlers.TryGetValue(type, out Delegate existing))
            {
                _handlers[type] = Delegate.Combine(existing, handler);
            }
            else
            {
                _handlers[type] = handler;
            }
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type type = typeof(T);
            if (!_handlers.TryGetValue(type, out Delegate existing))
            {
                return;
            }

            Delegate remaining = Delegate.Remove(existing, handler);
            if (remaining == null)
            {
                _handlers.Remove(type);
            }
            else
            {
                _handlers[type] = remaining;
            }
        }

        public void Publish<T>(T eventData) where T : struct
        {
            Type type = typeof(T);
            if (_handlers.TryGetValue(type, out Delegate existing))
            {
                ((Action<T>)existing).Invoke(eventData);
            }
        }
    }
}