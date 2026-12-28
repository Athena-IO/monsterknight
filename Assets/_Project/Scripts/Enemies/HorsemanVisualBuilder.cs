#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.Enemies.Editor
{
    /// <summary>
    /// Builds NPC_Rider.prefab (Skeleton_Warrior) and upgrades NPC_Horseman.prefab with the
    /// ithappy Horse_001 mount, mounted Skeleton_Warrior rider, Animators, and HitFlashFeedback.
    /// </summary>
    [InitializeOnLoad]
    public static class HorsemanVisualBuilder
    {
        private const string BasicPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab";
        private const string HorsemanPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab";
        private const string RiderPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Rider.prefab";

        private const string HorseFbxPath = "Assets/ithappy/Animals_FREE/Meshes/Horse_001.fbx";
        private const string HorseIdleAnimPath = "Assets/ithappy/Animals_FREE/Animations/Other_Animations/Horse_001_idle.anim";
        private const string HorseRunAnimPath = "Assets/ithappy/Animals_FREE/Animations/Other_Animations/Horse_001_run.anim";
        private const string HorseControllerPath = "Assets/_Project/Prefabs/Enemies/AC_HorseMount.controller";

        private const string WarriorFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Characters/Skeleton_Warrior.fbx";
        private const string BladeFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Weapons/Skeleton_Blade.fbx";
        private const string ShieldFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Weapons/Skeleton_Shield_Small_A.fbx";
        private const string WarriorControllerPath = "Assets/_Project/Prefabs/Enemies/AC_SkeletonWarrior.controller";
        private const string RiderStatsPath = "Assets/_Project/Data/Enemies/EnemyStats_Rider.asset";

        private const float TargetHorseTotalHeight = 2.05f;
        private const float TargetStandingWarriorHeight = 1.95f;
        private const float MountedWarriorScaleRatio = 0.88f;

        static HorsemanVisualBuilder()
        {
            EditorApplication.delayCall += EnsureBuiltOnce;
        }

        private static void EnsureBuiltOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(RiderPrefabPath) && File.Exists(HorseControllerPath))
                return;

            RebuildHorsemanAndRider();
        }

        /// <summary>
        /// Builds NPC_Rider.prefab and upgrades NPC_Horseman.prefab with 3D Horse + Skeleton_Warrior.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Upgrade Horseman & Rider Prefabs")]
        public static void RebuildHorsemanAndRider()
        {
            if (!File.Exists(HorseFbxPath) || !File.Exists(WarriorFbxPath))
            {
                Debug.LogWarning("[HorsemanVisualBuilder] Horse_001.fbx or Skeleton_Warrior.fbx not found yet.");
                return;
            }

            EnsureHorseImportSettings();
            EnsureWarriorLoopSettings();

            AnimatorController horseController = BuildHorseController();
            AnimatorController warriorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(WarriorControllerPath);
            if (warriorController == null)
            {
                warriorController = BuildWarriorController();
            }

            BuildOrUpgradeRiderPrefab(warriorController);
            UpgradeHorsemanPrefab(horseController, warriorController);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HorsemanVisualBuilder] Built NPC_Rider (Skeleton_Warrior) & upgraded NPC_Horseman (ithappy Horse + Skeleton_Warrior).");
        }

        private static void EnsureHorseImportSettings()
        {
            ModelImporter importer = AssetImporter.GetAtPath(HorseFbxPath) as ModelImporter;
            if (importer != null && importer.addCollider)
            {
                importer.addCollider = false;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureWarriorLoopSettings()
        {
            ModelImporter importer = AssetImporter.GetAtPath(WarriorFbxPath) as ModelImporter;
            if (importer == null)
                return;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            bool modified = false;
            for (int i = 0; i < clips.Length; i++)
            {
                string n = clips[i].name;
                bool shouldLoop =
                    n.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Running", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Walking", StringComparison.OrdinalIgnoreCase) >= 0;

                if (shouldLoop && !clips[i].loopTime)
                {
                    clips[i].loopTime = true;
                    modified = true;
                }
            }

            if (modified)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        private static AnimatorController BuildHorseController()
        {
            AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HorseIdleAnimPath);
            AnimationClip runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HorseRunAnimPath);

            if (File.Exists(HorseControllerPath))
                AssetDatabase.DeleteAsset(HorseControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(HorseControllerPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip != null ? runClip : idleClip;

            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            toRun.hasExitTime = false;
            toRun.duration = 0.12f;

            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.12f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorController BuildWarriorController()
        {
            List<AnimationClip> clips = new List<AnimationClip>();
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(WarriorFbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    clips.Add(clip);
            }

            AnimationClip idleClip = FindClip(clips, new[] { "Idle_B", "Idle_Combat", "Idle" }, "Idle");
            AnimationClip moveClip = FindClip(clips, new[] { "Running_A", "Running_B", "Walking_A" }, "Run", "Walk");
            AnimationClip attackClip = FindClip(clips, new[] { "1H_Melee_Attack_Slice_Horizontal", "1H_Melee_Attack_Chop", "Melee_Attack" }, "Attack");

            if (File.Exists(WarriorControllerPath))
                AssetDatabase.DeleteAsset(WarriorControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(WarriorControllerPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState moveState = sm.AddState("Run");
            moveState.motion = moveClip != null ? moveClip : idleClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip != null ? attackClip : idleClip;

            AnimatorStateTransition toMove = idleState.AddTransition(moveState);
            toMove.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            toMove.hasExitTime = false;
            toMove.duration = 0.12f;

            AnimatorStateTransition toIdle = moveState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.12f;

            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.08f;
            anyToAttack.canTransitionToSelf = true;

            AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.85f;
            attackToIdle.duration = 0.12f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip FindClip(List<AnimationClip> clips, string[] exactCandidates, params string[] fallbackKeywords)
        {
            foreach (string candidate in exactCandidates)
            {
                foreach (AnimationClip c in clips)
                {
                    if (string.Equals(c.name, candidate, StringComparison.OrdinalIgnoreCase))
                        return c;
                }
            }

            foreach (string kw in fallbackKeywords)
            {
                foreach (AnimationClip c in clips)
                {
                    if (c.name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                        return c;
                }
            }

            return clips.Count > 0 ? clips[0] : null;
        }

        private static void BuildOrUpgradeRiderPrefab(AnimatorController warriorController)
        {
            if (!File.Exists(BasicPrefabPath))
                return;

            if (!File.Exists(RiderPrefabPath))
            {
                AssetDatabase.CopyAsset(BasicPrefabPath, RiderPrefabPath);
            }

            GameObject warriorAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WarriorFbxPath);
            EnemyStats riderStats = AssetDatabase.LoadAssetAtPath<EnemyStats>(RiderStatsPath);
            if (warriorAsset == null)
                return;

            float warriorScale = MeasureScaleToHeight(warriorAsset, TargetStandingWarriorHeight);
            GameObject root = PrefabUtility.LoadPrefabContents(RiderPrefabPath);

            try
            {
                root.name = "NPC_Rider";

                Transform visualTf = root.transform.Find("Visual");
                if (visualTf == null)
                {
                    GameObject vGo = new GameObject("Visual");
                    visualTf = vGo.transform;
                    visualTf.SetParent(root.transform, false);
                }

                visualTf.localPosition = Vector3.zero;
                visualTf.localRotation = Quaternion.identity;
                visualTf.localScale = Vector3.one;

                for (int i = visualTf.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(visualTf.GetChild(i).gameObject);

                GameObject warriorInst = PrefabUtility.InstantiatePrefab(warriorAsset, visualTf) as GameObject;
                if (warriorInst != null)
                {
                    warriorInst.name = "Skeleton_Warrior";
                    warriorInst.transform.localPosition = Vector3.zero;
                    warriorInst.transform.localRotation = Quaternion.identity;
                    warriorInst.transform.localScale = Vector3.one * warriorScale;

                    AttachWeaponToSlot(warriorInst.transform, BladeFbxPath, new[] { "handslot.r", "RightHand", "hand.r" });
                    AttachWeaponToSlot(warriorInst.transform, ShieldFbxPath, new[] { "handslot.l", "LeftHand", "hand.l" });

                    StripCollidersSafe(warriorInst);

                    Animator anim = warriorInst.GetComponent<Animator>();
                    if (anim == null)
                        anim = warriorInst.AddComponent<Animator>();
                    anim.runtimeAnimatorController = warriorController;
                    anim.applyRootMotion = false;
                }

                if (riderStats != null)
                {
                    EnemyUnit unit = root.GetComponent<EnemyUnit>();
                    if (unit != null)
                    {
                        SerializedObject soUnit = new SerializedObject(unit);
                        SerializedProperty statsProp = soUnit.FindProperty("stats");
                        if (statsProp != null)
                            statsProp.objectReferenceValue = riderStats;
                        soUnit.ApplyModifiedPropertiesWithoutUndo();
                    }

                    LootDropper dropper = root.GetComponent<LootDropper>();
                    if (dropper != null)
                    {
                        SerializedObject soDrop = new SerializedObject(dropper);
                        SerializedProperty statsProp = soDrop.FindProperty("enemyStats");
                        if (statsProp != null)
                            statsProp.objectReferenceValue = riderStats;
                        soDrop.ApplyModifiedPropertiesWithoutUndo();
                    }

                    HealthComponent health = root.GetComponent<HealthComponent>();
                    if (health != null)
                    {
                        SerializedObject soHealth = new SerializedObject(health);
                        SerializedProperty hpProp = soHealth.FindProperty("maxHp");
                        if (hpProp != null)
                            hpProp.floatValue = riderStats.maxHp;
                        soHealth.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                HitFlashFeedback flash = root.GetComponent<HitFlashFeedback>();
                if (flash != null)
                {
                    WireHitFlash(flash, visualTf.GetComponentsInChildren<Renderer>(true));
                }

                EnemyAnimatorDriver driver = root.GetComponent<EnemyAnimatorDriver>();
                if (driver == null)
                    driver = root.AddComponent<EnemyAnimatorDriver>();

                Animator assignedAnim = visualTf.GetComponentInChildren<Animator>(true);
                SerializedObject soDriver = new SerializedObject(driver);
                SerializedProperty animProp = soDriver.FindProperty("animator");
                if (animProp != null)
                    animProp.objectReferenceValue = assignedAnim;
                SerializedProperty secProp = soDriver.FindProperty("secondaryAnimator");
                if (secProp != null)
                    secProp.objectReferenceValue = null;
                soDriver.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, RiderPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeHorsemanPrefab(AnimatorController horseController, AnimatorController warriorController)
        {
            if (!File.Exists(HorsemanPrefabPath))
                return;

            GameObject horseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HorseFbxPath);
            GameObject warriorAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WarriorFbxPath);
            GameObject riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiderPrefabPath);
            if (horseAsset == null || warriorAsset == null)
                return;

            float horseScale = MeasureScaleToHeight(horseAsset, TargetHorseTotalHeight);
            float riderStandingScale = MeasureScaleToHeight(warriorAsset, TargetStandingWarriorHeight);
            float mountedRiderScale = riderStandingScale * MountedWarriorScaleRatio;

            GameObject root = PrefabUtility.LoadPrefabContents(HorsemanPrefabPath);

            try
            {
                // Strip placeholder blocks.
                foreach (string ph in new[] { "HorseBody", "HorseHead", "RiderUpperVisual", "RiderVisor", "MountVisual", "RiderVisual" })
                {
                    Transform existing = root.transform.Find(ph);
                    if (existing != null)
                        UnityEngine.Object.DestroyImmediate(existing.gameObject);
                }

                GameObject mountVisualGo = new GameObject("MountVisual");
                mountVisualGo.transform.SetParent(root.transform, false);
                mountVisualGo.transform.localPosition = Vector3.zero;
                mountVisualGo.transform.localRotation = Quaternion.identity;
                mountVisualGo.transform.localScale = Vector3.one;

                Animator horseAnimator = null;
                GameObject horseInst = PrefabUtility.InstantiatePrefab(horseAsset, mountVisualGo.transform) as GameObject;
                if (horseInst != null)
                {
                    horseInst.name = "Horse_001";
                    horseInst.transform.localPosition = Vector3.zero;
                    horseInst.transform.localRotation = Quaternion.identity;
                    horseInst.transform.localScale = Vector3.one * horseScale;

                    StripCollidersSafe(horseInst);

                    horseAnimator = horseInst.GetComponent<Animator>();
                    if (horseAnimator == null)
                        horseAnimator = horseInst.AddComponent<Animator>();
                    horseAnimator.runtimeAnimatorController = horseController;
                    horseAnimator.applyRootMotion = false;
                }

                // Mount Skeleton_Warrior cleanly atop the horse saddle.
                GameObject riderVisualGo = new GameObject("RiderVisual");
                riderVisualGo.transform.SetParent(mountVisualGo.transform, false);
                riderVisualGo.transform.localPosition = new Vector3(0f, 1.34f, -0.08f);
                riderVisualGo.transform.localRotation = Quaternion.identity;
                riderVisualGo.transform.localScale = Vector3.one;

                Animator riderAnimator = null;
                GameObject riderInst = PrefabUtility.InstantiatePrefab(warriorAsset, riderVisualGo.transform) as GameObject;
                if (riderInst != null)
                {
                    riderInst.name = "Skeleton_Warrior_Mounted";
                    riderInst.transform.localPosition = Vector3.zero;
                    riderInst.transform.localRotation = Quaternion.identity;
                    riderInst.transform.localScale = Vector3.one * mountedRiderScale;

                    AttachWeaponToSlot(riderInst.transform, BladeFbxPath, new[] { "handslot.r", "RightHand", "hand.r" });
                    AttachWeaponToSlot(riderInst.transform, ShieldFbxPath, new[] { "handslot.l", "LeftHand", "hand.l" });
                    StripCollidersSafe(riderInst);

                    riderAnimator = riderInst.GetComponent<Animator>();
                    if (riderAnimator == null)
                        riderAnimator = riderInst.AddComponent<Animator>();
                    riderAnimator.runtimeAnimatorController = warriorController;
                    riderAnimator.applyRootMotion = false;
                }

                HitFlashFeedback flash = root.GetComponent<HitFlashFeedback>();
                if (flash != null)
                {
                    WireHitFlash(flash, mountVisualGo.GetComponentsInChildren<Renderer>(true));
                }

                EnemyMeleeAttack melee = root.GetComponent<EnemyMeleeAttack>();
                if (melee != null)
                {
                    SerializedObject soMelee = new SerializedObject(melee);
                    SerializedProperty vrProp = soMelee.FindProperty("visualRoot");
                    if (vrProp != null)
                        vrProp.objectReferenceValue = mountVisualGo.transform;
                    SerializedProperty vtProp = soMelee.FindProperty("visorTransform");
                    if (vtProp != null)
                        vtProp.objectReferenceValue = null;
                    soMelee.ApplyModifiedPropertiesWithoutUndo();
                }

                HorsemanMount mount = root.GetComponent<HorsemanMount>();
                if (mount != null && riderPrefab != null)
                {
                    SerializedObject soMount = new SerializedObject(mount);
                    SerializedProperty rpProp = soMount.FindProperty("riderPrefab");
                    if (rpProp != null)
                        rpProp.objectReferenceValue = riderPrefab;
                    SerializedProperty rsProp = soMount.FindProperty("riderScale");
                    if (rsProp != null)
                        rsProp.vector3Value = new Vector3(1.05f, 1.08f, 1.05f);
                    soMount.ApplyModifiedPropertiesWithoutUndo();
                }

                EnemyAnimatorDriver driver = root.GetComponent<EnemyAnimatorDriver>();
                if (driver == null)
                    driver = root.AddComponent<EnemyAnimatorDriver>();

                SerializedObject soDriver = new SerializedObject(driver);
                SerializedProperty animProp = soDriver.FindProperty("animator");
                if (animProp != null)
                    animProp.objectReferenceValue = horseAnimator;
                SerializedProperty secProp = soDriver.FindProperty("secondaryAnimator");
                if (secProp != null)
                    secProp.objectReferenceValue = riderAnimator;
                soDriver.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, HorsemanPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireHitFlash(HitFlashFeedback flash, Renderer[] renderers)
        {
            SerializedObject soFlash = new SerializedObject(flash);
            SerializedProperty rendProp = soFlash.FindProperty("targetRenderers");
            rendProp.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
                rendProp.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];

            SerializedProperty colorProp = soFlash.FindProperty("flashColor");
            if (colorProp != null)
                colorProp.colorValue = new Color(1f, 0.18f, 0.18f, 1f);

            soFlash.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AttachWeaponToSlot(Transform skeletonRoot, string weaponFbxPath, string[] slotNames)
        {
            GameObject weaponAsset = AssetDatabase.LoadAssetAtPath<GameObject>(weaponFbxPath);
            if (weaponAsset == null)
                return;

            Transform slot = FindChildRecursive(skeletonRoot, slotNames);
            if (slot == null)
                return;

            GameObject weaponInst = PrefabUtility.InstantiatePrefab(weaponAsset, slot) as GameObject;
            if (weaponInst == null)
                return;

            weaponInst.transform.localPosition = Vector3.zero;
            weaponInst.transform.localRotation = Quaternion.identity;
            weaponInst.transform.localScale = Vector3.one;
            StripCollidersSafe(weaponInst);
        }

        private static void StripCollidersSafe(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            if (cols.Length == 0)
                return;

            if (PrefabUtility.IsPartOfPrefabInstance(go))
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c != null)
                    UnityEngine.Object.DestroyImmediate(c);
            }
        }

        private static Transform FindChildRecursive(Transform parent, string[] candidateNames)
        {
            foreach (string candidate in candidateNames)
            {
                if (string.Equals(parent.name, candidate, StringComparison.OrdinalIgnoreCase))
                    return parent;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), candidateNames);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static float MeasureScaleToHeight(GameObject modelAsset, float targetHeight)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject inst = null;
            try
            {
                inst = PrefabUtility.InstantiatePrefab(modelAsset, previewScene) as GameObject;
                if (inst == null)
                    return 1f;

                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;

                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hasBounds)
                    {
                        combined = r.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(r.bounds);
                    }
                }

                if (!hasBounds || combined.size.y <= 0.1f)
                    return 1f;

                return Mathf.Clamp(targetHeight / combined.size.y, 0.35f, 2.5f);
            }
            finally
            {
                if (inst != null)
                    UnityEngine.Object.DestroyImmediate(inst);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
#endif
