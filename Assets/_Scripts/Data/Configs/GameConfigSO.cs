using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Data.Rewards;
using Game.Domain.Rewards;

namespace Game.Data.Configs
{
    [CreateAssetMenu(menuName = "Game/Game Config", fileName = "GameConfig")]
    public sealed class GameConfigSO : ScriptableObject
    {
        [Header("Display")]
        [SerializeField, Min(0)] private int _targetFrameRate = 60;
        [SerializeField, Range(0, 4)] private int _vSyncCount = 0;

        [Header("Save")]
        [SerializeField] private string _saveFileName = "save.json";

        [Header("Bomb Asset")]
        [SerializeField] private RewardSO _bombReward;

        [Header("Revive")]
        [SerializeField] private RewardEntry[] _reviveCost;
        [SerializeField, Min(1f), Tooltip("Revive cost is multiplied by this each successful revive. 1.0 = constant cost.")]
        private float _reviveCostMultiplier = 1.2f;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float _spinDuration = 2.5f;
        [SerializeField, Min(0.1f)] private float _heartbeatTransitionDuration = 0.45f;

        [Header("Reveal animation")]
        [SerializeField, Range(0.05f, 2f)] private float _cardFlipDuration = 0.3f;
        [SerializeField, Range(0.1f, 5f)]  private float _cardHoldDuration = 1.0f;
        [SerializeField, Range(0.05f, 2f)] private float _cardExitDuration = 0.3f;

        [Header("Wheel swap (tier change heartbeat)")]
        [SerializeField, Range(0.1f, 1.5f)] private float _wheelSwapDuration = 0.6f;

        public float WheelSwapDuration => _wheelSwapDuration;
        [Header("Debug")]
        [SerializeField, Tooltip("Testing only: replaces all bomb slices with the slice immediately after them so spins always reward.")]
        private bool _disableBombs = false;
        [SerializeField, Tooltip("Testing only: starting rewards given to the player at boot. Empty = none.")]
        private RewardEntry[] _startingRewards;
        [SerializeField, Min(1), Tooltip("Testing only: starting zone. 1 = normal start.")]
        private int _startingZone = 1;

        public int StartingZone => _startingZone;

        public IReadOnlyList<Reward> StartingRewards => ToRewardArray(_startingRewards, nameof(_startingRewards));

        public bool DisableBombs => _disableBombs;
        public float CardFlipDuration => _cardFlipDuration;
        public float CardHoldDuration => _cardHoldDuration;
        public float CardExitDuration => _cardExitDuration;
        public int TargetFrameRate => _targetFrameRate;
        public int VSyncCount => _vSyncCount;
        public string SaveFileName => _saveFileName;
        public RewardId BombRewardId => IdOf(_bombReward, nameof(_bombReward));

        public IReadOnlyList<Reward> ReviveCost => ToRewardArray(_reviveCost, nameof(_reviveCost));
        public float ReviveCostMultiplier => _reviveCostMultiplier;

        public float SpinDuration => _spinDuration;
        public float HeartbeatTransitionDuration => _heartbeatTransitionDuration;

        [Header("Zone strip animation")]
        [SerializeField, Range(0.1f, 2f)] private float _zoneSlideDuration = 0.5f;
        [SerializeField, Min(0)] private int _maxZones = 0;

        public float ZoneSlideDuration => _zoneSlideDuration;
        public int MaxZones => _maxZones;

        private static RewardId IdOf(RewardSO so, string fieldName)
        {
            if (so == null)
            {
                throw new InvalidOperationException(
                    $"GameConfig.{fieldName} has no RewardSO assigned.");
            }
            return so.Id;
        }

        private static Reward[] ToRewardArray(RewardEntry[] entries, string fieldName)
        {
            if (entries == null || entries.Length == 0) return Array.Empty<Reward>();
            List<Reward> result = new List<Reward>(entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                if (!entries[i].IsValid)
                {
                    Debug.LogError($"GameConfig.{fieldName}[{i}] has no RewardSO assigned. Entry skipped.");
                    continue;
                }
                result.Add(entries[i].ToReward());
            }
            return result.ToArray();
        }
    }
}
