using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Builds a realistic multi-part 3D Survival Sword (tapered diamond-section steel blade,
    /// curved brass crossguard, contoured leather grip, and faceted pommel) at runtime or in Editor.
    /// </summary>
    public static class SwordMeshFactory
    {
        private static Mesh cachedBlade;
        private static Mesh cachedGuard;
        private static Mesh cachedPommel;

        public static GameObject BuildSwordVisualHierarchy(Transform parent, string name = "SurvivalSwordModel")
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            Material steelMat = CreateLitMat("LS_SwordSteel", new Color(0.78f, 0.82f, 0.87f), metallic: 0.90f, smoothness: 0.84f);
            Material brassMat = CreateLitMat("LS_SwordBrass", new Color(0.72f, 0.56f, 0.24f), metallic: 0.85f, smoothness: 0.68f);
            Material leatherMat = CreateLitMat("LS_SwordLeather", new Color(0.24f, 0.14f, 0.08f), metallic: 0.05f, smoothness: 0.25f);

            // Leather grip (cylinder)
            GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            grip.name = "SwordGrip";
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, -0.11f, 0f);
            grip.transform.localScale = new Vector3(0.030f, 0.095f, 0.024f);
            DestroyCollider(grip);
            grip.GetComponent<Renderer>().sharedMaterial = leatherMat;

            // Faceted pommel
            GameObject pommel = new GameObject("SwordPommel");
            pommel.transform.SetParent(root.transform, false);
            pommel.transform.localPosition = new Vector3(0f, -0.215f, 0f);
            pommel.AddComponent<MeshFilter>().sharedMesh = GetPommelMesh();
            pommel.AddComponent<MeshRenderer>().sharedMaterial = brassMat;

            // Curved crossguard
            GameObject guard = new GameObject("SwordGuard");
            guard.transform.SetParent(root.transform, false);
            guard.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            guard.AddComponent<MeshFilter>().sharedMesh = GetGuardMesh();
            guard.AddComponent<MeshRenderer>().sharedMaterial = brassMat;

            // Tapered diamond-section steel blade
            GameObject blade = new GameObject("SwordBlade");
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = Vector3.zero;
            blade.AddComponent<MeshFilter>().sharedMesh = GetBladeMesh();
            blade.AddComponent<MeshRenderer>().sharedMaterial = steelMat;

            return root;
        }

        private static Mesh GetBladeMesh()
        {
            if (cachedBlade != null) return cachedBlade;

            // Cross-section stations along Y from y=0 (hilt) to y=0.68 (sharp tip)
            float[] ys = { 0.00f, 0.08f, 0.36f, 0.56f, 0.68f };
            float[] halfZ = { 0.028f, 0.026f, 0.024f, 0.017f, 0.0005f }; // blade width
            float[] halfX = { 0.0065f, 0.0060f, 0.0050f, 0.0036f, 0.0005f }; // spine thickness

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // 4 diamond vertices per ring: FrontEdge(+Z), RightRidge(+X), BackEdge(-Z), LeftRidge(-X)
            for (int i = 0; i < ys.Length - 1; i++)
            {
                Vector3[] r0 = Ring(ys[i], halfX[i], halfZ[i]);
                Vector3[] r1 = Ring(ys[i + 1], halfX[i + 1], halfZ[i + 1]);
                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;
                    AddQuad(verts, tris, r0[side], r1[side], r1[next], r0[next]);
                }
            }

            Mesh m = new Mesh { name = "RealisticSwordBlade" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedBlade = m;
            return m;
        }

        private static Mesh GetGuardMesh()
        {
            if (cachedGuard != null) return cachedGuard;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            // 5-segment swept guard along Z (-0.095 .. +0.095)
            float[] zs = { -0.095f, -0.048f, 0f, 0.048f, 0.095f };
            float[] ys = { 0.014f, 0.002f, -0.002f, 0.002f, 0.014f };
            float[] hx = { 0.010f, 0.015f, 0.018f, 0.015f, 0.010f };
            float[] hy = { 0.006f, 0.009f, 0.011f, 0.009f, 0.006f };

            for (int i = 0; i < zs.Length - 1; i++)
            {
                Vector3[] c0 = BoxRing(zs[i], ys[i], hx[i], hy[i]);
                Vector3[] c1 = BoxRing(zs[i + 1], ys[i + 1], hx[i + 1], hy[i + 1]);
                for (int s = 0; s < 4; s++)
                {
                    int n = (s + 1) % 4;
                    AddQuad(verts, tris, c0[s], c1[s], c1[n], c0[n]);
                }
            }

            // End caps
            Vector3[] start = BoxRing(zs[0], ys[0], hx[0], hy[0]);
            AddQuad(verts, tris, start[3], start[2], start[1], start[0]);
            Vector3[] end = BoxRing(zs[^1], ys[^1], hx[^1], hy[^1]);
            AddQuad(verts, tris, end[0], end[1], end[2], end[3]);

            Mesh m = new Mesh { name = "RealisticSwordGuard" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedGuard = m;
            return m;
        }

        private static Mesh GetPommelMesh()
        {
            if (cachedPommel != null) return cachedPommel;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 top = new Vector3(0f, 0.022f, 0f);
            Vector3 bot = new Vector3(0f, -0.026f, 0f);
            Vector3[] mid =
            {
                new Vector3(0f, 0f, 0.024f),
                new Vector3(0.020f, 0f, 0f),
                new Vector3(0f, 0f, -0.024f),
                new Vector3(-0.020f, 0f, 0f)
            };

            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                AddTri(verts, tris, mid[i], top, mid[n]);
                AddTri(verts, tris, mid[n], bot, mid[i]);
            }

            Mesh m = new Mesh { name = "RealisticSwordPommel" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedPommel = m;
            return m;
        }

        private static Vector3[] Ring(float y, float rx, float rz)
        {
            return new[]
            {
                new Vector3(0f, y, rz),
                new Vector3(rx, y, 0f),
                new Vector3(0f, y, -rz),
                new Vector3(-rx, y, 0f)
            };
        }

        private static Vector3[] BoxRing(float z, float cy, float hx, float hy)
        {
            return new[]
            {
                new Vector3(-hx, cy + hy, z),
                new Vector3( hx, cy + hy, z),
                new Vector3( hx, cy - hy, z),
                new Vector3(-hx, cy - hy, z)
            };
        }

        private static void AddQuad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int idx = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.Add(idx); t.Add(idx + 1); t.Add(idx + 2);
            t.Add(idx); t.Add(idx + 2); t.Add(idx + 3);
        }

        private static void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(idx); t.Add(idx + 1); t.Add(idx + 2);
        }

        private static Material CreateLitMat(string name, Color c, float metallic, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }
    }
}
