# LAST SIGNAL — GAMORA 2026 Buildathon

**Single-player offline 3D survival-adventure game** built in **Unity 6 (`6000.6.11f1`, Universal Render Pipeline)** for the **GAMORA 2026 Gaming Buildathon & Interactive Expo** (Software Engineering Student Association & IEEE Student Branch, University of Kelaniya).

> *"One Island. One Survivor. One Last Chance To Be Heard."*

---

## Core Gameplay & Features

- **100% Offline Single-Player:** No external APIs or internet connectivity required at runtime. Procedural offline SFX (`ProceduralSfx.cs`) + bundled wind, ocean wave, suspense music, and footstep audio clips.
- **Large Tropical Island (`240m × 240m` Sculpted Terrain):**
  - **West Beach Crash Site:** Wrecked survivor raft, lean-to tarp shelter, flickering campfire with Fire Particle VFX, and supply crates.
  - **Central Lagoon & Official Bridge:** Custom URP animated water shader (`LastSignal/URPWater`) with depth gradients, vertex waves, and shoreline surf foam rings spanned by the official `Bridge.fbx` with walkable deck and guardrails.
  - **East Settlement & Industrial Camp:** Wooden survivor cabins with porch torches, industrial diesel generator assembly, and sequential `Power_Cable` route climbing up to the **Radio Overlook** and **Lighthouse** cliff promontory.
  - **Living Tropical Sky & Marine Life:** Drifting 3D cumulus clouds (`CloudDrifter`), circling animated birds (`BirdFlockAgent`), swaying procedural palms, ambient fireflies, and underwater lagoon fish schools (`SeaFishSchool`), plus a full **Day-Night Cycle** (`DayNightCycle` + `AtmosphereDirector`).
- **Rideable Survivor Boat (`IslandBoatController` + `BoatInteractable`):**
  - Board the docked wooden skiff at the lagoon (`[E]`), steer across open water with bow-aligned physics, wake foam trails (`ProceduralVfxFactory.AttachBoatWakeTrail`), rudder tilt, shoreline tangent glide, and disembark (`[E]`) at any shore or dock.
- **Varied Zombie AI, Abilities & 4 Kill Finishes (`ZombieEnemy` + `ZombieZoneSpawner` + `ZombieFootIK`):**
  - Infected feature 4 distinct attack moves (`QuickSlashCombo`, `ShamblerLungeDive`, `BruteHeavySlam`, `BruteToxicRoar`), arterial & directional blood particle bursts, spreading crimson ground blood decals, and 4 randomized death collapse styles (`BackwardCollapse`, `FaceplantCrumple`, `SpinSideSweep`, `KneeDropCollapse`).
- **Ordered 5-Chapter GAMORA Storyline (`ObjectiveTracker` + `StoryZoneTrigger` + 5 Survivor Logs):**
  1. **Ch 1 — Stranded & First Light:** Wake on the Beach Crash Site, read Log #1, chop palms for Wood, break starter crates, and light a fire.
  2. **Ch 2 — Lagoon Crossing & Quarantine Zone:** Cross the grounded `Bridge.fbx` into the marked **Infected Quarantine Zones** (Ruins & North Trail), fight/evade zone-bound Zombies (`ZombieEnemy`), and open guarded crates.
  3. **Ch 3 — Powering the Grid:** Insert the `Fuse` at the Diesel Generator and connect all 4 sequential `Power_Cable` junctions (solving the **Power Relay Voltage Match Mini-Game** at the final relay).
  4. **Ch 4 — Restore Military Radio & Signal Lock:** Climb to the Radio Overlook, install `PowerCell` + `RadioModule` on `SM_Radio.fbx`, and align carrier frequency & phase in the **Signal Tuning Mini-Game**.
  5. **Ch 5 — Last Signal Sent:** Trigger the emerald rescue sky-beacon and view complete run stats (`VictoryPanel` + Replay).
- **Survival Vitals, Combat & Crafting (`PlayerHealth`, `SurvivalSwordController`, `BuildableStructure`):**
  - Health (`HP`), Sprint Stamina, and Oxygen (`O2`) bars on the HUD, with red hit-flash vignette, passive campfire warmth healing, and `[H]` Quick-Use **Medkits** looted from crates/zombies.
  - Swing (`Left-Click`) or throw (`G`) your 3D **Survival Sword** to chop **Choppable Trees**, smash crates, and defeat Infected (`ZombieEnemy` drop Wood/Medkits).
  - Build a **Wooden Cove Pier**, **Defensive Barricade**, **Lookout Watchtower**, and **Rescue Signal Bonfire** using chopped **Wood**.
