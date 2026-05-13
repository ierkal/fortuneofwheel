using System.Collections.Generic;
using Game.Domain.Rewards;

namespace Game.Domain.Events
{
    public readonly struct RevivedEvent
    {
        public int ZoneNumber { get; }
        public IReadOnlyList<Reward> Spent { get; }

        public RevivedEvent(int zoneNumber, IReadOnlyList<Reward> spent)
        {
            ZoneNumber = zoneNumber;
            Spent = spent;
        }
    }
}
