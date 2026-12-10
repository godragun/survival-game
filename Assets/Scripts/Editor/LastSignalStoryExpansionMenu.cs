#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Idempotent Unity Editor menu suite for building and validating the 6-Chapter Story Expansion
    /// ("LAST SIGNAL — Beyond the Lost Islands") onto the active scene without duplicating existing objects.
    /// </summary>
    public static class LastSignalStoryExpansionMenu
    {
        [MenuItem("LAST SIGNAL/BUILD STORY EXPANSION")]
        public static void BuildFullStoryExpansion()
        {
            ConvertFolderMaterialsToUrp("Assets/FourEvilDragonsHP/Materials");
            ConvertFolderMaterialsToUrp("Assets/Low Poly Guns");
            BuildAirplaneCrashCinematicMenu();
            BuildIronRidgeExpansionMenu();
            BuildDragonsRestIslandMenu();
            BuildDecrepitDungeonMenu();
            EnsureHunterNolantOnWilds();
            EnsureManagersAndSaveSystem();
            BindPlayerWeaponAndFishingPrefabs();
            FixNullParticleMaterialsInScene();
            LastSignalPcExporter.ApplyGameNameAndIcon();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            ValidateStoryProgressionMenu();
            Debug.Log("[LAST SIGNAL] Story Expansion build complete!");
        }

        public static void FixNullParticleMaterialsInScene()
        {
            Material softMat = ProceduralVfxFactory.GetSoftParticleMaterial();
            if (softMat == null) return;
            ParticleSystemRenderer[] psrs = Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < psrs.Length; i++)
            {
                ParticleSystemRenderer r = psrs[i];
                if (r == null) continue;
                if (r.sharedMaterial == null || r.sharedMaterial.shader == null || !r.sharedMaterial.shader.name.Contains("Universal"))
                {
                    r.sharedMaterial = softMat;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        public static void BindPlayerWeaponAndFishingPrefabs()
        {
            FirstPersonPlayerController player = Object.FindAnyObjectByType<FirstPersonPlayerController>(FindObjectsInactive.Include);
            FirearmController gun = Object.FindAnyObjectByType<FirearmController>(FindObjectsInactive.Include);
            if (gun == null && player != null)
            {
                gun = player.gameObject.AddComponent<FirearmController>();
            }
            if (gun != null)
            {
                gun.SetGunPrefabs(
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Guns/Models/Guns/sniper1/sniper1.fbx"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Guns/Models/Guns/assault3/assault3.fbx"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Guns/Models/Guns/shotgun1/shotgun1.fbx"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Guns/Models/Guns/pistol1/pistol1.fbx"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Low Poly Guns/Models/Guns/sniper1/sniper1.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Low Poly Guns/Models/Guns/assault3/assault3.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Low Poly Guns/Models/Guns/shotgun1/shotgun1.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Low Poly Guns/Models/Guns/pistol1/pistol1.mat"));
                EditorUtility.SetDirty(gun);
            }

            FishingRodController rod = Object.FindAnyObjectByType<FishingRodController>(FindObjectsInactive.Include);
            if (rod == null && player != null)
            {
                rod = player.gameObject.AddComponent<FishingRodController>();
            }
            if (rod != null)
            {
                rod.SetRodPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FishingRodController.DefaultFishingRodPrefabPath));
                EditorUtility.SetDirty(rod);
            }

            GameObject zombiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieEnemy.DefaultZombiePrefabPath);
            if (zombiePrefab != null)
            {
                ZombieZoneSpawner[] spawners = Object.FindObjectsByType<ZombieZoneSpawner>(FindObjectsInactive.Include);
                for (int i = 0; i < spawners.Length; i++)
                {
                    if (spawners[i] == null) continue;
                    var so = new SerializedObject(spawners[i]);
                    var prop = so.FindProperty("zombieVisualPrefab");
                    if (prop != null && prop.objectReferenceValue == null)
                    {
                        prop.objectReferenceValue = zombiePrefab;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        [MenuItem("LAST SIGNAL/BUILD AIRPLANE CRASH CINEMATIC")]
        public static void BuildAirplaneCrashCinematicMenu()
        {
            Transform managers = FindOrCreateRoot("Managers");
            AirplaneCrashDirector director = Object.FindAnyObjectByType<AirplaneCrashDirector>();
            if (director == null)
            {
                GameObject go = new GameObject("AirplaneCrashDirector");
                go.transform.SetParent(managers, false);
                director = go.AddComponent<AirplaneCrashDirector>();
            }

            GameObject zeroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Vehicles/ZeroFighter/Klareh Games/Zero/zero.prefab");
            if (zeroPrefab != null)
            {
                // Upgrade Zero Fighter materials to URP once in editor so runtime instances shine in URP
                GameObject tempCheck = Object.Instantiate(zeroPrefab);
                UrpMaterialConverter.EnsureUrpMaterials(tempCheck, null);
                Object.DestroyImmediate(tempCheck);
                director.SetZeroFighterPrefab(zeroPrefab);
            }

            RescueEndingDirector rescueDir = Object.FindAnyObjectByType<RescueEndingDirector>();
            if (rescueDir == null)
            {
                GameObject go = new GameObject("RescueEndingDirector");
                go.transform.SetParent(managers, false);
                rescueDir = go.AddComponent<RescueEndingDirector>();
            }
            ConvertRaptorHelicopterMaterialsToUrp();
            GameObject heliPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Raptor3D/MSH_N2/0_Prefabs/MSH_N2_Color_3_Prefab.prefab") ??
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Raptor3D/MSH_N2/0_Prefabs/MSH_N2_Color_2_Prefab.prefab") ??
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Raptor3D/MSH_N2/0_Prefabs/MSH_N2_LE_Prefab.prefab");
            if (heliPrefab != null)
            {
                rescueDir.SetHelicopterPrefab(heliPrefab);
            }
            Debug.Log("[LAST SIGNAL] Zero Fighter Airplane Crash & RTS Helicopter Rescue Ending directors ready.");
        }

        private static void ConvertRaptorHelicopterMaterialsToUrp()
        {
            ConvertFolderMaterialsToUrp("Assets/Raptor3D/MSH_N2/Materials");
        }

        public static void ConvertFolderMaterialsToUrp(string folderPath)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || !AssetDatabase.IsValidFolder(folderPath)) return;

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { folderPath });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                Texture albedo = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                if (albedo == null && mat.HasProperty("_BaseMap")) albedo = mat.GetTexture("_BaseMap");
                if (albedo == null)
                {
                    string matDir = System.IO.Path.GetDirectoryName(path)?.Replace("\\", "/");
                    if (!string.IsNullOrEmpty(matDir))
                    {
                        albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{matDir}/{mat.name}_diffuse.png");
                    }
                }
                Texture bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                if (bump == null)
                {
                    string matDir = System.IO.Path.GetDirectoryName(path)?.Replace("\\", "/");
                    if (!string.IsNullOrEmpty(matDir))
                    {
                        bump = AssetDatabase.LoadAssetAtPath<Texture2D>($"{matDir}/{mat.name}_normal.png");
                    }
                }
                Texture metallicMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
                Texture emissiveMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;

                if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                }

                if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (albedo != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                if (bump != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", bump);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (metallicMap != null && mat.HasProperty("_MetallicGlossMap"))
                {
                    mat.SetTexture("_MetallicGlossMap", metallicMap);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (emissiveMap != null && mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", emissiveMap);
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.42f);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("LAST SIGNAL/BUILD IRON RIDGE EXPANSION")]
        public static void BuildIronRidgeExpansionMenu()
        {
            Transform env = GameObject.Find("Archipelago_Expansion")?.transform ?? FindOrCreateRoot("Environment");
            Terrain terrain = Terrain.activeTerrain;

            // Ensure Weapon Crafting Bench beside Smith Nolant / Iron Furnace (+95.2, -91.8)
            Transform existingBench = GameObject.Find("IronRidge_WeaponCraftingBench")?.transform;
            if (existingBench == null)
            {
                float x = 95.2f, z = -91.8f;
                float y = terrain != null ? SpatialPlacementUtility.SampleSurfaceY(terrain, x, z) : 2.68f;
                GameObject bench = new GameObject("IronRidge_WeaponCraftingBench");
                bench.transform.SetParent(env, false);
                bench.transform.position = new Vector3(x, y, z);
                bench.transform.rotation = Quaternion.Euler(0f, -45f, 0f);

                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material wood = new Material(s); wood.color = new Color(0.36f, 0.22f, 0.12f);
                Material steel = new Material(s); steel.color = new Color(0.24f, 0.27f, 0.30f); steel.SetFloat("_Metallic", 0.85f);

                MakeBenchPart(bench.transform, "BenchTop", new Vector3(0f, 0.92f, 0f), new Vector3(2.1f, 0.14f, 1.0f), wood);
                MakeBenchPart(bench.transform, "LegsL", new Vector3(-0.85f, 0.45f, 0f), new Vector3(0.18f, 0.9f, 0.85f), wood);
                MakeBenchPart(bench.transform, "LegsR", new Vector3(0.85f, 0.45f, 0f), new Vector3(0.18f, 0.9f, 0.85f), wood);
                MakeBenchPart(bench.transform, "ViseAnvil", new Vector3(-0.55f, 1.08f, 0f), new Vector3(0.35f, 0.24f, 0.25f), steel);
                MakeBenchPart(bench.transform, "RifleBlueprint", new Vector3(0.25f, 1.02f, 0f), new Vector3(0.9f, 0.04f, 0.22f), steel);

                BoxCollider bc = bench.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.65f, 0f);
                bc.size = new Vector3(2.2f, 1.3f, 1.2f);
                bench.AddComponent<WeaponCraftingStation>();
            }
            Debug.Log("[LAST SIGNAL] Iron Ridge Weapon Crafting Bench ready.");
        }

        [MenuItem("LAST SIGNAL/BUILD DRAGON'S REST ISLAND")]
        public static void BuildDragonsRestIslandMenu()
        {
            Terrain terrain = SpatialPlacementUtility.CreateOrUpdateIslandTerrain(FindOrCreateRoot("Environment"));
            Transform arch = GameObject.Find("Archipelago_Expansion")?.transform ?? FindOrCreateRoot("Environment");
            UrpMaterialConverter.MaterialPalette palette = UrpMaterialConverter.BuildPalette();
            var clearance = new SpatialPlacementUtility.ClearanceTracker();
            DungeonIslandBuilder.BuildDragonsRestIslandOnly(arch, terrain, clearance, palette);
            Debug.Log("[LAST SIGNAL] Dragon's Rest Island built cleanly.");
        }

        [MenuItem("LAST SIGNAL/BUILD DECREPIT DUNGEON")]
        public static void BuildDecrepitDungeonMenu()
        {
            Transform arch = GameObject.Find("Archipelago_Expansion")?.transform ?? FindOrCreateRoot("Environment");
            DungeonIslandBuilder.BuildDecrepitDungeonOnly(arch);
            Debug.Log("[LAST SIGNAL] 5-Floor Decrepit Dungeon & Sleeping Dragon Vault built cleanly.");
        }

        [MenuItem("LAST SIGNAL/VALIDATE STORY PROGRESSION")]
        public static void ValidateStoryProgressionMenu()
        {
            int warnings = 0;
            void Check<T>(string label) where T : Object
            {
                if (Object.FindAnyObjectByType<T>() == null)
                {
                    Debug.LogWarning($"[VALIDATE STORY] Missing {label} ({typeof(T).Name})!");
                    warnings++;
                }
            }

            Check<FirstPersonPlayerController>("Player Controller");
            Check<InventorySystem>("Inventory System");
            Check<ObjectiveTracker>("Objective Tracker");
            Check<CampaignStoryManager>("Campaign Story Manager");
            Check<CampaignSaveManager>("Campaign Save Manager");
            Check<AirplaneCrashDirector>("Airplane Crash Director");
            Check<RescueEndingDirector>("Rescue Ending Director");
            Check<GeneratorStation>("Generator Station");
            Check<PowerCableNetwork>("Power Cable Network");
            Check<MilitaryRadioStation>("Military Radio Station");
            Check<IronFurnaceStation>("Iron Furnace Station");
            Check<WeaponCraftingStation>("Weapon Crafting Bench");
            Check<DungeonEntrancePortal>("Dungeon Entrance Portal");
            Check<DragonController>("Sleeping Dragon Boss");
            Check<AncientTreasureChest>("Ancient Treasure Chest");

            Debug.Log(warnings == 0
                ? "[VALIDATE STORY] ALL 15 campaign story systems present & wired cleanly!"
                : $"[VALIDATE STORY] Validation completed with {warnings} missing references.");
        }

        public static void EnsureHunterNolantOnWilds()
        {
            if (GameObject.Find("NPC_HunterNolant") != null) return;
            Transform arch = GameObject.Find("Archipelago_Expansion")?.transform ?? FindOrCreateRoot("Environment");
            Terrain terrain = Terrain.activeTerrain;

            float x = -87.2f, z = 91.5f;
            float y = terrain != null ? SpatialPlacementUtility.SampleSurfaceY(terrain, x, z) : 2.75f;
            GameObject hunter = new GameObject("NPC_HunterNolant");
            hunter.transform.SetParent(arch, false);
            hunter.transform.position = new Vector3(x, y, z);
            hunter.transform.rotation = Quaternion.Euler(0f, 125f, 0f);

            CapsuleCollider col = hunter.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.radius = 0.72f;
            col.height = 1.95f;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized NPC - Peasant Nolant/Prefabs/Peasant Nolant Green(Free Version).prefab");
            NpcCharacterVisual vis = hunter.AddComponent<NpcCharacterVisual>();
            vis.Configure(NpcRoleStyle.FisherOldSalt, prefab);
            UrpMaterialConverter.EnsureUrpMaterials(hunter, null);

            NpcQuestGiver qg = hunter.AddComponent<NpcQuestGiver>();
            qg.Configure("Hunter Nolant", ArchipelagoQuestId.HuntWildlifeContract);
        }

        public static void EnsureManagersAndSaveSystem()
        {
            Transform managers = FindOrCreateRoot("Managers");
            if (Object.FindAnyObjectByType<CampaignStoryManager>() == null)
            {
                GameObject go = new GameObject("CampaignStoryManager");
                go.transform.SetParent(managers, false);
                go.AddComponent<CampaignStoryManager>();
            }
            if (Object.FindAnyObjectByType<CampaignSaveManager>() == null)
            {
                GameObject go = new GameObject("CampaignSaveManager");
                go.transform.SetParent(managers, false);
                go.AddComponent<CampaignSaveManager>();
            }
            if (Object.FindAnyObjectByType<DungeonLevelManager>() == null)
            {
                GameObject go = new GameObject("DungeonLevelManager");
                go.transform.SetParent(managers, false);
                go.AddComponent<DungeonLevelManager>();
            }
        }

        private static Transform FindOrCreateRoot(string name)
        {
            GameObject g = GameObject.Find(name);
            if (g == null) g = new GameObject(name);
            return g.transform;
        }

        private static void MakeBenchPart(Transform p, string n, Vector3 lp, Vector3 ls, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = lp;
            go.transform.localScale = ls;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        }
    }
}
#endif