- **Combat "Juice", URP VFX & Replay Randomization (`ProceduralVfxFactory`, `CrateLayoutShuffler`):**
  - Sword slash ribbon trail (`TrailRenderer`), micro-hitstop, directional camera recoil punch, crosshair hitmarker pop, sawdust/splinter puffs, crimson blood spray particles, electric cable arc bursts, and emerald/gold Victory rescue flare plume.
  - Per-run randomization across curated grounded `CrateLayoutShuffler` sockets and randomized `ZombieZoneSpawner` patrol offsets & variant rolls, paired with URP Bloom, Color Grading, and atmospheric dust/spore motes.
- **Official Fab Assets Integrated:**
  - `WoodenCrate` (`Crate.fbx`) — Break/open with `[E]` or `Left-Click` (plus a Relay-Locked Supply Cache) to reveal `Fuse`, `PowerCell`, `RadioModule`, `CableConnector`, `Wood`, and `Medkit` pickups.
  - `Bridge` (`Bridge.fbx`) — Grounded and aligned across the central water channel.
  - `PowerCable` (`Power_Cable_vgyiea1aw_Low.fbx`) — 4 sequential `PowerCableNode` junctions energizing from the Diesel Generator up to the Military Radio.
  - `MilitaryRadio` (`SM_Radio.fbx` + kit props) — Repair with `PowerCell` + `RadioModule` once powered, tune the rescue frequency mini-game, transmit `0% → 100%`, and trigger **Victory (`LAST SIGNAL SENT`)** with run summary & Replay.

---

## Controls

| Action | Key / Input |
|---|---|
| Move | `W A S D` / Arrow Keys |
| Sprint | `Left Shift` |
| Jump / Swim Up (in water) | `Space` |
| Swing Survival Sword (3-Hit Combo: Forehand / Backhand / Overhead) | `Left Click` |
| Power Strike Thrust (AoE Cone + Shockwave, costs Stamina) | `Right Click` |
| Throw / Recall Survival Sword | `G` |
| Quick-Heal with Medkit (+45 HP) | `H` |
| Toggle Survivor Flashlight | `T` |
| Board / Disembark Boat & Interact (`W/S` Throttle, `A/D` Steer, `Space` Coast) | `E` or `F` |
| Mini-Games (Tuning / Relays) | Mouse Drag/Click or `A/D`, `W/S`, `1/2/3`, `Space`, `Esc` |
| Pause / Resume | `P` (or `Esc` while paused) |
| Unlock / Re-lock Mouse Cursor | `Esc` / Click Game Window |

---

## Opening & Rebuilding in Unity (For Teammates)

1. Install **Unity `6000.6.11f1`** (URP).
2. Open the cloned repository folder in Unity Hub.
3. Open scene **`Assets/Scenes/LastSignal_Island.unity`**.
4. *(Optional)* To deterministically regenerate/validate the entire terrain, URP materials, grounding, and gameplay wiring at any time, click in the Unity top menu:
   **`LAST SIGNAL > Build Full Game Scene (Recommended)`**
5. Press **Play**!

---

## Project Structure (`My project/Assets/Scripts/`)

- `Core/` — `GameStateManager`, `InventorySystem`, `ItemId`, `ProceduralSfx`, `LastSignalIslandBuilder`, `OfficialAssetTag`, `BirdFlockAgent`, `CloudDrifter`, `LighthouseBeaconRotor`, `WaterSurfaceAnimator`
- `Player/` — `FirstPersonPlayerController`, `PlayerHealth`, `SurvivalSwordController`, `SwordMeshFactory`, `WorldSwordPickup`
- `Enemies/` — `ZombieEnemy`, `ZombieZoneSpawner`, `ZombieMeshFactory`
- `Interaction/` — `IInteractable`, `PlayerInteractor`, `CollectibleItem`, `SimpleInteractable`
- `Puzzles/` — `WoodenCrateInteractable`, `ChoppableTree`, `BuildableStructure`, `CampfireInteractable`, `SurvivorNoteInteractable`, `HazardZone`, `StoryZoneTrigger`
- `Radio/` — `GeneratorStation`, `PowerCableNetwork`, `PowerCableNode`, `MilitaryRadioStation`
- `UI/` — `GameHUD`, `ObjectiveTracker`, `MiniGameOverlayController`
- `Editor/` — `LastSignalFullSceneBuilder`, `SpatialPlacementUtility`, `UrpMaterialConverter`, `ProceduralIslandMeshes`, `EnvironmentBeautifier`, `OfficialMeshInstaller`, `LastSignalEditorMenu`

