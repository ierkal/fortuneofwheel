using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class LeaveSummaryView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private RewardCatalogSO _catalog;

        [Header("Panel")]
        [SerializeField] private GameObject _panelRoot;

        [Header("Display")]
        [SerializeField] private TMP_Text _zoneReachedText;
        [SerializeField] private RectTransform _itemsParent;
        [SerializeField] private LeaveSummarySlotView _slotPrefab;

        private SubscriptionScope _subs;
        private readonly List<LeaveSummarySlotView> _activeSlots = new List<LeaveSummarySlotView>();

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning($"[LeaveSummaryView:{name}] Bus unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<LeaveSummaryEvent>(OnLeaveSummary);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnLeaveSummary(LeaveSummaryEvent e)
        {
            ClearItems();

            if (_zoneReachedText != null)
            {
                _zoneReachedText.text = $"Zone {e.ZoneReached}";
            }

            for (int i = 0; i < e.Rewards.Count; i++)
            {
                Reward reward = e.Rewards[i];
                if (!_catalog.TryGet(reward.Id, out RewardSO rewardSO))
                {
                    Debug.LogWarning(
                        $"[LeaveSummaryView] No RewardSO for '{reward.Id.Value}'. Slot skipped.");
                    continue;
                }

                LeaveSummarySlotView slot = Instantiate(_slotPrefab, _itemsParent);
                slot.Configure(rewardSO, reward.Amount);
                _activeSlots.Add(slot);
            }

            if (_panelRoot != null) _panelRoot.SetActive(true);
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            ClearItems();
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void ClearItems()
        {
            for (int i = 0; i < _activeSlots.Count; i++)
            {
                if (_activeSlots[i] != null)
                {
                    Destroy(_activeSlots[i].gameObject);
                }
            }
            _activeSlots.Clear();
        }
    }
}