using DG.Tweening;
using TMPro;
using UnityEngine;
using Game.Data.Configs;
using Game.Domain.Events;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class CurrencyView : MonoBehaviour
    {
        public enum CurrencyType { Gold, Cash }

        [SerializeField] private CurrencyType _type;
        [SerializeField] private TMP_Text _countText;

        public CurrencyType Type => _type;

        public void SetCount(int count)
        {
            _countText.text = count.ToString();
        }
    }
}