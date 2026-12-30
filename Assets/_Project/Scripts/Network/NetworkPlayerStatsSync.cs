using System;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs each player's upgraded RuntimePlayerStats across Photon Fusion 2 (Shared Mode).
    /// Clamps values to safe bounds on the owner's StateAuthority before publishing networked stats.
    /// </summary>
    public class NetworkPlayerStatsSync : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private HealthComponent healthComponent;

        [Header("Validation Clamp Bounds (x = Min, y = Max)")]
        [SerializeField] private Vector2 maxHpBounds = new Vector2(50f, 500f);
        [SerializeField] private Vector2 damageBounds = new Vector2(5f, 150f);
        [SerializeField] private Vector2 attackSpeedBounds = new Vector2(0.5f, 6f);
        [SerializeField] private Vector2 moveSpeedBounds = new Vector2(2f, 16f);

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private float authMaxHpView = 100f;
        [SerializeField] private float authDamageView = 20f;
        [SerializeField] private float authAttackSpeedView = 1.5f;
        [SerializeField] private float authMoveSpeedView = 6f;

        [Networked, OnChangedRender(nameof(HandleStatRender))]
        private float NetMaxHp { get; set; } = 100f;

        [Networked, OnChangedRender(nameof(HandleStatRender))]
        private float NetDamage { get; set; } = 20f;

        [Networked, OnChangedRender(nameof(HandleStatRender))]
        private float NetAttackSpeed { get; set; } = 1.5f;

        [Networked, OnChangedRender(nameof(HandleStatRender))]
        private float NetMoveSpeed { get; set; } = 6f;

        public FusionNetValue<float> AuthoritativeMaxHp { get; private set; }
        public FusionNetValue<float> AuthoritativeDamage { get; private set; }
        public FusionNetValue<float> AuthoritativeAttackSpeed { get; private set; }
        public FusionNetValue<float> AuthoritativeMoveSpeed { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => IsSpawned && (Object.HasStateAuthority || Object.HasInputAuthority);

        public float MaxHp => AuthoritativeMaxHp != null ? AuthoritativeMaxHp.Value : 100f;
        public float Damage => AuthoritativeDamage != null ? AuthoritativeDamage.Value : 20f;
        public float AttackSpeed => AuthoritativeAttackSpeed != null ? AuthoritativeAttackSpeed.Value : 1.5f;
        public float MoveSpeed => AuthoritativeMoveSpeed != null ? AuthoritativeMoveSpeed.Value : 6f;

        public event Action OnAuthoritativeStatsChanged;

        private NetworkMatchManager _subscribedMatchManager;

        private void Awake()
        {
            ResolveReferences();
            EnsureWrappers();
        }

        public override void Spawned()
        {
            ResolveReferences();
            EnsureWrappers();

            if (IsOwner)
            {
                if (runtimeStats != null)
                {
                    runtimeStats.OnStatsChanged -= HandleLocalStatsChanged;
                    runtimeStats.OnStatsChanged += HandleLocalStatsChanged;
                }

                TrySubscribeMatchManager();
                PushLocalStatsToServer();
            }

            AuthoritativeMaxHp.SyncBaseline();
            AuthoritativeDamage.SyncBaseline();
            AuthoritativeAttackSpeed.SyncBaseline();
            AuthoritativeMoveSpeed.SyncBaseline();
            SyncDebugViews();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (runtimeStats != null)
            {
                runtimeStats.OnStatsChanged -= HandleLocalStatsChanged;
            }

            UnsubscribeMatchManager();
        }

        private void EnsureWrappers()
        {
            if (AuthoritativeMaxHp == null) AuthoritativeMaxHp = new FusionNetValue<float>(() => IsSpawned ? NetMaxHp : 100f, 100f);
            if (AuthoritativeDamage == null) AuthoritativeDamage = new FusionNetValue<float>(() => IsSpawned ? NetDamage : 20f, 20f);
            if (AuthoritativeAttackSpeed == null) AuthoritativeAttackSpeed = new FusionNetValue<float>(() => IsSpawned ? NetAttackSpeed : 1.5f, 1.5f);
            if (AuthoritativeMoveSpeed == null) AuthoritativeMoveSpeed = new FusionNetValue<float>(() => IsSpawned ? NetMoveSpeed : 6f, 6f);
        }

        public void PushLocalStatsToServer()
        {
            if (!IsOwner || !IsSpawned || !Object.HasStateAuthority)
            {
                return;
            }

            ResolveReferences();
            if (runtimeStats == null)
            {
                return;
            }

            NetworkMatchManager matchManager = NetworkMatchManager.Instance;
            MatchPhase phase = matchManager != null ? matchManager.CurrentPhase.Value : MatchPhase.Lobby;

            if (phase == MatchPhase.PvP || phase == MatchPhase.MatchOver)
            {
                return;
            }

            float clampedMaxHp = Mathf.Clamp(runtimeStats.MaxHp, maxHpBounds.x, maxHpBounds.y);
            float clampedDamage = Mathf.Clamp(runtimeStats.AttackDamage, damageBounds.x, damageBounds.y);
            float clampedAttackSpeed = Mathf.Clamp(runtimeStats.AttackSpeed, attackSpeedBounds.x, attackSpeedBounds.y);
            float clampedMoveSpeed = Mathf.Clamp(runtimeStats.MoveSpeed, moveSpeedBounds.x, moveSpeedBounds.y);

            NetMaxHp = clampedMaxHp;
            NetDamage = clampedDamage;
            NetAttackSpeed = clampedAttackSpeed;
            NetMoveSpeed = clampedMoveSpeed;

            SyncHealthComponent(clampedMaxHp, phase);
            HandleStatRender();
        }

        private void SyncHealthComponent(float clampedMaxHp, MatchPhase phase)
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

        private void HandleLocalStatsChanged() => PushLocalStatsToServer();

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (IsOwner && phase == MatchPhase.DuelCountdown)
            {
                PushLocalStatsToServer();
            }
        }

        private void HandleStatRender()
        {
            AuthoritativeMaxHp?.NotifyIfChanged();
            AuthoritativeDamage?.NotifyIfChanged();
            AuthoritativeAttackSpeed?.NotifyIfChanged();
            AuthoritativeMoveSpeed?.NotifyIfChanged();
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
            if (runtimeStats == null) runtimeStats = GetComponent<RuntimePlayerStats>();
            if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
        }

        private void SyncDebugViews()
        {
            authMaxHpView = MaxHp;
            authDamageView = Damage;
            authAttackSpeedView = AttackSpeed;
            authMoveSpeedView = MoveSpeed;
        }

        [ContextMenu("Debug: Push Local Stats")]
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
