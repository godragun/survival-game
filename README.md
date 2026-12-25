# LAST SIGNAL — The Final Transmission

**Unity Version:** `6000.6.11f1` (Unity 6) • **Render Pipeline:** URP • **Mode:** Single-player Offline PC  
**Team Zeus** • GAMORA Gaming Buildathon & Interactive Expo  
**Playable build:** zip `Last Signal.exe` from local `Builds/` (not shipped on GitHub — packs stay local)

<p align="center">
  <img src="Docs/readme/hero_island.jpg" alt="LAST SIGNAL archipelago overview" width="900"/>
</p>

<p align="center">
  <img src="Docs/readme/combat_zombies.jpg" alt="Infected quarantine combat" width="440"/>
  &nbsp;
  <img src="Docs/readme/combat_dungeon.jpg" alt="Dungeon infected fight" width="440"/>
</p>

<p align="center">
  <img src="Docs/readme/boss_dragon.jpg" alt="Four Evil Dragons boss fight" width="440"/>
  &nbsp;
  <img src="Docs/readme/boss_drake.jpg" alt="Drake / guardian fight" width="440"/>
</p>

<p align="center">
  <img src="Docs/readme/ending_rescue.jpg" alt="Helicopter rescue ending" width="700"/>
</p>

<p align="center">
  <img src="Docs/readme/inventory_ui.jpg" alt="Inventory, Equipment, and Signal Parts UI" width="700"/>
</p>

Stranded after a plane crash, restore the island’s power grid, forge Low Poly Guns weapons, sail and ride between islands, clear infected and the **Four Evil Dragons**, recover the **Ancient Signal Core**, and send the last radio signal home.

---

## 6-Chapter Campaign Progression
1. **Chapter 1 — The Crash**: Real-time Cinemachine airplane crash opening (`AirplaneCrashDirector`), beach wake-up, crash wreckage, emergency crates, `Survivor Log #1`, and meeting **Harbor Master Nolant**.
2. **Chapter 2 — The Forgotten Grid**: Multi-tier destructible supply crates (`WoodenCrateInteractable` & `LootDropController`), Quarantine Zone infected battles (`ZombieEnemy` + `ZombieZoneSpawner`), Fuse recovery, Generator repair, and Power Cable voltage mini-games.
3. **Chapter 3 — Iron Ridge: Forging Survival**: Sail South-East (`Survivor_Skiff` + mounted fishing rod `[F]`), collect the **Miner’s Pickaxe**, mine ore, smelt **Iron Ingots**, and craft the **Dragon Slayer** / Low Poly Guns loadout at **Smith Nolant’s Weapon Bench**.
4. **Chapter 4 — The Wilds: Nature’s Alliance**: Sail North-West with **Hunter Nolant**, collect eggs, hunt, evade the **Cave Tiger**, tame **Horses** (`[E]` / mango), mount/gallop, and use saddlebags.
5. **Chapter 5 — The Decrepit Dungeon**: Sail to **Dragon’s Rest**, descend 5 floors (infected catacombs → Hall of the Dead → **Four Evil Dragons** chamber via `FourEvilDragonFactory` / `DragonController`), shatter the vault seal, recover the **Ancient Signal Core**.
6. **Chapter 6 — The Last Signal**: Repair `MilitaryRadioStation`, transmit to 100%, lighthouse bloom + **Helicopter Rescue** (`RescueEndingDirector`).

---

## Controls
- **Move / Sprint / Jump**: `WASD` / `Left Shift` / `Space`
- **Interact / Mount / Board**: `[E]` (`[R]` horse mount/dismount)
- **Weapons & Tools**:
  - **`[1/2/3]` or `[Q]`**: Survival Sword styles (*Duelist*, *Berserker*, *Viper*)
  - **`[4]` or `[X]`**: Sword ↔ **Miner’s Pickaxe**
  - **`[5]`**: **Dragon Slayer** rifle
  - **`[6]` / `[7]` / `[8]`**: Pistol / Shotgun / Assault (`FirearmController` + Low Poly Guns)
  - **`[G]`**: Drop / Recall Sword • `LMB` fire/strike • `RMB` ADS/power • `[R]` reload
- **Survival**: `[H]` Medkit • `[K]` Eat • `[T]` Flashlight • `[F]` Fish (boat/shore)
- **Horse**: `[F]` Follow/Stay • `[B]`/`[N]` Saddlebags
- **Save / Load**: `[F5]` / `[F9]` • **Pause**: `[P]` / `[Esc]`

---

## Unity Editor Menu Tools
In Unity `6000.6.11f1`:
- `LAST SIGNAL > Rebuild & Save Full Scene`
- `LAST SIGNAL > BUILD STORY EXPANSION`
- `LAST SIGNAL > BUILD AIRPLANE CRASH CINEMATIC`
- `LAST SIGNAL > BUILD IRON RIDGE EXPANSION`
- `LAST SIGNAL > BUILD DRAGON'S REST ISLAND`
- `LAST SIGNAL > BUILD DECREPIT DUNGEON`
- `LAST SIGNAL > VALIDATE STORY PROGRESSION`

---

## Repo notes (what is / isn’t on GitHub)
- **Pushed:** C# gameplay code, scenes, generated URP materials, UI, README shots under `Docs/readme/`.
- **Not pushed (too heavy / local packs):** `Library/`, `Builds/`, videos (`.mp4`), zips, `Assets/FourEvilDragonsHP/`, `Assets/Low Poly Guns/`, and other large art packs listed in `.gitignore`. Reimport those packs locally, then run the LAST SIGNAL rebuild menus.

---

## Asset & Licence Audit Report
### Imported & Active Assets
- `Decrepit Dungeon LITE` — modular dungeon kit (URP via `UrpMaterialConverter`).
- `DragonGoldPile` / Four Evil Dragons HP (local) — boss chamber visuals.
- `Low Poly Guns` (local) — pistol / shotgun / assault / rifle viewmodels.
- `Boats - PolyPack`, `Low Poly Fish`, Island / palm / water packs, `Stylized NPC - Peasant Nolant`, Animals FREE, FREE Zombie Male, Mine, OfficialAssets (`Bridge`, `Crate`, `SM_Radio`, `PowerCable`).

### Missing / External Assets & Handled Implementation
- Large mesh packs stay local (see `.gitignore`). Gameplay still runs via procedural / factory fallbacks where needed (`DragonController`, `SwordMeshFactory`, `FourEvilDragonFactory`, `LowPolyGunVisual`).
- Airplane / rescue helicopter remain articulated URP cinematic rigs when full vehicle FBXs are absent.
