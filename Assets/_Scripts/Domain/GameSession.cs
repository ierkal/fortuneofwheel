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
        private readonly RewardId _goldRewardId;
        private readonly RewardId _cashRewardId;
        private readonly int _baseReviveCostGold;
        private readonly float _reviveCostMultiplier;
        private int _currentReviveCost;

        #endregion

        #region State

        private readonly Inventory _inventory = new Inventory();
        private readonly HashSet<int> _revivedZones = new HashSet<int>();

        public int CurrentZone { get; private set; } = 1;
        public int Gold { get; private set; } = 0;
        public int Cash { get; private set; } = 0;

        public Inventory Inventory => _inventory;
        public bool IsZoneRevived(int zoneNumber) => _revivedZones.Contains(zoneNumber);
        public int RevivedZoneCount => _revivedZones.Count;
        public WheelTier CurrentTier => _zoneTierResolver.Resolve(CurrentZone, _revivedZones);
        public Wheel CurrentWheel => _wheelsByTier[CurrentTier];
        public int ReviveCostGold => _currentReviveCost;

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
            RewardId goldRewardId,
            RewardId cashRewardId,
            int reviveCostGold,
            float reviveCostMultiplier = 1.0f)
        {
            _spinResolver = spinResolver ?? throw new ArgumentNullException(nameof(spinResolver));
            _rewardScaler = rewardScaler ?? throw new ArgumentNullException(nameof(rewardScaler));
            _zoneTierResolver = zoneTierResolver ?? throw new ArgumentNullException(nameof(zoneTierResolver));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _wheelsByTier = wheelsByTier ?? throw new ArgumentNullException(nameof(wheelsByTier));

            if (!wheelsByTier.ContainsKey(WheelTier.Bronze)
             || !wheelsByTier.ContainsKey(WheelTier.Silver)
             || !wheelsByTier.ContainsKey(WheelTier.Gold))
            {
                throw new ArgumentException(
                    "wheelsByTier must contain entries for Bronze, Silver, and Gold.",
                    nameof(wheelsByTier));
            }

            if (reviveCostGold < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(reviveCostGold), reviveCostGold,
                    "Revive cost cannot be negative.");
            }

            if (reviveCostMultiplier < 1.0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(reviveCostMultiplier), reviveCostMultiplier,
                    "Revive cost multiplier must be >= 1.0 so cost never decreases.");
            }

            _goldRewardId = goldRewardId;
            _cashRewardId = cashRewardId;
            _baseReviveCostGold = reviveCostGold;
            _reviveCostMultiplier = reviveCostMultiplier;
            _currentReviveCost = reviveCostGold;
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

            int newTotal;
            if (reward.Id == _goldRewardId)
            {
                Gold += reward.Amount;
                newTotal = Gold;
            }
            else if (reward.Id == _cashRewardId)
            {
                Cash += reward.Amount;
                newTotal = Cash;
            }
            else
            {
                _inventory.Add(reward);
                newTotal = _inventory.GetCount(reward.Id);
            }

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

        public bool TryRevive()
        {
            if (Gold < _currentReviveCost)
            {
                return false;
            }

            int cost = _currentReviveCost;
            Gold -= cost;
            _revivedZones.Add(CurrentZone);
            Revived?.Invoke(new RevivedEvent(CurrentZone, cost, Gold));
            InventoryChanged?.Invoke(new InventoryChangedEvent(_goldRewardId, -cost, Gold));

            _currentReviveCost = (int)Math.Round(_currentReviveCost * _reviveCostMultiplier, MidpointRounding.AwayFromZero);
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
            List<Reward> snapshot = new List<Reward>(_inventory.Entries.Count + 2);

            if (Gold > 0) snapshot.Add(new Reward(_goldRewardId, Gold));
            if (Cash > 0) snapshot.Add(new Reward(_cashRewardId, Cash));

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

        private void ResetState()
        {
            CurrentZone = 1;
            Gold = 0;
            Cash = 0;
            _inventory.Clear();
            _revivedZones.Clear();
            _currentReviveCost = _baseReviveCostGold;
        }

        #endregion
    }
}