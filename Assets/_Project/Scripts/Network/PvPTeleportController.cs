using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Server-triggered teleport controller for moving both knights into Center_PvP_Arena
    /// when DuelCountdown begins, and back to Arena_A / Arena_B for Rematch.
    /// Respects Owner-authoritative NetworkTransform by executing physical Teleport on each owning client
    /// while resetting HealthComponent and SecondWindRespawn on both server and owner.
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

        private void Awake()
        {
            ResolveMatchManager();
        }

        public override void OnNetworkSpawn()
        {
            ResolveMatchManager();
            ResolveSceneSpawnsIfMissing();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        /// <summary>
        /// Server-only: teleports all connected players to Center_PvP_Arena at 100% Max HP
        /// with Second Wind disabled.
        /// </summary>
        public void TeleportToPvPArena()
        {
            if (!IsServer || !IsSpawned || NetworkManager == null)
            {
                return;
            }

            TeleportAllPlayers(toPvP: true);
        }

        /// <summary>
        /// Server-only: teleports all connected players back to their wave arenas (Arena_A / Arena_B)
        /// at 100% Max HP with Second Wind re-enabled (used by Rematch).
        /// </summary>
        public void TeleportBackToWaveArenas()
        {
            if (!IsServer || !IsSpawned || NetworkManager == null)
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

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                ulong clientId = clients[i].ClientId;
                bool isHostPlayer = clientId == NetworkManager.ServerClientId;
                GetTargetPose(isHostPlayer, toPvP, out Vector3 targetPos, out Quaternion targetRot);

                TeleportPlayerRpc(clientId, targetPos, targetRot, toPvP, isHostPlayer);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void TeleportPlayerRpc(
            ulong targetClientId,
            Vector3 targetPos,
            Quaternion targetRot,
            bool toPvP,
            bool isHostPlayer)
        {
            if (NetworkManager == null)
            {
                return;
            }

            bool isLocalTarget = NetworkManager.LocalClientId == targetClientId;
            if (isLocalTarget)
            {
                NetworkObject localPlayer = NetworkManager.LocalClient?.PlayerObject;
                if (localPlayer != null)
                {
                    ApplyTeleportAndReset(localPlayer, targetPos, targetRot, toPvP, isHostPlayer, applyTransform: true);
                }

                return;
            }

            // On host/server, also reset authoritative HP and SecondWind state for the remote client
            // without overwriting its Owner-authoritative NetworkTransform position.
            if (IsServer && NetworkManager.ConnectedClients.TryGetValue(targetClientId, out NetworkClient remoteClient))
            {
                if (remoteClient.PlayerObject != null)
                {
                    ApplyTeleportAndReset(remoteClient.PlayerObject, targetPos, targetRot, toPvP, isHostPlayer, applyTransform: false);
                }
            }
        }

        private void ApplyTeleportAndReset(
            NetworkObject playerObject,
            Vector3 targetPos,
            Quaternion targetRot,
            bool toPvP,
            bool isHostPlayer,
            bool applyTransform)
        {
            if (applyTransform)
            {
                if (playerObject.TryGetComponent(out FirstPersonMotor motor))
                {
                    motor.Teleport(targetPos, targetRot);
                }
                else
                {
                    playerObject.transform.SetPositionAndRotation(targetPos, targetRot);
                }

                // Guarantee CharacterController cannot remain disabled if it was off before Teleport().
                if (playerObject.TryGetComponent(out CharacterController cc))
                {
                    cc.enabled = true;
                }

                if (playerObject.TryGetComponent(out FirstPersonLook look))
                {
                    look.ResetPitch();
                }
            }

            if (playerObject.TryGetComponent(out NetworkSkillSync skillSync))
            {
                skillSync.ClearCombatStateForNewRound();
            }
            else if (playerObject.TryGetComponent(out SwordEnchantSystem enchants))
            {
                enchants.ClearIncomingDebuffs();
            }

            if (playerObject.TryGetComponent(out PlayerSwordSkills skills))
            {
                skills.CancelActiveSkill();
            }

            if (playerObject.TryGetComponent(out PlayerBlockParry blockParry))
            {
                blockParry.CancelBlock();
            }

            if (playerObject.TryGetComponent(out MeleeComboState comboState))
            {
                comboState.ResetCombo();
            }

            if (playerObject.TryGetComponent(out NetworkPvPCombat pvpCombat))
            {
                pvpCombat.ClearLastServerHit();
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
                    Transform waveSpawn = isHostPlayer ? waveSpawnP1 : waveSpawnP2;
                    if (waveSpawn != null)
                    {
                        secondWind.SetSpawnPoint(waveSpawn);
                    }
                }
            }
        }

        private void GetTargetPose(bool isHostPlayer, bool toPvP, out Vector3 position, out Quaternion rotation)
        {
            if (toPvP)
            {
                Transform spawn = isHostPlayer ? pvpSpawnP1 : pvpSpawnP2;
                if (spawn != null)
                {
                    position = spawn.position;
                    rotation = spawn.rotation;
                    return;
                }

                position = isHostPlayer ? pvpFallbackPosP1 : pvpFallbackPosP2;
                rotation = Quaternion.Euler(isHostPlayer ? pvpFallbackEulerP1 : pvpFallbackEulerP2);
                return;
            }

            Transform waveSpawn = isHostPlayer ? waveSpawnP1 : waveSpawnP2;
            if (waveSpawn != null)
            {
                position = waveSpawn.position;
                rotation = waveSpawn.rotation;
                return;
            }

            position = isHostPlayer ? waveFallbackPosP1 : waveFallbackPosP2;
            rotation = Quaternion.identity;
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

        private void ResolveSceneSpawnsIfMissing()
        {
            if (pvpSpawnP1 == null)
            {
                pvpSpawnP1 = FindTransformByPath(pvpSpawnP1Path);
            }

            if (pvpSpawnP2 == null)
            {
                pvpSpawnP2 = FindTransformByPath(pvpSpawnP2Path);
            }

            if (waveSpawnP1 == null)
            {
                waveSpawnP1 = FindTransformByPath(waveSpawnP1Path);
            }

            if (waveSpawnP2 == null)
            {
                waveSpawnP2 = FindTransformByPath(waveSpawnP2Path);
            }
        }

        private static Transform FindTransformByPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            GameObject found = GameObject.Find(path);
            return found != null ? found.transform : null;
        }

        [ContextMenu("Debug: Teleport To PvP Arena")]
        private void DebugTeleportToPvP()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPTeleportController] Teleport To PvP only works on a spawned Server/Host.");
                return;
            }

            TeleportToPvPArena();
        }

        [ContextMenu("Debug: Teleport Back To Wave Arenas")]
        private void DebugTeleportToWaveArenas()
        {
            if (!IsServer || !IsSpawned)
            {
                Debug.LogWarning("[PvPTeleportController] Teleport Back To Wave Arenas only works on a spawned Server/Host.");
                return;
            }

            TeleportBackToWaveArenas();
        }
    }
}
