using System.Collections.Generic;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Lightweight runtime 3D elevation graph built from Physics raycasts (works in Editor and PC Builds
    /// without NavMesh baking or mesh Read/Write flags).
    /// - Connects flat ground and stairways bi-directionally (so NPCs route to stairs to climb up to raised platforms).
    /// - Connects open platform ledges to lower ground via ONE-WAY drop edges (so NPCs drop off the nearest edge to chase down).
    /// </summary>
    public sealed class ArenaNavigationGraph
    {
        private struct NavNode
        {
            public int GridX;
            public int GridZ;
            public Vector3 Position;
            public int EdgeStart;
            public int EdgeCount;
            public bool NearWall;
        }

        private struct NavEdge
        {
            public int ToIndex;
            public float Cost;
            public bool IsDrop;
        }

        private static readonly List<ArenaNavigationGraph> CachedGraphs = new List<ArenaNavigationGraph>();

        private readonly Vector3 _center;
        private readonly float _halfExtent;
        private readonly float _cellSize;
        private readonly int _gridDim;
        private readonly LayerMask _environmentMask;

        private readonly List<NavNode> _nodes = new List<NavNode>(4096);
        private readonly List<NavEdge> _edges = new List<NavEdge>(24000);
        private readonly List<int>[] _cellNodeIndices;
        private readonly RaycastHit[] _rayHits = new RaycastHit[32];
        private readonly Collider[] _overlapCols = new Collider[16];

        // Reusable A* scratch buffers (zero GC per query)
        private float[] _gScore;
        private float[] _fScore;
        private int[] _cameFrom;
        private byte[] _state; // 0 = unvisited, 1 = open, 2 = closed
        private int[] _heap;
        private int[] _heapPos;
        private int _heapCount;
        private readonly List<int> _reconstructed = new List<int>(128);

        private ArenaNavigationGraph(Vector3 center, float halfExtent, float cellSize, LayerMask environmentMask)
        {
            _center = center;
            _halfExtent = halfExtent;
            _cellSize = cellSize;
            _environmentMask = environmentMask;
            _gridDim = Mathf.CeilToInt((halfExtent * 2f) / cellSize) + 1;
            _cellNodeIndices = new List<int>[_gridDim * _gridDim];
            BuildGraph();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticCache()
        {
            CachedGraphs.Clear();
        }

        /// <summary>
        /// Returns (or lazily builds) the ArenaNavigationGraph covering <paramref name="worldPosition"/>.
        /// </summary>
        public static ArenaNavigationGraph GetOrBuildForPosition(Vector3 worldPosition, LayerMask environmentMask)
        {
            for (int i = 0; i < CachedGraphs.Count; i++)
            {
                ArenaNavigationGraph g = CachedGraphs[i];
                if (Mathf.Abs(worldPosition.x - g._center.x) <= g._halfExtent - 4f &&
                    Mathf.Abs(worldPosition.z - g._center.z) <= g._halfExtent - 4f)
                {
                    return g;
                }
            }

            // Center around nearest arena root if present so the whole combat arena fits cleanly.
            Vector3 buildCenter = worldPosition;
            GameObject arenaA = GameObject.Find("Arena_A");
            GameObject arenaB = GameObject.Find("Arena_B");
            if (arenaA != null && PlanarSqrDist(worldPosition, arenaA.transform.position) <= 45f * 45f)
            {
                buildCenter = arenaA.transform.position;
            }
            else if (arenaB != null && PlanarSqrDist(worldPosition, arenaB.transform.position) <= 45f * 45f)
            {
                buildCenter = arenaB.transform.position;
            }

            ArenaNavigationGraph created = new ArenaNavigationGraph(buildCenter, 34f, 0.85f, environmentMask);
            CachedGraphs.Add(created);
            return created;
        }

        public static void WarmUpAt(Vector3 worldPosition)
        {
            GetOrBuildForPosition(worldPosition, ~(1 << 6));
        }

        /// <summary>
        /// Finds the next waypoint toward <paramref name="goalPos"/> using A* over stairs and 1-way drop ledges.
        /// </summary>
        public bool TryFindNextWaypoint(Vector3 startPos, Vector3 goalPos, out Vector3 nextWaypoint, out bool nextIsDrop)
        {
            nextWaypoint = goalPos;
            nextIsDrop = false;

            if (_nodes.Count == 0)
            {
                return false;
            }

            int startIdx = FindNearestNodeIndex(startPos);
            int goalIdx = FindNearestNodeIndex(goalPos);
            if (startIdx < 0 || goalIdx < 0)
            {
                return false;
            }

            if (startIdx == goalIdx)
            {
                nextWaypoint = _nodes[goalIdx].Position;
                return true;
            }

            if (!RunAStar(startIdx, goalIdx))
            {
                return false;
            }

            // _reconstructed contains path from goalIdx back to startIdx.
            if (_reconstructed.Count < 2)
            {
                nextWaypoint = _nodes[goalIdx].Position;
                return true;
            }

            // Pick the next node after startIdx (or skip if we are already close on the same level).
            int nextListPos = _reconstructed.Count - 2;
            int prevNodeIdx = _reconstructed[nextListPos + 1];
            int chosenNodeIdx = _reconstructed[nextListPos];

            if (nextListPos > 0)
            {
                Vector3 candidate = _nodes[chosenNodeIdx].Position;
                float flatSq = PlanarSqrDist(startPos, candidate);
                if (flatSq <= 0.64f && Mathf.Abs(startPos.y - candidate.y) <= 0.7f)
                {
                    nextListPos--;
                    prevNodeIdx = _reconstructed[nextListPos + 1];
                    chosenNodeIdx = _reconstructed[nextListPos];
                }
            }

            // String-pull forward on flat ground segments (max 5 hops) so NPCs sweep smoothly around platform corners
            // instead of hugging grid cells right against walls.
            Vector3 startNodePos = _nodes[prevNodeIdx].Position;
            bool firstIsDrop = _nodes[chosenNodeIdx].Position.y < startNodePos.y - 0.9f;
            if (!firstIsDrop && Mathf.Abs(_nodes[chosenNodeIdx].Position.y - startNodePos.y) <= 0.45f)
            {
                int maxHop = Mathf.Max(0, nextListPos - 4);
                for (int k = nextListPos - 1; k >= maxHop; k--)
                {
                    int hopIdx = _reconstructed[k];
                    Vector3 hopPos = _nodes[hopIdx].Position;
                    if (Mathf.Abs(hopPos.y - startNodePos.y) > 0.45f)
                    {
                        break;
                    }

                    if (_nodes[hopIdx].NearWall)
                    {
                        continue;
                    }

                    if (HasSphereCorridor(startPos, hopPos, 0.34f))
                    {
                        chosenNodeIdx = hopIdx;
                        nextListPos = k;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            prevNodeIdx = _reconstructed[nextListPos + 1];
            nextWaypoint = _nodes[chosenNodeIdx].Position;
            nextIsDrop = nextWaypoint.y < _nodes[prevNodeIdx].Position.y - 0.9f;
            return true;
        }

        private void BuildGraph()
        {
            float startX = _center.x - _halfExtent;
            float startZ = _center.z - _halfExtent;
            float castTopY = _center.y + 18f;

            for (int gx = 0; gx < _gridDim; gx++)
            {
                float wx = startX + gx * _cellSize;
                for (int gz = 0; gz < _gridDim; gz++)
                {
                    float wz = startZ + gz * _cellSize;
                    int cellIdx = gx * _gridDim + gz;

                    int hitCount = Physics.RaycastNonAlloc(
                        new Vector3(wx, castTopY, wz),
                        Vector3.down,
                        _rayHits,
                        30f,
                        _environmentMask,
                        QueryTriggerInteraction.Ignore);

                    if (hitCount <= 0)
                    {
                        continue;
                    }

                    // Sort hits top-to-bottom so upper platforms come before ground floor.
                    for (int i = 0; i < hitCount - 1; i++)
                    {
                        for (int j = i + 1; j < hitCount; j++)
                        {
                            if (_rayHits[j].point.y > _rayHits[i].point.y)
                            {
                                (_rayHits[i], _rayHits[j]) = (_rayHits[j], _rayHits[i]);
                            }
                        }
                    }

                    List<int> cellList = null;
                    float lastKeptY = float.MaxValue;

                    for (int i = 0; i < hitCount; i++)
                    {
                        RaycastHit hit = _rayHits[i];
                        if (hit.collider == null || hit.collider.isTrigger) continue;
                        if (hit.normal.y < 0.48f) continue;
                        if (IsCharacterCollider(hit.collider)) continue;

                        if (lastKeptY - hit.point.y < 1.25f)
                        {
                            continue;
                        }

                        // Ensure standing headroom (~1.40m) above this surface while ignoring players/enemies.
                        if (HasCeilingObstruction(hit.point + Vector3.up * 0.25f, 1.15f))
                        {
                            continue;
                        }

                        lastKeptY = hit.point.y;
                        bool nearWall = HasWallWithinRadius(hit.point + Vector3.up * 1.00f, 0.62f);
                        int nodeIdx = _nodes.Count;
                        _nodes.Add(new NavNode
                        {
                            GridX = gx,
                            GridZ = gz,
                            Position = hit.point,
                            NearWall = nearWall
                        });

                        if (cellList == null)
                        {
                            cellList = new List<int>(2);
                            _cellNodeIndices[cellIdx] = cellList;
                        }
                        cellList.Add(nodeIdx);
                    }
                }
            }

            // Build directed edges (bi-directional on stairs/ground <= 1.05m rise, ONE-WAY on ledge drops > 0.90m).
            for (int i = 0; i < _nodes.Count; i++)
            {
                NavNode a = _nodes[i];
                int edgeStart = _edges.Count;
                int edgeCount = 0;

                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = a.GridX + dx;
                    if (nx < 0 || nx >= _gridDim) continue;

                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nz = a.GridZ + dz;
                        if (nz < 0 || nz >= _gridDim) continue;

                        List<int> neighborList = _cellNodeIndices[nx * _gridDim + nz];
                        if (neighborList == null) continue;

                        float horizDist = (dx != 0 && dz != 0) ? _cellSize * 1.4142f : _cellSize;

                        for (int k = 0; k < neighborList.Count; k++)
                        {
                            int bIdx = neighborList[k];
                            NavNode b = _nodes[bIdx];
                            float dy = b.Position.y - a.Position.y;

                            // Reject climbs steeper than ~0.98m per cell (prevents climbing vertical platform walls).
                            if (dy > 0.98f)
                            {
                                continue;
                            }

                            bool isDrop = dy < -0.95f;
                            bool isClimb = dy > 0.35f;

                            // For taller climb edges (> 0.62m), require an intermediate ramp/step surface so sheer walls/ledges never form climb edges.
                            if (dy > 0.62f && !HasIntermediateStairSurface(a.Position, b.Position))
                            {
                                continue;
                            }

                            // Check torso clearance (~0.90m above higher node). Use capsule/sphere thickness on flat ground
                            // so diagonal paths never clip platform corners, while keeping sloped Linecast for stairs/drops.
                            float checkY = Mathf.Max(a.Position.y, b.Position.y) + 0.90f;
                            Vector3 p1 = new Vector3(a.Position.x, checkY, a.Position.z);
                            Vector3 p2 = new Vector3(b.Position.x, checkY, b.Position.z);
                            if (!isDrop && !isClimb)
                            {
                                if (!HasSegmentClearance(p1, p2, 0.30f))
                                {
                                    continue;
                                }
                            }
                            else
                            {
                                if (Physics.Linecast(p1, p2, out RaycastHit blockHit, _environmentMask, QueryTriggerInteraction.Ignore) &&
                                    !IsCharacterCollider(blockHit.collider))
                                {
                                    continue;
                                }

                                if (isClimb &&
                                    Physics.Linecast(a.Position + Vector3.up * 0.60f, b.Position + Vector3.up * 0.60f, out RaycastHit slopeHit, _environmentMask, QueryTriggerInteraction.Ignore) &&
                                    !IsCharacterCollider(slopeHit.collider))
                                {
                                    continue;
                                }
                            }

                            // Also check lower (~0.55m above A) for drop edges so curbs/rails block drops.
                            if (isDrop)
                            {
                                float railCheckY = a.Position.y + 0.55f;
                                Vector3 rp1 = new Vector3(a.Position.x, railCheckY, a.Position.z);
                                Vector3 rp2 = new Vector3(b.Position.x, railCheckY, b.Position.z);
                                if (Physics.Linecast(rp1, rp2, out RaycastHit railHit, _environmentMask, QueryTriggerInteraction.Ignore) &&
                                    !IsCharacterCollider(railHit.collider))
                                {
                                    continue;
                                }
                            }

                            // Strongly penalize wall-adjacent ground nodes so A* naturally routes clear of the platform wall margin.
                            float wallPenalty = (!isDrop && !isClimb && b.NearWall) ? 2.80f : 0f;
                            float penalty = (isDrop ? 0.35f : (dy > 0.15f ? 0.15f : 0f)) + wallPenalty;
                            _edges.Add(new NavEdge
                            {
                                ToIndex = bIdx,
                                Cost = horizDist + penalty,
                                IsDrop = isDrop
                            });
                            edgeCount++;
                        }
                    }
                }

                a.EdgeStart = edgeStart;
                a.EdgeCount = edgeCount;
                _nodes[i] = a;
            }

            int n = _nodes.Count;
            _gScore = new float[n];
            _fScore = new float[n];
            _cameFrom = new int[n];
            _state = new byte[n];
            _heap = new int[n];
            _heapPos = new int[n];
        }

        private int FindNearestNodeIndex(Vector3 worldPos)
        {
            int centerGx = Mathf.Clamp(Mathf.RoundToInt((worldPos.x - (_center.x - _halfExtent)) / _cellSize), 0, _gridDim - 1);
            int centerGz = Mathf.Clamp(Mathf.RoundToInt((worldPos.z - (_center.z - _halfExtent)) / _cellSize), 0, _gridDim - 1);

            // Pass 1: Strict same-elevation band (<= 0.65m) so grounded NPCs near a platform wall
            // NEVER snap onto an elevated platform node above them (and platform NPCs never snap down).
            int strictIdx = FindNearestNodeInRange(centerGx, centerGz, worldPos, 7, 0.65f, 1.80f);
            if (strictIdx >= 0)
            {
                return strictIdx;
            }

            // Pass 2: Fallback only if no same-elevation node exists within 7 cells (e.g., mid-air jump).
            return FindNearestNodeInRange(centerGx, centerGz, worldPos, 7, float.MaxValue, 0.55f);
        }

        private int FindNearestNodeInRange(
            int centerGx,
            int centerGz,
            Vector3 worldPos,
            int maxRadius,
            float maxAbsDy,
            float nearWallTiebreaker)
        {
            int bestIdx = -1;
            float bestScore = float.MaxValue;

            for (int r = 0; r <= maxRadius; r++)
            {
                int minX = Mathf.Max(0, centerGx - r);
                int maxX = Mathf.Min(_gridDim - 1, centerGx + r);
                int minZ = Mathf.Max(0, centerGz - r);
                int maxZ = Mathf.Min(_gridDim - 1, centerGz + r);

                for (int gx = minX; gx <= maxX; gx++)
                {
                    for (int gz = minZ; gz <= maxZ; gz++)
                    {
                        List<int> list = _cellNodeIndices[gx * _gridDim + gz];
                        if (list == null) continue;

                        for (int i = 0; i < list.Count; i++)
                        {
                            int idx = list[i];
                            NavNode node = _nodes[idx];
                            Vector3 p = node.Position;
                            float dy = Mathf.Abs(p.y - worldPos.y);
                            if (dy > maxAbsDy)
                            {
                                continue;
                            }

                            float dx = p.x - worldPos.x;
                            float dz = p.z - worldPos.z;
                            float wallCost = node.NearWall ? nearWallTiebreaker : 0f;
                            float score = dx * dx + dz * dz + dy * dy * 20f + wallCost;
                            if (score < bestScore)
                            {
                                bestScore = score;
                                bestIdx = idx;
                            }
                        }
                    }
                }

                // Expand 1 extra ring past first hit so an open (!NearWall) node right beside a wall beats a wall-hugging node.
                if (bestIdx >= 0 && r >= 2)
                {
                    break;
                }
            }

            return bestIdx;
        }

        private bool RunAStar(int startIdx, int goalIdx)
        {
            int count = _nodes.Count;
            for (int i = 0; i < count; i++)
            {
                _gScore[i] = float.MaxValue;
                _state[i] = 0;
                _heapPos[i] = -1;
            }

            _heapCount = 0;
            _gScore[startIdx] = 0f;
            _fScore[startIdx] = Heuristic(_nodes[startIdx].Position, _nodes[goalIdx].Position);
            _cameFrom[startIdx] = -1;
            HeapPush(startIdx);

            Vector3 goalPos = _nodes[goalIdx].Position;
            int iterations = 0;
            const int maxIterations = 8000;

            while (_heapCount > 0 && iterations++ < maxIterations)
            {
                int current = HeapPop();
                if (current == goalIdx)
                {
                    _reconstructed.Clear();
                    int trace = goalIdx;
                    while (trace >= 0)
                    {
                        _reconstructed.Add(trace);
                        trace = _cameFrom[trace];
                    }
                    return true;
                }

                _state[current] = 2;
                NavNode node = _nodes[current];
                float currentG = _gScore[current];

                for (int e = 0; e < node.EdgeCount; e++)
                {
                    NavEdge edge = _edges[node.EdgeStart + e];
                    int neighbor = edge.ToIndex;
                    if (_state[neighbor] == 2) continue;

                    float tentativeG = currentG + edge.Cost;
                    if (tentativeG < _gScore[neighbor])
                    {
                        _cameFrom[neighbor] = current;
                        _gScore[neighbor] = tentativeG;
                        _fScore[neighbor] = tentativeG + Heuristic(_nodes[neighbor].Position, goalPos);

                        if (_state[neighbor] == 0)
                        {
                            HeapPush(neighbor);
                        }
                        else
                        {
                            HeapSiftUp(_heapPos[neighbor]);
                        }
                    }
                }
            }

            return false;
        }

        private void HeapPush(int nodeIdx)
        {
            _state[nodeIdx] = 1;
            int pos = _heapCount++;
            _heap[pos] = nodeIdx;
            _heapPos[nodeIdx] = pos;
            HeapSiftUp(pos);
        }

        private int HeapPop()
        {
            int top = _heap[0];
            _state[top] = 2;
            _heapPos[top] = -1;
            _heapCount--;

            if (_heapCount > 0)
            {
                int last = _heap[_heapCount];
                _heap[0] = last;
                _heapPos[last] = 0;
                HeapSiftDown(0);
            }

            return top;
        }

        private void HeapSiftUp(int pos)
        {
            int node = _heap[pos];
            float f = _fScore[node];
            while (pos > 0)
            {
                int parentPos = (pos - 1) >> 1;
                int parentNode = _heap[parentPos];
                if (f >= _fScore[parentNode]) break;

                _heap[pos] = parentNode;
                _heapPos[parentNode] = pos;
                pos = parentPos;
            }
            _heap[pos] = node;
            _heapPos[node] = pos;
        }

        private void HeapSiftDown(int pos)
        {
            int node = _heap[pos];
            float f = _fScore[node];
            int half = _heapCount >> 1;
            while (pos < half)
            {
                int leftPos = (pos << 1) + 1;
                int rightPos = leftPos + 1;
                int smallestPos = leftPos;
                if (rightPos < _heapCount && _fScore[_heap[rightPos]] < _fScore[_heap[leftPos]])
                {
                    smallestPos = rightPos;
                }

                int smallestNode = _heap[smallestPos];
                if (f <= _fScore[smallestNode]) break;

                _heap[pos] = smallestNode;
                _heapPos[smallestNode] = pos;
                pos = smallestPos;
            }
            _heap[pos] = node;
            _heapPos[node] = pos;
        }

        private static float Heuristic(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float PlanarSqrDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private bool HasCeilingObstruction(Vector3 rayOrigin, float distance)
        {
            int hits = Physics.RaycastNonAlloc(rayOrigin, Vector3.up, _rayHits, distance, _environmentMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (hit.collider == null || hit.collider.isTrigger || IsCharacterCollider(hit.collider)) continue;
                return true;
            }
            return false;
        }

        private bool HasIntermediateStairSurface(Vector3 lowPos, Vector3 highPos)
        {
            float castTopY = highPos.y + 0.65f;
            float minMidY = lowPos.y + 0.06f;
            float maxMidY = highPos.y - 0.06f;

            for (int s = 1; s <= 3; s++)
            {
                float t = s * 0.25f;
                Vector3 sample = Vector3.Lerp(lowPos, highPos, t);
                int hits = Physics.RaycastNonAlloc(
                    new Vector3(sample.x, castTopY, sample.z),
                    Vector3.down,
                    _rayHits,
                    2.6f,
                    _environmentMask,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hits; i++)
                {
                    RaycastHit hit = _rayHits[i];
                    if (hit.collider == null || hit.collider.isTrigger || IsCharacterCollider(hit.collider)) continue;
                    if (hit.normal.y < 0.48f) continue;
                    if (hit.point.y > minMidY && hit.point.y < maxMidY)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool HasWallWithinRadius(Vector3 worldCenter, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(worldCenter, radius, _overlapCols, _environmentMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapCols[i];
                if (col == null || col.isTrigger || IsCharacterCollider(col)) continue;
                return true;
            }
            return false;
        }

        private bool HasSegmentClearance(Vector3 p1, Vector3 p2, float radius)
        {
            Vector3 delta = p2 - p1;
            float dist = delta.magnitude;
            if (dist < 0.001f) return true;

            Vector3 dir = delta / dist;
            int hits = Physics.SphereCastNonAlloc(p1, radius, dir, _rayHits, dist, _environmentMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (hit.collider == null || hit.collider.isTrigger || IsCharacterCollider(hit.collider)) continue;
                if (Mathf.Abs(hit.normal.y) > 0.65f) continue;
                if (hit.distance <= 0.001f && Vector3.Dot(dir, hit.normal) > -0.15f) continue;
                return false;
            }
            return true;
        }

        private bool HasSphereCorridor(Vector3 startGround, Vector3 endGround, float radius)
        {
            float baseY = Mathf.Max(startGround.y, endGround.y) + 0.92f;
            Vector3 p1 = new Vector3(startGround.x, baseY, startGround.z);
            Vector3 p2 = new Vector3(endGround.x, baseY, endGround.z);
            return HasSegmentClearance(p1, p2, radius);
        }

        private static bool IsCharacterCollider(Collider col)
        {
            if (col == null) return false;
            if (col.gameObject.layer == 6 || col is CharacterController) return true;
            return col.GetComponentInParent<EnemyUnit>() != null || col.GetComponentInParent<HorsemanMount>() != null;
        }
    }
}
