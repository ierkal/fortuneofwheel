using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class InfoPanelView : MonoBehaviour
    {
        public enum PanelType { Safe, Super }

        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private ZoneProgressionSO _zoneProgression;

        [Header("Mode")]
        [SerializeField] private PanelType _type;

        [Header("Display")]
        [SerializeField] private TMP_Text _zoneNumberText;

        [Header("Super-only")]
        [SerializeField] private SuperZoneBonusCatalogSO _bonusCatalog;
        [SerializeField] private Image _rewardIconImage;

        private SubscriptionScope _subs;

        public PanelType Type => _type;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning($"[InfoPanelView:{name}] Bus unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);

            Refresh(1);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnZoneChanged(ZoneChangedEvent e) => Refresh(e.NewZone);
        private void OnSessionReset(SessionResetEvent _) => Refresh(1);

        private void Refresh(int currentZone)
        {
            if (_type == PanelType.Safe)
            {
                int nextSafe = ComputeNextSafeZone(currentZone);
                _zoneNumberText.text = nextSafe.ToString();
            }
            else
            {
                int superInterval = _zoneProgression.SuperInterval;
                int nextSuperZone = ((currentZone / superInterval) + 1) * superInterval;
                int nextIndex = (nextSuperZone / superInterval) - 1;

                RewardSO bonusReward = _bonusCatalog != null
                    ? _bonusCatalog.GetByIndexOrNull(nextIndex)
                    : null;

                if (bonusReward != null)
                {
                    _zoneNumberText.text = nextSuperZone.ToString();
                    _rewardIconImage.sprite = bonusReward.Icon;
                    _rewardIconImage.enabled = true;
                    gameObject.SetActive(true);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }

        private int ComputeNextSafeZone(int currentZone)
        {
            int safeInterval = _zoneProgression.SafeInterval;
            int superInterval = _zoneProgression.SuperInterval;

            int next = ((currentZone / safeInterval) + 1) * safeInterval;
            while (next % superInterval == 0)
            {
                next += safeInterval;
            }
            return next;
        }
    }
}