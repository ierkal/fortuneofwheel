using Game.Domain.Events;
using UnityEngine;

namespace Game.Presentation 
{
    public sealed class EventBusProvider : MonoBehaviour
    {
        public IEventBus Bus { get; private set; }
        public void Initialize(IEventBus bus) => Bus = bus;
    }
}