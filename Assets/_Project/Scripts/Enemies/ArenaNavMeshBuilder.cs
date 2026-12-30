using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Ensures a walkable NavMesh (tuned for modular arena stairs and raised platforms) exists
    /// in the active scene at runtime, and provides a one-click Editor bake menu item.
    /// </summary>
    public class ArenaNavMeshBuilder : MonoBehaviour
    {
        [Header("Bake Settings")]
        [SerializeField] private LayerMask geometryLayerMask = ~(1 << 6); // Exclude Player layer
        [SerializeField, Min(0.05f)] private float voxelSize = 0.12f;
        [SerializeField, Min(0.1f)] private float minRegionArea = 0.5f;
        [SerializeField] private bool buildOnStartIfMissing = true;

        private NavMeshSurface _surface;

        private void Awake()
        {
            if (buildOnStartIfMissing)
            {
                EnsureNavMeshBuilt();
            }
        }

        public void EnsureNavMeshBuilt()
        {
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            if (tri.vertices != null && tri.vertices.Length > 0)
            {
                return;
            }

            RebuildNow();
        }

        public void RebuildNow()
        {
            if (_surface == null)
            {
                _surface = GetComponent<NavMeshSurface>() ?? gameObject.AddComponent<NavMeshSurface>();
            }

            _surface.agentTypeID = 0; // Humanoid
            _surface.collectObjects = CollectObjects.All;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _surface.layerMask = geometryLayerMask;
            _surface.ignoreNavMeshAgent = true;
            _surface.ignoreNavMeshObstacle = true;
            _surface.overrideVoxelSize = true;
            _surface.voxelSize = Mathf.Max(0.06f, voxelSize);
            _surface.minRegionArea = Mathf.Max(0.1f, minRegionArea);
            _surface.BuildNavMesh();
        }

        /// <summary>
        /// Ensures an active NavMesh exists for NPCs even if the scene wasn't pre-baked in the Editor.
        /// </summary>
        public static void EnsureRuntimeNavMesh()
        {
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            if (tri.vertices != null && tri.vertices.Length > 0)
            {
                return;
            }

            ArenaNavMeshBuilder existing = FindFirstObjectByType<ArenaNavMeshBuilder>(FindObjectsInactive.Include);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                existing.EnsureNavMeshBuilt();
                return;
            }

            GameObject go = new GameObject("ArenaNavMeshBuilder_Runtime");
            ArenaNavMeshBuilder builder = go.AddComponent<ArenaNavMeshBuilder>();
            builder.EnsureNavMeshBuilt();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("MonsterKnight/Navigation/Bake Arena NavMesh (Active Scene)")]
        private static void EditorBakeActiveSceneNavMesh()
        {
            ArenaNavMeshBuilder builder = FindFirstObjectByType<ArenaNavMeshBuilder>(FindObjectsInactive.Include);
            if (builder == null)
            {
                GameObject go = new GameObject("ArenaNavMeshSurface");
                UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Create ArenaNavMeshSurface");
                builder = go.AddComponent<ArenaNavMeshBuilder>();
            }

            builder.RebuildNow();
            UnityEditor.EditorUtility.SetDirty(builder.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);

            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            Debug.Log($"[ArenaNavMeshBuilder] Baked NavMesh cleanly: {tri.vertices?.Length ?? 0} vertices.", builder);
        }
#endif
    }
}
