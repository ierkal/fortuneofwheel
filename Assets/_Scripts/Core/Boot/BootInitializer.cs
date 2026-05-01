using Game.Data.Configs;
using UnityEngine;
namespace Game.Core.Boot
{
    public sealed class BootInitializer : MonoBehaviour
    {
        #region Serialized Fields

        [SerializeField] private GameConfigSO _gameConfig;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            ApplyPerformanceSettings();
        }

        #endregion

        #region Private Helpers

        private void ApplyPerformanceSettings()
        {
            if (_gameConfig == null)
            {
                Debug.LogError(
                    $"{nameof(BootInitializer)}: {nameof(GameConfigSO)} is not assigned in the inspector.");
                return;
            }

            QualitySettings.vSyncCount = _gameConfig.VSyncCount;
            Application.targetFrameRate = _gameConfig.TargetFrameRate;
        }

        #endregion
    }
}