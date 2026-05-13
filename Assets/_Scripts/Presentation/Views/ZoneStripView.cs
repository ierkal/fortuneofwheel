using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Game.Data.Configs;
using Game.Data.Wheels;
using Game.Domain.Events;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Presentation.Views
{
    public sealed class ZoneStripView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private ZoneProgressionSO _zoneProgression;

        [Header("Strip layout")]
        [SerializeField] private RectTransform _strip;
        [SerializeField] private RectTransform _indicatorPoint;
        [SerializeField] private ZoneElementView _elementPrefab;

        [Header("Window")]
        [SerializeField, Min(3)] private int _zonesAhead = 6;
        [SerializeField, Min(2)] private int _zonesBehind = 4;

        private ZoneTierResolver _tierResolver;

        private readonly Dictionary<int, ZoneElementView> _elementsByZone =
            new Dictionary<int, ZoneElementView>();
        private readonly Queue<ZoneElementView> _pool = new Queue<ZoneElementView>();

        private readonly HashSet<int> _revivedZones = new HashSet<int>();

        private int _currentZoneNumber = 1;
        private float _elementWidth;
        private SubscriptionScope _subs;

        private void Awake()
        {
            _tierResolver = new ZoneTierResolver(
                _zoneProgression.BuildOverrideEntries(), _zoneProgression.DefaultWheel);
            _elementWidth = _elementPrefab.Rect.rect.width;
        }

        private void OnEnable()
        {
            BuildInitialWindow();
            CenterStripAtZone(_currentZoneNumber);

            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
            _subs.Subscribe<RevivedEvent>(OnRevived);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
            _strip.DOKill();

            foreach (var pair in _elementsByZone)
            {
                pair.Value.gameObject.SetActive(false);
                _pool.Enqueue(pair.Value);
            }
            _elementsByZone.Clear();
            _revivedZones.Clear();
        }

        private void BuildInitialWindow()
        {
            int from = Mathf.Max(1, _currentZoneNumber - _zonesBehind);
            int to = ComputeMaxZoneInclusive(_currentZoneNumber + _zonesAhead);
            for (int z = from; z <= to; z++)
            {
                EnsureZone(z);
            }
        }

        private int ComputeMaxZoneInclusive(int proposed)
        {
            int max = _config.MaxZones;
            if (max <= 0) return proposed;
            return Mathf.Min(proposed, max);
        }

        private ZoneElementView EnsureZone(int zoneNumber)
        {
            if (_elementsByZone.TryGetValue(zoneNumber, out ZoneElementView existing))
            {
                return existing;
            }

            ZoneElementView element = Borrow();
            ApplyZoneVisuals(element, zoneNumber);
            PositionElement(element, zoneNumber);
            element.gameObject.SetActive(true);
            _elementsByZone[zoneNumber] = element;
            return element;
        }

        private void ApplyZoneVisuals(ZoneElementView element, int zoneNumber)
        {
            Wheel wheel = _tierResolver.Resolve(zoneNumber, _revivedZones);
            WheelConfigSO cfg = _zoneProgression.ResolveConfig(wheel);

            TierColors colors = cfg != null ? cfg.Colors : default;
            Color inactiveTextColor = cfg != null ? cfg.InactiveTextColor : Color.white;
            bool isCurrent = (zoneNumber == _currentZoneNumber);

            element.Configure(zoneNumber, colors, inactiveTextColor, isCurrent);
        }

        private void PositionElement(ZoneElementView element, int zoneNumber)
        {
            Vector2 anchored = element.Rect.anchoredPosition;
            anchored.x = (zoneNumber - 1) * _elementWidth;
            element.Rect.anchoredPosition = anchored;
            element.Rect.SetParent(_strip, worldPositionStays: false);
        }

        private ZoneElementView Borrow()
        {
            if (_pool.Count > 0) return _pool.Dequeue();
            return Instantiate(_elementPrefab, _strip);
        }

        private void Return(ZoneElementView element)
        {
            element.gameObject.SetActive(false);
            _pool.Enqueue(element);
        }

        private void OnZoneChanged(ZoneChangedEvent e)
        {
            int newZone = e.NewZone;

            if (_elementsByZone.TryGetValue(_currentZoneNumber, out ZoneElementView prev))
            {
                prev.SetIsCurrent(false);
            }
            _currentZoneNumber = newZone;
            ZoneElementView newCurrent = EnsureZone(newZone);
            newCurrent.SetIsCurrent(true);

            int aheadEnd = ComputeMaxZoneInclusive(newZone + _zonesAhead);
            for (int z = newZone + 1; z <= aheadEnd; z++)
            {
                EnsureZone(z);
            }

            int recycleBefore = newZone - _zonesBehind;
            RecycleZonesBefore(recycleBefore);

            SlideStripToZone(newZone);
        }

        private void OnRevived(RevivedEvent e)
        {
            _revivedZones.Add(e.ZoneNumber);

            if (_elementsByZone.TryGetValue(e.ZoneNumber, out ZoneElementView element))
            {
                ApplyZoneVisuals(element, e.ZoneNumber);
            }
        }

        private void RecycleZonesBefore(int threshold)
        {
            List<int> toRemove = null;
            foreach (var pair in _elementsByZone)
            {
                if (pair.Key < threshold)
                {
                    toRemove ??= new List<int>();
                    toRemove.Add(pair.Key);
                }
            }
            if (toRemove == null) return;

            foreach (int z in toRemove)
            {
                Return(_elementsByZone[z]);
                _elementsByZone.Remove(z);
            }
        }

        private void CenterStripAtZone(int zoneNumber)
        {
            float targetX = -(zoneNumber - 1) * _elementWidth + _indicatorPoint.anchoredPosition.x;
            Vector2 stripPos = _strip.anchoredPosition;
            stripPos.x = targetX;
            _strip.anchoredPosition = stripPos;
        }

        private void SlideStripToZone(int zoneNumber)
        {
            float targetX = -(zoneNumber - 1) * _elementWidth + _indicatorPoint.anchoredPosition.x;
            _strip.DOKill();
            _strip.DOAnchorPosX(targetX, _config.ZoneSlideDuration)
                .SetEase(Ease.OutCubic)
                .OnComplete(() =>
                {
                    _busProvider.Bus.Publish(new ZoneStripSlideCompletedEvent());
                });
        }
        private void OnSessionReset(SessionResetEvent _)
        {
            foreach (var pair in _elementsByZone)
            {
                Return(pair.Value);
            }
            _elementsByZone.Clear();
            _revivedZones.Clear();
            _currentZoneNumber = 1;

            BuildInitialWindow();
            CenterStripAtZone(1);
        }
    }
}
