#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Configures PC build identity (Product Name, Company Name, Custom Icon) and exports a double-clickable
    /// standalone Windows (.exe) folder for LAST SIGNAL.
    /// </summary>
    public static class LastSignalPcExporter
    {
        public const string DefaultGameTitle = "Last Signal";
        public const string DefaultCompanyName = "Godragun Studio";
        public const string IconAssetPath = "Assets/Art/UI/LastSignal_Icon.png";
        public const string SceneAssetPath = "Assets/Scenes/LastSignal_Island.unity";

        [MenuItem("LAST SIGNAL/Apply Game Name & Custom Icon")]
        public static void ApplyGameNameAndIcon()
        {
            PlayerSettings.companyName = DefaultCompanyName;
            PlayerSettings.productName = DefaultGameTitle;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            EnsureBuildSceneIncluded();
            ApplyCustomIconAsset();

            AssetDatabase.SaveAssets();
            Debug.Log($"[LAST SIGNAL] Applied Game Name '{PlayerSettings.productName}', Company '{PlayerSettings.companyName}', and Standalone Windows Icon from '{IconAssetPath}'.");
        }

        [MenuItem("LAST SIGNAL/Export Windows PC Build (.exe)")]
        public static void ExportWindowsPcBuildInteractive()
        {
            string defaultFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Last Signal PC"));
            if (!Directory.Exists(defaultFolder)) Directory.CreateDirectory(defaultFolder);

            string exePath = EditorUtility.SaveFilePanel(
                "Export LAST SIGNAL (Windows PC .exe)",
                defaultFolder,
                "Last Signal",
                "exe");

            if (string.IsNullOrWhiteSpace(exePath)) return;
            RunWindowsBuild(exePath, openFolderWhenDone: true);
        }

        public static bool RunWindowsBuild(string exePath, bool openFolderWhenDone = true)
        {
            ApplyGameNameAndIcon();

            // Clean old level0 / Data folder so stale or partial scene data never lingers across rebuilds
            string dataDir = Path.Combine(Path.GetDirectoryName(exePath) ?? "", Path.GetFileNameWithoutExtension(exePath) + "_Data");
            if (Directory.Exists(dataDir))
            {
                try { Directory.Delete(dataDir, true); } catch { /* ignore locked temp */ }
            }

            // Rebuild & save latest scene + bind all runtime prefab/material references & URP conversions for standalone player
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
            LastSignalStoryExpansionMenu.BuildFullStoryExpansion();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string targetDir = Path.GetDirectoryName(exePath);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneAssetPath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[LAST SIGNAL] Windows PC Build SUCCEEDED! Double-click: {exePath} ({summary.totalSize / (1024f * 1024f):F1} MB)");
                if (openFolderWhenDone)
                {
                    EditorUtility.RevealInFinder(exePath);
                }
                return true;
            }

            Debug.LogError($"[LAST SIGNAL] Windows PC Build ended with {summary.result} ({summary.totalErrors} errors). Check Console for details.");
            return false;
        }

        private static void EnsureBuildSceneIncluded()
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (string.Equals(existing[i].path, SceneAssetPath, StringComparison.OrdinalIgnoreCase))
                {
                    if (!existing[i].enabled)
                    {
                        existing[i].enabled = true;
                        EditorBuildSettings.scenes = existing;
                    }
                    return;
                }
            }

            var updated = new EditorBuildSettingsScene[existing.Length + 1];
            updated[0] = new EditorBuildSettingsScene(SceneAssetPath, true);
            Array.Copy(existing, 0, updated, 1, existing.Length);
            EditorBuildSettings.scenes = updated;
        }

        public static void ApplyCustomIconAsset()
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", IconAssetPath))))
            {
                Debug.LogWarning($"[LAST SIGNAL] Custom icon not found yet at '{IconAssetPath}'.");
                return;
            }

            AssetDatabase.ImportAsset(IconAssetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.GUI) { importer.textureType = TextureImporterType.GUI; changed = true; }
                if (!importer.isReadable) { importer.isReadable = true; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (changed) importer.SaveAndReimport();
            }

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
            if (iconTex == null) return;

            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            if (sizes == null || sizes.Length == 0)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { iconTex }, IconKind.Application);
            }
            else
            {
                Texture2D[] icons = new Texture2D[sizes.Length];
                for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
            }
        }
    }
}
#endif
