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
            CompilationPipelineHook();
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

            if (mode.Contains("rebuild") || mode.Contains("scene") || string.IsNullOrEmpty(mode))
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
