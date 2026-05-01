using UnityEngine;

namespace Game.Data.Configs
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Game/Config/Game Config", order = 0)]
    public sealed class GameConfigSO : ScriptableObject
    {
        #region Serialized Fields

        [Header("Performance")]
        [Tooltip("Target FPS")]
        [SerializeField] private int _targetFrameRate = 60;

        [Tooltip("0 = vSync off, 1 = vSync on.")]
        [SerializeField] private int _vSyncCount = 0;

        [Header("Persistence")]
        [SerializeField] private string _saveFileName = "save.json";

        #endregion

        #region Public API

        public int TargetFrameRate => _targetFrameRate;
        public int VSyncCount => _vSyncCount;
        public string SaveFileName => _saveFileName;

        #endregion
    }
}