#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Deterministic full-scene builder for LAST SIGNAL in LastSignal_Island.unity.
    /// Sculpts the island Terrain, converts all assets to URP, grounds every object via
    /// Renderer.bounds, enforces anti-overlap clearances, wires all gameplay systems, and saves the scene.
    /// </summary>
    public static class LastSignalFullSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/LastSignal_Island.unity";

        private const string CrateFbx = "Assets/Art/OfficialAssets/WoodenCrate/Crate.fbx";
        private const string CableFbx = "Assets/Art/OfficialAssets/PowerCable/Power_Cable_vgyiea1aw_Low.fbx";
        private const string BridgeFbx = "Assets/Art/OfficialAssets/Bridge/Bridge.fbx";
        private const string RadioFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_Radio.fbx";
        private const string ZombiePrefabPath = "Assets/Art/Characters/ZombieMale_AAB/Prefabs/URP/ZombieMale_AAB_URP.prefab";

        private const string RadioAntennaFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_WalkieTalkie_LongAntenna.fbx";
        private const string RadioBatteryFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_RadioBattery.fbx";
        private const string RadioHeadphonesFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_Headphones.fbx";
        private const string RadioHeadphonesHolderFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_HeadphonesHolder.fbx";
        private const string RadioAmpFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_Ampfilter.fbx";
        private const string RadioHandFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_HandRadio.fbx";
        private const string RadioTelephoneFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_Telephone.fbx";
        private const string RadioWalkieGpsFbx = "Assets/Art/OfficialAssets/MilitaryRadio/SM_WalkieTalkie_GPS.fbx";

        private const string NvIslandFbx = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Island/Models/Island.fbx";
        private const string NvLighthouseFbx = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Lighthouse/Models/Lighthouse.fbx";
        private const string NvFlagFbx = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Flag/Models/Flag.fbx";
        private const string NvPalmsFbx = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Palm Trees/Models/Palm Tress.fbx";

        private const string VolumeProfilePath = "Assets/SourceFiles/Settings/SampleSceneProfile.asset";
        private const string WindAudioPrefab = "Assets/Audio/Background_Ambient_Wind.prefab";
        private const string MusicAudioPrefab = "Assets/Audio/Background_Music_Suspenseful.prefab";
        private const string OceanWaveClipPath = "Assets/Art/Environment/NVJOBWaterShaders/#NVJOB Water Shaders V2/Example Scenes/Environment/Sound/Sound.ogg";
        private const string FirefliesPrefab = "Assets/VFX/VFX_Fireflies.prefab";
        private static readonly string[] FootstepClipPaths =
        {
            "Assets/SourceFiles/TimmyRobot/Sfx/Player_Footstep_01.wav",
            "Assets/SourceFiles/TimmyRobot/Sfx/Player_Footstep_02.wav",
            "Assets/SourceFiles/TimmyRobot/Sfx/Player_Footstep_03.wav",
            "Assets/SourceFiles/TimmyRobot/Sfx/Player_Footstep_04.wav"
        };

        private static readonly string[] YughuesPalms =
        {
            "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Meshes/PalmTreeSingleStraight.FBX",
            "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Meshes/PalmTreeSingleBended.FBX",
            "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Meshes/PalmTreeTrio.FBX",
            "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Meshes/PalmTreeDualStraight.FBX",
            "Assets/Art/Environment/YughuesFreePalmTrees/Yughues Free Palm Trees/Meshes/PalmTreeDualBended.FBX"
        };

        private const string PolyWoodBoatFbx = "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/Wood_BoatV1.fbx";
        private const string PolyFisherBoatFbx = "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/Fisher_Boat.fbx";
        private const string PolyKayakFbx = "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/KayakV1.fbx";
        private const string PolyPaddleFbx = "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/Paddle.fbx";
        private const string IslandDockFbx = "Assets/Art/Environment/IslandAssetsURP/Island/Meshes/Dock.fbx";
        private const string IslandChestFbx = "Assets/Art/Environment/IslandAssetsURP/Island/Meshes/Chest.fbx";
        private const string IslandCoconutFbx = "Assets/Art/Environment/IslandAssetsURP/Island/Meshes/Coconut.fbx";
        private const string IslandBranchFbx = "Assets/Art/Environment/IslandAssetsURP/Island/Meshes/Branch.fbx";
        private const string IslandTreeAPrefab = "Assets/Art/Environment/IslandAssetsURP/Island/Prefabs/Tree_a.prefab";
        private const string IslandTreeBPrefab = "Assets/Art/Environment/IslandAssetsURP/Island/Prefabs/Tree_b.prefab";
        private static readonly string[] LowPolyFishFbx =
        {
            "Assets/Art/Environment/LowPolyFish/Floreswa/Models/fish01.fbx",
            "Assets/Art/Environment/LowPolyFish/Floreswa/Models/fish02.fbx",
            "Assets/Art/Environment/LowPolyFish/Floreswa/Models/fish03.fbx"
        };
        private static readonly string[] NvFishPrefabs =
        {
            "Assets/Art/Environment/SimpleBoids/#NVJOB Boids/Simple Boids/Prefabs/Fish/Fish 0 Pref.prefab",
            "Assets/Art/Environment/SimpleBoids/#NVJOB Boids/Simple Boids/Prefabs/Fish/Fish 1 Pref.prefab",
            "Assets/Art/Environment/SimpleBoids/#NVJOB Boids/Simple Boids/Prefabs/Fish/Fish 2 Pref.prefab",
            "Assets/Art/Environment/SimpleBoids/#NVJOB Boids/Simple Boids/Prefabs/Fish/Fish 2a Pref.prefab"
        };

        public static void BuildAndSaveFullScene()
        {
            Time.timeScale = 1f;
            UrpMaterialConverter.EnsureFolder("Assets/Scenes");
            UrpMaterialConverter.MaterialPalette palette = UrpMaterialConverter.BuildPalette();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = new GameObject("LAST_SIGNAL_ISLAND");
            Light sunLight = SetupLightingAndAtmosphere(root.transform, palette);

            GameObject managers = new GameObject("GameManagers");
            managers.transform.SetParent(root.transform, false);
            GameStateManager gsm = managers.AddComponent<GameStateManager>();
            ObjectiveTracker objectives = managers.AddComponent<ObjectiveTracker>();
            DayNightCycle.EnsureInScene(sunLight);

            GameObject env = new GameObject("Environment");
            env.transform.SetParent(root.transform, false);

            // 1. Deterministic Island Terrain & Ocean
            Terrain terrain = SpatialPlacementUtility.CreateOrUpdateIslandTerrain(env.transform);
            BuildOceanAndHazards(env.transform, palette, out HazardZone mainHazard, out HazardZone outerHazard);

            // 2. Clearance tracker for anti-overlap guarantees
            var clearance = new SpatialPlacementUtility.ClearanceTracker();
            Vector3 spawnPos = new Vector3(-30f, SpatialPlacementUtility.SampleSurfaceY(terrain, -30f, -2f) + 0.08f, -2f);
            clearance.Reserve(spawnPos, 3.6f, "PlayerSpawn");

            // Reserve open West Beach Crash Runway & Wreckage Landing Area (guarantees zero trees under the Zero Fighter)
            clearance.ReserveLine(new Vector3(-48f, 0f, 8f), new Vector3(-34f, 0f, 15f), 8.8f, "WestBeach_PlaneCrashRunway");
            clearance.Reserve(new Vector3(-35f, 0f, 14f), 9.2f, "WestBeach_ZeroFighterWreckage");

            // Reserve main walking corridors so palms/rocks never block sightlines or paths
            clearance.ReserveLine(new Vector3(-30f, 0f, -2f), new Vector3(-20f, 0f, 4.5f), 2.0f, "Path_SpawnToCrate1");
            clearance.ReserveLine(new Vector3(-20f, 0f, 4.5f), new Vector3(-9.2f, 0f, 0f), 2.1f, "Path_Crate1ToBridge");
            clearance.ReserveLine(new Vector3(-30f, 0f, -2f), new Vector3(-15.5f, 0f, -10.5f), 1.9f, "Path_SpawnToCrate2");
            clearance.ReserveLine(new Vector3(-15.5f, 0f, -10.5f), new Vector3(-9.2f, 0f, 0f), 1.9f, "Path_Crate2ToBridge");
            clearance.ReserveLine(new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f), 3.4f, "Corridor_Bridge");
            clearance.ReserveLine(new Vector3(9.2f, 0f, 0f), new Vector3(12.2f, 0f, -5.5f), 2.1f, "Path_BridgeToGen");
            clearance.ReserveLine(new Vector3(9.2f, 0f, 0f), new Vector3(15.0f, 0f, 8.5f), 2.0f, "Path_BridgeToCrate3");
            clearance.ReserveLine(new Vector3(12.2f, 0f, -5.5f), new Vector3(29.5f, 0f, 5.5f), 2.4f, "Path_CableToRadio");
            clearance.ReserveLine(new Vector3(29.5f, 0f, 5.5f), new Vector3(34f, 0f, 21f), 2.0f, "Path_RadioToLighthouse");

            // 3. Official Bridge spanning the water channel
            GameObject bridge = SpatialPlacementUtility.PlaceOfficialBridge(
                env.transform,
                BridgeFbx,
                palette.BridgeWood,
                westBankX: -7.8f,
                eastBankX: 7.8f,
                z: 0f,
                deckTopY: SpatialPlacementUtility.BridgeDeckTopY);

            // 4. Player & Respawn
            GameObject player = LastSignalIslandBuilder.CreatePlayer(root.transform, spawnPos, Quaternion.Euler(0f, 76f, 0f));
            ConfigurePlayerAudioAndCamera(player);
            Transform respawn = new GameObject("RespawnPoint").transform;
            respawn.SetParent(root.transform, false);
            respawn.position = spawnPos + Vector3.up * 0.15f;
            mainHazard.SetRespawnPoint(respawn);
            outerHazard.SetRespawnPoint(respawn);

            // Ambient audio & post-processing volume
            SetupAmbientAudio(managers.transform);
            SetupPostProcessing(root.transform);

            InventorySystem inventory = player.GetComponent<InventorySystem>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();

            // 5. Official Wooden Crates (breakable/openable + shuffled cleanly across validated grounded sockets)
            WoodenCrateInteractable crateFuse = CreateOfficialCrate(env.transform, terrain, clearance, palette, "Official_WoodenCrate_Fuse", -20.0f, 4.5f, 25f, ItemId.Fuse, woodBonus: 1);
            WoodenCrateInteractable crateCell = CreateOfficialCrate(env.transform, terrain, clearance, palette, "Official_WoodenCrate_PowerCell", -15.5f, -10.5f, -35f, ItemId.PowerCell, medkitBonus: 1);
            WoodenCrateInteractable crateModule = CreateOfficialCrate(env.transform, terrain, clearance, palette, "Official_WoodenCrate_RadioModule", 15.0f, 8.5f, 145f, ItemId.RadioModule, woodBonus: 1, medkitBonus: 1);
            WoodenCrateInteractable crateSupply = CreateOfficialCrate(env.transform, terrain, clearance, palette, "Official_WoodenCrate_Supply", 23.5f, -8.5f, -120f, ItemId.CableConnector, woodBonus: 2, medkitBonus: 2, lockedMiniGame: true);

            SetupCrateRandomizer(env.transform, terrain, clearance, crateFuse, crateCell, crateModule, crateSupply);

            // 6. Generator + Official Power Cable Network -> Military Radio Overlook
            GeneratorStation generator = CreateGenerator(env.transform, terrain, clearance, palette, 12.2f, -5.5f, -35f);
            PowerCableNetwork powerNetwork = CreatePowerCableNetwork(env.transform, terrain, clearance, palette, generator);

            // 7. Official Military Radio Station + Kit Props on Elevated Overlook
            MilitaryRadioStation radio = CreateMilitaryRadioStation(env.transform, terrain, clearance, palette, powerNetwork, 29.5f, 5.5f, -115f);

            // 8. Lighthouse & Clean Centered Rescue Flag Landmark
            CreateLighthouseLandmark(env.transform, terrain, clearance, palette, 34.0f, 21.0f);
            CreateRescueFlagpole(env.transform, terrain, clearance, palette, 26.8f, 8.2f);

            // Survivor Campfire, Wrecked Raft, Houses, Shelters, Buildables, Story Journals & Bridge Lanterns
            CreateSurvivorCampfire(env.transform, terrain, clearance, palette, -26.5f, -4.8f);
            CreateSurvivorShelter(env.transform, terrain, clearance, palette, -25.2f, -7.8f, 22f);
            CreateWreckedRaft(env.transform, terrain, clearance, palette, -27.5f, 9.5f, 48f);
            CreateSurvivorHouse(env.transform, terrain, clearance, palette, "Survivor_House_West", -39f, -15f, 35f);
            CreateSurvivorHouse(env.transform, terrain, clearance, palette, "Island_House_EastA", 20f, -17f, -25f);
            CreateSurvivorHouse(env.transform, terrain, clearance, palette, "Island_House_EastB", 24f, 17f, -145f);
            CreateEastCampOutpost(env.transform, terrain, clearance, palette, 16.8f, 11.6f, -155f);
            CreateBridgeLanterns(env.transform, terrain, clearance, palette);
            PlaceLandmarkStorytellingProps(env.transform, terrain, clearance, palette);
            CreateBoatAndDocks(env.transform, terrain, clearance, palette);
            BuildArchipelagoIslandsAndNpcs(env.transform, terrain, clearance, palette);
            PlaceIslandPackDecor(env.transform, terrain, clearance, palette);
            SpawnSeaFishSchools(env.transform, terrain, palette);
            PlaceVisibleSurvivalMedkit(env.transform, terrain, clearance, palette);

            // Storyline Survivor Journal Logs & Interactive Campfire Braziers
            CreateStoryJournals(env.transform, terrain, clearance, palette);
            CreateInteractiveBrazier(env.transform, terrain, clearance, palette, "CampBrazier_EastA", 16.8f, -13.5f);
            CreateInteractiveBrazier(env.transform, terrain, clearance, palette, "CampBrazier_EastB", 20.5f, 14.0f);

            // Buildable Structures (powered by chopped Wood from Survival Sword!)
            CreateBuildableSignalBonfire(env.transform, terrain, clearance, palette, 26.2f, 2.8f);
            CreateBuildableCovePier(env.transform, terrain, clearance, palette, -11.5f, 16.8f);
            PlaceBuildableBarricade(env.transform, terrain, clearance, palette, 15.8f, -3.8f, 35f);
            PlaceBuildableWatchtower(env.transform, terrain, clearance, palette, 25.5f, 0.5f, -90f);

            // Ordered Story Chapter Triggers & Quarantine Infected Zones (safely clear of Spawn & Radio Overlook)
            PlaceChapterTrigger(env.transform, terrain, "Trigger_Ch2_BridgeQuarantine", 9.6f, 0f, new Vector3(4.5f, 4f, 8f),
                StoryChapter.Chapter2_CrossingAndQuarantine,
                "Crossed Lagoon Bridge! Beware Infected in Quarantine Ruins — loot crates & reach the Generator.",
                "WARNING: Entering Quarantine Sector! [Click] Sword | [H] Medkit");
            PlaceChapterTrigger(env.transform, terrain, "Trigger_Ch3_GeneratorApproach", 12.2f, -5.5f, new Vector3(6f, 4f, 6f),
                StoryChapter.Chapter3_PoweringTheGrid,
                "Reached Generator Station! Insert the Fuse [E], then connect Power Cable Nodes uphill.");
            PlaceChapterTrigger(env.transform, terrain, "Trigger_Ch4_RadioOverlook", 27.4f, 4.6f, new Vector3(5.5f, 4f, 6f),
                StoryChapter.Chapter4_RadioAndSignalLock,
                "Reached Radio Overlook! Restore grid power, repair SM_Radio [E], and tune the rescue frequency.");

            PlaceQuarantineZone(env.transform, terrain, clearance, palette, "Quarantine_Ruins_South", 24.5f, -10.5f, zoneRadius: 9.2f, aggroRadius: 8.5f, zombieCount: 3);
            PlaceQuarantineZone(env.transform, terrain, clearance, palette, "Quarantine_Trail_North", 21.8f, 10.2f, zoneRadius: 8.8f, aggroRadius: 8.0f, zombieCount: 2);

            // 9. Tropical Vegetation, Choppable Trees, Rocks, Clouds, Birds & Offshore Islets
            PopulateEnvironmentDecor(env.transform, terrain, clearance, palette);
            SpawnAtmosphericFireflies(env.transform, terrain);
            SpawnSkyClouds(env.transform, palette);
            SpawnBirdFlocks(env.transform, palette);

            // 10. Atmosphere director, Story Expansion (Cinematics, Save, Weapon Bench, Dragon's Rest) + HUD & Validation
            AtmosphereDirector.EnsureInScene();
            LastSignalStoryExpansionMenu.ConvertFolderMaterialsToUrp("Assets/FourEvilDragonsHP/Materials");
            LastSignalStoryExpansionMenu.ConvertFolderMaterialsToUrp("Assets/Low Poly Guns");
            LastSignalStoryExpansionMenu.BuildAirplaneCrashCinematicMenu();
            LastSignalStoryExpansionMenu.EnsureManagersAndSaveSystem();
            LastSignalStoryExpansionMenu.BuildIronRidgeExpansionMenu();
            LastSignalStoryExpansionMenu.BindPlayerWeaponAndFishingPrefabs();
            LastSignalStoryExpansionMenu.ValidateStoryProgressionMenu();
            LastSignalIslandBuilder.BuildHUD(root.transform, objectives, interactor, inventory, radio, gsm, generator, powerNetwork);
            DisableShadowsOnAdditionalLights();
            LastSignalStoryExpansionMenu.FixNullParticleMaterialsInScene();
            SpatialPlacementUtility.ValidateSceneSpatialIntegrity(terrain, clearance);

            // 11. Save scene & update build settings
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (saved)
            {
                Debug.Log($"[LAST SIGNAL] Full scene built, validated, and SAVED to {ScenePath}. Press Play to test!");
            }
            else
            {
                Debug.LogError($"[LAST SIGNAL] Failed to save scene to {ScenePath}.");
            }
        }

        private static void DisableShadowsOnAdditionalLights()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || l.type == LightType.Directional) continue;
                l.shadows = LightShadows.None;
            }
        }

        private static Light SetupLightingAndAtmosphere(Transform root, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject lightGo = new GameObject("Directional Light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.rotation = Quaternion.Euler(40f, -38f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.94f, 0.80f);
            light.intensity = 1.50f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.88f;
            light.shadowBias = 0.03f;
            light.shadowNormalBias = 0.25f;

            if (palette.Skybox != null)
            {
                RenderSettings.skybox = palette.Skybox;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.72f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.56f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.27f, 0.20f);
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.60f, 0.77f, 0.86f);
            RenderSettings.fogDensity = 0.0058f;
            DynamicGI.UpdateEnvironment();
            return light;
        }

        private static void BuildOceanAndHazards(Transform env, UrpMaterialConverter.MaterialPalette palette, out HazardZone channelHazard, out HazardZone outerHazard)
        {
            GameObject ocean = new GameObject("Ocean_Visual");
            ocean.transform.SetParent(env, false);
            ocean.transform.position = new Vector3(0f, SpatialPlacementUtility.WaterLevelY, 0f);
            MeshFilter oceanMf = ocean.AddComponent<MeshFilter>();
            oceanMf.sharedMesh = ProceduralIslandMeshes.GetOrCreateOceanGrid(640f, 72);
            MeshRenderer or = ocean.AddComponent<MeshRenderer>();
            or.sharedMaterial = palette.Water;
            or.shadowCastingMode = ShadowCastingMode.Off;

            GameObject seabed = GameObject.CreatePrimitive(PrimitiveType.Plane);
            seabed.name = "Ocean_Seabed";
            seabed.transform.SetParent(env, false);
            seabed.transform.position = new Vector3(0f, SpatialPlacementUtility.WaterLevelY - 2.85f, 0f);
            seabed.transform.localScale = new Vector3(140f, 1f, 140f);
            Object.DestroyImmediate(seabed.GetComponent<Collider>());
            Renderer rr = seabed.GetComponent<Renderer>();
            if (rr != null)
            {
                rr.sharedMaterial = palette.DeepWater;
                rr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Channel hazard trigger under bridge (top at -0.70m so shallow sand wading is safe)
            GameObject channel = new GameObject("DeepWater_Hazard");
            channel.transform.SetParent(env, false);
            channel.transform.position = new Vector3(0f, -1.60f, 0f);
            BoxCollider cCol = channel.AddComponent<BoxCollider>();
            cCol.isTrigger = true;
            cCol.size = new Vector3(11.0f, 1.8f, 90f);
            channelHazard = channel.AddComponent<HazardZone>();

            // Outer deep water trigger around the island (top at -0.75m)
            GameObject outer = new GameObject("Ocean_DeepWater_Hazard");
            outer.transform.SetParent(env, false);
            outer.transform.position = new Vector3(0f, -1.75f, 0f);
            BoxCollider oCol = outer.AddComponent<BoxCollider>();
            oCol.isTrigger = true;
            oCol.size = new Vector3(320f, 2.0f, 320f);
            outerHazard = outer.AddComponent<HazardZone>();
        }

        private static WoodenCrateInteractable CreateOfficialCrate(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string crateName,
            float x,
            float z,
            float yaw,
            ItemId itemId,
            int woodBonus = 0,
            int medkitBonus = 0,
            bool lockedMiniGame = false)
        {
            GameObject crateRoot = SpatialPlacementUtility.PlaceGroundedModel(
                CrateFbx, env, crateName, terrain, x, z, yaw,
                targetHeight: 1.18f, sinkOffset: 0.01f, fallbackMat: palette.OfficialCrate);

            if (crateRoot == null)
            {
                crateRoot = new GameObject(crateName);
                crateRoot.transform.SetParent(env, false);
                crateRoot.transform.position = new Vector3(x, SpatialPlacementUtility.SampleSurfaceY(terrain, x, z), z);
            }

            Bounds b = SpatialPlacementUtility.MeasureRendererBounds(crateRoot);
            BoxCollider col = crateRoot.AddComponent<BoxCollider>();
            col.center = crateRoot.transform.InverseTransformPoint(b.center);
            col.size = new Vector3(
                Mathf.Max(0.9f, b.size.x),
                Mathf.Max(0.9f, b.size.y),
                Mathf.Max(0.9f, b.size.z));

            Transform visualChild = crateRoot.transform.childCount > 0 ? crateRoot.transform.GetChild(0) : crateRoot.transform;

            // Hidden glowing collectible item revealed when crate breaks open
            CollectibleItem loot = CreateCrateLootPickup(crateRoot.transform, itemId, palette);
            loot.gameObject.SetActive(false);

            WoodenCrateInteractable interactable = crateRoot.AddComponent<WoodenCrateInteractable>();
            interactable.Configure(itemId, loot, visualChild.gameObject, directGrant: false, woodBonus, medkitBonus, lockedMiniGame);

            if (lockedMiniGame)
            {
                GameObject lockLed = CreateVisualBox(crateRoot.transform, "RelayLockPlate", new Vector3(0f, 0.72f, 0.56f),
                    new Vector3(0.32f, 0.24f, 0.08f), UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_SupplyLockLed", new Color(0.95f, 0.65f, 0.14f)));
                Object.DestroyImmediate(lockLed.GetComponent<Collider>());
            }

            crateRoot.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.WoodenCrate, $"Breakable Wooden Crate containing {itemId}.");

            clearance.Reserve(crateRoot.transform.position, 1.8f, crateName);
            return interactable;
        }

        private static CollectibleItem CreateCrateLootPickup(Transform crateParent, ItemId itemId, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject pickup = new GameObject($"Loot_{itemId}");
            pickup.transform.SetParent(crateParent, false);
            pickup.transform.localPosition = new Vector3(0f, 0.58f, 0f);

            string modelPath = itemId switch
            {
                ItemId.PowerCell => RadioBatteryFbx,
                ItemId.RadioModule => RadioAmpFbx,
                ItemId.CableConnector => RadioHandFbx,
                _ => null
            };

            if (!string.IsNullOrEmpty(modelPath))
            {
                GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (src != null)
                {
                    GameObject vis = Object.Instantiate(src);
                    vis.transform.SetParent(pickup.transform, false);
                    Collider[] cols = vis.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Object.DestroyImmediate(cols[i]);
                    UrpMaterialConverter.EnsureUrpMaterials(vis, palette.MilitaryRadio);

                    Bounds b = SpatialPlacementUtility.MeasureRendererBounds(vis);
                    float scale = 0.45f / Mathf.Max(0.05f, b.size.y);
                    vis.transform.localScale = Vector3.one * scale;
                    Bounds sb = SpatialPlacementUtility.MeasureRendererBounds(vis);
                    vis.transform.position += pickup.transform.position - sb.center;
                }
            }
            else
            {
                // Stylized glowing Fuse capsule
                GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.transform.SetParent(pickup.transform, false);
                cyl.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);
                cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
                Object.DestroyImmediate(cyl.GetComponent<Collider>());
                Renderer r = cyl.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_FuseGlow", new Color(1f, 0.72f, 0.18f));
            }

            SphereCollider sc = pickup.AddComponent<SphereCollider>();
            sc.radius = 0.45f;

            Light glow = pickup.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.35f);
            glow.intensity = 2.2f;
            glow.range = 3.5f;

            CollectibleItem item = pickup.AddComponent<CollectibleItem>();
            item.Configure(itemId);
            return item;
        }

        private static GeneratorStation CreateGenerator(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float surfaceY = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject genRoot = new GameObject("Generator");
            genRoot.transform.SetParent(env, false);
            genRoot.transform.position = new Vector3(x, surfaceY, z);
            genRoot.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Heavy steel skid frame
            CreateVisualBox(genRoot.transform, "GeneratorSkid", new Vector3(0f, 0.08f, 0f), new Vector3(2.05f, 0.16f, 1.45f), palette.Cliff);
            // Main engine housing
            CreateVisualBox(genRoot.transform, "GeneratorBody", new Vector3(-0.15f, 0.66f, 0f), new Vector3(1.45f, 1.0f, 1.05f), palette.GeneratorMetal);
            // Cooling louver fins on side
            for (int f = -2; f <= 2; f++)
            {
                CreateVisualBox(genRoot.transform, $"CoolingFin_{f + 3}", new Vector3(-0.15f + f * 0.22f, 0.66f, 0.54f), new Vector3(0.08f, 0.65f, 0.04f), palette.CorrugatedMetal);
            }
            // Top cylindrical fuel tank
            CreateVisualCylinder(genRoot.transform, "GeneratorFuelTank", new Vector3(-0.18f, 1.32f, -0.15f), new Vector3(0.46f, 0.55f, 0.46f), Quaternion.Euler(0f, 0f, 90f), palette.RustMetal);
            // Vertical exhaust stack
            CreateVisualCylinder(genRoot.transform, "GeneratorExhaust", new Vector3(-0.72f, 1.45f, -0.35f), new Vector3(0.11f, 0.48f, 0.11f), Quaternion.identity, palette.CorrugatedMetal);
            // Protective tubular roll cage posts & top bars
            CreateVisualBox(genRoot.transform, "CagePost_FL", new Vector3(-0.92f, 0.78f,  0.60f), new Vector3(0.07f, 1.35f, 0.07f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "CagePost_FR", new Vector3( 0.92f, 0.78f,  0.60f), new Vector3(0.07f, 1.35f, 0.07f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "CagePost_BL", new Vector3(-0.92f, 0.78f, -0.60f), new Vector3(0.07f, 1.35f, 0.07f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "CagePost_BR", new Vector3( 0.92f, 0.78f, -0.60f), new Vector3(0.07f, 1.35f, 0.07f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "CageRail_TopF", new Vector3(0f, 1.45f,  0.60f), new Vector3(1.91f, 0.07f, 0.07f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "CageRail_TopB", new Vector3(0f, 1.45f, -0.60f), new Vector3(1.91f, 0.07f, 0.07f), palette.CorrugatedMetal);

            // Switchboard control box on front-right with Fuse socket frame
            CreateVisualBox(genRoot.transform, "GeneratorPanel", new Vector3(0.68f, 0.72f, 0.15f), new Vector3(0.32f, 0.88f, 0.90f), palette.CorrugatedMetal);
            CreateVisualBox(genRoot.transform, "FuseSocketBay", new Vector3(0.85f, 0.74f, 0.15f), new Vector3(0.05f, 0.36f, 0.36f), palette.Cliff);

            // Mount official Battery & Amp parts as generator components
            MountOnParent(genRoot.transform, RadioBatteryFbx, "Gen_BatteryDetail", new Vector3(0.65f, 1.16f, -0.20f), 0.34f, palette.MilitaryRadio);
            MountOnParent(genRoot.transform, RadioAmpFbx, "Gen_CoreDetail", new Vector3(0.36f, 1.16f, 0.22f), 0.42f, palette.MilitaryRadio);

            // Status beacon orb + light on top of control panel
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "GeneratorLight";
            orb.transform.SetParent(genRoot.transform, false);
            orb.transform.localPosition = new Vector3(0.68f, 1.65f, 0.25f);
            orb.transform.localScale = Vector3.one * 0.34f;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            Renderer orbRenderer = orb.GetComponent<Renderer>();
            if (orbRenderer != null)
            {
                orbRenderer.sharedMaterial = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_StatusIndicator", new Color(0.95f, 0.3f, 0.15f));
            }

            Light pointLight = orb.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = 7f;
            pointLight.intensity = 1.6f;

            BoxCollider col = genRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(1.8f, 1.6f, 1.4f);

            GeneratorStation station = genRoot.AddComponent<GeneratorStation>();
            station.Bind(null, pointLight, orbRenderer);
            clearance.Reserve(genRoot.transform.position, 2.2f, "Generator");
            return station;
        }

        private static PowerCableNetwork CreatePowerCableNetwork(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            GeneratorStation generator)
        {
            GameObject cableRoot = new GameObject("Official_PowerCable_Network");
            cableRoot.transform.SetParent(env, false);
            cableRoot.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.PowerCable, "Visible Power Cable route connecting Generator to Military Radio.");

            Vector2[] waypoints =
            {
                new Vector2(12.2f, -5.5f), // 0: Generator
                new Vector2(14.5f, -3.5f), // 1: Node 1
                new Vector2(17.8f, -1.0f), // 2: Node 2
                new Vector2(21.6f,  1.6f), // 3: Node 3
                new Vector2(25.6f,  3.9f), // 4: Node 4
                new Vector2(29.0f,  5.3f)  // 5: Radio Overlook
            };

            Material indicatorMat = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_CableIndicator", new Color(0.25f, 0.25f, 0.28f));

            // Segment 0 -> 1 (lead-out from Generator to Node 1, lights up with Node 1)
            // Segment i -> i+1 lights up when Node i connects.
            var nodeList = new List<PowerCableNode>();
            Renderer[] finalSegRenderers = null;

            for (int n = 1; n <= 4; n++)
            {
                Vector2 wp = waypoints[n];
                float y = SpatialPlacementUtility.SampleSurfaceY(terrain, wp.x, wp.y);

                GameObject nodeGo = new GameObject($"PowerCable_Node_{n}");
                nodeGo.transform.SetParent(cableRoot.transform, false);
                nodeGo.transform.position = new Vector3(wp.x, y, wp.y);

                // Grounded official cable coil base under junction
                GameObject baseCoil = SpatialPlacementUtility.PlaceGroundedModel(
                    CableFbx, nodeGo.transform, "CableJunctionCoil", terrain, wp.x, wp.y, n * 35f,
                    targetHeight: 0.34f, sinkOffset: 0.02f, fallbackMat: palette.OfficialCable);

                // Junction post + glowing indicator cap so player sees it clearly from afar
                CreateVisualBox(nodeGo.transform, "JunctionPost", new Vector3(0f, 0.42f, 0f), new Vector3(0.32f, 0.55f, 0.32f), palette.Cliff);

                GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cap.name = "NodeStatusOrb";
                cap.transform.SetParent(nodeGo.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.80f, 0f);
                cap.transform.localScale = Vector3.one * 0.28f;
                Object.DestroyImmediate(cap.GetComponent<Collider>());
                Renderer capR = cap.GetComponent<Renderer>();
                if (capR != null) capR.sharedMaterial = indicatorMat;

                Light nl = cap.AddComponent<Light>();
                nl.type = LightType.Point;
                nl.range = 4.5f;
                nl.intensity = 0.5f;

                BoxCollider ncol = nodeGo.AddComponent<BoxCollider>();
                ncol.center = new Vector3(0f, 0.5f, 0f);
                ncol.size = new Vector3(1.0f, 1.0f, 1.0f);

                // Build visible cable run from previous waypoint to this node (or from this node to next)
                var segRenderers = new List<Renderer>();
                CreateCableSpan(cableRoot.transform, terrain, palette, indicatorMat, waypoints[n - 1], waypoints[n], $"CableSpan_{n - 1}_{n}", segRenderers);
                if (n == 4)
                {
                    var finalList = new List<Renderer>();
                    CreateCableSpan(cableRoot.transform, terrain, palette, indicatorMat, waypoints[4], waypoints[5], "CableSpan_4_Radio", finalList);
                    finalSegRenderers = finalList.ToArray();
                }

                PowerCableNode node = nodeGo.AddComponent<PowerCableNode>();
                node.BindVisuals(capR, segRenderers.ToArray(), nl);
                nodeList.Add(node);

                clearance.Reserve(nodeGo.transform.position, 1.1f, $"PowerCableNode_{n}");
            }

            PowerCableNetwork network = cableRoot.AddComponent<PowerCableNetwork>();
            network.BindGenerator(generator, finalSegRenderers);
            network.RebuildNodes();
            generator.Bind(network, generator.GetComponentInChildren<Light>(), generator.transform.Find("GeneratorLight")?.GetComponent<Renderer>());
            return network;
        }

        private static void CreateCableSpan(
            Transform parent,
            Terrain terrain,
            UrpMaterialConverter.MaterialPalette palette,
            Material indicatorMat,
            Vector2 a,
            Vector2 b,
            string spanName,
            List<Renderer> outIndicatorRenderers)
        {
            GameObject spanGo = new GameObject(spanName);
            spanGo.transform.SetParent(parent, false);

            float dist = Vector2.Distance(a, b);
            int subSegments = Mathf.Max(2, Mathf.CeilToInt(dist / 1.4f));
            GameObject cableSource = AssetDatabase.LoadAssetAtPath<GameObject>(CableFbx);

            for (int i = 0; i < subSegments; i++)
            {
                float t0 = (float)i / subSegments;
                float t1 = (float)(i + 1) / subSegments;
                Vector2 p0 = Vector2.Lerp(a, b, t0);
                Vector2 p1 = Vector2.Lerp(a, b, t1);
                Vector2 mid = (p0 + p1) * 0.5f;

                float y0 = SpatialPlacementUtility.SampleSurfaceY(terrain, p0.x, p0.y) + 0.07f;
                float y1 = SpatialPlacementUtility.SampleSurfaceY(terrain, p1.x, p1.y) + 0.07f;
                float ym = SpatialPlacementUtility.SampleSurfaceY(terrain, mid.x, mid.y) + 0.07f;

                Vector3 w0 = new Vector3(p0.x, y0, p0.y);
                Vector3 w1 = new Vector3(p1.x, y1, p1.y);
                Vector3 wm = new Vector3(mid.x, ym, mid.y);
                float segLen = Vector3.Distance(w0, w1);

                // Official cable mesh laid along ground
                if (cableSource != null)
                {
                    GameObject meshSeg = Object.Instantiate(cableSource);
                    meshSeg.name = $"OfficialCableSeg_{i}";
                    meshSeg.transform.SetParent(spanGo.transform, false);
                    meshSeg.transform.position = wm;
                    meshSeg.transform.LookAt(w1);
                    Collider[] cols = meshSeg.GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cols.Length; c++) if (cols[c] != null) Object.DestroyImmediate(cols[c]);
                    UrpMaterialConverter.EnsureUrpMaterials(meshSeg, palette.OfficialCable);

                    Bounds bnd = SpatialPlacementUtility.MeasureRendererBounds(meshSeg);
                    float maxHoriz = Mathf.Max(0.05f, Mathf.Max(bnd.size.x, bnd.size.z));
                    float uniform = (segLen * 0.85f) / maxHoriz;
                    meshSeg.transform.localScale = Vector3.one * Mathf.Clamp(uniform, 0.25f, 1.4f);
                    SpatialPlacementUtility.GroundFlushToY(meshSeg, ym, 0.02f);
                }

                // Continuous glowing conduit strip that visibly lights up along the cable route when powered
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = $"CableEnergyStrip_{i}";
                strip.transform.SetParent(spanGo.transform, false);
                strip.transform.position = wm + Vector3.up * 0.03f;
                strip.transform.LookAt(w1 + Vector3.up * 0.03f);
                strip.transform.localScale = new Vector3(0.11f, 0.07f, segLen * 1.04f);
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                Renderer sr = strip.GetComponent<Renderer>();
                if (sr != null)
                {
                    sr.sharedMaterial = indicatorMat;
                    outIndicatorRenderers.Add(sr);
                }
            }
        }

        private static MilitaryRadioStation CreateMilitaryRadioStation(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            PowerCableNetwork network,
            float x,
            float z,
            float yaw)
        {
            float surfaceY = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);

            GameObject stationRoot = new GameObject("Official_MilitaryRadio");
            stationRoot.transform.SetParent(env, false);
            stationRoot.transform.position = new Vector3(x, surfaceY, z);
            stationRoot.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Sturdy Wooden Field Desk so radio and kit props sit cleanly at chest/waist height
            const float deskTopLocalY = 0.85f;
            CreateVisualBox(stationRoot.transform, "RadioDeskTop", new Vector3(0f, deskTopLocalY - 0.05f, 0f), new Vector3(2.8f, 0.10f, 1.35f), palette.DeskWood);
            CreateVisualBox(stationRoot.transform, "RadioDeskLeg_FL", new Vector3(-1.25f, 0.40f, 0.55f), new Vector3(0.12f, 0.80f, 0.12f), palette.DeskWood);
            CreateVisualBox(stationRoot.transform, "RadioDeskLeg_FR", new Vector3(1.25f, 0.40f, 0.55f), new Vector3(0.12f, 0.80f, 0.12f), palette.DeskWood);
            CreateVisualBox(stationRoot.transform, "RadioDeskLeg_BL", new Vector3(-1.25f, 0.40f, -0.55f), new Vector3(0.12f, 0.80f, 0.12f), palette.DeskWood);
            CreateVisualBox(stationRoot.transform, "RadioDeskLeg_BR", new Vector3(1.25f, 0.40f, -0.55f), new Vector3(0.12f, 0.80f, 0.12f), palette.DeskWood);

            // Main Hero SM_Radio.fbx centered on desk
            MountOnParent(stationRoot.transform, RadioFbx, "OfficialVisual_SM_Radio", new Vector3(0f, deskTopLocalY, 0.05f), 0.95f, palette.MilitaryRadio);

            // Larger, spaced radio kit props so they read clearly on the desk
            MountOnParent(stationRoot.transform, RadioAntennaFbx, "Prop_Antenna", new Vector3(0.72f, deskTopLocalY, 0.22f), 1.25f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioAmpFbx, "Prop_Ampfilter", new Vector3(-0.95f, deskTopLocalY, 0.12f), 0.58f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioBatteryFbx, "Prop_Battery", new Vector3(-0.95f, deskTopLocalY, -0.42f), 0.40f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioHeadphonesFbx, "Prop_Headphones", new Vector3(1.05f, deskTopLocalY, -0.22f), 0.40f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioHeadphonesHolderFbx, "Prop_HeadphonesHolder", new Vector3(1.28f, deskTopLocalY, 0.18f), 0.46f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioTelephoneFbx, "Prop_Telephone", new Vector3(-0.42f, deskTopLocalY, -0.42f), 0.38f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioHandFbx, "Prop_HandRadio", new Vector3(0.52f, deskTopLocalY, -0.42f), 0.40f, palette.MilitaryRadio);
            MountOnParent(stationRoot.transform, RadioWalkieGpsFbx, "Prop_WalkieGPS", new Vector3(0.95f, deskTopLocalY, 0.42f), 0.36f, palette.MilitaryRadio);

            // Compact Metallic Communications Mast + Status LED behind desk
            CreateVisualCylinder(stationRoot.transform, "RadioSignalMast", new Vector3(0f, 1.45f, 0.52f), new Vector3(0.08f, 1.15f, 0.08f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualBox(stationRoot.transform, "RadioCrossArm", new Vector3(0f, 2.35f, 0.52f), new Vector3(0.75f, 0.06f, 0.06f), palette.CorrugatedMetal);

            // Diegetic desk lamp accents (lit via MilitaryRadioStation part/power state)
            GameObject deskLamp = CreateVisualBox(stationRoot.transform, "DeskLamp_Housing", new Vector3(-1.15f, deskTopLocalY + 0.22f, 0.42f), new Vector3(0.16f, 0.28f, 0.16f), palette.CorrugatedMetal);
            GameObject deskLampBulb = CreateVisualBox(stationRoot.transform, "RadioAccent_DeskLamp", new Vector3(-1.15f, deskTopLocalY + 0.38f, 0.42f), new Vector3(0.12f, 0.10f, 0.12f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_LanternGlow", new Color(1f, 0.78f, 0.35f)));
            Light deskLampLight = deskLampBulb.AddComponent<Light>();
            deskLampLight.type = LightType.Point;
            deskLampLight.color = new Color(1f, 0.82f, 0.45f);
            deskLampLight.range = 5.5f;
            deskLampLight.intensity = 1.55f;
            CreateVisualBox(stationRoot.transform, "RadioAccent_ModuleSlot", new Vector3(0.62f, deskTopLocalY + 0.08f, -0.42f), new Vector3(0.34f, 0.08f, 0.22f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_StatusIndicator", new Color(0.95f, 0.25f, 0.15f)));
            _ = deskLamp;
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "RadioStatusBeacon";
            beacon.transform.SetParent(stationRoot.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 2.66f, 0.52f);
            beacon.transform.localScale = Vector3.one * 0.22f;
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
            Renderer beaconR = beacon.GetComponent<Renderer>();
            if (beaconR != null)
            {
                beaconR.sharedMaterial = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_RadioBeacon", new Color(0.95f, 0.25f, 0.15f));
            }

            Light beaconLight = beacon.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.range = 14f;
            beaconLight.intensity = 1.5f;

            // Chapter 5 Victory Rescue Sky Beacon (disabled until 100% rescue transmission)
            GameObject victoryBeacon = new GameObject("VictoryFlareBeacon");
            victoryBeacon.transform.SetParent(stationRoot.transform, false);
            victoryBeacon.transform.localPosition = new Vector3(0f, 2.75f, 0.52f);
            Material flareBeamMat = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_VictoryBeam", new Color(0.22f, 1f, 0.56f));
            CreateVisualCylinder(victoryBeacon.transform, "RescueSkyBeam", new Vector3(0f, 9f, 0f), new Vector3(0.24f, 9f, 0.24f), Quaternion.identity, flareBeamMat);
            Light victoryLight = victoryBeacon.AddComponent<Light>();
            victoryLight.type = LightType.Point;
            victoryLight.color = new Color(0.25f, 1f, 0.55f);
            victoryLight.range = 32f;
            victoryLight.intensity = 7f;
            victoryBeacon.SetActive(false);

            BoxCollider col = stationRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(2.9f, 1.8f, 1.6f);

            MilitaryRadioStation radio = stationRoot.AddComponent<MilitaryRadioStation>();
            radio.BindPowerNetwork(network);
            radio.BindVisuals(beaconLight, beaconR, victoryBeacon);
            radio.SetRequiredItems(ItemId.RadioModule, ItemId.PowerCell);

            stationRoot.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.MilitaryRadio, "Hero Military Radio station on the Overlook plateau.");

            clearance.Reserve(stationRoot.transform.position, 2.8f, "Official_MilitaryRadio");
            return radio;
        }

        private static void CreateLighthouseLandmark(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z)
        {
            GameObject lh = SpatialPlacementUtility.PlaceGroundedModel(
                NvLighthouseFbx, env, "Lighthouse", terrain, x, z, -30f,
                targetHeight: 14.5f, sinkOffset: 0.15f, slotMaterials: palette.LighthouseSlots);

            if (lh == null) return;

            Bounds b = SpatialPlacementUtility.MeasureRendererBounds(lh);
            GameObject beaconGo = new GameObject("LighthouseBeaconLight");
            beaconGo.transform.SetParent(lh.transform, false);
            beaconGo.transform.position = new Vector3(b.center.x, b.max.y - 1.2f, b.center.z);
            Light light = beaconGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.88f, 0.58f);
            light.range = 55f;
            light.intensity = 7.5f;

            GameObject sweepGo = new GameObject("LighthouseSweepBeam");
            sweepGo.transform.SetParent(beaconGo.transform, false);
            sweepGo.transform.localPosition = Vector3.zero;
            sweepGo.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            Light spot = sweepGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.92f, 0.68f);
            spot.range = 75f;
            spot.spotAngle = 36f;
            spot.intensity = 28f;
            beaconGo.AddComponent<LighthouseBeaconRotor>();

            CapsuleCollider col = lh.AddComponent<CapsuleCollider>();
            col.center = lh.transform.InverseTransformPoint(b.center);
            col.radius = 2.4f;
            col.height = b.size.y;

            clearance.Reserve(lh.transform.position, 4.2f, "Lighthouse");
        }

        private static void PopulateEnvironmentDecor(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject decor = new GameObject("EnvironmentDecor");
            decor.transform.SetParent(env, false);

            // 1. Offshore archipelago islets (outside playable 340m ocean terrain)
            Vector3[] isletSpots =
            {
                new Vector3(-152f, 0f, 142f),
                new Vector3(152f, 0f, -142f),
                new Vector3(-150f, 0f, -138f)
            };
            float[] isletHeights = { 8.5f, 7.5f, 7.0f };
            for (int i = 0; i < isletSpots.Length; i++)
            {
                GameObject islet = SpatialPlacementUtility.PlaceGroundedModel(
                    NvIslandFbx, decor.transform, $"Offshore_Islet_{i + 1}", null,
                    isletSpots[i].x, isletSpots[i].z, i * 115f,
                    targetHeight: isletHeights[i], sinkOffset: 1.6f, fallbackMat: palette.IslandMesh);
                if (islet != null)
                {
                    islet.transform.position = new Vector3(isletSpots[i].x, -0.9f, isletSpots[i].z);
                }
            }

            // 2. Yughues Palm Trees across both expanded islands (16 designated trees are choppable for Wood!)
            Vector2[] palmCandidates =
            {
                // West Beach & Hills (leaving West Beach Crash Strip at -35, 14 completely clear of trees)
                new Vector2(-24f,  22f), new Vector2(-32f, -12f), new Vector2(-24f,  19f),
                new Vector2(-23f, -18f), new Vector2(-17f,  15f), new Vector2(-14f, -19f),
                new Vector2(-46f,  -4f), new Vector2(-25f,  25f), new Vector2(-20f, -24f),
                new Vector2(-13f,  11f), new Vector2(-45f,  23f), new Vector2(-42f, -24f),
                new Vector2(-56f,  18f), new Vector2(-52f, -14f), new Vector2(-36f,  29f),
                new Vector2(-34f, -29f), new Vector2(-58f,   0f), new Vector2(-48f,  29f),
                // East Camp, Settlement & Ridge
                new Vector2( 13f,  15f), new Vector2( 14f, -14f), new Vector2( 22f,  24f),
                new Vector2( 22f, -24f), new Vector2( 31f, -15f), new Vector2( 38f, -11f),
                new Vector2( 40f,   1f), new Vector2( 28f,  26f), new Vector2( 18f, -28f),
                new Vector2( 36f,  28f), new Vector2( 46f,  12f), new Vector2( 44f, -22f),
                new Vector2( 54f,  -4f), new Vector2( 56f,  16f), new Vector2( 52f, -20f),
                new Vector2( 62f,   6f), new Vector2( 60f, -12f), new Vector2( 48f,  26f),
                new Vector2( 16f,  28f), new Vector2( 42f, -30f), new Vector2( 64f,  20f)
            };

            int palmIndex = 0;
            int choppableCount = 0;
            for (int i = 0; i < palmCandidates.Length; i++)
            {
                float px = palmCandidates[i].x;
                float pz = palmCandidates[i].y;
                float groundY = SpatialPlacementUtility.SampleSurfaceY(terrain, px, pz);
                if (groundY < 0.95f) continue;
                if (clearance.HasOverlap(px, pz, 2.5f, out _)) continue;

                string fbx = YughuesPalms[palmIndex % YughuesPalms.Length];
                float targetH = 6.0f + (palmIndex % 4) * 0.9f;
                GameObject palm = SpatialPlacementUtility.PlaceGroundedModel(
                    fbx, decor.transform, $"Palm_{palmIndex + 1}", terrain, px, pz,
                    yawDegrees: palmIndex * 47f, targetHeight: targetH, sinkOffset: 0.12f,
                    fallbackMat: palette.YughuesPalm);

                if (palm != null)
                {
                    UrpMaterialConverter.ApplySlotMaterials(palm, new[] { palette.YughuesPalm });
                    CapsuleCollider trunkCol = palm.AddComponent<CapsuleCollider>();
                    trunkCol.center = new Vector3(0f, targetH * 0.35f, 0f);
                    trunkCol.radius = 0.42f;
                    trunkCol.height = targetH * 0.7f;

                    if (palmIndex % 2 == 0 && choppableCount < 16)
                    {
                        palm.AddComponent<ChoppableTree>();
                        choppableCount++;
                    }

                    clearance.Reserve(palm.transform.position, 2.5f, palm.name);
                    palmIndex++;
                }
            }

            // 3. NVJOB Palm Clumps on peripheral slopes
            Vector2[] nvClumps = { new Vector2(-50f, 19f), new Vector2(50f, -8f), new Vector2(16f, 32f), new Vector2(-48f, -22f), new Vector2(58f, 18f) };
            Material[] nvMats = { palette.NvPalmBark, palette.NvPalmFrond };
            for (int i = 0; i < nvClumps.Length; i++)
            {
                float cx = nvClumps[i].x;
                float cz = nvClumps[i].y;
                if (SpatialPlacementUtility.SampleSurfaceY(terrain, cx, cz) < 0.85f) continue;
                if (clearance.HasOverlap(cx, cz, 2.8f, out _)) continue;

                GameObject clump = SpatialPlacementUtility.PlaceGroundedModel(
                    NvPalmsFbx, decor.transform, $"PalmClump_{i + 1}", terrain, cx, cz,
                    yawDegrees: i * 95f, targetHeight: 6.4f, sinkOffset: 0.15f, slotMaterials: nvMats);
                if (clump != null)
                {
                    CapsuleCollider clumpCol = clump.AddComponent<CapsuleCollider>();
                    clumpCol.center = new Vector3(0f, 2.2f, 0f);
                    clumpCol.radius = 0.65f;
                    clumpCol.height = 4.4f;
                    clearance.Reserve(clump.transform.position, 2.8f, clump.name);
                }
            }

            // 4. Sculpted Coastal Boulder Clusters
            Vector2[] rockSpots =
            {
                new Vector2(-46f, -15f), new Vector2(-13f, 12f), new Vector2(-12f, -14f),
                new Vector2( 13f, -13f), new Vector2( 21f, 14f), new Vector2( 36f, 14f),
                new Vector2( 28f, -17f), new Vector2(-56f,  8f), new Vector2( 54f, 10f),
                new Vector2( 48f, -26f), new Vector2(-36f, 26f), new Vector2( 62f, -6f)
            };
            for (int i = 0; i < rockSpots.Length; i++)
            {
                float rx = rockSpots[i].x;
                float rz = rockSpots[i].y;
                if (SpatialPlacementUtility.SampleSurfaceY(terrain, rx, rz) < 0.45f) continue;
                if (clearance.HasOverlap(rx, rz, 2.0f, out _)) continue;
                SpawnRockCluster(decor.transform, terrain, rx, rz, i, palette);
                clearance.Reserve(new Vector3(rx, 0f, rz), 2.0f, $"RockCluster_{i + 1}");
            }

            // 5. Lush 3D Tropical Ferns & Grass Tufts around vegetated areas
            SpawnTropicalFerns(decor.transform, terrain, clearance, palette, 46);
            SpawnGrassTufts(decor.transform, terrain, clearance, palette, 28);
        }

        private static void SpawnRockCluster(Transform parent, Terrain terrain, float cx, float cz, int seed, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject cluster = new GameObject($"RockCluster_{seed + 1}");
            cluster.transform.SetParent(parent, false);
            float baseY = SpatialPlacementUtility.SampleSurfaceY(terrain, cx, cz);
            cluster.transform.position = new Vector3(cx, baseY, cz);

            for (int i = 0; i < 3; i++)
            {
                float ox = (i - 1) * 1.05f;
                float oz = ((i + seed) % 2 == 0 ? 0.65f : -0.55f);
                float wy = SpatialPlacementUtility.SampleSurfaceY(terrain, cx + ox, cz + oz);
                Mesh rockMesh = ProceduralIslandMeshes.GetOrCreateSculptedRock((seed + i) % 3);
                GameObject rock = new GameObject($"SculptedRock_{i + 1}");
                rock.transform.SetParent(cluster.transform, false);
                rock.AddComponent<MeshFilter>().sharedMesh = rockMesh;
                MeshRenderer r = rock.AddComponent<MeshRenderer>();
                r.sharedMaterial = (i % 2 == 0) ? palette.MossRock : palette.Cliff;

                float s = 0.85f + (i % 3) * 0.35f;
                rock.transform.localScale = new Vector3(s * 1.15f, s * 0.85f, s);
                rock.transform.rotation = Quaternion.Euler(seed * 9f, i * 63f, 0f);
                rock.transform.position = new Vector3(cx + ox, wy, cz + oz);
                SpatialPlacementUtility.GroundFlushToY(rock, wy, 0.14f);

                MeshCollider mc = rock.AddComponent<MeshCollider>();
                mc.sharedMesh = rockMesh;
                mc.convex = true;
            }
        }

        private static void SpawnTropicalFerns(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            int targetCount)
        {
            GameObject fernRoot = new GameObject("TropicalFerns");
            fernRoot.transform.SetParent(parent, false);

            int placed = 0;
            for (int i = 0; i < targetCount * 4 && placed < targetCount; i++)
            {
                float fx = (((i * 83) % 76) - 38f);
                float fz = (((i * 47) % 48) - 24f);
                float fy = SpatialPlacementUtility.SampleSurfaceY(terrain, fx, fz);
                if (fy < 2.25f) continue;
                if (clearance.HasOverlap(fx, fz, 1.3f, out _)) continue;

                Mesh fernMesh = ProceduralIslandMeshes.GetOrCreateTropicalFern(placed % 2);
                GameObject fern = new GameObject($"TropicalFern_{placed + 1}");
                fern.transform.SetParent(fernRoot.transform, false);
                fern.AddComponent<MeshFilter>().sharedMesh = fernMesh;
                MeshRenderer r = fern.AddComponent<MeshRenderer>();
                r.sharedMaterial = palette.FernLeaf;

                float scale = 0.85f + (placed % 4) * 0.2f;
                fern.transform.localScale = Vector3.one * scale;
                fern.transform.position = new Vector3(fx, fy - 0.04f, fz);
                fern.transform.rotation = Quaternion.Euler(0f, placed * 51f, 0f);
                placed++;
            }
        }

        private static void SpawnGrassTufts(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            int targetCount)
        {
            GameObject grassRoot = new GameObject("GrassTufts");
            grassRoot.transform.SetParent(parent, false);

            int placed = 0;
            for (int i = 0; i < targetCount * 3 && placed < targetCount; i++)
            {
                float gx = (((i * 73) % 72) - 36f);
                float gz = (((i * 41) % 44) - 22f);
                float gy = SpatialPlacementUtility.SampleSurfaceY(terrain, gx, gz);
                if (gy < 2.25f) continue; // only on grassy inland zones above beaches
                if (clearance.HasOverlap(gx, gz, 1.0f, out _)) continue;

                GameObject tuft = GameObject.CreatePrimitive(PrimitiveType.Quad);
                tuft.name = $"GrassTuft_{placed + 1}";
                Object.DestroyImmediate(tuft.GetComponent<Collider>());
                tuft.transform.SetParent(grassRoot.transform, false);
                tuft.transform.localScale = new Vector3(1.1f, 0.9f, 1f);
                tuft.transform.position = new Vector3(gx, gy + 0.42f, gz);
                tuft.transform.rotation = Quaternion.Euler(0f, i * 33f, 0f);
                Renderer r = tuft.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = (placed % 2 == 0) ? palette.GrassBillboardA : palette.GrassBillboardB;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

                placed++;
            }
        }

        private static GameObject CreateVisualBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void MountOnParent(Transform parent, string assetPath, string name, Vector3 localBasePos, float targetHeight, Material fallbackMat)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null)
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing kit asset: {assetPath}");
                return;
            }

            GameObject go = Object.Instantiate(src);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localBasePos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            UrpMaterialConverter.EnsureUrpMaterials(go, fallbackMat);

            Bounds raw = SpatialPlacementUtility.MeasureRendererBounds(go);
            float scale = targetHeight / Mathf.Max(0.01f, raw.size.y);
            go.transform.localScale = Vector3.one * scale;

            Bounds fitted = SpatialPlacementUtility.MeasureRendererBounds(go);
            Vector3 desiredWorldBase = parent.TransformPoint(localBasePos);
            go.transform.position += new Vector3(
                desiredWorldBase.x - fitted.center.x,
                desiredWorldBase.y - fitted.min.y,
                desiredWorldBase.z - fitted.center.z);
        }

        private static void ConfigurePlayerAudioAndCamera(GameObject player)
        {
            if (player == null) return;
            Camera cam = player.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                var camData = cam.GetUniversalAdditionalCameraData();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                }
            }

            var clips = new List<AudioClip>();
            for (int i = 0; i < FootstepClipPaths.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepClipPaths[i]);
                if (clip != null) clips.Add(clip);
            }

            FirstPersonPlayerController fp = player.GetComponent<FirstPersonPlayerController>();
            if (fp != null && clips.Count > 0)
            {
                fp.SetFootstepClips(clips.ToArray());
            }
        }

        private static void SetupPostProcessing(Transform root)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
            else
            {
                profile = Object.Instantiate(profile);
            }

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.48f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(true);

            if (!profile.TryGet(out ColorAdjustments colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.Override(0.14f);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(14f);

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.36f);

            GameObject volGo = new GameObject("GlobalPostProcessVolume");
            volGo.transform.SetParent(root, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        private static void SetupAmbientAudio(Transform managersParent)
        {
            GameObject audioRoot = new GameObject("AmbientAudio");
            audioRoot.transform.SetParent(managersParent, false);

            InstantiateAudioPrefab(WindAudioPrefab, audioRoot.transform, 0.42f);
            InstantiateAudioPrefab(MusicAudioPrefab, audioRoot.transform, 0.18f);

            AudioClip oceanClip = AssetDatabase.LoadAssetAtPath<AudioClip>(OceanWaveClipPath);
            if (oceanClip != null)
            {
                GameObject oceanSfx = new GameObject("OceanWaves_Audio");
                oceanSfx.transform.SetParent(audioRoot.transform, false);
                AudioSource src = oceanSfx.AddComponent<AudioSource>();
                src.clip = oceanClip;
                src.loop = true;
                src.playOnAwake = true;
                src.volume = 0.22f;
                src.spatialBlend = 0f;
            }
        }

        private static void InstantiateAudioPrefab(string path, Transform parent, float volume)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab) ?? Object.Instantiate(prefab);
            inst.transform.SetParent(parent, false);
            AudioSource src = inst.GetComponent<AudioSource>();
            if (src != null)
            {
                src.volume = volume;
                src.loop = true;
                src.playOnAwake = true;
            }
        }

        private static void CreateSurvivorCampfire(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject camp = new GameObject("Survivor_Campfire");
            camp.transform.SetParent(env, false);
            camp.transform.position = new Vector3(x, y, z);

            for (int i = 0; i < 4; i++)
            {
                GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                log.name = $"CampLog_{i}";
                log.transform.SetParent(camp.transform, false);
                log.transform.localScale = new Vector3(0.18f, 0.55f, 0.18f);
                log.transform.localRotation = Quaternion.Euler(78f, i * 45f, 0f);
                log.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                Object.DestroyImmediate(log.GetComponent<Collider>());
                Renderer lr = log.GetComponent<Renderer>();
                if (lr != null) lr.sharedMaterial = palette.DeskWood;
            }

            GameObject embers = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            embers.name = "CampEmbers";
            embers.transform.SetParent(camp.transform, false);
            embers.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            embers.transform.localScale = new Vector3(0.45f, 0.20f, 0.45f);
            Object.DestroyImmediate(embers.GetComponent<Collider>());
            Renderer er = embers.GetComponent<Renderer>();
            if (er != null) er.sharedMaterial = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_CampEmbers", new Color(1f, 0.42f, 0.08f));

            Light fireLight = embers.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.58f, 0.22f);
            fireLight.range = 12f;
            fireLight.intensity = 3.5f;
            embers.AddComponent<LighthouseBeaconRotor>().ConfigureFlicker(fireLight, 3.5f, 0.75f);
            AttachFireParticleVFX(camp.transform, new Vector3(0f, 0.22f, 0f), 1.0f);
            camp.AddComponent<CampfireInteractable>().Configure(startLit: true, needsWood: false, null, fireLight);

            SphereCollider fireCol = camp.AddComponent<SphereCollider>();
            fireCol.center = new Vector3(0f, 0.25f, 0f);
            fireCol.radius = 0.65f;

            clearance.Reserve(camp.transform.position, 1.8f, "Survivor_Campfire");
        }

        private static void CreateBridgeLanterns(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            Vector2[] lanternSpots =
            {
                new Vector2(-9.2f,  2.5f),
                new Vector2(-9.2f, -2.5f),
                new Vector2( 9.2f,  2.5f),
                new Vector2( 9.2f, -2.5f)
            };

            Material lanternGlow = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_LanternGlow", new Color(1f, 0.78f, 0.35f));

            for (int i = 0; i < lanternSpots.Length; i++)
            {
                float lx = lanternSpots[i].x;
                float lz = lanternSpots[i].y;
                float ly = SpatialPlacementUtility.SampleSurfaceY(terrain, lx, lz);

                GameObject post = new GameObject($"BridgeLantern_{i + 1}");
                post.transform.SetParent(env, false);
                post.transform.position = new Vector3(lx, ly, lz);

                CreateVisualBox(post.transform, "Post", new Vector3(0f, 0.9f, 0f), new Vector3(0.18f, 1.8f, 0.18f), palette.DeskWood);
                GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "LanternBulb";
                bulb.transform.SetParent(post.transform, false);
                bulb.transform.localPosition = new Vector3(0f, 1.92f, 0f);
                bulb.transform.localScale = Vector3.one * 0.28f;
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                Renderer br = bulb.GetComponent<Renderer>();
                if (br != null) br.sharedMaterial = lanternGlow;

                Light bl = bulb.AddComponent<Light>();
                bl.type = LightType.Point;
                bl.color = new Color(1f, 0.78f, 0.36f);
                bl.range = 8f;
                bl.intensity = 1.8f;

                BoxCollider col = post.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.size = new Vector3(0.32f, 1.8f, 0.32f);

                clearance.Reserve(post.transform.position, 0.8f, post.name);
            }
        }

        private static void SpawnAtmosphericFireflies(Transform env, Terrain terrain)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirefliesPrefab);
            Vector2[] spots =
            {
                new Vector2(-24f, 2f),
                new Vector2(15f, 3f),
                new Vector2(29f, 6f)
            };

            if (prefab != null)
            {
                for (int i = 0; i < spots.Length; i++)
                {
                    float y = SpatialPlacementUtility.SampleSurfaceY(terrain, spots[i].x, spots[i].y) + 1.4f;
                    GameObject fx = (GameObject)PrefabUtility.InstantiatePrefab(prefab) ?? Object.Instantiate(prefab);
                    fx.name = $"Fireflies_{i + 1}";
                    fx.transform.SetParent(env, false);
                    fx.transform.position = new Vector3(spots[i].x, y, spots[i].y);
                }
            }

            // Soft drifting quarantine spore / jungle pollen motes (100% procedural URP)
            Vector2[] moteZones = { new Vector2(21.5f, -12.5f), new Vector2(19.0f, 12.5f), new Vector2(-26.5f, -4.8f) };
            for (int m = 0; m < moteZones.Length; m++)
            {
                float y = SpatialPlacementUtility.SampleSurfaceY(terrain, moteZones[m].x, moteZones[m].y) + 1.8f;
                GameObject moteGo = new GameObject($"AmbientSpores_{m + 1}");
                moteGo.transform.SetParent(env, false);
                moteGo.transform.position = new Vector3(moteZones[m].x, y, moteZones[m].y);

                ParticleSystem ps = moteGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.maxParticles = 35;
                main.startColor = m < 2
                    ? new Color(0.82f, 0.92f, 0.45f, 0.35f) // quarantine spore tint
                    : new Color(1f, 0.88f, 0.62f, 0.32f);    // warm beach dust motes
                var emission = ps.emission;
                emission.rateOverTime = 6f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(11f, 2.8f, 11f);
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.35f;
                noise.frequency = 0.4f;
                ParticleSystemRenderer pr = moteGo.GetComponent<ParticleSystemRenderer>();
                pr.renderMode = ParticleSystemRenderMode.Billboard;
                pr.sharedMaterial = ProceduralVfxFactory.GetSoftParticleMaterial();
            }
        }

        private static GameObject CreateVisualCylinder(Transform parent, string name, Vector3 localPos, Vector3 scale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void CreateSurvivorShelter(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject shelter = new GameObject("Survivor_Shelter");
            shelter.transform.SetParent(env, false);
            shelter.transform.position = new Vector3(x, y, z);
            shelter.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Wooden pallet floor
            CreateVisualBox(shelter.transform, "PalletBase", new Vector3(0f, 0.07f, 0f), new Vector3(2.8f, 0.14f, 2.2f), palette.DeskWood);
            // Four corner timber poles (sloped roof taller at front, lower at back)
            CreateVisualCylinder(shelter.transform, "Pole_FL", new Vector3(-1.3f, 1.05f,  1.0f), new Vector3(0.11f, 1.05f, 0.11f), Quaternion.identity, palette.DeskWood);
            CreateVisualCylinder(shelter.transform, "Pole_FR", new Vector3( 1.3f, 1.05f,  1.0f), new Vector3(0.11f, 1.05f, 0.11f), Quaternion.identity, palette.DeskWood);
            CreateVisualCylinder(shelter.transform, "Pole_BL", new Vector3(-1.3f, 0.72f, -1.0f), new Vector3(0.11f, 0.72f, 0.11f), Quaternion.identity, palette.DeskWood);
            CreateVisualCylinder(shelter.transform, "Pole_BR", new Vector3( 1.3f, 0.72f, -1.0f), new Vector3(0.11f, 0.72f, 0.11f), Quaternion.identity, palette.DeskWood);

            // Sloped canvas tarp roof
            GameObject tarp = CreateVisualBox(shelter.transform, "CanvasTarpRoof", new Vector3(0f, 1.78f, 0f), new Vector3(3.05f, 0.06f, 2.45f), palette.CanvasTarp);
            tarp.transform.localRotation = Quaternion.Euler(17f, 0f, 0f);

            // Oil drum & spare barrel next to shelter (solid colliders so player never clips through)
            GameObject d1 = CreateVisualCylinder(shelter.transform, "OilDrum_1", new Vector3(1.85f, 0.52f, -0.35f), new Vector3(0.62f, 0.52f, 0.62f), Quaternion.identity, palette.RustMetal);
            d1.AddComponent<CapsuleCollider>();
            GameObject d2 = CreateVisualCylinder(shelter.transform, "OilDrum_2", new Vector3(-1.75f, 0.45f, -0.60f), new Vector3(0.55f, 0.45f, 0.55f), Quaternion.identity, palette.CorrugatedMetal);
            d2.AddComponent<CapsuleCollider>();

            BoxCollider col = shelter.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(3.2f, 1.8f, 2.4f);

            clearance.Reserve(shelter.transform.position, 2.6f, "Survivor_Shelter");
        }

        private static void CreateWreckedRaft(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject raft = new GameObject("Wrecked_Boat_Raft");
            raft.transform.SetParent(env, false);
            raft.transform.position = new Vector3(x, y + 0.04f, z);
            raft.transform.rotation = Quaternion.Euler(-4f, yaw, 7f);

            // Hull planks
            for (int p = -2; p <= 2; p++)
            {
                CreateVisualBox(raft.transform, $"HullPlank_{p + 3}", new Vector3(p * 0.36f, 0.10f, 0f), new Vector3(0.32f, 0.14f, 3.6f), palette.BoatWood);
            }
            // Cross-benches & gunwales
            CreateVisualBox(raft.transform, "SideRail_L", new Vector3(-0.88f, 0.28f, 0f), new Vector3(0.14f, 0.34f, 3.6f), palette.BoatWood);
            CreateVisualBox(raft.transform, "SideRail_R", new Vector3( 0.88f, 0.28f, 0f), new Vector3(0.14f, 0.34f, 3.6f), palette.BoatWood);
            CreateVisualBox(raft.transform, "Bench_Front", new Vector3(0f, 0.32f,  0.85f), new Vector3(1.65f, 0.08f, 0.35f), palette.DeskWood);
            CreateVisualBox(raft.transform, "Bench_Back",  new Vector3(0f, 0.32f, -0.85f), new Vector3(1.65f, 0.08f, 0.35f), palette.DeskWood);
            // Broken mast + oar
            GameObject mast = CreateVisualCylinder(raft.transform, "BrokenMast", new Vector3(0f, 0.95f, 0.1f), new Vector3(0.12f, 0.95f, 0.12f), Quaternion.Euler(14f, 0f, -12f), palette.DeskWood);
            CreateVisualCylinder(raft.transform, "DriftwoodOar", new Vector3(0.45f, 0.24f, -0.35f), new Vector3(0.06f, 1.15f, 0.06f), Quaternion.Euler(86f, 25f, 0f), palette.BoatWood);

            BoxCollider col = raft.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.3f, 0f);
            col.size = new Vector3(1.9f, 0.6f, 3.7f);

            clearance.Reserve(raft.transform.position, 2.5f, "Wrecked_Boat_Raft");
        }

        private static void CreateEastCampOutpost(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject outpost = new GameObject("East_Camp_Outpost");
            outpost.transform.SetParent(env, false);
            outpost.transform.position = new Vector3(x, y, z);
            outpost.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Corrugated metal shelter frame
            CreateVisualBox(outpost.transform, "OutpostPallet", new Vector3(0f, 0.07f, 0f), new Vector3(3.1f, 0.14f, 2.3f), palette.DeskWood);
            CreateVisualCylinder(outpost.transform, "MetalPost_FL", new Vector3(-1.4f, 1.15f,  1.0f), new Vector3(0.10f, 1.15f, 0.10f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualCylinder(outpost.transform, "MetalPost_FR", new Vector3( 1.4f, 1.15f,  1.0f), new Vector3(0.10f, 1.15f, 0.10f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualCylinder(outpost.transform, "MetalPost_BL", new Vector3(-1.4f, 0.90f, -1.0f), new Vector3(0.10f, 0.90f, 0.10f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualCylinder(outpost.transform, "MetalPost_BR", new Vector3( 1.4f, 0.90f, -1.0f), new Vector3(0.10f, 0.90f, 0.10f), Quaternion.identity, palette.CorrugatedMetal);

            GameObject roof = CreateVisualBox(outpost.transform, "CorrugatedRoof", new Vector3(0f, 2.05f, 0f), new Vector3(3.4f, 0.08f, 2.6f), palette.CorrugatedMetal);
            roof.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);

            // Two industrial oil drums (solid colliders)
            GameObject odA = CreateVisualCylinder(outpost.transform, "OutpostDrum_A", new Vector3(1.85f, 0.52f, 0.25f), new Vector3(0.62f, 0.52f, 0.62f), Quaternion.identity, palette.RustMetal);
            odA.AddComponent<CapsuleCollider>();
            GameObject odB = CreateVisualCylinder(outpost.transform, "OutpostDrum_B", new Vector3(1.85f, 0.52f, -0.50f), new Vector3(0.62f, 0.52f, 0.62f), Quaternion.identity, palette.GeneratorMetal);
            odB.AddComponent<CapsuleCollider>();

            BoxCollider col = outpost.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(3.4f, 2.0f, 2.4f);

            clearance.Reserve(outpost.transform.position, 2.8f, "East_Camp_Outpost");
        }

        private static void AttachFireParticleVFX(Transform parent, Vector3 localPos, float scale)
        {
            Material additiveMat = ProceduralVfxFactory.GetAdditiveGlowMaterial();
            Material softMat = ProceduralVfxFactory.GetSoftParticleMaterial();

            // 1. Main Dancing Flame Core (Additive URP Glow with smooth Noise turbulence)
            GameObject fireGo = new GameObject("FireVFX");
            fireGo.transform.SetParent(parent, false);
            fireGo.transform.localPosition = localPos;
            fireGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem ps = fireGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.05f * scale, 2.05f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f * scale, 0.62f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.30f, 0.95f), new Color(1f, 0.38f, 0.06f, 0.85f));
            main.maxParticles = 75;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 38f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 13f;
            shape.radius = 0.22f * scale;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.36f * scale;
            noise.frequency = 1.8f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.96f, 0.56f), 0f), new GradientColorKey(new Color(1f, 0.44f, 0.08f), 0.55f), new GradientColorKey(new Color(0.45f, 0.14f, 0.04f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.70f, 0.50f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.95f, 1f, 0.08f));

            ParticleSystemRenderer pr = fireGo.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = additiveMat;

            // 1b. Soft Heat Glow Base
            GameObject coreGo = new GameObject("FireHeatCore");
            coreGo.transform.SetParent(fireGo.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0f, 0.12f * scale);
            ParticleSystem cps = coreGo.AddComponent<ParticleSystem>();
            var cMain = cps.main;
            cMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            cMain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f * scale, 0.55f * scale);
            cMain.startSize = new ParticleSystem.MinMaxCurve(0.55f * scale, 0.85f * scale);
            cMain.startColor = new Color(1f, 0.62f, 0.16f, 0.45f);
            cMain.maxParticles = 16;
            var cEm = cps.emission;
            cEm.rateOverTime = 14f;
            var cSh = cps.shape;
            cSh.shapeType = ParticleSystemShapeType.Sphere;
            cSh.radius = 0.14f * scale;
            ParticleSystemRenderer cpr = coreGo.GetComponent<ParticleSystemRenderer>();
            cpr.renderMode = ParticleSystemRenderMode.Billboard;
            cpr.sharedMaterial = additiveMat;

            // 2. Rising Glowing Sparks / Embers
            GameObject emberGo = new GameObject("FireEmbers");
            emberGo.transform.SetParent(fireGo.transform, false);
            ParticleSystem eps = emberGo.AddComponent<ParticleSystem>();
            var emMain = eps.main;
            emMain.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            emMain.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * scale, 3.1f * scale);
            emMain.startSize = new ParticleSystem.MinMaxCurve(0.04f * scale, 0.09f * scale);
            emMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.90f, 0.42f, 1f), new Color(1f, 0.44f, 0.08f, 0.92f));
            emMain.maxParticles = 40;
            var emEmission = eps.emission;
            emEmission.rateOverTime = 16f;
            var emShape = eps.shape;
            emShape.shapeType = ParticleSystemShapeType.Cone;
            emShape.angle = 22f;
            emShape.radius = 0.20f * scale;
            var emNoise = eps.noise;
            emNoise.enabled = true;
            emNoise.strength = 0.72f * scale;
            emNoise.frequency = 1.25f;
            ParticleSystemRenderer epr = emberGo.GetComponent<ParticleSystemRenderer>();
            epr.renderMode = ParticleSystemRenderMode.Billboard;
            epr.sharedMaterial = additiveMat;

            // 3. Soft Smoke Plume Above Flame
            GameObject smokeGo = new GameObject("FireSmoke");
            smokeGo.transform.SetParent(fireGo.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0f, 0.48f * scale);
            ParticleSystem sps = smokeGo.AddComponent<ParticleSystem>();
            var smMain = sps.main;
            smMain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.5f);
            smMain.startSpeed = new ParticleSystem.MinMaxCurve(0.68f * scale, 1.22f * scale);
            smMain.startSize = new ParticleSystem.MinMaxCurve(0.36f * scale, 0.72f * scale);
            smMain.startColor = new Color(0.28f, 0.26f, 0.25f, 0.22f);
            smMain.maxParticles = 28;
            var smEmission = sps.emission;
            smEmission.rateOverTime = 8f;
            var smCol = sps.colorOverLifetime;
            smCol.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.36f, 0.32f, 0.30f), 0f), new GradientColorKey(new Color(0.22f, 0.22f, 0.24f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.26f, 0.25f), new GradientAlphaKey(0f, 1f) });
            smCol.color = sGrad;
            var smSize = sps.sizeOverLifetime;
            smSize.enabled = true;
            smSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 1.95f));
            ParticleSystemRenderer spr = smokeGo.GetComponent<ParticleSystemRenderer>();
            spr.renderMode = ParticleSystemRenderMode.Billboard;
            spr.sharedMaterial = softMat;
        }

        private static void CreateSurvivorHouse(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string houseName,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject house = new GameObject(houseName);
            house.transform.SetParent(env, false);
            house.transform.position = new Vector3(x, y, z);
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Foundation deck + porch steps
            CreateVisualBox(house.transform, "FloorDeck", new Vector3(0f, 0.15f, 0f), new Vector3(4.6f, 0.30f, 5.2f), palette.DeskWood);
            CreateVisualBox(house.transform, "PorchStep", new Vector3(0f, 0.08f, 2.85f), new Vector3(2.2f, 0.16f, 0.7f), palette.BoatWood);

            // Walls (open front doorway)
            CreateVisualBox(house.transform, "BackWall",  new Vector3(0f, 1.55f, -2.0f), new Vector3(4.4f, 2.6f, 0.22f), palette.HouseWall);
            CreateVisualBox(house.transform, "LeftWall",  new Vector3(-2.1f, 1.55f, -0.25f), new Vector3(0.22f, 2.6f, 3.6f), palette.HouseWall);
            CreateVisualBox(house.transform, "RightWall", new Vector3( 2.1f, 1.55f, -0.25f), new Vector3(0.22f, 2.6f, 3.6f), palette.HouseWall);
            CreateVisualBox(house.transform, "FrontWall_L", new Vector3(-1.45f, 1.55f, 1.45f), new Vector3(1.5f, 2.6f, 0.22f), palette.HouseWall);
            CreateVisualBox(house.transform, "FrontWall_R", new Vector3( 1.45f, 1.55f, 1.45f), new Vector3(1.5f, 2.6f, 0.22f), palette.HouseWall);
            CreateVisualBox(house.transform, "DoorHeader",  new Vector3(0f, 2.52f, 1.45f), new Vector3(1.4f, 0.65f, 0.22f), palette.HouseWall);

            // Porch pillars
            CreateVisualCylinder(house.transform, "PorchPost_L", new Vector3(-2.0f, 1.45f, 2.4f), new Vector3(0.14f, 1.25f, 0.14f), Quaternion.identity, palette.BoatWood);
            CreateVisualCylinder(house.transform, "PorchPost_R", new Vector3( 2.0f, 1.45f, 2.4f), new Vector3(0.14f, 1.25f, 0.14f), Quaternion.identity, palette.BoatWood);

            // Pitched Gable Roof
            GameObject roofL = CreateVisualBox(house.transform, "Roof_L", new Vector3(-1.25f, 3.35f, 0.2f), new Vector3(2.85f, 0.16f, 5.6f), palette.HouseRoof);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            GameObject roofR = CreateVisualBox(house.transform, "Roof_R", new Vector3( 1.25f, 3.35f, 0.2f), new Vector3(2.85f, 0.16f, 5.6f), palette.HouseRoof);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            // Interior lantern + Porch Fire Torch
            GameObject lantern = CreateVisualBox(house.transform, "InteriorLantern", new Vector3(0f, 2.55f, 0f), new Vector3(0.24f, 0.30f, 0.24f), UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_LanternGlow", new Color(1f, 0.78f, 0.35f)));
            Light il = lantern.AddComponent<Light>();
            il.type = LightType.Point;
            il.color = new Color(1f, 0.78f, 0.38f);
            il.range = 10f;
            il.intensity = 2.6f;

            CreateVisualCylinder(house.transform, "PorchTorchPost", new Vector3(1.65f, 0.9f, 2.55f), new Vector3(0.10f, 0.9f, 0.10f), Quaternion.identity, palette.BoatWood);
            AttachFireParticleVFX(house.transform, new Vector3(1.65f, 1.85f, 2.55f), 0.55f);

            // Solid wall colliders (walkable inside + porch!)
            AddChildBoxCollider(house.transform, "Col_Floor", new Vector3(0f, 0.15f, 0f), new Vector3(4.6f, 0.30f, 5.2f));
            AddChildBoxCollider(house.transform, "Col_PorchStep", new Vector3(0f, 0.08f, 2.85f), new Vector3(2.2f, 0.16f, 0.7f));
            AddChildBoxCollider(house.transform, "Col_Back",  new Vector3(0f, 1.55f, -2.0f), new Vector3(4.4f, 2.6f, 0.26f));
            AddChildBoxCollider(house.transform, "Col_Left",  new Vector3(-2.1f, 1.55f, -0.25f), new Vector3(0.26f, 2.6f, 3.6f));
            AddChildBoxCollider(house.transform, "Col_Right", new Vector3( 2.1f, 1.55f, -0.25f), new Vector3(0.26f, 2.6f, 3.6f));
            AddChildBoxCollider(house.transform, "Col_FrontL", new Vector3(-1.45f, 1.55f, 1.45f), new Vector3(1.5f, 2.6f, 0.26f));
            AddChildBoxCollider(house.transform, "Col_FrontR", new Vector3( 1.45f, 1.55f, 1.45f), new Vector3(1.5f, 2.6f, 0.26f));

            clearance.Reserve(house.transform.position, 4.2f, houseName);
        }

        private static void AddChildBoxCollider(Transform parent, string name, Vector3 localPos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static void CreateBuildableSignalBonfire(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject root = new GameObject("Buildable_SignalBonfire");
            root.transform.SetParent(env, false);
            root.transform.position = new Vector3(x, y, z);

            // Unbuilt marker rings
            GameObject ghost = new GameObject("GhostMarkers");
            ghost.transform.SetParent(root.transform, false);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                CreateVisualBox(ghost.transform, $"Stone_{i}", new Vector3(Mathf.Cos(ang) * 0.85f, 0.12f, Mathf.Sin(ang) * 0.85f), new Vector3(0.35f, 0.24f, 0.35f), palette.Cliff);
            }

            // Built roaring bonfire
            GameObject built = new GameObject("BuiltBonfire");
            built.transform.SetParent(root.transform, false);
            for (int i = 0; i < 6; i++)
            {
                CreateVisualCylinder(built.transform, $"PyreLog_{i}", new Vector3(0f, 0.55f, 0f), new Vector3(0.18f, 0.85f, 0.18f), Quaternion.Euler(28f, i * 60f, 0f), palette.DeskWood);
            }
            AttachFireParticleVFX(built.transform, new Vector3(0f, 0.65f, 0f), 2.1f);
            GameObject lightGo = new GameObject("BonfireLight");
            lightGo.transform.SetParent(built.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            Light bl = lightGo.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(1f, 0.55f, 0.18f);
            bl.range = 24f;
            bl.intensity = 6.5f;
            lightGo.AddComponent<LighthouseBeaconRotor>().ConfigureFlicker(bl, 6.5f, 1.2f);
            built.AddComponent<CampfireInteractable>().Configure(startLit: true, needsWood: false, null, bl);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(1.8f, 1.4f, 1.8f);

            root.AddComponent<BuildableStructure>().Configure(
                "Rescue Signal Bonfire", 2,
                "Signal Bonfire lit! Its flames are visible from offshore.",
                ghost, built, StructureCategory.SignalBonfire);

            clearance.Reserve(root.transform.position, 2.0f, "Buildable_SignalBonfire");
        }

        private static void CreateBuildableCovePier(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject root = new GameObject("Buildable_WoodenPier");
            root.transform.SetParent(env, false);
            root.transform.position = new Vector3(x, y, z);

            GameObject ghost = new GameObject("PierGhost");
            ghost.transform.SetParent(root.transform, false);
            CreateVisualBox(ghost.transform, "PierPost_A", new Vector3(0f, 0.45f, -0.6f), new Vector3(0.22f, 0.9f, 0.22f), palette.DeskWood);
            CreateVisualBox(ghost.transform, "PierPost_B", new Vector3(0f, 0.45f,  0.6f), new Vector3(0.22f, 0.9f, 0.22f), palette.DeskWood);

            GameObject built = new GameObject("BuiltPier");
            built.transform.SetParent(root.transform, false);
            for (int i = 0; i < 6; i++)
            {
                GameObject deck = CreateVisualBox(built.transform, $"PierSection_{i}", new Vector3(i * 1.4f + 0.7f, 0.12f, 0f), new Vector3(1.32f, 0.14f, 2.2f), palette.BoatWood);
                deck.AddComponent<BoxCollider>();
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(1.5f, 1.0f, 1.8f);

            root.AddComponent<BuildableStructure>().Configure(
                "Wooden Cove Pier", 2,
                "Wooden Pier built! You can walk out over the cove.",
                ghost, built, StructureCategory.WoodenPier);

            clearance.Reserve(root.transform.position, 2.0f, "Buildable_WoodenPier");
        }

        private static void SpawnSkyClouds(Transform env, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject cloudsRoot = new GameObject("SkyClouds");
            cloudsRoot.transform.SetParent(env, false);

            for (int i = 0; i < 8; i++)
            {
                float cx = ((i * 53) % 360) - 180f;
                float cz = ((i * 89) % 320) - 160f;
                float cy = 38f + (i % 5) * 4.5f;

                Mesh cloudMesh = ProceduralIslandMeshes.GetOrCreateCloudMesh(i % 3);
                GameObject cloud = new GameObject($"SkyCloud_{i + 1}");
                cloud.transform.SetParent(cloudsRoot.transform, false);
                cloud.transform.position = new Vector3(cx, cy, cz);
                cloud.transform.rotation = Quaternion.Euler(0f, i * 28f, 0f);
                float s = 3.2f + (i % 4) * 1.1f;
                cloud.transform.localScale = new Vector3(s * 1.25f, s * 0.85f, s);

                cloud.AddComponent<MeshFilter>().sharedMesh = cloudMesh;
                MeshRenderer mr = cloud.AddComponent<MeshRenderer>();
                mr.sharedMaterial = palette.CloudWhite;
                mr.shadowCastingMode = ShadowCastingMode.Off;

                cloud.AddComponent<CloudDrifter>().Configure(1.2f + (i % 3) * 0.55f, 230f);
            }
        }

        private static void SpawnBirdFlocks(Transform env, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject birdsRoot = new GameObject("SkyBirds");
            birdsRoot.transform.SetParent(env, false);

            Vector3[] flockCenters =
            {
                new Vector3(-28f, 20f, 4f),
                new Vector3(34f, 24f, 16f)
            };

            Mesh birdBodyMesh = ProceduralIslandMeshes.GetOrCreateBirdBodyMesh();
            Mesh wingLeftMesh = ProceduralIslandMeshes.GetOrCreateBirdWingMesh(false);
            Mesh wingRightMesh = ProceduralIslandMeshes.GetOrCreateBirdWingMesh(true);

            int birdIdx = 0;
            for (int f = 0; f < flockCenters.Length; f++)
            {
                for (int b = 0; b < 3; b++)
                {
                    birdIdx++;
                    GameObject bird = new GameObject($"IslandBird_{birdIdx}");
                    bird.transform.SetParent(birdsRoot.transform, false);

                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(bird.transform, false);
                    body.AddComponent<MeshFilter>().sharedMesh = birdBodyMesh;
                    MeshRenderer br = body.AddComponent<MeshRenderer>();
                    br.sharedMaterial = palette.BirdWhite;
                    br.shadowCastingMode = ShadowCastingMode.Off;

                    GameObject lWingPivot = new GameObject("LeftWing");
                    lWingPivot.transform.SetParent(bird.transform, false);
                    lWingPivot.AddComponent<MeshFilter>().sharedMesh = wingLeftMesh;
                    MeshRenderer lr = lWingPivot.AddComponent<MeshRenderer>();
                    lr.sharedMaterial = palette.BirdWhite;
                    lr.shadowCastingMode = ShadowCastingMode.Off;

                    GameObject rWingPivot = new GameObject("RightWing");
                    rWingPivot.transform.SetParent(bird.transform, false);
                    rWingPivot.AddComponent<MeshFilter>().sharedMesh = wingRightMesh;
                    MeshRenderer rr = rWingPivot.AddComponent<MeshRenderer>();
                    rr.sharedMaterial = palette.BirdWhite;
                    rr.shadowCastingMode = ShadowCastingMode.Off;

                    bird.transform.localScale = Vector3.one * (1.25f + (b % 2) * 0.25f);

                    bird.AddComponent<BirdFlockAgent>().Configure(
                        flockCenters[f],
                        radius: 16f + b * 2.8f,
                        height: flockCenters[f].y + (b % 3) * 2.2f,
                        speed: 0.28f + (b % 2) * 0.08f,
                        phase: b * 1.25f + f * 0.8f,
                        lWingPivot.transform,
                        rWingPivot.transform);
                }
            }
        }

        private static void CreateRescueFlagpole(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject flag = new GameObject("RescueFlag");
            flag.transform.SetParent(env, false);
            flag.transform.position = new Vector3(x, y, z);

            CreateVisualCylinder(flag.transform, "FlagPole", new Vector3(0f, 1.9f, 0f), new Vector3(0.09f, 1.9f, 0.09f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualBox(flag.transform, "FlagBanner", new Vector3(0.55f, 3.35f, 0f), new Vector3(1.05f, 0.62f, 0.04f), palette.Flag);
            CapsuleCollider flagCol = flag.AddComponent<CapsuleCollider>();
            flagCol.center = new Vector3(0f, 1.8f, 0f);
            flagCol.radius = 0.22f;
            flagCol.height = 3.6f;
            clearance.Reserve(flag.transform.position, 1.2f, "RescueFlag");
        }

        private static void CreateStoryJournals(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            (string title, float x, float z, string text)[] notes =
            {
                ("Discovery 1: Abandoned Research Station", -27.2f, 7.6f,
                    "LORE LOG #1: Classified outpost PROJECT LAST SIGNAL built this remote island chain away from shipping lanes to test ultra-long-range signal beams powered by subterranean energy veins."),
                ("Discovery 2: Iron Core Mining Operation", -35.8f, -11.4f,
                    "LORE LOG #2: Miners at Iron Ridge struck luminous 'Iron Core Deposits' beneath the quarry. Smelted Iron Core ingots amplified military transmitters — and forged the only rounds capable of piercing subterranean hide."),
                ("Discovery 3: Failed Underground Experiment", 13.8f, -6.5f,
                    "LORE LOG #3: Resonance test 09 overloaded the mountain conduit! Research staff fled or succumbed to the anomaly's radiation — turning trapped garrison crews into the Quarantine Infected."),
                ("Discovery 4: The Sealed Ancient Dragon", 18.2f, -13.0f,
                    "LORE LOG #4: When tunnel crews breached the lower cavern, AN ANCIENT DRAGON bound to the island's mineral heart awakened! Steel swords shatter harmlessly against its scales — forge the Iron Ridge Dragon Slayer Gun first!"),
                ("Discovery 5: Final Lighthouse Signal Core", 31.5f, 18.5f,
                    "LORE LOG #5: Before sealing the Decrepit Dungeon beneath Dragon's Rest Island, the commander locked our final ANCIENT SIGNAL CORE inside the vault. Pair it with the Fuse, Power Cell, Cable Connector & Radio Module at the Lighthouse Overlook!")
            };

            Material noteMat = UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_JournalGlow", new Color(0.95f, 0.88f, 0.55f));
            for (int i = 0; i < notes.Length; i++)
            {
                float nx = notes[i].x;
                float nz = notes[i].z;
                float ny = SpatialPlacementUtility.SampleSurfaceY(terrain, nx, nz);

                GameObject pedestal = new GameObject($"SurvivorJournal_{i + 1}");
                pedestal.transform.SetParent(env, false);
                pedestal.transform.position = new Vector3(nx, ny, nz);

                CreateVisualBox(pedestal.transform, "JournalPost", new Vector3(0f, 0.45f, 0f), new Vector3(0.32f, 0.90f, 0.32f), palette.DeskWood);
                GameObject book = CreateVisualBox(pedestal.transform, "JournalBook", new Vector3(0f, 0.96f, 0f), new Vector3(0.42f, 0.08f, 0.32f), noteMat);
                book.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);

                Light gl = book.AddComponent<Light>();
                gl.type = LightType.Point;
                gl.color = new Color(1f, 0.92f, 0.62f);
                gl.range = 4.5f;
                gl.intensity = 1.4f;

                BoxCollider col = pedestal.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.55f, 0f);
                col.size = new Vector3(0.75f, 1.1f, 0.75f);

                pedestal.AddComponent<SurvivorNoteInteractable>().Configure(notes[i].title, notes[i].text, notes.Length);
                clearance.Reserve(pedestal.transform.position, 1.0f, pedestal.name);
            }
        }

        private static void CreateInteractiveBrazier(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject brazier = new GameObject(name);
            brazier.transform.SetParent(env, false);
            brazier.transform.position = new Vector3(x, y, z);

            CreateVisualCylinder(brazier.transform, "StoneRing", new Vector3(0f, 0.14f, 0f), new Vector3(0.95f, 0.14f, 0.95f), Quaternion.identity, palette.Cliff);
            for (int i = 0; i < 3; i++)
            {
                CreateVisualCylinder(brazier.transform, $"UnlitLog_{i}", new Vector3(0f, 0.24f, 0f), new Vector3(0.14f, 0.42f, 0.14f), Quaternion.Euler(72f, i * 60f, 0f), palette.DeskWood);
            }

            GameObject fxRoot = new GameObject("CampfireEffects");
            fxRoot.transform.SetParent(brazier.transform, false);
            AttachFireParticleVFX(fxRoot.transform, new Vector3(0f, 0.28f, 0f), 1.15f);

            Light fl = fxRoot.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.58f, 0.20f);
            fl.range = 14f;
            fl.intensity = 3.8f;

            BoxCollider col = brazier.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.4f, 0f);
            col.size = new Vector3(1.1f, 0.8f, 1.1f);

            brazier.AddComponent<CampfireInteractable>().Configure(startLit: false, needsWood: true, fxRoot, fl);
            clearance.Reserve(brazier.transform.position, 1.3f, name);
        }

        private static void PlaceBuildableBarricade(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject root = new GameObject("Buildable_DefensiveBarricade");
            root.transform.SetParent(env, false);
            root.transform.position = new Vector3(x, y, z);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject ghost = new GameObject("BarricadeGhost");
            ghost.transform.SetParent(root.transform, false);
            CreateVisualBox(ghost.transform, "Stake_L", new Vector3(-1.3f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 0.16f), palette.DeskWood);
            CreateVisualBox(ghost.transform, "Stake_R", new Vector3(1.3f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 0.16f), palette.DeskWood);

            GameObject built = new GameObject("BuiltBarricade");
            built.transform.SetParent(root.transform, false);
            for (int i = -1; i <= 1; i++)
            {
                GameObject plank = CreateVisualBox(built.transform, $"BarricadeLog_{i + 1}",
                    new Vector3(0f, 0.36f + (i + 1) * 0.34f, 0f), new Vector3(3.1f, 0.24f, 0.26f), palette.BridgeWood);
                plank.AddComponent<BoxCollider>();
            }
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject stake = CreateVisualBox(built.transform, $"Brace_{s}", new Vector3(s * 1.25f, 0.65f, -0.25f),
                    new Vector3(0.18f, 1.3f, 0.18f), palette.DeskWood);
                stake.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                stake.AddComponent<BoxCollider>();
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.6f, 0f);
            col.size = new Vector3(2.8f, 1.2f, 0.8f);

            root.AddComponent<BuildableStructure>().Configure(
                "Defensive Barricade", 2,
                "Defensive Barricade constructed! Infected movement blocked.",
                ghost, built, StructureCategory.DefensiveBarricade);

            clearance.Reserve(root.transform.position, 2.2f, "Buildable_DefensiveBarricade");
        }

        private static void PlaceBuildableWatchtower(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            float x,
            float z,
            float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject root = new GameObject("Buildable_Watchtower");
            root.transform.SetParent(env, false);
            root.transform.position = new Vector3(x, y, z);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject ghost = new GameObject("WatchtowerGhost");
            ghost.transform.SetParent(root.transform, false);
            CreateVisualBox(ghost.transform, "Post_FL", new Vector3(-1.1f, 0.55f, 1.1f), new Vector3(0.2f, 1.1f, 0.2f), palette.DeskWood);
            CreateVisualBox(ghost.transform, "Post_FR", new Vector3(1.1f, 0.55f, 1.1f), new Vector3(0.2f, 1.1f, 0.2f), palette.DeskWood);
            CreateVisualBox(ghost.transform, "Post_BL", new Vector3(-1.1f, 0.55f, -1.1f), new Vector3(0.2f, 1.1f, 0.2f), palette.DeskWood);
            CreateVisualBox(ghost.transform, "Post_BR", new Vector3(1.1f, 0.55f, -1.1f), new Vector3(0.2f, 1.1f, 0.2f), palette.DeskWood);

            GameObject built = new GameObject("BuiltWatchtower");
            built.transform.SetParent(root.transform, false);
            Vector3[] legs =
            {
                new Vector3(-1.1f, 1.3f, 1.1f), new Vector3(1.1f, 1.3f, 1.1f),
                new Vector3(-1.1f, 1.3f, -1.1f), new Vector3(1.1f, 1.3f, -1.1f)
            };
            for (int i = 0; i < legs.Length; i++)
            {
                GameObject leg = CreateVisualBox(built.transform, $"TowerLeg_{i}", legs[i], new Vector3(0.24f, 2.6f, 0.24f), palette.DeskWood);
                leg.AddComponent<BoxCollider>();
            }

            GameObject deck = CreateVisualBox(built.transform, "TowerDeck", new Vector3(0f, 2.62f, 0f), new Vector3(2.8f, 0.18f, 2.8f), palette.BridgeWood);
            deck.AddComponent<BoxCollider>();

            // Walkable access ramp
            GameObject ramp = CreateVisualBox(built.transform, "TowerRamp", new Vector3(0f, 1.32f, -2.55f), new Vector3(1.55f, 0.16f, 3.7f), palette.BridgeWood);
            ramp.transform.localRotation = Quaternion.Euler(-41f, 0f, 0f);
            ramp.AddComponent<BoxCollider>();

            // Safety railing & warning lantern
            CreateVisualBox(built.transform, "Rail_Front", new Vector3(0f, 3.25f, 1.32f), new Vector3(2.8f, 0.12f, 0.12f), palette.DeskWood);
            GameObject torchLamp = CreateVisualBox(built.transform, "TowerLantern", new Vector3(1.1f, 3.45f, 1.1f), new Vector3(0.24f, 0.28f, 0.24f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_TowerLantern", new Color(1f, 0.78f, 0.28f)));
            Light tl = torchLamp.AddComponent<Light>();
            tl.type = LightType.Point;
            tl.color = new Color(1f, 0.78f, 0.35f);
            tl.range = 16f;
            tl.intensity = 3.2f;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(2.2f, 1.4f, 2.2f);

            root.AddComponent<BuildableStructure>().Configure(
                "Lookout Watchtower", 3,
                "Watchtower Platform built! Climb the ramp for high ground over the Quarantine Zone.",
                ghost, built, StructureCategory.WatchtowerPlatform);

            clearance.Reserve(root.transform.position, 2.8f, "Buildable_Watchtower");
        }

        private static void PlaceChapterTrigger(
            Transform env,
            Terrain terrain,
            string triggerName,
            float x,
            float z,
            Vector3 boxSize,
            StoryChapter chapter,
            string objectiveText,
            string bannerText = "")
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject go = new GameObject(triggerName);
            go.transform.SetParent(env, false);
            go.transform.position = new Vector3(x, y + boxSize.y * 0.35f, z);

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = boxSize;

            go.AddComponent<StoryZoneTrigger>().Configure(chapter, objectiveText, bannerText, once: true);
        }

        private static void CreateBoatAndDocks(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            // One natural lagoon dock on the west channel shore + one boat floating in open water.
            if (!TryFindLagoonDockSite(terrain, clearance, out Vector3 shorePos, out float yawTowardWater, out Vector3 boatPos))
            {
                shorePos = new Vector3(-8.6f, Mathf.Max(0.12f, SpatialPlacementUtility.SampleSurfaceY(terrain, -8.6f, -10.2f)), -10.2f);
                yawTowardWater = 90f; // face +X into lagoon
                boatPos = new Vector3(-4.8f, SpatialPlacementUtility.WaterLevelY - 0.04f, -10.2f);
            }

            Material dockMat = palette.DockPlank != null ? palette.DockPlank : palette.BoatWood;
            GameObject dock = BuildNaturalLagoonDock(env, clearance, dockMat, shorePos, yawTowardWater);

            float waterY = SpatialPlacementUtility.WaterLevelY - 0.04f;
            // Park boat at the OUTER dock end so player can walk the planks and press [E]
            Vector3 dockEnd = dock.transform.TransformPoint(new Vector3(0f, 0f, 5.6f));
            boatPos = dockEnd + dock.transform.forward * 2.2f;
            boatPos.y = waterY;

            float terrainAtBoat = SpatialPlacementUtility.EvaluateIslandWorldHeight(boatPos.x, boatPos.z);
            int safety = 0;
            while (terrainAtBoat > -0.35f && safety < 8)
            {
                boatPos += dock.transform.forward * 0.6f;
                boatPos.y = waterY;
                terrainAtBoat = SpatialPlacementUtility.EvaluateIslandWorldHeight(boatPos.x, boatPos.z);
                safety++;
            }

            // Face forward out into the open lagoon toward the East Island so W drives straight across water
            float boatYaw = yawTowardWater;
            CreateRideableBoat(
                env, clearance, palette, "Survivor_Skiff", PolyWoodBoatFbx,
                boatPos.x, boatPos.z, boatYaw, waterY, 1.35f,
                seatLocal: new Vector3(0f, 0.85f, -0.2f));
        }

        private static bool TryFindLagoonDockSite(
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            out Vector3 shorePos,
            out float yawTowardWater,
            out Vector3 boatPos)
        {
            shorePos = Vector3.zero;
            boatPos = Vector3.zero;
            yawTowardWater = 90f;

            // Prefer south-west lagoon bank (away from bridge + buildable pier)
            float bestScore = float.MinValue;
            bool found = false;

            for (float z = -14f; z <= -6f; z += 0.5f)
            {
                for (float x = -10.5f; x <= -7.2f; x += 0.4f)
                {
                    float h = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
                    if (h < 0.08f || h > 0.55f) continue;
                    if (clearance.HasOverlap(x, z, 3.2f, out _)) continue;

                    // Water should open toward +X (central channel)
                    float waterH = SpatialPlacementUtility.EvaluateIslandWorldHeight(x + 4.2f, z);
                    if (waterH > -0.45f) continue;

                    float score = (0.35f - Mathf.Abs(h - 0.22f)) * 10f - Mathf.Abs(z + 10f) * 0.15f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        found = true;
                        shorePos = new Vector3(x, Mathf.Max(h, SpatialPlacementUtility.WaterLevelY + 0.1f), z);
                        yawTowardWater = 90f;
                        boatPos = new Vector3(x + 4.6f, SpatialPlacementUtility.WaterLevelY - 0.04f, z);
                    }
                }
            }

            return found;
        }

        private static GameObject BuildNaturalLagoonDock(
            Transform env,
            SpatialPlacementUtility.ClearanceTracker clearance,
            Material dockMat,
            Vector3 shorePos,
            float yawTowardWater)
        {
            GameObject dock = new GameObject("Dock_Lagoon");
            dock.transform.SetParent(env, false);
            dock.transform.position = shorePos;
            dock.transform.rotation = Quaternion.Euler(0f, yawTowardWater, 0f);

            const int planks = 5;
            for (int i = 0; i < planks; i++)
            {
                float z = 0.55f + i * 1.15f;
                GameObject plank = CreateVisualBox(
                    dock.transform, $"DockPlank_{i}",
                    new Vector3(0f, 0.07f, z),
                    new Vector3(2.05f, 0.12f, 1.05f),
                    dockMat);
                plank.AddComponent<BoxCollider>();

                CreateVisualCylinder(
                    dock.transform, $"Pile_L_{i}",
                    new Vector3(-0.85f, -0.45f, z),
                    new Vector3(0.14f, 0.85f, 0.14f),
                    Quaternion.identity, dockMat);
                CreateVisualCylinder(
                    dock.transform, $"Pile_R_{i}",
                    new Vector3(0.85f, -0.45f, z),
                    new Vector3(0.14f, 0.85f, 0.14f),
                    Quaternion.identity, dockMat);
            }

            // End bumper + rope cleat for readability
            CreateVisualBox(dock.transform, "DockBumper", new Vector3(0f, 0.18f, planks * 1.15f + 0.2f), new Vector3(2.1f, 0.2f, 0.18f), dockMat);
            CreateVisualBox(dock.transform, "Cleat", new Vector3(-0.55f, 0.2f, 1.1f), new Vector3(0.28f, 0.1f, 0.16f), dockMat);

            GameObject lantern = CreateVisualBox(
                dock.transform, "DockLantern",
                new Vector3(0.8f, 1.05f, 0.7f),
                new Vector3(0.16f, 0.2f, 0.16f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_LanternGlow", new Color(1f, 0.78f, 0.35f)));
            Light dl = lantern.AddComponent<Light>();
            dl.type = LightType.Point;
            dl.color = new Color(1f, 0.82f, 0.42f);
            dl.range = 7f;
            dl.intensity = 1.4f;
            lantern.AddComponent<LighthouseBeaconRotor>().ConfigureFlicker(dl, 4.2f, 0.7f);

            clearance.Reserve(dock.transform.position, 3.4f, "Dock_Lagoon");
            clearance.Reserve(dock.transform.TransformPoint(new Vector3(0f, 0f, 3.5f)), 2.4f, "Dock_Lagoon_End");
            return dock;
        }

        private static void CreateRideableBoat(
            Transform env,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            string boatFbx,
            float x,
            float z,
            float yaw,
            float waterY,
            float targetHeight,
            Vector3 seatLocal)
        {
            GameObject boat = new GameObject(name);
            boat.transform.SetParent(env, false);
            boat.transform.position = new Vector3(x, waterY, z);
            boat.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(boatFbx);
            if (source != null)
            {
                GameObject visual = Object.Instantiate(source);
                visual.name = "BoatVisual";
                visual.transform.SetParent(boat.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;

                Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null) Object.DestroyImmediate(cols[i]);
                }

                // Convert pack materials to URP (keep PolyPack albedo) — do not wipe with flat wood
                UrpMaterialConverter.EnsureUrpMaterials(visual, null);
                if (palette.PolyBoat != null)
                {
                    // If conversion left blank/pink slots, paint with textured PolyBoat
                    Renderer[] rs = visual.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < rs.Length; i++)
                    {
                        if (rs[i] == null) continue;
                        Material[] mats = rs[i].sharedMaterials;
                        bool need = mats == null || mats.Length == 0;
                        if (!need)
                        {
                            for (int m = 0; m < mats.Length; m++)
                            {
                                if (mats[m] == null || mats[m].shader == null || !mats[m].shader.name.Contains("Universal"))
                                {
                                    need = true;
                                    break;
                                }
                            }
                        }
                        if (need) rs[i].sharedMaterial = palette.PolyBoat;
                    }
                }

                Bounds b = SpatialPlacementUtility.MeasureRendererBounds(visual);
                float h = Mathf.Max(0.05f, b.size.y);
                float scale = targetHeight / h;
                visual.transform.localScale = Vector3.one * scale;

                // Rotate BoatVisual so its actual pointed bow aligns with Boat transform.forward (+Z)
                Vector3 localBow = DetectBoatLocalBowDirection(visual, boatFbx);
                visual.transform.localRotation = Quaternion.FromToRotation(localBow, Vector3.forward);

                b = SpatialPlacementUtility.MeasureRendererBounds(visual);
                visual.transform.position += new Vector3(
                    boat.transform.position.x - b.center.x,
                    (waterY + 0.02f) - b.min.y,
                    boat.transform.position.z - b.center.z);
            }
            else
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing boat FBX {boatFbx}, using procedural hull.");
                Transform visualRoot = new GameObject("BoatVisual").transform;
                visualRoot.SetParent(boat.transform, false);
                CreateVisualBox(visualRoot, "Hull", new Vector3(0f, 0.18f, 0f), new Vector3(1.55f, 0.28f, 3.6f), palette.PolyBoat != null ? palette.PolyBoat : palette.BoatWood);
            }

            GameObject seat = new GameObject("SeatPoint");
            seat.transform.SetParent(boat.transform, false);
            seat.transform.localPosition = seatLocal;

            GameObject exit = new GameObject("ExitPoint");
            exit.transform.SetParent(boat.transform, false);
            exit.transform.localPosition = new Vector3(-1.7f, 0.35f, -0.6f);

            BoxCollider col = boat.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(1.85f, 1.2f, 4.1f);

            IslandBoatController controller = boat.AddComponent<IslandBoatController>();
            controller.Configure(seat.transform, exit.transform, waterY);

            // Mount Boats-PolyPack Fishing_Rod on the skiff so gear is visible & usable with [F]
            const string rodFbx = "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/Fishing_Rod.fbx";
            GameObject rodSrc = AssetDatabase.LoadAssetAtPath<GameObject>(rodFbx);
            if (rodSrc != null)
            {
                GameObject rod = Object.Instantiate(rodSrc);
                rod.name = "BoatMounted_FishingRod";
                rod.transform.SetParent(boat.transform, false);
                rod.transform.localPosition = new Vector3(0.55f, 0.55f, 0.85f);
                rod.transform.localRotation = Quaternion.Euler(12f, 0f, 18f);
                Collider[] rodCols = rod.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < rodCols.Length; i++)
                {
                    if (rodCols[i] != null) Object.DestroyImmediate(rodCols[i]);
                }

                UrpMaterialConverter.EnsureUrpMaterials(rod, palette.BoatWood);
                Bounds rb = SpatialPlacementUtility.MeasureRendererBounds(rod);
                float longest = Mathf.Max(rb.size.x, Mathf.Max(rb.size.y, rb.size.z));
                if (longest > 0.01f)
                {
                    rod.transform.localScale = Vector3.one * (1.35f / longest);
                }
            }

            clearance.Reserve(boat.transform.position, 2.8f, name);
        }

        private static Vector3 DetectBoatLocalBowDirection(GameObject visual, string boatFbx)
        {
            if (visual == null) return Vector3.forward;

            var pts = new List<Vector3>();
            MeshFilter[] filters = visual.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                MeshFilter mf = filters[f];
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                try
                {
                    Vector3[] verts = mf.sharedMesh.vertices;
                    if (verts == null || verts.Length == 0) continue;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        pts.Add(visual.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[v])));
                    }
                }
                catch
                {
                    // Fall back to asset extents if mesh data isn't accessible
                }
            }

            if (pts.Count > 12)
            {
                float minX = float.MaxValue, maxX = float.MinValue;
                float minZ = float.MaxValue, maxZ = float.MinValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    if (pts[i].x < minX) minX = pts[i].x;
                    if (pts[i].x > maxX) maxX = pts[i].x;
                    if (pts[i].z < minZ) minZ = pts[i].z;
                    if (pts[i].z > maxZ) maxZ = pts[i].z;
                }

                float spanX = maxX - minX;
                float spanZ = maxZ - minZ;
                if (spanX >= spanZ)
                {
                    float margin = spanX * 0.14f;
                    float posSpread = MeasureSpanAlong(pts, loX: maxX - margin, hiX: maxX + 0.01f, checkZ: true);
                    float negSpread = MeasureSpanAlong(pts, loX: minX - 0.01f, hiX: minX + margin, checkZ: true);
                    return posSpread <= negSpread ? Vector3.right : Vector3.left;
                }
                else
                {
                    float margin = spanZ * 0.14f;
                    float posSpread = MeasureSpanAlongZ(pts, loZ: maxZ - margin, hiZ: maxZ + 0.01f);
                    float negSpread = MeasureSpanAlongZ(pts, loZ: minZ - 0.01f, hiZ: minZ + margin);
                    return posSpread <= negSpread ? Vector3.forward : Vector3.back;
                }
            }

            // Fallback verified for Alstra PolyWoodBoat / BoatsPolyPack (long axis X, bow at Unity -X)
            return boatFbx != null && boatFbx.Contains("BoatsPolyPack") ? Vector3.left : Vector3.forward;
        }

        private static float MeasureSpanAlong(List<Vector3> pts, float loX, float hiX, bool checkZ)
        {
            float mn = float.MaxValue, mx = float.MinValue;
            int cnt = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                if (pts[i].x >= loX && pts[i].x <= hiX)
                {
                    float val = checkZ ? pts[i].z : pts[i].x;
                    if (val < mn) mn = val;
                    if (val > mx) mx = val;
                    cnt++;
                }
            }

            return cnt > 0 ? (mx - mn) : float.MaxValue;
        }

        private static float MeasureSpanAlongZ(List<Vector3> pts, float loZ, float hiZ)
        {
            float mn = float.MaxValue, mx = float.MinValue;
            int cnt = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                if (pts[i].z >= loZ && pts[i].z <= hiZ)
                {
                    if (pts[i].x < mn) mn = pts[i].x;
                    if (pts[i].x > mx) mx = pts[i].x;
                    cnt++;
                }
            }

            return cnt > 0 ? (mx - mn) : float.MaxValue;
        }

        private static void PlaceIslandPackDecor(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject root = new GameObject("IslandPackDecor");
            root.transform.SetParent(env, false);

            // Sparse beach props only — keep clear of dock / boat / trees
            Material chestMat = palette.DeskWood;
            PlaceOptionalGrounded(root.transform, terrain, clearance, IslandChestFbx, "Island_Chest_Camp", -28.4f, -6.8f, 25f, 0.55f, chestMat, 1.1f);
            PlaceOptionalGrounded(root.transform, terrain, clearance, IslandCoconutFbx, "Coconut_A", -27.2f, -5.6f, 10f, 0.25f, palette.BoatWood, 0.45f);
            PlaceOptionalGrounded(root.transform, terrain, clearance, IslandCoconutFbx, "Coconut_B", -25.8f, -7.1f, 70f, 0.25f, palette.BoatWood, 0.45f);
            PlaceOptionalGrounded(root.transform, terrain, clearance, IslandBranchFbx, "Driftwood_Branch", -31.2f, -1.5f, 120f, 0.35f, palette.DeskWood, 0.8f);

            // Trees far inland only
            PlaceOptionalPrefab(root.transform, terrain, clearance, IslandTreeAPrefab, "IslandTree_A1", -36.5f, -12.5f, 25f, 1.05f);
            PlaceOptionalPrefab(root.transform, terrain, clearance, IslandTreeBPrefab, "IslandTree_B2", 30.5f, 15.8f, -100f, 1.15f);
        }

        private static void PlaceOptionalGrounded(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            string assetPath,
            string name,
            float x,
            float z,
            float yaw,
            float height,
            Material fallback,
            float reserve)
        {
            if (clearance.HasOverlap(x, z, reserve, out _)) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) == null) return;
            GameObject go = SpatialPlacementUtility.PlaceGroundedModel(
                assetPath, parent, name, terrain, x, z, yaw,
                targetHeight: height, sinkOffset: 0.01f, fallbackMat: fallback);
            if (go != null) clearance.Reserve(go.transform.position, reserve, name);
        }

        private static void PlaceOptionalPrefab(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            string prefabPath,
            string name,
            float x,
            float z,
            float yaw,
            float scaleMul)
        {
            if (clearance.HasOverlap(x, z, 1.8f, out _)) return;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            if (y < 0.8f) return; // never plant trees on beach/dock shore
            GameObject go = Object.Instantiate(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale *= scaleMul;
            UrpMaterialConverter.EnsureUrpMaterials(go, null);
            clearance.Reserve(go.transform.position, 1.8f, name);
        }

        private static void SpawnSeaFishSchools(
            Transform env,
            Terrain terrain,
            UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject root = new GameObject("SeaLife_FishSchools");
            root.transform.SetParent(env, false);

            // Lagoon bridge water + Fisherman's Shoal dock fish schools
            Vector3[] centers =
            {
                new Vector3(0f, -0.35f, -4.5f),
                new Vector3(0.5f, -0.32f, 5.5f),
                new Vector3(-8.0f, -0.35f, 82.5f)
            };

            for (int s = 0; s < centers.Length; s++)
            {
                float seabed = SpatialPlacementUtility.EvaluateIslandWorldHeight(centers[s].x, centers[s].z);
                if (seabed > -0.8f)
                {
                    centers[s] = new Vector3(0f, -0.35f, s == 0 ? -3f : 3f);
                }

                GameObject school = new GameObject($"FishSchool_{s + 1}");
                school.transform.SetParent(root.transform, false);
                school.transform.position = centers[s];

                int count = 6;
                var fishTf = new System.Collections.Generic.List<Transform>(count);
                for (int i = 0; i < count; i++)
                {
                    Transform fish = SpawnOneFish(school.transform, centers[s], i, palette);
                    if (fish != null) fishTf.Add(fish);
                }

                SeaFishSchool ai = school.AddComponent<SeaFishSchool>();
                ai.Configure(fishTf.ToArray(), centers[s], radius: 4.2f, speed: 1.55f + s * 0.25f);
            }

            _ = terrain;
        }

        private static Transform SpawnOneFish(Transform parent, Vector3 center, int index, UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject fishGo = null;
            Material bodyMat = (index % 3) switch
            {
                0 => palette.FishBodyA,
                1 => palette.FishBodyB,
                _ => palette.FishBodyC
            };

            string[] prefabPaths =
            {
                "Assets/Art/Environment/LowPolyFish/Floreswa/Prefabs/fish01.prefab",
                "Assets/Art/Environment/LowPolyFish/Floreswa/Prefabs/fish02.prefab",
                "Assets/Art/Environment/LowPolyFish/Floreswa/Prefabs/fish03.prefab"
            };

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[index % prefabPaths.Length]);
            if (prefab != null)
            {
                fishGo = Object.Instantiate(prefab);
                fishGo.name = $"LP_Fish_{index + 1}";
            }
            else
            {
                string lowPath = LowPolyFishFbx[index % LowPolyFishFbx.Length];
                GameObject lowSrc = AssetDatabase.LoadAssetAtPath<GameObject>(lowPath);
                if (lowSrc != null)
                {
                    fishGo = Object.Instantiate(lowSrc);
                    fishGo.name = $"LP_Fish_{index + 1}";
                }
            }

            if (fishGo == null)
            {
                fishGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                fishGo.name = $"FishProxy_{index + 1}";
                Object.DestroyImmediate(fishGo.GetComponent<Collider>());
                fishGo.transform.localScale = new Vector3(0.22f, 0.14f, 0.55f);
            }

            // Opaque bright fish body — never water material (invisible underwater)
            UrpMaterialConverter.EnsureUrpMaterials(fishGo, bodyMat);
            Renderer[] rs = fishGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                rs[i].sharedMaterial = bodyMat;
                rs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rs[i].receiveShadows = false;
            }

            Bounds b = SpatialPlacementUtility.MeasureRendererBounds(fishGo);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float targetLen = Random.Range(0.85f, 1.25f);
            if (longest > 0.001f)
            {
                fishGo.transform.localScale = fishGo.transform.localScale * (targetLen / longest);
            }

            fishGo.transform.SetParent(parent, false);
            Vector2 xz = Random.insideUnitCircle * 2.4f;
            fishGo.transform.position = center + new Vector3(xz.x, Random.Range(-0.12f, 0.12f), xz.y);
            fishGo.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            return fishGo.transform;
        }

        private static void PlaceVisibleSurvivalMedkit(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            float x = -28.8f;
            float z = -3.4f;
            if (clearance.HasOverlap(x, z, 0.9f, out _))
            {
                x = -27.5f;
                z = -1.8f;
            }

            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject kit = new GameObject("SurvivalMedkit_Camp");
            kit.transform.SetParent(env, false);
            kit.transform.position = new Vector3(x, y + 0.35f, z);

            GameObject box = CreateVisualBox(kit.transform, "MedkitCase", Vector3.zero, new Vector3(0.55f, 0.28f, 0.4f), palette.MedkitBright);
            Material whiteCrossMat = (palette.LighthouseSlots != null && palette.LighthouseSlots.Length > 1 && palette.LighthouseSlots[1] != null)
                ? palette.LighthouseSlots[1]
                : palette.DeskWood;
            CreateVisualBox(kit.transform, "MedkitCross", new Vector3(0f, 0.16f, 0.0f), new Vector3(0.24f, 0.04f, 0.07f), whiteCrossMat);
            CreateVisualBox(kit.transform, "MedkitCrossV", new Vector3(0f, 0.16f, 0.0f), new Vector3(0.07f, 0.04f, 0.24f), whiteCrossMat);
            _ = box;

            Light glow = kit.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.35f, 0.35f);
            glow.range = 4.5f;
            glow.intensity = 1.3f;

            SphereCollider col = kit.AddComponent<SphereCollider>();
            col.isTrigger = false;
            col.radius = 0.55f;

            CollectibleItem item = kit.AddComponent<CollectibleItem>();
            item.Configure(ItemId.Medkit);
            clearance.Reserve(kit.transform.position, 0.9f, "SurvivalMedkit_Camp");
        }

        private static void PlaceLandmarkStorytellingProps(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            GameObject root = new GameObject("LandmarkStoryProps");
            root.transform.SetParent(env, false);

            // Beach Start — washed-up crates, warning stake, lantern clutter
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Beach_OilDrum_A", -28.8f, -1.6f, palette.RustMetal, tip: true);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Beach_OilDrum_B", -24.2f, 2.4f, palette.CorrugatedMetal, tip: false);
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Beach_SalvageSign", -29.5f, 5.2f, "SALVAGE", 35f);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Beach_CampLantern", -26.0f, -6.2f);
            PlaceRockProp(root.transform, terrain, clearance, palette, "Beach_RockPile", -31.2f, 1.5f, 0.85f);

            // Bridge approaches
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Bridge_WestWarn", -8.4f, 1.8f, "BRIDGE", -20f);
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Bridge_EastWarn", 8.6f, -1.6f, "QUARANTINE", 160f);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Bridge_EastLantern", 7.8f, 1.4f);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Bridge_EastDrum", 10.2f, -2.4f, palette.GeneratorMetal, tip: false);

            // Generator Station industrial clutter
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Gen_FuelDrum_A", 13.8f, -4.2f, palette.RustMetal, tip: false);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Gen_FuelDrum_B", 11.0f, -7.1f, palette.Flag, tip: true);
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Gen_HighVoltageSign", 14.4f, -6.8f, "HIGH VOLT", -40f);
            PlaceGroundedCrateProp(root.transform, terrain, clearance, palette, "Gen_ToolCrate", 10.6f, -3.8f, 25f);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Gen_WorkLantern", 13.0f, -6.6f);

            // Quarantine Ruins / Trail storytelling fill
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Ruins_BiohazardSign", 18.6f, -10.2f, "INFECTED", 40f);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Ruins_HazardDrum", 23.4f, -14.0f, palette.Flag, tip: false);
            PlaceGroundedCrateProp(root.transform, terrain, clearance, palette, "Ruins_SupplyScatter", 19.8f, -15.2f, -55f);
            PlaceRockProp(root.transform, terrain, clearance, palette, "Ruins_Rubble", 22.8f, -10.5f, 1.1f);
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Trail_NorthWarn", 16.4f, 10.8f, "KEEP OUT", -110f);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Trail_Barrel", 21.2f, 14.0f, palette.RustMetal, tip: true);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Trail_Lantern", 17.6f, 13.2f);

            // Radio Overlook & Lighthouse headland
            PlaceGroundedCrateProp(root.transform, terrain, clearance, palette, "Overlook_SpareParts", 27.6f, 7.2f, 70f);
            PlaceGroundedDrum(root.transform, terrain, clearance, palette, "Overlook_Drum", 31.2f, 4.0f, palette.CorrugatedMetal, tip: false);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Overlook_Lantern", 28.4f, 3.6f);
            PlaceWarningSign(root.transform, terrain, clearance, palette, "Overlook_SignalSign", 30.6f, 7.4f, "TX SITE", -90f);
            PlaceRockProp(root.transform, terrain, clearance, palette, "Lighthouse_CliffRock_A", 32.6f, 19.4f, 1.25f);
            PlaceRockProp(root.transform, terrain, clearance, palette, "Lighthouse_CliffRock_B", 35.8f, 18.2f, 0.95f);
            PlaceGroundedLantern(root.transform, terrain, clearance, palette, "Lighthouse_PathLantern", 32.2f, 16.5f);
        }

        private static void PlaceGroundedDrum(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z,
            Material bodyMat,
            bool tip)
        {
            if (clearance.HasOverlap(x, z, 0.85f, out _)) return;
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject drum = new GameObject(name);
            drum.transform.SetParent(parent, false);
            drum.transform.position = new Vector3(x, y, z);
            if (tip) drum.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 78f);
            else drum.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

            GameObject body = CreateVisualCylinder(drum.transform, "DrumBody", tip ? new Vector3(0f, 0.28f, 0f) : new Vector3(0f, 0.48f, 0f),
                new Vector3(0.58f, tip ? 0.32f : 0.48f, 0.58f), Quaternion.identity, bodyMat);
            body.AddComponent<CapsuleCollider>();
            CreateVisualCylinder(drum.transform, "DrumRim", tip ? new Vector3(0f, 0.55f, 0f) : new Vector3(0f, 0.94f, 0f),
                new Vector3(0.62f, 0.03f, 0.62f), Quaternion.identity, palette.CorrugatedMetal);
            clearance.Reserve(drum.transform.position, 0.85f, name);
        }

        private static void PlaceWarningSign(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z,
            string label,
            float yaw)
        {
            if (clearance.HasOverlap(x, z, 0.7f, out _)) return;
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject sign = new GameObject(name);
            sign.transform.SetParent(parent, false);
            sign.transform.position = new Vector3(x, y, z);
            sign.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            CreateVisualCylinder(sign.transform, "Post", new Vector3(0f, 0.75f, 0f), new Vector3(0.07f, 0.75f, 0.07f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualBox(sign.transform, "Board", new Vector3(0f, 1.45f, 0f), new Vector3(0.85f, 0.48f, 0.06f), palette.Flag);
            CreateVisualBox(sign.transform, "BoardAccent", new Vector3(0f, 1.45f, -0.04f), new Vector3(0.72f, 0.08f, 0.02f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_QuarantineWarn", new Color(1f, 0.35f, 0.12f)));
            CapsuleCollider col = sign.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.radius = 0.22f;
            col.height = 1.7f;
            clearance.Reserve(sign.transform.position, 0.7f, name);
            _ = label;
        }

        private static void PlaceGroundedLantern(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z)
        {
            if (clearance.HasOverlap(x, z, 0.55f, out _)) return;
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject lantern = new GameObject(name);
            lantern.transform.SetParent(parent, false);
            lantern.transform.position = new Vector3(x, y, z);
            CreateVisualCylinder(lantern.transform, "Pole", new Vector3(0f, 0.55f, 0f), new Vector3(0.06f, 0.55f, 0.06f), Quaternion.identity, palette.DeskWood);
            GameObject bulb = CreateVisualBox(lantern.transform, "LanternBulb", new Vector3(0f, 1.15f, 0f), new Vector3(0.18f, 0.22f, 0.18f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_LanternGlow", new Color(1f, 0.78f, 0.35f)));
            Light light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.82f, 0.42f);
            light.range = 7.5f;
            light.intensity = 1.8f;
            bulb.AddComponent<LighthouseBeaconRotor>().ConfigureFlicker(light, 4.5f, 0.85f);
            clearance.Reserve(lantern.transform.position, 0.55f, name);
            _ = palette;
        }

        private static void PlaceRockProp(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z,
            float scale)
        {
            if (clearance.HasOverlap(x, z, 0.9f * scale, out _)) return;
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = name;
            rock.transform.SetParent(parent, false);
            rock.transform.position = new Vector3(x, y + 0.18f * scale, z);
            rock.transform.localScale = new Vector3(1.1f, 0.55f, 0.9f) * scale;
            rock.transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-8f, 8f));
            Renderer r = rock.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = palette.MossRock != null ? palette.MossRock : palette.Cliff;
            clearance.Reserve(rock.transform.position, 0.9f * scale, name);
        }

        private static void PlaceGroundedCrateProp(
            Transform parent,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string name,
            float x,
            float z,
            float yaw)
        {
            if (clearance.HasOverlap(x, z, 0.75f, out _)) return;
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject crate = CreateVisualBox(parent, name, Vector3.zero, new Vector3(0.75f, 0.55f, 0.65f), palette.OfficialCrate != null ? palette.OfficialCrate : palette.DeskWood);
            crate.transform.position = new Vector3(x, y + 0.28f, z);
            crate.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            BoxCollider col = crate.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = Vector3.one;
            clearance.Reserve(crate.transform.position, 0.75f, name);
        }

        private static void PlaceQuarantineZone(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string zoneName,
            float x,
            float z,
            float zoneRadius,
            float aggroRadius,
            int zombieCount)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject zoneRoot = new GameObject(zoneName);
            zoneRoot.transform.SetParent(env, false);
            zoneRoot.transform.position = new Vector3(x, y, z);

            // Visual quarantine warning post + red strobe beacon on zone perimeter
            Vector3 postOffset = new Vector3(-Mathf.Min(zoneRadius * 0.65f, 5.2f), 0f, 0f);
            float postX = x + postOffset.x;
            float postZ = z + postOffset.z;
            float postY = SpatialPlacementUtility.SampleSurfaceY(terrain, postX, postZ);
            GameObject warnPost = new GameObject($"{zoneName}_WarningPost");
            warnPost.transform.SetParent(env, false);
            warnPost.transform.position = new Vector3(postX, postY, postZ);
            CreateVisualCylinder(warnPost.transform, "WarnPole", new Vector3(0f, 0.9f, 0f), new Vector3(0.1f, 0.9f, 0.1f), Quaternion.identity, palette.CorrugatedMetal);
            CreateVisualBox(warnPost.transform, "WarnBoard", new Vector3(0f, 1.55f, 0f), new Vector3(0.95f, 0.52f, 0.08f), palette.Flag);
            CapsuleCollider warnCol = warnPost.AddComponent<CapsuleCollider>();
            warnCol.center = new Vector3(0f, 0.95f, 0f);
            warnCol.radius = 0.26f;
            warnCol.height = 1.9f;
            GameObject beacon = CreateVisualBox(warnPost.transform, "WarnBeacon", new Vector3(0f, 1.95f, 0f), new Vector3(0.24f, 0.24f, 0.24f),
                UrpMaterialConverter.GetOrCreateEmissiveIndicator("LS_QuarantineWarn", new Color(1f, 0.22f, 0.12f)));
            Light wl = beacon.AddComponent<Light>();
            wl.type = LightType.Point;
            wl.color = new Color(1f, 0.26f, 0.12f);
            wl.range = 10f;
            wl.intensity = 2.4f;
            beacon.AddComponent<LighthouseBeaconRotor>().ConfigureFlicker(wl, 2.4f, 1.4f);

            GameObject zombiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabPath);

            ZombieZoneSpawner spawner = zoneRoot.AddComponent<ZombieZoneSpawner>();
            spawner.Configure(zoneName, zoneRadius, aggroRadius, zombieCount, zombiePrefab, spawnImmediately: false);

            // Environmental hazard barrels around the quarantine ruins perimeter
            for (int d = 0; d < 2; d++)
            {
                float bx = x + (d == 0 ? -3.4f : 3.2f);
                float bz = z + (d == 0 ? 2.6f : -2.8f);
                float by = SpatialPlacementUtility.SampleSurfaceY(terrain, bx, bz);
                GameObject drum = new GameObject($"{zoneName}_HazardDrum_{d + 1}");
                drum.transform.SetParent(env, false);
                drum.transform.position = new Vector3(bx, by, bz);
                GameObject body = CreateVisualCylinder(drum.transform, "DrumBody", new Vector3(0f, 0.48f, 0f), new Vector3(0.62f, 0.48f, 0.62f), Quaternion.identity, palette.Flag);
                body.AddComponent<CapsuleCollider>();
                CreateVisualCylinder(drum.transform, "DrumRimTop", new Vector3(0f, 0.94f, 0f), new Vector3(0.65f, 0.03f, 0.65f), Quaternion.identity, palette.CorrugatedMetal);
                clearance.Reserve(drum.transform.position, 0.9f, drum.name);
            }

            clearance.Reserve(warnPost.transform.position, 1.2f, warnPost.name);
        }

        private static void SetupCrateRandomizer(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            WoodenCrateInteractable westFuse,
            WoodenCrateInteractable westCell,
            WoodenCrateInteractable eastModule,
            WoodenCrateInteractable eastSupply)
        {
            CrateLayoutShuffler.CrateSocket[] westSockets =
            {
                MakeGroundedSocket(terrain, clearance, -20.0f,   4.5f,  25f, "CrateSocket_WestA"),
                MakeGroundedSocket(terrain, clearance, -15.5f, -10.5f, -35f, "CrateSocket_WestB"),
                MakeGroundedSocket(terrain, clearance, -33.0f,  -9.0f,  60f, "CrateSocket_WestC"),
                MakeGroundedSocket(terrain, clearance, -14.0f,   7.5f, -75f, "CrateSocket_WestD"),
                MakeGroundedSocket(terrain, clearance, -22.5f,  -7.8f,  12f, "CrateSocket_WestE"),
                MakeGroundedSocket(terrain, clearance, -36.0f,  -2.5f, -48f, "CrateSocket_WestF")
            };

            CrateLayoutShuffler.CrateSocket[] eastSockets =
            {
                MakeGroundedSocket(terrain, clearance, 15.0f,   8.5f,  145f, "CrateSocket_EastA"),
                MakeGroundedSocket(terrain, clearance, 23.5f,  -8.5f, -120f, "CrateSocket_EastB"),
                MakeGroundedSocket(terrain, clearance, 21.0f, -14.0f,   18f, "CrateSocket_EastC"),
                MakeGroundedSocket(terrain, clearance, 12.5f,  10.5f,  -55f, "CrateSocket_EastD"),
                MakeGroundedSocket(terrain, clearance, 18.5f,  -4.5f,  90f, "CrateSocket_EastE"),
                MakeGroundedSocket(terrain, clearance, 26.0f,  11.0f, -30f, "CrateSocket_EastF")
            };

            GameObject go = new GameObject("CrateRandomizer");
            go.transform.SetParent(env, false);
            CrateLayoutShuffler shuffler = go.AddComponent<CrateLayoutShuffler>();
            shuffler.Configure(
                new[] { westFuse, westCell },
                westSockets,
                new[] { eastModule, eastSupply },
                eastSockets);

            // Secondary prop sockets for subtle camp clutter reshuffle each run
            Transform[] secondary = new Transform[0];
            var secondaryList = new System.Collections.Generic.List<Transform>();
            Transform storyRoot = env.Find("LandmarkStoryProps");
            if (storyRoot != null)
            {
                for (int i = 0; i < storyRoot.childCount; i++)
                {
                    Transform c = storyRoot.GetChild(i);
                    if (c != null && (c.name.Contains("Lantern") || c.name.Contains("Crate") || c.name.Contains("Drum")))
                    {
                        secondaryList.Add(c);
                    }
                }
            }

            secondary = secondaryList.ToArray();
            CrateLayoutShuffler.CrateSocket[] secondarySockets =
            {
                MakeGroundedSocket(terrain, clearance, -27.5f, -3.2f, 20f, "SecSocket_A"),
                MakeGroundedSocket(terrain, clearance, -23.8f, 4.5f, -40f, "SecSocket_B"),
                MakeGroundedSocket(terrain, clearance, 11.5f, -4.8f, 55f, "SecSocket_C"),
                MakeGroundedSocket(terrain, clearance, 14.8f, -7.2f, -15f, "SecSocket_D"),
                MakeGroundedSocket(terrain, clearance, 20.2f, -11.5f, 100f, "SecSocket_E"),
                MakeGroundedSocket(terrain, clearance, 18.0f, 13.5f, -70f, "SecSocket_F"),
                MakeGroundedSocket(terrain, clearance, 28.8f, 6.5f, 35f, "SecSocket_G"),
                MakeGroundedSocket(terrain, clearance, 31.5f, 16.8f, -100f, "SecSocket_H")
            };
            shuffler.ConfigureSecondary(secondary, secondarySockets);
        }

        private static CrateLayoutShuffler.CrateSocket MakeGroundedSocket(
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            float x,
            float z,
            float yaw,
            string tag)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            Vector3 pos = new Vector3(x, y, z);
            clearance.Reserve(pos, 1.8f, tag);
            return new CrateLayoutShuffler.CrateSocket { position = pos, yaw = yaw };
        }

        private static void BuildArchipelagoIslandsAndNpcs(
            Transform env,
            Terrain terrain,
            SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            ArchipelagoQuestManager.EnsureInScene();
            WireVoiceAndEffortAudioBank();
            GameObject archRoot = new GameObject("Archipelago_Expansion");
            archRoot.transform.SetParent(env, false);

            GameObject fallbackNpcPrefab = FindOptionalAssetPrefab("Assets/Art/Characters/NPCs");
            GameObject nolantBlue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized NPC - Peasant Nolant/Prefabs/Peasant Nolant Blue(Free Version).prefab") ?? fallbackNpcPrefab;
            GameObject nolantYellow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized NPC - Peasant Nolant/Prefabs/Peasant Nolant Yellow(Free Version).prefab") ?? fallbackNpcPrefab;
            GameObject nolantGreen = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized NPC - Peasant Nolant/Prefabs/Peasant Nolant Green(Free Version).prefab") ?? fallbackNpcPrefab;
            GameObject nolantBrown = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized NPC - Peasant Nolant/Prefabs/Peasant Nolant Brown(Free Version).prefab") ?? fallbackNpcPrefab;

            GameObject henPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab");
            GameObject horsePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Horse_001.prefab");
            GameObject tigerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Tiger_001.prefab");

            // 1. Main Island NPCs: Harbor Captain at Boat Dock & Merchant Nolant Stall near Beach Camp
            SpawnQuestNpc(archRoot.transform, terrain, clearance, palette, "NPC_CaptainMara", "Harbor Master Nolant",
                -11.2f, -10.5f, 35f, NpcRoleStyle.HarborCaptain, nolantBlue,
                ArchipelagoQuestId.CatchFishContract, ArchipelagoQuestId.SmeltIronContract,
                ArchipelagoQuestId.HuntWildlifeContract, ArchipelagoQuestId.ClearInfectedContract);

            SpawnMerchantStall(archRoot.transform, terrain, clearance, palette, nolantYellow, -20.8f, -6.5f, 125f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_MainBeach", -22.5f, 11.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_MainEastA", 16.5f, 16.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_MainEastB", 13.5f, -15.5f);

            // 2. Island A — North Fisherman's Shoal (-8, +104)
            BuildDockPier(archRoot.transform, palette, "Dock_FishermansShoal", new Vector3(-8f, 0.35f, 86.2f), 0f);
            SpawnQuestNpc(archRoot.transform, terrain, clearance, palette, "NPC_FisherKael", "Fisher Nolant",
                -8.0f, 96.5f, 180f, NpcRoleStyle.FisherOldSalt, nolantGreen,
                ArchipelagoQuestId.CatchFishContract, ArchipelagoQuestId.ClearInfectedContract);
            CreateArchipelagoCampfire(archRoot.transform, terrain, palette, "Campfire_FishingShoal", -12.5f, 102.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_FishingShoal", -14.5f, 108.5f);
            SpawnFishingSpot(archRoot.transform, palette, "FishingSpot_A", new Vector3(-13.8f, 0.05f, 86.0f));
            SpawnFishingSpot(archRoot.transform, palette, "FishingSpot_B", new Vector3(-8.0f, 0.05f, 84.0f));
            SpawnFishingSpot(archRoot.transform, palette, "FishingSpot_C", new Vector3(-2.2f, 0.05f, 86.0f));
            CreateRideableBoat(archRoot.transform, clearance, palette, "Fisher_Nolant_Boat", PolyFisherBoatFbx,
                -3.2f, 82.8f, 155f, -0.04f, 1.35f, new Vector3(0f, 0.48f, -0.25f));
            ScatterArchipelagoFoliage(archRoot.transform, terrain, clearance, palette, -8f, 104f, 16f, 6, includeChoppable: true);

            // 3. Island B — Expanded South-East Iron Ridge Quarry & Zigzag Mine (+116, -112)
            BuildDockPier(archRoot.transform, palette, "Dock_IronRidge", new Vector3(86.5f, 0.35f, -86.5f), -45f);
            SpawnQuestNpc(archRoot.transform, terrain, clearance, palette, "NPC_ForgeMasterElias", "Smith Nolant",
                93.0f, -89.5f, -35f, NpcRoleStyle.ForgeMaster, nolantBrown,
                ArchipelagoQuestId.SmeltIronContract, ArchipelagoQuestId.ClearInfectedContract);
            SpawnQuestNpc(archRoot.transform, terrain, clearance, palette, "NPC_MineForeman", "Miner Nolant",
                96.8f, -87.2f, -52f, NpcRoleStyle.HarborCaptain, nolantBlue,
                ArchipelagoQuestId.SmeltIronContract);
            SpawnIronFurnaceStation(archRoot.transform, terrain, palette, 96.5f, -93.8f, -45f);
            CreateArchipelagoCampfire(archRoot.transform, terrain, palette, "Campfire_IronRidge", 91.5f, -85.8f);
            BuildIronRidgeMine(archRoot.transform, terrain, clearance, palette);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_MiningIslandA", 89.5f, -103.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_MiningIslandB", 114.5f, -79.5f);
            ScatterArchipelagoFoliage(archRoot.transform, terrain, clearance, palette, 116f, -112f, 36f, 6, includeChoppable: true);

            // 4. Island C — Expanded North-West Wilds Mountain & Animal Island (-110, +112)
            BuildDockPier(archRoot.transform, palette, "Dock_WildsHunting", new Vector3(-74.5f, 0.35f, 84.5f), 135f);
            CreateArchipelagoCampfire(archRoot.transform, terrain, palette, "Campfire_HuntingCamp", -84.5f, 91.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_HuntingA", -80.0f, 99.5f);
            SpawnMangoTree(archRoot.transform, terrain, clearance, "MangoTree_HuntingB", -96.0f, 83.0f);

            // Build Mountain Crags & Tiger Cave
            Vector3 caveTigerPos = BuildAnimalIslandMountainsAndCave(archRoot.transform, terrain, clearance, palette);

            // 5 Hens across the grassy meadow
            Vector2[] henSpots =
            {
                new Vector2(-92.0f,  95.0f),
                new Vector2(-100.0f, 102.0f),
                new Vector2(-88.0f,  106.0f),
                new Vector2(-104.0f, 92.0f),
                new Vector2(-95.0f,  110.0f)
            };
            for (int i = 0; i < henSpots.Length; i++)
            {
                SpawnWildAnimal(archRoot.transform, terrain, AnimalSpecies.Hen, henSpots[i].x, henSpots[i].y,
                    new Vector3(-96f, 2.75f, 100f), 18f, henPrefab, i + 1, stayInCave: false);
            }

            // 2 Tameable Horses in the wide open meadow
            Vector2[] horseSpots =
            {
                new Vector2(-108.0f, 96.0f),
                new Vector2(-94.0f,  88.0f)
            };
            for (int i = 0; i < horseSpots.Length; i++)
            {
                SpawnWildAnimal(archRoot.transform, terrain, AnimalSpecies.Horse, horseSpots[i].x, horseSpots[i].y,
                    new Vector3(-100f, 2.75f, 94f), 24f, horsePrefab, i + 1, stayInCave: false);
            }

            // 1 Cave Tiger inside the Mountain Cave (free to prowl inside/around cavern mouth)
            SpawnWildAnimal(archRoot.transform, terrain, AnimalSpecies.Tiger, caveTigerPos.x, caveTigerPos.z,
                caveTigerPos, 11.5f, tigerPrefab, 1, stayInCave: true);

            ScatterArchipelagoFoliage(archRoot.transform, terrain, clearance, palette, -104f, 102f, 36f, 10, includeChoppable: true);

            // Wilds Hunter Nolant (Chapter 4 guide)
            SpawnQuestNpc(archRoot.transform, terrain, clearance, palette, "NPC_HunterNolant", "Hunter Nolant",
                -87.2f, 91.5f, 125f, NpcRoleStyle.FisherOldSalt, nolantGreen,
                ArchipelagoQuestId.HuntWildlifeContract);

            // 5. Island D — Dragon's Rest Island (+112, +112) & 5-Floor Subterranean Decrepit Dungeon (+420, 12, +120)
            DungeonIslandBuilder.BuildDragonsRestIslandOnly(archRoot.transform, terrain, clearance, palette);
            DungeonIslandBuilder.BuildDecrepitDungeonOnly(archRoot.transform);
            ScatterArchipelagoFoliage(archRoot.transform, terrain, clearance, palette, 108f, 106f, 34f, 10, includeChoppable: true);
        }

        private static void WireVoiceAndEffortAudioBank()
        {
            VoiceAndEffortAudio bank = VoiceAndEffortAudio.EnsureInScene();
            if (bank == null) return;

            var efforts = LoadClipsInFolder("Assets/NPC or Player/Effort Sounds");
            var greetings = LoadClipsMatching("Assets/NPC Merchants",
                "What Can I Do", "What'll It Be", "How Can I", "Need Something", "Take a Look", "Buying or Selling");
            var tradeOk = LoadClipsMatching("Assets/NPC Merchants",
                "Good Choice", "Spectacular", "Simply Marvelous", "Great Choice", "Big Spender", "Popular Item", "That's A Good One");
            var cantAfford = LoadClipsMatching("Assets/NPC Merchants",
                "Can't Afford", "Too Expensive", "Paycheck", "Not For Sale");
            var farewell = LoadClipsMatching("Assets/NPC Merchants",
                "Until Next Time", "Come Back", "Have a Good Day", "Thanks For Coming");

            bank.ConfigureClips(efforts, greetings, tradeOk, cantAfford, farewell);
        }

        private static AudioClip[] LoadClipsInFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return System.Array.Empty<AudioClip>();
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            var list = new System.Collections.Generic.List<AudioClip>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        private static AudioClip[] LoadClipsMatching(string folder, params string[] keywords)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return System.Array.Empty<AudioClip>();
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            var list = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                for (int k = 0; k < keywords.Length; k++)
                {
                    if (path.IndexOf(keywords[k], System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        if (c != null) list.Add(c);
                        break;
                    }
                }
            }
            return list.ToArray();
        }

        private static GameObject FindOptionalAssetPrefab(string folder, string keyword = null)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            if (guids == null || guids.Length == 0)
            {
                guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            }

            if (guids == null || guids.Length == 0) return null;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(keyword) || path.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static RuntimeAnimatorController cachedNpcIdleController;

        private static void ApplyIdleControllerToNpc(GameObject npcRoot)
        {
            if (npcRoot == null) return;
            Animator anim = npcRoot.GetComponentInChildren<Animator>(true);
            if (anim == null) return;
            anim.applyRootMotion = false;
            RuntimeAnimatorController ctrl = GetOrCreateNpcIdleController();
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        }

        private static RuntimeAnimatorController GetOrCreateNpcIdleController()
        {
            if (cachedNpcIdleController != null) return cachedNpcIdleController;

            UrpMaterialConverter.EnsureFolder("Assets/Art/Environment/GeneratedMaterials");
            const string ctrlPath = "Assets/Art/Environment/GeneratedMaterials/LS_NpcIdle.controller";
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null)
            {
                cachedNpcIdleController = existing;
                return existing;
            }

            const string fbxPath = "Assets/Stylized NPC - Peasant Nolant/Models/Peasant Nolant(Free Version).fbx";
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            AnimationClip idleClip = null;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && clip.name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    idleClip = clip;
                    break;
                }
            }

            if (idleClip == null) return null;

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;
            EditorUtility.SetDirty(ctrl);
            cachedNpcIdleController = ctrl;
            return ctrl;
        }

        private static void BuildIronRidgeMine(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            const string MineBase = "Assets/Mine/Prefabs/Base/";
            const string MineProps = "Assets/Mine/Prefabs/Props/";
            const string MineRocks = "Assets/Mine/Prefabs/Rocks/";

            Vector3 mineAnchor = new Vector3(100.0f, SpatialPlacementUtility.SampleSurfaceY(terrain, 100.0f, -90.0f), -90.0f);
            GameObject mineRoot = new GameObject("IronRidge_MineComplex");
            mineRoot.transform.SetParent(parent, false);
            mineRoot.transform.position = mineAnchor;
            mineRoot.transform.rotation = Quaternion.Euler(0f, 135f, 0f);

            const float s = 0.75f;
            const float U = 6.0f * s; // 4.5m grid unit (half of 9.0m tunnel length)

            // 1. Entrance Straight Corridor (0..2U)
            PlaceMinePiece(MineBase + "Tunnel1.prefab", mineRoot.transform, "Mine_Entry_Tunnel",
                new Vector3(0f, 0.04f, U), Quaternion.identity, Vector3.one * s, addMeshCollider: true);

            // 2. First 3-Way Cross-Section (Turn3 at z = 2U -> exits at (-U, 3U) and (+U, 3U))
            PlaceMinePiece(MineBase + "Turn3.prefab", mineRoot.transform, "Mine_CrossSection_1",
                new Vector3(0f, 0.04f, 2f * U), Quaternion.identity, Vector3.one * s, addMeshCollider: true);

            // 3. LEFT ZIGZAG WING: (-U, 3U) -> (-3U, 3U) -> turn -> (-4U, 4U..6U) -> turn -> (-3U, 7U) -> (-U, 7U)
            PlaceMinePiece(MineBase + "Tunnel2.prefab", mineRoot.transform, "Mine_LeftWing_CorridorA",
                new Vector3(-2f * U, 0.04f, 3f * U), Quaternion.Euler(0f, -90f, 0f), Vector3.one * s, addMeshCollider: true);
            PlaceMineTurnAuto(MineBase, mineRoot.transform, "Mine_LeftWing_TurnA",
                new Vector3(-3f * U, 0.04f, 3f * U), entryYaw: -90f, wantTurnLeft: false, s: s);
            PlaceMinePiece(MineBase + "Tunnel3.prefab", mineRoot.transform, "Mine_LeftWing_CrystalCavern",
                new Vector3(-4f * U, 0.04f, 5f * U), Quaternion.identity, Vector3.one * s, addMeshCollider: true);
            PlaceMineTurnAuto(MineBase, mineRoot.transform, "Mine_LeftWing_TurnB",
                new Vector3(-4f * U, 0.04f, 6f * U), entryYaw: 0f, wantTurnLeft: false, s: s);
            PlaceMinePiece(MineBase + "Tunnel1.prefab", mineRoot.transform, "Mine_LeftWing_CorridorB",
                new Vector3(-2f * U, 0.04f, 7f * U), Quaternion.Euler(0f, 90f, 0f), Vector3.one * s, addMeshCollider: true);

            // 4. RIGHT ZIGZAG WING: (+U, 3U) -> (+3U, 3U) -> turn -> (+4U, 4U..6U) -> turn -> (+3U, 7U) -> (+U, 7U)
            PlaceMinePiece(MineBase + "Tunnel1.prefab", mineRoot.transform, "Mine_RightWing_CorridorA",
                new Vector3(2f * U, 0.04f, 3f * U), Quaternion.Euler(0f, 90f, 0f), Vector3.one * s, addMeshCollider: true);
            PlaceMineTurnAuto(MineBase, mineRoot.transform, "Mine_RightWing_TurnA",
                new Vector3(3f * U, 0.04f, 3f * U), entryYaw: 90f, wantTurnLeft: true, s: s);
            PlaceMinePiece(MineBase + "Tunnel3.prefab", mineRoot.transform, "Mine_RightWing_IronCavern",
                new Vector3(4f * U, 0.04f, 5f * U), Quaternion.identity, Vector3.one * s, addMeshCollider: true);
            PlaceMineTurnAuto(MineBase, mineRoot.transform, "Mine_RightWing_TurnB",
                new Vector3(4f * U, 0.04f, 6f * U), entryYaw: 0f, wantTurnLeft: true, s: s);
            PlaceMinePiece(MineBase + "Tunnel2.prefab", mineRoot.transform, "Mine_RightWing_CorridorB",
                new Vector3(2f * U, 0.04f, 7f * U), Quaternion.Euler(0f, -90f, 0f), Vector3.one * s, addMeshCollider: true);

            // 5. Deep 3-Way Cross-Section connecting BOTH wings (Turn3 at (0, 8U) rotated 180 deg) + Motherlode Vault!
            PlaceMinePiece(MineBase + "Turn3.prefab", mineRoot.transform, "Mine_CrossSection_2",
                new Vector3(0f, 0.04f, 8f * U), Quaternion.Euler(0f, 180f, 0f), Vector3.one * s, addMeshCollider: true);
            PlaceMinePiece(MineBase + "Tunnel3.prefab", mineRoot.transform, "Mine_Motherlode_Vault",
                new Vector3(0f, 0.04f, 9f * U), Quaternion.identity, Vector3.one * s, addMeshCollider: true);

            // 6. Entrance Timber Portal, Boardwalk & Props
            PlaceMinePiece(MineProps + "Support1.prefab", mineRoot.transform, "Mine_PortalPost_L",
                new Vector3(-1.48f, 0.02f, -0.10f), Quaternion.identity, Vector3.one * s, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Support1.prefab", mineRoot.transform, "Mine_PortalPost_R",
                new Vector3(1.48f, 0.02f, -0.10f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * s, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Support2.prefab", mineRoot.transform, "Mine_PortalBeam",
                new Vector3(0f, 2.72f, -0.10f), Quaternion.Euler(0f, 0f, 90f), Vector3.one * s, addMeshCollider: false);
            PlaceMinePiece(MineProps + "Planks.prefab", mineRoot.transform, "Mine_EntryPlanks",
                new Vector3(0f, 0.05f, -1.15f), Quaternion.identity, Vector3.one * 0.95f, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Planks.prefab", mineRoot.transform, "Mine_Cross1Planks",
                new Vector3(0f, 0.05f, 2.35f * U), Quaternion.Euler(0f, 3f, 0f), Vector3.one * 0.95f, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Planks.prefab", mineRoot.transform, "Mine_Cross2Planks",
                new Vector3(0f, 0.05f, 7.65f * U), Quaternion.Euler(0f, -4f, 0f), Vector3.one * 0.95f, addMeshCollider: true);

            // Interactive Miner's Pickaxe Pickup on Entrance Crate
            PlaceMinePiece(MineProps + "Crate.prefab", mineRoot.transform, "Mine_EntryCrate",
                new Vector3(-1.45f, 0.02f, -1.35f), Quaternion.Euler(0f, 18f, 0f), Vector3.one * 1.0f, addMeshCollider: true);
            GameObject pickPickup = new GameObject("Miner_Pickaxe_Pickup");
            pickPickup.transform.SetParent(mineRoot.transform, false);
            pickPickup.transform.localPosition = new Vector3(-1.45f, 1.05f, -1.35f);
            GameObject pickVis = PlaceMinePiece(MineProps + "Pickaxe.prefab", pickPickup.transform, "PickaxeVisual",
                Vector3.zero, Quaternion.Euler(0f, 0f, -38f), Vector3.one * 1.1f, addMeshCollider: false);
            if (pickVis == null)
            {
                CreateVisualBox(pickPickup.transform, "PickaxeVisual", Vector3.zero, new Vector3(0.55f, 0.14f, 0.14f), palette.GeneratorMetal);
            }
            Light pickLight = pickPickup.AddComponent<Light>();
            pickLight.type = LightType.Point;
            pickLight.color = new Color(1f, 0.82f, 0.28f);
            pickLight.range = 4.5f;
            pickLight.intensity = 1.8f;
            pickLight.shadows = LightShadows.None;
            SphereCollider pickCol = pickPickup.AddComponent<SphereCollider>();
            pickCol.radius = 0.95f;
            pickPickup.AddComponent<MinerPickaxePickup>();

            // Interior Mining Props (Crates, Pickaxes, Ladders)
            PlaceMinePiece(MineProps + "Pickaxe.prefab", mineRoot.transform, "Mine_DecorPickaxe_Entry",
                new Vector3(1.38f, 0.42f, -0.30f), Quaternion.Euler(18f, -40f, 22f), Vector3.one * 1.05f, addMeshCollider: false);
            PlaceMinePiece(MineProps + "Crate.prefab", mineRoot.transform, "Mine_LeftCrate",
                new Vector3(-4f * U - 1.6f, 0.02f, 4.3f * U), Quaternion.Euler(0f, 25f, 0f), Vector3.one, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Ladder.prefab", mineRoot.transform, "Mine_LeftLadder",
                new Vector3(-4f * U - 1.85f, 0.04f, 5.4f * U), Quaternion.Euler(10f, 90f, 0f), Vector3.one * 0.88f, addMeshCollider: false);
            PlaceMinePiece(MineProps + "Crate.prefab", mineRoot.transform, "Mine_RightCrate",
                new Vector3(4f * U + 1.6f, 0.02f, 4.4f * U), Quaternion.Euler(0f, -20f, 0f), Vector3.one, addMeshCollider: true);
            PlaceMinePiece(MineProps + "Pickaxe.prefab", mineRoot.transform, "Mine_DecorPickaxe_Vault",
                new Vector3(1.45f, 0.45f, 9.2f * U), Quaternion.Euler(12f, 55f, -20f), Vector3.one * 1.05f, addMeshCollider: false);

            // Warm Glowing Mine Lanterns throughout all branches & cross-sections
            Vector3[] lanternSpots =
            {
                new Vector3( 1.28f,      2.15f, -0.05f),
                new Vector3(-1.15f,      2.20f,  1.1f * U),
                new Vector3( 0.00f,      2.35f,  2.55f * U), // Cross-section 1
                new Vector3(-2.0f * U,   2.20f,  3.0f * U - 1.1f),
                new Vector3(-4.0f * U,   2.55f,  5.0f * U),   // Left Crystal Cavern
                new Vector3(-2.0f * U,   2.20f,  7.0f * U + 1.1f),
                new Vector3( 2.0f * U,   2.20f,  3.0f * U - 1.1f),
                new Vector3( 4.0f * U,   2.55f,  5.0f * U),   // Right Iron Cavern
                new Vector3( 2.0f * U,   2.20f,  7.0f * U + 1.1f),
                new Vector3( 0.00f,      2.35f,  7.55f * U),  // Cross-section 2
                new Vector3( 0.00f,      2.65f,  9.5f * U)    // Motherlode Vault
            };
            for (int i = 0; i < lanternSpots.Length; i++)
            {
                GameObject lan = PlaceMinePiece(MineProps + "Lantern.prefab", mineRoot.transform, $"Mine_Lantern_{i + 1}",
                    lanternSpots[i], Quaternion.identity, Vector3.one * 1.15f, addMeshCollider: false);
                GameObject lightHost = lan != null ? lan : new GameObject($"Mine_LanternLight_{i + 1}");
                if (lan == null)
                {
                    lightHost.transform.SetParent(mineRoot.transform, false);
                    lightHost.transform.localPosition = lanternSpots[i];
                }
                Light lt = lightHost.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.65f, 0.25f);
                lt.range = 10.5f;
                lt.intensity = 2.6f;
                lt.shadows = LightShadows.None;
            }

            // Back-end Mountain Cap at Motherlode Vault (z = 10U) + Outer Cliff Boulders (strictly outside tunnel corridors!)
            Vector3[] backCaps =
            {
                new Vector3(-2.0f, 1.5f, 10.25f * U),
                new Vector3( 0.0f, 1.6f, 10.35f * U),
                new Vector3( 2.0f, 1.5f, 10.25f * U),
                new Vector3( 0.0f, 3.4f, 10.15f * U)
            };
            for (int i = 0; i < backCaps.Length; i++)
            {
                PlaceMinePiece(MineRocks + "Rock2.prefab", mineRoot.transform, $"Mine_VaultBackCap_{i + 1}",
                    backCaps[i], Quaternion.Euler(i * 15f, i * 70f, 0f), Vector3.one * 0.95f, addMeshCollider: true);
            }

            // Central Courtyard & Outer Mountain Rocks (completely clear of all tunnels!)
            PlaceMinePiece(MineRocks + "Rock2.prefab", mineRoot.transform, "Mine_CenterPillarRock",
                new Vector3(0f, 1.6f, 5.0f * U), Quaternion.Euler(0f, 35f, 0f), Vector3.one * 1.3f, addMeshCollider: true);
            PlaceMinePiece(MineRocks + "Rock2.prefab", mineRoot.transform, "Mine_OuterFlank_L1",
                new Vector3(-5.55f * U, 1.6f, 4.8f * U), Quaternion.Euler(0f, 42f, 0f), Vector3.one * 1.25f, addMeshCollider: true);
            PlaceMinePiece(MineRocks + "Rock2.prefab", mineRoot.transform, "Mine_OuterFlank_R1",
                new Vector3(5.55f * U, 1.6f, 4.8f * U), Quaternion.Euler(0f, -42f, 0f), Vector3.one * 1.25f, addMeshCollider: true);
            PlaceMinePiece(MineRocks + "Rock1.prefab", mineRoot.transform, "Mine_EntryBluff_L",
                new Vector3(-3.8f, 1.4f, 0.8f * U), Quaternion.Euler(0f, 20f, 0f), Vector3.one * 1.2f, addMeshCollider: true);
            PlaceMinePiece(MineRocks + "Rock1.prefab", mineRoot.transform, "Mine_EntryBluff_R",
                new Vector3(3.8f, 1.4f, 0.8f * U), Quaternion.Euler(0f, -20f, 0f), Vector3.one * 1.2f, addMeshCollider: true);

            // 8 Rich Mineable Iron Ore Core Veins INSIDE the Zigzag Mine (Core Iron, Blue Cobalt, Green Emerald, Motherlode!)
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreRed.prefab", "MineOre_Entry_Red",
                new Vector3(1.18f, 0.05f, 1.15f * U), Quaternion.Euler(0f, -90f, 0f),
                "Rich Iron Core Deposit", 3, 2, 0, new Color(1f, 0.42f, 0.20f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreBlue.prefab", "MineOre_Left_CobaltA",
                new Vector3(-2.1f * U, 0.05f, 3.0f * U + 1.15f), Quaternion.Euler(0f, 180f, 0f),
                "Cobalt Iron Core Vein", 3, 2, 15, new Color(0.28f, 0.72f, 1f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreGreen.prefab", "MineOre_Left_EmeraldA",
                new Vector3(-4.0f * U - 1.55f, 0.05f, 4.8f * U), Quaternion.Euler(0f, 90f, 0f),
                "Emerald Iron Core Vein", 3, 2, 20, new Color(0.28f, 1f, 0.55f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreBlue.prefab", "MineOre_Left_CobaltB",
                new Vector3(-2.0f * U, 0.05f, 7.0f * U - 1.15f), Quaternion.identity,
                "Cobalt Iron Core Vein", 3, 2, 15, new Color(0.28f, 0.72f, 1f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreRed.prefab", "MineOre_Right_IronA",
                new Vector3(2.1f * U, 0.05f, 3.0f * U + 1.15f), Quaternion.Euler(0f, 180f, 0f),
                "Rich Iron Core Deposit", 3, 2, 0, new Color(1f, 0.42f, 0.22f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreBlue.prefab", "MineOre_Right_CobaltA",
                new Vector3(4.0f * U + 1.55f, 0.05f, 5.1f * U), Quaternion.Euler(0f, -90f, 0f),
                "Cobalt Iron Core Vein", 3, 2, 15, new Color(0.28f, 0.72f, 1f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreGreen.prefab", "MineOre_Vault_Emerald",
                new Vector3(-1.55f, 0.05f, 9.1f * U), Quaternion.Euler(0f, 90f, 0f),
                "Emerald Motherlode Core", 3, 3, 25, new Color(0.28f, 1f, 0.55f));
            SpawnMineOreLocal(mineRoot.transform, MineRocks + "OreRed.prefab", "MineOre_Vault_Motherlode",
                new Vector3(0.0f, 0.05f, 9.75f * U), Quaternion.Euler(0f, 180f, 0f),
                "Motherlode Iron Core Deposit", 4, 4, 20, new Color(1f, 0.52f, 0.22f));

            // 5 Exterior Quarry Ore Veins across the expanded Iron Ridge plateau
            (float x, float z, float yaw, string prefab, string label, int coins, Color glow)[] outdoorVeins =
            {
                ( 91.5f,  -97.5f,  40f, MineRocks + "OreRed.prefab",   "Iron Ore",         0,  new Color(1f, 0.42f, 0.22f)),
                ( 98.5f,  -81.5f, 145f, MineRocks + "OreBlue.prefab",  "Cobalt Iron Ore",  12, new Color(0.28f, 0.72f, 1f)),
                (108.5f,  -83.5f, -65f, MineRocks + "OreGreen.prefab", "Emerald Iron Ore", 15, new Color(0.28f, 1f, 0.55f)),
                ( 93.0f, -108.5f,  75f, MineRocks + "OreRed.prefab",   "Iron Ore",         0,  new Color(1f, 0.42f, 0.22f)),
                (122.0f,  -87.0f, -120f, MineRocks + "OreRed.prefab",  "Rich Iron Ore",    0,  new Color(1f, 0.42f, 0.22f))
            };
            for (int i = 0; i < outdoorVeins.Length; i++)
            {
                var v = outdoorVeins[i];
                SpawnIronOreVein(parent, terrain, palette, $"IronOreVein_{i + 1}", v.x, v.z, v.yaw, v.prefab, v.label, v.coins, v.glow);
            }

            clearance.Reserve(new Vector3(116.0f, mineAnchor.y, -106.0f), 22.0f, "IronRidge_MineComplex");
        }

        private static void PlaceMineTurnAuto(
            string mineBaseFolder, Transform parent, string name,
            Vector3 entryLocalPos, float entryYaw, bool wantTurnLeft, float s)
        {
            string primary = mineBaseFolder + (wantTurnLeft ? "TurnL.prefab" : "TurnR.prefab");
            string fallback = mineBaseFolder + (wantTurnLeft ? "TurnR.prefab" : "TurnL.prefab");
            GameObject go = PlaceMinePiece(primary, parent, name, entryLocalPos, Quaternion.Euler(0f, entryYaw, 0f), Vector3.one * s, addMeshCollider: true);
            if (go == null) return;

            // Verify which direction the turn mesh physically bends in world space relative to entry orientation
            Bounds b = SpatialPlacementUtility.MeasureRendererBounds(go);
            float sideDot = Vector3.Dot(b.center - go.transform.position, go.transform.right);
            bool actuallyTurnsLeft = sideDot < 0f;
            if (actuallyTurnsLeft != wantTurnLeft)
            {
                Object.DestroyImmediate(go);
                PlaceMinePiece(fallback, parent, name, entryLocalPos, Quaternion.Euler(0f, entryYaw, 0f), Vector3.one * s, addMeshCollider: true);
            }
        }

        private static GameObject PlaceMinePiece(
            string prefabPath, Transform parent, string name,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, bool addMeshCollider)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (src == null)
            {
                Debug.LogWarning($"[LAST SIGNAL] Missing Mine prefab: {prefabPath}");
                return null;
            }

            GameObject go = Object.Instantiate(src, parent, false);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            UrpMaterialConverter.EnsureUrpMaterials(go, null);

            if (addMeshCollider)
            {
                go.isStatic = true;
                MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i] == null || filters[i].sharedMesh == null) continue;
                    filters[i].gameObject.isStatic = true;
                    if (filters[i].GetComponent<Collider>() == null)
                    {
                        MeshCollider mc = filters[i].gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = filters[i].sharedMesh;
                        mc.convex = false;
                    }
                }
            }
            else
            {
                Collider[] cols = go.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }

            return go;
        }

        private static void SpawnMineOreLocal(
            Transform parent, string prefabPath, string name,
            Vector3 localPos, Quaternion localRot, string displayName, int hits, int yieldOre, int bonusCoins, Color glow)
        {
            GameObject vein = new GameObject(name);
            vein.transform.SetParent(parent, false);
            vein.transform.localPosition = localPos;
            vein.transform.localRotation = localRot;
            BuildOreVeinContents(vein, prefabPath, displayName, hits, yieldOre, bonusCoins, glow);
        }

        private static void BuildOreVeinContents(
            GameObject vein, string prefabPath, string displayName, int hits, int yieldOre, int bonusCoins, Color glow)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject vis = null;
            if (src != null)
            {
                vis = Object.Instantiate(src, vein.transform, false);
                vis.name = "OreVisual";
                Collider[] cols = vis.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Object.DestroyImmediate(cols[i]);
                UrpMaterialConverter.EnsureUrpMaterials(vis, null);

                Bounds b = SpatialPlacementUtility.MeasureRendererBounds(vis);
                if (b.size.y > 0.01f)
                {
                    float targetH = 1.45f;
                    vis.transform.localScale *= (targetH / b.size.y);
                }
                Bounds fitted = SpatialPlacementUtility.MeasureRendererBounds(vis);
                vis.transform.position += new Vector3(
                    vein.transform.position.x - fitted.center.x,
                    vein.transform.position.y - fitted.min.y,
                    vein.transform.position.z - fitted.center.z);
            }
            else
            {
                vis = new GameObject("OreVisual");
                vis.transform.SetParent(vein.transform, false);
                CreateVisualBox(vis.transform, "RockBase", new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.9f, 1.0f), null);
            }

            Light lt = vein.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = glow;
            lt.range = 4.2f;
            lt.intensity = 1.2f;
            lt.shadows = LightShadows.None;

            SphereCollider col = vein.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 1.25f;

            IronOreNode node = vein.AddComponent<IronOreNode>();
            node.Configure(displayName, hits, yieldOre, bonusCoins, glow);
        }

        private static void SpawnMangoTree(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            string name, float x, float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            if (y < 0.8f) return;

            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = new Vector3(x, y, z);
            tree.transform.rotation = Quaternion.Euler(0f, (x * 17f + z * 31f) % 360f, 0f);

            Material barkMat = GetOrCreateSimpleUrpMat("LS_MangoBark", new Color(0.38f, 0.24f, 0.13f), 0.18f);
            Material leafMat = GetOrCreateSimpleUrpMat("LS_MangoLeaf", new Color(0.14f, 0.46f, 0.16f), 0.25f);
            Material mangoMat = GetOrCreateSimpleUrpMat("LS_MangoFruit", new Color(1.0f, 0.58f, 0.08f), 0.58f, new Color(0.35f, 0.14f, 0.02f));

            // Trunk & Forked Branches
            CreateVisualCylinder(tree.transform, "Trunk", new Vector3(0f, 1.25f, 0f), new Vector3(0.36f, 1.30f, 0.36f), Quaternion.identity, barkMat);
            CreateVisualCylinder(tree.transform, "BranchA", new Vector3(0.45f, 2.35f, 0.22f), new Vector3(0.18f, 0.72f, 0.18f), Quaternion.Euler(18f, 0f, -38f), barkMat);
            CreateVisualCylinder(tree.transform, "BranchB", new Vector3(-0.42f, 2.30f, -0.20f), new Vector3(0.18f, 0.68f, 0.18f), Quaternion.Euler(-16f, 0f, 36f), barkMat);
            CreateVisualCylinder(tree.transform, "BranchC", new Vector3(0.08f, 2.45f, -0.42f), new Vector3(0.16f, 0.65f, 0.16f), Quaternion.Euler(-35f, 0f, -10f), barkMat);

            // Lush Rounded Tropical Canopy
            CreateVisualSphere(tree.transform, "CanopyCore", new Vector3(0f, 3.25f, 0f), new Vector3(2.85f, 1.85f, 2.85f), leafMat);
            CreateVisualSphere(tree.transform, "CanopyL", new Vector3(-0.95f, 2.95f, 0.45f), new Vector3(1.85f, 1.45f, 1.85f), leafMat);
            CreateVisualSphere(tree.transform, "CanopyR", new Vector3(0.95f, 2.95f, -0.35f), new Vector3(1.90f, 1.45f, 1.90f), leafMat);
            CreateVisualSphere(tree.transform, "CanopyTop", new Vector3(0.15f, 3.85f, 0.10f), new Vector3(1.95f, 1.35f, 1.95f), leafMat);

            // Hanging Ripe Golden-Orange Mangoes
            GameObject fruitsRoot = new GameObject("MangoFruits");
            fruitsRoot.transform.SetParent(tree.transform, false);
            Vector3[] fruitSpots =
            {
                new Vector3( 0.85f, 2.28f,  0.42f),
                new Vector3(-0.78f, 2.18f,  0.55f),
                new Vector3( 0.55f, 2.22f, -0.82f),
                new Vector3(-0.88f, 2.30f, -0.42f),
                new Vector3( 0.10f, 2.34f,  0.92f)
            };
            for (int i = 0; i < fruitSpots.Length; i++)
            {
                GameObject mango = CreateVisualSphere(fruitsRoot.transform, $"Mango_{i + 1}", fruitSpots[i], new Vector3(0.24f, 0.34f, 0.24f), mangoMat);
                mango.transform.localRotation = Quaternion.Euler(12f, i * 72f, 10f);
            }

            CapsuleCollider cap = tree.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.6f, 0f);
            cap.radius = 0.85f;
            cap.height = 3.4f;

            MangoTreeInteractable mt = tree.AddComponent<MangoTreeInteractable>();
            mt.Configure(fruitsRoot.transform, yieldCount: 2);
            clearance.Reserve(tree.transform.position, 2.0f, name);
        }

        private static GameObject CreateVisualSphere(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material GetOrCreateSimpleUrpMat(string name, Color color, float smoothness, Color? emission = null)
        {
            UrpMaterialConverter.EnsureFolder(UrpMaterialConverter.GeneratedMatFolder);
            string path = $"{UrpMaterialConverter.GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = s;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SpawnQuestNpc(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette,
            string objName, string npcName, float x, float z, float yaw, NpcRoleStyle role,
            GameObject optionalPrefab, params ArchipelagoQuestId[] quests)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject npc = new GameObject(objName);
            npc.transform.SetParent(parent, false);
            npc.transform.position = new Vector3(x, y, z);
            npc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CapsuleCollider col = npc.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.45f;
            col.height = 1.85f;

            NpcCharacterVisual vis = npc.AddComponent<NpcCharacterVisual>();
            vis.Configure(role, optionalPrefab);
            UrpMaterialConverter.EnsureUrpMaterials(npc, null);
            ApplyIdleControllerToNpc(npc);

            NpcQuestGiver qg = npc.AddComponent<NpcQuestGiver>();
            qg.Configure(npcName, quests);
            clearance.Reserve(npc.transform.position, 1.5f, objName);
        }

        private static void SpawnMerchantStall(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette, GameObject optionalNpcPrefab, float x, float z, float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject stall = new GameObject("Merchant_TradingPost");
            stall.transform.SetParent(parent, false);
            stall.transform.position = new Vector3(x, y, z);
            stall.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Wooden counter, canopy posts & lantern
            CreateVisualBox(stall.transform, "StallCounter", new Vector3(0f, 0.55f, 0.8f), new Vector3(2.4f, 1.1f, 0.75f), palette.BridgeWood);
            CreateVisualBox(stall.transform, "PostL", new Vector3(-1.1f, 1.25f, 0.8f), new Vector3(0.14f, 2.5f, 0.14f), palette.DeskWood);
            CreateVisualBox(stall.transform, "PostR", new Vector3(1.1f, 1.25f, 0.8f), new Vector3(0.14f, 2.5f, 0.14f), palette.DeskWood);
            GameObject canopy = CreateVisualBox(stall.transform, "Canopy", new Vector3(0f, 2.45f, 0.45f), new Vector3(2.65f, 0.12f, 1.8f), palette.CanvasTarp);
            canopy.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Material lanternMat = palette.LighthouseSlots != null && palette.LighthouseSlots.Length > 4 ? palette.LighthouseSlots[4] : palette.FishBodyA;
            GameObject lantern = CreateVisualBox(stall.transform, "MerchantLantern", new Vector3(1.05f, 2.15f, 0.95f), new Vector3(0.18f, 0.24f, 0.18f), lanternMat);
            Light lt = lantern.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.80f, 0.35f);
            lt.range = 7.5f;
            lt.intensity = 2.0f;

            // Shopkeeper standing right behind the counter
            GameObject trader = new GameObject("NPC_MerchantPriya");
            trader.transform.SetParent(stall.transform, false);
            trader.transform.localPosition = Vector3.zero;

            CapsuleCollider col = trader.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.radius = 0.75f;
            col.height = 1.95f;

            NpcCharacterVisual vis = trader.AddComponent<NpcCharacterVisual>();
            vis.Configure(NpcRoleStyle.MerchantTrader, optionalNpcPrefab);
            UrpMaterialConverter.EnsureUrpMaterials(trader, null);
            ApplyIdleControllerToNpc(trader);

            NpcTrader nt = trader.AddComponent<NpcTrader>();
            nt.Configure("Merchant Nolant");
            clearance.Reserve(stall.transform.position, 2.6f, "Merchant_TradingPost");
        }

        private static void BuildDockPier(Transform parent, UrpMaterialConverter.MaterialPalette palette, string dockName, Vector3 pos, float yaw)
        {
            GameObject dock = new GameObject(dockName);
            dock.transform.SetParent(parent, false);
            dock.transform.position = pos;
            dock.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateVisualBox(dock.transform, "DockDeck", Vector3.zero, new Vector3(2.6f, 0.22f, 6.4f), palette.BridgeWood);
            float[] zPosts = { -2.6f, 0f, 2.6f };
            for (int i = 0; i < zPosts.Length; i++)
            {
                CreateVisualCylinder(dock.transform, $"PilingL_{i}", new Vector3(-1.15f, -0.55f, zPosts[i]), new Vector3(0.22f, 0.95f, 0.22f), Quaternion.identity, palette.DeskWood);
                CreateVisualCylinder(dock.transform, $"PilingR_{i}", new Vector3(1.15f, -0.55f, zPosts[i]), new Vector3(0.22f, 0.95f, 0.22f), Quaternion.identity, palette.DeskWood);
            }

            BoxCollider col = dock.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(2.6f, 0.26f, 6.4f);
        }

        private static void CreateArchipelagoCampfire(Transform parent, Terrain terrain, UrpMaterialConverter.MaterialPalette palette, string name, float x, float z)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject fire = new GameObject(name);
            fire.transform.SetParent(parent, false);
            fire.transform.position = new Vector3(x, y, z);

            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                GameObject st = CreateVisualBox(fire.transform, $"Stone_{i}", new Vector3(Mathf.Cos(a) * 0.55f, 0.08f, Mathf.Sin(a) * 0.55f),
                    new Vector3(0.28f, 0.18f, 0.24f), palette.RustMetal);
                st.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            }

            CreateVisualCylinder(fire.transform, "LogsA", new Vector3(0f, 0.09f, 0f), new Vector3(0.14f, 0.45f, 0.14f), Quaternion.Euler(0f, 20f, 82f), palette.DeskWood);
            CreateVisualCylinder(fire.transform, "LogsB", new Vector3(0f, 0.09f, 0f), new Vector3(0.14f, 0.45f, 0.14f), Quaternion.Euler(0f, 110f, 82f), palette.DeskWood);

            GameObject vfxRoot = new GameObject("FireEffects");
            vfxRoot.transform.SetParent(fire.transform, false);
            AttachFireParticleVFX(vfxRoot.transform, new Vector3(0f, 0.15f, 0f), 0.95f);

            Light lt = fire.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.58f, 0.18f);
            lt.range = 10f;
            lt.intensity = 2.6f;

            SphereCollider col = fire.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.35f, 0f);
            col.radius = 1.1f;

            CampfireInteractable cf = fire.AddComponent<CampfireInteractable>();
            cf.Configure(startLit: true, needsWood: false, vfxRoot: vfxRoot, lightRef: lt);
        }

        private static void SpawnFishingSpot(Transform parent, UrpMaterialConverter.MaterialPalette palette, string name, Vector3 pos)
        {
            GameObject spot = new GameObject(name);
            spot.transform.SetParent(parent, false);
            spot.transform.position = pos;

            GameObject bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobber.name = "FishingBobber";
            bobber.transform.SetParent(spot.transform, false);
            bobber.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            bobber.transform.localScale = new Vector3(0.32f, 0.36f, 0.32f);
            Object.DestroyImmediate(bobber.GetComponent<Collider>());
            Renderer r = bobber.GetComponent<Renderer>();
            Material bobberMat = palette.LighthouseSlots != null && palette.LighthouseSlots.Length > 4 ? palette.LighthouseSlots[4] : palette.FishBodyA;
            if (r != null) r.sharedMaterial = bobberMat;

            Light lt = spot.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(0.28f, 0.90f, 1f);
            lt.range = 4.5f;
            lt.intensity = 1.1f;

            SphereCollider col = spot.AddComponent<SphereCollider>();
            col.radius = 1.85f;
            spot.AddComponent<FishingSpot>();
        }

        private static void SpawnIronFurnaceStation(Transform parent, Terrain terrain, UrpMaterialConverter.MaterialPalette palette, float x, float z, float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject root = new GameObject("IronFurnace_Station");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, y, z);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Ghost Outline (shown until built)
            GameObject ghost = new GameObject("FurnaceGhost");
            ghost.transform.SetParent(root.transform, false);
            CreateVisualBox(ghost.transform, "GhostBase", new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.5f, 1.6f), palette.RustMetal);
            CreateVisualCylinder(ghost.transform, "GhostChimney", new Vector3(0f, 2.0f, -0.25f), new Vector3(0.55f, 0.8f, 0.55f), Quaternion.identity, palette.RustMetal);

            // Built Blast Furnace + Chimney + Anvil
            GameObject built = new GameObject("FurnaceBuilt");
            built.transform.SetParent(root.transform, false);
            Material glowMat = palette.LighthouseSlots != null && palette.LighthouseSlots.Length > 4 ? palette.LighthouseSlots[4] : palette.FishBodyA;
            CreateVisualBox(built.transform, "Hearth", new Vector3(0f, 0.72f, 0f), new Vector3(1.85f, 1.45f, 1.65f), palette.RustMetal);
            CreateVisualBox(built.transform, "CrucibleGlow", new Vector3(0f, 0.52f, 0.78f), new Vector3(0.75f, 0.58f, 0.16f), glowMat);
            CreateVisualCylinder(built.transform, "Chimney", new Vector3(0f, 2.10f, -0.25f), new Vector3(0.55f, 0.9f, 0.55f), Quaternion.identity, palette.GeneratorMetal);
            CreateVisualBox(built.transform, "Anvil", new Vector3(1.45f, 0.42f, 0.2f), new Vector3(0.68f, 0.52f, 0.36f), palette.GeneratorMetal);

            GameObject fireVfx = new GameObject("FurnaceFire");
            fireVfx.transform.SetParent(built.transform, false);
            AttachFireParticleVFX(fireVfx.transform, new Vector3(0f, 0.45f, 0.65f), 1.05f);
            AttachFireParticleVFX(fireVfx.transform, new Vector3(0f, 2.85f, -0.25f), 0.75f);

            Light lt = built.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.52f, 0.14f);
            lt.range = 10f;
            lt.intensity = 2.8f;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(2.4f, 1.9f, 2.2f);

            IronFurnaceStation station = root.AddComponent<IronFurnaceStation>();
            station.Configure(ghost, built, fireVfx, lt, builtByDefault: true);
        }

        private static void SpawnIronOreVein(
            Transform parent, Terrain terrain, UrpMaterialConverter.MaterialPalette palette,
            string name, float x, float z, float yaw, string prefabPath, string displayName, int bonusCoins, Color glow)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject vein = new GameObject(name);
            vein.transform.SetParent(parent, false);
            vein.transform.position = new Vector3(x, y, z);
            vein.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            BuildOreVeinContents(vein, prefabPath, displayName, hits: 3, yieldOre: 2, bonusCoins: bonusCoins, glow: glow);
        }

        private static Vector3 BuildAnimalIslandMountainsAndCave(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            const string MineBase = "Assets/Mine/Prefabs/Base/";
            const string MineRocks = "Assets/Mine/Prefabs/Rocks/";

            GameObject root = new GameObject("AnimalIsland_MountainsAndCave");
            root.transform.SetParent(parent, false);

            // Craggy rocky boulders crowning the 3 sculpted mountain peaks (-135,135), (-144,104), (-104,143)
            (float x, float z, float scale, float yaw)[] mountainCrags =
            {
                (-135f, 135f, 2.6f,  25f),
                (-139f, 131f, 2.1f, 110f),
                (-130f, 139f, 2.0f, 210f),
                (-144f, 104f, 2.3f,  55f),
                (-141f, 112f, 1.8f, 145f),
                (-104f, 143f, 2.4f,  80f),
                (-111f, 141f, 1.9f, 295f),
                (-122f, 138f, 2.2f,  15f)
            };
            for (int i = 0; i < mountainCrags.Length; i++)
            {
                var c = mountainCrags[i];
                float cy = SpatialPlacementUtility.SampleSurfaceY(terrain, c.x, c.z);
                string rockPath = (i % 2 == 0) ? (MineRocks + "Rock2.prefab") : (MineRocks + "Rock1.prefab");
                GameObject crag = PlaceMinePiece(rockPath, root.transform, $"MountainCrag_{i + 1}",
                    new Vector3(c.x, cy + 0.6f, c.z), Quaternion.Euler(0f, c.yaw, 0f), Vector3.one * c.scale, addMeshCollider: true);
                if (crag != null) crag.transform.position = new Vector3(c.x, cy + 0.6f, c.z);
            }

            // Tiger Cave nestled against the NW mountain base at (-118, +118) facing SE (+X, -Z) toward the meadow
            float caveY = SpatialPlacementUtility.SampleSurfaceY(terrain, -118f, 118f);
            GameObject cave = new GameObject("Tiger_MountainCave");
            cave.transform.SetParent(root.transform, false);
            cave.transform.position = new Vector3(-118f, caveY, 118f);
            cave.transform.rotation = Quaternion.Euler(0f, -45f, 0f); // +Z points NW (-X, +Z) into the mountain

            // Wide rocky cavern interior (scaled 0.85 -> ~5.3m wide, 4.5m tall, 10.2m deep)
            PlaceMinePiece(MineBase + "Tunnel3.prefab", cave.transform, "TigerCave_CavernShell",
                new Vector3(0f, 0.05f, 5.1f), Quaternion.identity, Vector3.one * 0.85f, addMeshCollider: true);

            // Natural rock boulders pushed strictly outside the 5.3m cavern walls so the Tiger never clips or gets pinned
            Vector3[] caveRocks =
            {
                new Vector3(-5.5f, 1.3f,  1.4f),
                new Vector3( 5.5f, 1.3f,  1.4f),
                new Vector3(-5.8f, 1.5f,  5.6f),
                new Vector3( 5.8f, 1.5f,  5.6f),
                new Vector3( 0.0f, 5.4f,  2.0f),
                new Vector3(-1.8f, 5.4f,  5.6f),
                new Vector3( 1.8f, 5.4f,  5.6f),
                new Vector3(-2.4f, 1.6f, 11.8f),
                new Vector3( 0.0f, 1.9f, 12.1f),
                new Vector3( 2.4f, 1.6f, 11.8f),
                new Vector3( 0.0f, 4.3f, 11.5f)
            };
            for (int i = 0; i < caveRocks.Length; i++)
            {
                string rp = (i % 3 == 0) ? (MineRocks + "Rock1.prefab") : (MineRocks + "Rock2.prefab");
                PlaceMinePiece(rp, cave.transform, $"TigerCave_Rock_{i + 1}",
                    caveRocks[i], Quaternion.Euler(i * 12f, i * 52f, 0f), Vector3.one * 1.15f, addMeshCollider: true);
            }

            // Atmospheric torch light at cave mouth (shadows disabled for smooth URP frame rate)
            GameObject caveTorch = new GameObject("TigerCave_MouthLight");
            caveTorch.transform.SetParent(cave.transform, false);
            caveTorch.transform.localPosition = new Vector3(2.2f, 1.8f, 0.4f);
            Light lt = caveTorch.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.54f, 0.22f);
            lt.range = 11f;
            lt.intensity = 2.6f;
            lt.shadows = LightShadows.None;

            Vector3 tigerWorld = cave.transform.TransformPoint(new Vector3(0f, 0.05f, 2.8f));
            tigerWorld.y = SpatialPlacementUtility.SampleSurfaceY(terrain, tigerWorld.x, tigerWorld.z);
            clearance.Reserve(new Vector3(-121f, caveY, 121f), 9.5f, "Tiger_MountainCave");
            return tigerWorld;
        }

        private static void SpawnWildAnimal(
            Transform parent, Terrain terrain, AnimalSpecies species, float x, float z,
            Vector3 zoneCenter, float leashRad, GameObject optionalPrefab, int index, bool stayInCave = false)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject go = new GameObject($"Wild_{species}_{index}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, stayInCave ? 135f : Random.Range(0f, 360f), 0f);

            WildAnimalAI ai = go.AddComponent<WildAnimalAI>();
            ai.Configure(species, zoneCenter, leashRad, optionalPrefab, stayInCave);
            UrpMaterialConverter.EnsureUrpMaterials(go, null);
        }

        private static void ScatterArchipelagoFoliage(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance, UrpMaterialConverter.MaterialPalette palette,
            float cx, float cz, float spread, int treeCount, bool includeChoppable)
        {
            for (int i = 0; i < treeCount; i++)
            {
                float ang = (i / (float)Mathf.Max(1, treeCount)) * Mathf.PI * 2f + 0.35f;
                float dist = spread * (0.45f + (i % 3) * 0.18f);
                float px = cx + Mathf.Cos(ang) * dist;
                float pz = cz + Mathf.Sin(ang) * dist;
                if (clearance != null && clearance.HasOverlap(px, pz, 2.8f, out _)) continue;
                float y = SpatialPlacementUtility.SampleSurfaceY(terrain, px, pz);
                if (y < 0.9f) continue;

                string palmPath = YughuesPalms[i % YughuesPalms.Length];
                GameObject palm = SpatialPlacementUtility.PlaceGroundedModel(
                    palmPath, parent, $"ArchPalm_{Mathf.RoundToInt(cx)}_{i}", null, px, pz, i * 67f,
                    targetHeight: 6.4f, sinkOffset: 0.12f, fallbackMat: palette.YughuesPalm);
                if (palm != null)
                {
                    UrpMaterialConverter.ApplySlotMaterials(palm, new[] { palette.YughuesPalm });
                }
                if (palm != null && includeChoppable && (i % 2 == 0))
                {
                    CapsuleCollider cap = palm.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 1.8f, 0f);
                    cap.radius = 0.65f;
                    cap.height = 4.0f;
                    palm.AddComponent<ChoppableTree>();
                }
            }
        }
    }
}
#endif
