using System.Collections.Generic;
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

namespace Game.Core.Boot
{
    public sealed class GameInstaller : MonoBehaviour
    {
        #region Serialized fields

        [Header("Configuration")]
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private GameSessionProvider _sessionProvider;

        [Header("UI Buttons")]
        [SerializeField] private Button[] _spinButtons;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _reviveButton;
        [SerializeField] private Button _giveUpButton;
        [SerializeField] private Button _restartButton;

        [Header("UI Panels (toggled by state)")]
        [SerializeField] private GameObject _deathScreenPanel;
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
            _sessionProvider.Initialize(_session);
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

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += AutoWireRefs;
        }

        private void AutoWireRefs()
        {
            if (this == null) return;

            bool changed = false;
            changed |= TryBind(ref _reviveButton,     "ui_button_revive");
            changed |= TryBind(ref _leaveButton,      "ui_leave_button");
            changed |= TryBind(ref _giveUpButton,     "ui_button_giveup");
            changed |= TryBind(ref _restartButton,    "ui_restart_button");
            changed |= TryBindGameObject(ref _deathScreenPanel, "death_screen_parent");

            if (changed) UnityEditor.EditorUtility.SetDirty(this);
        }

        private bool TryBind<T>(ref T field, string goName) where T : Component
        {
            if (field != null) return false;
            T found = FindByName<T>(goName);
            if (found == null) return false;
            field = found;
            return true;
        }

        private bool TryBindGameObject(ref GameObject field, string goName)
        {
            if (field != null) return false;
            GameObject found = FindGameObjectByName(goName);
            if (found == null) return false;
            field = found;
            return true;
        }

        private static T FindByName<T>(string goName) where T : Component
        {
            T[] all = Resources.FindObjectsOfTypeAll<T>();
            for (int i = 0; i < all.Length; i++)
            {
                T c = all[i];
                if (c.gameObject.name != goName) continue;
                if (!c.gameObject.scene.IsValid()) continue;
                if (UnityEditor.EditorUtility.IsPersistent(c.gameObject)) continue;
                return c;
            }
            return null;
        }

        private static GameObject FindGameObjectByName(string goName)
        {
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                GameObject go = all[i];
                if (go.name != goName) continue;
                if (!go.scene.IsValid()) continue;
                if (UnityEditor.EditorUtility.IsPersistent(go)) continue;
                return go;
            }
            return null;
        }
#endif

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

            IReadOnlyList<TierEntry> overrides = _zoneProgression.BuildOverrideEntries();
            Wheel defaultWheel = _zoneProgression.DefaultWheel;

            if (_config.DisableBombs)
            {
                StripBombsFromEntries(overrides, defaultWheel);
                Debug.LogWarning("[GameInstaller] DisableBombs enabled — all bomb slices replaced. TURN OFF before shipping.");
            }

            _session = new GameSession(
                spinResolver: new SpinResolver(),
                rewardScaler: new RewardScaler(),
                zoneTierResolver: new ZoneTierResolver(overrides, defaultWheel),
                random: new SystemRandomProvider(),
                reviveCost: _config.ReviveCost,
                reviveCostMultiplier: _config.ReviveCostMultiplier);

            IReadOnlyList<Reward> starting = _config.StartingRewards;
            for (int i = 0; i < starting.Count; i++)
            {
                Reward r = starting[i];
                if (r.Amount <= 0) continue;
                _session.ApplyReward(r);
                Debug.LogWarning($"[GameInstaller] Starting reward {r.Id.Value}={r.Amount} applied. TURN OFF before shipping.");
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
                Wheel wheel = _session.CurrentWheel;
                bool canLeave = isIdle && wheel != null && wheel.CanLeaveFrom && !_bonusInProgress;
                _leaveButton.interactable = canLeave;
            }

            if (_reviveButton != null)
            {
                _reviveButton.interactable = isBombHit && _session.CanRevive();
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

        private static void StripBombsFromEntries(IReadOnlyList<TierEntry> overrides, Wheel defaultWheel)
        {
            HashSet<Wheel> seen = new HashSet<Wheel>();
            if (defaultWheel != null && seen.Add(defaultWheel))
            {
                defaultWheel.StripBombs();
            }
            for (int i = 0; i < overrides.Count; i++)
            {
                Wheel wheel = overrides[i].Wheel;
                if (seen.Add(wheel))
                {
                    wheel.StripBombs();
                }
            }
        }
        #endregion
    }
}
