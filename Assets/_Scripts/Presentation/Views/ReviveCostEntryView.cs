using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Game.Data.Rewards;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class ReviveCostEntryView : MonoBehaviour
    {
        [SerializeField] private RewardSO _reward;
        [SerializeField] private GameSessionProvider _sessionProvider;
        [SerializeField] private TMP_Text _amountText;

        private void OnEnable()
        {
            if (!Validate()) return;
            Refresh();
        }

        private void Refresh()
        {
            int amount = 0;
            IReadOnlyList<Reward> cost = _sessionProvider.Session.ReviveCost;
            for (int i = 0; i < cost.Count; i++)
            {
                if (cost[i].Id == _reward.Id) { amount = cost[i].Amount; break; }
            }
            _amountText.text = amount.ToString();
        }

        private bool Validate()
        {
            if (_reward == null)
            {
                Debug.LogError($"[ReviveCostEntryView:{name}] _reward is unassigned.");
                return false;
            }
            if (_sessionProvider == null || _sessionProvider.Session == null)
            {
                Debug.LogError($"[ReviveCostEntryView:{name}] _sessionProvider is unassigned or uninitialized.");
                return false;
            }
            if (_amountText == null)
            {
                Debug.LogError($"[ReviveCostEntryView:{name}] _amountText is unassigned.");
                return false;
            }
            return true;
        }
    }
}
