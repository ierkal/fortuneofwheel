using DG.Tweening;
using UnityEngine;
using Game.Data.Configs;
using Game.Domain.Events;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class WheelSwapper : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameConfigSO _config;

        [Header("Tier wheels")]
        [SerializeField] private GameObject _bronzeWheel;
        [SerializeField] private GameObject _silverWheel;
        [SerializeField] private GameObject _goldWheel;

        [Header("Animation")]
        [SerializeField] private Ease _shrinkEase = Ease.InQuad;
        [SerializeField] private Ease _growEase = Ease.OutBack;

        private SubscriptionScope _subs;
        private WheelTier _currentTier = WheelTier.Silver;
        private Sequence _activeSequence;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning($"[WheelSwapper:{name}] Bus unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
            _subs.Subscribe<RevivedEvent>(OnRevived);
            _currentTier = WheelTier.Silver;
            ApplyActiveTier(WheelTier.Silver, immediate: true);
        }
        private void OnRevived(RevivedEvent e)
        {
            if (_currentTier == WheelTier.Silver) return;
            _currentTier = WheelTier.Silver;
            ApplyActiveTier(WheelTier.Silver, immediate: true);
        }
        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
            _activeSequence?.Kill();
            _activeSequence = null;
        }

        private void OnZoneChanged(ZoneChangedEvent e)
        {
            Debug.Log($"[WheelSwapper] OnZoneChanged: previousZone={e.PreviousZone}, newZone={e.NewZone}, newTier={e.NewTier}, _currentTier={_currentTier}");
    
            if (e.NewTier == _currentTier)
            {
                Debug.Log($"[WheelSwapper] Same tier, skipping swap.");
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
                return;
            }
    
            Debug.Log($"[WheelSwapper] Swapping {_currentTier} -> {e.NewTier}");
            WheelTier from = _currentTier;
            WheelTier to = e.NewTier;
            _currentTier = to;
            PlayHeartbeat(from, to);
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            _activeSequence?.Kill();
            _activeSequence = null;
            _currentTier = WheelTier.Silver;
            ApplyActiveTier(WheelTier.Silver, immediate: true);
        }

        private void PlayHeartbeat(WheelTier from, WheelTier to)
        {
            GameObject fromWheel = GetWheelGO(from);
            GameObject toWheel = GetWheelGO(to);

            if (fromWheel == null || toWheel == null)
            {
                Debug.LogError(
                    $"[WheelSwapper] Missing wheel reference for {from}→{to}. " +
                    $"Skipping animation.");
                ApplyActiveTier(to, immediate: true);
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
                return;
            }

            fromWheel.transform.localScale = Vector3.one;
            toWheel.SetActive(false);
            toWheel.transform.localScale = Vector3.zero;

            float halfDuration = _config.WheelSwapDuration * 0.5f;

            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            _activeSequence.Append(
                fromWheel.transform.DOScale(0f, halfDuration).SetEase(_shrinkEase));

            _activeSequence.AppendCallback(() =>
            {
                fromWheel.SetActive(false);
                fromWheel.transform.localScale = Vector3.one;   
                toWheel.SetActive(true);
            });

            _activeSequence.Append(
                toWheel.transform.DOScale(1f, halfDuration).SetEase(_growEase));

            _activeSequence.OnComplete(() =>
            {
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
            });
        }

        private void ApplyActiveTier(WheelTier tier, bool immediate)
        {
            _bronzeWheel?.SetActive(tier == WheelTier.Bronze);
            _silverWheel?.SetActive(tier == WheelTier.Silver);
            _goldWheel?.SetActive(tier == WheelTier.Gold);

            if (immediate)
            {
                if (_bronzeWheel != null) _bronzeWheel.transform.localScale = Vector3.one;
                if (_silverWheel != null) _silverWheel.transform.localScale = Vector3.one;
                if (_goldWheel != null) _goldWheel.transform.localScale = Vector3.one;
            }
        }

        private GameObject GetWheelGO(WheelTier tier)
        {
            switch (tier)
            {
                case WheelTier.Bronze: return _bronzeWheel;
                case WheelTier.Silver: return _silverWheel;
                case WheelTier.Gold:   return _goldWheel;
                default: return null;
            }
        }
    }
}