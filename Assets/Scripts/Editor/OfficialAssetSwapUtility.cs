#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Helps replace placeholder Official_* objects with FBX meshes dropped into OfficialAssets.
    /// </summary>
    public static class OfficialAssetSwapUtility
    {
        private const string OfficialFolder = "Assets/Art/OfficialAssets";

        [MenuItem("LAST SIGNAL/Refresh Official Asset Folder")]
        public static void PingFolder()
        {
            if (!AssetDatabase.IsValidFolder(OfficialFolder))
            {
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "Art/OfficialAssets"));
                AssetDatabase.Refresh();
            }

            Object folder = AssetDatabase.LoadAssetAtPath<Object>(OfficialFolder);
            Selection.activeObject = folder;
            EditorGUIUtility.PingObject(folder);
            Debug.Log("[LAST SIGNAL] Drop Wooden Crate / Power Cable / Bridge / Military Radio FBX files here, then use Swap helpers.");
        }

        [MenuItem("LAST SIGNAL/Log Official Asset Placeholders In Scene")]
        public static void LogPlaceholders()
        {
            OfficialAssetTag[] tags = Object.FindObjectsByType<OfficialAssetTag>();
            if (tags.Length == 0)
            {
                Debug.LogWarning("[LAST SIGNAL] No OfficialAssetTag found. Build the island scene first.");
                return;
            }

            foreach (OfficialAssetTag tag in tags)
            {
                Debug.Log($"[OFFICIAL] {tag.AssetType} -> {tag.gameObject.name} | {tag.UsageNotes}", tag.gameObject);
            }
        }
    }
}
#endif
