using UnityEngine;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Data.Wheels;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class BonusRewardDispatcher : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private SuperZoneBonusCatalogSO _bonusCatalog;

        [Header("Tier")]
        [Tooltip("Tier whose zones trigger a bonus reward (typically the gold/super tier).")]
        [SerializeField] private WheelConfigSO _bonusTier;

        private SubscriptionScope _subs;
        private int _currentZone = 1;
        private int _bonusZonesEncountered;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning("[BonusRewardDispatcher] Bus unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<ZoneTransitionAnimationCompletedEvent>(OnZoneTransitionCompleted);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnZoneChanged(ZoneChangedEvent e)
        {
            _currentZone = e.NewZone;
        }

        private void OnZoneTransitionCompleted(ZoneTransitionAnimationCompletedEvent _)
        {
            if (_bonusTier == null) return;
            if (_zoneProgression.ResolveConfigForZone(_currentZone) != _bonusTier) return;

            int index = _bonusZonesEncountered;
            _bonusZonesEncountered++;

            RewardSO bonus = _bonusCatalog?.GetByIndexOrNull(index);
            if (bonus == null) return;

            _busProvider.Bus.Publish(new BonusRewardEvent(_currentZone, bonus.Id));
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            _currentZone = 1;
            _bonusZonesEncountered = 0;
        }
    }
}
