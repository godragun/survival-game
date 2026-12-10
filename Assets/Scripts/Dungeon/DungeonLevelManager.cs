using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Tracks subterranean Decrepit Dungeon exploration across Floors 1..5,
    /// manages fog/ambient mood indoors, Catacombs key unlocks, and updates GameHUD tactical floor/awareness readout.
    /// </summary>
    public class DungeonLevelManager : MonoBehaviour
    {
        public static DungeonLevelManager Instance { get; private set; }

        [SerializeField] private bool playerInsideDungeon;
        [SerializeField] private int currentFloor = 1;
        [SerializeField] private bool hasCatacombsKey;

        private GameHUD hud;
        private DragonAwarenessSystem dragonAwareness;
        private FirearmController firearm;

        private bool savedOutdoorFog;
        private Color savedFogColor;
        private float savedFogDensity;

        public bool IsPlayerInsideDungeon => playerInsideDungeon;
        public int CurrentFloor => currentFloor;
        public bool HasCatacombsKey => hasCatacombsKey;

        public static DungeonLevelManager EnsureInScene()
        {
            if (Instance != null) return Instance;
            DungeonLevelManager existing = FindAnyObjectByType<DungeonLevelManager>();
            if (existing != null) { Instance = existing; return existing; }

            GameObject go = new GameObject("DungeonLevelManager");
            return go.AddComponent<DungeonLevelManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static string GetFloorLabel(int floor) => floor switch
        {
            1 => "FLOOR 1 — FORGOTTEN ENTRANCE",
            2 => "FLOOR 2 — INFECTED CATACOMBS",
            3 => "FLOOR 3 — HALL OF THE DEAD",
            4 => "FLOOR 4 — ANCIENT DRAGON CHAMBER",
            5 => "FLOOR 5 — GOLDEN TREASURE VAULT",
            _ => "DECREPIT DUNGEON"
        };

        public void EnterDungeon()
        {
            if (playerInsideDungeon) return;
            playerInsideDungeon = true;
            currentFloor = 1;

            savedOutdoorFog = RenderSettings.fog;
            savedFogColor = RenderSettings.fogColor;
            savedFogDensity = RenderSettings.fogDensity;

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fogDensity = 0.022f;

            CampaignStoryManager.Instance?.NotifyDungeonEntered();
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"{GetFloorLabel(1)} — Keep quiet as you descend toward Floor 4!", 3.2f);
        }

        public void ExitDungeon()
        {
            if (!playerInsideDungeon) return;
            playerInsideDungeon = false;

            RenderSettings.fog = savedOutdoorFog;
            RenderSettings.fogColor = savedFogColor;
            RenderSettings.fogDensity = savedFogDensity;

            if (hud == null) hud = FindAnyObjectByType<GameHUD>();
            if (firearm == null) firearm = FindAnyObjectByType<FirearmController>();
            if (hud != null && (firearm == null || !firearm.IsRifleEquipped))
            {
                hud.SetTacticalStatus(string.Empty);
            }
        }

        public void SetCurrentFloor(int floor)
        {
            floor = Mathf.Clamp(floor, 1, 5);
            if (floor == currentFloor) return;
            currentFloor = floor;
            ProceduralSfx.PlayAtPoint("minigame_tick", Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.45f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(GetFloorLabel(currentFloor), 2.8f);
        }

        public void GrantCatacombsKey()
        {
            hasCatacombsKey = true;
            ProceduralSfx.PlayAtPoint("pickup", Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.75f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Collected Catacombs Key Set! Open the barred iron gate on Floor 2.", 3.0f);
        }

        private InventorySystem cachedInv;
        private float nextHudTick;
        private float nextEmberTick;

        private void Update()
        {
            if (!playerInsideDungeon) return;

            if (Time.unscaledTime >= nextEmberTick && currentFloor >= 3)
            {
                nextEmberTick = Time.unscaledTime + 2.2f;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    ProceduralVfxFactory.SpawnDungeonAmbientEmbers(cam.transform.position + cam.transform.forward * 5.5f);
                }
            }

            if (Time.unscaledTime < nextHudTick) return;
            nextHudTick = Time.unscaledTime + 0.18f;

            FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
            Transform dungRoot = GameObject.Find("DecrepitDungeon_5Floors")?.transform;
            if (pc != null && dungRoot != null)
            {
                float lz = pc.transform.position.z - dungRoot.position.z;
                int inferredFloor = lz >= 154f ? 5 : (lz >= 100f ? 4 : (lz >= 62f ? 3 : (lz >= 26f ? 2 : 1)));
                if (inferredFloor != currentFloor) SetCurrentFloor(inferredFloor);
            }

            if (hud == null) hud = FindAnyObjectByType<GameHUD>();
            if (firearm == null) firearm = FindAnyObjectByType<FirearmController>();
            if (dragonAwareness == null) dragonAwareness = FindAnyObjectByType<DragonAwarenessSystem>();
            if (cachedInv == null) cachedInv = FindAnyObjectByType<InventorySystem>();
            if (hud == null) return;

            string floorTag = GetFloorLabel(currentFloor);
            string awarenessTag = "";
            if (currentFloor >= 4 && dragonAwareness != null)
            {
                awarenessTag = $"  |  {dragonAwareness.GetHudStatusString()}";
            }

            string gunTag = "";
            if (firearm != null && firearm.IsRifleEquipped)
            {
                int res = cachedInv != null ? cachedInv.GetCount(ItemId.RifleAmmo) : 0;
                gunTag = $"  |  RIFLE {firearm.MagazineAmmo}/{res}";
            }

            hud.SetTacticalStatus($"{floorTag}{awarenessTag}{gunTag}");
        }
    }
}
