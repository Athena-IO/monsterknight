using System.Collections.Generic;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Master-triggered teleport controller for moving both knights into Center_PvP_Arena
    /// when DuelCountdown begins, and back to Arena_A / Arena_B for Rematch (Fusion 2 Shared Mode).
    /// </summary>
    public class PvPTeleportController : NetworkBehaviour
    {
        [Header("Match Reference")]
        [SerializeField] private NetworkMatchManager matchManager;

        [Header("PvP Arena Spawns (Optional Overrides)")]
        [SerializeField] private Transform pvpSpawnP1;
        [SerializeField] private Transform pvpSpawnP2;
        [SerializeField] private string pvpSpawnP1Path = "Center_PvP_Arena/PvP_Spawn_P1";
        [SerializeField] private string pvpSpawnP2Path = "Center_PvP_Arena/PvP_Spawn_P2";
        [SerializeField] private Vector3 pvpFallbackPosP1 = new Vector3(0f, 1f, -8f);
        [SerializeField] private Vector3 pvpFallbackPosP2 = new Vector3(0f, 1f, 8f);
        [SerializeField] private Vector3 pvpFallbackEulerP1 = Vector3.zero;
        [SerializeField] private Vector3 pvpFallbackEulerP2 = new Vector3(0f, 180f, 0f);

        [Header("Wave Arena Spawns (For Rematch)")]
        [SerializeField] private Transform waveSpawnP1;
        [SerializeField] private Transform waveSpawnP2;
        [SerializeField] private string waveSpawnP1Path = "Arena_A/SpawnPoint_P1";
        [SerializeField] private string waveSpawnP2Path = "Arena_B/SpawnPoint_P2";
        [SerializeField] private Vector3 waveFallbackPosP1 = new Vector3(-40f, 1f, 0f);
        [SerializeField] private Vector3 waveFallbackPosP2 = new Vector3(40f, 1f, 0f);

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;

        private void Awake()
        {
            ResolveMatchManager();
        }

        public override void Spawned()
        {
            ResolveMatchManager();
            ResolveSceneSpawnsIfMissing();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        public void TeleportToPvPArena()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            TeleportAllPlayers(toPvP: true);
        }

        public void TeleportBackToWaveArenas()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            TeleportAllPlayers(toPvP: false);
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (phase == MatchPhase.DuelCountdown)
            {
                TeleportToPvPArena();
            }
        }

        private void TeleportAllPlayers(bool toPvP)
        {
            ResolveSceneSpawnsIfMissing();

            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight == null || !knight.IsSpawned)
                {
                    continue;
                }

                bool isPlayer1 = (bool)knight.IsFirstPlayer;
                GetTargetPose(isPlayer1, toPvP, out Vector3 targetPos, out Quaternion targetRot);
                RPC_TeleportPlayer(knight.OwnerClientId, targetPos, targetRot, toPvP, isPlayer1);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TeleportPlayer(
            ulong targetClientId,
            Vector3 targetPos,
            Quaternion targetRot,
            bool toPvP,
            bool isPlayer1)
        {
            NetworkKnightOwner localPlayer = NetworkKnightOwner.LocalKnight;
            if (localPlayer == null || localPlayer.OwnerClientId != targetClientId)
            {
                return;
            }

            ApplyTeleportAndReset(localPlayer, targetPos, targetRot, toPvP, isPlayer1);
        }

        private void ApplyTeleportAndReset(
            NetworkKnightOwner playerObject,
            Vector3 targetPos,
            Quaternion targetRot,
            bool toPvP,
            bool isPlayer1)
        {
            if (playerObject.TryGetComponent(out FirstPersonMotor motor))
            {
                motor.Teleport(targetPos, targetRot);
            }
            else
            {
                playerObject.transform.SetPositionAndRotation(targetPos, targetRot);
            }

            if (playerObject.TryGetComponent(out NetworkTransform netTransform))
            {
                netTransform.Teleport(targetPos, targetRot);
            }

            if (playerObject.TryGetComponent(out FirstPersonLook look))
            {
                look.ResetPitch();
            }

            if (playerObject.TryGetComponent(out HealthComponent health))
            {
                health.ResetHealth();
            }

            if (playerObject.TryGetComponent(out SecondWindRespawn secondWind))
            {
                secondWind.SetWavePhaseActive(!toPvP);

                if (!toPvP)
                {
                    ResolveSceneSpawnsIfMissing();
                    Transform waveSpawn = isPlayer1 ? waveSpawnP1 : waveSpawnP2;
                    if (waveSpawn != null)
                    {
                        secondWind.SetSpawnPoint(waveSpawn);
                    }
                }
            }
        }

        private void GetTargetPose(bool isPlayer1, bool toPvP, out Vector3 position, out Quaternion rotation)
        {
            if (toPvP)
            {
                Transform spawn = isPlayer1 ? pvpSpawnP1 : pvpSpawnP2;
                if (spawn != null)
                {
                    position = spawn.position;
                    rotation = spawn.rotation;
                    return;
                }

                position = isPlayer1 ? pvpFallbackPosP1 : pvpFallbackPosP2;
                rotation = Quaternion.Euler(isPlayer1 ? pvpFallbackEulerP1 : pvpFallbackEulerP2);
                return;
            }

            Transform waveSpawn = isPlayer1 ? waveSpawnP1 : waveSpawnP2;
            if (waveSpawn != null)
            {
                position = waveSpawn.position;
                rotation = waveSpawn.rotation;
                return;
            }

            position = isPlayer1 ? waveFallbackPosP1 : waveFallbackPosP2;
            rotation = Quaternion.identity;
        }

        private void ResolveMatchManager()
        {
            if (matchManager == null)
            {
                matchManager = GetComponent<NetworkMatchManager>() ?? NetworkMatchManager.Instance;
            }
        }

        private void ResolveSceneSpawnsIfMissing()
        {
            if (pvpSpawnP1 == null) pvpSpawnP1 = FindTransformByPath(pvpSpawnP1Path);
            if (pvpSpawnP2 == null) pvpSpawnP2 = FindTransformByPath(pvpSpawnP2Path);
            if (waveSpawnP1 == null) waveSpawnP1 = FindTransformByPath(waveSpawnP1Path);
            if (waveSpawnP2 == null) waveSpawnP2 = FindTransformByPath(waveSpawnP2Path);
        }

        private static Transform FindTransformByPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            GameObject found = GameObject.Find(path);
            return found != null ? found.transform : null;
        }

        [ContextMenu("Debug: Teleport To PvP Arena")]
        private void DebugTeleportToPvP()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPTeleportController] Teleport To PvP only works on a spawned Master/Host.");
                return;
            }

            TeleportToPvPArena();
        }

        [ContextMenu("Debug: Teleport Back To Wave Arenas")]
        private void DebugTeleportToWaveArenas()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPTeleportController] Teleport Back To Wave Arenas only works on a spawned Master/Host.");
                return;
            }

            TeleportBackToWaveArenas();
        }
    }
}
