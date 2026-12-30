using System.Collections;
using MonsterKnight.Core;
using MonsterKnight.Network;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Applies wall-safe XZ knockback on melee hits (normal ~0.9m, Heavy combo finisher ~1.8m).
    /// Handles local wave targets (NPCs, TrainingDummy, Cube) immediately and online PvP victims
    /// through a server-confirmed RPC on the victim's owning client (compatible with Owner NetworkTransform).
    /// </summary>
    public class MeleeKnockback : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private NetworkPvPCombat pvpCombat;

        [Header("Knockback Tuning")]
        [Min(0f)]
        [SerializeField] private float normalKnockbackDistance = 0.9f;
        [Min(0f)]
        [SerializeField] private float heavyKnockbackDistance = 1.8f;
        [Min(0.02f)]
        [SerializeField] private float knockbackDuration = 0.12f;

        [Header("Wall Safety")]
        [Tooltip("Wall layer mask (default Layer 0: Default) to prevent knocking targets outside the arena.")]
        [SerializeField] private LayerMask wallLayers = 1;
        [Min(0.1f)]
        [SerializeField] private float wallClearance = 0.6f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private float lastKnockbackDistanceView;
        [SerializeField] private bool lastWasHeavyView;

        private Coroutine _selfKnockbackRoutine;

        private void Awake()
        {
            ResolveReferences();
        }

        public override void OnNetworkSpawn()
        {
            ResolveReferences();

            if (IsOwner && meleeAttack != null)
            {
                meleeAttack.OnHitTarget += HandleLocalHitTarget;
            }

            if (IsServer && pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed += HandleServerPvPHitConfirmed;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleServerPvPHitConfirmed;
            }

            if (_selfKnockbackRoutine != null)
            {
                StopCoroutine(_selfKnockbackRoutine);
                _selfKnockbackRoutine = null;
            }
        }

        private void HandleLocalHitTarget(IDamageable target, Vector3 hitPoint)
        {
            if (target is not Component targetComponent)
            {
                return;
            }

            // Networked knights receive server-confirmed knockback via OnPvPHitConfirmed instead.
            if (targetComponent.GetComponentInParent<NetworkKnightOwner>() != null)
            {
                return;
            }

            Transform targetEntity = targetComponent.transform;
            if (targetEntity == null || targetEntity == transform)
            {
                return;
            }

            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            float requestedDistance = isHeavy ? heavyKnockbackDistance : normalKnockbackDistance;
            Vector3 flatDir = ComputeFlatDirection(transform.position, targetEntity.position, transform.forward);

            float safeDistance = ComputeSafeDistance(targetEntity, flatDir, requestedDistance);
            RecordSnapshot(safeDistance, isHeavy);

            if (safeDistance <= 0.01f)
            {
                return;
            }

            StartCoroutine(PushTransformRoutine(targetEntity, flatDir, safeDistance, knockbackDuration));
        }

        private void HandleServerPvPHitConfirmed(ulong attackerClientId, ulong victimClientId, float damage, Vector3 hitPoint)
        {
            if (!IsServer || NetworkManager == null)
            {
                return;
            }

            if (!NetworkManager.ConnectedClients.TryGetValue(victimClientId, out NetworkClient victimClient) ||
                victimClient.PlayerObject == null)
            {
                return;
            }

            if (!victimClient.PlayerObject.TryGetComponent(out MeleeKnockback victimKnockback))
            {
                return;
            }

            bool isHeavy = pvpCombat != null ? pvpCombat.LastServerHitWasHeavy : (meleeAttack != null && meleeAttack.LastSwingWasHeavy);
            float distance = isHeavy ? heavyKnockbackDistance : normalKnockbackDistance;
            Vector3 flatDir = ComputeFlatDirection(transform.position, victimClient.PlayerObject.transform.position, transform.forward);

            RecordSnapshot(distance, isHeavy);
            victimKnockback.ApplyKnockbackRpc(flatDir, distance);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ApplyKnockbackRpc(Vector3 flatDirection, float distance)
        {
            if (!IsOwner || distance <= 0.01f)
            {
                return;
            }

            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            flatDirection.Normalize();
            float safeDistance = ComputeSafeDistance(transform, flatDirection, distance);
            if (safeDistance <= 0.01f)
            {
                return;
            }

            if (_selfKnockbackRoutine != null)
            {
                StopCoroutine(_selfKnockbackRoutine);
            }

            _selfKnockbackRoutine = StartCoroutine(PushTransformRoutine(transform, flatDirection, safeDistance, knockbackDuration));
        }

        private float ComputeSafeDistance(Transform targetRoot, Vector3 flatDir, float maxDistance)
        {
            if (maxDistance <= 0f)
            {
                return 0f;
            }

            Vector3 rayOrigin = targetRoot.position + Vector3.up * 0.5f;
            float castLength = maxDistance + wallClearance;
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, flatDir, castLength, wallLayers, QueryTriggerInteraction.Ignore);

            float closestWallDistance = castLength;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null)
                {
                    continue;
                }

                Transform hitTransform = col.transform;
                if (hitTransform == targetRoot || hitTransform.IsChildOf(targetRoot) ||
                    hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    continue;
                }

                if (hits[i].distance < closestWallDistance)
                {
                    closestWallDistance = hits[i].distance;
                }
            }

            return Mathf.Clamp(closestWallDistance - wallClearance, 0f, maxDistance);
        }

        private IEnumerator PushTransformRoutine(Transform target, Vector3 flatDir, float distance, float duration)
        {
            if (target == null)
            {
                yield break;
            }

            CharacterController controller = target.GetComponent<CharacterController>();
            float safeDuration = Mathf.Max(0.02f, duration);
            float elapsed = 0f;
            float applied = 0f;

            while (elapsed < safeDuration)
            {
                if (target == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                // Ease-out quadratic so knockback starts punchy and settles smoothly.
                float eased = 1f - (1f - t) * (1f - t);
                float desired = distance * eased;
                float deltaMove = desired - applied;
                applied = desired;

                Vector3 motion = flatDir * deltaMove;
                if (controller != null && controller.enabled)
                {
                    controller.Move(motion);
                }
                else
                {
                    target.position += motion;
                }

                yield return null;
            }

            if (target == transform)
            {
                _selfKnockbackRoutine = null;
            }
        }

        private static Vector3 ComputeFlatDirection(Vector3 fromPos, Vector3 toPos, Vector3 fallbackForward)
        {
            Vector3 dir = toPos - fromPos;
            dir.y = 0f;

            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = fallbackForward;
                dir.y = 0f;
            }

            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
        }

        private void RecordSnapshot(float distance, bool isHeavy)
        {
            lastKnockbackDistanceView = distance;
            lastWasHeavyView = isHeavy;
        }

        private void ResolveReferences()
        {
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<MeleeAttack>();
            }

            if (pvpCombat == null)
            {
                pvpCombat = GetComponent<NetworkPvPCombat>();
            }
        }
    }
}
