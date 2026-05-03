using UnityEngine;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class BonusRewardDispatcher : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private SuperZoneBonusCatalogSO _bonusCatalog;

        private SubscriptionScope _subs;
        private int _currentZone = 1;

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
            int superInterval = _zoneProgression.SuperInterval;
            if (_currentZone <= 0 || _currentZone % superInterval != 0)
            {
                return;
            }

            int index = (_currentZone / superInterval) - 1;
            RewardSO bonus = _bonusCatalog?.GetByIndexOrNull(index);
            if (bonus == null)
            {
                return;
            }

            _busProvider.Bus.Publish(new BonusRewardEvent(_currentZone, bonus.Id));
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            _currentZone = 1;
        }
    }
}