using System;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Syncs lightweight match progress per player across the network:
    /// current wave (for "Opponent: Wave X/3" HUD), Classic can count, and PvP ready state.
    /// </summary>
    public class PlayerMatchProgress : NetworkBehaviour
    {
        public readonly NetworkVariable<int> CurrentWave = new NetworkVariable<int>(
            1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        public readonly NetworkVariable<int> ClassicCans = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        public readonly NetworkVariable<bool> IsReadyForPvP = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        public event Action<int> OnWaveChanged;
        public event Action<int> OnCansChanged;
        public event Action<bool> OnReadyChanged;

        public override void OnNetworkSpawn()
        {
            CurrentWave.OnValueChanged += HandleWaveChanged;
            ClassicCans.OnValueChanged += HandleCansChanged;
            IsReadyForPvP.OnValueChanged += HandleReadyChanged;

            OnWaveChanged?.Invoke(CurrentWave.Value);
            OnCansChanged?.Invoke(ClassicCans.Value);
            OnReadyChanged?.Invoke(IsReadyForPvP.Value);
        }

        public override void OnNetworkDespawn()
        {
            CurrentWave.OnValueChanged -= HandleWaveChanged;
            ClassicCans.OnValueChanged -= HandleCansChanged;
            IsReadyForPvP.OnValueChanged -= HandleReadyChanged;
        }

        public void SetCurrentWave(int waveNumber)
        {
            if (!IsOwner)
            {
                return;
            }

            CurrentWave.Value = Mathf.Max(1, waveNumber);
        }

        public void SetClassicCans(int count)
        {
            if (!IsOwner)
            {
                return;
            }

            ClassicCans.Value = Mathf.Max(0, count);
        }

        public void SetReadyForPvP(bool isReady)
        {
            if (!IsOwner)
            {
                return;
            }

            IsReadyForPvP.Value = isReady;
        }

        public void ResetForRematch()
        {
            if (!IsOwner)
            {
                return;
            }

            CurrentWave.Value = 1;
            ClassicCans.Value = 0;
            IsReadyForPvP.Value = false;
        }

        private void HandleWaveChanged(int previous, int next) => OnWaveChanged?.Invoke(next);
        private void HandleCansChanged(int previous, int next) => OnCansChanged?.Invoke(next);
        private void HandleReadyChanged(bool previous, bool next) => OnReadyChanged?.Invoke(next);
    }
}
