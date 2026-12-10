#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Gamora.LastSignal.EditorTools
{
    /// <summary>
    /// Idempotent builder for Dragon's Rest Island (+112, +112) and the interconnected 5-floor
    /// subterranean Decrepit Dungeon powered by Decrepit Dungeon LITE prefabs & DragonGoldPile PBR materials.
    /// Every staircase steps cleanly along +Z into the next room's front doorway with zero ceiling obstruction.
    /// </summary>
    public static class DungeonIslandBuilder
    {
        private const string DungeonBase = "Assets/Decrepit Dungeon LITE/Prefabs/";
        private const string GoldMatPath = "Assets/Art/DragonGoldPile/Materials & Textures/_GoldPile.mat";

        public static void BuildDragonsRestIslandOnly(
            Transform parent, Terrain terrain, SpatialPlacementUtility.ClearanceTracker clearance,
            UrpMaterialConverter.MaterialPalette palette)
        {
            if (parent == null) return;
            Transform old = parent.Find("DragonsRest_IslandSurface");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject root = new GameObject("DragonsRest_IslandSurface");
            root.transform.SetParent(parent, false);

            BuildDragonDock(root.transform, palette, new Vector3(82.5f, 0.35f, 82.5f), -135f);

            const string MineRocks = "Assets/Mine/Prefabs/Rocks/";
            (float x, float z, float s, float yaw)[] crags =
            {
                (130f, 130f, 2.7f, 25f), (123f, 136f, 2.2f, 110f),
                (102f, 136f, 2.3f, 55f), (138f, 118f, 2.1f, 210f),
                (116f, 134f, 2.0f, 300f)
            };
            for (int i = 0; i < crags.Length; i++)
            {
                var c = crags[i];
                float cy = SpatialPlacementUtility.SampleSurfaceY(terrain, c.x, c.z);
                string rp = (i % 2 == 0) ? (MineRocks + "Rock2.prefab") : (MineRocks + "Rock1.prefab");
                GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(rp);
                if (rockPrefab != null)
                {
                    GameObject rGo = Object.Instantiate(rockPrefab, root.transform, false);
                    rGo.name = $"DragonCliff_{i + 1}";
                    rGo.transform.position = new Vector3(c.x, cy + 0.5f, c.z);
                    rGo.transform.rotation = Quaternion.Euler(0f, c.yaw, 0f);
                    rGo.transform.localScale = Vector3.one * c.s;
                    UrpMaterialConverter.EnsureUrpMaterials(rGo, null);
                    rGo.isStatic = true;
                }
            }

            // Gentle URP atmospheric island torches & shrine glow (replaces legacy Built-in Fog.prefab that rendered magenta in URP!)
            CreateDungeonMistLantern(root.transform, terrain, 108f, 108f, new Color(0.28f, 0.85f, 0.95f));
            CreateDungeonMistLantern(root.transform, terrain, 114f, 114f, new Color(1f, 0.52f, 0.18f));

            BuildDragonTotemStatue(root.transform, terrain, new Vector3(101f, 0f, 108f), 140f);
            BuildDragonTotemStatue(root.transform, terrain, new Vector3(116f, 0f, 101f), -135f);

            float journalY = SpatialPlacementUtility.SampleSurfaceY(terrain, 104f, 102f);
            GameObject journal = new GameObject("Ancient_Research_Journal");
            journal.transform.SetParent(root.transform, false);
            journal.transform.position = new Vector3(104f, journalY, 102f);
            CreateLitBox(journal.transform, "CampTable", new Vector3(0f, 0.42f, 0f), new Vector3(0.95f, 0.84f, 0.65f), new Color(0.28f, 0.20f, 0.14f), addCol: true);
            CreateLitBox(journal.transform, "Book", new Vector3(0f, 0.88f, 0f), new Vector3(0.38f, 0.08f, 0.28f), new Color(0.85f, 0.72f, 0.34f), emissive: true);
            journal.AddComponent<AncientJournalInteractable>();

            CreateExpeditionCrate(root.transform, terrain, "DragonRest_MilitaryCrate", 97.5f, 99.5f, CrateCategory.MilitarySupply, ItemId.RifleAmmo);
            CreateExpeditionCrate(root.transform, terrain, "DragonRest_MedCrate", 108.5f, 96.5f, CrateCategory.Medical, ItemId.Medkit);

            SpawnSurfaceZombieZone(root.transform, "DragonsRest_CampPatrol", new Vector3(104f, SpatialPlacementUtility.SampleSurfaceY(terrain, 104f, 104f), 104f), 10.5f, 9.5f, 3);
            SpawnSurfaceZombieZone(root.transform, "DragonsRest_GateGuards", new Vector3(119f, SpatialPlacementUtility.SampleSurfaceY(terrain, 119f, 119f), 119f), 9.5f, 9.5f, 2);

            // Dungeon Surface Gatehouse seated squarely at courtyard edge (114, 114), facing SW (-135 deg) out onto the grass
            float gateY = SpatialPlacementUtility.SampleSurfaceY(terrain, 114f, 114f);
            GameObject gateRoot = new GameObject("DecrepitDungeon_SurfaceGatehouse");
            gateRoot.transform.SetParent(root.transform, false);
            gateRoot.transform.position = new Vector3(114f, gateY, 114f);
            gateRoot.transform.rotation = Quaternion.Euler(0f, -135f, 0f); // +Z faces SW straight into courtyard & player!

            GameObject archGo = PlaceDungeonPiece(DungeonBase + "Arches/Arch_A.prefab", gateRoot.transform, "GateArch", Vector3.zero, Quaternion.identity, Vector3.one * 1.45f, addCol: false);
            AlignWidestHorizontalAcrossX(archGo, gateY);
            GameObject doorwayGo = PlaceDungeonPiece(DungeonBase + "Doorways/Doorway_A.prefab", gateRoot.transform, "GateDoorway", new Vector3(0f, 0f, -0.45f), Quaternion.identity, Vector3.one * 1.45f, addCol: false);
            AlignWidestHorizontalAcrossX(doorwayGo, gateY);

            // Side stone buttresses flanking the archway so entrance feels built into the mountain
            Material rockMat = LoadDungeonMat("Stone_A.mat", new Color(0.24f, 0.23f, 0.24f));
            CreateStaticRoomSlab(gateRoot.transform, "ArchFlankL", new Vector3(-2.65f, 2.0f, -0.4f), new Vector3(1.6f, 4.4f, 2.2f), rockMat);
            CreateStaticRoomSlab(gateRoot.transform, "ArchFlankR", new Vector3(2.65f, 2.0f, -0.4f), new Vector3(1.6f, 4.4f, 2.2f), rockMat);
            CreateStaticRoomSlab(gateRoot.transform, "ArchBackBacking", new Vector3(0f, 2.0f, -1.35f), new Vector3(4.2f, 4.4f, 0.45f), rockMat);

            PlaceDungeonPiece(DungeonBase + "Props/Torch.prefab", gateRoot.transform, "GateTorchL", new Vector3(-2.0f, 1.8f, 0.9f), Quaternion.identity, Vector3.one, addCol: false, withLight: true);
            PlaceDungeonPiece(DungeonBase + "Props/Torch.prefab", gateRoot.transform, "GateTorchR", new Vector3(2.0f, 1.8f, 0.9f), Quaternion.identity, Vector3.one, addCol: false, withLight: true);

            // Sleek vertical glowing cyan-blue portal curtain tucked cleanly inside the front-facing archway
            GameObject portalObj = CreateLitBox(gateRoot.transform, "DungeonEntrance_Threshold", new Vector3(0f, 1.65f, 0.1f), new Vector3(2.4f, 3.2f, 0.35f), new Color(0.18f, 0.78f, 1f), emissive: true, addCol: true);
            BoxCollider pCol = portalObj.GetComponent<BoxCollider>();
            if (pCol != null)
            {
                pCol.isTrigger = true;
                pCol.size = new Vector3(1.25f, 1.15f, 5.5f); // Deep trigger slab spanning archway front & back
            }
            Light portalGlow = portalObj.AddComponent<Light>();
            portalGlow.type = LightType.Point;
            portalGlow.color = new Color(0.25f, 0.82f, 1f);
            portalGlow.range = 14f;
            portalGlow.intensity = 3.2f;
            portalGlow.shadows = LightShadows.None;
            DungeonEntrancePortal entrancePortal = portalObj.AddComponent<DungeonEntrancePortal>();
            entrancePortal.Configure(null, entering: true, customPrompt: "", fallbackDestObjName: "F1_EntrySpawnPoint");

            GameObject returnAnchor = new GameObject("DragonsRest_SurfaceReturnPoint");
            returnAnchor.transform.SetParent(root.transform, false);
            returnAnchor.transform.position = gateRoot.transform.TransformPoint(new Vector3(0f, 0.25f, 4.6f));
            returnAnchor.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

            GameObject dockEscapeAnchor = new GameObject("DragonsRest_ShoreEscapePoint");
            dockEscapeAnchor.transform.SetParent(root.transform, false);
            dockEscapeAnchor.transform.position = new Vector3(88f, SpatialPlacementUtility.SampleSurfaceY(terrain, 88f, 88f) + 0.3f, 88f);
            dockEscapeAnchor.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

            clearance?.Reserve(new Vector3(112f, gateY, 112f), 16f, "DragonsRest_MainComplex");
            SpawnDragonBoss(root.transform, "Boss_TerrorBringerDragon",
                new Vector3(101f, SpatialPlacementUtility.SampleSurfaceY(terrain, 101f, 99f), 99f), 215f,
                DragonSpeciesType.TerrorBringer, "TERRORBRINGER GUARDIAN", 420f, 3.8f, mainVaultBoss: false);
            WireDungeonPortals(parent, entrancePortal, returnAnchor.transform, dockEscapeAnchor.transform);
        }

        public static void BuildDecrepitDungeonOnly(Transform parent)
        {
            if (parent == null) return;
            Transform old = parent.Find("DecrepitDungeon_5Floors");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject dung = new GameObject("DecrepitDungeon_5Floors");
            dung.transform.SetParent(parent, false);
            Vector3 origin = new Vector3(420f, 40f, 120f);
            dung.transform.position = origin;

            Material stoneMat = LoadDungeonMat("Stone_A.mat", new Color(0.24f, 0.23f, 0.24f));
            Material brickMat = LoadDungeonMat("Bricks.mat", new Color(0.28f, 0.22f, 0.20f));
            Material goldMat = LoadOrBuildUrpGoldPileMat();

            // FLOOR 1 (y = 0, Z = 0..20): FORGOTTEN ENTRANCE
            BuildRoomShell(dung.transform, "Floor1_ForgottenEntrance", 1, new Vector3(0f, 0f, 10f), new Vector3(14f, 5.4f, 20f), stoneMat, brickMat, frontOpen: false, backOpen: true);
            PlaceDecrepitDecorForFloor(dung.transform, new Vector3(0f, 0f, 10f), 14f, 20f, includeArches: true, torchCount: 4);
            CreateExpeditionCrateLocal(dung.transform, "F1_SupplyCrate", new Vector3(-4.5f, 0f, 9f), CrateCategory.MilitarySupply, ItemId.RifleAmmo);
            SpawnDungeonZombieZone(dung.transform, "F1_EntranceZombies", origin + new Vector3(0f, 0.1f, 13.5f), 4.6f, 4.8f, 9.5f, 2);

            GameObject f1EntrySpawn = new GameObject("F1_EntrySpawnPoint");
            f1EntrySpawn.transform.SetParent(dung.transform, false);
            f1EntrySpawn.transform.localPosition = new Vector3(0f, 0.35f, 5.5f);

            GameObject f1ExitGate = CreateLitBox(dung.transform, "F1_ExitDoorPortal", new Vector3(0f, 1.5f, 0.6f), new Vector3(2.8f, 3.0f, 0.7f), new Color(0.20f, 0.78f, 1f), emissive: true, addCol: true);
            BoxCollider f1ExitCol = f1ExitGate.GetComponent<BoxCollider>();
            if (f1ExitCol != null) f1ExitCol.isTrigger = true;
            DungeonEntrancePortal f1ExitPortal = f1ExitGate.AddComponent<DungeonEntrancePortal>();
            f1ExitPortal.Configure(null, entering: false, fallbackDestObjName: "DragonsRest_SurfaceReturnPoint");

            // STAIRS 1 -> 2 (Z = 20..32, Y = 0 -> -6)
            BuildWalkableStairwell(dung.transform, "Stairs_F1_to_F2", new Vector3(0f, 0f, 20f), -6.0f, 12.0f, stoneMat, brickMat);

            // FLOOR 2 (y = -6, Z = 32..56): INFECTED CATACOMBS
            const float y2 = -6.0f;
            BuildRoomShell(dung.transform, "Floor2_InfectedCatacombs", 2, new Vector3(0f, y2, 44f), new Vector3(18f, 5.4f, 24f), stoneMat, brickMat, frontOpen: true, backOpen: true);
            PlaceDecrepitDecorForFloor(dung.transform, new Vector3(0f, y2, 44f), 18f, 24f, includeArches: true, torchCount: 4);
            PlaceDungeonPiece(DungeonBase + "Props/Hanging_Cage.prefab", dung.transform, "F2_Cage1", new Vector3(-4.5f, y2 + 3.4f, 42f), Quaternion.identity, Vector3.one, addCol: false);
            SpawnDungeonZombieZone(dung.transform, "F2_CatacombZombies", origin + new Vector3(0f, y2 + 0.1f, 43.5f), 6.2f, 7.5f, 10f, 4);
            SpawnDragonBoss(dung.transform, "Boss_NightmareDragon", new Vector3(4.5f, y2 + 0.08f, 46.5f), 195f,
                DragonSpeciesType.Nightmare, "NIGHTMARE CRYPT DRAKE", 300f, 2.7f, mainVaultBoss: false);

            // Illuminated Golden Key Pedestal clearly visible right along the path to the Locked Gate!
            CreateLitBox(dung.transform, "F2_KeyPedestal", new Vector3(-3.2f, y2 + 0.45f, 51.0f), new Vector3(0.95f, 0.90f, 0.95f), new Color(0.28f, 0.26f, 0.24f), addCol: true);
            CreateLitBox(dung.transform, "F2_KeyBeaconShaft", new Vector3(-3.2f, y2 + 2.4f, 51.0f), new Vector3(0.18f, 3.2f, 0.18f), new Color(1f, 0.85f, 0.25f), emissive: true, addCol: false);
            GameObject keyGo = PlaceDungeonPiece(DungeonBase + "Props/Dungeon_Key_Set.prefab", dung.transform, "F2_CatacombsKey", new Vector3(-3.2f, y2 + 1.18f, 51.0f), Quaternion.identity, Vector3.one * 3.0f, addCol: false, withLight: true);
            if (keyGo == null) keyGo = CreateLitBox(dung.transform, "F2_CatacombsKey", new Vector3(-3.2f, y2 + 1.18f, 51.0f), new Vector3(0.45f, 0.45f, 0.45f), new Color(1f, 0.82f, 0.2f), emissive: true);
            SphereCollider kc = keyGo.AddComponent<SphereCollider>(); kc.radius = 1.05f;
            keyGo.AddComponent<DungeonKeyPickup>();

            GameObject lockGate = CreateLitBox(dung.transform, "F2_LockedCatacombsGate", new Vector3(0f, y2 + 1.9f, 55.6f), new Vector3(5.0f, 3.8f, 0.5f), new Color(0.28f, 0.24f, 0.20f), addCol: true);
            PlaceDungeonPiece(DungeonBase + "Doors/Door_A.prefab", lockGate.transform, "DoorVisual", new Vector3(0f, -1.9f, 0f), Quaternion.identity, Vector3.one * 1.35f, addCol: false);
            lockGate.AddComponent<LockedDungeonGate>();

            // STAIRS 2 -> 3 (Z = 56..68, Y = -6 -> -12)
            BuildWalkableStairwell(dung.transform, "Stairs_F2_to_F3", new Vector3(0f, y2, 56f), -6.0f, 12.0f, stoneMat, brickMat);

            // FLOOR 3 (y = -12, Z = 68..94): HALL OF THE DEAD
            const float y3 = -12.0f;
            BuildRoomShell(dung.transform, "Floor3_HallOfTheDead", 3, new Vector3(0f, y3, 81f), new Vector3(22f, 5.8f, 26f), stoneMat, brickMat, frontOpen: true, backOpen: true);
            PlaceDecrepitDecorForFloor(dung.transform, new Vector3(0f, y3, 81f), 22f, 26f, includeArches: true, torchCount: 5);
            BuildFloorTrap(dung.transform, "F3_FlameTrapA", new Vector3(-3.0f, y3 + 0.08f, 77f));
            BuildFloorTrap(dung.transform, "F3_FlameTrapB", new Vector3(2.8f, y3 + 0.08f, 84f));
            CreateExpeditionCrateLocal(dung.transform, "F3_RareCrate", new Vector3(-7.5f, y3, 86f), CrateCategory.RareLoot, ItemId.RifleAmmo);
            SpawnDungeonZombieZone(dung.transform, "F3_HallZombies", origin + new Vector3(0f, y3 + 0.1f, 81f), 8.2f, 9.0f, 11f, 5);
            SpawnDragonBoss(dung.transform, "Boss_SoulEaterDragon", new Vector3(0f, y3 + 0.08f, 84.5f), 180f,
                DragonSpeciesType.SoulEater, "SOUL EATER ELDER DRAKE", 380f, 3.2f, mainVaultBoss: false);

            // STAIRS 3 -> 4 (Z = 94..108, Y = -12 -> -19)
            BuildWalkableStairwell(dung.transform, "Stairs_F3_to_F4", new Vector3(0f, y3, 94f), -7.0f, 14.0f, stoneMat, brickMat);

            // FLOOR 4 (y = -19, Z = 108..150): ANCIENT DRAGON CHAMBER
            const float y4 = -19.0f;
            BuildRoomShell(dung.transform, "Floor4_DragonChamber", 4, new Vector3(0f, y4, 129f), new Vector3(36f, 12.0f, 42f), stoneMat, brickMat, frontOpen: true, backOpen: true);
            PlaceDecrepitDecorForFloor(dung.transform, new Vector3(0f, y4, 129f), 36f, 42f, includeArches: false, torchCount: 8);

            for (int r = 0; r < 3; r++)
            {
                float pz = 118f + r * 10f;
                BuildStealthPillar(dung.transform, $"F4_StealthPillarL_{r + 1}", new Vector3(-8.5f, y4, pz), stoneMat);
                BuildStealthPillar(dung.transform, $"F4_StealthPillarR_{r + 1}", new Vector3(8.5f, y4, pz), stoneMat);
            }

            // Gold Treasure Hoard Mound (URP GoldPile PBR textures) + Sleeping Dragon coiled atop it
            GameObject goldMound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            goldMound.name = "DragonChamber_GoldPileMound";
            goldMound.transform.SetParent(dung.transform, false);
            goldMound.transform.localPosition = new Vector3(0f, y4 - 1.05f, 131f);
            goldMound.transform.localScale = new Vector3(13.5f, 2.4f, 13.5f);
            if (goldMat != null) goldMound.GetComponent<Renderer>().sharedMaterial = goldMat;

            Vector3[] sidePiles = { new Vector3(-6.2f, y4 - 0.35f, 126f), new Vector3(6.2f, y4 - 0.35f, 134f), new Vector3(-4.8f, y4 - 0.4f, 138f) };
            for (int gp = 0; gp < sidePiles.Length; gp++)
            {
                GameObject sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp.name = $"DragonChamber_GoldPileSide_{gp + 1}";
                sp.transform.SetParent(dung.transform, false);
                sp.transform.localPosition = sidePiles[gp];
                sp.transform.localScale = new Vector3(4.2f, 1.3f, 4.2f);
                if (goldMat != null) sp.GetComponent<Renderer>().sharedMaterial = goldMat;
            }

            SpawnDragonBoss(dung.transform, "Boss_SleepingDragon", new Vector3(0f, y4 + 0.14f, 131f), 180f,
                DragonSpeciesType.Usurper, "THE ANCIENT DRAGON (USURPER)", 650f, 4.8f, mainVaultBoss: true);

            // STAIRS 4 -> 5 (Z = 150..158, Y = -19 -> -22)
            BuildWalkableStairwell(dung.transform, "Stairs_F4_to_F5", new Vector3(0f, y4, 150f), -3.0f, 8.0f, stoneMat, brickMat);

            // Dragon-bound Seal across Vault Entrance until Ancient Dragon is slain
            GameObject sealGo = CreateLitBox(dung.transform, "Vault_DragonSealBarrier", new Vector3(0f, y4 + 2.2f, 149.8f),
                new Vector3(4.6f, 4.4f, 0.45f), new Color(1f, 0.42f, 0.12f), emissive: true, addCol: true);
            sealGo.GetComponent<Renderer>().sharedMaterial.color = new Color(1f, 0.44f, 0.12f, 0.85f);

            // FLOOR 5 (y = -22, Z = 158..178): GOLDEN TREASURE VAULT
            const float y5 = -22.0f;
            BuildRoomShell(dung.transform, "Floor5_GoldenTreasureVault", 5, new Vector3(0f, y5, 168f), new Vector3(20f, 7.6f, 20f), goldMat ?? stoneMat, brickMat, frontOpen: true, backOpen: false);

            GameObject vaultLightGo = new GameObject("Vault_GoldenChandelierLight");
            vaultLightGo.transform.SetParent(dung.transform, false);
            vaultLightGo.transform.localPosition = new Vector3(0f, y5 + 5.6f, 168f);
            Light vl = vaultLightGo.AddComponent<Light>();
            vl.type = LightType.Point;
            vl.color = new Color(1f, 0.82f, 0.28f);
            vl.range = 24f;
            vl.intensity = 3.8f;
            vl.shadows = LightShadows.None;

            GameObject chestGo = new GameObject("Ancient_GoldenTreasureChest");
            chestGo.transform.SetParent(dung.transform, false);
            chestGo.transform.localPosition = new Vector3(0f, y5 + 0.1f, 165.5f);
            CreateLitBox(chestGo.transform, "ChestPedestal", new Vector3(0f, 0.08f, 0f), new Vector3(2.4f, 0.16f, 1.8f), new Color(0.24f, 0.22f, 0.20f), addCol: true);
            CreateLitBox(chestGo.transform, "ChestBase", new Vector3(0f, 0.50f, 0f), new Vector3(1.55f, 0.78f, 0.95f), new Color(0.86f, 0.64f, 0.16f), emissive: false, addCol: true);
            CreateLitBox(chestGo.transform, "ChestGoldBand", new Vector3(0f, 0.52f, 0f), new Vector3(1.62f, 0.18f, 1.02f), new Color(1f, 0.84f, 0.26f), emissive: true);
            CreateLitBox(chestGo.transform, "ChestLid", new Vector3(0f, 1.00f, 0f), new Vector3(1.62f, 0.32f, 1.02f), new Color(1f, 0.78f, 0.22f), emissive: true);
            for (int c = 0; c < 4; c++)
            {
                float angle = c * 90f + 35f;
                Vector3 cOff = Quaternion.Euler(0f, angle, 0f) * new Vector3(1.15f, 0.18f, 0f);
                CreateLitBox(chestGo.transform, $"TreasureGoldBar_{c + 1}", cOff, new Vector3(0.36f, 0.12f, 0.18f), new Color(1f, 0.86f, 0.24f), emissive: true);
            }
            // Golden vault beacon column so player sees the small treasure straight down the stairs behind the fallen last dragon
            CreateLitBox(chestGo.transform, "Vault_TreasureBeacon", new Vector3(0f, 3.2f, 0f), new Vector3(0.16f, 5.2f, 0.16f), new Color(0.35f, 0.92f, 1f), emissive: true);
            BoxCollider chestCol = chestGo.AddComponent<BoxCollider>();
            chestCol.center = new Vector3(0f, 0.72f, 0f);
            chestCol.size = new Vector3(1.85f, 1.4f, 1.25f);
            AncientTreasureChest chestComp = chestGo.AddComponent<AncientTreasureChest>();

            AncientSignalCorePickup corePickup = AncientSignalCorePickup.SpawnAt(origin + new Vector3(0f, y5 + 1.18f, 165.5f));
            corePickup.transform.SetParent(dung.transform, true);
            corePickup.gameObject.SetActive(false);
            chestComp.BindCorePickup(corePickup);

            GameObject vaultEscapeDoor = CreateLitBox(dung.transform, "Vault_SecretEscapePortal", new Vector3(0f, y5 + 1.6f, 177.2f), new Vector3(2.8f, 3.2f, 0.8f), new Color(0.18f, 0.52f, 0.68f), emissive: true, addCol: true);
            BoxCollider vaultCol = vaultEscapeDoor.GetComponent<BoxCollider>();
            if (vaultCol != null) vaultCol.isTrigger = true;
            DungeonEntrancePortal vaultEscape = vaultEscapeDoor.AddComponent<DungeonEntrancePortal>();
            vaultEscape.Configure(null, entering: false, customPrompt: "Walk Through or [E] — Escape Vault to Dragon's Rest Shore", fallbackDestObjName: "DragonsRest_ShoreEscapePoint");

            Transform surfRoot = parent.Find("DragonsRest_IslandSurface");
            if (surfRoot != null)
            {
                DungeonEntrancePortal surfPortal = surfRoot.GetComponentInChildren<DungeonEntrancePortal>(true);
                Transform surfRet = surfRoot.Find("DragonsRest_SurfaceReturnPoint");
                Transform shoreEsc = surfRoot.Find("DragonsRest_ShoreEscapePoint");
                WireDungeonPortals(parent, surfPortal, surfRet, shoreEsc, f1ExitPortal, f1EntrySpawn.transform, vaultEscape);
            }
        }

        private static GameObject SpawnDragonBoss(
            Transform parent, string objName, Vector3 localPos, float yaw,
            DragonSpeciesType species, string title, float hp, float height, bool mainVaultBoss)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<DragonAwarenessSystem>();
            DragonController ctrl = go.AddComponent<DragonController>();
            string prefabPath = species switch
            {
                DragonSpeciesType.TerrorBringer => "Assets/FourEvilDragonsHP/Prefab/DragonTerrorBringer/Purple.prefab",
                DragonSpeciesType.SoulEater => "Assets/FourEvilDragonsHP/Prefab/DragonSoulEater/Blue.prefab",
                DragonSpeciesType.Nightmare => "Assets/FourEvilDragonsHP/Prefab/DragonNightmare/DarkBlue.prefab",
                _ => "Assets/FourEvilDragonsHP/Prefab/DragonUsurper/Red.prefab"
            };
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            ctrl.ConfigureDragon(species, title, hp, height, mainVaultBoss, prefab);
            return go;
        }

        private static void WireDungeonPortals(
            Transform envParent, DungeonEntrancePortal surfPortal, Transform surfRet, Transform shoreEsc,
            DungeonEntrancePortal f1Exit = null, Transform f1EntrySpawn = null, DungeonEntrancePortal vaultEscape = null)
        {
            Transform dung = envParent.Find("DecrepitDungeon_5Floors");
            if (dung == null) return;

            if (f1Exit == null) f1Exit = dung.Find("F1_ExitDoorPortal")?.GetComponent<DungeonEntrancePortal>();
            if (f1EntrySpawn == null) f1EntrySpawn = dung.Find("F1_EntrySpawnPoint");
            if (vaultEscape == null) vaultEscape = dung.Find("Vault_SecretEscapePortal")?.GetComponent<DungeonEntrancePortal>();

            if (surfPortal != null && f1EntrySpawn != null) surfPortal.Configure(f1EntrySpawn, entering: true);
            if (f1Exit != null && surfRet != null) f1Exit.Configure(surfRet, entering: false);
            if (vaultEscape != null && shoreEsc != null) vaultEscape.Configure(shoreEsc, entering: false, customPrompt: "Escape Vault to Dragon's Rest Shore [E]");
        }

        private static void BuildRoomShell(
            Transform parent, string name, int floorIdx, Vector3 centerLocal, Vector3 size,
            Material floorMat, Material wallMat, bool frontOpen, bool backOpen)
        {
            GameObject room = new GameObject(name);
            room.transform.SetParent(parent, false);
            room.transform.localPosition = centerLocal;

            CreateStaticRoomSlab(room.transform, "FloorSlab", new Vector3(0f, -0.25f, 0f), new Vector3(size.x, 0.5f, size.z), floorMat);
            CreateStaticRoomSlab(room.transform, "CeilingSlab", new Vector3(0f, size.y, 0f), new Vector3(size.x, 0.5f, size.z), floorMat);
            CreateStaticRoomSlab(room.transform, "WallL", new Vector3(-size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.6f, size.y, size.z), wallMat);
            CreateStaticRoomSlab(room.transform, "WallR", new Vector3(size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.6f, size.y, size.z), wallMat);

            float doorW = 5.0f;
            float hw = (size.x - doorW) * 0.5f;
            float xOff = doorW * 0.5f + hw * 0.5f;

            if (frontOpen)
            {
                if (hw > 0.2f)
                {
                    CreateStaticRoomSlab(room.transform, "FrontWallL", new Vector3(-xOff, size.y * 0.5f, -size.z * 0.5f), new Vector3(hw, size.y, 0.6f), wallMat);
                    CreateStaticRoomSlab(room.transform, "FrontWallR", new Vector3(xOff, size.y * 0.5f, -size.z * 0.5f), new Vector3(hw, size.y, 0.6f), wallMat);
                }
            }
            else
            {
                CreateStaticRoomSlab(room.transform, "FrontWallSolid", new Vector3(0f, size.y * 0.5f, -size.z * 0.5f), new Vector3(size.x, size.y, 0.6f), wallMat);
            }

            if (backOpen)
            {
                if (hw > 0.2f)
                {
                    CreateStaticRoomSlab(room.transform, "BackWallL", new Vector3(-xOff, size.y * 0.5f, size.z * 0.5f), new Vector3(hw, size.y, 0.6f), wallMat);
                    CreateStaticRoomSlab(room.transform, "BackWallR", new Vector3(xOff, size.y * 0.5f, size.z * 0.5f), new Vector3(hw, size.y, 0.6f), wallMat);
                }
            }
            else
            {
                CreateStaticRoomSlab(room.transform, "BackWallSolid", new Vector3(0f, size.y * 0.5f, size.z * 0.5f), new Vector3(size.x, size.y, 0.6f), wallMat);
            }

            GameObject trig = new GameObject($"FloorZoneTrigger_{floorIdx}");
            trig.layer = 2; // Ignore Raycast
            trig.transform.SetParent(room.transform, false);
            trig.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            BoxCollider bc = trig.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(size.x - 1f, size.y - 0.5f, size.z - 1f);
            trig.AddComponent<DungeonFloorZoneTrigger>().Configure(floorIdx);
        }

        private static void BuildWalkableStairwell(Transform parent, string name, Vector3 startLocal, float deltaY, float forwardZ, Material floorMat, Material wallMat)
        {
            GameObject st = new GameObject(name);
            st.transform.SetParent(parent, false);
            st.transform.localPosition = startLocal;

            float length = Mathf.Sqrt(forwardZ * forwardZ + deltaY * deltaY);
            float pitchDeg = Mathf.Atan2(-deltaY, forwardZ) * Mathf.Rad2Deg;

            // Sloped walkable stone ramp
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "WalkableStairRamp";
            ramp.transform.SetParent(st.transform, false);
            ramp.transform.localPosition = new Vector3(0f, deltaY * 0.5f - 0.22f, forwardZ * 0.5f);
            ramp.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            ramp.transform.localScale = new Vector3(5.0f, 0.45f, length + 0.8f);
            if (floorMat != null) ramp.GetComponent<Renderer>().sharedMaterial = floorMat;
            UrpMaterialConverter.EnsureUrpMaterials(ramp, null);
            ramp.isStatic = true;

            // Sloped overhead roof so stairwell stays enclosed
            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "StairwellRoof";
            roof.transform.SetParent(st.transform, false);
            roof.transform.localPosition = new Vector3(0f, deltaY * 0.5f + 4.8f, forwardZ * 0.5f);
            roof.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            roof.transform.localScale = new Vector3(5.4f, 0.5f, length + 1.0f);
            if (floorMat != null) roof.GetComponent<Renderer>().sharedMaterial = floorMat;
            UrpMaterialConverter.EnsureUrpMaterials(roof, null);
            roof.isStatic = true;

            // Left & Right stairwell enclosure walls
            CreateStaticRoomSlab(st.transform, "StairWallL", new Vector3(-2.65f, deltaY * 0.5f + 2.2f, forwardZ * 0.5f), new Vector3(0.55f, Mathf.Abs(deltaY) + 6.0f, forwardZ + 0.8f), wallMat);
            CreateStaticRoomSlab(st.transform, "StairWallR", new Vector3(2.65f, deltaY * 0.5f + 2.2f, forwardZ * 0.5f), new Vector3(0.55f, Mathf.Abs(deltaY) + 6.0f, forwardZ + 0.8f), wallMat);

            // Torch midway down stairs
            PlaceDungeonPiece(DungeonBase + "Props/Torch.prefab", st.transform, "StairTorch", new Vector3(-2.1f, deltaY * 0.5f + 2.3f, forwardZ * 0.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, addCol: false, withLight: true);
        }

        private static void PlaceDecrepitDecorForFloor(Transform parent, Vector3 centerLocal, float width, float depth, bool includeArches, int torchCount)
        {
            float halfW = width * 0.5f - 1.2f;
            float halfD = depth * 0.5f - 2.0f;
            for (int i = 0; i < torchCount; i++)
            {
                bool left = (i % 2 == 0);
                float tz = Mathf.Lerp(centerLocal.z - halfD, centerLocal.z + halfD, (float)i / Mathf.Max(1, torchCount - 1));
                Vector3 tp = new Vector3(left ? -halfW : halfW, centerLocal.y + 2.2f, tz);
                PlaceDungeonPiece(DungeonBase + "Props/Torch.prefab", parent, $"Torch_{i + 1}", tp, Quaternion.Euler(0f, left ? 90f : -90f, 0f), Vector3.one, addCol: false, withLight: true);
            }

            if (includeArches)
            {
                PlaceDungeonPiece(DungeonBase + "Arches/Arch_B.prefab", parent, "InteriorArch", new Vector3(0f, centerLocal.y, centerLocal.z), Quaternion.identity, Vector3.one * 1.35f, addCol: false);
                PlaceDungeonPiece(DungeonBase + "Props/Barrel.prefab", parent, "BarrelDecor", new Vector3(halfW - 0.8f, centerLocal.y, centerLocal.z - 2.5f), Quaternion.identity, Vector3.one, addCol: true);
            }
        }

        private static void BuildStealthPillar(Transform parent, string name, Vector3 localPos, Material mat)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos + new Vector3(0f, 5.5f, 0f);
            p.transform.localScale = new Vector3(2.4f, 11.5f, 2.4f);
            if (mat != null) p.GetComponent<Renderer>().sharedMaterial = mat;
            UrpMaterialConverter.EnsureUrpMaterials(p, null);
            p.isStatic = true;
            PlaceDungeonPiece(DungeonBase + "Pillars/Pillar_A.prefab", parent, name + "_Deco", localPos, Quaternion.identity, Vector3.one * 1.6f, addCol: false);
        }

        private static void BuildFloorTrap(Transform parent, string name, Vector3 localPos)
        {
            GameObject trap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trap.name = name;
            trap.transform.SetParent(parent, false);
            trap.transform.localPosition = localPos;
            trap.transform.localScale = new Vector3(2.6f, 0.16f, 2.6f);
            BoxCollider bc = trap.GetComponent<BoxCollider>();
            bc.isTrigger = true;
            trap.AddComponent<DungeonTrapHazard>();
        }

        private static void SpawnFourEvilDragonBosses(Transform dung, float y4)
        {
            // Main sleeping boss on gold mound
            Vector3[] seats =
            {
                new Vector3(0f, y4 + 0.14f, 131f),
                new Vector3(-9.5f, y4 + 0.2f, 124f),
                new Vector3(9.5f, y4 + 0.2f, 124f),
                new Vector3(0f, y4 + 0.25f, 140f)
            };
            float[] yaws = { 180f, 145f, -145f, 0f };
            float[] heights = { 5.4f, 3.6f, 3.6f, 3.9f };
            float[] hp = { 520f, 220f, 220f, 280f };

            for (int i = 0; i < 4; i++)
            {
                string path = FourEvilDragonFactory.BossPrefabPaths[i];
                string label = FourEvilDragonFactory.BossDisplayNames[i];
                string safeLabel = label.Replace(" ", "_");
                GameObject dragonGo = new GameObject(i == 0 ? "Boss_SleepingDragon" : $"Boss_Guardian_{safeLabel}");
                dragonGo.transform.SetParent(dung, false);
                dragonGo.transform.localPosition = seats[i];
                dragonGo.transform.localRotation = Quaternion.Euler(0f, yaws[i], 0f);

                DragonAwarenessSystem awareness = dragonGo.AddComponent<DragonAwarenessSystem>();
                DragonController dragonCtrl = dragonGo.AddComponent<DragonController>();
                dragonCtrl.BindPackVisual(path, heights[i], i == 0 ? "Boss_TerrorBringer" : $"Boss_{safeLabel}");
                dragonCtrl.ConfigureHealth(hp[i]);

                if (i > 0)
                {
                    awareness.AddAwareness(0.05f, seats[i]);
                }
            }
        }

        private static void BuildDragonTotemStatue(Transform parent, Terrain terrain, Vector3 xz, float yaw)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, xz.x, xz.z);
            GameObject totem = new GameObject("DragonTotemStatue");
            totem.transform.SetParent(parent, false);
            totem.transform.position = new Vector3(xz.x, y, xz.z);
            totem.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            CreateLitBox(totem.transform, "Pedestal", new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 1.6f, 1.8f), new Color(0.28f, 0.28f, 0.30f), addCol: true);
            CreateLitBox(totem.transform, "StoneWing", new Vector3(0f, 2.2f, 0f), new Vector3(2.6f, 1.4f, 0.5f), new Color(0.24f, 0.25f, 0.26f), addCol: true);
            CreateLitBox(totem.transform, "DragonCrest", new Vector3(0f, 2.6f, 0.4f), new Vector3(0.75f, 0.8f, 1.1f), new Color(0.32f, 0.22f, 0.18f), emissive: false);
        }

        private static void AlignWidestHorizontalAcrossX(GameObject go, float targetGroundY)
        {
            if (go == null) return;
            Bounds b = SpatialPlacementUtility.MeasureRendererBounds(go);
            // Measure in gateRoot space (local X vs local Z): make sure arch width runs along gateRoot.right, NOT forward!
            float projRight = Mathf.Abs(Vector3.Dot(b.size, go.transform.parent.right));
            float projFwd = Mathf.Abs(Vector3.Dot(b.size, go.transform.parent.forward));
            if (projFwd > projRight)
            {
                go.transform.localRotation *= Quaternion.Euler(0f, 90f, 0f);
                b = SpatialPlacementUtility.MeasureRendererBounds(go);
            }
            if (b.size.y > 0.01f)
            {
                go.transform.position += new Vector3(0f, targetGroundY - b.min.y, 0f);
            }
        }

        private static void CreateDungeonMistLantern(Transform parent, Terrain terrain, float x, float z, Color glow)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            GameObject lantern = new GameObject("DragonShrine_EmissiveMarker");
            lantern.transform.SetParent(parent, false);
            lantern.transform.position = new Vector3(x, y, z);
            CreateLitBox(lantern.transform, "PillarBase", new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 1.1f, 0.55f), new Color(0.24f, 0.24f, 0.26f), addCol: true);
            CreateLitBox(lantern.transform, "CrystalCore", new Vector3(0f, 1.32f, 0f), new Vector3(0.32f, 0.36f, 0.32f), glow, emissive: true);
            Light lt = lantern.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = glow;
            lt.range = 12f;
            lt.intensity = 2.2f;
            lt.shadows = LightShadows.None;
        }

        private static void BuildDragonDock(Transform parent, UrpMaterialConverter.MaterialPalette palette, Vector3 pos, float yaw)
        {
            GameObject dock = new GameObject("Dock_DragonsRest");
            dock.transform.SetParent(parent, false);
            dock.transform.position = pos;
            dock.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Material wood = palette != null && palette.DockPlank != null ? palette.DockPlank : LoadDungeonMat("Wood_A.mat", new Color(0.45f, 0.30f, 0.18f));
            CreateLitBox(dock.transform, "Deck", new Vector3(0f, 0.35f, 1.5f), new Vector3(3.0f, 0.25f, 7.5f), new Color(0.46f, 0.32f, 0.18f), addCol: true, overrideMat: wood);
        }

        private static GameObject PlaceDungeonPiece(string assetPath, Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale, bool addCol, bool withLight = false)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) return null;
            GameObject go = Object.Instantiate(src, parent, false);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            UrpMaterialConverter.EnsureUrpMaterials(go, null);

            if (!addCol)
            {
                Collider[] cols = go.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }
            else
            {
                go.isStatic = true;
            }

            if (withLight)
            {
                Light lt = go.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.58f, 0.18f);
                lt.range = 13f;
                lt.intensity = 2.6f;
                lt.shadows = LightShadows.None;
            }
            return go;
        }

        private static void CreateExpeditionCrate(Transform parent, Terrain terrain, string name, float x, float z, CrateCategory cat, ItemId item)
        {
            float y = SpatialPlacementUtility.SampleSurfaceY(terrain, x, z);
            CreateExpeditionCrateLocal(parent, name, new Vector3(x, y, z), cat, item);
        }

        private static void CreateExpeditionCrateLocal(Transform parent, string name, Vector3 localPos, CrateCategory cat, ItemId item)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            GameObject vis = CreateLitBox(go.transform, "CrateVisual", new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 1.1f), new Color(0.42f, 0.32f, 0.20f), addCol: false);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.55f, 0f);
            bc.size = new Vector3(1.15f, 1.15f, 1.15f);
            WoodenCrateInteractable wc = go.AddComponent<WoodenCrateInteractable>();
            wc.Configure(item, null, vis, directGrant: true, woodBonus: 1, medkitBonus: cat == CrateCategory.Medical ? 1 : 0);
            wc.SetCategory(cat);
        }

        private static void SpawnSurfaceZombieZone(Transform parent, string label, Vector3 worldPos, float radius, float aggro, int count)
        {
            GameObject go = new GameObject($"ZombieSpawner_{label}");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            ZombieZoneSpawner sp = go.AddComponent<ZombieZoneSpawner>();
            sp.SetIndoorDungeonMode(false);
            sp.Configure(label, radius, aggro, count, spawnImmediately: false);
        }

        private static void SpawnDungeonZombieZone(Transform parent, string label, Vector3 worldPos, float halfW, float halfD, float aggro, int count)
        {
            GameObject go = new GameObject($"ZombieSpawner_{label}");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            ZombieZoneSpawner sp = go.AddComponent<ZombieZoneSpawner>();
            sp.ConfigureDungeonRoom(label, halfW, halfD, aggro, count);
        }

        private static void CreateStaticRoomSlab(Transform parent, string name, Vector3 lp, Vector3 ls, Material mat)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent, false);
            b.transform.localPosition = lp;
            b.transform.localScale = ls;
            if (mat != null) b.GetComponent<Renderer>().sharedMaterial = mat;
            UrpMaterialConverter.EnsureUrpMaterials(b, null);
            b.isStatic = true;
        }

        private static GameObject CreateLitBox(Transform parent, string n, Vector3 lp, Vector3 ls, Color col, bool emissive = false, bool addCol = false, Material overrideMat = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            go.transform.localScale = ls;
            if (!addCol)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (overrideMat != null)
            {
                r.sharedMaterial = overrideMat;
            }
            else
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (emissive && m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col * 1.4f);
                }
                r.sharedMaterial = m;
            }
            return go;
        }

        private static Material LoadOrBuildUrpGoldPileMat()
        {
            const string outPath = "Assets/Art/Environment/GeneratedMaterials/LS_UrpGoldPile.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            if (existing != null) return existing;

            UrpMaterialConverter.EnsureFolder("Assets/Art/Environment/GeneratedMaterials");
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s) { name = "LS_UrpGoldPile" };

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/DragonGoldPile/Materials & Textures/GoldPile_basecolor.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/DragonGoldPile/Materials & Textures/GoldPile_normal.png");
            Texture2D metallic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/DragonGoldPile/Materials & Textures/GoldPile_metallic.png");

            if (albedo != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
            if (albedo != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", albedo);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
            }
            if (metallic != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", metallic);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.38f));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.78f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.68f);

            AssetDatabase.CreateAsset(m, outPath);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Material LoadDungeonMat(string matName, Color fallbackColor)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Decrepit Dungeon LITE/Materials/" + matName);
            if (m != null) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material fb = new Material(s);
            if (fb.HasProperty("_BaseColor")) fb.SetColor("_BaseColor", fallbackColor);
            if (fb.HasProperty("_Color")) fb.SetColor("_Color", fallbackColor);
            return fb;
        }
    }
}
#endif
