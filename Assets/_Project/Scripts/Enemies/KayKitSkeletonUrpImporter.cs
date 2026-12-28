#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MonsterKnight.Enemies.Editor
{
    /// <summary>
    /// Ensures all KayKit Skeletons FBX imports disable automatic mesh colliders
    /// and bind cleanly to a URP Lit material textured with skeleton_texture.png.
    /// </summary>
    public class KayKitSkeletonUrpImporter : AssetPostprocessor
    {
        private const string KayKitRoot = "Assets/_Project/ThirdParty/KayKit_Skeletons/";
        private const string TexturePath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Characters/skeleton_texture.png";
        private const string MaterialPath = "Assets/_Project/ThirdParty/KayKit_Skeletons/Mat_KayKit_Skeleton.mat";

        [InitializeOnLoadMethod]
        private static void EnsureMaterialAndRemap()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                bool needReimport = !File.Exists(MaterialPath);
                Material mat = GetOrCreateUrpMaterial();
                if (mat == null || !needReimport)
                    return;

                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/ThirdParty/KayKit_Skeletons" });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path))
                        continue;

                    ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer == null)
                        continue;

                    importer.addCollider = false;
                    RemapAllModelMaterials(importer, mat);
                    importer.SaveAndReimport();
                }

                Debug.Log($"[KayKitSkeletonUrpImporter] Configured URP material {MaterialPath} across {guids.Length} KayKit Skeleton FBX assets.");
            };
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(KayKitRoot, StringComparison.OrdinalIgnoreCase))
                return;

            ModelImporter importer = assetImporter as ModelImporter;
            if (importer == null)
                return;

            importer.addCollider = false;
        }

        private Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            if (!assetPath.Replace('\\', '/').StartsWith(KayKitRoot, StringComparison.OrdinalIgnoreCase))
                return null;

            return GetOrCreateUrpMaterial();
        }

        private static void RemapAllModelMaterials(ModelImporter importer, Material urpMat)
        {
            // Also map standard KayKit embedded material names explicitly.
            string[] commonNames = { "skeleton", "Skeleton", "skeleton_mat", "Material", "Default-Material" };
            foreach (string matName in commonNames)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), matName), urpMat);
            }
        }

        private static Material GetOrCreateUrpMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                return mat;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            bool isNew = mat == null;
            if (isNew)
            {
                mat = new Material(urpLit)
                {
                    name = "Mat_KayKit_Skeleton"
                };
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            if (tex != null)
                mat.SetTexture("_BaseMap", tex);

            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.05f);
            mat.SetFloat("_Smoothness", 0.25f);

            if (isNew)
            {
                AssetDatabase.CreateAsset(mat, MaterialPath);
                AssetDatabase.SaveAssets();
            }

            return mat;
        }
    }
}
#endif
