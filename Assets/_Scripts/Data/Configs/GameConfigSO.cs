using UnityEngine;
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

        [Header("Currency")]
        [SerializeField] private string _goldRewardId = "gold";
        [SerializeField] private string _cashRewardId = "cash";
        [SerializeField] private string _bombRewardId = "bomb";
        
        [SerializeField, Min(0)] private int _reviveCostGold = 50;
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
        [SerializeField, Min(0), Tooltip("Testing only: starting gold given to the player at boot. 0 = none.")]
        private int _startingGold = 0;
        [SerializeField, Min(1), Tooltip("Testing only: starting zone. 1 = normal start.")]
        private int _startingZone = 1;

        public int StartingZone => _startingZone;

        public int StartingGold => _startingGold;

        public bool DisableBombs => _disableBombs;
        public float CardFlipDuration => _cardFlipDuration;
        public float CardHoldDuration => _cardHoldDuration;
        public float CardExitDuration => _cardExitDuration;
        public int TargetFrameRate => _targetFrameRate;
        public int VSyncCount => _vSyncCount;
        public string SaveFileName => _saveFileName;
        public RewardId BombRewardId => new RewardId(_bombRewardId);

        public RewardId GoldRewardId => new RewardId(_goldRewardId);
        public RewardId CashRewardId => new RewardId(_cashRewardId);
        public int ReviveCostGold => _reviveCostGold;
        public float ReviveCostMultiplier => _reviveCostMultiplier;

        public float SpinDuration => _spinDuration;
        public float HeartbeatTransitionDuration => _heartbeatTransitionDuration;
        
        [Header("Zone strip animation")]
        [SerializeField, Range(0.1f, 2f)] private float _zoneSlideDuration = 0.5f;
        [SerializeField, Min(0)] private int _maxZones = 0;   // 0 = infinite

        public float ZoneSlideDuration => _zoneSlideDuration;
        public int MaxZones => _maxZones;
    }
}