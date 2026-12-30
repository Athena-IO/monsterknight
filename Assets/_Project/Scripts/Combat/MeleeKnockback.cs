using System.Collections;
using Fusion;
using MonsterKnight.Core;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Applies wall-safe XZ knockback on melee hits under Photon Fusion 2 (Shared Mode).
    /// Handles local wave targets immediately and PvP knockback directly on the victim's StateAuthority.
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

        public override void Spawned()
        {
            ResolveReferences();

            if (Object.HasInputAuthority && meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
                meleeAttack.OnHitTarget += HandleLocalHitTarget;
            }

            if (Object.HasStateAuthority && pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
                pvpCombat.OnPvPHitConfirmed += HandleConfirmedHit;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleLocalHitTarget;
            }

            if (pvpCombat != null)
            {
                pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
            }

            if (_selfKnockbackRoutine != null)
            {
                StopCoroutine(_selfKnockbackRoutine);
                _selfKnockbackRoutine = null;
            }
        }

        private void HandleLocalHitTarget(IDamageable target, Vector3 hitPoint)
        {
            if (target is not Component targetComponent) return;

            if (targetComponent.GetComponentInParent<NetworkKnightOwner>() != null)
            {
                return;
            }

            Transform targetEntity = targetComponent.transform;
            if (targetEntity == null || targetEntity == transform) return;

            bool isHeavy = meleeAttack != null && meleeAttack.LastSwingWasHeavy;
            float requestedDistance = isHeavy ? heavyKnockbackDistance : normalKnockbackDistance;
            Vector3 flatDir = ComputeFlatDirection(transform.position, targetEntity.position, transform.forward);

            float safeDistance = ComputeSafeDistance(targetEntity, flatDir, requestedDistance);
            RecordSnapshot(safeDistance, isHeavy);

            if (safeDistance <= 0.01f) return;

            StartCoroutine(PushTransformRoutine(targetEntity, flatDir, safeDistance, knockbackDuration));
        }

        private void HandleConfirmedHit(ulong attackerClientId, ulong victimClientId, float damage, Vector3 hitPoint)
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            Vector3 fromPos = hitPoint;
            Vector3 fallbackForward = -transform.forward;
            if (NetworkKnightOwner.TryGetByPlayerId(attackerClientId, out NetworkKnightOwner attacker) && attacker != null)
            {
                fromPos = attacker.transform.position;
                fallbackForward = attacker.transform.forward;
            }

            bool isHeavy = damage >= 25f;
            float distance = isHeavy ? heavyKnockbackDistance : normalKnockbackDistance;
            Vector3 flatDir = ComputeFlatDirection(fromPos, transform.position, fallbackForward);

            RecordSnapshot(distance, isHeavy);
            ApplyOwnKnockback(flatDir, distance);
        }

        private void ApplyOwnKnockback(Vector3 flatDirection, float distance)
        {
            if (!Object.HasStateAuthority || distance <= 0.01f)
            {
                return;
            }

            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f) return;

            flatDirection.Normalize();
            float safeDistance = ComputeSafeDistance(transform, flatDirection, distance);
            if (safeDistance <= 0.01f) return;

            if (_selfKnockbackRoutine != null)
            {
                StopCoroutine(_selfKnockbackRoutine);
            }

            _selfKnockbackRoutine = StartCoroutine(PushTransformRoutine(transform, flatDirection, safeDistance, knockbackDuration));
        }

        private float ComputeSafeDistance(Transform targetRoot, Vector3 flatDir, float maxDistance)
        {
            if (maxDistance <= 0f) return 0f;

            Vector3 rayOrigin = targetRoot.position + Vector3.up * 0.5f;
            float castLength = maxDistance + wallClearance;
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, flatDir, castLength, wallLayers, QueryTriggerInteraction.Ignore);

            float closestWallDistance = castLength;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;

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
            if (target == null) yield break;

            CharacterController controller = target.GetComponent<CharacterController>();
            float safeDuration = Mathf.Max(0.02f, duration);
            float elapsed = 0f;
            float applied = 0f;

            while (elapsed < safeDuration)
            {
                if (target == null) yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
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
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (pvpCombat == null) pvpCombat = GetComponent<NetworkPvPCombat>();
        }
    }
}
