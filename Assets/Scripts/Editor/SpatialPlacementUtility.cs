#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Deterministic terrain sculpting, Renderer.bounds surface grounding, anti-overlap clearance
    /// tracking, bridge deck alignment, and scene spatial validation for LAST SIGNAL.
    /// </summary>
    public static class SpatialPlacementUtility
    {
        public const float TerrainSizeX = 340f;
        public const float TerrainSizeZ = 340f;
        public const float TerrainMaxHeight = 24f;
        public const float TerrainBaseY = -5f;
        public const float WaterLevelY = 0.0f;
        public const float BridgeDeckTopY = 2.60f;

        private const string TerrainAssetPath = "Assets/Scenes/LastSignal_Terrain.asset";

        private const string LayerCliff1 = "Assets/_TerrainAutoUpgrade/layer_Cliff_1_DiffuseCliff_1_Normaleda51f90c7f37482.terrainlayer";
        private const string LayerDirt1 = "Assets/_TerrainAutoUpgrade/layer_Dirt_1_DiffuseDirt_1_Normal2023054508611406.terrainlayer";
        private const string LayerGrass1 = "Assets/_TerrainAutoUpgrade/layer_Grass_1_DiffuseGrass_1_Normal2023054508611406.terrainlayer";
        private const string LayerGrass2 = "Assets/_TerrainAutoUpgrade/layer_Grass_2_DiffuseGrass_2_Normal2023054508611406.terrainlayer";
        private const string LayerMossRock = "Assets/_TerrainAutoUpgrade/layer_Mossy_Rock_DiffuseMossy_Rock_Normal2023054508611406.terrainlayer";
        private const string LayerSand = "Assets/_TerrainAutoUpgrade/layer_Sand_DiffuseSand_Normal2023054508611406.terrainlayer";

        public sealed class ClearanceTracker
        {
            private readonly List<(Vector2 pos, float radius, string label)> occupied =
                new List<(Vector2 pos, float radius, string label)>();

            public IReadOnlyList<(Vector2 pos, float radius, string label)> Entries => occupied;

            public void Reserve(Vector3 worldPos, float radius, string label)
            {
                occupied.Add((new Vector2(worldPos.x, worldPos.z), Mathf.Max(0.25f, radius), label));
            }

            public void ReserveLine(Vector3 a, Vector3 b, float halfWidth, string label)
            {
                float dist = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                int steps = Mathf.Max(2, Mathf.CeilToInt(dist / Mathf.Max(0.8f, halfWidth)));
                for (int i = 0; i <= steps; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / steps);
                    Reserve(p, halfWidth, label);
                }
            }

            public bool HasOverlap(float x, float z, float radius, out string hitLabel)
            {
                Vector2 p = new Vector2(x, z);
                for (int i = 0; i < occupied.Count; i++)
                {
                    float minDist = radius + occupied[i].radius;
                    if ((occupied[i].pos - p).sqrMagnitude < minDist * minDist)
                    {
                        hitLabel = occupied[i].label;
                        return true;
                    }
                }

                hitLabel = null;
                return false;
            }
        }

        public static Terrain CreateOrUpdateIslandTerrain(Transform envParent)
        {
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, TerrainAssetPath);
            }

            int heightRes = 257;
            int alphaRes = 256;
            data.heightmapResolution = heightRes;
            data.alphamapResolution = alphaRes;
            data.size = new Vector3(TerrainSizeX, TerrainMaxHeight, TerrainSizeZ);

            // Paint layers: 0=Sand, 1=Grass1, 2=Grass2, 3=Dirt1, 4=Cliff1, 5=MossRock
            var layers = new List<TerrainLayer>();
            TryAddLayer(layers, LayerSand);
            TryAddLayer(layers, LayerGrass1);
            TryAddLayer(layers, LayerGrass2);
            TryAddLayer(layers, LayerDirt1);
            TryAddLayer(layers, LayerCliff1);
            TryAddLayer(layers, LayerMossRock);
            data.terrainLayers = layers.ToArray();

            float[,] heights = new float[heightRes, heightRes];
            for (int zi = 0; zi < heightRes; zi++)
            {
                float wz = TerrainBaseZ() + ((float)zi / (heightRes - 1)) * TerrainSizeZ;
                for (int xi = 0; xi < heightRes; xi++)
                {
                    float wx = TerrainBaseX() + ((float)xi / (heightRes - 1)) * TerrainSizeX;
                    float worldY = EvaluateIslandWorldHeight(wx, wz);
                    heights[zi, xi] = Mathf.Clamp01((worldY - TerrainBaseY) / TerrainMaxHeight);
                }
            }

            data.SetHeights(0, 0, heights);
            PaintTerrainSplatmap(data, alphaRes);
            EditorUtility.SetDirty(data);

            GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
            terrainGo.name = "Island_Terrain";
            terrainGo.transform.SetParent(envParent, false);
            terrainGo.transform.position = new Vector3(TerrainBaseX(), TerrainBaseY, TerrainBaseZ());

            Terrain terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 2f;
            terrain.detailObjectDistance = 60f;
            terrain.drawTreesAndFoliage = false;

            return terrain;
        }

        private static float TerrainBaseX() => -TerrainSizeX * 0.5f;
        private static float TerrainBaseZ() => -TerrainSizeZ * 0.5f;

        /// <summary>
        /// Deterministic island elevation profile:
        /// - Broad West Beach island (rx=32, rz=38, inland y=2.5..4.2)
        /// - Clear central lagoon channel (x in [-6.2, +6.2], carved to -2.4m)
        /// - Broad East Camp terrace (rx=35, rz=40, y=2.6)
        /// - Elevated Radio Overlook plateau at (30, 6) y = 5.4
        /// - Coastal Lighthouse cliff promontory at (34, 21) y = 7.0
        /// </summary>
        public static float EvaluateIslandWorldHeight(float x, float z)
        {
            // Base ocean seabed
            float h = -2.8f;

            // 1) Broad West Beach Island (centered at -40, 0)
            float westDist = EllipticalDistance(x, z, -40f, 0f, 46f, 56f);
            float westMask = SmoothFalloff(westDist, 0.58f, 1.02f);
            float westBase = Mathf.Lerp(-2.8f, 2.48f, westMask);
            float westKnoll = 2.15f * Mathf.Exp(-((x + 56f) * (x + 56f) + (z - 22f) * (z - 22f)) / 210f)
                            + 1.95f * Mathf.Exp(-((x + 52f) * (x + 52f) + (z + 24f) * (z + 24f)) / 210f);
            h = Mathf.Max(h, westBase + westKnoll * westMask);

            // 2) Broad East Camp & Overlook Island (centered at +42, 0)
            float eastDist = EllipticalDistance(x, z, 42f, 0f, 52f, 60f);
            float eastMask = SmoothFalloff(eastDist, 0.58f, 1.02f);
            float eastBase = Mathf.Lerp(-2.8f, 2.60f, eastMask);
            float eastKnoll = 2.4f * Mathf.Exp(-((x - 62f) * (x - 62f) + (z + 26f) * (z + 26f)) / 220f)
                            + 2.1f * Mathf.Exp(-((x - 58f) * (x - 58f) + (z - 28f) * (z - 28f)) / 210f);
            h = Mathf.Max(h, eastBase + eastKnoll * eastMask);

            // 3) Elevated Radio Overlook plateau at (30, 6) -> y = 5.4, with smooth ramp from (19, 1)
            float overlookRadius = Vector2.Distance(new Vector2(x, z), new Vector2(30f, 6f));
            float overlookPlateau = SmoothFalloff(overlookRadius, 6.2f, 13.5f);
            h = Mathf.Max(h, Mathf.Lerp(2.60f, 5.40f, overlookPlateau) * eastMask + (-2.8f) * (1f - eastMask));

            // Walkable switchback ramp from camp (19.0, 1.0) up to overlook (27.0, 5.0)
            float rampT = ProjectSegmentT(x, z, 19.0f, 1.0f, 27.0f, 5.0f, out float rampPerpDist);
            if (rampPerpDist < 4.8f)
            {
                float rampInfluence = SmoothFalloff(rampPerpDist, 2.3f, 4.8f);
                float targetRampY = Mathf.Lerp(2.60f, 5.40f, Mathf.SmoothStep(0f, 1f, rampT));
                h = Mathf.Lerp(h, targetRampY, rampInfluence);
            }

            // 4) Lighthouse Cliff Promontory at (34, 21) -> y = 7.0
            float lhRadius = Vector2.Distance(new Vector2(x, z), new Vector2(34f, 21f));
            float lhMask = SmoothFalloff(lhRadius, 5.8f, 13.0f);
            float lhTarget = Mathf.Lerp(2.2f, 7.0f, lhMask);
            if (lhRadius < 14f)
            {
                h = Mathf.Max(h, lhTarget);
            }

            // Subtle natural organic noise (zeroed near key flat zones)
            float noise = (Mathf.PerlinNoise((x + 120f) * 0.08f, (z + 120f) * 0.08f) - 0.5f) * 0.55f;
            float flatGuard = 1f;
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(-30f, -2f)), 3.2f, 6.5f);
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(-8.2f, 0f)), 3.5f, 6f);
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(8.2f, 0f)), 3.5f, 6f);
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(30f, 6f)), 4.5f, 7f);
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(34f, 21f)), 4.5f, 7f);
            flatGuard *= 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(12f, -5.5f)), 2.5f, 4.5f);
            h += noise * Mathf.Clamp01(flatGuard) * Mathf.Max(westMask, eastMask);

            // 5) Carve the central lagoon channel cleanly between West Beach & East Camp (z in [-68..+68])
            float channelZMask = SmoothFalloff(Mathf.Abs(z), 52f, 70f);
            float channelFactor = SmoothFalloff(Mathf.Abs(x), 4.4f, 7.2f) * channelZMask;
            h = Mathf.Lerp(h, -2.4f, channelFactor);

            // 6) Smoothly enforce bridge abutment height (y = 2.60) right at x in [-10..-7.4] and [7.4..10] near z = 0
            float westAbut = SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(-8.4f, 0f)), 1.9f, 4.0f);
            float eastAbut = SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(8.4f, 0f)), 1.9f, 4.0f);
            h = Mathf.Lerp(h, BridgeDeckTopY, Mathf.Max(westAbut, eastAbut));

            // 7) Satellite Archipelago Island A — North Fisherman's Shoal (-8, +104)
            float fishDist = EllipticalDistance(x, z, -8f, 104f, 22f, 18f);
            float fishMask = SmoothFalloff(fishDist, 0.56f, 1.02f);
            h = Mathf.Max(h, Mathf.Lerp(-2.8f, 2.48f, fishMask));

            // 8) Satellite Archipelago Island B — Large South-East Iron Ridge Quarry & Mine (+116, -112)
            float ironDist = EllipticalDistance(x, z, 116f, -112f, 46f, 44f);
            float ironMask = SmoothFalloff(ironDist, 0.70f, 1.02f);
            float ironBase = Mathf.Lerp(-2.8f, 2.68f, ironMask);
            float ironRidge = 3.20f * Mathf.Exp(-((x - 148f) * (x - 148f) + (z + 142f) * (z + 142f)) / 145f);
            float mineFloorFlat = 1f - SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(115f, -110f)), 24.0f, 30.0f);
            h = Mathf.Max(h, ironBase + ironRidge * ironMask * (1f - mineFloorFlat));

            // 9) Satellite Archipelago Island C — Large North-West Wilds Mountain & Animal Island (-110, +112)
            float huntDist = EllipticalDistance(x, z, -110f, 112f, 52f, 48f);
            float huntMask = SmoothFalloff(huntDist, 0.72f, 1.02f);
            float huntBase = Mathf.Lerp(-2.8f, 2.75f, huntMask);
            float mtnPeakMain = 13.8f * Mathf.Exp(-((x + 135f) * (x + 135f) + (z - 135f) * (z - 135f)) / 210f);
            float mtnPeakWest = 9.8f * Mathf.Exp(-((x + 144f) * (x + 144f) + (z - 104f) * (z - 104f)) / 160f);
            float mtnPeakNorth = 10.8f * Mathf.Exp(-((x + 104f) * (x + 104f) + (z - 143f) * (z - 143f)) / 180f);
            float caveMouthFlat = SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(-118f, 118f)), 4.5f, 10.5f);
            float meadowFlat = SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(-94f, 96f)), 14f, 22f);
            float mtnHeight = (mtnPeakMain + mtnPeakWest + mtnPeakNorth) * (1f - caveMouthFlat * 0.88f) * (1f - meadowFlat);
            h = Mathf.Max(h, huntBase + mtnHeight * huntMask);

            // 10) Satellite Archipelago Island D — Dragon's Rest Island (+112, +112)
            float dragonDist = EllipticalDistance(x, z, 112f, 112f, 44f, 42f);
            float dragonMask = SmoothFalloff(dragonDist, 0.72f, 1.02f);
            float dragonBase = Mathf.Lerp(-2.8f, 3.1f, dragonMask);
            float dragonPeakMain = 14.5f * Mathf.Exp(-((x - 130f) * (x - 130f) + (z - 130f) * (z - 130f)) / 195f);
            float dragonPeakSide = 9.5f * Mathf.Exp(-((x - 102f) * (x - 102f) + (z - 136f) * (z - 136f)) / 150f);
            float dragonCourtFlat = SmoothFalloff(Vector2.Distance(new Vector2(x, z), new Vector2(108f, 108f)), 11f, 18f);
            float dragonMtn = (dragonPeakMain + dragonPeakSide) * (1f - dragonCourtFlat * 0.85f);
            h = Mathf.Max(h, dragonBase + dragonMtn * dragonMask);

            return h;
        }

        private static void PaintTerrainSplatmap(TerrainData data, int alphaRes)
        {
            int layerCount = data.terrainLayers.Length;
            if (layerCount == 0) return;

            float[,,] alpha = new float[alphaRes, alphaRes, layerCount];
            for (int zi = 0; zi < alphaRes; zi++)
            {
                float nz = (float)zi / (alphaRes - 1);
                float wz = TerrainBaseZ() + nz * TerrainSizeZ;

                for (int xi = 0; xi < alphaRes; xi++)
                {
                    float nx = (float)xi / (alphaRes - 1);
                    float wx = TerrainBaseX() + nx * TerrainSizeX;

                    float h = data.GetInterpolatedHeight(nx, nz) + TerrainBaseY;
                    float slope = data.GetSteepness(nx, nz);

                    float sand = 0f, grass1 = 0f, grass2 = 0f, dirt = 0f, cliff = 0f, moss = 0f;

                    if (h < 2.20f)
                    {
                        sand = 1f;
                    }
                    else if (slope > 20f || h > 9.5f)
                    {
                        cliff = 0.78f;
                        moss = 0.22f;
                    }
                    else
                    {
                        float mainWestMask = SmoothFalloff(Vector2.Distance(new Vector2(wx, wz), new Vector2(-40f, 0f)), 32f, 55f);
                        float westBias = Mathf.InverseLerp(-2f, -20f, wx) * mainWestMask;
                        sand = Mathf.Clamp01(westBias * 0.78f * (1f - Mathf.InverseLerp(2.1f, 3.1f, h)));
                        float lush = 1f - sand;
                        float patch = Mathf.PerlinNoise((wx + 50f) * 0.14f, (wz + 50f) * 0.14f);
                        grass1 = lush * patch;
                        grass2 = lush * (1f - patch);
                    }

                    // Paint Dirt trail along primary gameplay route
                    float pathDist = MinDistanceToGameplayPaths(wx, wz);
                    if (pathDist < 2.2f && h > 0.6f)
                    {
                        float dWeight = SmoothFalloff(pathDist, 0.9f, 2.2f);
                        dirt = Mathf.Max(dirt, dWeight * 0.92f);
                        float remain = 1f - dirt;
                        sand *= remain;
                        grass1 *= remain;
                        grass2 *= remain;
                        cliff *= remain;
                        moss *= remain;
                    }

                    float[] w = { sand, grass1, grass2, dirt, cliff, moss };
                    float sum = 0f;
                    for (int l = 0; l < layerCount; l++) sum += w[l];
                    if (sum <= 0.0001f) { w[0] = 1f; sum = 1f; }
                    for (int l = 0; l < layerCount; l++) alpha[zi, xi, l] = w[l] / sum;
                }
            }

            data.SetAlphamaps(0, 0, alpha);
        }

        private static float MinDistanceToGameplayPaths(float x, float z)
        {
            float d = float.MaxValue;
            d = Mathf.Min(d, DistanceToSegment(x, z, -30f, -2f, -20f, 4.5f));   // Spawn -> Crate 1
            d = Mathf.Min(d, DistanceToSegment(x, z, -20f, 4.5f, -9.2f, 0f));   // Crate 1 -> West Bridge
            d = Mathf.Min(d, DistanceToSegment(x, z, -30f, -2f, -15.5f, -10.5f)); // Spawn -> Crate 2
            d = Mathf.Min(d, DistanceToSegment(x, z, -15.5f, -10.5f, -9.2f, 0f)); // Crate 2 -> West Bridge
            d = Mathf.Min(d, DistanceToSegment(x, z, 9.2f, 0f, 12.2f, -5.5f));  // East Bridge -> Generator
            d = Mathf.Min(d, DistanceToSegment(x, z, 9.2f, 0f, 15.0f, 8.5f));   // East Bridge -> Crate 3
            d = Mathf.Min(d, DistanceToSegment(x, z, 12.2f, -5.5f, 19.0f, 1.0f)); // Generator -> Ramp start
            d = Mathf.Min(d, DistanceToSegment(x, z, 19.0f, 1.0f, 29.5f, 5.5f));  // Ramp -> Radio Overlook
            d = Mathf.Min(d, DistanceToSegment(x, z, 29.5f, 5.5f, 34f, 21f));    // Overlook -> Lighthouse
            d = Mathf.Min(d, DistanceToSegment(x, z, 86.5f, -86.5f, 100.5f, -92.5f)); // Iron Ridge Dock -> Mine Portal
            d = Mathf.Min(d, DistanceToSegment(x, z, 93.0f, -89.5f, 97.2f, -94.0f));  // Smith -> Iron Furnace
            d = Mathf.Min(d, DistanceToSegment(x, z, -72.0f, 82.0f, -94.0f, 96.0f));   // Animal Island Dock -> Meadow
            d = Mathf.Min(d, DistanceToSegment(x, z, -94.0f, 96.0f, -118.0f, 118.0f)); // Meadow -> Tiger Cave
            return d;
        }

        public static float SampleSurfaceY(Terrain terrain, float x, float z)
        {
            if (terrain != null)
            {
                return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
            }

            return EvaluateIslandWorldHeight(x, z);
        }

        public static Bounds MeasureRendererBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            bool hasAny = false;
            Bounds total = new Bounds(go.transform.position, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled) continue;
                if (!hasAny)
                {
                    total = renderers[i].bounds;
                    hasAny = true;
                }
                else
                {
                    total.Encapsulate(renderers[i].bounds);
                }
            }

            return hasAny ? total : new Bounds(go.transform.position, Vector3.one);
        }

        /// <summary>
        /// Grounds any GameObject so the bottom of its measured Renderer.bounds sits flush at surfaceY - sinkOffset.
        /// </summary>
        public static void GroundFlushToY(GameObject go, float surfaceY, float sinkOffset = 0f)
        {
            if (go == null) return;
            Bounds b = MeasureRendererBounds(go);
            float deltaY = (surfaceY - sinkOffset) - b.min.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }

        /// <summary>
        /// Instantiates a prefab/FBX, centers its XZ pivot under a clean parent root, scales it to targetHeight
        /// (uniformly if preserveAspect=true), strips erratic FBX colliders, ensures URP materials, and grounds flush.
        /// </summary>
        public static GameObject PlaceGroundedModel(
            string assetPath,
            Transform parent,
            string instanceName,
            Terrain terrain,
            float x,
            float z,
            float yawDegrees,
            float targetHeight,
            float sinkOffset = 0f,
            Material fallbackMat = null,
            Material[] slotMaterials = null,
            bool stripColliders = true)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing model asset at: {assetPath}");
                return null;
            }

            GameObject root = new GameObject(instanceName);
            root.transform.SetParent(parent, false);
            float surfaceY = SampleSurfaceY(terrain, x, z);
            root.transform.position = new Vector3(x, surfaceY, z);
            root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            GameObject visual = Object.Instantiate(source);
            visual.name = "Visual_" + source.name;
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            if (stripColliders)
            {
                Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null) Object.DestroyImmediate(cols[i]);
                }
            }

            if (slotMaterials != null && slotMaterials.Length > 0)
            {
                UrpMaterialConverter.ApplySlotMaterials(visual, slotMaterials);
            }
            else
            {
                UrpMaterialConverter.EnsureUrpMaterials(visual, fallbackMat);
            }

            // Uniform scale to targetHeight
            Bounds raw = MeasureRendererBounds(visual);
            float rawHeight = Mathf.Max(0.01f, raw.size.y);
            float uniformScale = targetHeight / rawHeight;
            visual.transform.localScale = Vector3.one * uniformScale;

            // Center XZ inside root and align bottom to root y = 0 (surfaceY)
            Bounds scaled = MeasureRendererBounds(visual);
            Vector3 offset = new Vector3(
                root.transform.position.x - scaled.center.x,
                (surfaceY - sinkOffset) - scaled.min.y,
                root.transform.position.z - scaled.center.z);
            visual.transform.position += offset;

            return root;
        }

        /// <summary>
        /// Aligns Official Bridge.fbx across the water channel between westBankX and eastBankX at z=0,
        /// orienting its longest horizontal axis along X and adding a smooth walkable deck + railings + ramps.
        /// </summary>
        public static GameObject PlaceOfficialBridge(
            Transform parent,
            string bridgeAssetPath,
            Material bridgeFallbackMat,
            float westBankX,
            float eastBankX,
            float z,
            float deckTopY)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(bridgeAssetPath);
            if (source == null)
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing Bridge FBX at {bridgeAssetPath}");
                return null;
            }

            float spanLength = Mathf.Abs(eastBankX - westBankX) + 1.4f; // slight overlap onto both solid banks
            float centerX = (westBankX + eastBankX) * 0.5f;

            GameObject bridgeRoot = new GameObject("Official_Bridge");
            bridgeRoot.transform.SetParent(parent, false);
            bridgeRoot.transform.position = new Vector3(centerX, deckTopY, z);

            GameObject visual = Object.Instantiate(source);
            visual.name = "OfficialVisual_Bridge";
            visual.transform.SetParent(bridgeRoot.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            // Remove uneven FBX mesh colliders; we install precision walkable BoxColliders below.
            Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }

            UrpMaterialConverter.EnsureUrpMaterials(visual, bridgeFallbackMat);

            Bounds raw = MeasureRendererBounds(visual);
            // Orient longest horizontal axis along world X
            if (raw.size.z > raw.size.x)
            {
                visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                raw = MeasureRendererBounds(visual);
            }

            float lengthScale = spanLength / Mathf.Max(0.05f, raw.size.x);
            float crossScale = Mathf.Clamp(lengthScale, 0.75f, 2.2f);
            // Keep width & height natural while ensuring comfortable >= 3.2m walkable width
            float rawWidth = Mathf.Max(0.05f, raw.size.z);
            float desiredWidth = Mathf.Clamp(rawWidth * crossScale, 3.2f, 4.4f);
            float widthScale = desiredWidth / rawWidth;
            float heightScale = Mathf.Clamp(crossScale, 0.9f, 1.8f);

            visual.transform.localScale = new Vector3(
                visual.transform.localScale.x * lengthScale,
                visual.transform.localScale.y * heightScale,
                visual.transform.localScale.z * widthScale);

            Bounds fitted = MeasureRendererBounds(visual);
            // Measure actual bridge deck surface at centerline (z=0) using temporary MeshColliders
            float measuredDeckY = MeasureBridgeDeckY(visual, centerX, z, fitted);
            visual.transform.position += new Vector3(
                centerX - fitted.center.x,
                deckTopY - measuredDeckY,
                z - fitted.center.z);

            // Walkable deck collider flush at deckTopY
            BoxCollider deck = bridgeRoot.AddComponent<BoxCollider>();
            deck.center = new Vector3(0f, -0.15f, 0f);
            deck.size = new Vector3(spanLength + 0.6f, 0.30f, desiredWidth);

            // Side safety guardrails (invisible colliders matching bridge edges so player won't slip into channel mid-bridge)
            CreateRailCollider(bridgeRoot.transform, "BridgeRail_North", new Vector3(0f, 0.55f, desiredWidth * 0.5f + 0.08f), new Vector3(spanLength, 1.1f, 0.16f));
            CreateRailCollider(bridgeRoot.transform, "BridgeRail_South", new Vector3(0f, 0.55f, -desiredWidth * 0.5f - 0.08f), new Vector3(spanLength, 1.1f, 0.16f));

            bridgeRoot.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.Bridge, "Spans the central water channel connecting West Beach to East Camp.");

            return bridgeRoot;
        }

        private static float MeasureBridgeDeckY(GameObject visual, float centerX, float z, Bounds fitted)
        {
            var tempCols = new List<MeshCollider>();
            MeshFilter[] filters = visual.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] == null || filters[i].sharedMesh == null) continue;
                MeshCollider mc = filters[i].gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = filters[i].sharedMesh;
                tempCols.Add(mc);
            }

            Physics.SyncTransforms();

            float sumY = 0f;
            int hitsCount = 0;
            float[] sampleXs = { centerX - 1.5f, centerX, centerX + 1.5f };
            for (int i = 0; i < sampleXs.Length; i++)
            {
                Ray ray = new Ray(new Vector3(sampleXs[i], fitted.max.y + 2f, z), Vector3.down);
                RaycastHit[] hits = Physics.RaycastAll(ray, fitted.size.y + 5f);
                float bestY = float.MaxValue;
                for (int h = 0; h < hits.Length; h++)
                {
                    if (!hits[h].collider.transform.IsChildOf(visual.transform)) continue;
                    if (hits[h].normal.y < 0.55f) continue;
                    if (hits[h].point.y > fitted.min.y + 0.02f && hits[h].point.y < bestY)
                    {
                        bestY = hits[h].point.y;
                    }
                }

                if (bestY < float.MaxValue)
                {
                    sumY += bestY;
                    hitsCount++;
                }
            }

            for (int i = 0; i < tempCols.Count; i++)
            {
                if (tempCols[i] != null) Object.DestroyImmediate(tempCols[i]);
            }

            if (hitsCount > 0)
            {
                return sumY / hitsCount;
            }

            return fitted.min.y + Mathf.Min(0.45f, fitted.size.y * 0.25f);
        }

        private static void CreateRailCollider(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            GameObject rail = new GameObject(name);
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = localPos;
            BoxCollider col = rail.AddComponent<BoxCollider>();
            col.size = size;
        }

        public static void ValidateSceneSpatialIntegrity(Terrain terrain, ClearanceTracker clearance)
        {
            int issues = 0;

            // 1. Check OfficialAssetTags
            OfficialAssetTag[] tags = Object.FindObjectsByType<OfficialAssetTag>();
            Debug.Log($"[LAST SIGNAL VALIDATION] Found {tags.Length} OfficialAssetTag objects.");

            // 2. Check all Renderers for pink/missing shaders
            Renderer[] allRenderers = Object.FindObjectsByType<Renderer>();
            int badMaterials = 0;
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null || !r.enabled) continue;
                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null || mats[m].shader == null ||
                        (!mats[m].shader.name.Contains("Universal Render Pipeline") &&
                         !mats[m].shader.name.Contains("LastSignal/URPWater") &&
                         !mats[m].shader.name.Contains("Skybox")))
                    {
                        Debug.LogWarning($"[LAST SIGNAL VALIDATION] Non-URP material on '{r.gameObject.name}': {(mats[m] != null ? mats[m].shader?.name : "null")}", r.gameObject);
                        badMaterials++;
                        issues++;
                    }
                }
            }

            // 3. Check player & gameplay props sit above terrain AND above water level (never buried/underwater)
            string[] keyNames = { "Player", "Generator", "Official_MilitaryRadio", "Official_WoodenCrate_Fuse", "Official_WoodenCrate_PowerCell", "Official_WoodenCrate_RadioModule", "Lighthouse" };
            for (int i = 0; i < keyNames.Length; i++)
            {
                GameObject go = GameObject.Find(keyNames[i]);
                if (go == null)
                {
                    Debug.LogWarning($"[LAST SIGNAL VALIDATION] Missing key object: {keyNames[i]}");
                    issues++;
                    continue;
                }

                float groundY = SampleSurfaceY(terrain, go.transform.position.x, go.transform.position.z);
                if (go.transform.position.y < groundY - 0.25f)
                {
                    Debug.LogWarning($"[LAST SIGNAL VALIDATION] '{go.name}' may be buried: y={go.transform.position.y:F2} < terrain={groundY:F2}", go);
                    issues++;
                }

                if (go.transform.position.y < WaterLevelY + 0.5f)
                {
                    Debug.LogWarning($"[LAST SIGNAL VALIDATION] '{go.name}' is underwater/too low: y={go.transform.position.y:F2}", go);
                    issues++;
                }
            }

            // 4. Verify Bridge connects smoothly to both West and East banks
            GameObject bridgeGo = GameObject.Find("Official_Bridge");
            if (bridgeGo != null)
            {
                float westBankY = SampleSurfaceY(terrain, -8.0f, 0f);
                float eastBankY = SampleSurfaceY(terrain, 8.0f, 0f);
                float bridgeY = bridgeGo.transform.position.y;
                if (Mathf.Abs(bridgeY - westBankY) > 0.35f || Mathf.Abs(bridgeY - eastBankY) > 0.35f)
                {
                    Debug.LogWarning($"[LAST SIGNAL VALIDATION] Bridge y={bridgeY:F2} misaligned with banks (west={westBankY:F2}, east={eastBankY:F2})!", bridgeGo);
                    issues++;
                }
            }

            Debug.Log(issues == 0
                ? $"[LAST SIGNAL VALIDATION] PASSED: 0 spatial/shader issues ({badMaterials} bad materials). Tracked footprints: {clearance.Entries.Count}."
                : $"[LAST SIGNAL VALIDATION] Completed with {issues} warning(s). Check messages above.");
        }

        private static void TryAddLayer(List<TerrainLayer> layers, string path)
        {
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) layers.Add(layer);
            else Debug.LogWarning($"[LAST SIGNAL] Missing TerrainLayer: {path}");
        }

        private static float EllipticalDistance(float x, float z, float cx, float cz, float rx, float rz)
        {
            float dx = (x - cx) / rx;
            float dz = (z - cz) / rz;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float SmoothFalloff(float dist, float inner, float outer)
        {
            if (dist <= inner) return 1f;
            if (dist >= outer) return 0f;
            float t = (dist - inner) / (outer - inner);
            return 1f - Mathf.SmoothStep(0f, 1f, t);
        }

        private static float DistanceToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            ProjectSegmentT(px, pz, ax, az, bx, bz, out float dist);
            return dist;
        }

        private static float ProjectSegmentT(float px, float pz, float ax, float az, float bx, float bz, out float distance)
        {
            float abx = bx - ax;
            float abz = bz - az;
            float lenSq = abx * abx + abz * abz;
            if (lenSq < 0.0001f)
            {
                distance = Vector2.Distance(new Vector2(px, pz), new Vector2(ax, az));
                return 0f;
            }

            float t = Mathf.Clamp01(((px - ax) * abx + (pz - az) * abz) / lenSq);
            float cx = ax + abx * t;
            float cz = az + abz * t;
            distance = Vector2.Distance(new Vector2(px, pz), new Vector2(cx, cz));
            return t;
        }
    }
}
#endif
