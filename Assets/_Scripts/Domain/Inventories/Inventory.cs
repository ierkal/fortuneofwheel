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
                    "Amount must be non-negative. Use Spend to subtract.");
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

        public bool CanAfford(IReadOnlyList<Reward> cost)
        {
            if (cost == null) throw new ArgumentNullException(nameof(cost));
            for (int i = 0; i < cost.Count; i++)
            {
                Reward c = cost[i];
                if (c.Amount < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(cost), c.Amount,
                        "Cost amounts must be non-negative.");
                }
                if (GetCount(c.Id) < c.Amount) return false;
            }
            return true;
        }

        public void Spend(IReadOnlyList<Reward> cost)
        {
            if (!CanAfford(cost))
            {
                throw new InvalidOperationException(
                    "Insufficient balance to spend the requested cost.");
            }
            for (int i = 0; i < cost.Count; i++)
            {
                Reward c = cost[i];
                if (c.Amount == 0) continue;
                int next = _entries[c.Id] - c.Amount;
                if (next == 0) _entries.Remove(c.Id);
                else _entries[c.Id] = next;
            }
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}