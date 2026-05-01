using DG.Tweening;
using Game.Data.Configs;
using Game.Domain.Events;
using Game.Domain.Wheels;
using Game.Presentation;
using UnityEngine;

namespace _Scripts.Presentation.Views
{
    public sealed class WheelView : MonoBehaviour
    {
        [SerializeField] private RectTransform _wheelRoot;
        [SerializeField] private GameConfigSO _config;
        [SerializeField, Min(1)] private int _fullRotations = 4;
        [SerializeField] private Ease _spinEase = Ease.OutQuart;
        [SerializeField] private EventBusProvider _busProvider;
        private SubscriptionScope _subs;
    
        // GameInstaller injects bus via a public Initialize(bus) method,
        // OR WheelView finds it via FindObjectOfType<GameInstaller>() — TBD.
    
        private void OnEnable()
        {
            _subs?.Dispose();
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<SpinResolvedEvent>(OnSpinResolved);
        }
    
        private void OnDisable()
        {
            _subs?.Dispose();
        }
    
        private void OnSpinResolved(SpinResolvedEvent e)
        {

            float anglePerSlice = -360f / Wheel.SliceCount;
            float targetAngle = anglePerSlice * (_fullRotations * Wheel.SliceCount + e.SliceIndex);
        
            _wheelRoot
                .DOLocalRotate(new Vector3(0, 0, targetAngle), _config.SpinDuration, RotateMode.LocalAxisAdd)
                .SetEase(_spinEase)
                .OnComplete(() => _busProvider.Bus.Publish(new SpinAnimationCompletedEvent()));
        }
    }
}