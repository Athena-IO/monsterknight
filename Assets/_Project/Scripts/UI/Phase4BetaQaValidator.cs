#if UNITY_EDITOR
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using MonsterKnight.Upgrades;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Runs an automated integrity audit across all Phase 4 Track B prefabs, ScriptableObjects,
    /// audio assets, VFX wiring, and UI_Sandbox.unity before live playtest verification (KM-P4-T18).
    /// </summary>
    public static class Phase4BetaQaValidator
    {
        [MenuItem("MonsterKnight/Phase 4/Run Beta Track B QA Validator")]
        public static void RunValidation()
        {
            int missingScripts = 0;
            int assetErrors = 0;

            string[] trackBPrefabFolders =
            {
                "Assets/_Project/Prefabs/Enemies",
                "Assets/_Project/Prefabs/Pickups",
                "Assets/_Project/Prefabs/UI",
                "Assets/_Project/Prefabs/VFX"
            };

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", trackBPrefabFolders);
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError($"[Phase4BetaQA] Could not load prefab: {path}");
                    assetErrors++;
                    continue;
                }

                missingScripts += CountMissingScriptsRecursive(prefab, path);
            }

            // Check Upgrade Cards (icons + Must placeholder audit)
            string[] cardGuids = AssetDatabase.FindAssets("t:UpgradeCardData", new[] { "Assets/_Project/Data/Upgrades" });
            foreach (string guid in cardGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UpgradeCardData card = AssetDatabase.LoadAssetAtPath<UpgradeCardData>(path);
                if (card == null) { assetErrors++; continue; }

                if (card.canIcon == null || card.cardIcon == null)
                {
                    Debug.LogError($"[Phase4BetaQA] Card missing sprite icon: {path}", card);
                    assetErrors++;
                }

                if (card.isReservedPlaceholder && card.statType != UpgradeStatType.SpecialAbility)
                {
                    Debug.LogError($"[Phase4BetaQA] Non-Special card still flagged placeholder: {path}", card);
                    assetErrors++;
                }
            }

            // Check Shop Items (icons + Must placeholder audit)
            string[] shopGuids = AssetDatabase.FindAssets("t:ShopItemData", new[] { "Assets/_Project/Data/Shop" });
            foreach (string guid in shopGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
                if (item == null) { assetErrors++; continue; }

                if (item.canIcon == null || item.itemIcon == null)
                {
                    Debug.LogError($"[Phase4BetaQA] Shop item missing sprite icon: {path}", item);
                    assetErrors++;
                }

                if (item.isReservedPlaceholder && item.statType != UpgradeStatType.SpecialAbility)
                {
                    Debug.LogError($"[Phase4BetaQA] Non-Special shop item still flagged placeholder: {path}", item);
                    assetErrors++;
                }
            }

            // Check VFX + 3D NPC + Pickup wiring
            assetErrors += CheckPrefabComponent<CanPickupCollector>("Assets/_Project/Prefabs/Pickups/Pickup_MonsterCan_Classic.prefab", "pickupVfxPrefab");
            assetErrors += CheckPrefabComponent<EnemyUnit>("Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab", "deathVfxPrefab");
            assetErrors += CheckPrefabComponent<EnemyUnit>("Assets/_Project/Prefabs/Enemies/NPC_Ranged.prefab", "deathVfxPrefab");
            assetErrors += CheckPrefabComponent<FireballProjectile>("Assets/_Project/Prefabs/Enemies/Projectile_Fireball.prefab", "impactVfxPrefab");
            assetErrors += CheckPrefabComponent<HorsemanMount>("Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab", "mountDeathVfxPrefab");

            // Check Audio prefabs clips
            assetErrors += CheckPrefabComponent<MusicManager>("Assets/_Project/Prefabs/UI/MusicManager.prefab", "lobbyClip", "wavesClip", "pvpBossClip");
            assetErrors += CheckPrefabComponent<UiSfxPlayer>("Assets/_Project/Prefabs/UI/UiSfxPlayer.prefab", "clickClip", "cardPickClip", "shopBuyClip", "errorBuzzClip", "countdownTickClip", "fightHornClip", "victoryClip");

            // Check active scene if UI_Sandbox
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path == "Assets/_Project/Scenes/UI_Sandbox.unity")
            {
                foreach (GameObject root in activeScene.GetRootGameObjects())
                {
                    missingScripts += CountMissingScriptsRecursive(root, $"UI_Sandbox/{root.name}");
                }
            }
            else
            {
                Debug.LogWarning("[Phase4BetaQA] Open Assets/_Project/Scenes/UI_Sandbox.unity to also scan scene GameObjects.");
            }

            if (missingScripts == 0 && assetErrors == 0)
            {
                Debug.Log($"[Phase4BetaQA] PASS: Audited {prefabGuids.Length} Track B prefabs, {cardGuids.Length} cards, {shopGuids.Length} shop items | MissingScripts=0 | AssetErrors=0");
            }
            else
            {
                Debug.LogError($"[Phase4BetaQA] FAIL: MissingScripts={missingScripts}, AssetErrors={assetErrors}");
            }
        }

        private static int CountMissingScriptsRecursive(GameObject root, string contextPath)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            if (count > 0)
            {
                Debug.LogError($"[Phase4BetaQA] {count} Missing Script(s) on {contextPath}/{root.name}", root);
            }

            foreach (Transform child in root.transform)
            {
                count += CountMissingScriptsRecursive(child.gameObject, $"{contextPath}/{root.name}");
            }

            return count;
        }

        private static int CheckPrefabComponent<T>(string assetPath, params string[] requiredProperties) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogError($"[Phase4BetaQA] Missing prefab: {assetPath}");
                return 1;
            }

            T component = prefab.GetComponent<T>();
            if (component == null)
            {
                Debug.LogError($"[Phase4BetaQA] Missing component {typeof(T).Name} on {assetPath}", prefab);
                return 1;
            }

            int errors = 0;
            SerializedObject so = new SerializedObject(component);
            foreach (string propName in requiredProperties)
            {
                SerializedProperty prop = so.FindProperty(propName);
                if (prop == null)
                {
                    Debug.LogError($"[Phase4BetaQA] Missing serialized property '{propName}' on {typeof(T).Name} ({assetPath})", prefab);
                    errors++;
                }
                else if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                {
                    Debug.LogError($"[Phase4BetaQA] Unassigned '{propName}' on {typeof(T).Name} ({assetPath})", prefab);
                    errors++;
                }
            }

            return errors;
        }
    }
}
#endif
