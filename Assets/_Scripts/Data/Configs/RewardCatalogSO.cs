using System.Collections.Generic;
using Game.Data.Rewards;
using UnityEngine;
using Game.Domain.Rewards;

namespace Game.Data.Configs
{
    /// <summary>
    /// Maps RewardId -> RewardSO for runtime lookup. Used by views that
    /// need to display a reward by its domain-layer id (icon, display
    /// name, etc.). Built once on first access; subsequent lookups are
    /// O(1).
    /// </summary>
    [CreateAssetMenu(fileName = "RewardCatalog", menuName = "Game/Reward Catalog")]
    public sealed class RewardCatalogSO : ScriptableObject
    {
        [SerializeField] private RewardSO[] _rewards;

        private Dictionary<string, RewardSO> _byId;

        public RewardSO Get(RewardId id)
        {
            EnsureBuilt();
            if (_byId.TryGetValue(id.Value, out RewardSO so))
            {
                return so;
            }
            throw new KeyNotFoundException(
                $"RewardCatalog has no entry for reward id '{id.Value}'. " +
                $"Add the corresponding RewardSO to the catalog asset.");
        }

        public bool TryGet(RewardId id, out RewardSO so)
        {
            EnsureBuilt();
            return _byId.TryGetValue(id.Value, out so);
        }

        private void EnsureBuilt()
        {
            if (_byId != null) return;

            _byId = new Dictionary<string, RewardSO>(_rewards.Length);
            for (int i = 0; i < _rewards.Length; i++)
            {
                RewardSO so = _rewards[i];
                if (so == null)
                {
                    Debug.LogError($"RewardCatalog '{name}' has a null entry at index {i}.");
                    continue;
                }
                string idValue = so.Id.Value;
                if (_byId.ContainsKey(idValue))
                {
                    Debug.LogError($"RewardCatalog '{name}' has duplicate id '{idValue}' " +
                                   $"at index {i}. Each reward id must be unique.");
                    continue;
                }
                _byId[idValue] = so;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Force rebuild next access so editor edits to the array are reflected.
            _byId = null;
        }
#endif
    }
}