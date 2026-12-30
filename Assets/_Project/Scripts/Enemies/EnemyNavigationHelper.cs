using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Shared ground/stair/drop navigation helper for EnemyChaseAI and EnemyRangedAI:
    /// - Uses ArenaNavigationGraph (A* over stairs up + 1-way ledge drops down).
    /// - Uses direct line pursuit when on the same elevation with clear torso sightline.
    /// - Avoids ankle/step-riser CapsuleCast freezes and applies smooth gravity on ledge drops.
    /// </summary>
    public sealed class EnemyNavigationHelper
    {
        private const float MaxStepHeight = 0.85f;
        private const float MinWalkableNormalY = 0.45f;
        private const float GravityAccel = 24f;

        private readonly RaycastHit[] _castHits = new RaycastHit[16];
        private float _repathTimer;
        private Vector3 _lastRepathTargetPos;
        private Vector3 _cachedWaypoint;
        private bool _hasCachedWaypoint;
        private bool _nextWaypointIsDrop;
        private float _verticalVelocity;
        private Vector3 _lastSelfPos;
        private float _stuckTimer;

        public void Reset()
        {
            _repathTimer = 0f;
            _hasCachedWaypoint = false;
            _nextWaypointIsDrop = false;
            _verticalVelocity = 0f;
            _stuckTimer = 0f;
        }

        /// <summary>
        /// Computes normalized XZ steering direction toward <paramref name="target"/>.
        /// Resolves true walkable ground height beneath both entities (independent of prefab pivot offsets),
        /// routes to stairs when target is higher, to nearest open ledge when target is lower,
        /// or sweeps cleanly around platforms when blocked on the same elevation.
        /// </summary>
        public Vector3 ComputeMoveDirection(Transform selfTransform, Transform target, LayerMask obstacleMask, float repathInterval = 0.18f)
        {
            if (selfTransform == null || target == null)
            {
                return Vector3.zero;
            }

            Vector3 selfGround = SampleGroundPoint(selfTransform, obstacleMask, selfTransform, target);
            Vector3 targetGround = SampleGroundPoint(target, obstacleMask, selfTransform, target);
            Vector3 selfPos = selfTransform.position;

            Vector3 directFlat = targetGround - selfGround;
            directFlat.y = 0f;

            // If truly on the same elevation (feet vs feet) AND wide capsule corridor is unobstructed, steer straight.
            float vertDiff = Mathf.Abs(targetGround.y - selfGround.y);
            if (vertDiff <= 0.55f && directFlat.sqrMagnitude > 0.0004f)
            {
                if (HasClearCorridor(selfGround, targetGround, 0.45f, obstacleMask, selfTransform, target))
                {
                    _hasCachedWaypoint = false;
                    _nextWaypointIsDrop = false;
                    _stuckTimer = 0f;
                    return directFlat.normalized;
                }
            }

            // Force early repath if the NPC barely moved for ~0.25s while navigating around a platform.
            if ((selfPos - _lastSelfPos).sqrMagnitude < 0.0001f)
            {
                _stuckTimer += Time.deltaTime;
            }
            else
            {
                _stuckTimer = 0f;
            }
            _lastSelfPos = selfPos;

            _repathTimer -= Time.deltaTime;
            bool targetMovedFar = (targetGround - _lastRepathTargetPos).sqrMagnitude > 0.5f;
            if (_repathTimer <= 0f || targetMovedFar || !_hasCachedWaypoint || _stuckTimer > 0.25f)
            {
                _repathTimer = Mathf.Max(0.08f, repathInterval);
                _stuckTimer = 0f;
                _lastRepathTargetPos = targetGround;
                ArenaNavigationGraph graph = ArenaNavigationGraph.GetOrBuildForPosition(selfGround, obstacleMask);
                _hasCachedWaypoint = graph.TryFindNextWaypoint(selfGround, targetGround, out _cachedWaypoint, out _nextWaypointIsDrop);
            }

            if (_hasCachedWaypoint)
            {
                Vector3 toWp = _cachedWaypoint - selfPos;
                toWp.y = 0f;
                if (toWp.sqrMagnitude > 0.0004f)
                {
                    return toWp.normalized;
                }

                // Reached current waypoint cleanly; pick the next hop on the very next frame.
                _repathTimer = 0f;
                _hasCachedWaypoint = false;
            }

            return (vertDiff <= 0.55f && directFlat.sqrMagnitude > 0.0004f) ? directFlat.normalized : Vector3.zero;
        }

        /// <summary>
        /// Moves <paramref name="startPos"/> horizontally with high-clearance wall casting (ignoring stair risers)
        /// and gentle depenetration so enemies never freeze on overlapping mesh edges.
        /// </summary>
        public Vector3 MoveWithObstacles(
            Transform selfTransform,
            Transform target,
            CapsuleCollider capsule,
            Vector3 startPos,
            Vector3 desiredDelta,
            LayerMask obstacleMask,
            LayerMask groundMask,
            float wallSkinWidth,
            float defaultRadius,
            float defaultHeight)
        {
            desiredDelta.y = 0f;
            float dist = desiredDelta.magnitude;
            if (dist < 0.0001f)
            {
                return startPos;
            }

            Vector3 dir = desiredDelta / dist;
            bool climbingOrDropping = _hasCachedWaypoint && (_cachedWaypoint.y > startPos.y + 0.15f || _nextWaypointIsDrop);

            // Raise bottom check above stair risers while climbing/descending stairs so steps never block movement.
            float ankleClearance = climbingOrDropping ? 0.90f : 0.72f;

            if (!TryCastWall(selfTransform, target, capsule, startPos, dir, dist, obstacleMask, wallSkinWidth, defaultRadius, defaultHeight, ankleClearance, out RaycastHit firstHit))
            {
                return startPos + desiredDelta;
            }

            // Never freeze on initial wall overlap: separate cleanly past wallSkinWidth and slide along wall.
            if (firstHit.distance <= wallSkinWidth)
            {
                Vector3 pushNormal = firstHit.normal;
                pushNormal.y = 0f;
                if (pushNormal.sqrMagnitude > 0.0001f)
                {
                    float pushOut = Mathf.Max(0.025f, wallSkinWidth - firstHit.distance + 0.02f);
                    startPos += pushNormal.normalized * pushOut;
                }
            }

            float safeDist = Mathf.Max(0f, firstHit.distance - wallSkinWidth);
            Vector3 posAfterFirst = startPos + dir * safeDist;
            float remaining = dist - safeDist;

            Vector3 wallNormal = firstHit.normal;
            wallNormal.y = 0f;
            if (remaining <= 0.0001f || wallNormal.sqrMagnitude < 0.0001f)
            {
                return posAfterFirst;
            }

            wallNormal.Normalize();
            Vector3 slideDelta = Vector3.ProjectOnPlane(dir * remaining, wallNormal);
            slideDelta.y = 0f;
            float slideDist = slideDelta.magnitude;

            // If steering hits almost dead-on into a platform wall, glide tangentially toward the waypoint/target corner.
            if (slideDist < remaining * 0.25f)
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, wallNormal).normalized;
                Vector3 goal = _hasCachedWaypoint ? _cachedWaypoint : (target != null ? target.position : posAfterFirst + dir);
                Vector3 toGoal = goal - posAfterFirst;
                toGoal.y = 0f;
                if (Vector3.Dot(tangent, toGoal) < 0f)
                {
                    tangent = -tangent;
                }

                slideDelta = tangent * (remaining * 0.85f);
                slideDist = slideDelta.magnitude;
            }

            if (slideDist < 0.0001f)
            {
                return posAfterFirst;
            }

            Vector3 slideDir = slideDelta / slideDist;
            if (!TryCastWall(selfTransform, target, capsule, posAfterFirst, slideDir, slideDist, obstacleMask, wallSkinWidth, defaultRadius, defaultHeight, ankleClearance, out RaycastHit slideHit))
            {
                return posAfterFirst + slideDelta;
            }

            float safeSlide = Mathf.Max(0f, slideHit.distance - wallSkinWidth);
            return posAfterFirst + slideDir * safeSlide;
        }

        /// <summary>
        /// Aligns <paramref name="position"/> vertically to walkable ground below step headroom,
        /// falling smoothly with gravity when dropping off a platform ledge.
        /// </summary>
        public void AlignToGround(Transform selfTransform, Transform target, ref Vector3 position, LayerMask groundMask)
        {
            float castTopY = position.y + MaxStepHeight + 0.35f;
            Vector3 rayOrigin = new Vector3(position.x, castTopY, position.z);
            int hitCount = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, _castHits, 14.0f, groundMask, QueryTriggerInteraction.Ignore);

            bool found = false;
            float bestY = float.MinValue;
            float maxAllowedY = position.y + MaxStepHeight + 0.15f;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.normal.y < MinWalkableNormalY || hit.point.y > maxAllowedY) continue;
                if (IsIgnoredEntityCollider(hit.collider, selfTransform, target)) continue;

                if (!found || hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    found = true;
                }
            }

            if (!found)
            {
                return;
            }

            // Smooth gravity when dropping down off a raised platform edge (> 0.55m drop).
            if (position.y - bestY > 0.55f)
            {
                _verticalVelocity -= GravityAccel * Time.deltaTime;
                position.y += _verticalVelocity * Time.deltaTime;
                if (position.y <= bestY)
                {
                    position.y = bestY;
                    _verticalVelocity = 0f;
                }
            }
            else
            {
                position.y = bestY;
                _verticalVelocity = 0f;
            }
        }

        private bool TryCastWall(
            Transform selfTransform,
            Transform target,
            CapsuleCollider capsule,
            Vector3 origin,
            Vector3 direction,
            float distance,
            LayerMask obstacleMask,
            float wallSkinWidth,
            float defaultRadius,
            float defaultHeight,
            float ankleClearance,
            out RaycastHit closestWallHit)
        {
            float scaleXZ = Mathf.Max(selfTransform.lossyScale.x, selfTransform.lossyScale.z);
            float radius = capsule != null ? Mathf.Clamp(capsule.radius * scaleXZ * 0.78f, 0.22f, 0.42f) : defaultRadius * 0.8f;
            float height = capsule != null ? Mathf.Max(radius * 2f + 0.2f, capsule.height * selfTransform.lossyScale.y) : defaultHeight;
            float bottomY = origin.y + radius + ankleClearance;
            float topY = Mathf.Max(bottomY + 0.05f, origin.y + height - radius);

            Vector3 p1 = new Vector3(origin.x, bottomY, origin.z);
            Vector3 p2 = new Vector3(origin.x, topY, origin.z);

            int hitCount = Physics.CapsuleCastNonAlloc(
                p1,
                p2,
                radius,
                direction,
                _castHits,
                distance + wallSkinWidth,
                obstacleMask,
                QueryTriggerInteraction.Ignore);

            bool found = false;
            float bestDist = float.MaxValue;
            closestWallHit = default;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (Mathf.Abs(hit.normal.y) > 0.48f) continue;
                if (IsIgnoredEntityCollider(hit.collider, selfTransform, target)) continue;

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    closestWallHit = hit;
                    found = true;
                }
            }

            return found;
        }

        private Vector3 SampleGroundPoint(Transform entity, LayerMask mask, Transform selfTransform, Transform target)
        {
            Vector3 pos = entity.position;
            float estimatedFeetY = EstimateFeetY(entity, pos);
            float rayStartY = estimatedFeetY + 0.55f;
            float maxAllowedY = estimatedFeetY + 0.45f;

            if (TryRaycastWalkableDown(pos.x, rayStartY, pos.z, maxAllowedY, 18f, mask, selfTransform, target, out float centerY))
            {
                if (Mathf.Abs(centerY - estimatedFeetY) <= 0.65f)
                {
                    return new Vector3(pos.x, centerY, pos.z);
                }

                // If entity's center hangs slightly over a platform ledge while feet still rest on top, probe tiny rim offsets.
                float rimOffset = 0.28f;
                for (int i = 0; i < 4; i++)
                {
                    float ox = i == 0 ? rimOffset : (i == 1 ? -rimOffset : 0f);
                    float oz = i == 2 ? rimOffset : (i == 3 ? -rimOffset : 0f);
                    if (TryRaycastWalkableDown(pos.x + ox, rayStartY, pos.z + oz, maxAllowedY, 1.15f, mask, selfTransform, target, out float rimY) &&
                        Mathf.Abs(rimY - estimatedFeetY) <= 0.45f)
                    {
                        return new Vector3(pos.x, rimY, pos.z);
                    }
                }

                return new Vector3(pos.x, centerY, pos.z);
            }

            return new Vector3(pos.x, estimatedFeetY, pos.z);
        }

        private bool TryRaycastWalkableDown(
            float x,
            float startY,
            float z,
            float maxAllowedY,
            float maxDistance,
            LayerMask mask,
            Transform selfTransform,
            Transform target,
            out float groundY)
        {
            int hitCount = Physics.RaycastNonAlloc(new Vector3(x, startY, z), Vector3.down, _castHits, maxDistance, mask, QueryTriggerInteraction.Ignore);
            bool found = false;
            groundY = float.MinValue;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.normal.y < MinWalkableNormalY || hit.point.y > maxAllowedY) continue;
                if (IsIgnoredEntityCollider(hit.collider, selfTransform, target)) continue;

                if (!found || hit.point.y > groundY)
                {
                    groundY = hit.point.y;
                    found = true;
                }
            }

            return found;
        }

        private static float EstimateFeetY(Transform entity, Vector3 worldPos)
        {
            if (entity.TryGetComponent<CharacterController>(out CharacterController cc))
            {
                return worldPos.y + (cc.center.y - cc.height * 0.5f) * entity.lossyScale.y;
            }

            if (entity.TryGetComponent<CapsuleCollider>(out CapsuleCollider cap))
            {
                return worldPos.y + (cap.center.y - cap.height * 0.5f) * entity.lossyScale.y;
            }

            return worldPos.y;
        }

        private bool HasClearCorridor(Vector3 startGround, Vector3 endGround, float radius, LayerMask mask, Transform selfTransform, Transform target)
        {
            float checkY = Mathf.Max(startGround.y, endGround.y) + 0.92f;
            Vector3 p1 = new Vector3(startGround.x, checkY, startGround.z);
            Vector3 p2 = new Vector3(endGround.x, checkY, endGround.z);
            Vector3 delta = p2 - p1;
            float dist = delta.magnitude;
            if (dist < 0.001f) return true;

            Vector3 dir = delta / dist;
            int hits = Physics.SphereCastNonAlloc(p1, radius, dir, _castHits, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (Mathf.Abs(hit.normal.y) > 0.65f) continue;
                if (IsIgnoredEntityCollider(hit.collider, selfTransform, target)) continue;
                if (hit.distance <= 0.001f && Vector3.Dot(dir, hit.normal) > -0.15f) continue;
                return false;
            }
            return true;
        }

        private static bool IsIgnoredEntityCollider(Collider col, Transform selfTransform, Transform target)
        {
            if (col == null) return true;
            if (col is CharacterController) return true;
            Transform hitRoot = col.transform.root;
            if (hitRoot == selfTransform.root || (target != null && hitRoot == target.root))
            {
                return true;
            }

            return col.GetComponentInParent<EnemyUnit>() != null || col.GetComponentInParent<HorsemanMount>() != null;
        }
    }
}
