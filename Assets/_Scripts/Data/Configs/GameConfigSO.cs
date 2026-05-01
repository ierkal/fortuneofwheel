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
        [SerializeField, Min(0)] private int _reviveCostGold = 50;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float _spinDuration = 2.5f;
        [SerializeField, Min(0.1f)] private float _heartbeatTransitionDuration = 0.45f;

        public int TargetFrameRate => _targetFrameRate;
        public int VSyncCount => _vSyncCount;
        public string SaveFileName => _saveFileName;

        public RewardId GoldRewardId => new RewardId(_goldRewardId);
        public RewardId CashRewardId => new RewardId(_cashRewardId);
        public int ReviveCostGold => _reviveCostGold;

        public float SpinDuration => _spinDuration;
        public float HeartbeatTransitionDuration => _heartbeatTransitionDuration;
    }
}