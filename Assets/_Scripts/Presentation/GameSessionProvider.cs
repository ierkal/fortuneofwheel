using UnityEngine;
using Game.Domain;

namespace Game.Presentation
{
    public sealed class GameSessionProvider : MonoBehaviour
    {
        public GameSession Session { get; private set; }
        public void Initialize(GameSession session) => Session = session;
    }
}
