using System.Collections.Generic;
using Game.Domain.Rewards;

namespace Game.Domain.Events
{
    public readonly struct LeaveSummaryEvent
    {
        public int ZoneReached { get; }
        public IReadOnlyList<Reward> Rewards { get; }

        public LeaveSummaryEvent(int zoneReached, IReadOnlyList<Reward> rewards)
        {
            ZoneReached = zoneReached;
            Rewards = rewards;
        }
    }
}