using System;
using System.Collections;
using MonsterKnight.Combat;
using MonsterKnight.Network;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Server-authoritative 3-2-1-FIGHT! countdown controller for Center_PvP_Arena.
    /// Locks local movement, dash, and melee attacks during DuelCountdown while keeping mouse look active,
    /// then transitions NetworkMatchManager to MatchPhase.PvP when the timer hits 0.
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

        public readonly NetworkVariable<int> SecondsRemaining = new NetworkVariable<int>(
            InactiveSentinel,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public bool IsCountingDown => matchManager != null && matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown;
        public float CountdownSeconds => countdownSeconds;

        public event Action<int> OnCountdownTick;
        public event Action OnDuelStarted;

        private Coroutine _countdownRoutine;
        private bool _controlsLocked;
        private bool _wasInCountdown;

        private FirstPersonMotor _cachedMotor;
        private FirstPersonLook _cachedLook;
        private CharacterController _cachedController;
        private PlayerDash _cachedDash;
        private MeleeAttack _cachedMelee;
        private PlayerSwordSkills _cachedSkills;
        private PlayerBlockParry _cachedBlockParry;
        private NetworkObject _cachedLocalPlayer;
        private bool _subscribedToMatch;

        private void Awake()
        {
            ResolveMatchManager();
        }

        public override void OnNetworkSpawn()
        {
            ResolveMatchManager();
            SecondsRemaining.OnValueChanged -= HandleSecondsChanged;
            SecondsRemaining.OnValueChanged += HandleSecondsChanged;

            SubscribeMatchManager();
            if (matchManager != null)
            {
                HandlePhaseChanged(matchManager.CurrentPhase.Value);
            }

            SyncDebugViews();
        }

        public override void OnNetworkDespawn()
        {
            SecondsRemaining.OnValueChanged -= HandleSecondsChanged;
            UnsubscribeMatchManager();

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
            if (!IsSpawned)
            {
                return;
            }

            if (!_subscribedToMatch || matchManager == null)
            {
                ResolveMatchManager();
                SubscribeMatchManager();
            }

            // Retry lock cleanly if DuelCountdown began before the local PlayerObject finished spawning
            // or if another script unexpectedly re-enabled a movement/combat component mid-countdown.
            if (IsCountingDown)
            {
                bool anyUnlocked = !_controlsLocked ||
                                   (_cachedMotor != null && _cachedMotor.enabled) ||
                                   (_cachedDash != null && _cachedDash.enabled) ||
                                   (_cachedMelee != null && _cachedMelee.enabled) ||
                                   (_cachedSkills != null && _cachedSkills.enabled) ||
                                   (_cachedBlockParry != null && _cachedBlockParry.enabled);
                if (anyUnlocked)
                {
                    SetLocalControlsLocked(true);
                }
            }
            else if (_controlsLocked)
            {
                // Fail-safe unlock if phase has already left DuelCountdown (prevents permanent Client P2 freeze).
                SetLocalControlsLocked(false);
            }
        }

        /// <summary>
        /// Server-only: cancels any active countdown and resets the networked timer cleanly (for Rematch).
        /// </summary>
        public void ResetCountdown()
        {
            StopCountdownRoutine();
            _wasInCountdown = false;
            SetLocalControlsLocked(false);

            if (IsServer && IsSpawned)
            {
                SecondsRemaining.Value = InactiveSentinel;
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

            if (phase == MatchPhase.PvP)
            {
                // Force-unlock even if _controlsLocked was false (e.g. Safe Shop disabled combat
                // and DuelCountdown was missed or finished early on Client P2).
                ForceUnlockLocalControls();
                _wasInCountdown = false;
                EnsureLocalCursorLockedForDuel();
                OnDuelStarted?.Invoke();
            }
            else
            {
                if (_controlsLocked)
                {
                    SetLocalControlsLocked(false);
                }

                _wasInCountdown = false;

                if (IsServer && IsSpawned)
                {
                    SecondsRemaining.Value = InactiveSentinel;
                }
            }

            SyncDebugViews();
        }

        private IEnumerator ServerCountdownRoutine()
        {
            float remaining = Mathf.Max(0.5f, countdownSeconds);
            int lastPublished = Mathf.CeilToInt(remaining);
            SecondsRemaining.Value = lastPublished;
            SyncDebugViews();

            while (remaining > 0f)
            {
                yield return null;
                remaining -= Time.deltaTime;

                int currentDisplay = Mathf.CeilToInt(Mathf.Max(0f, remaining));
                if (currentDisplay != lastPublished)
                {
                    lastPublished = currentDisplay;
                    SecondsRemaining.Value = currentDisplay;
                    SyncDebugViews();
                }
            }

            if (SecondsRemaining.Value != 0)
            {
                SecondsRemaining.Value = 0;
            }

            _countdownRoutine = null;
            SyncDebugViews();

            if (matchManager != null && matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown)
            {
                matchManager.SetPhase(MatchPhase.PvP);
            }
        }

        private void HandleSecondsChanged(int previous, int next)
        {
            SyncDebugViews();

            if (next >= 0)
            {
                OnCountdownTick?.Invoke(next);
            }
        }

        /// <summary>
        /// Unconditionally re-enables all local movement and combat components (used entering PvP).
        /// </summary>
        public void ForceUnlockLocalControls()
        {
            if (TryCacheLocalPlayer())
            {
                if (_cachedController != null) _cachedController.enabled = true;
                if (_cachedLook != null) _cachedLook.enabled = true;
                if (_cachedMotor != null) _cachedMotor.enabled = true;
                if (_cachedDash != null) _cachedDash.enabled = true;
                if (_cachedMelee != null) _cachedMelee.enabled = true;
                if (_cachedSkills != null) _cachedSkills.enabled = true;
                if (_cachedBlockParry != null) _cachedBlockParry.enabled = true;
            }

            _controlsLocked = false;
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
                if (_cachedSkills != null)
                {
                    _cachedSkills.CancelActiveSkill();
                    _cachedSkills.enabled = false;
                }
                if (_cachedBlockParry != null)
                {
                    _cachedBlockParry.CancelBlock();
                    _cachedBlockParry.enabled = false;
                }
                // Intentionally keep FirstPersonLook enabled so players can look at their opponent during 3-2-1.

                _controlsLocked = true;
                return;
            }

            if (!_controlsLocked)
            {
                return;
            }

            ForceUnlockLocalControls();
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
            if (NetworkManager == null || NetworkManager.LocalClient == null)
            {
                return false;
            }

            NetworkObject localPlayer = NetworkManager.LocalClient.PlayerObject;
            if (localPlayer == null)
            {
                return false;
            }

            if (_cachedLocalPlayer != localPlayer)
            {
                _cachedLocalPlayer = localPlayer;
                _cachedMotor = localPlayer.GetComponent<FirstPersonMotor>();
                _cachedLook = localPlayer.GetComponent<FirstPersonLook>();
                _cachedController = localPlayer.GetComponent<CharacterController>();
                _cachedDash = localPlayer.GetComponent<PlayerDash>();
                _cachedMelee = localPlayer.GetComponent<MeleeAttack>();
                _cachedSkills = localPlayer.GetComponent<PlayerSwordSkills>();
                _cachedBlockParry = localPlayer.GetComponent<PlayerBlockParry>();
            }

            return true;
        }

        private void ClearCachedPlayer()
        {
            _cachedLocalPlayer = null;
            _cachedMotor = null;
            _cachedLook = null;
            _cachedController = null;
            _cachedDash = null;
            _cachedMelee = null;
            _cachedSkills = null;
            _cachedBlockParry = null;
        }

        private void SubscribeMatchManager()
        {
            if (matchManager == null)
            {
                return;
            }

            matchManager.OnPhaseChanged -= HandlePhaseChanged;
            matchManager.OnPhaseChanged += HandlePhaseChanged;
            _subscribedToMatch = true;
        }

        private void UnsubscribeMatchManager()
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            _subscribedToMatch = false;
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
                matchManager = GetComponent<NetworkMatchManager>();
            }

            if (matchManager == null)
            {
                matchManager = NetworkMatchManager.Instance;
            }
        }

        private void SyncDebugViews()
        {
            isCountingDownView = IsCountingDown;
            secondsRemainingView = SecondsRemaining.Value;
        }

        [ContextMenu("Debug: Start Duel Countdown")]
        private void DebugStartDuelCountdown()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPDuelCountdown] Start Duel Countdown only works on a spawned Server/Host.");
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
