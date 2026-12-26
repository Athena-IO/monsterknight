using System;
using MonsterKnight.Combat;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Replicates a knight's authoritative health (current and max HP) from Server to all clients
    /// so DuelHudUI and match-end logic always see synchronized values.
    /// </summary>
    public class NetworkPlayerHealth : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private HealthComponent healthComponent;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private float syncedCurrentHpView;
        [SerializeField] private float syncedMaxHpView;

        public readonly NetworkVariable<float> SyncedCurrentHp = new NetworkVariable<float>(
            100f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public readonly NetworkVariable<float> SyncedMaxHp = new NetworkVariable<float>(
            100f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public float CurrentHp => SyncedCurrentHp.Value;
        public float MaxHp => SyncedMaxHp.Value;
        public float NormalizedHp => SyncedMaxHp.Value > 0f
            ? Mathf.Clamp01(SyncedCurrentHp.Value / SyncedMaxHp.Value)
            : 0f;
        public bool IsAlive => SyncedCurrentHp.Value > 0f;

        public event Action<float, float> OnSyncedHealthChanged;

        private void Awake()
        {
            ResolveHealthComponent();
        }

        public override void OnNetworkSpawn()
        {
            ResolveHealthComponent();

            SyncedCurrentHp.OnValueChanged += HandleSyncedValueChanged;
            SyncedMaxHp.OnValueChanged += HandleSyncedValueChanged;

            if (IsServer && healthComponent != null)
            {
                PushHealthToNetwork(healthComponent.CurrentHp, healthComponent.MaxHp);
                healthComponent.OnHealthChanged += HandleServerHealthChanged;
            }

            SyncDebugViews();
            OnSyncedHealthChanged?.Invoke(SyncedCurrentHp.Value, SyncedMaxHp.Value);
        }

        public override void OnNetworkDespawn()
        {
            SyncedCurrentHp.OnValueChanged -= HandleSyncedValueChanged;
            SyncedMaxHp.OnValueChanged -= HandleSyncedValueChanged;

            if (healthComponent != null)
            {
                healthComponent.OnHealthChanged -= HandleServerHealthChanged;
            }
        }

        private void HandleServerHealthChanged(float currentHp, float maxHp)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            PushHealthToNetwork(currentHp, maxHp);
        }

        private void PushHealthToNetwork(float currentHp, float maxHp)
        {
            float safeMax = Mathf.Max(1f, maxHp);
            float safeCurrent = Mathf.Clamp(currentHp, 0f, safeMax);

            if (!Mathf.Approximately(SyncedMaxHp.Value, safeMax))
            {
                SyncedMaxHp.Value = safeMax;
            }

            if (!Mathf.Approximately(SyncedCurrentHp.Value, safeCurrent))
            {
                SyncedCurrentHp.Value = safeCurrent;
            }
        }

        private void HandleSyncedValueChanged(float previous, float next)
        {
            SyncDebugViews();
            OnSyncedHealthChanged?.Invoke(SyncedCurrentHp.Value, SyncedMaxHp.Value);
        }

        private void SyncDebugViews()
        {
            syncedCurrentHpView = SyncedCurrentHp.Value;
            syncedMaxHpView = SyncedMaxHp.Value;
        }

        private void ResolveHealthComponent()
        {
            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }
        }

        [ContextMenu("Debug: Deal 20 Server Damage")]
        private void DebugDealServerDamage()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[NetworkPlayerHealth] Deal 20 Server Damage only works on a spawned Server/Host.");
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
