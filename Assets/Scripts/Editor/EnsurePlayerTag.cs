#if UNITY_EDITOR
using UnityEditor;

namespace Gamora.LastSignal.EditorTools
{
    [InitializeOnLoad]
    public static class EnsurePlayerTag
    {
        static EnsurePlayerTag()
        {
            AddTagIfMissing("Player");
        }

        private static void AddTagIfMissing(string tag)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tags = tagManager.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    return;
                }
            }

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            tagManager.ApplyModifiedProperties();
        }
    }
}
#endif
