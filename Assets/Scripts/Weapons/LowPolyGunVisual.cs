using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Instantiates textured Low Poly Guns pack FBX models as first-person viewmodels.
    /// </summary>
    public static class LowPolyGunVisual
    {
        public const string PistolPath = "Assets/Low Poly Guns/Models/Guns/pistol1/pistol1.fbx";
        public const string ShotgunPath = "Assets/Low Poly Guns/Models/Guns/shotgun1/shotgun1.fbx";
        public const string AssaultPath = "Assets/Low Poly Guns/Models/Guns/assault1/assault1.fbx";
        public const string SniperPath = "Assets/Low Poly Guns/Models/Guns/sniper1/sniper1.fbx";
        public const string SmgPath = "Assets/Low Poly Guns/Models/Guns/smg1/smg1.fbx";

        public static GameObject BuildGunViewmodel(Transform parent, string assetPath, string name, float targetLength = 0.72f)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            GameObject source = null;
#if UNITY_EDITOR
            source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
#endif
            if (source != null)
            {
                GameObject visual = Object.Instantiate(source, root.transform, false);
                visual.name = "GunMesh";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;

                Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null) Object.Destroy(cols[i]);
                }

                ConvertMaterialsToUrp(visual);
                FitLength(visual, targetLength);
                // Point barrel down +Z (camera forward)
                visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                // Runtime / missing asset fallback block
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "GunFallback";
                Object.Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(0.08f, 0.12f, targetLength);
                body.transform.localPosition = new Vector3(0f, 0f, targetLength * 0.35f);
            }

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.02f, targetLength * 0.92f);
            return root;
        }

        private static void FitLength(GameObject visual, float targetLength)
        {
            Renderer[] rs = visual.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
            {
                if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            }

            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (longest < 0.001f) return;
            float scale = targetLength / longest;
            visual.transform.localScale = Vector3.one * scale;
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
                    if (mat == null) continue;
                    if (mat.shader != null && mat.shader.name.Contains("Universal")) continue;

                    Texture albedo = null;
                    if (mat.HasProperty("_MainTex")) albedo = mat.GetTexture("_MainTex");
                    if (albedo == null && mat.HasProperty("_BaseMap")) albedo = mat.GetTexture("_BaseMap");
                    Texture normal = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;

                    mat.shader = urp;
                    if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    if (normal != null && mat.HasProperty("_BumpMap"))
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                }

                rs[i].materials = mats;
            }
        }
    }
}
