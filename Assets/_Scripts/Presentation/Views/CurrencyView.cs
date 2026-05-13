using TMPro;
using UnityEngine;
using Game.Data.Rewards;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class CurrencyView : MonoBehaviour
    {
        [SerializeField] private RewardSO _reward;
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameSessionProvider _sessionProvider;
        [SerializeField] private TMP_Text _countText;

        private SubscriptionScope _subs;

        private void OnEnable()
        {
            if (!Validate()) return;

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);

            Refresh();
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        public void SetCount(int count)
        {
            if (_countText != null) _countText.text = count.ToString();
        }

        private void OnInventoryChanged(InventoryChangedEvent e)
        {
            if (e.Id != _reward.Id) return;
            SetCount(e.NewTotal);
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (_sessionProvider == null || _sessionProvider.Session == null) return;
            SetCount(_sessionProvider.Session.Inventory.GetCount(_reward.Id));
        }

        private bool Validate()
        {
            if (_reward == null)
            {
                Debug.LogError($"[CurrencyView:{name}] _reward is unassigned.");
                return false;
            }
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogError($"[CurrencyView:{name}] _busProvider is unassigned or uninitialized.");
                return false;
            }
            if (_sessionProvider == null)
            {
                Debug.LogError($"[CurrencyView:{name}] _sessionProvider is unassigned.");
                return false;
            }
            if (_countText == null)
            {
                Debug.LogError($"[CurrencyView:{name}] _countText is unassigned.");
                return false;
            }
            return true;
        }
    }
}
