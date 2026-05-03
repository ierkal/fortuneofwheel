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

        [SerializeField] private bool _isBombDisplay = false;

        private SubscriptionScope _subs;
        private Sequence _activeSequence;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning(
                    $"[RewardCardView:{name}] OnEnable but bus is unavailable. " +
                    $"Subscription skipped — re-wire EventBusProvider in inspector.");
                return;
            }

            HideCardImmediate();

            _subs = new SubscriptionScope(_busProvider.Bus);
            if (_isBombDisplay)
            {
                _subs.Subscribe<BombHitEvent>(OnBombHit);
            }
            else
            {
                _subs.Subscribe<RevealedEvent>(OnRevealed);
            }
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
                    $"[RewardCardView] No RewardSO for reward id '{e.Reward.Id.Value}'. " +
                    $"Skipping animation; firing completion to unblock FSM.");
                _busProvider.Bus.Publish(new CardAnimationCompletedEvent());
                return;
            }
            PlayRevealSequence(rewardSO, e.Reward.Amount);
        }

        private void PlayRevealSequence(RewardSO rewardSO, int amount)
        {
            _iconImage.sprite = rewardSO.Icon;
            _titleText.text = rewardSO.DisplayName;
            _amountText.text = $"x{amount}";
            _amountText.gameObject.SetActive(true);

            BuildCardSequence(publishCompletion: true);
        }
        private void OnBombHit(BombHitEvent e)
        {
            if (!_catalog.TryGet(_config.BombRewardId, out RewardSO bombSO))
            {
                Debug.LogError(
                    $"[RewardCardView:{name}] No RewardSO for bomb id " +
                    $"'{_config.BombRewardId.Value}'. Bomb card will not display.");
                return;
            }
            PlayBombSequence(bombSO);
        }

        private void PlayBombSequence(RewardSO bombSO)
        {
            _iconImage.sprite = bombSO.Icon;
            _titleText.text = "Bomb";
            _amountText.text = "";
            _amountText.gameObject.SetActive(false);

            BuildCardSequence(publishCompletion: false);
        }

        private void BuildCardSequence(bool publishCompletion)
        {
            _cardBack.SetActive(true);
            _cardFront.SetActive(false);
            _cardRoot.localScale = Vector3.zero;

            float flipHalf = _config.CardFlipDuration * 0.5f;

            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            _activeSequence.Append(_cardRoot.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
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

            if (publishCompletion)
            {
                _activeSequence.Append(
                    _cardRoot.DOScale(0f, _config.CardExitDuration).SetEase(Ease.InBack));
            }

            _activeSequence.OnComplete(() =>
            {
                if (publishCompletion)
                {
                    HideCardImmediate();
                    _busProvider.Bus.Publish(new CardAnimationCompletedEvent());
                }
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