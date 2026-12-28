#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace MonsterKnight.UI.Editor
{
    /// <summary>
    /// Configures Unity AudioImporter settings for Assets/_Project/ThirdParty/Audio/:
    /// - Music/*.wav => LoadType.Streaming, Vorbis Quality 70%
    /// - UI_SFX/*.wav => LoadType.DecompressOnLoad, ForceToMono = true
    /// </summary>
    public class AudioImportConfigurator : AssetPostprocessor
    {
        private const string AudioRoot = "Assets/_Project/ThirdParty/Audio/";
        private const string MusicFolder = "Assets/_Project/ThirdParty/Audio/Music/";
        private const string UiSfxFolder = "Assets/_Project/ThirdParty/Audio/UI_SFX/";

        [InitializeOnLoadMethod]
        private static void EnsureAudioImportSettings()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/ThirdParty/Audio" });
                int updated = 0;

                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (importer == null)
                        continue;

                    if (ApplySettingsIfNeeded(importer, path))
                    {
                        importer.SaveAndReimport();
                        updated++;
                    }
                }

                if (updated > 0)
                {
                    Debug.Log($"[AudioImportConfigurator] Applied Streaming/DecompressOnLoad import settings on {updated} audio clips.");
                }
            };
        }

        private void OnPreprocessAudio()
        {
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(AudioRoot, StringComparison.OrdinalIgnoreCase))
                return;

            AudioImporter importer = assetImporter as AudioImporter;
            if (importer != null)
            {
                ApplySettingsIfNeeded(importer, normalized);
            }
        }

        private static bool ApplySettingsIfNeeded(AudioImporter importer, string path)
        {
            string normalized = path.Replace('\\', '/');
            bool isMusic = normalized.StartsWith(MusicFolder, StringComparison.OrdinalIgnoreCase);
            bool isUiSfx = normalized.StartsWith(UiSfxFolder, StringComparison.OrdinalIgnoreCase);

            if (!isMusic && !isUiSfx)
                return false;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool changed = false;

            if (isMusic)
            {
                if (importer.forceToMono)
                {
                    importer.forceToMono = false;
                    changed = true;
                }

                if (settings.loadType != AudioClipLoadType.Streaming)
                {
                    settings.loadType = AudioClipLoadType.Streaming;
                    changed = true;
                }

                if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    changed = true;
                }

                if (Mathf.Abs(settings.quality - 0.70f) > 0.02f)
                {
                    settings.quality = 0.70f;
                    changed = true;
                }
            }
            else if (isUiSfx)
            {
                if (!importer.forceToMono)
                {
                    importer.forceToMono = true;
                    changed = true;
                }

                if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    changed = true;
                }
            }

            if (changed)
            {
                importer.defaultSampleSettings = settings;
            }

            return changed;
        }
    }
}
#endif
