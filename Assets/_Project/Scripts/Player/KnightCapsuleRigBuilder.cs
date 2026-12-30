using System.Collections.Generic;
using MonsterKnight.Network;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MonsterKnight.Player
{
    /// <summary>
    /// Helper that builds a clean, collision-free procedural Capsule Knight body with two articulated arms,
    /// front visor (+Z), sword socket, shield socket, and dedicated SpinPivot inside BodyVisual.
    ///
    /// Workflow (Build Once, Edit Freely, Save Prefab):
    /// 1. Run ContextMenu "Rebuild Capsule 2-Arm Rig Now" in Prefab Mode.
    /// 2. Move/rotate arms, sword, or shield manually to taste and Save the prefab.
    /// 3. buildOnAwake defaults to FALSE — at runtime Awake() only BINDS your saved transforms and
    ///    NEVER destroys, rebuilds, or overwrites your custom arm adjustments!
    /// </summary>
    public class KnightCapsuleRigBuilder : MonoBehaviour
    {
        public const string GeneratedRootName = "CapsuleRigRoot";

        [Header("Build Mode (Leave FALSE once saved in Prefab!)")]
        [Tooltip("Leave false after building once in Prefab Mode so your manual arm adjustments are never overwritten.")]
        [SerializeField] private bool buildOnAwake = false;
        [Tooltip("Hides static old character meshes under BodyVisual (such as Knight.fbx) while keeping TeamRing.")]
        [SerializeField] private bool hideStaticBodyMeshes = true;

        [Header("Saved Project Materials (Zero Invisible Materials on Save!)")]
        [SerializeField] private Material bodyMaterial;
        [SerializeField] private Material visorMaterial;
        [SerializeField] private Material steelMaterial;
        [SerializeField] private Material goldMaterial;
        [SerializeField] private Material gripMaterial;

        [Header("Body Proportions (Matches CharacterController H=2, C=0)")]
        [SerializeField] private Vector3 torsoLocalPosition = new Vector3(0f, -0.05f, 0f);
        [SerializeField] private Vector3 torsoScale = new Vector3(0.92f, 0.92f, 0.92f);
        [SerializeField] private float shoulderX = 0.56f;
        [SerializeField] private float shoulderY = 0.32f;
        [SerializeField] private float armLength = 0.62f;

        [Header("Bound Rig Sockets (Auto-bound from saved CapsuleRigRoot)")]
        [SerializeField] private Transform spinPivot;
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform leftHandSocket;
        [SerializeField] private Transform rightHandSocket;
        [SerializeField] private Renderer bladeRenderer;

        public Transform SpinPivot => spinPivot;
        public Transform BodyPivot => bodyPivot;
        public Transform LeftArmPivot => leftArmPivot;
        public Transform RightArmPivot => rightArmPivot;
        public Transform LeftHandSocket => leftHandSocket;
        public Transform RightHandSocket => rightHandSocket;
        public Renderer BladeRenderer => bladeRenderer;
        public bool IsBuilt => spinPivot != null && bodyPivot != null && leftArmPivot != null && rightArmPivot != null;

        private void Awake()
        {
            Transform bodyVisual = transform.Find("BodyVisual");

            // ALWAYS prefer binding an existing saved CapsuleRigRoot without moving or destroying anything!
            if (bodyVisual != null && bodyVisual.Find(GeneratedRootName) != null)
            {
                BindExistingRig(bodyVisual);
                HideOldMeshesIfNeeded(bodyVisual);
                WireVisualSystems(bodyVisual);
                return;
            }

            if (buildOnAwake)
            {
                BuildOrEnsureRig();
            }
        }

        [ContextMenu("Bind Saved Rig (Keep My Edits)")]
        public void BindSavedRigMenu()
        {
            Transform bodyVisual = EnsureBodyVisual();
            BindExistingRig(bodyVisual);
            HideOldMeshesIfNeeded(bodyVisual);
            WireVisualSystems(bodyVisual);
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        [ContextMenu("Rebuild Capsule 2-Arm Rig Now")]
        public void RebuildRig()
        {
            Transform bodyVisual = EnsureBodyVisual();
            Transform existing = bodyVisual.Find(GeneratedRootName);
            if (existing != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(existing.gameObject);
                }
                else
                {
                    DestroyImmediate(existing.gameObject);
                }
            }

            spinPivot = null;
            bodyPivot = null;
            leftArmPivot = null;
            rightArmPivot = null;
            leftHandSocket = null;
            rightHandSocket = null;
            bladeRenderer = null;

            BuildOrEnsureRig();
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
            EditorUtility.SetDirty(gameObject);
#endif
        }

        public void BuildOrEnsureRig()
        {
            Transform bodyVisual = EnsureBodyVisual();

            // Never destroy an already-saved CapsuleRigRoot here; just bind it.
            if (bodyVisual.Find(GeneratedRootName) != null)
            {
                BindExistingRig(bodyVisual);
                HideOldMeshesIfNeeded(bodyVisual);
                WireVisualSystems(bodyVisual);
                return;
            }

            EnsureProjectMaterials();
            HideOldMeshesIfNeeded(bodyVisual);

            Transform rigRoot = CreateNode(GeneratedRootName, bodyVisual, Vector3.zero, Quaternion.identity);
            spinPivot = CreateNode("SpinPivot", rigRoot, Vector3.zero, Quaternion.identity);
            bodyPivot = CreateNode("BodyPivot", spinPivot, Vector3.zero, Quaternion.identity);

            // 1. Torso Capsule
            CreatePrimitiveVisual(PrimitiveType.Capsule, "TorsoCapsule", bodyPivot,
                torsoLocalPosition, Quaternion.identity, torsoScale, bodyMaterial);

            // 2. Front Visor (+Z facing indicator) & Crest
            CreatePrimitiveVisual(PrimitiveType.Cube, "HeadVisor", bodyPivot,
                new Vector3(0f, 0.44f, 0.36f), Quaternion.identity, new Vector3(0.56f, 0.20f, 0.22f), visorMaterial);

            CreatePrimitiveVisual(PrimitiveType.Cube, "VisorCrest", bodyPivot,
                new Vector3(0f, 0.88f, 0.04f), Quaternion.identity, new Vector3(0.14f, 0.22f, 0.42f), goldMaterial);

            // 3. Left Arm (Shield Arm)
            leftArmPivot = CreateNode("LeftArmPivot", bodyPivot, new Vector3(-shoulderX, shoulderY, 0f), Quaternion.identity);
            CreatePrimitiveVisual(PrimitiveType.Sphere, "LeftShoulder", leftArmPivot,
                Vector3.zero, Quaternion.identity, new Vector3(0.30f, 0.30f, 0.30f), bodyMaterial);
            CreatePrimitiveVisual(PrimitiveType.Capsule, "LeftArmMesh", leftArmPivot,
                new Vector3(0f, -armLength * 0.42f, 0.08f), Quaternion.Euler(14f, 0f, 0f),
                new Vector3(0.22f, armLength * 0.50f, 0.22f), bodyMaterial);
            leftHandSocket = CreateNode("LeftHandSocket", leftArmPivot, new Vector3(0f, -armLength * 0.78f, 0.22f), Quaternion.identity);
            BuildProceduralShield(leftHandSocket);

            // 4. Right Arm (Sword Arm)
            rightArmPivot = CreateNode("RightArmPivot", bodyPivot, new Vector3(shoulderX, shoulderY, 0f), Quaternion.identity);
            CreatePrimitiveVisual(PrimitiveType.Sphere, "RightShoulder", rightArmPivot,
                Vector3.zero, Quaternion.identity, new Vector3(0.30f, 0.30f, 0.30f), bodyMaterial);
            CreatePrimitiveVisual(PrimitiveType.Capsule, "RightArmMesh", rightArmPivot,
                new Vector3(0f, -armLength * 0.42f, 0.08f), Quaternion.Euler(14f, 0f, 0f),
                new Vector3(0.22f, armLength * 0.50f, 0.22f), bodyMaterial);
            rightHandSocket = CreateNode("RightHandSocket", rightArmPivot, new Vector3(0f, -armLength * 0.78f, 0.24f), Quaternion.identity);
            bladeRenderer = BuildProceduralSword(rightHandSocket);

            // 5. Wire team color & network hit flashes cleanly
            WireVisualSystems(bodyVisual);
        }

        private void BindExistingRig(Transform bodyVisual)
        {
            Transform rigRoot = bodyVisual.Find(GeneratedRootName);
            if (rigRoot == null)
            {
                return;
            }

            if (spinPivot == null) spinPivot = FindDeepChild(rigRoot, "SpinPivot");
            if (bodyPivot == null) bodyPivot = FindDeepChild(rigRoot, "BodyPivot");
            if (leftArmPivot == null) leftArmPivot = FindDeepChild(rigRoot, "LeftArmPivot");
            if (rightArmPivot == null) rightArmPivot = FindDeepChild(rigRoot, "RightArmPivot");
            if (leftHandSocket == null) leftHandSocket = FindDeepChild(rigRoot, "LeftHandSocket");
            if (rightHandSocket == null) rightHandSocket = FindDeepChild(rigRoot, "RightHandSocket");

            if (bladeRenderer == null)
            {
                Transform blade = FindDeepChild(rigRoot, "SwordBlade");
                if (blade != null)
                {
                    bladeRenderer = blade.GetComponent<Renderer>();
                }
            }
        }

        private void BuildProceduralShield(Transform handSocket)
        {
            Transform shield = CreateNode("ProceduralShield", handSocket, new Vector3(-0.08f, 0.06f, 0.16f), Quaternion.Euler(0f, -15f, 0f));
            CreatePrimitiveVisual(PrimitiveType.Cube, "ShieldPlate", shield,
                Vector3.zero, Quaternion.identity, new Vector3(0.62f, 0.78f, 0.08f), steelMaterial);
            CreatePrimitiveVisual(PrimitiveType.Cube, "ShieldRimTop", shield,
                new Vector3(0f, 0.38f, 0.01f), Quaternion.identity, new Vector3(0.68f, 0.08f, 0.10f), goldMaterial);
            CreatePrimitiveVisual(PrimitiveType.Cube, "ShieldRimBottom", shield,
                new Vector3(0f, -0.38f, 0.01f), Quaternion.identity, new Vector3(0.68f, 0.08f, 0.10f), goldMaterial);
            CreatePrimitiveVisual(PrimitiveType.Cube, "ShieldEmblem", shield,
                new Vector3(0f, 0.02f, 0.05f), Quaternion.identity, new Vector3(0.18f, 0.36f, 0.04f), bodyMaterial);
        }

        private Renderer BuildProceduralSword(Transform handSocket)
        {
            Transform sword = CreateNode("ProceduralSword", handSocket, new Vector3(0f, 0.04f, 0.04f), Quaternion.Euler(60f, 0f, 0f));
            CreatePrimitiveVisual(PrimitiveType.Cylinder, "SwordGrip", sword,
                new Vector3(0f, -0.10f, 0f), Quaternion.identity, new Vector3(0.06f, 0.16f, 0.06f), gripMaterial);
            CreatePrimitiveVisual(PrimitiveType.Sphere, "SwordPommel", sword,
                new Vector3(0f, -0.26f, 0f), Quaternion.identity, new Vector3(0.10f, 0.10f, 0.10f), goldMaterial);
            CreatePrimitiveVisual(PrimitiveType.Cube, "SwordCrossguard", sword,
                new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(0.36f, 0.07f, 0.10f), goldMaterial);
            GameObject blade = CreatePrimitiveVisual(PrimitiveType.Cube, "SwordBlade", sword,
                new Vector3(0f, 0.68f, 0f), Quaternion.identity, new Vector3(0.09f, 1.18f, 0.035f), steelMaterial);
            return blade.GetComponent<Renderer>();
        }

        private void HideOldMeshesIfNeeded(Transform bodyVisual)
        {
            if (!hideStaticBodyMeshes || bodyVisual == null)
            {
                return;
            }

            for (int i = 0; i < bodyVisual.childCount; i++)
            {
                Transform child = bodyVisual.GetChild(i);
                if (child.name == GeneratedRootName || child.name == "TeamRing")
                {
                    continue;
                }

                child.gameObject.SetActive(false);
            }
        }

        private void WireVisualSystems(Transform bodyVisual)
        {
            List<Renderer> teamRenderers = new List<Renderer>();
            List<Renderer> flashRenderers = new List<Renderer>();

            Transform ring = bodyVisual.Find("TeamRing");
            if (ring != null && ring.TryGetComponent(out Renderer ringRenderer))
            {
                teamRenderers.Add(ringRenderer);
            }

            Transform root = bodyVisual.Find(GeneratedRootName);
            if (root != null)
            {
                Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    Renderer r = all[i];
                    if (r == null)
                    {
                        continue;
                    }

                    flashRenderers.Add(r);

                    if (r.name == "TorsoCapsule" || r.name == "LeftShoulder" || r.name == "RightShoulder" ||
                        r.name == "LeftArmMesh" || r.name == "RightArmMesh" || r.name == "ShieldEmblem")
                    {
                        teamRenderers.Add(r);
                    }
                }
            }

            if (TryGetComponent(out PlayerColorIdentity colorIdentity) && teamRenderers.Count > 0)
            {
                colorIdentity.SetTargetRenderers(teamRenderers.ToArray(), applyImmediately: true);
            }

            if (TryGetComponent(out NetworkRemoteVisualSync remoteVisual) && flashRenderers.Count > 0)
            {
                remoteVisual.SetTargetRenderers(flashRenderers.ToArray());
            }
        }

        private Transform EnsureBodyVisual()
        {
            Transform bodyVisual = transform.Find("BodyVisual");
            if (bodyVisual == null)
            {
                bodyVisual = CreateNode("BodyVisual", transform, Vector3.zero, Quaternion.identity);
            }

            return bodyVisual;
        }

        private void EnsureProjectMaterials()
        {
#if UNITY_EDITOR
            if (bodyMaterial == null) bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Can_Classic.mat");
            if (visorMaterial == null) visorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Arena_Dark.mat");
            if (steelMaterial == null) steelMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Can_Silver.mat");
            if (goldMaterial == null) goldMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Can_Gold.mat");
            if (gripMaterial == null) gripMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Arena_Wall.mat");
#endif
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName)
                {
                    return child;
                }

                Transform nested = FindDeepChild(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static Transform CreateNode(string nodeName, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            GameObject go = new GameObject(nodeName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static GameObject CreatePrimitiveVisual(
            PrimitiveType type,
            string objName,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(col);
                }
                else
                {
                    DestroyImmediate(col);
                }
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }

            return go;
        }
    }
}
