using MonsterKnight.Combat;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Separates local player controls/camera from remote opponent visuals under NGO.
    /// Places host/owner 0 into Arena_A and client into Arena_B on network spawn.
    /// </summary>
    public class NetworkKnightOwner : NetworkBehaviour
    {
        [Header("Local-Only Components")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioListener audioListener;
        [SerializeField] private FirstPersonLook firstPersonLook;
        [SerializeField] private FirstPersonMotor firstPersonMotor;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerBlockParry playerBlockParry;
        [SerializeField] private PlayerSwordSkills playerSwordSkills;
        [SerializeField] private SwordSwingFeedback swordSwingFeedback;
        [SerializeField] private SwordTrailAndGlow swordTrailAndGlow;
        [SerializeField] private ShieldGuardVisual shieldGuardVisual;
        [SerializeField] private ImpactCameraJuice impactCameraJuice;
        [SerializeField] private FootstepSfx footstepSfx;
        [SerializeField] private SecondWindVfxAudio secondWindVfxAudio;
        [SerializeField] private CursorController cursorController;
        [SerializeField] private SecondWindRespawn secondWindRespawn;

        [Header("Remote-Only Visuals")]
        [Tooltip("Hidden for the local owner so the camera does not sit inside its own capsule.")]
        [SerializeField] private GameObject bodyVisual;
        [Tooltip("When TRUE, keeps BodyVisual active for the owner so arms, SwordPivot, and ShieldPivot mounted in Left/RightHandSocket stay visible in first person — hides only torso/visor/ring!")]
        [SerializeField] private bool keepArmsAndWeaponsVisibleForOwner = true;

        [Header("Spawn Lookup (Scene Paths)")]
        [SerializeField] private string player1SpawnPath = "Arena_A/SpawnPoint_P1";
        [SerializeField] private string player2SpawnPath = "Arena_B/SpawnPoint_P2";
        [SerializeField] private Vector3 player1FallbackPosition = new Vector3(-40f, 1f, 0f);
        [SerializeField] private Vector3 player2FallbackPosition = new Vector3(40f, 1f, 0f);

        private void Awake()
        {
            AutoResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            AutoResolveReferences();
            ApplyOwnershipState(IsOwner);

            if (IsOwner)
            {
                MoveToAssignedArena();
            }
        }

        private void AutoResolveReferences()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>(true);
            }

            if (audioListener == null)
            {
                audioListener = GetComponentInChildren<AudioListener>(true);
            }

            if (firstPersonLook == null)
            {
                firstPersonLook = GetComponent<FirstPersonLook>();
            }

            if (firstPersonMotor == null)
            {
                firstPersonMotor = GetComponent<FirstPersonMotor>();
            }

            if (playerDash == null)
            {
                playerDash = GetComponent<PlayerDash>();
            }

            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (playerBlockParry == null)
            {
                playerBlockParry = GetComponent<PlayerBlockParry>();
            }

            if (playerSwordSkills == null)
            {
                playerSwordSkills = GetComponent<PlayerSwordSkills>();
            }

            if (swordSwingFeedback == null)
            {
                swordSwingFeedback = GetComponent<SwordSwingFeedback>();
            }

            if (swordTrailAndGlow == null)
            {
                swordTrailAndGlow = GetComponent<SwordTrailAndGlow>();
            }

            if (shieldGuardVisual == null)
            {
                shieldGuardVisual = GetComponent<ShieldGuardVisual>();
            }

            if (impactCameraJuice == null)
            {
                impactCameraJuice = GetComponent<ImpactCameraJuice>();
            }

            if (footstepSfx == null)
            {
                footstepSfx = GetComponent<FootstepSfx>();
            }

            if (secondWindVfxAudio == null)
            {
                secondWindVfxAudio = GetComponent<SecondWindVfxAudio>();
            }

            if (cursorController == null)
            {
                cursorController = GetComponent<CursorController>();
            }

            if (secondWindRespawn == null)
            {
                secondWindRespawn = GetComponent<SecondWindRespawn>();
            }
        }

        private void ApplyOwnershipState(bool isLocalOwner)
        {
            if (playerCamera != null)
            {
                playerCamera.enabled = isLocalOwner;
                playerCamera.gameObject.SetActive(isLocalOwner);
            }

            if (audioListener != null)
            {
                audioListener.enabled = isLocalOwner;
            }

            if (firstPersonLook != null)
            {
                firstPersonLook.enabled = isLocalOwner;
            }

            if (isLocalOwner && TryGetComponent(out CharacterController cc))
            {
                cc.enabled = true;
            }

            if (firstPersonMotor != null)
            {
                firstPersonMotor.enabled = isLocalOwner;
            }

            if (playerDash != null)
            {
                playerDash.enabled = isLocalOwner;
            }

            if (meleeAttack != null)
            {
                meleeAttack.enabled = isLocalOwner;
            }

            if (playerBlockParry != null)
            {
                playerBlockParry.enabled = isLocalOwner;
            }

            if (playerSwordSkills != null)
            {
                playerSwordSkills.enabled = isLocalOwner;
            }

            if (swordSwingFeedback != null)
            {
                swordSwingFeedback.enabled = isLocalOwner;
            }

            if (swordTrailAndGlow != null)
            {
                swordTrailAndGlow.enabled = isLocalOwner;
            }

            if (shieldGuardVisual != null)
            {
                shieldGuardVisual.enabled = isLocalOwner;
            }

            if (impactCameraJuice != null)
            {
                impactCameraJuice.enabled = isLocalOwner;
            }

            if (footstepSfx != null)
            {
                footstepSfx.enabled = isLocalOwner;
            }

            if (secondWindVfxAudio != null)
            {
                secondWindVfxAudio.enabled = isLocalOwner;
            }

            if (cursorController != null)
            {
                cursorController.enabled = isLocalOwner;
            }

            if (secondWindRespawn != null)
            {
                secondWindRespawn.enabled = isLocalOwner;
            }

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
                // Hide only the capsule torso, visor, crest, and foot ring so the camera stays clear while BOTH arms + Sword + Shield stay visible!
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
            // OwnerClientId 0 is the host/listen-server player -> Arena_A; client -> Arena_B.
            bool isHostPlayer = OwnerClientId == NetworkManager.ServerClientId;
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
