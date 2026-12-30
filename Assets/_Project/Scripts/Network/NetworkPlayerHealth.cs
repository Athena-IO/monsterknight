using System;
using Fusion;
using MonsterKnight.Combat;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Replicates a knight's authoritative health (current and max HP) under Photon Fusion 2 (Shared Mode)
    /// so DuelHudUI and NetworkDuelEndHandler always see synchronized values.
    /// </summary>
    public class NetworkPlayerHealth : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private float syncedCurrentHpView;
        [SerializeField] private float syncedMaxHpView;

        [Networked, OnChangedRender(nameof(HandleHealthRender))]
        private float NetCurrentHp { get; set; } = 100f;

        [Networked, OnChangedRender(nameof(HandleHealthRender))]
        private float NetMaxHp { get; set; } = 100f;

        public FusionNetValue<float> SyncedCurrentHp { get; private set; }
        public FusionNetValue<float> SyncedMaxHp { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => IsSpawned && (Object.HasStateAuthority || Object.HasInputAuthority);
        public float CurrentHp => SyncedCurrentHp != null ? SyncedCurrentHp.Value : 100f;
        public float MaxHp => SyncedMaxHp != null ? SyncedMaxHp.Value : 100f;
        public float NormalizedHp => MaxHp > 0f ? Mathf.Clamp01(CurrentHp / MaxHp) : 0f;
        public bool IsAlive => CurrentHp > 0f;

        public event Action<float, float> OnSyncedHealthChanged;

        private void Awake()
        {
            ResolveHealthComponent();
            EnsureWrappers();
        }

        public override void Spawned()
        {
            ResolveHealthComponent();
            EnsureWrappers();

            if (Object.HasStateAuthority && healthComponent != null)
            {
                PushHealthToNetwork(healthComponent.CurrentHp, healthComponent.MaxHp);
                healthComponent.OnHealthChanged -= HandleOwnerHealthChanged;
                healthComponent.OnHealthChanged += HandleOwnerHealthChanged;
            }

            SyncedCurrentHp.SyncBaseline();
            SyncedMaxHp.SyncBaseline();
            SyncDebugViews();
            OnSyncedHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (healthComponent != null)
            {
                healthComponent.OnHealthChanged -= HandleOwnerHealthChanged;
            }
        }

        private void EnsureWrappers()
        {
            if (SyncedCurrentHp == null) SyncedCurrentHp = new FusionNetValue<float>(() => IsSpawned ? NetCurrentHp : 100f, 100f);
            if (SyncedMaxHp == null) SyncedMaxHp = new FusionNetValue<float>(() => IsSpawned ? NetMaxHp : 100f, 100f);
        }

        private void HandleOwnerHealthChanged(float currentHp, float maxHp)
        {
            if (!IsSpawned || !Object.HasStateAuthority)
            {
                return;
            }

            PushHealthToNetwork(currentHp, maxHp);

            if (currentHp <= 0f)
            {
                NetworkDuelEndHandler endHandler = FindFirstObjectByType<NetworkDuelEndHandler>();
                if (endHandler != null && endHandler.IsSpawned)
                {
                    endHandler.RPC_NotifyPlayerKnockedOut();
                }
            }
        }

        private void PushHealthToNetwork(float currentHp, float maxHp)
        {
            float safeMax = Mathf.Max(1f, maxHp);
            float safeCurrent = Mathf.Clamp(currentHp, 0f, safeMax);
            bool changed = false;

            if (!Mathf.Approximately(NetMaxHp, safeMax))
            {
                NetMaxHp = safeMax;
                changed = true;
            }

            if (!Mathf.Approximately(NetCurrentHp, safeCurrent))
            {
                NetCurrentHp = safeCurrent;
                changed = true;
            }

            if (changed)
            {
                HandleHealthRender();
            }
        }

        private void HandleHealthRender()
        {
            SyncedCurrentHp?.NotifyIfChanged();
            SyncedMaxHp?.NotifyIfChanged();
            SyncDebugViews();
            OnSyncedHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        private void SyncDebugViews()
        {
            syncedCurrentHpView = CurrentHp;
            syncedMaxHpView = MaxHp;
        }

        private void ResolveHealthComponent()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }
        }

        [ContextMenu("Debug: Deal 20 Damage")]
        private void DebugDealServerDamage()
        {
            if (!IsOwner || !IsSpawned)
            {
                Debug.LogWarning("[NetworkPlayerHealth] Deal 20 Damage only works on the spawned StateAuthority.");
                return;
            }

            ResolveHealthComponent();
            if (healthComponent != null)
            {
                healthComponent.TakeDamage(20f, transform.position);
            }
        }
    }
}
