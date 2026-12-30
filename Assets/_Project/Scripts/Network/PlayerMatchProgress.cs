using System;
using Fusion;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs lightweight match progress per player across Photon Fusion 2:
    /// current wave (for "Opponent: Wave X/3" HUD), Classic can count, and PvP ready state.
    /// </summary>
    public class PlayerMatchProgress : NetworkBehaviour
    {
        [Networked, OnChangedRender(nameof(HandleWaveRender))]
        private int NetWave { get; set; } = 1;

        [Networked, OnChangedRender(nameof(HandleCansRender))]
        private int NetCans { get; set; }

        [Networked, OnChangedRender(nameof(HandleReadyRender))]
        private NetworkBool NetReady { get; set; }

        public FusionNetValue<int> CurrentWave { get; private set; }
        public FusionNetValue<int> ClassicCans { get; private set; }
        public FusionNetValue<bool> IsReadyForPvP { get; private set; }

        public event Action<int> OnWaveChanged;
        public event Action<int> OnCansChanged;
        public event Action<bool> OnReadyChanged;

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => Object != null && Object.IsValid && (Object.HasStateAuthority || Object.HasInputAuthority);

        private void Awake()
        {
            EnsureWrappers();
        }

        public override void Spawned()
        {
            EnsureWrappers();
            if (Object.HasStateAuthority)
            {
                NetWave = Mathf.Max(1, NetWave);
            }

            CurrentWave.SyncBaseline();
            ClassicCans.SyncBaseline();
            IsReadyForPvP.SyncBaseline();

            OnWaveChanged?.Invoke(CurrentWave.Value);
            OnCansChanged?.Invoke(ClassicCans.Value);
            OnReadyChanged?.Invoke(IsReadyForPvP.Value);
        }

        private void EnsureWrappers()
        {
            if (CurrentWave == null) CurrentWave = new FusionNetValue<int>(() => IsSpawned ? NetWave : 1, 1);
            if (ClassicCans == null) ClassicCans = new FusionNetValue<int>(() => IsSpawned ? NetCans : 0, 0);
            if (IsReadyForPvP == null) IsReadyForPvP = new FusionNetValue<bool>(() => IsSpawned && (bool)NetReady, false);
        }

        public void SetCurrentWave(int waveNumber)
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            int clamped = Mathf.Max(1, waveNumber);
            if (NetWave != clamped)
            {
                NetWave = clamped;
                HandleWaveRender();
            }
        }

        public void SetClassicCans(int count)
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            int clamped = Mathf.Max(0, count);
            if (NetCans != clamped)
            {
                NetCans = clamped;
                HandleCansRender();
            }
        }

        public void SetReadyForPvP(bool isReady)
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            if ((bool)NetReady != isReady)
            {
                NetReady = isReady;
                HandleReadyRender();
            }

            if (isReady && NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsSpawned)
            {
                NetworkMatchManager.Instance.RPC_RequestCheckReadyState();
            }
        }

        public void ResetForRematch()
        {
            if (!IsOwner || !IsSpawned)
            {
                return;
            }

            NetWave = 1;
            NetCans = 0;
            NetReady = false;
            HandleWaveRender();
            HandleCansRender();
            HandleReadyRender();
        }

        private void HandleWaveRender()
        {
            CurrentWave?.NotifyIfChanged();
            OnWaveChanged?.Invoke(NetWave);
        }

        private void HandleCansRender()
        {
            ClassicCans?.NotifyIfChanged();
            OnCansChanged?.Invoke(NetCans);
        }

        private void HandleReadyRender()
        {
            IsReadyForPvP?.NotifyIfChanged();
            OnReadyChanged?.Invoke((bool)NetReady);
        }
    }
}
