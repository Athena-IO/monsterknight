#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MonsterKnight.EditorTools
{
    /// <summary>
    /// Creates and applies a dramatic URP-ready Procedural Arena Skybox (moody twilight indigo
    /// with warm amber horizon) + subtle matching atmospheric fog so Monster Green (#44FF1A),
    /// Electric Blue (#00B4FF), and Gold Parry VFX pop vividly!
    /// Zero external downloads needed.
    /// </summary>
    public static class ArenaSkyboxSetup
    {
        private const string SkyMatPath = "Assets/_Project/Materials/Mat_Sky_Arena.mat";

        [MenuItem("MonsterKnight/Environment/Apply Dramatic Arena Skybox (Twilight)")]
        public static void ApplyTwilightArenaSkybox()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
            {
                Debug.LogError("[ArenaSkyboxSetup] Shader 'Skybox/Procedural' not found!");
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, SkyMatPath);
            }
            else
            {
                mat.shader = skyShader;
            }

            // Moody dark-fantasy twilight palette aligned with STYLE_BIBLE.md (#0D0F0E / #3F240C / #44FF1A)
            if (mat.HasProperty("_SunDisk")) mat.SetFloat("_SunDisk", 2f); // High Quality
            if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", 0.035f);
            if (mat.HasProperty("_SunSizeConvergence")) mat.SetFloat("_SunSizeConvergence", 6f);
            if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 1.45f);
            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", new Color(0.14f, 0.19f, 0.34f, 1f));
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", new Color(0.12f, 0.09f, 0.07f, 1f));
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 0.95f);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            RenderSettings.skybox = mat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.14f, 0.13f, 0.17f, 1f);
            RenderSettings.fogDensity = 0.0065f;

            // Tilt Directional Light slightly lower for cinematic twilight glow if present
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(22f, -35f, 0f);
                sun.color = new Color(1f, 0.84f, 0.66f, 1f);
                sun.intensity = 1.15f;
                EditorUtility.SetDirty(sun);
            }

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log("[ArenaSkyboxSetup] Applied Mat_Sky_Arena (Procedural Twilight Skybox + Atmospheric Fog) and saved scene!");
        }

        [MenuItem("MonsterKnight/Environment/Add Realistic Rain Weather")]
        public static void AddRealisticRainWeather()
        {
            const string rainClipPath = "Assets/_Project/Audio/Generated_SFX/sfx_rain_ambience_loop.wav";
            GameObject existing = GameObject.Find("RainWeather");
            if (existing == null)
            {
                existing = new GameObject("RainWeather");
            }

            var weather = existing.GetComponent<MonsterKnight.Environment.RealisticRainWeather>();
            if (weather == null)
            {
                weather = existing.AddComponent<MonsterKnight.Environment.RealisticRainWeather>();
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(rainClipPath);
            if (clip != null)
            {
                SerializedObject so = new SerializedObject(weather);
                SerializedProperty clipProp = so.FindProperty("rainAmbienceClip");
                if (clipProp != null) clipProp.objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning($"[ArenaSkyboxSetup] Rain ambience clip not found at '{rainClipPath}'. Assign manually on RealisticRainWeather.");
            }

            EditorUtility.SetDirty(existing);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log("[ArenaSkyboxSetup] Added RealisticRainWeather (Streaks + Ground Ripples + Mist + Rain Audio Loop) and saved scene!");
        }
    }
}
#endif
