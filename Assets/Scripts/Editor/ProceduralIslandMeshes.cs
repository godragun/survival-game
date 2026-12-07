#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Generates persistent 3D meshes in Assets/Art/Environment/GeneratedMeshes:
    /// - Subdivided Ocean grid for smooth URP vertex waves
    /// - Sculpted faceted coastal rocks / cliff boulders (replacing primitive spheres)
    /// - Multi-blade 3D tropical fern / bush rosettes
    /// </summary>
    public static class ProceduralIslandMeshes
    {
        private const string MeshFolder = "Assets/Art/Environment/GeneratedMeshes";

        public static Mesh GetOrCreateOceanGrid(float size = 640f, int resolution = 112)
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/LastSignal_OceanGrid.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "LastSignal_OceanGrid" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            int vertCount = (resolution + 1) * (resolution + 1);
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var normals = new Vector3[vertCount];
            var tris = new int[resolution * resolution * 6];

            float half = size * 0.5f;
            int idx = 0;
            for (int z = 0; z <= resolution; z++)
            {
                float vz = (float)z / resolution;
                for (int x = 0; x <= resolution; x++)
                {
                    float vx = (float)x / resolution;
                    verts[idx] = new Vector3((vx * size) - half, 0f, (vz * size) - half);
                    uvs[idx] = new Vector2(vx, vz);
                    normals[idx] = Vector3.up;
                    idx++;
                }
            }

            int t = 0;
            int stride = resolution + 1;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int bl = z * stride + x;
                    int br = bl + 1;
                    int tl = bl + stride;
                    int tr = tl + 1;
                    tris[t++] = bl; tris[t++] = tl; tris[t++] = tr;
                    tris[t++] = bl; tris[t++] = tr; tris[t++] = br;
                }
            }

            mesh.Clear();
            mesh.indexFormat = vertCount > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh GetOrCreateSculptedRock(int variant)
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/LastSignal_Rock_{variant}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = $"LastSignal_Rock_{variant}" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            // Build faceted rock from subdivided octahedron/icosahedron with deterministic noise displacement
            BuildIcosahedron(1, out List<Vector3> verts, out List<int> tris);

            float seed = (variant + 1) * 19.37f;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 dir = verts[i].normalized;
                float n1 = Mathf.PerlinNoise(dir.x * 1.9f + seed, dir.z * 1.9f + seed);
                float n2 = Mathf.PerlinNoise(dir.y * 2.4f + seed * 0.7f, (dir.x + dir.z) * 1.6f);
                float r = 0.72f + n1 * 0.42f + n2 * 0.24f;

                Vector3 p = dir * r;
                // Slightly wider base, natural cliff bevel
                p.x *= 1.15f + (variant % 2) * 0.18f;
                p.z *= 1.05f + ((variant + 1) % 2) * 0.16f;
                if (p.y < -0.15f)
                {
                    p.y = Mathf.Lerp(p.y, -0.25f, 0.55f);
                }

                verts[i] = p;
            }

            // Duplicate vertices per triangle for crisp faceted low-poly rock shading
            var flatVerts = new Vector3[tris.Count];
            var flatUvs = new Vector2[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                Vector3 v = verts[tris[i]];
                flatVerts[i] = v;
                flatUvs[i] = new Vector2(v.x * 0.5f + 0.5f, v.z * 0.5f + v.y * 0.35f);
                flatTris[i] = i;
            }

            mesh.Clear();
            mesh.vertices = flatVerts;
            mesh.uv = flatUvs;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh GetOrCreateTropicalFern(int variant)
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/LastSignal_Fern_{variant}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = $"LastSignal_Fern_{variant}" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int blades = 9 + (variant % 3) * 2;
            for (int b = 0; b < blades; b++)
            {
                float angle = (b / (float)blades) * Mathf.PI * 2f + variant * 0.4f;
                float tilt = 0.55f + (b % 3) * 0.18f;
                float length = 0.95f + ((b + variant) % 3) * 0.18f;
                float width = 0.24f;

                Vector3 forward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 right = new Vector3(-forward.z, 0f, forward.x);

                int baseIdx = verts.Count;
                const int segs = 4;
                for (int s = 0; s <= segs; s++)
                {
                    float t = s / (float)segs;
                    float archY = Mathf.Sin(t * Mathf.PI * 0.68f) * tilt * length * 0.72f + (1f - t) * 0.03f;
                    float outDist = t * length;
                    float w = width * Mathf.Sin(Mathf.Clamp01(0.15f + t * 0.85f) * Mathf.PI);

                    Vector3 center = forward * outDist + Vector3.up * archY;
                    verts.Add(center - right * w);
                    verts.Add(center + right * w);
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                }

                for (int s = 0; s < segs; s++)
                {
                    int row0 = baseIdx + s * 2;
                    int row1 = row0 + 2;
                    tris.Add(row0); tris.Add(row1); tris.Add(row0 + 1);
                    tris.Add(row0 + 1); tris.Add(row1); tris.Add(row1 + 1);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh GetOrCreateCloudMesh(int variant)
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/LastSignal_Cloud_{variant}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = $"LastSignal_Cloud_{variant}" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            // Build stylized puffy cumulus cloud from displaced low-poly lobes
            BuildIcosahedron(1, out List<Vector3> baseVerts, out List<int> baseTris);

            var allVerts = new List<Vector3>();
            var allTris = new List<int>();
            Vector4[] lobes =
            {
                new Vector4(0f, 0f, 0f, 2.2f),
                new Vector4(-1.8f, -0.3f, 0.3f, 1.55f),
                new Vector4(1.9f, -0.25f, -0.2f, 1.65f),
                new Vector4(0.3f, 0.85f, 0.25f, 1.45f),
                new Vector4(-0.9f, 0.55f, -0.5f, 1.25f + (variant % 2) * 0.25f)
            };

            for (int l = 0; l < lobes.Length; l++)
            {
                int offset = allVerts.Count;
                Vector3 center = new Vector3(lobes[l].x, lobes[l].y, lobes[l].z);
                float r = lobes[l].w;
                for (int v = 0; v < baseVerts.Count; v++)
                {
                    Vector3 p = baseVerts[v] * r;
                    p.y *= 0.62f; // flat cloud base
                    allVerts.Add(center + p);
                }

                for (int t = 0; t < baseTris.Count; t++)
                {
                    allTris.Add(offset + baseTris[t]);
                }
            }

            mesh.Clear();
            mesh.SetVertices(allVerts);
            mesh.SetTriangles(allTris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh GetOrCreateBirdBodyMesh()
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/LastSignal_BirdBody.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "LastSignal_BirdBody" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            // Sleek tapered seagull body along Z (tail -0.35 -> chest 0.12 -> beak +0.38)
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 beak = new Vector3(0f, 0.02f, 0.38f);
            Vector3 tailL = new Vector3(-0.08f, 0.01f, -0.36f);
            Vector3 tailR = new Vector3( 0.08f, 0.01f, -0.36f);
            Vector3 top = new Vector3(0f, 0.08f, 0.04f);
            Vector3 bot = new Vector3(0f, -0.06f, 0.04f);
            Vector3 midL = new Vector3(-0.07f, 0.01f, 0.06f);
            Vector3 midR = new Vector3( 0.07f, 0.01f, 0.06f);

            AddTri(verts, tris, midL, top, beak);
            AddTri(verts, tris, top, midR, beak);
            AddTri(verts, tris, midR, bot, beak);
            AddTri(verts, tris, bot, midL, beak);

            AddTri(verts, tris, top, midL, tailL);
            AddTri(verts, tris, top, tailL, tailR);
            AddTri(verts, tris, top, tailR, midR);
            AddTri(verts, tris, bot, tailL, midL);
            AddTri(verts, tris, bot, tailR, tailL);
            AddTri(verts, tris, bot, midR, tailR);

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh GetOrCreateBirdWingMesh(bool rightSide)
        {
            UrpMaterialConverter.EnsureFolder(MeshFolder);
            string suffix = rightSide ? "R" : "L";
            string path = $"{MeshFolder}/LastSignal_BirdWing_{suffix}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = $"LastSignal_BirdWing_{suffix}" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            float s = rightSide ? 1f : -1f;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Swept wing root -> mid elbow -> sharp wingtip (double-sided)
            Vector3 rF = new Vector3(0.05f * s, 0.02f, 0.14f);
            Vector3 rB = new Vector3(0.05f * s, 0.01f, -0.10f);
            Vector3 mF = new Vector3(0.38f * s, 0.06f, 0.08f);
            Vector3 mB = new Vector3(0.36f * s, 0.04f, -0.12f);
            Vector3 tip = new Vector3(0.76f * s, 0.01f, -0.18f);

            void AddDoubleTri(Vector3 a, Vector3 b, Vector3 c)
            {
                AddTri(verts, tris, a, b, c);
                AddTri(verts, tris, c, b, a);
            }

            AddDoubleTri(rF, mF, mB);
            AddDoubleTri(rF, mB, rB);
            AddDoubleTri(mF, tip, mB);

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        private static void BuildIcosahedron(int subdivisions, out List<Vector3> verts, out List<int> tris)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            verts = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<int>(tris.Count * 4);
                var midCache = new Dictionary<long, int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(a, b, verts, midCache);
                    int bc = Midpoint(b, c, verts, midCache);
                    int ca = Midpoint(c, a, verts, midCache);
                    next.Add(a); next.Add(ab); next.Add(ca);
                    next.Add(b); next.Add(bc); next.Add(ab);
                    next.Add(c); next.Add(ca); next.Add(bc);
                    next.Add(ab); next.Add(bc); next.Add(ca);
                }

                tris = next;
            }
        }

        private static int Midpoint(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long key = i0 < i1 ? (((long)i0 << 32) | (uint)i1) : (((long)i1 << 32) | (uint)i0);
            if (cache.TryGetValue(key, out int idx)) return idx;
            Vector3 mid = ((verts[i0] + verts[i1]) * 0.5f).normalized;
            idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }
    }
}
#endif
