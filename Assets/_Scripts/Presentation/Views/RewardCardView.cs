using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class RewardCardView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private RewardCatalogSO _catalog;

        [Header("Card root (animated)")]
        [SerializeField] private RectTransform _cardRoot;

        [Header("Card faces")]
        [SerializeField] private GameObject _cardBack;
        [SerializeField] private GameObject _cardFront;

        [Header("Front content")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _amountText;
        [SerializeField] private TMP_Text _titleText;

        private SubscriptionScope _subs;
        private Sequence _activeSequence;

        private void OnEnable()
        {
            HideCardImmediate();

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<RevealedEvent>(OnRevealed);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;

            _activeSequence?.Kill();
            _activeSequence = null;
        }

        private void OnRevealed(RevealedEvent e)
        {
            if (!_catalog.TryGet(e.Reward.Id, out RewardSO rewardSO))
            {
                Debug.LogError(
                    $"[RewardCardView] No RewardSO found for id '{e.Reward.Id.Value}'. " +
                    $"Skipping card animation; FSM will be stuck without completion event!");
                _busProvider.Bus.Publish(new RevealAnimationCompletedEvent());
                return;
            }

            PlayRevealSequence(rewardSO, e.Reward.Amount);
        }

        private void PlayRevealSequence(RewardSO rewardSO, int amount)
        {
            _iconImage.sprite = rewardSO.Icon;
            _titleText.text   = rewardSO.DisplayName;
            _amountText.text  = $"x{amount}";

            _cardBack.SetActive(true);
            _cardFront.SetActive(false);
            _cardRoot.localScale = Vector3.zero;

            float flipHalf = _config.CardFlipDuration * 0.5f;

            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            _activeSequence.Append(
                _cardRoot.DOScale(1f, 0.2f).SetEase(Ease.OutBack));

            _activeSequence.AppendInterval(0.3f);

            _activeSequence.Append(
                _cardRoot.DOScaleX(0f, flipHalf).SetEase(Ease.InQuad));

            _activeSequence.AppendCallback(() =>
            {
                _cardBack.SetActive(false);
                _cardFront.SetActive(true);
            });

            _activeSequence.Append(
                _cardRoot.DOScaleX(1f, flipHalf).SetEase(Ease.OutQuad));

            _activeSequence.AppendInterval(_config.CardHoldDuration);

            _activeSequence.Append(
                _cardRoot.DOScale(0f, _config.CardExitDuration).SetEase(Ease.InBack));

            _activeSequence.OnComplete(() =>
            {
                HideCardImmediate();
                _busProvider.Bus.Publish(new CardAnimationCompletedEvent());
                _busProvider.Bus.Publish(new RevealAnimationCompletedEvent());
            });
        }

        private void HideCardImmediate()
        {
            _cardRoot.localScale = Vector3.zero;
            _cardBack.SetActive(true);
            _cardFront.SetActive(false);
        }
    }
}