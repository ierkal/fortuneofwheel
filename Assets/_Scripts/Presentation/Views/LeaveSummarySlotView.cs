using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Rewards;

namespace Game.Presentation.Views
{
    public sealed class LeaveSummarySlotView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _label;

        public void Configure(RewardSO reward, int count)
        {
            _iconImage.sprite = reward.Icon;
            _label.text = $"{reward.DisplayName} x{count}";
        }
    }
}