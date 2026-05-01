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
            Debug.Log($"[WheelView:{name}] OnEnable starting. Bus null? {_busProvider == null || _busProvider.Bus == null}");
    
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogError($"[WheelView:{name}] Bus is null at OnEnable — bailing.");
                return;
            }
    
            _subs?.Dispose();
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<SpinResolvedEvent>(OnSpinResolved);
    
            Debug.Log($"[WheelView:{name}] Subscribed to SpinResolvedEvent on bus {_busProvider.Bus.GetHashCode()}");
        }
    
        private void OnDisable()
        {
            _subs?.Dispose();
        }
    
        private void OnSpinResolved(SpinResolvedEvent e)
        {
            Debug.Log($"[WheelView:{name}] OnSpinResolved sliceIndex={e.SliceIndex}");

            float anglePerSlice = -360f / Wheel.SliceCount;
            float targetAngle = anglePerSlice * (_fullRotations * Wheel.SliceCount + e.SliceIndex);
        
            _wheelRoot
                .DOLocalRotate(new Vector3(0, 0, targetAngle), _config.SpinDuration, RotateMode.LocalAxisAdd)
                .SetEase(_spinEase)
                .OnComplete(() => _busProvider.Bus.Publish(new SpinAnimationCompletedEvent()));
        }
    }
}