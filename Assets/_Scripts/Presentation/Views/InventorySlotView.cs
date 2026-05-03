using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Rewards;

namespace Game.Presentation.Views
{
    public sealed class InventorySlotView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _countText;

        private int _currentCount;

        public RectTransform Rect => (RectTransform)transform;
        public int CurrentCount => _currentCount;
        private Tween _countTween;
        public void Setup(RewardSO reward)
        {
            _iconImage.sprite = reward.Icon;
            SetCountImmediate(0);
        }

        public void SetCountImmediate(int count)
        {
            _currentCount = count;
            _countText.text = count.ToString();
        }
        public void TickTo(int newCount, float duration)
        {
            _countTween?.Kill();
            _countTween = DOTween.To(
                    () => _currentCount,
                    v =>
                    {
                        _currentCount = v;
                        _countText.text = v.ToString();
                    },
                    newCount,
                    duration)
                .SetEase(Ease.OutQuad);
        }

        private void OnDisable()
        {
            _countTween?.Kill();
            _countTween = null;
        }

    }
}