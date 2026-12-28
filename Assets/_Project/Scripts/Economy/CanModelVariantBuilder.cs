#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterKnight.Economy.Editor
{
    /// <summary>
    /// Builds the 6 colored Soda Can model variant prefabs from SodaCan_jeremy.obj
    /// using the locked STYLE_BIBLE URP materials with subtle emission.
    /// </summary>
    [InitializeOnLoad]
    public static class CanModelVariantBuilder
    {
        private const string ModelAssetPath = "Assets/_Project/ThirdParty/MonsterCan/SodaCan_jeremy.obj";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string PrefabsFolder = "Assets/_Project/Prefabs/Pickups";

        private static readonly string[] Variants =
        {
            "Classic",
            "Red",
            "Blue",
            "Silver",
            "Gold",
            "Purple"
        };

        static CanModelVariantBuilder()
        {
            EditorApplication.delayCall += EnsureAllPrefabsExist;
        }

        private static void EnsureAllPrefabsExist()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            for (int i = 0; i < Variants.Length; i++)
            {
                string prefabPath = $"{PrefabsFolder}/CanModel_{Variants[i]}.prefab";
                if (!File.Exists(prefabPath))
                {
                    BuildAllPrefabs(logSummary: true);
                    return;
                }
            }
        }

        /// <summary>
        /// Rebuilds all 6 CanModel_* prefabs in Assets/_Project/Prefabs/Pickups/.
        /// </summary>
        [MenuItem("MonsterKnight/Phase 4/Rebuild 6 CanModel Prefabs")]
        public static void RebuildAllFromMenu()
        {
            BuildAllPrefabs(logSummary: true);
        }

        public static void BuildAllPrefabs(bool logSummary)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[CanModelVariantBuilder] Model not found at {ModelAssetPath}");
                return;
            }

            if (!AssetDatabase.IsValidFolder(PrefabsFolder))
                Directory.CreateDirectory(PrefabsFolder);

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            int builtCount = 0;

            try
            {
                foreach (string variant in Variants)
                {
                    string matPath = $"{MaterialsFolder}/Mat_CanModel_{variant}.mat";
                    Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (bodyMat == null)
                    {
                        Debug.LogWarning($"[CanModelVariantBuilder] Material not found at {matPath}");
                        continue;
                    }

                    GameObject instance = PrefabUtility.InstantiatePrefab(modelAsset, previewScene) as GameObject;
                    if (instance == null)
                        continue;

                    try
                    {
                        instance.name = $"CanModel_{variant}";
                        instance.transform.position = Vector3.zero;
                        instance.transform.rotation = Quaternion.identity;
                        instance.transform.localScale = Vector3.one;

                        // Keep CanModel_* purely visual without accidental physics colliders.
                        Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
                        if (colliders.Length > 0)
                        {
                            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                            foreach (Collider col in colliders)
                            {
                                if (col != null)
                                    UnityEngine.Object.DestroyImmediate(col);
                            }
                        }

                        // Swap only the Body material slot so metallic Rim and contrasting Stripe stay intact.
                        foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            Material[] mats = renderer.sharedMaterials;
                            bool changed = false;
                            for (int i = 0; i < mats.Length; i++)
                            {
                                if (mats[i] != null && mats[i].name.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    mats[i] = bodyMat;
                                    changed = true;
                                }
                            }

                            if (changed)
                                renderer.sharedMaterials = mats;
                        }

                        string outPath = $"{PrefabsFolder}/CanModel_{variant}.prefab";
                        PrefabUtility.SaveAsPrefabAsset(instance, outPath);
                        builtCount++;
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(instance);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
                Debug.Log($"[CanModelVariantBuilder] Built {builtCount}/6 CanModel_* prefabs in {PrefabsFolder}.");
        }
    }
}
#endif