---

## Recommended Optional Free Assets & Excluded Large Packs (Unity Asset Store / Fab)

To keep this repository lightweight and fast for all teammates to clone/pull, all C# scripts, scenes, terrain, custom URP shaders, generated meshes/materials, `ProjectSettings`, `Packages`, and the **4 Official Buildathon Fab Assets** (`Assets/Art/OfficialAssets/`) are pushed directly here.

Large third-party environment texture/foliage packs (`FreeIslandCollection`, `YughuesFreePalmTrees`, `NVJOBWaterShaders`, `KenneyGLB`, `KenneyNatureKit`, `KenneyBoat`, `BoatsPolyPack`, `LowPolyFish`, `SimpleBoids`, `IslandAssetsURP`, `ZombieMale_AAB`, and Unity `Tutorials`/`SourceFiles`) are excluded via `.gitignore`. To restore the full environment visuals on another machine, add these free packs via **Unity Asset Store → Package Manager (`My Assets`)** or copy the `Assets/Art/` folders from the project drive, then click **`LAST SIGNAL > Build Full Game Scene (Recommended)`**:

1. **Free Island Collection** (Terrain Sand/Grass/Dirt/Cliff textures + Skybox) — Unity Asset Store (Free)
2. **Yughues Free Palm Trees** (`assetstore.unity.com` ID `13540`) — 5 tropical palm FBX variants
3. **#NVJOB Water Shaders V2** & **#NVJOB Simple Boids** (Island, Lighthouse, Flag, Ocean textures/audio, Fish/Bird flocks) — Unity Asset Store (Free)
4. **FREE Zombie Male AAB** (*Studio New Punch*, extracted under `Assets/Art/Characters/ZombieMale_AAB/`) — High-detail URP 3D Infected model powering `ZombieZoneSpawner` / `ZombieEnemy`.
5. **Alstra Infinite Boats LowPoly (`BoatsPolyPack`) / Kenney Watercraft & Nature Kit (`KenneyGLB`, `KenneyNatureKit`, `KenneyBoat`)** — Rideable `Wood_BoatV1.fbx` skiff and island environment props.
6. **LowPolyFish & Island Assets URP (`LowPolyFish`, `IslandAssetsURP`)** — Underwater lagoon fish schools and extra URP island rocks/foliage.
5. **Optional Extra Packs to Make It Even Better:**
   - **Survivor Camp & Shelter Props (FBX)** — Tents, canvas shelters, rusted oil drums, corrugated metal sheets, wooden crates/pallets, or a washed-up wooden boat/raft.
   - **3D Tropical Foliage, Bushes & Cliff Rocks (FBX)** — *Low Poly Tropical Island Lite* (ID `242437`), *Stylized Oasis* (ID `194606`), or *Toon Tropical Lite* (ID `421052`).
   - **Industrial Diesel Generator Model (FBX)** — Search Fab / Asset Store for *"Industrial Generator Free"* to swap onto the `Generator` object while keeping `GeneratorStation.cs` and `BoxCollider` attached.
   - **Survival Sword / Machete & Axe (FBX)** — Search Fab / Asset Store for *"Machete / Survival Knife Free"* to attach under `Player/CameraPivot/PlayerCamera/SwordPivot`.
   - **Animated Seagull / Tropical Bird Pack (FBX)** — Search Unity Asset Store for *"Living Birds"* (free) to swap onto `BirdFlockAgent` roots.

> **Important:** Keep all 4 required buildathon props (`Official_WoodenCrate_*`, `Official_PowerCable_Network`, `Official_Bridge`, `Official_MilitaryRadio`) intact and tagged with `OfficialAssetTag`.
