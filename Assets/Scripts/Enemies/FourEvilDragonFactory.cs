using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Spawns the Four Evil Dragons HP pack prefabs as boss / guardian visuals.
    /// </summary>
    public static class FourEvilDragonFactory
    {
        public const string TerrorBringerRed = "Assets/FourEvilDragonsHP/Prefab/DragonTerrorBringer/Red.prefab";
        public const string SoulEaterGrey = "Assets/FourEvilDragonsHP/Prefab/DragonSoulEater/Grey.prefab";
        public const string UsurperPurple = "Assets/FourEvilDragonsHP/Prefab/DragonUsurper/Purple.prefab";
        public const string NightmareGreen = "Assets/FourEvilDragonsHP/Prefab/DragonNightmare/Green.prefab";

        public static readonly string[] BossPrefabPaths =
        {
            TerrorBringerRed,
            SoulEaterGrey,
            UsurperPurple,
            NightmareGreen
        };

        public static readonly string[] BossDisplayNames =
        {
            "TERROR BRINGER",
            "SOUL EATER",
            "THE USURPER",
            "NIGHTMARE"
        };

        public static GameObject AttachPackVisual(Transform host, string prefabPath, float targetHeight = 4.8f)
        {
            if (host == null) return null;
            Transform old = host.Find("FourEvilDragonVisual");
            if (old != null)
            {
#if UNITY_EDITOR
                Object.DestroyImmediate(old.gameObject);
#else
                Object.Destroy(old.gameObject);
#endif
            }

            GameObject prefab = null;
#if UNITY_EDITOR
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
#endif
            if (prefab == null)
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing dragon prefab: {prefabPath}");
                return null;
            }

            GameObject visual = Object.Instantiate(prefab, host, false);
            visual.name = "FourEvilDragonVisual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null)
                {
#if UNITY_EDITOR
                    Object.DestroyImmediate(cols[i]);
#else
                    Object.Destroy(cols[i]);
#endif
                }
            }

            // Disable stray animators without controllers that can spam warnings
            Animator[] anims = visual.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null && anims[i].runtimeAnimatorController == null)
                {
                    anims[i].enabled = false;
                }
            }

            ConvertMaterialsToUrp(visual);
            FitHeight(visual, host, targetHeight);
            return visual;
        }

        private static void FitHeight(GameObject visual, Transform host, float targetHeight)
        {
            Renderer[] rs = visual.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0 || host == null) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
            {
                if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            }

            float h = Mathf.Max(0.05f, b.size.y);
            float scale = targetHeight / h;
            visual.transform.localScale = Vector3.one * scale;

            // Re-measure and sit belly on host origin
            b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
            {
                if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            }

            visual.transform.position += new Vector3(
                host.position.x - b.center.x,
                host.position.y - b.min.y,
                host.position.z - b.center.z);
        }

        private static void ConvertMaterialsToUrp(GameObject go)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null) return;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                Material[] mats = rs[i].materials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || (mat.shader != null && mat.shader.name.Contains("Universal"))) continue;
                    Texture albedo = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    mat.shader = urp;
                    if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
                }

                rs[i].materials = mats;
            }
        }
    }
}
