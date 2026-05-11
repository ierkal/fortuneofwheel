using System;
using System.Collections.Generic;
using Game.Domain.Events;
using Game.Domain.Inventories;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using Game.Domain.Zones;

namespace Game.Domain
{
    public sealed class GameSession
    {
        #region Dependencies

        private readonly ISpinResolver _spinResolver;
        private readonly IRewardScaler _rewardScaler;
        private readonly IZoneTierResolver _zoneTierResolver;
        private readonly IRandomProvider _random;
        private readonly IReadOnlyDictionary<WheelTier, Wheel> _wheelsByTier;
        private readonly List<Reward> _baseReviveCost;
        private readonly List<Reward> _currentReviveCost;
        private readonly float _reviveCostMultiplier;

        #endregion

        #region State

        private readonly Inventory _inventory = new Inventory();
        private readonly HashSet<int> _revivedZones = new HashSet<int>();

        public int CurrentZone { get; private set; } = 1;

        public Inventory Inventory => _inventory;
        public bool IsZoneRevived(int zoneNumber) => _revivedZones.Contains(zoneNumber);
        public int RevivedZoneCount => _revivedZones.Count;
        public WheelTier CurrentTier => _zoneTierResolver.Resolve(CurrentZone, _revivedZones);
        public Wheel CurrentWheel => _wheelsByTier[CurrentTier];
        public IReadOnlyList<Reward> ReviveCost => _currentReviveCost;

        #endregion

        #region Events

        public event Action<SpinStartedEvent> SpinStarted;
        public event Action<SpinResolvedEvent> SpinResolved;
        public event Action<RevealedEvent> Revealed;
        public event Action<BombHitEvent> BombHit;
        public event Action<InventoryChangedEvent> InventoryChanged;
        public event Action<ZoneChangedEvent> ZoneChanged;
        public event Action<RevivedEvent> Revived;
        public event Action<LeftEvent> Left;
        public event Action<GameOverEvent> GameOver;
        public event Action<SessionResetEvent> SessionReset;
        public event Action<LeaveSummaryEvent> LeaveSummary;
        #endregion

        #region Construction

        public GameSession(
            ISpinResolver spinResolver,
            IRewardScaler rewardScaler,
            IZoneTierResolver zoneTierResolver,
            IRandomProvider random,
            IReadOnlyDictionary<WheelTier, Wheel> wheelsByTier,
            IReadOnlyList<Reward> reviveCost,
            float reviveCostMultiplier = 1.0f)
        {
            _spinResolver = spinResolver ?? throw new ArgumentNullException(nameof(spinResolver));
            _rewardScaler = rewardScaler ?? throw new ArgumentNullException(nameof(rewardScaler));
            _zoneTierResolver = zoneTierResolver ?? throw new ArgumentNullException(nameof(zoneTierResolver));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _wheelsByTier = wheelsByTier ?? throw new ArgumentNullException(nameof(wheelsByTier));
            if (reviveCost == null) throw new ArgumentNullException(nameof(reviveCost));

            if (!wheelsByTier.ContainsKey(WheelTier.Bronze)
             || !wheelsByTier.ContainsKey(WheelTier.Silver)
             || !wheelsByTier.ContainsKey(WheelTier.Gold))
            {
                throw new ArgumentException(
                    "wheelsByTier must contain entries for Bronze, Silver, and Gold.",
                    nameof(wheelsByTier));
            }

            for (int i = 0; i < reviveCost.Count; i++)
            {
                if (reviveCost[i].Amount < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(reviveCost), reviveCost[i].Amount,
                        "Revive cost amounts cannot be negative.");
                }
            }

            if (reviveCostMultiplier < 1.0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(reviveCostMultiplier), reviveCostMultiplier,
                    "Revive cost multiplier must be >= 1.0 so cost never decreases.");
            }

