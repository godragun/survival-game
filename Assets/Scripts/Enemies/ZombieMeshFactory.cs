using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Builds a clean, articulated Infected/Zombie character hierarchy with glowing eyes
    /// and distinct limbs so ZombieZoneSpawner works reliably in any URP scene without external packs.
    /// </summary>
    public static class ZombieMeshFactory
    {
        private static Material skinMat;
        private static Material clothMat;
        private static Material pantsMat;
        private static Material eyeMat;

        public static void BuildVisual(Transform root, out Transform leftArmPivot, out Transform rightArmPivot, out Transform headPivot)
        {
            EnsureMaterials();

            // Legs
            CreatePart(root, "Leg_L", PrimitiveType.Capsule, new Vector3(-0.14f, 0.42f, 0f), new Vector3(0.20f, 0.42f, 0.20f), pantsMat);
            CreatePart(root, "Leg_R", PrimitiveType.Capsule, new Vector3(0.14f, 0.42f, 0f), new Vector3(0.20f, 0.42f, 0.20f), pantsMat);

            // Torso (slightly hunched forward)
            GameObject torso = CreatePart(root, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.08f, 0.04f), new Vector3(0.52f, 0.64f, 0.28f), clothMat);
            torso.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);

            // Head pivot
            GameObject headGo = new GameObject("HeadPivot");
            headGo.transform.SetParent(root, false);
            headGo.transform.localPosition = new Vector3(0f, 1.56f, 0.08f);
            headPivot = headGo.transform;

            CreatePart(headPivot, "Head", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.36f, 0.40f, 0.36f), skinMat);
            CreatePart(headPivot, "Jaw", PrimitiveType.Cube, new Vector3(0f, -0.10f, 0.08f), new Vector3(0.22f, 0.14f, 0.22f), skinMat);
            CreatePart(headPivot, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.08f, 0.04f, 0.16f), new Vector3(0.065f, 0.05f, 0.05f), eyeMat);
            CreatePart(headPivot, "Eye_R", PrimitiveType.Sphere, new Vector3(0.08f, 0.04f, 0.16f), new Vector3(0.065f, 0.05f, 0.05f), eyeMat);

            // Outstretched Zombie Arms
            GameObject armL = new GameObject("ArmPivot_L");
            armL.transform.SetParent(root, false);
            armL.transform.localPosition = new Vector3(-0.34f, 1.32f, 0.04f);
            armL.transform.localRotation = Quaternion.Euler(-68f, 4f, -6f);
            leftArmPivot = armL.transform;
            CreatePart(leftArmPivot, "UpperArm_L", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.30f, 0.15f), skinMat);

            GameObject armR = new GameObject("ArmPivot_R");
            armR.transform.SetParent(root, false);
            armR.transform.localPosition = new Vector3(0.34f, 1.32f, 0.04f);
            armR.transform.localRotation = Quaternion.Euler(-74f, -4f, 6f);
            rightArmPivot = armR.transform;
            CreatePart(rightArmPivot, "UpperArm_R", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.30f, 0.15f), skinMat);
        }

        private static GameObject CreatePart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }

            return go;
        }

        private static void EnsureMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (skinMat == null)
            {
                skinMat = MakeMat("LS_ZombieSkin", urpLit, new Color(0.42f, 0.50f, 0.38f), Color.black, 0.25f);
            }

            if (clothMat == null)
            {
                clothMat = MakeMat("LS_ZombieCloth", urpLit, new Color(0.24f, 0.28f, 0.22f), Color.black, 0.18f);
            }

            if (pantsMat == null)
            {
                pantsMat = MakeMat("LS_ZombiePants", urpLit, new Color(0.16f, 0.17f, 0.19f), Color.black, 0.15f);
            }

            if (eyeMat == null)
            {
                eyeMat = MakeMat("LS_ZombieEye", urpLit, new Color(1f, 0.28f, 0.14f), new Color(1f, 0.24f, 0.08f) * 2.4f, 0.7f);
            }
        }

        private static Material MakeMat(string name, Shader shader, Color color, Color emission, float smoothness)
        {
            Material mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission != Color.black && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }
    }
}
