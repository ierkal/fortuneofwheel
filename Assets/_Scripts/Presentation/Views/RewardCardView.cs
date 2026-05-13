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

        [Header("Behavior flags")]
        [Tooltip("Reward cards on the death screen subscribe to BombHitEvent.")]
        [SerializeField] private bool _isBombDisplay = false;
        [Tooltip("Bonus cards subscribe to BonusRewardEvent (super-zone arrival).")]
        [SerializeField] private bool _isBonusDisplay = false;

        private SubscriptionScope _subs;
        private Sequence _activeSequence;

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning(
                    $"[RewardCardView:{name}] OnEnable but bus is unavailable. Skipping.");
                return;
            }

            if (_isBombDisplay && _isBonusDisplay)
            {
                Debug.LogError(
                    $"[RewardCardView:{name}] Both _isBombDisplay and _isBonusDisplay are true — invalid configuration.");
            }

            HideCardImmediate();

            _subs = new SubscriptionScope(_busProvider.Bus);

            if (_isBombDisplay)
            {
                _subs.Subscribe<BombHitEvent>(OnBombHit);
            }
            else if (_isBonusDisplay)
            {
                _subs.Subscribe<BonusRewardEvent>(OnBonusReward);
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
                    $"Skipping animation; firing CardAnimationCompletedEvent to unblock FSM.");
                _busProvider.Bus.Publish(new CardAnimationCompletedEvent());
                return;
            }
            PlayRevealSequence(rewardSO, e.Reward.Amount);
        }

        private void OnBombHit(BombHitEvent e)
        {
            if (!_catalog.TryGet(_config.BombRewardId, out RewardSO bombSO))
            {
                Debug.LogError(
                    $"[RewardCardView:{name}] No RewardSO for bomb id '{_config.BombRewardId.Value}'.");
                return;
            }
            PlayBombSequence(bombSO);
        }

        private void OnBonusReward(BonusRewardEvent e)
        {
            if (!_catalog.TryGet(e.RewardId, out RewardSO bonusSO))
            {
                Debug.LogError(
                    $"[RewardCardView:{name}] No RewardSO for bonus id '{e.RewardId.Value}'.");
                return;
            }
            PlayBonusSequence(bonusSO);
        }

        private void PlayRevealSequence(RewardSO rewardSO, int amount)
        {
            _iconImage.sprite = rewardSO.Icon;
            _titleText.text = rewardSO.DisplayName;
            _amountText.text = RewardFormat.Count(amount);
            _amountText.gameObject.SetActive(true);

            BuildCardSequence(
                addExitPopOut: true,
                onComplete: () => _busProvider.Bus.Publish(new CardAnimationCompletedEvent()));
        }

        private void PlayBombSequence(RewardSO bombSO)
        {
            _iconImage.sprite = bombSO.Icon;
            _titleText.text = "Bomb";
            _amountText.text = "";
            _amountText.gameObject.SetActive(false);

            BuildCardSequence(addExitPopOut: false, onComplete: null);
        }

        private void PlayBonusSequence(RewardSO bonusSO)
        {
            _iconImage.sprite = bonusSO.Icon;
            _titleText.text = bonusSO.DisplayName;
            _amountText.text = RewardFormat.Count(1);
            _amountText.gameObject.SetActive(true);

            _busProvider.Bus.Publish(new BonusAnimationStartedEvent());

            BuildCardSequence(
                addExitPopOut: true,
                onComplete: () => _busProvider.Bus.Publish(new BonusAnimationCompletedEvent()));
        }

        private void BuildCardSequence(bool addExitPopOut, System.Action onComplete)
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

            if (addExitPopOut)
            {
                _activeSequence.Append(
                    _cardRoot.DOScale(0f, _config.CardExitDuration).SetEase(Ease.InBack));
            }

            _activeSequence.OnComplete(() =>
            {
                if (addExitPopOut)
                {
                    HideCardImmediate();
                }
                onComplete?.Invoke();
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