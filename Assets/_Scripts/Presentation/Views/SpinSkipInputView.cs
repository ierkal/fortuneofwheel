using UnityEngine;
using UnityEngine.UI;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class SpinSkipInputView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private Button _fullScreenButton;
        [SerializeField] private GameObject _hintRoot;

        private SubscriptionScope _subs;

        private void Awake()
        {
            if (_fullScreenButton != null)
            {
                _fullScreenButton.onClick.RemoveAllListeners();
                _fullScreenButton.onClick.AddListener(OnTap);
            }
        }

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning($"[SpinSkipInputView:{name}] Bus unavailable.");
                return;
            }

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<SpinStartedEvent>(OnSpinStarted);
            _subs.Subscribe<SpinAnimationCompletedEvent>(OnSpinCompleted);

            SetActiveState(false);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnSpinStarted(SpinStartedEvent _)
        {
            SetActiveState(true);
        }

        private void OnSpinCompleted(SpinAnimationCompletedEvent _)
        {
            SetActiveState(false);
        }

        private void OnTap()
        {
            _busProvider.Bus.Publish(new SpinSkipRequestedEvent());
        }

        private void SetActiveState(bool active)
        {
            if (_fullScreenButton != null) _fullScreenButton.gameObject.SetActive(active);
            if (_hintRoot != null) _hintRoot.SetActive(active);
        }
    }
}