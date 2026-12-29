#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MonsterKnight.EditorTools
{
    /// <summary>
    /// One-click Unity 6 UI fixer & polish pass for MonsterKnight:
    /// 1. Replaces all broken legacy Arial (fileID: 10102) references with Unity 6's LegacyRuntime.ttf
    ///    across ALL prefabs in Assets/_Project/Prefabs/UI/ and in the currently open scene.
    /// 2. Adds crisp Shadows, BestFit overflow protection, clean spacing, and cohesive Monster Dark +
    ///    Neon Green (#44FF1A) / Electric Blue (#00B4FF) polish.
    /// 3. Ensures MainCanvas has ScaleWithScreenSize (1920x1080, Match 0.5) and an EventSystem with
    ///    InputSystemUIInputModule exists so all buttons click cleanly!
    /// </summary>
    public static class MonsterKnightUiFixer
    {
        private const string UiPrefabsFolder = "Assets/_Project/Prefabs/UI";

        private static readonly Color BgOverlay = new Color(0.035f, 0.045f, 0.040f, 0.88f);
        private static readonly Color CardBg = new Color(0.070f, 0.090f, 0.078f, 0.96f);
        private static readonly Color InputBg = new Color(0.095f, 0.120f, 0.108f, 1.0f);
        private static readonly Color NeonGreen = new Color(0.267f, 1f, 0.102f, 1f);     // #44FF1A
        private static readonly Color ElectricBlue = new Color(0f, 0.706f, 1f, 1f);       // #00B4FF
        private static readonly Color CrispWhite = new Color(0.95f, 0.97f, 0.96f, 1f);
        private static readonly Color MutedText = new Color(0.66f, 0.73f, 0.70f, 1f);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.80f);

        [MenuItem("MonsterKnight/UI/Fix & Polish ALL UI (Unity 6 Font + Clean UX)")]
        public static void FixAndPolishAllUi()
        {
            Font runtimeFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (runtimeFont == null)
            {
                Debug.LogError("[MonsterKnightUiFixer] Could not load LegacyRuntime.ttf!");
                return;
            }

            int prefabsFixed = 0;
            int textsFixed = 0;

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabsFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                int count = PolishHierarchy(root, runtimeFont, path);
                if (count > 0 || path.Contains("Menu") || path.Contains("Lobby") || path.Contains("Hud") || path.Contains("Winner") || path.Contains("Pause") || path.Contains("Shop"))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabsFixed++;
                    textsFixed += count;
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            // Also fix & ensure CanvasScaler + EventSystem in currently open scene
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int sceneTexts = 0;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null) continue;

                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    CanvasScaler scaler = c.GetComponent<CanvasScaler>();
                    if (scaler == null) scaler = c.gameObject.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 0.5f;
                }

                sceneTexts += PolishHierarchy(c.gameObject, runtimeFont, c.name);
            }

            EnsureInputSystemEventSystem();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[MonsterKnightUiFixer] DONE! Fixed {prefabsFixed} UI prefabs ({textsFixed} prefab texts) + {sceneTexts} scene texts using LegacyRuntime.ttf, polished typography/shadows/contrast, and verified InputSystemUIInputModule EventSystem.");
        }

        private static int PolishHierarchy(GameObject root, Font runtimeFont, string assetName)
        {
            int count = 0;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null) continue;

                // 1. Replace broken Unity 6 Arial (10102) with LegacyRuntime.ttf
                t.font = runtimeFont;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.raycastTarget = false;

                // 2. Clean readable BestFit so text never vanishes or clips at 720p/1080p
                int targetSize = Mathf.Max(14, t.fontSize);
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Clamp(targetSize - 8, 11, 20);
                t.resizeTextMaxSize = targetSize;

                // 3. Ensure strong contrast on dark surfaces
                if (t.color.a < 0.85f && t.name.ToLower().Contains("placeholder"))
                {
                    t.color = new Color(MutedText.r, MutedText.g, MutedText.b, 0.82f);
                }

                // 4. Add subtle crisp Shadow for esports readability
                Shadow shadow = t.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = t.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = ShadowColor;
                shadow.effectDistance = new Vector2(1.2f, -1.2f);
                shadow.useGraphicAlpha = true;

                count++;
            }

            // Clean panel & button styling
            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                string lower = img.gameObject.name.ToLower();

                if (lower.Contains("menucard") || lower.Contains("lobbycard") || lower.Contains("pausecard") || lower.Contains("winnercard"))
                {
                    img.color = CardBg;
                    EnsureOutline(img.gameObject, new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.78f), 2f);
                }
                else if (lower.EndsWith("panel") && img.transform == root.transform.GetChild(0))
                {
                    img.color = BgOverlay;
                }
                else if (lower.Contains("input"))
                {
                    img.color = InputBg;
                    EnsureOutline(img.gameObject, new Color(ElectricBlue.r, ElectricBlue.g, ElectricBlue.b, 0.55f), 1.5f);
                }
            }

            // Crisp hover/press transitions on all Buttons
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null) continue;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
                cb.pressedColor = new Color(0.80f, 0.85f, 0.82f, 1f);
                cb.selectedColor = Color.white;
                cb.disabledColor = new Color(0.55f, 0.58f, 0.56f, 0.55f);
                cb.fadeDuration = 0.08f;
                btn.colors = cb;

                if (btn.targetGraphic != null)
                {
                    Outline o = btn.GetComponent<Outline>();
                    if (o == null)
                    {
                        o = btn.gameObject.AddComponent<Outline>();
                        o.effectColor = new Color(CrispWhite.r, CrispWhite.g, CrispWhite.b, 0.22f);
                        o.effectDistance = new Vector2(1.2f, -1.2f);
                    }
                }
            }

            // Ensure InputFields show crisp text colors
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
            EventSystem es = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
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
                Object.DestroyImmediate(oldMod);
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }
    }
}
#endif
