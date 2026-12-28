#if UNITY_EDITOR
using System.IO;
using MonsterKnight.Economy;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterKnight.Enemies.Editor
{
    /// <summary>
    /// Builds the 4 URP-compatible Phase 4 Track B VFX prefabs in Assets/_Project/Prefabs/VFX/
    /// and wires them cleanly into Pickup_MonsterCan_Classic, NPC prefabs, and Projectile_Fireball.
    /// </summary>
    [InitializeOnLoad]
    public static class Phase4VfxBuilder
    {
        private const string VfxFolder = "Assets/_Project/Prefabs/VFX";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string SparkleTexPath = "Assets/_Project/Materials/Tex_CanHalo_Sparkle.png";

        private const string AdditiveMatPath = "Assets/_Project/Materials/Mat_Vfx_SparkAdditive.mat";
        private const string DustAlphaMatPath = "Assets/_Project/Materials/Mat_Vfx_DustAlpha.mat";
        private const string TrailMatPath = "Assets/_Project/Materials/Mat_Vfx_FireballTrail.mat";

        private const string PickupVfxPath = "Assets/_Project/Prefabs/VFX/VFX_CanPickup_Green.prefab";
        private const string DeathVfxPath = "Assets/_Project/Prefabs/VFX/VFX_EnemyDeath_Bones.prefab";
        private const string FireballImpactVfxPath = "Assets/_Project/Prefabs/VFX/VFX_Fireball_Impact.prefab";
        private const string HorseDustVfxPath = "Assets/_Project/Prefabs/VFX/VFX_HorseDeath_Dust.prefab";

        private const string PickupPrefabPath = "Assets/_Project/Prefabs/Pickups/Pickup_MonsterCan_Classic.prefab";
        private const string BasicPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab";
        private const string RangedPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Ranged.prefab";
        private const string RiderPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Rider.prefab";
        private const string HorsemanPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab";
        private const string FireballPrefabPath = "Assets/_Project/Prefabs/Enemies/Projectile_Fireball.prefab";

        static Phase4VfxBuilder()
        {
            EditorApplication.delayCall += EnsureVfxBuiltOnce;
        }

        private static void EnsureVfxBuiltOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(PickupVfxPath) &&
                File.Exists(DeathVfxPath) &&
                File.Exists(FireballImpactVfxPath) &&
                File.Exists(HorseDustVfxPath))
            {
                return;
            }

            RebuildAllVfx();
        }

        /// <summary>
        /// Rebuilds all 4 Phase 4 VFX prefabs and wires them onto Track B prefabs.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Build & Wire Track B VFX")]
        public static void RebuildAllVfx()
        {
            if (!Directory.Exists(VfxFolder))
                Directory.CreateDirectory(VfxFolder);
            if (!Directory.Exists(MaterialsFolder))
                Directory.CreateDirectory(MaterialsFolder);

            Material addMat = EnsureParticleMaterial(AdditiveMatPath, "Universal Render Pipeline/Particles/Unlit", isAdditive: true);
            Material dustMat = EnsureParticleMaterial(DustAlphaMatPath, "Universal Render Pipeline/Particles/Unlit", isAdditive: false);
            Material trailMat = EnsureParticleMaterial(TrailMatPath, "Universal Render Pipeline/Particles/Unlit", isAdditive: true);

            GameObject pickupVfx = CreateBurstVfxPrefab(
                PickupVfxPath,
                addMat,
                new Color(0.2667f, 1f, 0.102f, 1f),
                new Color(0.75f, 1f, 0.65f, 1f),
                burstCount: 18,
                duration: 0.65f,
                speedMin: 2.2f,
                speedMax: 4.5f,
                sizeMin: 0.08f,
                sizeMax: 0.16f,
                gravity: 0.4f,
                shapeType: ParticleSystemShapeType.Sphere,
                shapeRadius: 0.25f);

            GameObject deathVfx = CreateBurstVfxPrefab(
                DeathVfxPath,
                addMat,
                new Color(0.96f, 0.90f, 0.78f, 1f),
                new Color(1f, 0.42f, 0.20f, 1f),
                burstCount: 24,
                duration: 0.8f,
                speedMin: 2.4f,
                speedMax: 5.2f,
                sizeMin: 0.12f,
                sizeMax: 0.24f,
                gravity: 0.9f,
                shapeType: ParticleSystemShapeType.Sphere,
                shapeRadius: 0.35f);

            GameObject fireballImpactVfx = CreateBurstVfxPrefab(
                FireballImpactVfxPath,
                addMat,
                new Color(1f, 0.78f, 0.20f, 1f),
                new Color(1f, 0.32f, 0.08f, 1f),
                burstCount: 18,
                duration: 0.55f,
                speedMin: 2.5f,
                speedMax: 5.2f,
                sizeMin: 0.10f,
                sizeMax: 0.22f,
                gravity: 0.3f,
                shapeType: ParticleSystemShapeType.Sphere,
                shapeRadius: 0.2f);

            GameObject horseDustVfx = CreateBurstVfxPrefab(
                HorseDustVfxPath,
                dustMat,
                new Color(0.82f, 0.68f, 0.50f, 0.9f),
                new Color(1f, 0.54f, 0.24f, 0.85f),
                burstCount: 32,
                duration: 1.0f,
                speedMin: 3.0f,
                speedMax: 6.5f,
                sizeMin: 0.35f,
                sizeMax: 0.68f,
                gravity: 0.25f,
                shapeType: ParticleSystemShapeType.Circle,
                shapeRadius: 0.75f);

            WirePickupVfx(pickupVfx);
            WireEnemyDeathVfx(BasicPrefabPath, deathVfx);
            WireEnemyDeathVfx(RangedPrefabPath, deathVfx);
            WireEnemyDeathVfx(RiderPrefabPath, deathVfx);
            WireHorsemanVfx(horseDustVfx, deathVfx);
            UpgradeFireballPrefab(fireballImpactVfx, trailMat, addMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase4VfxBuilder] Built 4 URP VFX prefabs and wired CanPickup, EnemyDeath, HorseDeath, and Fireball Trail.");
        }

        private static GameObject CreateBurstVfxPrefab(
            string prefabPath,
            Material mat,
            Color colorA,
            Color colorB,
            short burstCount,
            float duration,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            float gravity,
            ParticleSystemShapeType shapeType,
            float shapeRadius)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                if (shapeType == ParticleSystemShapeType.Circle)
                {
                    go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                }

                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = duration;
                main.loop = false;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.55f, duration);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
                main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
                main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
                main.gravityModifier = gravity;
                main.maxParticles = burstCount + 8;
                main.stopAction = ParticleSystemStopAction.Destroy;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = shapeType;
                shape.radius = shapeRadius;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(colorA, 0f), new GradientColorKey(colorB, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var sizeOverLife = ps.sizeOverLifetime;
                sizeOverLife.enabled = true;
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

                ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = mat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;

                go.AddComponent<VfxAutoDestroy>();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void WirePickupVfx(GameObject pickupVfx)
        {
            if (!File.Exists(PickupPrefabPath) || pickupVfx == null)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(PickupPrefabPath);
            try
            {
                CanPickupCollector collector = root.GetComponent<CanPickupCollector>();
                if (collector != null)
                {
                    SerializedObject so = new SerializedObject(collector);
                    SerializedProperty prop = so.FindProperty("pickupVfxPrefab");
                    if (prop != null)
                        prop.objectReferenceValue = pickupVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireEnemyDeathVfx(string prefabPath, GameObject deathVfx)
        {
            if (!File.Exists(prefabPath) || deathVfx == null)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                EnemyUnit unit = root.GetComponent<EnemyUnit>();
                if (unit != null)
                {
                    SerializedObject so = new SerializedObject(unit);
                    SerializedProperty prop = so.FindProperty("deathVfxPrefab");
                    if (prop != null)
                        prop.objectReferenceValue = deathVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireHorsemanVfx(GameObject horseDustVfx, GameObject deathVfx)
        {
            if (!File.Exists(HorsemanPrefabPath))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(HorsemanPrefabPath);
            try
            {
                HorsemanMount mount = root.GetComponent<HorsemanMount>();
                if (mount != null && horseDustVfx != null)
                {
                    SerializedObject so = new SerializedObject(mount);
                    SerializedProperty prop = so.FindProperty("mountDeathVfxPrefab");
                    if (prop != null)
                        prop.objectReferenceValue = horseDustVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                EnemyUnit unit = root.GetComponent<EnemyUnit>();
                if (unit != null && deathVfx != null)
                {
                    SerializedObject so = new SerializedObject(unit);
                    SerializedProperty prop = so.FindProperty("deathVfxPrefab");
                    if (prop != null)
                        prop.objectReferenceValue = deathVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, HorsemanPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeFireballPrefab(GameObject impactVfx, Material trailMat, Material emberMat)
        {
            if (!File.Exists(FireballPrefabPath))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(FireballPrefabPath);
            try
            {
                FireballProjectile proj = root.GetComponent<FireballProjectile>();
                if (proj != null && impactVfx != null)
                {
                    SerializedObject so = new SerializedObject(proj);
                    SerializedProperty prop = so.FindProperty("impactVfxPrefab");
                    if (prop != null)
                        prop.objectReferenceValue = impactVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Transform oldTrail = root.transform.Find("FireTrailVfx");
                if (oldTrail != null)
                    Object.DestroyImmediate(oldTrail.gameObject);

                GameObject trailGo = new GameObject("FireTrailVfx");
                trailGo.transform.SetParent(root.transform, false);
                trailGo.transform.localPosition = Vector3.zero;

                TrailRenderer tr = trailGo.AddComponent<TrailRenderer>();
                tr.time = 0.28f;
                tr.startWidth = 0.34f;
                tr.endWidth = 0.02f;
                tr.minVertexDistance = 0.06f;
                tr.sharedMaterial = trailMat;
                tr.shadowCastingMode = ShadowCastingMode.Off;
                tr.receiveShadows = false;

                Gradient trailGrad = new Gradient();
                trailGrad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.92f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.36f, 0.08f), 0.7f), new GradientColorKey(new Color(0.8f, 0.12f, 0.02f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.45f), new GradientAlphaKey(0f, 1f) });
                tr.colorGradient = trailGrad;

                ParticleSystem emberPs = trailGo.AddComponent<ParticleSystem>();
                var main = emberPs.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
                main.startColor = new Color(1f, 0.55f, 0.12f, 0.95f);
                main.maxParticles = 24;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = emberPs.emission;
                emission.enabled = true;
                emission.rateOverTime = 26f;

                var shape = emberPs.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.14f;

                ParticleSystemRenderer psr = trailGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = emberMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;

                PrefabUtility.SaveAsPrefabAsset(root, FireballPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material EnsureParticleMaterial(string matPath, string shaderName, bool isAdditive)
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

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkleTexPath);
            if (tex != null)
                mat.SetTexture("_BaseMap", tex);

            mat.SetColor("_BaseColor", isAdditive ? new Color(1.25f, 1.25f, 1.25f, 1f) : new Color(0.95f, 0.95f, 0.95f, 0.85f));
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", isAdditive ? 2f : 0f); // Additive or Alpha
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", isAdditive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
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
