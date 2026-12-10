using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    [Serializable]
    public sealed class InventorySaveEntry
    {
        public int itemId;
        public int count;
    }

    [Serializable]
    public sealed class CampaignSaveData
    {
        public int chapter = 1;
        public bool crashCompleted;
        public bool metHarborMaster;
        public bool hasSupplyMap;
        public bool generatorRestored;
        public bool rifleCrafted;
        public bool wildsCompleted;
        public bool ancientJournalRead;
        public bool dungeonEntered;
        public bool dragonAwakened;
        public bool dragonDefeated;
        public bool ancientSignalCoreRecovered;
        public bool rescueConfirmed;

        public float playerX;
        public float playerY;
        public float playerZ;
        public float playerYaw;
        public float health = 100f;
        public float maxHealth = 100f;
        public bool hasPickaxe;
        public int rifleAmmoInMag;
        public string savedObjective = string.Empty;

        public List<string> discoveredLore = new List<string>();
        public List<InventorySaveEntry> inventory = new List<InventorySaveEntry>();
    }

    /// <summary>
    /// Offline JSON save/load controller persisting story chapter, inventory, quest items (including Ancient Signal Core),
    /// player health/position, weapon unlocks, and world progression to persistentDataPath.
    /// [F5] Quick Save • [F9] Quick Load (plus automatic milestone saves).
    /// </summary>
    public class CampaignSaveManager : MonoBehaviour
    {
        public static CampaignSaveManager Instance { get; private set; }

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, "last_signal_save.json");
        public bool HasSavedGame => File.Exists(SaveFilePath);

        public static CampaignSaveManager EnsureInScene()
        {
            if (Instance != null) return Instance;
            CampaignSaveManager existing = FindAnyObjectByType<CampaignSaveManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("CampaignSaveManager");
            return go.AddComponent<CampaignSaveManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            bool allow = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allow) return;

            bool saveKey = Input.GetKeyDown(KeyCode.F5);
            bool loadKey = Input.GetKeyDown(KeyCode.F9);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.f5Key.wasPressedThisFrame) saveKey = true;
                if (Keyboard.current.f9Key.wasPressedThisFrame) loadKey = true;
            }
