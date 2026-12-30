#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using MonsterKnight.Enemies;
using MonsterKnight.Match;
using MonsterKnight.Network;
using MonsterKnight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MonsterKnight.EditorTools
{
    /// <summary>
    /// One-click Unity 6 UI fixer, scene assembler & polish pass for MonsterKnight:
    /// 1. Replaces all broken legacy Arial (fileID: 10102) references with Unity 6's LegacyRuntime.ttf
    ///    across ALL prefabs in Assets/_Project/Prefabs/UI/.
    /// 2. Applies crisp typography, BestFit overflow protection, smart shadows (only on bright text!),
    ///    subtle outlines, and cohesive Monster Dark + Neon Green (#44FF1A) / Electric Blue (#00B4FF) styling.
    /// 3. Opens Main_Game.unity, removes empty bare UI scripts sitting on MainCanvas with null refs,
    ///    disables legacy NetworkTestUI, instantiates ALL real UI prefabs cleanly stretched inside MainCanvas,
    ///    ensures EventSystem uses InputSystemUIInputModule, ensures MainGameMatchFlowBridge & SkillCooldownHud
    ///    exist, sets Main_Game.unity as Build Settings Index 0, and saves everything!
    /// </summary>
    public static class MonsterKnightUiFixer
    {
        private const string UiPrefabsFolder = "Assets/_Project/Prefabs/UI";
        private const string MainGameScenePath = "Assets/_Project/Scenes/Main_Game.unity";

        private static readonly string[] CanvasUiPrefabNames =
        {
            "MainMenuUI",
            "LobbyRoomUI",
            "WaveHudUI",
            "DuelHudUI",
            "WaitingForOpponentUI",
            "ControlsHintOverlay",
            "PauseMenuUI",
            "WinnerScreenUI"
        };

        private static readonly Color BgOverlay = new Color(0.035f, 0.045f, 0.040f, 0.90f);
        private static readonly Color CardBg = new Color(0.065f, 0.085f, 0.074f, 0.97f);
        private static readonly Color InputBg = new Color(0.095f, 0.120f, 0.108f, 1.0f);
        private static readonly Color NeonGreen = new Color(0.267f, 1f, 0.102f, 1f);     // #44FF1A
        private static readonly Color ElectricBlue = new Color(0f, 0.706f, 1f, 1f);       // #00B4FF
        private static readonly Color CrispWhite = new Color(0.95f, 0.97f, 0.96f, 1f);
        private static readonly Color MutedText = new Color(0.68f, 0.75f, 0.72f, 1f);
        private static readonly Color DarkShadow = new Color(0f, 0f, 0f, 0.78f);

        [MenuItem("MonsterKnight/UI/AUTO-SETUP Main_Game UI (Build Everything!)", false, 0)]
        public static void AutoSetupMainGameUi()
        {
            Font runtimeFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (runtimeFont == null)
            {
                Debug.LogError("[MonsterKnightUiFixer] Could not load LegacyRuntime.ttf!");
                return;
            }

            // 1. Fix fonts & polish ALL prefabs in Assets/_Project/Prefabs/UI/
            int prefabsPolished = 0;
            int prefabTextsFixed = 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabsFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                int fixedCount = PolishHierarchy(root, runtimeFont);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                prefabsPolished++;
                prefabTextsFixed += fixedCount;
            }

            AssetDatabase.SaveAssets();

            // 2. Open Main_Game.unity if not already active
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != MainGameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                activeScene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Single);
            }

            // 3. Disable legacy NetworkTestUI by type name (if still present) without hard compile dependency
            int disabledLegacy = 0;
            MonoBehaviour[] allBehaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allBehaviours.Length; i++)
            {
                if (allBehaviours[i] == null) continue;
                if (allBehaviours[i].GetType().Name == "NetworkTestUI")
                {
                    allBehaviours[i].enabled = false;
                    EditorUtility.SetDirty(allBehaviours[i]);
                    disabledLegacy++;
                }
            }

            // 4. Find or create clean MainCanvas
            GameObject canvasGo = GameObject.Find("MainCanvas");
            if (canvasGo == null)
            {
                canvasGo = new GameObject("MainCanvas");
            }

            Canvas canvas = EnsureComponent<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = EnsureComponent<CanvasScaler>(canvasGo);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            EnsureComponent<GraphicRaycaster>(canvasGo);

            // 5. Strip ANY bare/empty UI MonoBehaviours placed directly on MainCanvas with null refs
            RemoveBareScript<MainMenuUI>(canvasGo);
            RemoveBareScript<LobbyRoomUI>(canvasGo);
            RemoveBareScript<WaveHudUI>(canvasGo);
            RemoveBareScript<DuelHudUI>(canvasGo);
            RemoveBareScript<WaitingForOpponentUI>(canvasGo);
            RemoveBareScript<PauseMenuUI>(canvasGo);
            RemoveBareScript<WinnerScreenUI>(canvasGo);

            // 6. Instantiate ALL real UI Prefabs cleanly under MainCanvas (skip if already instantiated!)
            int spawnedCount = 0;
            for (int i = 0; i < CanvasUiPrefabNames.Length; i++)
            {
                string prefabName = CanvasUiPrefabNames[i];
                string prefabPath = $"{UiPrefabsFolder}/{prefabName}.prefab";
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefabAsset == null)
                {
                    continue;
                }

                // Remove any empty non-prefab placeholder with same name
                Transform existing = canvasGo.transform.Find(prefabName);
                if (existing != null && PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) == null)
                {
                    UnityEngine.Object.DestroyImmediate(existing.gameObject);
                    existing = null;
                }

                GameObject instance;
                if (existing != null)
                {
                    instance = existing.gameObject;
                }
                else
                {
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, canvasGo.transform);
                    instance.name = prefabName;
                    spawnedCount++;
                }

                StretchFullScreen(instance.GetComponent<RectTransform>());
                instance.SetActive(true); // Controllers hide their own panelRoot on Start except MainMenuUI!

                // Ensure explicit starting visibility: only MainMenuUI visible right away in Editor too!
                bool shouldStartVisible = prefabName == "MainMenuUI";
                SetPanelRootVisibility(instance, shouldStartVisible);
            }

            // 7. Ensure MusicManager & UiSfxPlayer prefabs exist in scene root
            EnsureRootPrefab("MusicManager");
            EnsureRootPrefab("UiSfxPlayer");

            // 8. Ensure GameController has MainGameMatchFlowBridge & single SkillCooldownHud
            GameObject controllerGo = GameObject.Find("GameController");
            if (controllerGo == null)
            {
                controllerGo = new GameObject("GameController");
            }
            EnsureComponent<MainGameMatchFlowBridge>(controllerGo);
            EnsureComponent<SkillCooldownHud>(controllerGo);

            int removedDuplicateSkillHuds = 0;
            SkillCooldownHud[] allSkillHuds = UnityEngine.Object.FindObjectsByType<SkillCooldownHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allSkillHuds.Length; i++)
            {
                if (allSkillHuds[i] != null && allSkillHuds[i].gameObject != controllerGo)
                {
                    UnityEngine.Object.DestroyImmediate(allSkillHuds[i]);
                    removedDuplicateSkillHuds++;
                }
            }

            // 8b. Ensure WaveSpawner exists with Wave_01..09 and Arena_A spawn points!
            EnsureWaveSpawner();

            // 9. Ensure EventSystem uses InputSystemUIInputModule so every button is clickable!
            EnsureInputSystemEventSystem();

            // 10. Polish any remaining Canvas texts in the active scene
            int sceneTextsFixed = 0;
            Canvas[] allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCanvases.Length; i++)
            {
                sceneTextsFixed += PolishHierarchy(allCanvases[i].gameObject, runtimeFont);
            }

            // 11. Enforce Main_Game.unity as Build Settings Index 0
            SetMainGameAsBuildIndexZero();

            // 12. Save scene + assets
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            AssetDatabase.SaveAssets();

            LogRemainingManualWarnings();

            Debug.Log(
                $"[MonsterKnightUiFixer] ✅ COMPLETE! Polished {prefabsPolished} prefabs ({prefabTextsFixed} texts), " +
                $"instantiated {spawnedCount} real UI prefabs inside MainCanvas, disabled {disabledLegacy} legacy NetworkTestUI(s), " +
                $"removed {removedDuplicateSkillHuds} duplicate SkillCooldownHud(s), fixed {sceneTextsFixed} scene texts, " +
                $"verified InputSystemUIInputModule, set Main_Game.unity as Build Index 0, and SAVED!");
        }

        private static void SetPanelRootVisibility(GameObject instance, bool visible)
        {
            if (instance.TryGetComponent(out MainMenuUI menu))
            {
                SerializedObject so = new SerializedObject(menu);
                ToggleSerializedRoot(so, "panelRoot", visible);
            }
            else if (instance.TryGetComponent(out LobbyRoomUI lobby))
            {
                SerializedObject so = new SerializedObject(lobby);
                ToggleSerializedRoot(so, "panelRoot", visible);
            }
            else if (instance.TryGetComponent(out WaveHudUI waveHud))
            {
                SerializedObject so = new SerializedObject(waveHud);
                ToggleSerializedRoot(so, "hudRoot", visible);
            }
            else if (instance.TryGetComponent(out DuelHudUI duelHud))
            {
                SerializedObject so = new SerializedObject(duelHud);
                ToggleSerializedRoot(so, "hudRoot", visible);
            }
            else if (instance.TryGetComponent(out WaitingForOpponentUI waiting))
            {
                SerializedObject so = new SerializedObject(waiting);
                ToggleSerializedRoot(so, "panelRoot", visible);
            }
            else if (instance.TryGetComponent(out PauseMenuUI pause))
            {
                SerializedObject so = new SerializedObject(pause);
                ToggleSerializedRoot(so, "panelRoot", visible);
            }
            else if (instance.TryGetComponent(out WinnerScreenUI winner))
            {
                SerializedObject so = new SerializedObject(winner);
                ToggleSerializedRoot(so, "panelRoot", visible);
            }
        }

        private static void ToggleSerializedRoot(SerializedObject so, string fieldName, bool visible)
        {
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null && prop.objectReferenceValue is GameObject target)
            {
                target.SetActive(visible);
                EditorUtility.SetDirty(target);
            }
        }

        private static void EnsureWaveSpawner()
        {
            WaveSpawner spawner = UnityEngine.Object.FindFirstObjectByType<WaveSpawner>(FindObjectsInactive.Include);
            if (spawner == null)
            {
                GameObject spawnerGo = GameObject.Find("WaveSpawner") ?? new GameObject("WaveSpawner");
                spawner = spawnerGo.AddComponent<WaveSpawner>();
            }

            SerializedObject so = new SerializedObject(spawner);

            // Load Wave_01..09 assets automatically (3 rounds x 3 waves = 9 waves max!)
            string[] wavePaths =
            {
                "Assets/_Project/Data/Waves/Wave_01.asset",
                "Assets/_Project/Data/Waves/Wave_02.asset",
                "Assets/_Project/Data/Waves/Wave_03.asset",
                "Assets/_Project/Data/Waves/Wave_04.asset",
                "Assets/_Project/Data/Waves/Wave_05.asset",
                "Assets/_Project/Data/Waves/Wave_06.asset",
                "Assets/_Project/Data/Waves/Wave_07.asset",
                "Assets/_Project/Data/Waves/Wave_08.asset",
                "Assets/_Project/Data/Waves/Wave_09.asset"
            };
            SerializedProperty wavesProp = so.FindProperty("waves");
            if (wavesProp != null)
            {
                List<WaveConfig> loaded = new List<WaveConfig>();
                for (int i = 0; i < wavePaths.Length; i++)
                {
                    WaveConfig cfg = AssetDatabase.LoadAssetAtPath<WaveConfig>(wavePaths[i]);
                    if (cfg != null) loaded.Add(cfg);
                }
                if (loaded.Count > 0)
                {
                    wavesProp.arraySize = loaded.Count;
                    for (int i = 0; i < loaded.Count; i++)
                    {
                        wavesProp.GetArrayElementAtIndex(i).objectReferenceValue = loaded[i];
                    }
                }
            }

            // Find Arena_A EnemySpawn_* points strictly (exclude BuildTest_B / Arena_B / blocking walls!)
            List<Transform> arenaASpawns = new List<Transform>();
            List<Transform> fallbackSpawns = new List<Transform>();
            Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform tf = allTransforms[i];
                string n = tf.name.Trim();
                if (!n.StartsWith("EnemySpawn_"))
                {
                    continue;
                }

                string path = GetHierarchyPath(tf);
                bool inSafeHub = path.Contains("BuildTest_B");
                bool inArenaA = path.Contains("Arena_A");
                bool inBlockingWall = path.ToLowerInvariant().Contains("blocking wall") || path.ToLowerInvariant().Contains("block doors");

                if (inArenaA && !inSafeHub && !inBlockingWall)
                {
                    arenaASpawns.Add(tf);
                }
                else if (!inSafeHub && !path.Contains("Arena_B"))
                {
                    fallbackSpawns.Add(tf);
                }
                else if (inSafeHub)
                {
                    Debug.LogWarning($"[MonsterKnightUiFixer] Ignored misplaced EnemySpawn inside Safe Shop Hub: '{path}'. Move it to Arena_A!", tf);
                }
            }

            List<Transform> chosenSpawns = arenaASpawns.Count > 0 ? arenaASpawns : fallbackSpawns;
            chosenSpawns.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            SerializedProperty spProp = so.FindProperty("spawnPoints");
            if (spProp != null)
            {
                if (chosenSpawns.Count > 0)
                {
                    spProp.arraySize = chosenSpawns.Count;
                    for (int i = 0; i < chosenSpawns.Count; i++)
                    {
                        spProp.GetArrayElementAtIndex(i).objectReferenceValue = chosenSpawns[i];
                    }
                }
                else
                {
                    Debug.LogWarning("[MonsterKnightUiFixer] No clean Arena_A EnemySpawn_* points found! Verify WaveSpawner.spawnPoints manually in Inspector.", spawner);
                }
            }

            SerializedProperty autoStart = so.FindProperty("autoStartSequence");
            if (autoStart != null) autoStart.boolValue = false; // Started by MainGameMatchFlowBridge on MatchPhase.Waves!

            SerializedProperty autoAdvance = so.FindProperty("autoAdvanceOnClear");
            if (autoAdvance != null) autoAdvance.boolValue = true;

            SerializedProperty perRoundProp = so.FindProperty("wavesPerRound");
            if (perRoundProp != null) perRoundProp.intValue = 3; // Stop after Wave 3, 6, 9 for Safe Shop + Duel!

            SerializedProperty breakProp = so.FindProperty("interWaveBreakSeconds");
            if (breakProp != null) breakProp.floatValue = 5f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);
        }

        private static string GetHierarchyPath(Transform t)
        {
            string path = t.name;
            Transform cur = t.parent;
            while (cur != null)
            {
                path = cur.name + "/" + path;
                cur = cur.parent;
            }
            return path;
        }

        private static void LogRemainingManualWarnings()
        {
            GameObject p1 = GameObject.Find("ShopSpawn_P1");
            GameObject p2 = GameObject.Find("ShopSpawn_P2");
            if (p1 != null && p2 != null && Vector3.Distance(p1.transform.position, p2.transform.position) < 0.5f)
            {
                Debug.LogWarning("[MonsterKnightUiFixer] ShopSpawn_P1 and ShopSpawn_P2 are stacked (<0.5m apart)! Separate them manually in BuildTest_B.");
            }

            if (UnityEngine.Object.FindFirstObjectByType<MonsterKnight.Upgrades.WaveDraftFlowController>(FindObjectsInactive.Include) == null)
            {
                Debug.LogWarning("[MonsterKnightUiFixer] Note: WaveDraftFlowController / DraftPanelUI are NOT in Main_Game.unity, so free post-wave stat draft cards are currently inactive.");
            }

            MusicManager mm = UnityEngine.Object.FindFirstObjectByType<MusicManager>(FindObjectsInactive.Include);
            if (mm != null && new SerializedObject(mm).FindProperty("musicMixerGroup")?.objectReferenceValue == null)
            {
                Debug.LogWarning("[MonsterKnightUiFixer] Note: MusicManager.musicMixerGroup is unassigned. Wire it to MainAudioMixer/Music if you want independent Music slider control.");
            }

            UiSfxPlayer sfx = UnityEngine.Object.FindFirstObjectByType<UiSfxPlayer>(FindObjectsInactive.Include);
            if (sfx != null && new SerializedObject(sfx).FindProperty("sfxMixerGroup")?.objectReferenceValue == null)
            {
                Debug.LogWarning("[MonsterKnightUiFixer] Note: UiSfxPlayer.sfxMixerGroup is unassigned. Wire it to MainAudioMixer/SFX.");
            }
        }

        private static void EnsureRootPrefab(string prefabName)
        {
            GameObject existing = GameObject.Find(prefabName);
            if (existing != null)
            {
                if (existing.transform.parent != null)
                {
                    existing.transform.SetParent(null, true);
                    EditorUtility.SetDirty(existing);
                }
                return;
            }

            string path = $"{UiPrefabsFolder}/{prefabName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = prefabName;
                if (inst.transform.parent != null)
                {
                    inst.transform.SetParent(null, true);
                }
            }
        }

        private static void RemoveBareScript<T>(GameObject target) where T : Component
        {
            T[] comps = target.GetComponents<T>();
            for (int i = 0; i < comps.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(comps[i]);
            }
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void StretchFullScreen(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        private static int PolishHierarchy(GameObject root, Font runtimeFont)
        {
            int count = 0;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null) continue;

                // 1. Replace dead Unity 6 Arial (10102) with built-in LegacyRuntime.ttf
                t.font = runtimeFont;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.raycastTarget = false;

                // 2. Smart BestFit overflow guard for 720p / 1080p
                int maxSz = Mathf.Max(14, t.fontSize);
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Clamp(maxSz - 8, 11, 20);
                t.resizeTextMaxSize = maxSz;

                if (t.name.ToLower().Contains("placeholder"))
                {
                    t.color = new Color(MutedText.r, MutedText.g, MutedText.b, 0.85f);
                }

                // 3. Smart Shadow: ONLY add dark shadow behind bright text (dark text on bright green buttons stays crisp!)
                float luminance = 0.2126f * t.color.r + 0.7152f * t.color.g + 0.0722f * t.color.b;
                Shadow existingShadow = t.GetComponent<Shadow>();
                if (luminance > 0.45f)
                {
                    if (existingShadow == null) existingShadow = t.gameObject.AddComponent<Shadow>();
                    existingShadow.effectColor = DarkShadow;
                    existingShadow.effectDistance = new Vector2(1.2f, -1.2f);
                    existingShadow.useGraphicAlpha = true;
                }
                else if (existingShadow != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingShadow);
                }

                count++;
            }

            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                string lower = img.gameObject.name.ToLower();

                if (lower.Contains("menucard") || lower.Contains("lobbycard") || lower.Contains("pausecard") || lower.Contains("winnercard"))
                {
                    img.color = CardBg;
                    EnsureOutline(img.gameObject, new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.82f), 2f);
                }
                else if (lower.EndsWith("panel") && root.transform.childCount > 0 && img.transform == root.transform.GetChild(0))
                {
                    img.color = BgOverlay;
                }
                else if (lower.Contains("input"))
                {
                    img.color = InputBg;
                    EnsureOutline(img.gameObject, new Color(ElectricBlue.r, ElectricBlue.g, ElectricBlue.b, 0.62f), 1.5f);
                }
            }

            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null) continue;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1f, 1f, 1f, 0.90f);
                cb.pressedColor = new Color(0.78f, 0.84f, 0.80f, 1f);
                cb.selectedColor = Color.white;
                cb.disabledColor = new Color(0.55f, 0.58f, 0.56f, 0.55f);
                cb.fadeDuration = 0.08f;
                btn.colors = cb;

                if (btn.targetGraphic != null && btn.GetComponent<Outline>() == null)
                {
                    EnsureOutline(btn.gameObject, new Color(CrispWhite.r, CrispWhite.g, CrispWhite.b, 0.25f), 1.2f);
                }
            }

            InputField[] inputs = root.GetComponentsInChildren<InputField>(true);
            for (int i = 0; i < inputs.Length; i++)
            {
                if (inputs[i].textComponent != null)
                {
                    inputs[i].textComponent.font = runtimeFont;
                    inputs[i].textComponent.color = CrispWhite;
                }
                if (inputs[i].placeholder is Text ph)
                {
                    ph.font = runtimeFont;
                    ph.color = MutedText;
                }
            }

            return count;
        }

        private static void EnsureOutline(GameObject go, Color color, float dist)
        {
            Outline outline = go.GetComponent<Outline>();
            if (outline == null) outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(dist, -dist);
        }

        private static void EnsureInputSystemEventSystem()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                return;
            }

            StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
            if (oldMod != null)
            {
                UnityEngine.Object.DestroyImmediate(oldMod);
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void SetMainGameAsBuildIndexZero()
        {
            EditorBuildSettingsScene[] scenes =
            {
                new EditorBuildSettingsScene(MainGameScenePath, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Arena_Combat.unity", true)
            };
            EditorBuildSettings.scenes = scenes;
        }
    }
}
#endif
