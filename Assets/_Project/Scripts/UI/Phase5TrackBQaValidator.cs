#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using MonsterKnight.Combat;
using MonsterKnight.Core;
using MonsterKnight.Economy;
using MonsterKnight.Upgrades;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Automated QA & integrity validator for Phase 5 Track B (KM-P5-T14).
    /// Verifies all 4 Special Abilities, Draft 1-Purple rule, Shop Purple upgrade,
    /// Style Bible & Balance docs, UI prefabs, StatusEffectReceiver wiring on all NPCs,
    /// and UI_Sandbox.unity scene completeness with zero Missing Scripts.
    /// </summary>
    public static class Phase5TrackBQaValidator
    {
        private const string AbilitiesFolder = "Assets/_Project/Data/Abilities";
        private const string UpgradesFolder = "Assets/_Project/Data/Upgrades";
        private const string ShopFolder = "Assets/_Project/Data/Shop";
        private const string SandboxScenePath = "Assets/_Project/Scenes/UI_Sandbox.unity";
        private const string LogPrefix = "[Phase5TrackBQA]";

        [MenuItem("MonsterKnight/Phase 5/Run Phase 5 Track B QA Validator")]
        public static void RunStaticAudit()
        {
            int missingScripts = 0;
            int errors = 0;
            int warnings = 0;

            // 1. Validate 4 SpecialAbilitySpec assets (KM-P5-T01)
            Dictionary<SpecialAbilityType, SpecialAbilitySpec> abilities = ValidateAbilities(ref errors);

            // 2. Validate Draft Cards + 100x DraftCardSelector rule (KM-P5-T02, KM-P5-T05)
            ValidateDraftCardsAndSelector(abilities, ref errors);

            // 3. Validate Shop Items + Purple Burn (KM-P5-T03, KM-P5-T05)
            ValidateShopItems(ref errors);

            // 4. Validate STYLE_BIBLE.md & BALANCE_TABLE.md (KM-P5-T04, KM-P5-T11)
            ValidatePhase5Docs(ref errors);

            // 5. Validate Phase 5 UI Prefabs & BestFit polish (KM-P5-T06, T08, T10, T13)
            ValidateUiPrefabs(ref errors);

            // 6. Validate NPC StatusEffectReceiver wiring (KM-P5-T12)
            ValidateNpcStatusReceivers(ref errors);

            // 7. Scan all Track B prefabs for Missing Scripts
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
                    Debug.LogError($"{LogPrefix} Could not load prefab: {path}");
                    errors++;
                    continue;
                }

                missingScripts += CountMissingScriptsRecursive(prefab, path);
            }

            // 8. Validate active UI_Sandbox scene if open
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path == SandboxScenePath)
            {
                ValidateSandboxScene(activeScene, ref missingScripts, ref errors);
            }
            else
            {
                Debug.LogWarning($"{LogPrefix} Open {SandboxScenePath} to also validate scene GameObjects & wiring.");
                warnings++;
            }

            if (missingScripts == 0 && errors == 0)
            {
                Debug.Log(
                    $"{LogPrefix} PASS: Phase 5 Track B audit clean! Abilities={abilities.Count}/4 | " +
                    $"TrackBPrefabs={prefabGuids.Length} | MissingScripts=0 | Errors=0 | Warnings={warnings}");
            }
            else
            {
                Debug.LogError($"{LogPrefix} FAIL: MissingScripts={missingScripts}, Errors={errors}, Warnings={warnings}");
            }
        }

        [MenuItem("MonsterKnight/Phase 5/Run Phase 5 Runtime Smoke Test (Play Mode)")]
        public static void RunRuntimeSmokeTest()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError($"{LogPrefix} Enter Play Mode in {SandboxScenePath} first, then run Runtime Smoke Test.");
                return;
            }

            int errors = 0;

            // Verify live scene components are reachable with no null gaps
            DraftPanelUI draft = UnityEngine.Object.FindFirstObjectByType<DraftPanelUI>(FindObjectsInactive.Include);
            ShopPanelUI shop = UnityEngine.Object.FindFirstObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            ControlsHintOverlay hints = UnityEngine.Object.FindFirstObjectByType<ControlsHintOverlay>(FindObjectsInactive.Include);
            WaveSignpostUI signpost = UnityEngine.Object.FindFirstObjectByType<WaveSignpostUI>(FindObjectsInactive.Include);
            WinnerScreenUI winner = UnityEngine.Object.FindFirstObjectByType<WinnerScreenUI>(FindObjectsInactive.Include);
            WaitingForOpponentUI waiting = UnityEngine.Object.FindFirstObjectByType<WaitingForOpponentUI>(FindObjectsInactive.Include);
            StatusBadgeHud[] statusHuds = UnityEngine.Object.FindObjectsByType<StatusBadgeHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (draft == null || shop == null || hints == null || signpost == null || winner == null || waiting == null || statusHuds.Length < 2)
            {
                Debug.LogError(
                    $"{LogPrefix} Runtime UI component check failed -> Draft:{draft != null}, Shop:{shop != null}, " +
                    $"Hints:{hints != null}, Signpost:{signpost != null}, Winner:{winner != null}, Waiting:{waiting != null}, StatusHuds:{statusHuds.Length}");
                errors++;
            }

            // Verify StatusBadgeHud broadcast roundtrip without leaving leftover state
            SpecialAbilitySpec burnSpec = AssetDatabase.LoadAssetAtPath<SpecialAbilitySpec>($"{AbilitiesFolder}/Ability_Burn.asset");
            SpecialAbilitySpec slowSpec = AssetDatabase.LoadAssetAtPath<SpecialAbilitySpec>($"{AbilitiesFolder}/Ability_Slow.asset");
            if (burnSpec == null || slowSpec == null)
            {
                Debug.LogError($"{LogPrefix} Missing Ability_Burn or Ability_Slow asset during runtime smoke test.");
                errors++;
            }
            else
            {
                StatusBadgeHud.BroadcastActiveAbility(burnSpec);
                bool anyMatched = false;
                foreach (StatusBadgeHud hud in statusHuds)
                {
                    if (hud != null && hud.isActiveAndEnabled && hud.DisplayedAbility == SpecialAbilityType.Burn)
                    {
                        anyMatched = true;
                        break;
                    }
                }

                StatusBadgeHud.ResetSharedAbility();
                if (statusHuds.Length > 0)
                {
                    bool anyEnabled = false;
                    foreach (StatusBadgeHud hud in statusHuds)
                    {
                        if (hud != null && hud.isActiveAndEnabled)
                        {
                            anyEnabled = true;
                            break;
                        }
                    }

                    if (anyEnabled && !anyMatched)
                    {
                        Debug.LogError($"{LogPrefix} Active StatusBadgeHud did not display Burn after BroadcastActiveAbility.");
                        errors++;
                    }
                }

                // Temporary isolated StatusEffectReceiver Burn & Slow check (zero scene side effects)
                GameObject tempTarget = new GameObject("Phase5QaTempStatusTarget");
                HealthComponent health = tempTarget.AddComponent<HealthComponent>();
                health.Initialize(100f);
                StatusEffectReceiver receiver = tempTarget.AddComponent<StatusEffectReceiver>();
                receiver.ApplyAbility(burnSpec);
                receiver.ApplyAbility(slowSpec);

                if (!receiver.IsBurning || !receiver.IsSlowed || receiver.MoveSpeedMultiplier >= 0.99f)
                {
                    Debug.LogError(
                        $"{LogPrefix} StatusEffectReceiver check failed -> Burn:{receiver.IsBurning}, " +
                        $"Slow:{receiver.IsSlowed}, SpeedMult:{receiver.MoveSpeedMultiplier:0.00}");
                    errors++;
                }

                UnityEngine.Object.Destroy(tempTarget);
            }

            if (errors == 0)
            {
                Debug.Log($"{LogPrefix} RUNTIME SMOKE PASS: Phase 5 UI components ({statusHuds.Length} StatusBadgeHuds), Burn/Slow StatusEffectReceiver & Badge broadcast all verified cleanly.");
            }
            else
            {
                Debug.LogError($"{LogPrefix} RUNTIME SMOKE FAIL: Errors={errors}");
            }
        }

        private static Dictionary<SpecialAbilityType, SpecialAbilitySpec> ValidateAbilities(ref int errors)
        {
            Dictionary<SpecialAbilityType, SpecialAbilitySpec> map = new Dictionary<SpecialAbilityType, SpecialAbilitySpec>();
            string[] expectedFiles =
            {
                $"{AbilitiesFolder}/Ability_Burn.asset",
                $"{AbilitiesFolder}/Ability_Slow.asset",
                $"{AbilitiesFolder}/Ability_Lifesteal.asset",
                $"{AbilitiesFolder}/Ability_ShieldBreaker.asset"
            };

            foreach (string path in expectedFiles)
            {
                SpecialAbilitySpec spec = AssetDatabase.LoadAssetAtPath<SpecialAbilitySpec>(path);
                if (spec == null)
                {
                    Debug.LogError($"{LogPrefix} Missing SpecialAbilitySpec asset: {path}");
                    errors++;
                    continue;
                }

                if (spec.abilityType == SpecialAbilityType.None ||
                    string.IsNullOrWhiteSpace(spec.displayName) ||
                    string.IsNullOrWhiteSpace(spec.shortBadge) ||
                    string.IsNullOrWhiteSpace(spec.valueDisplayText) ||
                    string.IsNullOrWhiteSpace(spec.description))
                {
                    Debug.LogError($"{LogPrefix} SpecialAbilitySpec has empty fields: {path}", spec);
                    errors++;
                }

                if (spec.abilityType == SpecialAbilityType.Burn && spec.TotalBurnDamage <= 0f)
                {
                    Debug.LogError($"{LogPrefix} Burn TotalBurnDamage must be > 0: {path}", spec);
                    errors++;
                }
                else if (spec.abilityType == SpecialAbilityType.Slow && (spec.moveSpeedMultiplier >= 1f || spec.duration <= 0f))
                {
                    Debug.LogError($"{LogPrefix} Slow parameters invalid: {path}", spec);
                    errors++;
                }
                else if (spec.abilityType == SpecialAbilityType.Lifesteal && spec.lifestealPercent <= 0f)
                {
                    Debug.LogError($"{LogPrefix} Lifesteal percent must be > 0: {path}", spec);
                    errors++;
                }
                else if (spec.abilityType == SpecialAbilityType.ShieldBreaker && spec.blockedDamageMultiplierOverride <= 0.25f)
                {
                    Debug.LogError($"{LogPrefix} ShieldBreaker blockedDamageMultiplierOverride should exceed base 0.25: {path}", spec);
                    errors++;
                }

                map[spec.abilityType] = spec;
            }

            return map;
        }

        private static void ValidateDraftCardsAndSelector(
            Dictionary<SpecialAbilityType, SpecialAbilitySpec> abilities,
            ref int errors)
        {
            string[] guids = AssetDatabase.FindAssets("t:UpgradeCardData", new[] { UpgradesFolder });
            List<UpgradeCardData> pool = new List<UpgradeCardData>(guids.Length);
            HashSet<SpecialAbilityType> coveredSpecials = new HashSet<SpecialAbilityType>();
            int standardCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UpgradeCardData card = AssetDatabase.LoadAssetAtPath<UpgradeCardData>(path);
                if (card == null)
                {
                    errors++;
                    continue;
                }

                pool.Add(card);

                if (card.isReservedPlaceholder)
                {
                    Debug.LogError($"{LogPrefix} Draft card still marked isReservedPlaceholder: {path}", card);
                    errors++;
                }

                if (card.canIcon == null || card.cardIcon == null)
                {
                    Debug.LogError($"{LogPrefix} Draft card missing sprite icon: {path}", card);
                    errors++;
                }

                if (card.statType == UpgradeStatType.SpecialAbility || card.canColor == MonsterCanColor.Purple)
                {
                    if (card.specialAbilitySpec == null || card.specialAbilitySpec.abilityType == SpecialAbilityType.None)
                    {
                        Debug.LogError($"{LogPrefix} Purple Draft card missing specialAbilitySpec: {path}", card);
                        errors++;
                    }
                    else
                    {
                        coveredSpecials.Add(card.specialAbilitySpec.abilityType);
                    }
                }
                else
                {
                    standardCount++;
                }
            }

            if (coveredSpecials.Count < 4 || standardCount < 4)
            {
                Debug.LogError($"{LogPrefix} Draft pool coverage incomplete (SpecialTypes={coveredSpecials.Count}/4, Standard={standardCount}/4).");
                errors++;
            }

            // Verify 100x DraftCardSelector draws guarantee 1 Purple + 2 unique Standard cards
            for (int run = 0; run < 100; run++)
            {
                UpgradeCardData[] picks = DraftCardSelector.PickUniqueCards(pool, 3);
                if (picks == null || picks.Length != 3)
                {
                    Debug.LogError($"{LogPrefix} DraftCardSelector returned {picks?.Length ?? 0} cards on run {run}.");
                    errors++;
                    break;
                }

                int purpleCount = 0;
                HashSet<UpgradeCardData> seen = new HashSet<UpgradeCardData>();
                foreach (UpgradeCardData card in picks)
                {
                    if (card == null || !seen.Add(card))
                    {
                        Debug.LogError($"{LogPrefix} DraftCardSelector returned null or duplicate card on run {run}.");
                        errors++;
                        purpleCount = -1;
                        break;
                    }

                    if (card.statType == UpgradeStatType.SpecialAbility || card.canColor == MonsterCanColor.Purple)
                    {
                        purpleCount++;
                    }
                }

                if (purpleCount != 1)
                {
                    if (purpleCount >= 0)
                    {
                        Debug.LogError($"{LogPrefix} DraftCardSelector rule failed on run {run}: expected 1 Purple card, got {purpleCount}.");
                        errors++;
                    }
                    break;
                }
            }
        }

        private static void ValidateShopItems(ref int errors)
        {
            string[] guids = AssetDatabase.FindAssets("t:ShopItemData", new[] { ShopFolder });
            bool foundPurpleSpecial = false;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
                if (item == null)
                {
                    errors++;
                    continue;
                }

                if (item.isReservedPlaceholder)
                {
                    Debug.LogError($"{LogPrefix} Shop item still marked isReservedPlaceholder: {path}", item);
                    errors++;
                }

                if (item.canIcon == null || item.itemIcon == null)
                {
                    Debug.LogError($"{LogPrefix} Shop item missing sprite icon: {path}", item);
                    errors++;
                }

                if (item.statType == UpgradeStatType.SpecialAbility || item.canColor == MonsterCanColor.Purple)
                {
                    foundPurpleSpecial = true;
                    if (item.specialAbilitySpec == null ||
                        item.classicCanCost != 15 ||
                        item.maxPurchasesPerMatch != 1)
                    {
                        Debug.LogError(
                            $"{LogPrefix} Purple Shop item mismatch (Spec={item.specialAbilitySpec != null}, " +
                            $"Cost={item.classicCanCost}, Stock={item.maxPurchasesPerMatch}): {path}",
                            item);
                        errors++;
                    }
                }
            }

            if (!foundPurpleSpecial)
            {
                Debug.LogError($"{LogPrefix} Missing Purple Special ShopItemData in {ShopFolder}.");
                errors++;
            }
        }

        private static void ValidatePhase5Docs(ref int errors)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string styleBiblePath = Path.Combine(projectRoot, "docs", "STYLE_BIBLE.md");
            string balancePath = Path.Combine(projectRoot, "docs", "BALANCE_TABLE.md");

            if (!File.Exists(styleBiblePath))
            {
                Debug.LogError($"{LogPrefix} Missing docs/STYLE_BIBLE.md");
                errors++;
            }
            else
            {
                string content = File.ReadAllText(styleBiblePath);
                string[] hexes = { "#FF5A1F", "#33D6FF", "#00FF88", "#9D4EDD" };
                foreach (string hex in hexes)
                {
                    if (!content.Contains(hex, StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogError($"{LogPrefix} STYLE_BIBLE.md missing Phase 5 ability hex {hex}");
                        errors++;
                    }
                }
            }

            if (!File.Exists(balancePath))
            {
                Debug.LogError($"{LogPrefix} Missing docs/BALANCE_TABLE.md");
                errors++;
            }
            else
            {
                string content = File.ReadAllText(balancePath);
                string[] requiredTerms = { "Burn", "Slow", "Lifesteal", "ShieldBreaker" };
                foreach (string term in requiredTerms)
                {
                    if (!content.Contains(term, StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogError($"{LogPrefix} BALANCE_TABLE.md missing Phase 5 term '{term}'");
                        errors++;
                    }
                }
            }
        }

        private static void ValidateUiPrefabs(ref int errors)
        {
            errors += CheckPrefabComponent<ControlsHintOverlay>(
                "Assets/_Project/Prefabs/UI/ControlsHintOverlay.prefab",
                "barRoot");

            errors += CheckPrefabComponentInHierarchy<StatusBadgeHud>(
                "Assets/_Project/Prefabs/UI/WaveHudUI.prefab",
                "badgeParent");

            errors += CheckPrefabComponentInHierarchy<StatusBadgeHud>(
                "Assets/_Project/Prefabs/UI/DuelHudUI.prefab",
                "badgeParent");

            CheckTextBestFit("Assets/_Project/Prefabs/UI/ShopItemView.prefab", "TitleText", ref errors);
            CheckTextBestFit("Assets/_Project/Prefabs/UI/UpgradeCardView.prefab", "TitleText", ref errors);
            CheckTextBestFit("Assets/_Project/Prefabs/UI/WaitingForOpponentUI.prefab", "WaitingWarmupHintText", ref errors);
        }

        private static void ValidateNpcStatusReceivers(ref int errors)
        {
            string[] npcPrefabs =
            {
                "Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab",
                "Assets/_Project/Prefabs/Enemies/NPC_Ranged.prefab",
                "Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab",
                "Assets/_Project/Prefabs/Enemies/NPC_Rider.prefab",
                "Assets/_Project/Prefabs/Enemies/TrainingDummy.prefab"
            };

            foreach (string path in npcPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError($"{LogPrefix} Missing NPC prefab: {path}");
                    errors++;
                    continue;
                }

                if (prefab.GetComponent<StatusEffectReceiver>() == null)
                {
                    Debug.LogError($"{LogPrefix} Missing StatusEffectReceiver on {path}", prefab);
                    errors++;
                }
            }
        }

        private static void ValidateSandboxScene(Scene activeScene, ref int missingScripts, ref int errors)
        {
            foreach (GameObject root in activeScene.GetRootGameObjects())
            {
                missingScripts += CountMissingScriptsRecursive(root, $"UI_Sandbox/{root.name}");
            }

            DraftPanelUI draft = UnityEngine.Object.FindFirstObjectByType<DraftPanelUI>(FindObjectsInactive.Include);
            ShopPanelUI shop = UnityEngine.Object.FindFirstObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            ControlsHintOverlay hints = UnityEngine.Object.FindFirstObjectByType<ControlsHintOverlay>(FindObjectsInactive.Include);
            WaveSignpostUI signpost = UnityEngine.Object.FindFirstObjectByType<WaveSignpostUI>(FindObjectsInactive.Include);
            WinnerScreenUI winner = UnityEngine.Object.FindFirstObjectByType<WinnerScreenUI>(FindObjectsInactive.Include);
            WaitingForOpponentUI waiting = UnityEngine.Object.FindFirstObjectByType<WaitingForOpponentUI>(FindObjectsInactive.Include);
            StatusBadgeHud[] statusHuds = UnityEngine.Object.FindObjectsByType<StatusBadgeHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (draft == null) { Debug.LogError($"{LogPrefix} Missing DraftPanelUI in UI_Sandbox."); errors++; }
            if (shop == null) { Debug.LogError($"{LogPrefix} Missing ShopPanelUI in UI_Sandbox."); errors++; }
            if (hints == null) { Debug.LogError($"{LogPrefix} Missing ControlsHintOverlay in UI_Sandbox."); errors++; }
            if (signpost == null) { Debug.LogError($"{LogPrefix} Missing WaveSignpostUI in UI_Sandbox."); errors++; }
            if (winner == null) { Debug.LogError($"{LogPrefix} Missing WinnerScreenUI in UI_Sandbox."); errors++; }
            if (waiting == null) { Debug.LogError($"{LogPrefix} Missing WaitingForOpponentUI in UI_Sandbox."); errors++; }
            if (statusHuds.Length < 2)
            {
                Debug.LogError($"{LogPrefix} Expected at least 2 StatusBadgeHud components in UI_Sandbox (WaveHudUI + DuelHudUI), found {statusHuds.Length}.");
                errors++;
            }

            if (draft != null)
            {
                SerializedObject draftSo = new SerializedObject(draft);
                SerializedProperty poolProp = draftSo.FindProperty("cardPool");
                if (poolProp == null || poolProp.arraySize < 8)
                {
                    Debug.LogError($"{LogPrefix} UI_Sandbox DraftPanelUI.cardPool should contain all 8 cards (found {poolProp?.arraySize ?? 0}).", draft);
                    errors++;
                }
            }

            if (shop != null)
            {
                SerializedObject shopSo = new SerializedObject(shop);
                SerializedProperty itemsProp = shopSo.FindProperty("shopItems");
                if (itemsProp == null || itemsProp.arraySize < 5)
                {
                    Debug.LogError($"{LogPrefix} UI_Sandbox ShopPanelUI.shopItems should contain 5 items (found {itemsProp?.arraySize ?? 0}).", shop);
                    errors++;
                }
            }
        }

        private static void CheckTextBestFit(string prefabPath, string childName, ref int errors)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"{LogPrefix} Missing prefab for BestFit check: {prefabPath}");
                errors++;
                return;
            }

            Transform target = FindChildRecursive(prefab.transform, childName);
            Text txt = target != null ? target.GetComponent<Text>() : null;
            if (txt == null)
            {
                Debug.LogError($"{LogPrefix} Missing Text '{childName}' in {prefabPath}", prefab);
                errors++;
                return;
            }

            if (!txt.resizeTextForBestFit)
            {
                Debug.LogError($"{LogPrefix} Text '{childName}' in {prefabPath} should have BestFit enabled (KM-P5-T13).", prefab);
                errors++;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindChildRecursive(child, targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static int CountMissingScriptsRecursive(GameObject root, string contextPath)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            if (count > 0)
            {
                Debug.LogError($"{LogPrefix} {count} Missing Script(s) on {contextPath}/{root.name}", root);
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
                Debug.LogError($"{LogPrefix} Missing prefab: {assetPath}");
                return 1;
            }

            T component = prefab.GetComponent<T>();
            if (component == null)
            {
                Debug.LogError($"{LogPrefix} Missing component {typeof(T).Name} on {assetPath}", prefab);
                return 1;
            }

            return CheckSerializedProperties(component, assetPath, prefab, requiredProperties);
        }

        private static int CheckPrefabComponentInHierarchy<T>(string assetPath, params string[] requiredProperties) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogError($"{LogPrefix} Missing prefab: {assetPath}");
                return 1;
            }

            T component = prefab.GetComponentInChildren<T>(true);
            if (component == null)
            {
                Debug.LogError($"{LogPrefix} Missing component {typeof(T).Name} in {assetPath}", prefab);
                return 1;
            }

            return CheckSerializedProperties(component, assetPath, prefab, requiredProperties);
        }

        private static int CheckSerializedProperties(Component component, string assetPath, GameObject context, string[] requiredProperties)
        {
            int errors = 0;
            SerializedObject so = new SerializedObject(component);
            foreach (string propName in requiredProperties)
            {
                SerializedProperty prop = so.FindProperty(propName);
                if (prop == null)
                {
                    Debug.LogError($"{LogPrefix} Missing serialized property '{propName}' on {component.GetType().Name} ({assetPath})", context);
                    errors++;
                }
                else if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                {
                    Debug.LogError($"{LogPrefix} Unassigned '{propName}' on {component.GetType().Name} ({assetPath})", context);
                    errors++;
                }
            }

            return errors;
        }
    }
}
#endif
