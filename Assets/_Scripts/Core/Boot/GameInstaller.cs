using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Services;
using Game.Core.States;
using Game.Data.Configs;
using Game.Domain;
using Game.Domain.Events;
using Game.Domain.Rewards;
using Game.Domain.Wheels;
using Game.Domain.Zones;
using Game.Presentation;
using Game.Presentation.Views;

namespace Game.Core.Boot
{
    public sealed class GameInstaller : MonoBehaviour
    {
        #region Serialized fields

        [Header("Configuration")]
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private EventBusProvider _busProvider;
        
        [Header("UI Buttons")]
        [SerializeField] private Button[] _spinButtons;    
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _reviveButton;
        [SerializeField] private Button _giveUpButton;
        [SerializeField] private Button _restartButton;

        [Header("UI Panels (toggled by state)")]
        [SerializeField] private GameObject _deathScreenPanel;

        
        [Header("Death Screen Currency Display")]
        [SerializeField] private CurrencyView _deathScreenGold;
        [SerializeField] private CurrencyView _deathScreenCash;

        [Header("Revive Button")]
        [SerializeField] private TMP_Text _reviveCostText;
        #endregion

        #region Private state
        private bool _bonusInProgress = false;
        private IEventBus _bus;
        private GameSession _session;
        private GameStateMachine _machine;
        private bool _stripSlideArrived;
        private bool _wheelSwapArrived;
        #endregion

        #region Unity lifecycle

        private void Awake()
        {
            ApplyBootConfig();
            BuildDomain();
            _busProvider.Initialize(_bus);
            BuildStateMachine();
            ForwardSessionEventsToBus();
            
            _bus.Subscribe<ZoneStripSlideCompletedEvent>(OnStripSlideCompleted);
            _bus.Subscribe<WheelSwapCompletedEvent>(OnWheelSwapCompleted);
            _bus.Subscribe<ZoneChangedEvent>(OnZoneChangedResetGate);
            _bus.Subscribe<BonusAnimationStartedEvent>(OnBonusAnimationStarted);
            _bus.Subscribe<BonusAnimationCompletedEvent>(OnBonusAnimationCompleted);
            
            WireButtons();
            HookStateChanges();

            _machine.ChangeState<IdleState>();
        }

        private void Start()
        {
            if (_config.StartingZone > 1)
            {
                int targetZone = _config.StartingZone;
                while (_session.CurrentZone < targetZone)
                {
                    _session.AdvanceZone();
                }
                Debug.LogWarning($"[GameInstaller] StartingZone={targetZone} applied. TURN OFF before shipping.");
            }
        }

        private void Update()
        {
            _machine.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            UnwireButtons();
        }

        #endregion

        #region Build

        private void ApplyBootConfig()
        {
            Application.targetFrameRate = _config.TargetFrameRate;
            QualitySettings.vSyncCount = _config.VSyncCount;
        }

        private void BuildDomain()
        {
            _bus = new EventBus();

            IReadOnlyDictionary<WheelTier, Wheel> wheels = _zoneProgression.BuildWheelsByTier();
    
            if (_config.DisableBombs)
            {
                wheels = StripBombsFromWheels(wheels);
                Debug.LogWarning("[GameInstaller] DisableBombs enabled — all bomb slices replaced. TURN OFF before shipping.");
            }
          
            _session = new GameSession(
                spinResolver: new SpinResolver(),
                rewardScaler: new RewardScaler(),
                zoneTierResolver: new ZoneTierResolver(
                    _zoneProgression.SafeInterval,
                    _zoneProgression.SuperInterval),
                random: new SystemRandomProvider(),
                wheelsByTier: wheels,
                goldRewardId: _config.GoldRewardId,
                cashRewardId: _config.CashRewardId,
                reviveCostGold: _config.ReviveCostGold,
                reviveCostMultiplier: _config.ReviveCostMultiplier);
            
            if (_config.StartingGold > 0)
            {
                _session.ApplyReward(new Reward(_config.GoldRewardId, _config.StartingGold));
                Debug.LogWarning($"[GameInstaller] StartingGold={_config.StartingGold} applied. TURN OFF before shipping.");
            }

        }

        private void BuildStateMachine()
        {
            StateContext context = new StateContext(_session, _bus);
            _machine = new GameStateMachine(context);

            _machine.Register(new IdleState());
            _machine.Register(new SpinningState(_machine));
            _machine.Register(new RevealingState(_machine));
            _machine.Register(new ZoneTransitionState(_machine));
            _machine.Register(new BombHitState(_machine));
            _machine.Register(new GameOverState());
        }

        private void ForwardSessionEventsToBus()
        {
            _session.SpinStarted      += e => _bus.Publish(e);
            _session.SpinResolved     += e => _bus.Publish(e);
            _session.Revealed         += e => _bus.Publish(e);
            _session.BombHit          += e => _bus.Publish(e);
            _session.InventoryChanged += e => _bus.Publish(e);
            _session.ZoneChanged      += e => _bus.Publish(e);
            _session.Revived          += e => _bus.Publish(e);
            _session.Left             += e => _bus.Publish(e);
            _session.GameOver         += e => _bus.Publish(e);
            _session.SessionReset    += e => _bus.Publish(e);
            _session.LeaveSummary += e => _bus.Publish(e);
        }

        #endregion

        #region Buttons

