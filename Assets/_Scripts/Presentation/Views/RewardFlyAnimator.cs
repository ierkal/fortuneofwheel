using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Game.Data.Configs;
using Game.Data.Rewards;
using Game.Domain.Events;
using Game.Domain.Rewards;

namespace Game.Presentation.Views
{
    public sealed class RewardFlyAnimator : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private RewardCatalogSO _catalog;
        [SerializeField] private InventoryView _inventoryView;

        [Header("Origin (where icons spawn)")]
        [SerializeField] private RectTransform _flightOrigin;

        [Header("Pool")]
        [SerializeField] private RectTransform _flightLayer;
        [SerializeField] private GameObject _flyingIconPrefab;
        [SerializeField, Min(3)] private int _poolSize = 6;

        [Header("Tuning")]
        [SerializeField, Range(1, 5)] private int _iconCount = 3;
        [SerializeField, Range(0.1f, 1.5f)] private float _flightDuration = 0.55f;
        [SerializeField, Range(0f, 0.3f)] private float _staggerDelay = 0.06f;
        [SerializeField, Range(0.1f, 1f)] private float _countTickDuration = 0.4f;
        [SerializeField] private Ease _flightEase = Ease.InOutQuad;

        private readonly Queue<Image> _pool = new Queue<Image>();
        private SubscriptionScope _subs;

        private bool _hasPending;
        private RewardSO _pendingRewardSO;
        private int _pendingNewTotal;

        private void Awake()
        {
            for (int i = 0; i < _poolSize; i++)
            {
                GameObject inst = Instantiate(_flyingIconPrefab, _flightLayer);
                inst.SetActive(false);
                _pool.Enqueue(inst.GetComponent<Image>());
            }
        }

        private void OnEnable()
        {
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<RevealedEvent>(OnRevealed);
            _subs.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            _subs.Subscribe<CardAnimationCompletedEvent>(OnCardAnimationCompleted);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }

        private void OnRevealed(RevealedEvent e)
        {
            if (!_catalog.TryGet(e.Reward.Id, out RewardSO so))
            {
                Debug.LogError(
                    $"[RewardFlyAnimator] No RewardSO for id '{e.Reward.Id.Value}'. " +
                    $"Skipping fly; FSM will be unblocked when card animation completes.");
                _hasPending = false;
                return;
            }
            _pendingRewardSO = so;
            _hasPending = true;
        }

        private void OnInventoryChanged(InventoryChangedEvent e)
        {
            if (_hasPending && _pendingRewardSO != null && _pendingRewardSO.Id == e.Id)
            {
                _pendingNewTotal = e.NewTotal;
                return;
            }

            InventorySlotView slot = _inventoryView.GetOrCreateSlot(e.Id);
            slot?.TickTo(e.NewTotal, _countTickDuration);
        }

        private void OnCardAnimationCompleted(CardAnimationCompletedEvent _)
        {
            if (!_hasPending)
            {
                _busProvider.Bus.Publish(new RevealAnimationCompletedEvent());
                return;
            }

            RewardSO so = _pendingRewardSO;
            int newTotal = _pendingNewTotal;
            _hasPending = false;
            _pendingRewardSO = null;

            FlyVolley(so, newTotal);
        }

        private void FlyVolley(RewardSO rewardSO, int newTotal)
        {
            InventorySlotView destinationSlot = _inventoryView.GetOrCreateSlot(rewardSO.Id);
            if (destinationSlot == null)
            {
                Debug.LogError(
                    $"[RewardFlyAnimator] No slot for '{rewardSO.Id.Value}'. Unblocking FSM.");
                _busProvider.Bus.Publish(new RevealAnimationCompletedEvent());
                return;
            }

            Vector3 originPos = _flightOrigin.position;
            Vector3 destinationPos = destinationSlot.Rect.position;

            int spawned = 0;
            for (int i = 0; i < _iconCount; i++)
            {
                if (!TryBorrow(out Image icon))
                {
                    break;
                }

                icon.sprite = rewardSO.Icon;
                icon.rectTransform.position = originPos;
                icon.gameObject.SetActive(true);
                spawned++;

                bool isLast = (i == _iconCount - 1);
                float startDelay = i * _staggerDelay;
                Vector3 midpoint = ComputeArcMidpoint(originPos, destinationPos, i);

                Sequence seq = DOTween.Sequence();
                seq.AppendInterval(startDelay);
                seq.Append(icon.rectTransform.DOPath(
                    new[] { midpoint, destinationPos },
                    _flightDuration,
                    PathType.CatmullRom)
                    .SetEase(_flightEase));
                seq.OnComplete(() =>
                {
                    Return(icon);
                    if (isLast)
                    {
                        TriggerLanding(destinationSlot, newTotal);
                    }
                });
            }

            if (spawned == 0)
            {
                TriggerLanding(destinationSlot, newTotal);
            }
        }

        private void TriggerLanding(InventorySlotView slot, int newTotal)
        {
            slot.TickTo(newTotal, _countTickDuration);
            _busProvider.Bus.Publish(new RevealAnimationCompletedEvent());
        }

        private static Vector3 ComputeArcMidpoint(Vector3 origin, Vector3 dest, int index)
        {
            Vector3 mid = (origin + dest) * 0.5f;
            float lateralOffset = (index - 1f) * 60f;
            float verticalLift = 100f;
            mid.x += lateralOffset;
            mid.y += verticalLift;
            return mid;
        }

        private bool TryBorrow(out Image icon)
        {
            if (_pool.Count > 0)
            {
                icon = _pool.Dequeue();
                return true;
            }
            icon = null;
            return false;
        }

        private void Return(Image icon)
        {
            icon.gameObject.SetActive(false);
            _pool.Enqueue(icon);
        }
    }
}