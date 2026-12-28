#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI.Editor
{
    /// <summary>
    /// Applies a unified Monster Dark Charcoal (#0D0F0E / #131715) and Neon Green (#44FF1A)
    /// visual polish pass across all Track B UI prefabs (Outlines, contrast Shadows, and card borders).
    /// </summary>
    [InitializeOnLoad]
    public static class Phase4UiPolishBuilder
    {
        private const string MainMenuPrefabPath = "Assets/_Project/Prefabs/UI/MainMenuUI.prefab";

        private static readonly Color DimBackdropColor = new Color(0.051f, 0.059f, 0.055f, 0.90f);   // #0D0F0E
        private static readonly Color CardSurfaceColor = new Color(0.075f, 0.090f, 0.082f, 0.96f);   // #131715
        private static readonly Color InnerBoxColor = new Color(0.105f, 0.125f, 0.115f, 1f);         // #1B201D
        private static readonly Color TrackSurfaceColor = new Color(0.039f, 0.047f, 0.043f, 1f);     // #0A0C0B
        private static readonly Color NeonGreen = new Color(0.2667f, 1f, 0.102f, 1f);                // #44FF1A
        private static readonly Color NeonBorder = new Color(0.2667f, 1f, 0.102f, 0.72f);
        private static readonly Color SubtleBorder = new Color(0.2667f, 1f, 0.102f, 0.35f);
        private static readonly Color PrimaryBtnBorder = new Color(0.75f, 1f, 0.65f, 0.85f);
        private static readonly Color DarkLabelColor = new Color(0.051f, 0.059f, 0.055f, 1f);

        private static readonly HashSet<string> BackdropNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MainMenuPanel", "LobbyRoomPanel", "ShopPanel", "PauseMenuPanel", "WinnerScreenPanel"
        };

        private static readonly HashSet<string> CardSurfaceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MenuCard", "LobbyCard", "PauseCard", "WinnerCard", "WaitingForOpponentPanel",
            "WavePanel", "CansPanel", "HpBarBg", "OpponentWavePanel",
            "MyHpBarFrame", "OpponentHpBarFrame", "DashBarFrame",
            "ShopItemView", "UpgradeCardView"
        };

        private static readonly HashSet<string> InnerBoxNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "AudioSection", "JoinCodeBox", "JoinCodeInput"
        };

        private static readonly HashSet<string> TrackNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MyHpTrack", "OpponentHpTrack", "DashTrack", "HpFillArea"
        };

        private static readonly HashSet<string> PrimaryGreenButtons = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "HostMatchButton", "StartMatchButton", "ReadyButton", "ResumeButton", "RematchButton"
        };

        private static readonly string[] UiPrefabPaths =
        {
            "Assets/_Project/Prefabs/UI/MainMenuUI.prefab",
            "Assets/_Project/Prefabs/UI/LobbyRoomUI.prefab",
            "Assets/_Project/Prefabs/UI/ShopPanelUI.prefab",
            "Assets/_Project/Prefabs/UI/ShopItemView.prefab",
            "Assets/_Project/Prefabs/UI/UpgradeCardView.prefab",
            "Assets/_Project/Prefabs/UI/WaitingForOpponentUI.prefab",
            "Assets/_Project/Prefabs/UI/PauseMenuUI.prefab",
            "Assets/_Project/Prefabs/UI/DuelHudUI.prefab",
            "Assets/_Project/Prefabs/UI/WinnerScreenUI.prefab",
            "Assets/_Project/Prefabs/UI/WaveHudUI.prefab"
        };

        static Phase4UiPolishBuilder()
        {
            EditorApplication.delayCall += EnsurePolishedOnce;
        }

        private static void EnsurePolishedOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            GameObject mainMenu = AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabPath);
            if (mainMenu == null)
                return;

            if (mainMenu.GetComponentInChildren<Outline>(true) != null)
                return;

            ApplyMonsterThemePolish();
        }

        /// <summary>
        /// Applies Monster Dark (#0D0F0E) + Neon Green (#44FF1A) styling across all UI prefabs.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Apply Monster Dark UI Polish")]
        public static void ApplyMonsterThemePolish()
        {
            int updatedCount = 0;

            foreach (string path in UiPrefabPaths)
            {
                if (!File.Exists(path))
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    PolishHierarchy(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updatedCount++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Phase4UiPolishBuilder] Applied Monster Dark (#0D0F0E) + Neon Green (#44FF1A) polish to {updatedCount} UI prefabs.");
        }

        private static void PolishHierarchy(GameObject root)
        {
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.gameObject.name;

                if (BackdropNames.Contains(n))
                {
                    img.color = DimBackdropColor;
                }
                else if (CardSurfaceNames.Contains(n))
                {
                    img.color = CardSurfaceColor;
                    bool isPerCanCard = string.Equals(n, "ShopItemView", StringComparison.OrdinalIgnoreCase) ||
                                        string.Equals(n, "UpgradeCardView", StringComparison.OrdinalIgnoreCase);
                    Vector2 dist = isPerCanCard ? new Vector2(2.5f, -2.5f) : new Vector2(2f, -2f);
                    EnsureOutline(img.gameObject, NeonBorder, dist);
                }
                else if (InnerBoxNames.Contains(n))
                {
                    img.color = InnerBoxColor;
                    EnsureOutline(img.gameObject, SubtleBorder, new Vector2(1.5f, -1.5f));
                }
                else if (TrackNames.Contains(n) && img.type == Image.Type.Simple && img.color.a > 0.5f)
                {
                    img.color = TrackSurfaceColor;
                }
                else if (PrimaryGreenButtons.Contains(n))
                {
                    img.color = NeonGreen;
                    EnsureOutline(img.gameObject, PrimaryBtnBorder, new Vector2(1.5f, -1.5f));
                    Text btnLabel = img.GetComponentInChildren<Text>(true);
                    if (btnLabel != null)
                        btnLabel.color = DarkLabelColor;
                }
            }

            // Wire per-can outline references on ShopItemView and UpgradeCardView.
            ShopItemView shopItem = root.GetComponent<ShopItemView>();
            if (shopItem != null)
            {
                Outline outline = root.GetComponent<Outline>();
                if (outline != null)
                {
                    SerializedObject so = new SerializedObject(shopItem);
                    SerializedProperty prop = so.FindProperty("cardOutline");
                    if (prop != null)
                        prop.objectReferenceValue = outline;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            UpgradeCardView cardView = root.GetComponent<UpgradeCardView>();
            if (cardView != null)
            {
                Outline outline = root.GetComponent<Outline>();
                if (outline != null)
                {
                    SerializedObject so = new SerializedObject(cardView);
                    SerializedProperty prop = so.FindProperty("cardOutline");
                    if (prop != null)
                        prop.objectReferenceValue = outline;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            WinnerScreenUI winner = root.GetComponent<WinnerScreenUI>();
            if (winner != null)
            {
                Transform cardTf = root.transform.Find("WinnerCard");
                Outline outline = cardTf != null ? cardTf.GetComponent<Outline>() : null;
                if (outline != null)
                {
                    SerializedObject so = new SerializedObject(winner);
                    SerializedProperty prop = so.FindProperty("cardOutline");
                    if (prop != null)
                        prop.objectReferenceValue = outline;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Add subtle crisp drop-shadow on non-button-dark texts for readability at 720p/1080p.
            foreach (Text txt in root.GetComponentsInChildren<Text>(true))
            {
                if (txt.color.r + txt.color.g + txt.color.b < 0.6f)
                    continue; // Skip dark labels on bright neon buttons.

                EnsureShadow(txt.gameObject);
            }
        }

        private static void EnsureOutline(GameObject go, Color color, Vector2 distance)
        {
            Outline outline = go.GetComponent<Outline>();
            if (outline == null)
                outline = go.AddComponent<Outline>();

            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private static void EnsureShadow(GameObject go)
        {
            Shadow shadow = go.GetComponent<Shadow>();
            if (shadow == null)
                shadow = go.AddComponent<Shadow>();

            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;
        }
    }
}
#endif
