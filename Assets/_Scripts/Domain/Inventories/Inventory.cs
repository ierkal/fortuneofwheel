using System;
using System.Collections.Generic;
using Game.Domain.Rewards;

namespace Game.Domain.Inventories
{
    public sealed class Inventory
    {
        private readonly Dictionary<RewardId, int> _entries = new Dictionary<RewardId, int>();

        public IReadOnlyDictionary<RewardId, int> Entries => _entries;

        public void Add(Reward reward) => Add(reward.Id, reward.Amount);

        public void Add(RewardId id, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount), amount,
                    "Amount must be non-negative. Inventory does not support removal.");
            }
            if (amount == 0)
            {
                return;
            }

            if (_entries.TryGetValue(id, out int current))
            {
                _entries[id] = current + amount;
            }
            else
            {
                _entries[id] = amount;
            }
        }

        public int GetCount(RewardId id)
        {
            return _entries.TryGetValue(id, out int count) ? count : 0;
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}