            _baseReviveCost = new List<Reward>(reviveCost.Count);
            _currentReviveCost = new List<Reward>(reviveCost.Count);
            for (int i = 0; i < reviveCost.Count; i++)
            {
                _baseReviveCost.Add(reviveCost[i]);
                _currentReviveCost.Add(reviveCost[i]);
            }
            _reviveCostMultiplier = reviveCostMultiplier;
        }

        #endregion

        #region Operations

        public SpinResult Spin()
        {
            Wheel wheel = CurrentWheel;
            WheelTier tier = CurrentTier;

            SpinStarted?.Invoke(new SpinStartedEvent(CurrentZone, tier));

            int sliceIndex = _spinResolver.Resolve(wheel, _random);
            SliceData slice = wheel.Slices[sliceIndex];

            SpinResolved?.Invoke(new SpinResolvedEvent(CurrentZone, tier, sliceIndex, slice.IsBomb));

            if (slice.IsBomb)
            {
                return SpinResult.Bomb(sliceIndex);
            }

            Reward reward = _rewardScaler.Scale(slice, CurrentZone);
            return SpinResult.ForReward(sliceIndex, reward);
        }

        public void ApplyReward(Reward reward)
        {
            Revealed?.Invoke(new RevealedEvent(CurrentZone, reward));

            _inventory.Add(reward);
            int newTotal = _inventory.GetCount(reward.Id);

            InventoryChanged?.Invoke(new InventoryChangedEvent(reward.Id, reward.Amount, newTotal));
        }

        public void ApplyBomb()
        {
            BombHit?.Invoke(new BombHitEvent(CurrentZone));
        }

        public void AdvanceZone()
        {
            int previous = CurrentZone;
            CurrentZone = previous + 1;
            ZoneChanged?.Invoke(new ZoneChangedEvent(previous, CurrentZone, CurrentTier));
        }

        public bool CanRevive() => _inventory.CanAfford(_currentReviveCost);

        public bool TryRevive()
        {
            if (!_inventory.CanAfford(_currentReviveCost)) return false;

            List<Reward> spent = new List<Reward>(_currentReviveCost.Count);
            for (int i = 0; i < _currentReviveCost.Count; i++) spent.Add(_currentReviveCost[i]);

            _inventory.Spend(_currentReviveCost);
            _revivedZones.Add(CurrentZone);

            Revived?.Invoke(new RevivedEvent(CurrentZone, spent));
            for (int i = 0; i < spent.Count; i++)
            {
                Reward s = spent[i];
                if (s.Amount == 0) continue;
                InventoryChanged?.Invoke(new InventoryChangedEvent(s.Id, -s.Amount, _inventory.GetCount(s.Id)));
            }

            ScaleReviveCost();
            return true;
        }

        public void Leave()
        {
            int zoneReached = CurrentZone;

            List<Reward> snapshot = SnapshotInventory();

            Left?.Invoke(new LeftEvent(zoneReached));
            LeaveSummary?.Invoke(new LeaveSummaryEvent(zoneReached, snapshot));
            GameOver?.Invoke(new GameOverEvent(zoneReached, GameOverReason.Leave));

        }
        private List<Reward> SnapshotInventory()
        {
            List<Reward> snapshot = new List<Reward>(_inventory.Entries.Count);
            foreach (var pair in _inventory.Entries)
            {
                snapshot.Add(new Reward(pair.Key, pair.Value));
            }
            return snapshot;
        }
        public void ResetForRestart()
        {
            ResetState();
            SessionReset?.Invoke(new SessionResetEvent());
        }
        public void GiveUp()
        {
            int zoneReached = CurrentZone;
            ResetState();
            SessionReset?.Invoke(new SessionResetEvent());
            GameOver?.Invoke(new GameOverEvent(zoneReached, GameOverReason.Bomb));
        }


        #endregion

        #region Private helpers

        private void ScaleReviveCost()
        {
            for (int i = 0; i < _currentReviveCost.Count; i++)
            {
                Reward r = _currentReviveCost[i];
                int scaled = (int)Math.Round(r.Amount * _reviveCostMultiplier, MidpointRounding.AwayFromZero);
                _currentReviveCost[i] = new Reward(r.Id, scaled);
            }
        }

        private void ResetState()
        {
            CurrentZone = 1;
            _inventory.Clear();
            _revivedZones.Clear();
            _currentReviveCost.Clear();
            for (int i = 0; i < _baseReviveCost.Count; i++) _currentReviveCost.Add(_baseReviveCost[i]);
        }

        #endregion
    }
}
