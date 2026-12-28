#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using MonsterKnight.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.Enemies.Editor
{
    /// <summary>
    /// Replaces capsule placeholders on NPC_Basic.prefab and NPC_Ranged.prefab with
    /// normalized KayKit Skeleton models, hand-held weapons, HitFlash renderers, and looping AnimatorControllers.
    /// </summary>
    [InitializeOnLoad]
    public static class SkeletonNpcVisualBuilder
    {
        private const string BasicPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab";
        private const string RangedPrefabPath = "Assets/_Project/Prefabs/Enemies/NPC_Ranged.prefab";

        private const string WarriorFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Characters/Skeleton_Warrior.fbx";
        private const string MinionFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Characters/Skeleton_Minion.fbx";
        private const string MageFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Characters/Skeleton_Mage.fbx";
        private const string BladeFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Weapons/Skeleton_Blade.fbx";
        private const string StaffFbxPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Weapons/Skeleton_Staff.fbx";

        private const string MinionControllerPath = "Assets/_Project/Prefabs/Enemies/AC_SkeletonMinion.controller";
        private const string WarriorControllerPath = "Assets/_Project/Prefabs/Enemies/AC_SkeletonWarrior.controller";
        private const string MageControllerPath = "Assets/_Project/Prefabs/Enemies/AC_SkeletonMage.controller";

        private const float TargetNpcHeight = 1.90f;

        static SkeletonNpcVisualBuilder()
        {
            EditorApplication.delayCall += EnsureBuiltOnce;
        }

        private static void EnsureBuiltOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (File.Exists(MinionControllerPath) && File.Exists(MageControllerPath))
                return;

            RebuildBasicAndRangedSkeletons();
        }

        /// <summary>
        /// Rebuilds NPC_Basic (Skeleton_Minion) and NPC_Ranged (Skeleton_Mage) with KayKit Skeleton models, weapons, and Animators.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Upgrade Basic & Ranged NPC Skeletons")]
        public static void RebuildBasicAndRangedSkeletons()
        {
            if (!File.Exists(MinionFbxPath) || !File.Exists(MageFbxPath))
            {
                Debug.LogWarning("[SkeletonNpcVisualBuilder] KayKit Skeleton FBX files not found yet.");
                return;
            }

            EnsureLoopingClipSettings(MinionFbxPath);
            EnsureLoopingClipSettings(MageFbxPath);
            if (File.Exists(WarriorFbxPath))
                EnsureLoopingClipSettings(WarriorFbxPath);

            AnimatorController minionController = BuildSkeletonController(
                MinionFbxPath,
                MinionControllerPath,
                new[] { "Idle_B", "Idle_Combat", "Idle" },
                new[] { "Running_A", "Running_B", "Walking_A", "Walking_B" },
                new[] { "1H_Melee_Attack_Slice_Horizontal", "1H_Melee_Attack_Chop", "2H_Melee_Attack_Slice", "Melee_Attack" });

            AnimatorController mageController = BuildSkeletonController(
                MageFbxPath,
                MageControllerPath,
                new[] { "Idle_B", "Idle_Combat", "Idle" },
                new[] { "Running_A", "Running_B", "Walking_A", "Walking_B" },
                new[] { "Spellcast_Shoot", "Spellcasting", "1H_Ranged_Shoot", "Spellcast_Long", "Spellcast_Raise" });

            UpgradeNpcPrefab(
                BasicPrefabPath,
                MinionFbxPath,
                BladeFbxPath,
                null,
                minionController,
                stripPlaceholderNames: new[] { "Visor" },
                isRanged: false);

            UpgradeNpcPrefab(
                RangedPrefabPath,
                MageFbxPath,
                StaffFbxPath,
                null,
                mageController,
                stripPlaceholderNames: new[] { "Visor", "CasterCrown" },
                isRanged: true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SkeletonNpcVisualBuilder] Upgraded NPC_Basic (Skeleton_Minion) & NPC_Ranged (Skeleton_Mage) with Animators and HitFlash.");
        }

        private static void EnsureLoopingClipSettings(string fbxPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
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

        private static AnimatorController BuildSkeletonController(
            string fbxPath,
            string controllerPath,
            string[] idleCandidates,
            string[] moveCandidates,
            string[] attackCandidates)
        {
            List<AnimationClip> clips = LoadEmbeddedClips(fbxPath);
            AnimationClip idleClip = FindClip(clips, idleCandidates, "Idle");
            AnimationClip moveClip = FindClip(clips, moveCandidates, "Run", "Walk");
            AnimationClip attackClip = FindClip(clips, attackCandidates, "Attack", "Spell", "Shoot");

            if (File.Exists(controllerPath))
                AssetDatabase.DeleteAsset(controllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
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

        private static List<AnimationClip> LoadEmbeddedClips(string fbxPath)
        {
            List<AnimationClip> result = new List<AnimationClip>();
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (UnityEngine.Object obj in assets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    result.Add(clip);
            }
            return result;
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

        private static void UpgradeNpcPrefab(
            string prefabPath,
            string modelFbxPath,
            string rightWeaponFbxPath,
            string leftShieldFbxPath,
            AnimatorController controller,
            string[] stripPlaceholderNames,
            bool isRanged)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelFbxPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[SkeletonNpcVisualBuilder] Missing model at {modelFbxPath}");
                return;
            }

            float normalizedScale = MeasureScaleToHeight(modelAsset, TargetNpcHeight);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            try
            {
                foreach (string phName in stripPlaceholderNames)
                {
                    Transform ph = root.transform.Find(phName);
                    if (ph != null)
                        UnityEngine.Object.DestroyImmediate(ph.gameObject);
                }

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

                MeshRenderer oldMr = visualTf.GetComponent<MeshRenderer>();
                if (oldMr != null)
                    UnityEngine.Object.DestroyImmediate(oldMr);
                MeshFilter oldMf = visualTf.GetComponent<MeshFilter>();
                if (oldMf != null)
                    UnityEngine.Object.DestroyImmediate(oldMf);

                for (int i = visualTf.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(visualTf.GetChild(i).gameObject);

                GameObject modelInstance = PrefabUtility.InstantiatePrefab(modelAsset, visualTf) as GameObject;
                if (modelInstance != null)
                {
                    modelInstance.name = Path.GetFileNameWithoutExtension(modelFbxPath);
                    modelInstance.transform.localPosition = Vector3.zero;
                    modelInstance.transform.localRotation = Quaternion.identity;
                    modelInstance.transform.localScale = Vector3.one * normalizedScale;

                    AttachWeaponToSlot(modelInstance.transform, rightWeaponFbxPath, new[] { "handslot.r", "RightHand", "hand.r" });
                    if (!string.IsNullOrEmpty(leftShieldFbxPath))
                    {
                        AttachWeaponToSlot(modelInstance.transform, leftShieldFbxPath, new[] { "handslot.l", "LeftHand", "hand.l" });
                    }

                    foreach (Collider col in modelInstance.GetComponentsInChildren<Collider>(true))
                        UnityEngine.Object.DestroyImmediate(col);

                    Animator anim = modelInstance.GetComponent<Animator>();
                    if (anim == null)
                        anim = modelInstance.AddComponent<Animator>();

                    anim.runtimeAnimatorController = controller;
                    anim.applyRootMotion = false;
                }

                // Wire HitFlashFeedback onto all new renderers with vivid crimson-red flash (readable on textured bones).
                HitFlashFeedback hitFlash = root.GetComponent<HitFlashFeedback>();
                if (hitFlash != null)
                {
                    Renderer[] renderers = visualTf.GetComponentsInChildren<Renderer>(true);
                    SerializedObject soFlash = new SerializedObject(hitFlash);
                    SerializedProperty rendProp = soFlash.FindProperty("targetRenderers");
                    rendProp.arraySize = renderers.Length;
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        rendProp.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                    }

                    SerializedProperty colorProp = soFlash.FindProperty("flashColor");
                    if (colorProp != null)
                    {
                        colorProp.colorValue = new Color(1f, 0.18f, 0.18f, 1f);
                    }

                    soFlash.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!isRanged)
                {
                    EnemyMeleeAttack melee = root.GetComponent<EnemyMeleeAttack>();
                    if (melee != null)
                    {
                        SerializedObject soMelee = new SerializedObject(melee);
                        SerializedProperty vrProp = soMelee.FindProperty("visualRoot");
                        if (vrProp != null)
                            vrProp.objectReferenceValue = visualTf;
                        SerializedProperty vtProp = soMelee.FindProperty("visorTransform");
                        if (vtProp != null)
                            vtProp.objectReferenceValue = null;
                        soMelee.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                EnemyAnimatorDriver animDriver = root.GetComponent<EnemyAnimatorDriver>();
                if (animDriver == null)
                    animDriver = root.AddComponent<EnemyAnimatorDriver>();

                Animator assignedAnim = visualTf.GetComponentInChildren<Animator>(true);
                SerializedObject soDriver = new SerializedObject(animDriver);
                SerializedProperty animProp = soDriver.FindProperty("animator");
                if (animProp != null)
                    animProp.objectReferenceValue = assignedAnim;
                soDriver.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AttachWeaponToSlot(Transform skeletonRoot, string weaponFbxPath, string[] slotNames)
        {
            if (string.IsNullOrEmpty(weaponFbxPath))
                return;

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

            foreach (Collider col in weaponInst.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);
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
                    return 0.72f;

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
                    return 0.72f;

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
