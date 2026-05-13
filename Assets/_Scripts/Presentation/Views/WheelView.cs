using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Game.Data.Configs;
using Game.Domain.Events;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class WheelView : MonoBehaviour
    {
        [Header("Spin rotation")]
        [SerializeField] private RectTransform _wheelRoot;
        [SerializeField] private GameConfigSO _config;
        [SerializeField, Min(1)] private int _fullRotations = 4;
        [SerializeField] private Ease _spinEase = Ease.OutQuart;
        [SerializeField] private EventBusProvider _busProvider;

        [Header("Slots")]
        [SerializeField] private WheelSlotView[] _slots;

        public IReadOnlyList<WheelSlotView> Slots => _slots;

        private SubscriptionScope _subs;
        private Tween _activeSpin;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null) return;
            _subs?.Dispose();
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<SpinResolvedEvent>(OnSpinResolved);
            _subs.Subscribe<SpinSkipRequestedEvent>(OnSkipRequested);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _activeSpin?.Kill();
            _activeSpin = null;
        }

        private void OnSpinResolved(SpinResolvedEvent e)
        {
            float currentNorm = _wheelRoot.localEulerAngles.z % 360f;
            if (currentNorm > 0) currentNorm -= 360f;

            float anglePerSlice = 360f / Wheel.SliceCount;
            float targetNorm = (anglePerSlice * e.SliceIndex) % 360f;
            if (targetNorm > 0) targetNorm -= 360f;

            float delta = targetNorm - currentNorm;
            if (delta > 0) delta -= 360f;
            float totalDelta = -360f * _fullRotations + delta;

            _activeSpin = _wheelRoot
                .DOLocalRotate(new Vector3(0, 0, totalDelta), _config.SpinDuration, RotateMode.LocalAxisAdd)
                .SetEase(_spinEase)
                .OnComplete(() =>
                {
                    _activeSpin = null;
                    _busProvider.Bus.Publish(new SpinAnimationCompletedEvent());
                });
        }

        private void OnSkipRequested(SpinSkipRequestedEvent _)
        {
            if (_activeSpin == null || !_activeSpin.IsActive()) return;

            _activeSpin.Complete(withCallbacks: true);
        }
    }
}
