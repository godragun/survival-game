#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Watches for Temp/LASTSIGNAL_REBUILD.request (written by agents/CI) and runs the full scene bake
    /// inside the already-open Editor, then writes Temp/LASTSIGNAL_REBUILD.result.
    /// </summary>
    [InitializeOnLoad]
    public static class LastSignalAutoRebuild
    {
        private static readonly string RequestPath = Path.Combine("Temp", "LASTSIGNAL_REBUILD.request");
        private static readonly string ResultPath = Path.Combine("Temp", "LASTSIGNAL_REBUILD.result");
        private static readonly string CompileResultPath = Path.Combine("Temp", "LASTSIGNAL_COMPILE.result");

        static LastSignalAutoRebuild()
        {
            EditorApplication.delayCall += TryProcessRequest;
            EditorApplication.delayCall += DisableGameViewGizmos;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            CompilationPipelineHook();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingEditMode)
            {
                DisableGameViewGizmos();
            }
        }

        [MenuItem("LAST SIGNAL/Hide Game View Gizmos")]
        public static void DisableGameViewGizmos()
        {
            try
            {
                System.Type gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return;
                Object[] windows = Resources.FindObjectsOfTypeAll(gvType);
                var prop = gvType.GetProperty("gizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                var field = gvType.GetField("m_Gizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                for (int i = 0; i < windows.Length; i++)
                {
                    if (windows[i] == null) continue;
                    if (prop != null && prop.CanWrite) prop.SetValue(windows[i], false, null);
                    else if (field != null) field.SetValue(windows[i], false);
                    if (windows[i] is EditorWindow ew) ew.Repaint();
                }
            }
            catch { /* ignore reflection differences */ }
        }

        private static void CompilationPipelineHook()
        {
            UnityEditor.Compilation.CompilationPipeline.compilationFinished += OnCompilationFinished;
        }

        private static void OnCompilationFinished(object obj)
        {
            bool ok = !EditorUtility.scriptCompilationFailed;
            File.WriteAllText(CompileResultPath, ok ? "COMPILE_OK" : "COMPILE_FAILED");
            if (!ok)
            {
                Debug.LogError("[LAST SIGNAL] Script compilation failed. See Console.");
            }
            else
            {
                Debug.Log("[LAST SIGNAL] Script compilation OK.");
            }

            EditorApplication.delayCall += TryProcessRequest;
        }

        [MenuItem("LAST SIGNAL/Process Pending Rebuild Request")]
        public static void TryProcessRequest()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (!File.Exists(RequestPath))
            {
                return;
            }

            string mode = File.ReadAllText(RequestPath).Trim();
            try { File.Delete(RequestPath); } catch { /* ignore */ }

            if (EditorUtility.scriptCompilationFailed)
            {
                File.WriteAllText(ResultPath, "FAILED_COMPILE");
                Debug.LogError("[LAST SIGNAL] Rebuild skipped — scripts have compile errors.");
                return;
            }

            if (mode.Contains("export_pc"))
            {
                Debug.Log("[LAST SIGNAL] Auto-export request detected — building standalone Windows PC (.exe)...");
                string exeOut = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Last Signal PC", "Last Signal.exe"));
                bool built = LastSignalPcExporter.RunWindowsBuild(exeOut, openFolderWhenDone: true);
                File.WriteAllText(ResultPath, built ? $"EXPORT_OK|{exeOut}" : "EXPORT_FAILED");
            }
            else if (mode.Contains("rebuild") || mode.Contains("scene") || string.IsNullOrEmpty(mode))
            {
                Debug.Log("[LAST SIGNAL] Auto-rebuild request detected — building full game scene...");
                LastSignalFullSceneBuilder.BuildAndSaveFullScene();
                File.WriteAllText(ResultPath, "REBUILD_OK");
            }
            else if (mode.Contains("compile"))
            {
                File.WriteAllText(ResultPath, EditorUtility.scriptCompilationFailed ? "FAILED_COMPILE" : "COMPILE_OK");
            }
        }
    }
}
#endif
