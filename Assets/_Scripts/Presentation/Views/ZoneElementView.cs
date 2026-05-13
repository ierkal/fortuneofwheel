using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Wheels;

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

        private Color _activeTextColor;
        private Color _inactiveTextColor;

        public void Configure(int zoneNumber, TierColors colors, Color inactiveTextColor, bool isCurrent)
        {
            _activeTextColor = colors.ActiveText;
            _inactiveTextColor = inactiveTextColor;
            _numberText.text = zoneNumber.ToString();
            _backgroundImage.color = colors.ActiveBackground;
            SetIsCurrent(isCurrent);
        }

        public void SetIsCurrent(bool isCurrent)
        {
            if (_imageParent != null)
            {
                _imageParent.SetActive(isCurrent);
            }

            _numberText.color = isCurrent ? _activeTextColor : _inactiveTextColor;
        }
    }
}