        private void WireButtons()
        {
            if (_spinButtons != null)
            {
                foreach (Button btn in _spinButtons)
                {
                    if (btn != null) btn.onClick.AddListener(_machine.RequestSpin);
                }
            }
            if (_leaveButton   != null) _leaveButton.onClick.AddListener(_machine.RequestLeave);
            if (_reviveButton  != null) _reviveButton.onClick.AddListener(_machine.RequestRevive);
            if (_giveUpButton  != null) _giveUpButton.onClick.AddListener(_machine.RequestGiveUp);
            if (_restartButton != null) _restartButton.onClick.AddListener(_machine.RequestRestart);
        }

        private void UnwireButtons()
        {
            if (_spinButtons != null)
            {
                foreach (Button btn in _spinButtons)
                {
                    if (btn != null) btn.onClick.RemoveListener(_machine.RequestSpin);
                }
            }
            if (_leaveButton   != null) _leaveButton.onClick.RemoveListener(_machine.RequestLeave);
            if (_reviveButton  != null) _reviveButton.onClick.RemoveListener(_machine.RequestRevive);
            if (_giveUpButton  != null) _giveUpButton.onClick.RemoveListener(_machine.RequestGiveUp);
            if (_restartButton != null) _restartButton.onClick.RemoveListener(_machine.RequestRestart);
        }

        #endregion

        #region State change handling

        private void HookStateChanges()
        {
            _machine.StateChanged += OnStateChanged;
        }

        private void OnStateChanged(IGameState state)
        {
            UpdateButtonInteractability(state);
            UpdatePanelVisibility(state);
            UpdateDeathScreenCurrency(state);
        }
        private void OnZoneChangedResetGate(ZoneChangedEvent _)
        {
            _stripSlideArrived = false;
            _wheelSwapArrived = false;
        }

        private void OnStripSlideCompleted(ZoneStripSlideCompletedEvent _)
        {
            _stripSlideArrived = true;
            TryAdvanceFSM();
        }
        private void OnBonusAnimationStarted(BonusAnimationStartedEvent _)
        {
            _bonusInProgress = true;
            if (_spinButtons != null)
            {
                foreach (Button btn in _spinButtons)
                {
                    if (btn != null) btn.interactable = false;
                }
            }
        }

        private void OnBonusAnimationCompleted(BonusAnimationCompletedEvent _)
        {
            _bonusInProgress = false;
            if (_machine.Current is Game.Core.States.IdleState)
            {
                if (_spinButtons != null)
                {
                    foreach (Button btn in _spinButtons)
                    {
                        if (btn != null) btn.interactable = true;
                    }
                }
            }
        }

        private void OnWheelSwapCompleted(WheelSwapCompletedEvent _)
        {
            _wheelSwapArrived = true;
            TryAdvanceFSM();
        }

        private void TryAdvanceFSM()
        {
            if (_stripSlideArrived && _wheelSwapArrived)
            {
                _stripSlideArrived = false;
                _wheelSwapArrived = false;
                _bus.Publish(new ZoneTransitionAnimationCompletedEvent());
            }
        }
        private void UpdateDeathScreenCurrency(IGameState state)
        {
            if (state is not BombHitState) return;

            if (_deathScreenGold != null) _deathScreenGold.SetCount(_session.Gold);
            if (_deathScreenCash != null) _deathScreenCash.SetCount(_session.Cash);
            if (_reviveCostText != null) _reviveCostText.text = _session.ReviveCostGold.ToString();
        }
        private void UpdateButtonInteractability(IGameState state)
        {
            bool isIdle = state is IdleState;
            bool isBombHit = state is BombHitState;
            bool isGameOver = state is GameOverState;

            if (_spinButtons != null)
            {
                foreach (Button btn in _spinButtons)
                {
                    if (btn != null) btn.interactable = isIdle && !_bonusInProgress;
                }
            }
    
            if (_leaveButton != null)
            {
                WheelTier tier = _session.CurrentTier;
                bool canLeave = isIdle && (tier == WheelTier.Silver || tier == WheelTier.Gold) && !_bonusInProgress;
                _leaveButton.interactable = canLeave;
            }

            if (_reviveButton != null)
            {
                bool canAffordRevive = _session.Gold >= _session.ReviveCostGold;
                _reviveButton.interactable = isBombHit && canAffordRevive;
            }
            if (_giveUpButton  != null) _giveUpButton.interactable  = isBombHit;
            if (_restartButton != null) _restartButton.interactable = isGameOver;
        }

        private void UpdatePanelVisibility(IGameState state)
        {
            if (_deathScreenPanel != null)
            {
                _deathScreenPanel.SetActive(state is BombHitState);
            }
        }

        #endregion
        
        #region Debugging
        
        private static IReadOnlyDictionary<WheelTier, Wheel> StripBombsFromWheels(
            IReadOnlyDictionary<WheelTier, Wheel> originals)
        {
            Dictionary<WheelTier, Wheel> result = new Dictionary<WheelTier, Wheel>();
            foreach (var pair in originals)
            {
                result[pair.Key] = StripBombs(pair.Value);
            }
            return result;
        }

        private static Wheel StripBombs(Wheel wheel)
        {
            List<SliceData> slices = new List<SliceData>(Wheel.SliceCount);
    
            // Find the first non-bomb slice to use as the replacement.
            SliceData replacement = null;
            foreach (SliceData s in wheel.Slices)
            {
                if (!s.IsBomb) { replacement = s; break; }
            }
    
            // If for some reason every slice is a bomb (shouldn't happen), bail.
            if (replacement == null)
            {
                Debug.LogError($"[GameInstaller] Wheel {wheel.Tier} has no non-bomb slice to use as replacement. Bombs not stripped.");
                return wheel;
            }
    
            foreach (SliceData s in wheel.Slices)
            {
                slices.Add(s.IsBomb ? replacement : s);
            }
            return new Wheel(wheel.Tier, slices);
        }
        #endregion
    }
}