#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamora.LastSignal.EditorTools
{
    public static class LastSignalEditorMenu
    {
        [MenuItem("LAST SIGNAL/Build Playable Island Scene")]
        public static void BuildIslandSceneMenu()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
        }

        public static void BuildIslandScene()
        {
            LastSignalFullSceneBuilder.BuildAndSaveFullScene();
        }

        [MenuItem("LAST SIGNAL/Create AutoLoader In Current Scene")]
        public static void CreateAutoLoader()
        {
            if (Object.FindAnyObjectByType<LastSignalAutoLoader>() != null)
            {
                Debug.Log("[LAST SIGNAL] AutoLoader already exists.");
                return;
            }

            GameObject go = new GameObject("LAST_SIGNAL_AutoLoader");
            go.AddComponent<LastSignalAutoLoader>();
            Undo.RegisterCreatedObjectUndo(go, "Create LAST SIGNAL AutoLoader");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }
}
#endif
