using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Rewards;

namespace Game.Presentation.Views
{
    public sealed class WheelSlotView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _amountText;

        public void Configure(RewardSO rewardSO, int amount)
        {
            if (rewardSO != null)
            {
                _iconImage.sprite = rewardSO.Icon;
                _iconImage.enabled = true;
            }
            else
            {
                _iconImage.enabled = false;
            }

            _amountText.text = amount > 0 ? $"x{amount}" : "";
        }
    }
}