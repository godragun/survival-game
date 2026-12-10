#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Creates and enforces Universal Render Pipeline (URP) materials for all downloaded
    /// environment assets and official Fab FBX models so zero pink shaders appear.
    /// </summary>
    public static class UrpMaterialConverter
    {
        public const string GeneratedMatFolder = "Assets/Art/Environment/GeneratedMaterials";

        private const string SandTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Sand/Sand_Diffuse.tif";
        private const string SandNormal = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Sand/Sand_Normal.png";
        private const string GrassTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Grass_1/Grass_1_Diffuse.tif";
        private const string GrassNormal = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Grass_1/Grass_1_Normal.png";
        private const string CliffTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Cliff_1/Cliff_1_Diffuse.tif";
        private const string CliffNormal = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Cliff_1/Cliff_1_Normal.png";
        private const string DirtTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Dirt_2/Dirt_2_Diffuse.tif";
        private const string DirtNormal = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Dirt_2/Dirt_2_Normal.png";
        private const string MossRockTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Mossy_Rock/Mossy_Rock_Diffuse.tif";
        private const string MossRockNormal = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Terrain/Textures/Mossy_Rock/Mossy_Rock_Normal.png";
        private const string SkyTex = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Skies/Sky.jpg";
        private const string GrassBillboardA = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Grass/Grass_A.png";
        private const string GrassBillboardB = "Assets/Art/Environment/FreeIslandCollection/Free Island Collection/Environment/Grass/Grass_B.png";

        private const string WaterAlbedo = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Examples Water/Materials/Textures/Water A 0.png";
        private const string WaterNormal = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Examples Water/Materials/Textures/Water N 0.png";
        private const string IslandAlbedo = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Island/Materials/Island A.png";
        private const string IslandNormal = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Island/Materials/Island N.png";
        private const string FlagTex = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Flag/Materials/Flag.png";
        private const string NvBarkAlbedo = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Palm Trees/Materials/Bark A.png";
        private const string NvBarkNormal = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Palm Trees/Materials/Bark N.png";
        private const string NvPalmAlbedo = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Palm Trees/Materials/Palm A.png";
        private const string NvPalmNormal = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Palm Trees/Materials/Palm N.png";
        private const string YughuesPalmTex = "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Textures/Palm trees diffuse.tga";
        private const string YughuesPalmNormal = "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Textures/Palm trees normal.tga";

        private const string CrateAlbedo = "Assets/Art/OfficialAssets/WoodenCrate/Crate_Albedo.png";
        private const string CrateNormal = "Assets/Art/OfficialAssets/WoodenCrate/Crate_Normal.png";
        private const string CrateRough = "Assets/Art/OfficialAssets/WoodenCrate/Crate_Roughness.png";
        private const string CrateAO = "Assets/Art/OfficialAssets/WoodenCrate/Crate_AO.png";

        private const string CableAlbedo = "Assets/Art/OfficialAssets/PowerCable/Power_Cable_vgyiea1aw_Low_1K_BaseColor.jpg";
        private const string CableNormal = "Assets/Art/OfficialAssets/PowerCable/Power_Cable_vgyiea1aw_Low_1K_Normal.jpg";
        private const string CableRough = "Assets/Art/OfficialAssets/PowerCable/Power_Cable_vgyiea1aw_Low_1K_Roughness.jpg";
        private const string CableAO = "Assets/Art/OfficialAssets/PowerCable/Power_Cable_vgyiea1aw_Low_1K_AO.jpg";

        public sealed class MaterialPalette
        {
            public Material Sand;
            public Material Grass;
            public Material Cliff;
            public Material Dirt;
            public Material MossRock;
            public Material IslandMesh;
            public Material Water;
            public Material DeepWater;
            public Material OfficialCrate;
            public Material OfficialCable;
            public Material BridgeWood;
            public Material MilitaryRadio;
            public Material GeneratorMetal;
            public Material DeskWood;
            public Material YughuesPalm;
            public Material NvPalmBark;
            public Material NvPalmFrond;
            public Material Flag;
            public Material[] LighthouseSlots;
            public Material GrassBillboardA;
            public Material GrassBillboardB;
            public Material CanvasTarp;
            public Material RustMetal;
            public Material CorrugatedMetal;
            public Material BoatWood;
            public Material DockPlank;
            public Material PolyBoat;
            public Material FishBodyA;
            public Material FishBodyB;
            public Material FishBodyC;
            public Material MedkitBright;
            public Material FernLeaf;
            public Material HouseWall;
            public Material HouseRoof;
            public Material CloudWhite;
            public Material BirdWhite;
            public Material Skybox;
        }

        public static MaterialPalette BuildPalette()
        {
            ConvertedCache.Clear();
            EnsureFolder(GeneratedMatFolder);

            MaterialPalette p = new MaterialPalette
            {
                Sand = GetOrCreateLit("LS_Sand", SandTex, SandNormal, null, null, Color.white, 8f, 0.2f),
                Grass = GetOrCreateLit("LS_Grass", GrassTex, GrassNormal, null, null, Color.white, 8f, 0.22f),
                Cliff = GetOrCreateLit("LS_Cliff", CliffTex, CliffNormal, null, null, Color.white, 3f, 0.25f),
                Dirt = GetOrCreateLit("LS_Dirt", DirtTex, DirtNormal, null, null, Color.white, 4f, 0.22f),
                MossRock = GetOrCreateLit("LS_MossRock", MossRockTex, MossRockNormal, null, null, Color.white, 2f, 0.28f),
                IslandMesh = GetOrCreateLit("LS_IslandMesh", IslandAlbedo, IslandNormal, null, null, Color.white, 1f, 0.25f),
                Water = CreateWaterMaterial("LS_Water", new Color(0.10f, 0.56f, 0.72f, 0.84f), 180f),
                DeepWater = GetOrCreateLit("LS_DeepWater", SandTex, SandNormal, null, null, new Color(0.04f, 0.24f, 0.38f, 1f), 40f, 0.15f),
                OfficialCrate = GetOrCreateLit("LS_OfficialCrate", CrateAlbedo, CrateNormal, CrateRough, CrateAO, Color.white, 1f, 0.35f),
                OfficialCable = GetOrCreateLit("LS_OfficialCable", CableAlbedo, CableNormal, CableRough, CableAO, Color.white, 1f, 0.4f, enableEmission: true),
                BridgeWood = GetOrCreateLit("LS_BridgeWood", CrateAlbedo, CrateNormal, null, CrateAO, new Color(0.68f, 0.52f, 0.34f), 1.6f, 0.28f),
                MilitaryRadio = GetOrCreateLit("LS_MilitaryRadio", null, null, null, null, new Color(0.24f, 0.30f, 0.22f), 1f, 0.42f, metallic: 0.45f),
                GeneratorMetal = GetOrCreateLit("LS_GeneratorMetal", null, null, null, null, new Color(0.62f, 0.24f, 0.14f), 1f, 0.48f, metallic: 0.55f),
                DeskWood = GetOrCreateLit("LS_DeskWood", CrateAlbedo, CrateNormal, null, CrateAO, new Color(0.75f, 0.62f, 0.48f), 1f, 0.3f),
                YughuesPalm = CreateCutoutDoubleSided("LS_YughuesPalm", YughuesPalmTex, YughuesPalmNormal, 0.35f),
                NvPalmBark = GetOrCreateLit("LS_NVPalmBark", NvBarkAlbedo, NvBarkNormal, null, null, Color.white, 1f, 0.22f),
                NvPalmFrond = CreateCutoutDoubleSided("LS_NVPalmFrond", NvPalmAlbedo, NvPalmNormal, 0.35f),
                Flag = CreateCutoutDoubleSided("LS_Flag", FlagTex, null, 0.35f),
                GrassBillboardA = CreateCutoutDoubleSided("LS_GrassBillboardA", GrassBillboardA, null, 0.4f),
                GrassBillboardB = CreateCutoutDoubleSided("LS_GrassBillboardB", GrassBillboardB, null, 0.4f),
                CanvasTarp = GetOrCreateLit("LS_CanvasTarp", DirtTex, DirtNormal, null, null, new Color(0.56f, 0.52f, 0.36f), 2f, 0.15f),
                RustMetal = GetOrCreateLit("LS_RustMetal", CliffTex, CliffNormal, null, null, new Color(0.52f, 0.25f, 0.15f), 1.5f, 0.38f, metallic: 0.55f),
                CorrugatedMetal = GetOrCreateLit("LS_CorrugatedMetal", CliffTex, CliffNormal, null, null, new Color(0.42f, 0.46f, 0.49f), 3f, 0.52f, metallic: 0.72f),
                BoatWood = GetOrCreateLit("LS_BoatWood", CrateAlbedo, CrateNormal, null, CrateAO, new Color(0.58f, 0.42f, 0.28f), 1.5f, 0.26f),
                DockPlank = GetOrCreateLit(
                    "LS_DockPlank",
                    "Assets/Art/Environment/IslandAssetsURP/Island/Textures/Dock.tga",
                    null, null, null, Color.white, 1.2f, 0.28f),
                PolyBoat = GetOrCreateLit(
                    "LS_PolyBoat",
                    "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Texture/PolyPackBoats.png",
                    null, null, null, Color.white, 1f, 0.35f),
                FishBodyA = GetOrCreateLit("LS_FishBodyA", null, null, null, null, new Color(0.95f, 0.55f, 0.18f), 1f, 0.55f),
                FishBodyB = GetOrCreateLit("LS_FishBodyB", null, null, null, null, new Color(0.85f, 0.88f, 0.92f), 1f, 0.62f),
                FishBodyC = GetOrCreateLit("LS_FishBodyC", null, null, null, null, new Color(0.22f, 0.62f, 0.78f), 1f, 0.58f),
                MedkitBright = GetOrCreateLit("LS_MedkitBright", null, null, null, null, new Color(0.86f, 0.14f, 0.14f), 1f, 0.35f),
                FernLeaf = CreateDoubleSidedLit("LS_FernLeaf", new Color(0.18f, 0.48f, 0.18f), 0.32f),
                HouseWall = GetOrCreateLit("LS_HouseWall", CrateAlbedo, CrateNormal, null, null, new Color(0.74f, 0.58f, 0.40f), 2f, 0.22f),
                HouseRoof = GetOrCreateLit("LS_HouseRoof", DirtTex, DirtNormal, null, null, new Color(0.58f, 0.26f, 0.16f), 3f, 0.20f),
                CloudWhite = GetOrCreateLit("LS_CloudWhite", null, null, null, null, new Color(0.98f, 0.99f, 1.0f), 1f, 0.05f, enableEmission: true, emissionColor: new Color(0.84f, 0.89f, 0.95f)),
                BirdWhite = GetOrCreateLit("LS_BirdWhite", null, null, null, null, new Color(0.98f, 0.97f, 0.94f), 1f, 0.15f, enableEmission: true, emissionColor: new Color(0.82f, 0.85f, 0.88f)),
                Skybox = CreateSkyboxMaterial()
            };

            p.LighthouseSlots = new[]
            {
                GetOrCreateLit("LS_Lighthouse_0", CliffTex, CliffNormal, null, null, new Color(0.42f, 0.38f, 0.34f), 2f, 0.25f),
                GetOrCreateLit("LS_Lighthouse_1", null, null, null, null, new Color(0.88f, 0.85f, 0.82f), 1f, 0.32f),
                GetOrCreateLit("LS_Lighthouse_2", null, null, null, null, new Color(0.72f, 0.22f, 0.18f), 1f, 0.35f),
                GetOrCreateLit("LS_Lighthouse_3", null, null, null, null, new Color(0.22f, 0.24f, 0.26f), 1f, 0.55f, metallic: 0.65f),
                GetOrCreateLit("LS_Lighthouse_4", null, null, null, null, new Color(1f, 0.88f, 0.55f), 1f, 0.9f, enableEmission: true, emissionColor: new Color(1f, 0.82f, 0.4f) * 2.6f)
            };

            return p;
        }

        /// <summary>
        /// Ensures every renderer under root uses a valid URP shader (converting legacy Standard/Built-in materials
        /// or applying fallbackMat if untextured).
        /// </summary>
        public static void EnsureUrpMaterials(GameObject root, Material fallbackMat = null)
        {
            if (root == null) return;
            Shader urpLit = GetUrpLitShader();
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    if (fallbackMat != null) r.sharedMaterial = fallbackMat;
                    continue;
                }

                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    bool missingUrp = mat == null || mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline");
                    bool blankEmbedded = fallbackMat != null && mat != null && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null;
                    if (missingUrp || blankEmbedded)
                    {
                        if (fallbackMat != null)
                        {
                            mats[m] = fallbackMat;
                            changed = true;
                        }
                        else if (mat != null)
                        {
                            mats[m] = ConvertToUrpCopy(mat, urpLit);
                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = mats;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        public static void ApplySlotMaterials(GameObject root, Material[] slotMaterials)
        {
            if (root == null || slotMaterials == null || slotMaterials.Length == 0) return;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] current = r.sharedMaterials;
                Material[] assigned = new Material[current.Length];
                for (int s = 0; s < current.Length; s++)
                {
                    assigned[s] = slotMaterials[Mathf.Min(s, slotMaterials.Length - 1)];
                }

                r.sharedMaterials = assigned;
                EditorUtility.SetDirty(r);
            }
        }

        private static readonly Dictionary<Material, Material> ConvertedCache = new Dictionary<Material, Material>();

        private static Material ConvertToUrpCopy(Material source, Shader urpLit)
        {
            if (ConvertedCache.TryGetValue(source, out Material cached) && cached != null)
            {
                return cached;
            }

            EnsureFolder(GeneratedMatFolder);
            string safeName = "LS_Auto_" + source.name.Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
            string path = $"{GeneratedMatFolder}/{safeName}.mat";

            bool isParticleFire = (source.shader != null &&
                                   (source.shader.name.IndexOf("Particle", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    source.shader.name.IndexOf("Legacy", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    source.shader.name.IndexOf("Unlit", System.StringComparison.OrdinalIgnoreCase) >= 0)) ||
                                  source.name.Equals("Fire", System.StringComparison.OrdinalIgnoreCase) ||
                                  source.name.IndexOf("Flame", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  source.name.IndexOf("Fog", System.StringComparison.OrdinalIgnoreCase) >= 0;
            Shader targetShader = isParticleFire
                ? (Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? urpLit)
                : urpLit;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(targetShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = targetShader;
            }

            if (source.HasProperty("_MainTex") && source.GetTexture("_MainTex") != null)
            {
                Texture tex = source.GetTexture("_MainTex");
                Vector2 scale = source.GetTextureScale("_MainTex");
                Vector2 offset = source.GetTextureOffset("_MainTex");
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", scale);
                    mat.SetTextureOffset("_BaseMap", offset);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", tex);
                    mat.SetTextureScale("_MainTex", scale);
                    mat.SetTextureOffset("_MainTex", offset);
                }
            }

            if (source.HasProperty("_Color"))
            {
                Color c = source.GetColor("_Color");
                if (c.maxColorComponent < 0.01f && c.a > 0.05f) c = Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            }

            if (isParticleFire)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                EditorUtility.SetDirty(mat);
                ConvertedCache[source] = mat;
                return mat;
            }

            if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                mat.EnableKeyword("_NORMALMAP");
                if (source.HasProperty("_BumpScale") && mat.HasProperty("_BumpScale"))
                {
                    mat.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
                }
            }

            if (source.HasProperty("_MetallicGlossMap") && source.GetTexture("_MetallicGlossMap") != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", source.GetTexture("_MetallicGlossMap"));
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (source.HasProperty("_Metallic") && mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            }

            if (mat.HasProperty("_Smoothness"))
            {
                float smooth = source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : 0.30f;
                if (source.name.IndexOf("Nolant", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    smooth = Mathf.Min(smooth, 0.22f);
                }
                mat.SetFloat("_Smoothness", smooth);
            }

            if (source.HasProperty("_OcclusionMap") && source.GetTexture("_OcclusionMap") != null && mat.HasProperty("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap", source.GetTexture("_OcclusionMap"));
                if (source.HasProperty("_OcclusionStrength") && mat.HasProperty("_OcclusionStrength"))
                {
                    mat.SetFloat("_OcclusionStrength", source.GetFloat("_OcclusionStrength"));
                }
            }

            bool hasEmissive = source.IsKeywordEnabled("_EMISSION") ||
                               (source.HasProperty("_EmissionMap") && source.GetTexture("_EmissionMap") != null) ||
                               (source.HasProperty("_EmissionColor") && source.GetColor("_EmissionColor").maxColorComponent > 0.02f);
            if (hasEmissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (source.HasProperty("_EmissionMap") && source.GetTexture("_EmissionMap") != null && mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", source.GetTexture("_EmissionMap"));
                }
                if (source.HasProperty("_EmissionColor") && mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
                }
            }

            if (source.HasProperty("_Mode"))
            {
                int mode = Mathf.RoundToInt(source.GetFloat("_Mode"));
                if (mode == 1) // Cutout
                {
                    if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                    if (source.HasProperty("_Cutoff") && mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = 2450;
                }
                else if (mode >= 2) // Fade / Transparent
                {
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = 3000;
                }
            }

            EditorUtility.SetDirty(mat);
            ConvertedCache[source] = mat;
            return mat;
        }

        public static Material GetOrCreateEmissiveIndicator(string name, Color color)
        {
            return GetOrCreateLit(name, null, null, null, null, color, 1f, 0.65f, metallic: 0.1f, enableEmission: true, emissionColor: color * 1.6f);
        }

        private static Material GetOrCreateLit(
            string name,
            string albedoPath,
            string normalPath,
            string roughPath,
            string aoPath,
            Color baseColor,
            float tiling,
            float smoothness,
            float metallic = 0f,
            bool enableEmission = false,
            Color? emissionColor = null)
        {
            string matPath = $"{GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = GetUrpLitShader();

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D a = string.IsNullOrEmpty(albedoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D n = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            Texture2D r = string.IsNullOrEmpty(roughPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
            Texture2D o = string.IsNullOrEmpty(aoPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            if (a != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", a);
                    mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                }

                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", a);
                    mat.SetTextureScale("_MainTex", new Vector2(tiling, tiling));
                }
            }

            if (n != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", n);
                mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                mat.EnableKeyword("_NORMALMAP");
            }

            if (r != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", r);
            }

            if (o != null && mat.HasProperty("_OcclusionMap"))
            {
                mat.SetTexture("_OcclusionMap", o);
            }

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (enableEmission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emissionColor ?? Color.black);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateCutoutDoubleSided(string name, string albedoPath, string normalPath, float cutoff)
        {
            Material mat = GetOrCreateLit(name, albedoPath, normalPath, null, null, Color.white, 1f, 0.25f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_AlphaToMask")) mat.SetFloat("_AlphaToMask", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = 2450;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateWaterMaterial(string name, Color tint, float tiling)
        {
            string matPath = $"{GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader waterShader = Shader.Find("LastSignal/URPWater");

            if (waterShader == null)
            {
                Material fallback = GetOrCreateLit(name, WaterAlbedo, WaterNormal, null, null, tint, tiling, 0.90f, metallic: 0.08f);
                if (fallback.HasProperty("_BumpScale")) fallback.SetFloat("_BumpScale", 0.55f);
                if (fallback.HasProperty("_Surface")) fallback.SetFloat("_Surface", 1f);
                fallback.SetOverrideTag("RenderType", "Transparent");
                fallback.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                fallback.renderQueue = 3000;
                EditorUtility.SetDirty(fallback);
                return fallback;
            }

            if (mat == null)
            {
                mat = new Material(waterShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = waterShader;
            }

            Texture2D waterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterAlbedo);
            Texture2D waterNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormal);
            if (waterTex != null) mat.SetTexture("_BaseMap", waterTex);
            if (waterNorm != null) mat.SetTexture("_BumpMap", waterNorm);
            mat.SetColor("_ShallowColor", new Color(0.14f, 0.72f, 0.78f, 0.78f));
            mat.SetColor("_DeepColor", new Color(0.03f, 0.24f, 0.44f, 0.94f));
            mat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 0.92f));
            mat.SetFloat("_Tiling", 95f);
            mat.SetFloat("_DepthMaxDistance", 3.8f);
            mat.SetFloat("_FoamDistance", 1.05f);
            mat.SetFloat("_FoamCutoff", 0.36f);
            mat.SetFloat("_WaveSpeed", 0.95f);
            mat.SetFloat("_WaveHeight", 0.055f);
            mat.SetFloat("_WaveFreq", 0.32f);
            mat.SetFloat("_Smoothness", 0.90f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateDoubleSidedLit(string name, Color color, float smoothness)
        {
            Material mat = GetOrCreateLit(name, GrassTex, GrassNormal, null, null, color, 1f, smoothness);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateSkyboxMaterial()
        {
            Texture2D sky = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTex);
            if (sky == null) return null;

            string matPath = $"{GeneratedMatFolder}/LS_Skybox.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader skyShader = Shader.Find("Skybox/Panoramic");
            if (skyShader == null) return null;

            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, matPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }

            if (skyMat.HasProperty("_MainTex")) skyMat.SetTexture("_MainTex", sky);
            if (skyMat.HasProperty("_Tex")) skyMat.SetTexture("_Tex", sky);
            EditorUtility.SetDirty(skyMat);
            return skyMat;
        }

        private static Shader GetUrpLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
#endif
