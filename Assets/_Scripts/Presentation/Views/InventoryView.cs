using System.Collections.Generic;
using UnityEngine;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class InventoryView : MonoBehaviour
    {
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private RewardCatalogSO _catalog;
        [SerializeField] private RectTransform _slotsParent;
        [SerializeField] private InventorySlotView _slotPrefab;

        private readonly Dictionary<string, InventorySlotView> _slotsById =
            new Dictionary<string, InventorySlotView>();

        private SubscriptionScope _subs;

        private void OnEnable()
        {
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<RevealedEvent>(OnRevealed);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        public InventorySlotView GetOrCreateSlot(RewardId id)
        {
            string key = id.Value;
            if (_slotsById.TryGetValue(key, out InventorySlotView existing))
            {
                return existing;
            }

            if (!_catalog.TryGet(id, out RewardSO rewardSO))
            {
                Debug.LogError(
                    $"[InventoryView] Catalog has no entry for '{key}'. Slot not created.");
                return null;
            }

            InventorySlotView slot = Instantiate(_slotPrefab, _slotsParent);
            slot.Setup(rewardSO);
            _slotsById[key] = slot;
            return slot;
        }

        private void OnRevealed(RevealedEvent e)
        {
            GetOrCreateSlot(e.Reward.Id);
        }
        private void OnSessionReset(SessionResetEvent _)
        {
            foreach (var pair in _slotsById)
            {
                Destroy(pair.Value.gameObject);
            }
            _slotsById.Clear();
        }
    }
}