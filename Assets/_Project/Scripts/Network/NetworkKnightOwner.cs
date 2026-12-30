using System;
using System.Collections.Generic;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Separates local player controls/camera from remote opponent visuals under Photon Fusion 2 (Shared Mode).
    /// Places Player 1 into Arena_A and Player 2 into Arena_B on network spawn, and provides
    /// static lookup helpers (LocalKnight, ActiveKnights, TryGetByPlayerId).
    /// </summary>
    public class NetworkKnightOwner : NetworkBehaviour
    {
        public const ulong InvalidPlayerId = ulong.MaxValue;

        private static readonly List<NetworkKnightOwner> _activeKnights = new List<NetworkKnightOwner>();

        public static IReadOnlyList<NetworkKnightOwner> ActiveKnights => _activeKnights;
        public static NetworkKnightOwner LocalKnight { get; private set; }
        public static event Action<NetworkKnightOwner> OnAnyKnightSpawned;
        public static event Action<NetworkKnightOwner> OnAnyKnightDespawned;

        [Header("Local-Only Components")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioListener audioListener;
        [SerializeField] private FirstPersonLook firstPersonLook;
        [SerializeField] private FirstPersonMotor firstPersonMotor;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry playerBlockParry;
        [SerializeField] private SwordSwingFeedback swordSwingFeedback;
        [SerializeField] private CursorController cursorController;
        [SerializeField] private SecondWindRespawn secondWindRespawn;

        [Header("Remote-Only Visuals")]
        [Tooltip("Hidden for the local owner so the camera does not sit inside its own capsule.")]
        [SerializeField] private GameObject bodyVisual;
        [Tooltip("When TRUE, keeps BodyVisual active for the owner so arms, SwordPivot, and ShieldPivot stay visible in first person.")]
        [SerializeField] private bool keepArmsAndWeaponsVisibleForOwner = true;

        [Header("Spawn Lookup (Scene Paths)")]
        [SerializeField] private string player1SpawnPath = "Arena_A/SpawnPoint_P1";
        [SerializeField] private string player2SpawnPath = "Arena_B/SpawnPoint_P2";
        [SerializeField] private Vector3 player1FallbackPosition = new Vector3(-40f, 1f, 0f);
        [SerializeField] private Vector3 player2FallbackPosition = new Vector3(40f, 1f, 0f);

        [Networked] public NetworkBool IsFirstPlayer { get; set; }

        private bool? _pendingFirstPlayerFlag;

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsOwner => Object != null && Object.IsValid && (Object.HasInputAuthority || Object.HasStateAuthority);
        public ulong OwnerClientId =>
            Object != null && Object.InputAuthority.IsValid
                ? (ulong)Object.InputAuthority.PlayerId
                : (Object != null && Object.StateAuthority.IsValid ? (ulong)Object.StateAuthority.PlayerId : InvalidPlayerId);

        public static bool TryGetByPlayerId(ulong playerId, out NetworkKnightOwner knight)
        {
            for (int i = 0; i < _activeKnights.Count; i++)
            {
                NetworkKnightOwner candidate = _activeKnights[i];
                if (candidate != null && candidate.IsSpawned && candidate.OwnerClientId == playerId)
                {
                    knight = candidate;
                    return true;
                }
            }

            knight = null;
            return false;
        }

        public void PreAssignFirstPlayer(bool isFirst)
        {
            _pendingFirstPlayerFlag = isFirst;
        }

        private void Awake()
        {
            AutoResolveReferences();
        }

        public override void Spawned()
        {
            AutoResolveReferences();

            if (!_activeKnights.Contains(this))
            {
                _activeKnights.Add(this);
            }

            if (Object.HasStateAuthority && _pendingFirstPlayerFlag.HasValue)
            {
                IsFirstPlayer = _pendingFirstPlayerFlag.Value;
                _pendingFirstPlayerFlag = null;
            }
            else if (Object.HasStateAuthority && Runner != null)
            {
                IsFirstPlayer = Runner.IsSharedModeMasterClient;
            }

            bool isLocal = IsOwner;
            if (isLocal)
            {
                LocalKnight = this;
                if (Runner != null && Object.InputAuthority.IsValid)
                {
                    Runner.SetPlayerObject(Object.InputAuthority, Object);
                }
            }

            ApplyOwnershipState(isLocal);

            if (isLocal)
            {
                MoveToAssignedArena();
            }

            OnAnyKnightSpawned?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _activeKnights.Remove(this);
            if (LocalKnight == this)
            {
                LocalKnight = null;
            }

            OnAnyKnightDespawned?.Invoke(this);
        }

        private void AutoResolveReferences()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>(true);
            if (audioListener == null) audioListener = GetComponentInChildren<AudioListener>(true);
            if (firstPersonLook == null) firstPersonLook = GetComponent<FirstPersonLook>();
            if (firstPersonMotor == null) firstPersonMotor = GetComponent<FirstPersonMotor>();
            if (playerDash == null) playerDash = GetComponent<PlayerDash>();
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (playerBlockParry == null) playerBlockParry = GetComponent<PlayerBlockParry>();
            if (swordSwingFeedback == null) swordSwingFeedback = GetComponent<SwordSwingFeedback>();
            if (cursorController == null) cursorController = GetComponent<CursorController>();
            if (secondWindRespawn == null) secondWindRespawn = GetComponent<SecondWindRespawn>();
        }

        private void ApplyOwnershipState(bool isLocalOwner)
        {
            if (playerCamera != null)
            {
                playerCamera.enabled = isLocalOwner;
                playerCamera.gameObject.SetActive(isLocalOwner);
            }

            if (audioListener != null) audioListener.enabled = isLocalOwner;
            if (firstPersonLook != null) firstPersonLook.enabled = isLocalOwner;
            if (firstPersonMotor != null) firstPersonMotor.enabled = isLocalOwner;
            if (playerDash != null) playerDash.enabled = isLocalOwner;
            if (meleeAttack != null) meleeAttack.enabled = isLocalOwner;
            if (playerBlockParry != null) playerBlockParry.enabled = isLocalOwner;
            if (swordSwingFeedback != null) swordSwingFeedback.enabled = isLocalOwner;
            if (cursorController != null) cursorController.enabled = isLocalOwner;
            if (secondWindRespawn != null) secondWindRespawn.enabled = isLocalOwner;

            if (bodyVisual != null)
            {
                if (isLocalOwner && keepArmsAndWeaponsVisibleForOwner)
                {
                    bodyVisual.SetActive(true);
                    SetOwnerTorsoVisibility(bodyVisual, visible: false);
                }
                else
                {
                    bodyVisual.SetActive(!isLocalOwner);
                    if (!isLocalOwner)
                    {
                        SetOwnerTorsoVisibility(bodyVisual, visible: true);
                    }
                }
            }
        }

        private static void SetOwnerTorsoVisibility(GameObject bodyRoot, bool visible)
        {
            Renderer[] renderers = bodyRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n == "TorsoCapsule" || n == "HeadVisor" || n == "VisorCrest" || n == "TeamRing")
                {
                    r.enabled = visible;
                }
                else
                {
                    r.enabled = true;
                }
            }
        }

        private void MoveToAssignedArena()
        {
            bool isHostPlayer = IsFirstPlayer;
            string spawnPath = isHostPlayer ? player1SpawnPath : player2SpawnPath;
            Vector3 fallbackPos = isHostPlayer ? player1FallbackPosition : player2FallbackPosition;

            GameObject spawnObj = GameObject.Find(spawnPath);
            Vector3 targetPos = spawnObj != null ? spawnObj.transform.position : fallbackPos;
            Quaternion targetRot = spawnObj != null ? spawnObj.transform.rotation : Quaternion.identity;

            if (secondWindRespawn != null && spawnObj != null)
            {
                secondWindRespawn.SetSpawnPoint(spawnObj.transform);
            }

            if (firstPersonMotor != null)
            {
                firstPersonMotor.Teleport(targetPos, targetRot);
            }
            else
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
            }

            if (firstPersonLook != null)
            {
                firstPersonLook.ResetPitch();
            }
        }
    }
}
