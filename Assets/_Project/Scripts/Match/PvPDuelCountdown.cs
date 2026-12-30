using System;
using System.Collections;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Network;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Master-authoritative 3-2-1-FIGHT! countdown controller for Center_PvP_Arena under Photon Fusion 2.
    /// </summary>
    public class PvPDuelCountdown : NetworkBehaviour
    {
        private const int InactiveSentinel = -1;

        [Header("References")]
        [SerializeField] private NetworkMatchManager matchManager;

        [Header("Countdown Settings")]
        [Min(0.5f)]
        [SerializeField] private float countdownSeconds = 3f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private bool isCountingDownView;
        [SerializeField] private int secondsRemainingView = InactiveSentinel;

        [Networked, OnChangedRender(nameof(HandleSecondsRender))]
        private int NetSecondsRemaining { get; set; } = InactiveSentinel;

        public FusionNetValue<int> SecondsRemaining { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;
        public bool IsCountingDown => matchManager != null && matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown;
        public float CountdownSeconds => countdownSeconds;

        public event Action<int> OnCountdownTick;
        public event Action OnDuelStarted;

        private Coroutine _countdownRoutine;
        private bool _controlsLocked;
        private bool _wasInCountdown;

        private FirstPersonMotor _cachedMotor;
        private PlayerDash _cachedDash;
        private MeleeAttack _cachedMelee;
        private NetworkKnightOwner _cachedLocalPlayer;

        private void Awake()
        {
            ResolveMatchManager();
            EnsureWrapper();
        }

        public override void Spawned()
        {
            ResolveMatchManager();
            EnsureWrapper();

            if (Object.HasStateAuthority)
            {
                NetSecondsRemaining = InactiveSentinel;
            }

            SecondsRemaining.SyncBaseline();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandlePhaseChanged;
                HandlePhaseChanged(matchManager.CurrentPhase.Value);
            }

            SyncDebugViews();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            StopCountdownRoutine();
            SetLocalControlsLocked(false);
            _wasInCountdown = false;
            ClearCachedPlayer();
        }

        private void OnDisable()
        {
            StopCountdownRoutine();
            SetLocalControlsLocked(false);
        }

        private void Update()
        {
            if (IsSpawned && IsCountingDown && !_controlsLocked)
            {
                SetLocalControlsLocked(true);
            }
        }

        private void EnsureWrapper()
        {
            if (SecondsRemaining == null)
            {
                SecondsRemaining = new FusionNetValue<int>(() => IsSpawned ? NetSecondsRemaining : InactiveSentinel, InactiveSentinel);
            }
        }

        public void ResetCountdown()
        {
            StopCountdownRoutine();
            _wasInCountdown = false;
            SetLocalControlsLocked(false);

            if (IsServer && IsSpawned)
            {
                NetSecondsRemaining = InactiveSentinel;
                HandleSecondsRender();
            }

            SyncDebugViews();
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.DuelCountdown)
            {
                _wasInCountdown = true;
                EnsureLocalCursorLockedForDuel();
                SetLocalControlsLocked(true);

                if (IsServer)
                {
                    StopCountdownRoutine();
                    _countdownRoutine = StartCoroutine(ServerCountdownRoutine());
                }

                SyncDebugViews();
                return;
            }

            StopCountdownRoutine();

            if (_controlsLocked)
            {
                SetLocalControlsLocked(false);
            }

            if (phase == MatchPhase.PvP && _wasInCountdown)
            {
                _wasInCountdown = false;
                EnsureLocalCursorLockedForDuel();
                OnDuelStarted?.Invoke();
            }
            else if (phase != MatchPhase.PvP)
            {
                _wasInCountdown = false;
                if (IsServer && IsSpawned)
                {
                    NetSecondsRemaining = InactiveSentinel;
                }
            }

            SyncDebugViews();
        }

        private IEnumerator ServerCountdownRoutine()
        {
            float remaining = Mathf.Max(0.5f, countdownSeconds);
            int lastPublished = Mathf.CeilToInt(remaining);
            NetSecondsRemaining = lastPublished;
            HandleSecondsRender();

            while (remaining > 0f)
            {
                yield return null;
                remaining -= Time.deltaTime;

                int currentDisplay = Mathf.CeilToInt(Mathf.Max(0f, remaining));
                if (currentDisplay != lastPublished)
                {
                    lastPublished = currentDisplay;
                    NetSecondsRemaining = currentDisplay;
                    HandleSecondsRender();
                }
            }

            if (NetSecondsRemaining != 0)
            {
                NetSecondsRemaining = 0;
                HandleSecondsRender();
            }

            _countdownRoutine = null;
            SyncDebugViews();

            if (matchManager != null && matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown)
            {
                matchManager.SetPhase(MatchPhase.PvP);
            }
        }

        private void HandleSecondsRender()
        {
            SecondsRemaining?.NotifyIfChanged();
            SyncDebugViews();

            if (NetSecondsRemaining >= 0)
            {
                OnCountdownTick?.Invoke(NetSecondsRemaining);
            }
        }

        private void SetLocalControlsLocked(bool locked)
        {
            if (locked)
            {
                if (!TryCacheLocalPlayer())
                {
                    return;
                }

                if (_cachedMotor != null) _cachedMotor.enabled = false;
                if (_cachedDash != null) _cachedDash.enabled = false;
                if (_cachedMelee != null) _cachedMelee.enabled = false;
                _controlsLocked = true;
                return;
            }

            if (!_controlsLocked)
            {
                return;
            }

            if (TryCacheLocalPlayer())
            {
                if (_cachedMotor != null) _cachedMotor.enabled = true;
                if (_cachedDash != null) _cachedDash.enabled = true;
                if (_cachedMelee != null) _cachedMelee.enabled = true;
            }

            _controlsLocked = false;
        }

        private void EnsureLocalCursorLockedForDuel()
        {
            if (!TryCacheLocalPlayer() || _cachedLocalPlayer == null)
            {
                return;
            }

            if (_cachedLocalPlayer.TryGetComponent(out PlayerUiFocusBridge focusBridge))
            {
                focusBridge.ExitUiMode(wavePhaseActive: false);
            }
            else if (_cachedLocalPlayer.TryGetComponent(out CursorController cursorController))
            {
                cursorController.SetGameplayInputActive(true);
            }
        }

        private bool TryCacheLocalPlayer()
        {
            NetworkKnightOwner localPlayer = NetworkKnightOwner.LocalKnight;
            if (localPlayer == null)
            {
                return false;
            }

            if (_cachedLocalPlayer != localPlayer)
            {
                _cachedLocalPlayer = localPlayer;
                _cachedMotor = localPlayer.GetComponent<FirstPersonMotor>();
                _cachedDash = localPlayer.GetComponent<PlayerDash>();
                _cachedMelee = localPlayer.GetComponent<MeleeAttack>();
            }

            return true;
        }

        private void ClearCachedPlayer()
        {
            _cachedLocalPlayer = null;
            _cachedMotor = null;
            _cachedDash = null;
            _cachedMelee = null;
        }

        private void StopCountdownRoutine()
        {
            if (_countdownRoutine != null)
            {
                StopCoroutine(_countdownRoutine);
                _countdownRoutine = null;
            }
        }

        private void ResolveMatchManager()
        {
            if (matchManager == null)
            {
                matchManager = GetComponent<NetworkMatchManager>() ?? NetworkMatchManager.Instance;
            }
        }

        private void SyncDebugViews()
        {
            isCountingDownView = IsCountingDown;
            secondsRemainingView = SecondsRemaining != null ? SecondsRemaining.Value : InactiveSentinel;
        }

        [ContextMenu("Debug: Start Duel Countdown")]
        private void DebugStartDuelCountdown()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPDuelCountdown] Start Duel Countdown only works on a spawned Master/Host.");
                return;
            }

            ResolveMatchManager();
            if (matchManager != null)
            {
                matchManager.SetPhase(MatchPhase.DuelCountdown);
            }
        }
    }
}
