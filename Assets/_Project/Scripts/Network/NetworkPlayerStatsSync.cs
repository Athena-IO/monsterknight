using System;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs each player's upgraded RuntimePlayerStats to the Server before PvP.
    /// Server clamps values to safe bounds and stores authoritative NetworkVariables
    /// so PvP combat (AM-P3-T07) never trusts raw client damage numbers.
    /// </summary>
    public class NetworkPlayerStatsSync : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private HealthComponent healthComponent;

        [Header("Server Validation Clamp Bounds (x = Min, y = Max)")]
        [SerializeField] private Vector2 maxHpBounds = new Vector2(50f, 500f);
        [SerializeField] private Vector2 damageBounds = new Vector2(5f, 150f);
        [SerializeField] private Vector2 attackSpeedBounds = new Vector2(0.5f, 6f);
        [SerializeField] private Vector2 moveSpeedBounds = new Vector2(2f, 16f);

        [Header("Debug (Read-Only Server Snapshot)")]
        [SerializeField] private float authMaxHpView = 150f;
        [SerializeField] private float authDamageView = 18f;
        [SerializeField] private float authAttackSpeedView = 1.35f;
        [SerializeField] private float authMoveSpeedView = 6f;

        public readonly NetworkVariable<float> AuthoritativeMaxHp = new NetworkVariable<float>(
            150f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<float> AuthoritativeDamage = new NetworkVariable<float>(
            18f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<float> AuthoritativeAttackSpeed = new NetworkVariable<float>(
            1.35f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<float> AuthoritativeMoveSpeed = new NetworkVariable<float>(
            6f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public float MaxHp => AuthoritativeMaxHp.Value;
        public float Damage => AuthoritativeDamage.Value;
        public float AttackSpeed => AuthoritativeAttackSpeed.Value;
        public float MoveSpeed => AuthoritativeMoveSpeed.Value;

        public event Action OnAuthoritativeStatsChanged;

        private NetworkMatchManager _subscribedMatchManager;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();

            AuthoritativeMaxHp.OnValueChanged += HandleSyncedStatChanged;
            AuthoritativeDamage.OnValueChanged += HandleSyncedStatChanged;
            AuthoritativeAttackSpeed.OnValueChanged += HandleSyncedStatChanged;
            AuthoritativeMoveSpeed.OnValueChanged += HandleSyncedStatChanged;

            if (IsOwner)
            {
                if (runtimeStats != null)
                {
                    runtimeStats.OnStatsChanged += HandleLocalStatsChanged;
                }

                TrySubscribeMatchManager();
                PushLocalStatsToServer();
            }

            SyncDebugViews();
        }

        private void Update()
        {
            if (IsOwner && IsSpawned && _subscribedMatchManager == null)
            {
                TrySubscribeMatchManager();
            }
        }

        public override void OnNetworkDespawn()
        {
            AuthoritativeMaxHp.OnValueChanged -= HandleSyncedStatChanged;
            AuthoritativeDamage.OnValueChanged -= HandleSyncedStatChanged;
            AuthoritativeAttackSpeed.OnValueChanged -= HandleSyncedStatChanged;
            AuthoritativeMoveSpeed.OnValueChanged -= HandleSyncedStatChanged;

            if (runtimeStats != null)
            {
                runtimeStats.OnStatsChanged -= HandleLocalStatsChanged;
            }

            UnsubscribeMatchManager();
        }

        /// <summary>
        /// Sends the local owner's current RuntimePlayerStats to the server for clamping and storage.
        /// </summary>
        public void PushLocalStatsToServer()
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            ResolveReferences();
            if (runtimeStats == null)
            {
                return;
            }

            SubmitStatsServerRpc(
                runtimeStats.MaxHp,
                runtimeStats.AttackDamage,
                runtimeStats.AttackSpeed,
                runtimeStats.MoveSpeed
            );
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SubmitStatsServerRpc(float maxHp, float damage, float attackSpeed, float moveSpeed)
        {
            NetworkMatchManager matchManager = NetworkMatchManager.Instance;
            MatchPhase phase = matchManager != null ? matchManager.CurrentPhase.Value : MatchPhase.Lobby;

            // Prevent stat submissions from mutating values mid-duel or on MatchOver.
            if (phase == MatchPhase.PvP || phase == MatchPhase.MatchOver)
            {
                return;
            }

            float clampedMaxHp = Mathf.Clamp(maxHp, maxHpBounds.x, maxHpBounds.y);
            float clampedDamage = Mathf.Clamp(damage, damageBounds.x, damageBounds.y);
            float clampedAttackSpeed = Mathf.Clamp(attackSpeed, attackSpeedBounds.x, attackSpeedBounds.y);
            float clampedMoveSpeed = Mathf.Clamp(moveSpeed, moveSpeedBounds.x, moveSpeedBounds.y);

            if (!Mathf.Approximately(AuthoritativeMaxHp.Value, clampedMaxHp))
            {
                AuthoritativeMaxHp.Value = clampedMaxHp;
            }

            if (!Mathf.Approximately(AuthoritativeDamage.Value, clampedDamage))
            {
                AuthoritativeDamage.Value = clampedDamage;
            }

            if (!Mathf.Approximately(AuthoritativeAttackSpeed.Value, clampedAttackSpeed))
            {
                AuthoritativeAttackSpeed.Value = clampedAttackSpeed;
            }

            if (!Mathf.Approximately(AuthoritativeMoveSpeed.Value, clampedMoveSpeed))
            {
                AuthoritativeMoveSpeed.Value = clampedMoveSpeed;
            }

            SyncServerHealthComponent(clampedMaxHp, phase);
            SyncDebugViews();
        }

        private void SyncServerHealthComponent(float clampedMaxHp, MatchPhase phase)
        {
            ResolveReferences();
            if (healthComponent == null)
            {
                return;
            }

            if (phase == MatchPhase.DuelCountdown)
            {
                healthComponent.Initialize(clampedMaxHp);
                return;
            }

            float currentMax = healthComponent.MaxHp;
            if (clampedMaxHp > currentMax + 0.01f)
            {
                healthComponent.IncreaseMaxHp(clampedMaxHp - currentMax, healAddedAmount: true);
            }
            else if (clampedMaxHp < currentMax - 0.01f)
            {
                healthComponent.Initialize(clampedMaxHp);
            }
        }

        /// <summary>
        /// Server-only: resets authoritative NetworkVariable stats back to base asset values (used on Rematch).
        /// </summary>
        public void ResetAuthoritativeStatsServer()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            ResolveReferences();
            if (runtimeStats == null)
            {
                return;
            }

            runtimeStats.ResetToBase();
            float clampedMaxHp = Mathf.Clamp(runtimeStats.MaxHp, maxHpBounds.x, maxHpBounds.y);
            float clampedDamage = Mathf.Clamp(runtimeStats.AttackDamage, damageBounds.x, damageBounds.y);
            float clampedAttackSpeed = Mathf.Clamp(runtimeStats.AttackSpeed, attackSpeedBounds.x, attackSpeedBounds.y);
            float clampedMoveSpeed = Mathf.Clamp(runtimeStats.MoveSpeed, moveSpeedBounds.x, moveSpeedBounds.y);

            AuthoritativeMaxHp.Value = clampedMaxHp;
            AuthoritativeDamage.Value = clampedDamage;
            AuthoritativeAttackSpeed.Value = clampedAttackSpeed;
            AuthoritativeMoveSpeed.Value = clampedMoveSpeed;
            SyncDebugViews();
        }

        private void HandleLocalStatsChanged()
        {
            PushLocalStatsToServer();
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (IsOwner && (phase == MatchPhase.Waves || phase == MatchPhase.Shop || phase == MatchPhase.DuelCountdown))
            {
                PushLocalStatsToServer();
            }
        }

        private void HandleSyncedStatChanged(float previous, float next)
        {
            SyncDebugViews();
            OnAuthoritativeStatsChanged?.Invoke();
        }

        private void TrySubscribeMatchManager()
        {
            NetworkMatchManager manager = NetworkMatchManager.Instance;
            if (manager == null || _subscribedMatchManager == manager)
            {
                return;
            }

            UnsubscribeMatchManager();
            _subscribedMatchManager = manager;
            _subscribedMatchManager.OnPhaseChanged += HandlePhaseChanged;
        }

        private void UnsubscribeMatchManager()
        {
            if (_subscribedMatchManager != null)
            {
                _subscribedMatchManager.OnPhaseChanged -= HandlePhaseChanged;
                _subscribedMatchManager = null;
            }
        }

        private void ResolveReferences()
        {
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }
        }

        private void SyncDebugViews()
        {
            authMaxHpView = AuthoritativeMaxHp.Value;
            authDamageView = AuthoritativeDamage.Value;
            authAttackSpeedView = AuthoritativeAttackSpeed.Value;
            authMoveSpeedView = AuthoritativeMoveSpeed.Value;
        }

        [ContextMenu("Debug: Push Local Stats To Server")]
        private void DebugPushLocalStats()
        {
            if (!IsOwner || !IsSpawned)
            {
                Debug.LogWarning("[NetworkPlayerStatsSync] Push Local Stats only works on the spawned Owner.");
                return;
            }

            PushLocalStatsToServer();
        }
    }
}