#endif
            if (saveKey)
            {
                SaveGame(showToast: true);
            }
            else if (loadKey)
            {
                LoadGame(showToast: true);
            }
        }

        public void AutoSave()
        {
            SaveGame(showToast: false);
        }

        public bool SaveGame(bool showToast = true)
        {
            try
            {
                CampaignSaveData data = new CampaignSaveData();
                CampaignStoryManager story = CampaignStoryManager.EnsureInScene();
                data.chapter = (int)story.CurrentChapter;
                data.crashCompleted = story.CrashCinematicCompleted;
                data.metHarborMaster = story.MetHarborMaster;
                data.hasSupplyMap = story.HasSupplyMap;
                data.generatorRestored = story.GeneratorRestored;
                data.rifleCrafted = story.RifleCrafted;
                data.wildsCompleted = story.WildsAllianceCompleted;
                data.ancientJournalRead = story.AncientJournalRead;
                data.dungeonEntered = story.DungeonEntered;
                data.dragonAwakened = story.DragonAwakened;
                data.dragonDefeated = story.DragonDefeated;
                data.ancientSignalCoreRecovered = story.AncientSignalCoreRecovered;
                data.rescueConfirmed = story.RescueConfirmed;
                data.discoveredLore.AddRange(story.GetDiscoveredLoreTitles());

                FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
                if (pc != null)
                {
                    Vector3 p = pc.transform.position;
                    if (pc.IsInBoat || pc.IsInHorse) p = pc.LastSafePosition;
                    data.playerX = p.x;
                    data.playerY = p.y;
                    data.playerZ = p.z;
                    data.playerYaw = pc.transform.eulerAngles.y;
                }

                PlayerHealth hp = FindAnyObjectByType<PlayerHealth>();
                if (hp != null)
                {
                    data.health = hp.CurrentHealth;
                    data.maxHealth = hp.MaxHealth;
                }

                SurvivalSwordController sword = FindAnyObjectByType<SurvivalSwordController>();
                if (sword != null)
                {
                    data.hasPickaxe = sword.HasPickaxe;
                }

                FirearmController gun = FindAnyObjectByType<FirearmController>();
                if (gun != null)
                {
                    data.rifleAmmoInMag = gun.MagazineAmmo;
                }

                ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
                if (tracker != null)
                {
                    data.savedObjective = tracker.CurrentObjective;
                }

                InventorySystem inv = FindAnyObjectByType<InventorySystem>();
                if (inv != null)
                {
                    foreach (var kv in inv.CreateSnapshot())
                    {
                        data.inventory.Add(new InventorySaveEntry { itemId = (int)kv.Key, count = kv.Value });
                    }
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(SaveFilePath, json);

                if (showToast)
                {
                    tracker?.ShowTransientMessage("Progress Saved [F5] (Reload anytime with [F9]).", 2.2f);
                    ProceduralSfx.PlayAtPoint("minigame_tick", pc != null ? pc.transform.position : Vector3.zero, 0.55f);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CampaignSaveManager] Save failed: {ex.Message}");
                return false;
            }
        }

        public bool LoadGame(bool showToast = true)
        {
            if (!File.Exists(SaveFilePath))
            {
                if (showToast)
                {
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("No saved campaign found yet. Press [F5] to save.", 2.2f);
                }
                return false;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                CampaignSaveData data = JsonUtility.FromJson<CampaignSaveData>(json);
                if (data == null) return false;

                CampaignStoryManager story = CampaignStoryManager.EnsureInScene();
                story.RestoreState(
                    data.chapter, data.crashCompleted, data.metHarborMaster, data.hasSupplyMap, data.generatorRestored,
                    data.rifleCrafted, data.wildsCompleted, data.ancientJournalRead, data.dungeonEntered,
                    data.dragonAwakened, data.dragonDefeated, data.ancientSignalCoreRecovered, data.rescueConfirmed,
                    data.discoveredLore);

                InventorySystem inv = FindAnyObjectByType<InventorySystem>();
                if (inv != null)
                {
                    var map = new Dictionary<ItemId, int>();
                    for (int i = 0; i < data.inventory.Count; i++)
                    {
                        InventorySaveEntry e = data.inventory[i];
                        map[(ItemId)e.itemId] = e.count;
                    }
                    inv.RestoreSnapshot(map, preserveQuestProtected: true);
                }

                SurvivalSwordController sword = FindAnyObjectByType<SurvivalSwordController>();
                if (sword != null && data.hasPickaxe)
                {
                    sword.UnlockPickaxe();
                }

                FirearmController gun = FindAnyObjectByType<FirearmController>();
                if (gun != null)
                {
                    gun.RestoreMagazine(data.rifleAmmoInMag);
                }

                FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
                if (pc != null && !pc.IsInBoat && !pc.IsInHorse)
                {
                    CharacterController cc = pc.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    pc.transform.position = new Vector3(data.playerX, data.playerY + 0.1f, data.playerZ);
                    pc.transform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                    if (cc != null) cc.enabled = true;
                }

                PlayerHealth hp = FindAnyObjectByType<PlayerHealth>();
                if (hp != null && data.maxHealth > 0f)
                {
                    hp.SetMaxHealth(data.maxHealth, healFull: false);
                    hp.SetHealth(Mathf.Clamp(data.health, 15f, data.maxHealth));
                }

                ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
                if (tracker != null && !string.IsNullOrWhiteSpace(data.savedObjective))
                {
                    tracker.SetObjective(data.savedObjective);
                }

                if (data.dragonDefeated)
                {
                    DragonController.FindMainVaultBoss()?.ApplySavedDeadPose();
                }

                if (showToast)
                {
                    tracker?.ShowTransientMessage($"Loaded Saved Progress ({story.GetChapterTitle(story.CurrentChapter)})!", 2.5f);
                    ProceduralSfx.PlayAtPoint("upgrade", pc != null ? pc.transform.position : Vector3.zero, 0.55f);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CampaignSaveManager] Load failed: {ex.Message}");
                return false;
            }
        }
    }
}
