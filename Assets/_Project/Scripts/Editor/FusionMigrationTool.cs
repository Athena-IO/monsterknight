#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Editor;
using Fusion.Photon.Realtime;
using MonsterKnight.Match;
using MonsterKnight.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.EditorTools
{
    /// <summary>
    /// One-click migration helper that upgrades Knight_FP.prefab and Main_Game.unity
    /// from Unity NGO / Relay components to Photon Fusion 2 (Shared Mode) components,
    /// wires RelayHostJoin.playerPrefab, rebuilds Fusion's Prefab Table, and verifies Build Settings.
    /// </summary>
    public static class FusionMigrationTool
    {
        private const string KnightPrefabPath = "Assets/_Project/Prefabs/Player/Knight_FP.prefab";
        private const string MainGameScenePath = "Assets/_Project/Scenes/Main_Game.unity";
        private const string LogPrefix = "[FusionMigration]";

        [MenuItem("MonsterKnight/Fusion 2/1. Migrate Knight_FP & Main_Game to Fusion 2")]
        public static void MigrateAll()
        {
            int fixedItems = 0;

            // 1. Migrate Knight_FP.prefab
            fixedItems += MigrateKnightPrefab();

            // 2. Ensure Main_Game.unity is in EditorBuildSettings (needed by SceneRef.FromIndex)
            fixedItems += EnsureSceneInBuildSettings(MainGameScenePath);

            // 3. Migrate active or Main_Game.unity scene
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != MainGameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogWarning($"{LogPrefix} Canceled opening {MainGameScenePath}.");
                    return;
                }

                activeScene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Single);
            }

            fixedItems += MigrateMainGameScene(activeScene);

            // 4. Rebuild Fusion Prefab Table & Save
            AssetDatabase.SaveAssets();
            NetworkProjectConfigUtilities.RebuildPrefabTable();
            AssetDatabase.SaveAssets();

            Debug.Log($"{LogPrefix} DONE: Migrated Knight_FP.prefab and Main_Game.unity to Photon Fusion 2! (Updated steps={fixedItems})");
        }

        [MenuItem("MonsterKnight/Fusion 2/2. Verify Fusion 2 Setup")]
        public static void VerifySetup()
        {
            int errors = 0;

            // Check AppId
            if (!PhotonAppSettings.TryGetGlobal(out PhotonAppSettings appSettings) ||
                string.IsNullOrWhiteSpace(appSettings.AppSettings.AppIdFusion))
            {
                Debug.LogError($"{LogPrefix} PhotonAppSettings.AppIdFusion is empty! Set it via Tools -> Fusion -> Realtime Settings.");
                errors++;
            }

            // Check Knight_FP.prefab
            GameObject knightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPrefabPath);
            if (knightPrefab == null)
            {
                Debug.LogError($"{LogPrefix} Missing {KnightPrefabPath}");
                errors++;
            }
            else
            {
                if (knightPrefab.GetComponent<NetworkObject>() == null)
                {
                    Debug.LogError($"{LogPrefix} Knight_FP.prefab is missing Fusion.NetworkObject.");
                    errors++;
                }

                if (knightPrefab.GetComponent<NetworkTransform>() == null)
                {
                    Debug.LogError($"{LogPrefix} Knight_FP.prefab is missing Fusion.NetworkTransform.");
                    errors++;
                }

                if (HasLegacyNgoOrMissingScripts(knightPrefab))
                {
                    Debug.LogError($"{LogPrefix} Knight_FP.prefab still has legacy Unity.Netcode or Missing scripts.");
                    errors++;
                }
            }

            // Check Main_Game.unity
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainGameScenePath)
            {
                Debug.LogWarning($"{LogPrefix} Open {MainGameScenePath} to verify scene objects.");
            }
            else
            {
                RelayHostJoin relay = UnityEngine.Object.FindFirstObjectByType<RelayHostJoin>(FindObjectsInactive.Include);
                if (relay == null)
                {
                    Debug.LogError($"{LogPrefix} Missing RelayHostJoin in Main_Game.unity.");
                    errors++;
                }
                else
                {
                    SerializedObject so = new SerializedObject(relay);
                    SerializedProperty prop = so.FindProperty("playerPrefab");
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        Debug.LogError($"{LogPrefix} RelayHostJoin.playerPrefab is not assigned in Main_Game.unity.");
                        errors++;
                    }
                }

                NetworkMatchManager matchMgr = UnityEngine.Object.FindFirstObjectByType<NetworkMatchManager>(FindObjectsInactive.Include);
                if (matchMgr == null || matchMgr.GetComponent<NetworkObject>() == null)
                {
                    Debug.LogError($"{LogPrefix} MatchManager in Main_Game.unity is missing Fusion.NetworkObject.");
                    errors++;
                }

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (HasLegacyNgoOrMissingScripts(root))
                    {
                        Debug.LogError($"{LogPrefix} Scene object '{root.name}' still contains legacy Unity.Netcode or Missing scripts.", root);
                        errors++;
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log($"{LogPrefix} VERIFY PASS: Photon Fusion 2 setup is clean and ready for testing!");
            }
            else
            {
                Debug.LogError($"{LogPrefix} VERIFY FAIL: {errors} issue(s) found.");
            }
        }

        private static int MigrateKnightPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(KnightPrefabPath);
            if (root == null)
            {
                Debug.LogError($"{LogPrefix} Could not load {KnightPrefabPath}");
                return 0;
            }

            try
            {
                int removed = RemoveLegacyNgoAndMissingScriptsRecursive(root);

                if (root.GetComponent<NetworkObject>() == null)
                {
                    root.AddComponent<NetworkObject>();
                }

                if (root.GetComponent<NetworkTransform>() == null)
                {
                    root.AddComponent<NetworkTransform>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, KnightPrefabPath);
                Debug.Log($"{LogPrefix} Updated {KnightPrefabPath} (removed {removed} legacy/missing components, ensured Fusion NetworkObject + NetworkTransform).");
                return 1;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int MigrateMainGameScene(Scene scene)
        {
            int changes = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                changes += RemoveLegacyNgoAndMissingScriptsRecursive(root);
            }

            // Ensure Fusion.NetworkObject on MatchManager
            NetworkMatchManager matchMgr = UnityEngine.Object.FindFirstObjectByType<NetworkMatchManager>(FindObjectsInactive.Include);
            if (matchMgr != null)
            {
                NetworkObject netObj = matchMgr.GetComponent<NetworkObject>();
                if (netObj == null)
                {
                    netObj = Undo.AddComponent<NetworkObject>(matchMgr.gameObject);
                    changes++;
                }

                netObj.Flags |= NetworkObjectFlags.MasterClientObject;
                netObj.Flags &= ~NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
                EditorUtility.SetDirty(netObj);
            }

            // Wire Knight_FP Fusion.NetworkObject onto RelayHostJoin.playerPrefab
            RelayHostJoin relay = UnityEngine.Object.FindFirstObjectByType<RelayHostJoin>(FindObjectsInactive.Include);
            GameObject knightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPrefabPath);
            NetworkObject knightNetObj = knightPrefab != null ? knightPrefab.GetComponent<NetworkObject>() : null;

            if (relay != null && knightNetObj != null)
            {
                SerializedObject so = new SerializedObject(relay);
                SerializedProperty prop = so.FindProperty("playerPrefab");
                if (prop != null && prop.objectReferenceValue != knightNetObj)
                {
                    prop.objectReferenceValue = knightNetObj;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(relay);
                    changes++;
                }
            }

            // Wire MainGameMatchFlowBridge references if needed
            MainGameMatchFlowBridge bridge = UnityEngine.Object.FindFirstObjectByType<MainGameMatchFlowBridge>(FindObjectsInactive.Include);
            if (bridge != null)
            {
                SerializedObject bso = new SerializedObject(bridge);
                AssignIfNull(bso, "relayHostJoin", relay);
                AssignIfNull(bso, "matchManager", matchMgr);
                AssignIfNull(bso, "duelCountdown", UnityEngine.Object.FindFirstObjectByType<PvPDuelCountdown>(FindObjectsInactive.Include));
                AssignIfNull(bso, "teleportController", UnityEngine.Object.FindFirstObjectByType<PvPTeleportController>(FindObjectsInactive.Include));
                AssignIfNull(bso, "duelEndHandler", UnityEngine.Object.FindFirstObjectByType<NetworkDuelEndHandler>(FindObjectsInactive.Include));
                AssignIfNull(bso, "rematchController", UnityEngine.Object.FindFirstObjectByType<NetworkRematchController>(FindObjectsInactive.Include));
                AssignIfNull(bso, "safeHubController", UnityEngine.Object.FindFirstObjectByType<PreDuelSafeHubController>(FindObjectsInactive.Include));
                AssignIfNull(bso, "bestOfThree", UnityEngine.Object.FindFirstObjectByType<BestOfThreeMatchTracker>(FindObjectsInactive.Include));
                if (bso.ApplyModifiedPropertiesWithoutUndo())
                {
                    EditorUtility.SetDirty(bridge);
                    changes++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return changes;
        }

        private static void AssignIfNull(SerializedObject so, string propName, UnityEngine.Object target)
        {
            if (target == null) return;
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.objectReferenceValue == null)
            {
                prop.objectReferenceValue = target;
            }
        }

        private static int EnsureSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                        return 1;
                    }
                    return 0;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            return 1;
        }

        private static int RemoveLegacyNgoAndMissingScriptsRecursive(GameObject root)
        {
            int removed = 0;
            Component[] components = root.GetComponents<Component>();
            for (int i = components.Length - 1; i >= 0; i--)
            {
                Component c = components[i];
                if (c == null) continue;
                string ns = c.GetType().Namespace;
                if (!string.IsNullOrEmpty(ns) && ns.StartsWith("Unity.Netcode", StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(c, allowDestroyingAssets: true);
                    removed++;
                }
            }

            removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);

            foreach (Transform child in root.transform)
            {
                removed += RemoveLegacyNgoAndMissingScriptsRecursive(child.gameObject);
            }

            return removed;
        }

        private static bool HasLegacyNgoOrMissingScripts(GameObject root)
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) > 0)
            {
                return true;
            }

            Component[] components = root.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component c = components[i];
                if (c == null) continue;
                string ns = c.GetType().Namespace;
                if (!string.IsNullOrEmpty(ns) && ns.StartsWith("Unity.Netcode", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            foreach (Transform child in root.transform)
            {
                if (HasLegacyNgoOrMissingScripts(child.gameObject))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
