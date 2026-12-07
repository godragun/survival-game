#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Legacy menu hooks redirected to the deterministic full scene builder so official Fab assets
    /// are always cleanly grounded, scaled, and saved with URP materials.
    /// </summary>
    public static class OfficialMeshInstaller
    {
        [MenuItem("LAST SIGNAL/Install Official Meshes Into Scene")]
        public static void InstallIntoScene()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
        }

        [MenuItem("LAST SIGNAL/Build Playable Island + Official Meshes")]
        public static void BuildAndInstall()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
        }
    }
}
#endif
