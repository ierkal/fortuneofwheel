using System.Collections.Generic;
using UnityEngine;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Data.Wheels;
using Game.Domain.Events;
using Game.Domain.Rewards;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class WheelSlotPopulator : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private RewardCatalogSO _catalog;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private WheelSwapper _swapper;

        private readonly RewardScaler _scaler = new RewardScaler();
        private SubscriptionScope _subs;
        private int _currentZone = 1;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning("[WheelSlotPopulator] Bus unavailable.");
                PopulateAll();
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);

            PopulateAll();
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnZoneChanged(ZoneChangedEvent e)
        {
            _currentZone = e.NewZone;
            PopulateAll();
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            _currentZone = 1;
            PopulateAll();
        }

        private void PopulateAll()
        {
            IReadOnlyList<WheelConfigSO> configs = _zoneProgression.UniqueConfigs();
            for (int i = 0; i < configs.Count; i++)
            {
                WheelConfigSO config = configs[i];
                Wheel wheel = config.CachedWheel;
                WheelView view = _swapper.GetView(wheel);
                if (view == null) continue;
                PopulateTier(wheel, view.Slots);
            }
        }

        private void PopulateTier(Wheel wheel, IReadOnlyList<WheelSlotView> slots)
        {
            if (wheel == null || slots == null) return;

            int count = Mathf.Min(slots.Count, wheel.Slices.Count);
            for (int i = 0; i < count; i++)
            {
                SliceData slice = wheel.Slices[i];
                Reward scaled = _scaler.Scale(slice, _currentZone);

                if (!_catalog.TryGet(slice.RewardId, out RewardSO rewardSO))
                {
                    Debug.LogWarning(
                        $"[WheelSlotPopulator] No RewardSO for '{slice.RewardId.Value}'. Slot {i} blank.");
                    slots[i].Configure(null, 0);
                    continue;
                }
                slots[i].Configure(rewardSO, scaled.Amount);
            }
        }
    }
}
