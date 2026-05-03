using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Configs;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class ZoneElementView : MonoBehaviour
    {
        [Header("Indicator state visuals (toggled by IsCurrent)")]
        [SerializeField] private GameObject _imageParent;

        [Header("Recolored components")]
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private TMP_Text _numberText;

        public RectTransform Rect => (RectTransform)transform;

        private int _zoneNumber;
        private WheelTier _tier;
        private Color _tierTextColor;

        public void Configure(int zoneNumber, WheelTier tier, ZoneProgressionSO.TierColors colors, bool isCurrent)
        {
            _zoneNumber = zoneNumber;
            _tier = tier;
            _tierTextColor = colors.Text;
            _numberText.text = zoneNumber.ToString();
            _backgroundImage.color = colors.Background;
            SetIsCurrent(isCurrent);
        }

        public void SetIsCurrent(bool isCurrent)
        {
            if (_imageParent != null)
            {
                _imageParent.SetActive(isCurrent);
            }

            if (isCurrent)
            {
                _numberText.color = _tierTextColor;
            }
            else
            {
                _numberText.color = (_tier == WheelTier.Bronze) ? Color.white : _tierTextColor;
            }
        }
    }
}