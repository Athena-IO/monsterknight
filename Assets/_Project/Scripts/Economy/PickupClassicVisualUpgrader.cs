#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterKnight.Economy.Editor
{
    /// <summary>
    /// Upgrades Pickup_MonsterCan_Classic.prefab to use the 3D CanModel_Classic visual
    /// plus a neon green URP aura (ground halo ring, point light, and rising sparkles).
    /// Keeps root SphereCollider (Is Trigger) and CanPickupCollector intact.
    /// </summary>
    [InitializeOnLoad]
    public static class PickupClassicVisualUpgrader
    {
        private const string PickupPrefabPath = "Assets/_Project/Prefabs/Pickups/Pickup_MonsterCan_Classic.prefab";
        private const string CanModelPath = "Assets/_Project/Prefabs/Pickups/CanModel_Classic.prefab";
        private const string RingTexPath = "Assets/_Project/Materials/Tex_CanHalo_Ring.png";
        private const string SparkleTexPath = "Assets/_Project/Materials/Tex_CanHalo_Sparkle.png";
        private const string RingMatPath = "Assets/_Project/Materials/Mat_CanHalo_Ring.mat";
        private const string SparkleMatPath = "Assets/_Project/Materials/Mat_CanHalo_Sparkle.mat";

        private static readonly Color NeonGreen = new Color(0.2667f, 1f, 0.102f, 1f);

        static PickupClassicVisualUpgrader()
        {
            EditorApplication.delayCall += EnsureUpgraded;
        }

        private static void EnsureUpgraded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            GameObject pickup = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            if (pickup == null)
                return;

            Transform visual = pickup.transform.Find("Visual");
            if (visual != null && visual.Find("CanModel_Classic") != null && pickup.transform.Find("NeonAura") != null)
                return;

            UpgradePickupPrefab();
        }

        /// <summary>
        /// Rebuilds the 3D visual and neon aura inside Pickup_MonsterCan_Classic.prefab.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Upgrade Classic Pickup Visual")]
        public static void UpgradePickupPrefab()
        {
            GameObject canModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanModelPath);
            if (canModelPrefab == null)
            {
                Debug.LogWarning($"[PickupClassicVisualUpgrader] CanModel_Classic not found at {CanModelPath}");
                return;
            }

            if (!File.Exists(PickupPrefabPath))
            {
                Debug.LogWarning($"[PickupClassicVisualUpgrader] Pickup prefab not found at {PickupPrefabPath}");
                return;
            }

            Material ringMat = EnsureUrpAdditiveMaterial(
                RingMatPath,
                "Universal Render Pipeline/Unlit",
                RingTexPath,
                new Color(0.32f, 1.25f, 0.12f, 0.9f),
                twoSided: true);

            Material sparkleMat = EnsureUrpAdditiveMaterial(
                SparkleMatPath,
                "Universal Render Pipeline/Particles/Unlit",
                SparkleTexPath,
                new Color(1.25f, 1.25f, 1.25f, 1f),
                twoSided: false);

            GameObject root = PrefabUtility.LoadPrefabContents(PickupPrefabPath);
            try
            {
                Transform visualTf = root.transform.Find("Visual");
                if (visualTf == null)
                {
                    GameObject visualGo = new GameObject("Visual");
                    visualTf = visualGo.transform;
                    visualTf.SetParent(root.transform, false);
                }

                // Reset Visual transform so normalized 0.60m CanModel_Classic renders at 1:1 scale.
                visualTf.localPosition = Vector3.zero;
                visualTf.localRotation = Quaternion.identity;
                visualTf.localScale = Vector3.one;

                // Strip temporary Cylinder mesh components from Visual while keeping PickupBobRotate.
                MeshRenderer oldRenderer = visualTf.GetComponent<MeshRenderer>();
                if (oldRenderer != null)
                    Object.DestroyImmediate(oldRenderer);

                MeshFilter oldFilter = visualTf.GetComponent<MeshFilter>();
                if (oldFilter != null)
                    Object.DestroyImmediate(oldFilter);

                for (int i = visualTf.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(visualTf.GetChild(i).gameObject);

                GameObject canInstance = PrefabUtility.InstantiatePrefab(canModelPrefab, visualTf) as GameObject;
                if (canInstance != null)
                {
                    canInstance.name = "CanModel_Classic";
                    // Offset half-height downward so rotation/bobbing pivots around the can's geometric center.
                    canInstance.transform.localPosition = new Vector3(0f, -0.30f, 0f);
                    canInstance.transform.localRotation = Quaternion.identity;
                    canInstance.transform.localScale = Vector3.one;
                }

                // Build or rebuild stationary NeonAura under root (sits near floor when LootDropper spawns at Y=0.6).
                Transform existingAura = root.transform.Find("NeonAura");
                if (existingAura != null)
                    Object.DestroyImmediate(existingAura.gameObject);

                GameObject auraGo = new GameObject("NeonAura");
                auraGo.transform.SetParent(root.transform, false);
                auraGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                auraGo.transform.localRotation = Quaternion.identity;
                auraGo.transform.localScale = Vector3.one;

                // 1) Ground Neon Halo Ring (Quad without Collider).
                GameObject ringGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ringGo.name = "HaloRing";
                Collider ringCol = ringGo.GetComponent<Collider>();
                if (ringCol != null)
                    Object.DestroyImmediate(ringCol);

                ringGo.transform.SetParent(auraGo.transform, false);
                ringGo.transform.localPosition = Vector3.zero;
                ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ringGo.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

                MeshRenderer ringRenderer = ringGo.GetComponent<MeshRenderer>();
                if (ringRenderer != null)
                {
                    ringRenderer.sharedMaterial = ringMat;
                    ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    ringRenderer.receiveShadows = false;
                }

                // 2) Subtle Neon Green Point Light illuminating dark floor (#3F240C).
                GameObject lightGo = new GameObject("GlowLight");
                lightGo.transform.SetParent(auraGo.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = NeonGreen;
                pointLight.range = 2.6f;
                pointLight.intensity = 1.6f;
                pointLight.shadows = LightShadows.None;

                // 3) Lightweight rising green neon sparkles.
                GameObject sparklesGo = new GameObject("Sparkles");
                sparklesGo.transform.SetParent(auraGo.transform, false);
                sparklesGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                sparklesGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

                ParticleSystem ps = sparklesGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.25f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
                main.startColor = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.95f);
                main.maxParticles = 10;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 6f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.28f;

                var colorOverLifetime = ps.colorOverLifetime;
                colorOverLifetime.enabled = true;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(NeonGreen, 0f),
                        new GradientColorKey(new Color(0.65f, 1f, 0.5f), 0.5f),
                        new GradientColorKey(NeonGreen, 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(0.95f, 0.25f),
                        new GradientAlphaKey(0f, 1f)
                    });
                colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

                ParticleSystemRenderer psRenderer = sparklesGo.GetComponent<ParticleSystemRenderer>();
                if (psRenderer != null)
                {
                    psRenderer.sharedMaterial = sparkleMat;
                    psRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    psRenderer.receiveShadows = false;
                }

                PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PickupClassicVisualUpgrader] Upgraded Pickup_MonsterCan_Classic.prefab with 3D CanModel_Classic + neon aura.");
        }

        private static Material EnsureUrpAdditiveMaterial(
            string matPath,
            string shaderName,
            string texturePath,
            Color baseColor,
            bool twoSided)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");

            bool isNew = mat == null;
            if (isNew)
                mat = new Material(shader);
            else if (shader != null && mat.shader != shader)
                mat.shader = shader;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
                mat.SetTexture("_BaseMap", tex);

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 2f);   // Additive
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", twoSided ? (int)CullMode.Off : (int)CullMode.Back);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (isNew)
                AssetDatabase.CreateAsset(mat, matPath);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }
    }
}
#endif
