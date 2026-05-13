using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Game.Data.Configs;
using Game.Data.Wheels;
using Game.Domain.Events;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class WheelSwapper : MonoBehaviour
    {
        [Serializable]
        public sealed class WheelEntry
        {
            public WheelConfigSO Config;
            public WheelView View;
        }

        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameSessionProvider _sessionProvider;
        [SerializeField] private GameConfigSO _config;

        [Header("Wheels (one per tier, scene refs)")]
        [SerializeField] private WheelEntry[] _wheels;

        [Header("Animation")]
        [SerializeField] private Ease _shrinkEase = Ease.InQuad;
        [SerializeField] private Ease _growEase = Ease.OutBack;

        private readonly Dictionary<Wheel, WheelView> _byWheel = new Dictionary<Wheel, WheelView>();
        private readonly List<WheelView> _instances = new List<WheelView>();

        private SubscriptionScope _subs;
        private Wheel _currentWheel;
        private Sequence _activeSequence;
        private bool _initialized;

        public IReadOnlyList<WheelView> AllViews => _instances;

        public WheelView GetView(Wheel wheel)
        {
            if (wheel == null) return null;
            EnsureInitialized();
            return _byWheel.TryGetValue(wheel, out WheelView view) ? view : null;
        }

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            if (_wheels == null) return;

            for (int i = 0; i < _wheels.Length; i++)
            {
                WheelEntry entry = _wheels[i];
                if (entry == null || entry.Config == null || entry.View == null) continue;

                entry.View.gameObject.SetActive(false);
                _byWheel[entry.Config.CachedWheel] = entry.View;
                _instances.Add(entry.View);
            }
        }

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning($"[WheelSwapper:{name}] Bus unavailable.");
                return;
            }
            if (_sessionProvider == null || _sessionProvider.Session == null)
            {
                Debug.LogWarning($"[WheelSwapper:{name}] Session unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
            _subs.Subscribe<RevivedEvent>(OnRevived);

            _currentWheel = _sessionProvider.Session.CurrentWheel;
            ApplyActiveWheel(_currentWheel, immediate: true);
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
            Wheel newWheel = e.NewWheel;
            if (ReferenceEquals(newWheel, _currentWheel))
            {
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
                return;
            }

            Wheel from = _currentWheel;
            _currentWheel = newWheel;
            PlayHeartbeat(from, newWheel);
        }

        private void OnRevived(RevivedEvent e)
        {
            Wheel newWheel = _sessionProvider.Session.CurrentWheel;
            if (ReferenceEquals(newWheel, _currentWheel)) return;
            _currentWheel = newWheel;
            ApplyActiveWheel(newWheel, immediate: true);
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            _activeSequence?.Kill();
            _activeSequence = null;
            _currentWheel = _sessionProvider.Session.CurrentWheel;
            ApplyActiveWheel(_currentWheel, immediate: true);
        }

        private void PlayHeartbeat(Wheel from, Wheel to)
        {
            WheelView fromView = GetView(from);
            WheelView toView = GetView(to);

            if (fromView == null || toView == null)
            {
                Debug.LogError(
                    $"[WheelSwapper] Missing wheel view for swap. Skipping animation.");
                ApplyActiveWheel(to, immediate: true);
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
                return;
            }

            fromView.transform.localScale = Vector3.one;
            toView.gameObject.SetActive(false);
            toView.transform.localScale = Vector3.zero;

            float halfDuration = _config.WheelSwapDuration * 0.5f;

            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            _activeSequence.Append(
                fromView.transform.DOScale(0f, halfDuration).SetEase(_shrinkEase));

            _activeSequence.AppendCallback(() =>
            {
                fromView.gameObject.SetActive(false);
                fromView.transform.localScale = Vector3.one;
                toView.gameObject.SetActive(true);
            });

            _activeSequence.Append(
                toView.transform.DOScale(1f, halfDuration).SetEase(_growEase));

            _activeSequence.OnComplete(() =>
            {
                _busProvider.Bus.Publish(new WheelSwapCompletedEvent());
            });
        }

        private void ApplyActiveWheel(Wheel wheel, bool immediate)
        {
            WheelView active = GetView(wheel);
            for (int i = 0; i < _instances.Count; i++)
            {
                WheelView v = _instances[i];
                bool isActive = ReferenceEquals(v, active);
                v.gameObject.SetActive(isActive);
                if (immediate) v.transform.localScale = Vector3.one;
            }
        }
    }
}
