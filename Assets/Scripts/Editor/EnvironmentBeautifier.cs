#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Entry points for building and validating the full URP-ready LAST SIGNAL island scene.
    /// </summary>
    public static class EnvironmentBeautifier
    {
        [MenuItem("LAST SIGNAL/Build Full Game Scene (Recommended)")]
        public static void BuildFullGame()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>("Assets/Scenes/LastSignal_Island.unity");
        }

        [MenuItem("LAST SIGNAL/Beautify Environment (Rebuild & Save Scene)")]
        public static void Beautify()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
        }

        [MenuItem("LAST SIGNAL/Validate Current Scene Spatial Integrity")]
        public static void ValidateCurrentScene()
        {
            Terrain terrain = Object.FindAnyObjectByType<Terrain>();
            var clearance = new SpatialPlacementUtility.ClearanceTracker();
            SpatialPlacementUtility.ValidateSceneSpatialIntegrity(terrain, clearance);
        }
    }
}
#endif
