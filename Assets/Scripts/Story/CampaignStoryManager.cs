using System;
using UnityEngine;

namespace Gamora.LastSignal
{
    public enum CampaignChapter
    {
        Ch1_TheCrash = 1,
        Ch2_ForgottenGrid = 2,
        Ch3_IronRidge = 3,
        Ch4_TheWilds = 4,
        Ch5_DecrepitDungeon = 5,
        Ch6_TheLastSignal = 6
    }

    /// <summary>
    /// Central event-driven 6-chapter campaign coordinator for LAST SIGNAL:
    /// Airplane Crash -> Survival -> Forgotten Grid -> Iron Ridge Rifle -> The Wilds -> Decrepit Dungeon & Dragon -> Last Signal Rescue.
    /// Synchronizes smoothly with ObjectiveTracker, ArchipelagoQuestManager, NPC progression dialogues, and CampaignSaveManager.
    /// </summary>
    public class CampaignStoryManager : MonoBehaviour
    {
        public static CampaignStoryManager Instance { get; private set; }

        [SerializeField] private CampaignChapter currentChapter = CampaignChapter.Ch1_TheCrash;

        public CampaignChapter CurrentChapter => currentChapter;

        public bool CrashCinematicCompleted { get; set; }
        public bool MetHarborMaster { get; private set; }
        public bool HasSupplyMap { get; private set; }
        public bool GeneratorRestored { get; private set; }
        public bool RifleCrafted { get; private set; }
        public bool WildsAllianceCompleted { get; private set; }
        public bool AncientJournalRead { get; private set; }
        public bool DungeonEntered { get; private set; }
        public bool DragonAwakened { get; set; }
        public bool DragonDefeated { get; set; }
        public bool AncientSignalCoreRecovered { get; private set; }
        public bool RescueConfirmed { get; private set; }
        public int DiscoveriesUnlockedCount => discoveredLoreTitles.Count;

        private readonly System.Collections.Generic.HashSet<string> discoveredLoreTitles =
            new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        public event Action<CampaignChapter> OnChapterChanged;
        public event Action OnMilestonesChanged;

        public static CampaignStoryManager EnsureInScene()
        {
            if (Instance != null) return Instance;
            CampaignStoryManager existing = FindAnyObjectByType<CampaignStoryManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("CampaignStoryManager");
            return go.AddComponent<CampaignStoryManager>();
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

        public string GetChapterTitle(CampaignChapter ch) => ch switch
        {
            CampaignChapter.Ch1_TheCrash => "CHAPTER 1 • THE CRASH",
            CampaignChapter.Ch2_ForgottenGrid => "CHAPTER 2 • THE FORGOTTEN GRID",
            CampaignChapter.Ch3_IronRidge => "CHAPTER 3 • IRON RIDGE: FORGING SURVIVAL",
            CampaignChapter.Ch4_TheWilds => "CHAPTER 4 • THE WILDS: NATURE'S ALLIANCE",
            CampaignChapter.Ch5_DecrepitDungeon => "CHAPTER 5 • THE DECREPIT DUNGEON: THE SLEEPING DRAGON",
            CampaignChapter.Ch6_TheLastSignal => "CHAPTER 6 • THE LAST SIGNAL",
            _ => "LAST SIGNAL"
        };

        public string GetCurrentObjectiveHint() => currentChapter switch
        {
            CampaignChapter.Ch1_TheCrash =>
                "Explore the beach crash site, break crates, gather supplies, read Log #1, and talk to Harbor Master Nolant [E].",
            CampaignChapter.Ch2_ForgottenGrid =>
                "Cross the Lagoon Bridge into Quarantine Ruins, recover Fuse & Power parts from Crates, repair Generator & link 4 Cable Nodes.",
            CampaignChapter.Ch3_IronRidge =>
                "Sail South-East to Iron Ridge [E on Boat], mine Iron/Cobalt/Emerald, smelt Ingots, and craft the Iron Ridge Rifle at Smith Nolant's Bench.",
            CampaignChapter.Ch4_TheWilds =>
                "Sail North-West to Wilds Mountain Island — hunt or tame a Horse [E/Mango], collect food/eggs & saddlebag gear for the expedition.",
            CampaignChapter.Ch5_DecrepitDungeon => AncientSignalCoreRecovered
                ? "Escape the Decrepit Dungeon with the Ancient Signal Core and return to the Main Island!"
                : "Sail North-East to Dragon's Rest Island, descend the 5-floor Decrepit Dungeon, sneak past or face the Sleeping Dragon, and claim the Ancient Signal Core!",
            CampaignChapter.Ch6_TheLastSignal => RescueConfirmed
                ? "LAST SIGNAL — RESCUE CONFIRMED!"
                : "Return to the Military Radio Overlook, install the Power Cell, Radio Module & Ancient Signal Core, tune & transmit!",
            _ => "Explore the archipelago and restore the Last Signal."
        };

        public void SetChapter(CampaignChapter next, bool showSplash = true)
        {
            if (next < currentChapter) return;
            bool changed = next != currentChapter;
            currentChapter = next;

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            if (tracker != null)
            {
                StoryChapter mapped = next switch
                {
                    CampaignChapter.Ch1_TheCrash => StoryChapter.Chapter1_StrandedAndFirstLight,
                    CampaignChapter.Ch2_ForgottenGrid => StoryChapter.Chapter2_CrossingAndQuarantine,
                    CampaignChapter.Ch3_IronRidge => StoryChapter.Chapter3_PoweringTheGrid,
                    CampaignChapter.Ch4_TheWilds => StoryChapter.Chapter4_RadioAndSignalLock,
                    CampaignChapter.Ch5_DecrepitDungeon => StoryChapter.Chapter5_LastSignalSent,
                    _ => StoryChapter.Chapter6_TheLastSignal
                };
                tracker.SetObjective(GetCurrentObjectiveHint());
                if (mapped > tracker.CurrentChapter && next < CampaignChapter.Ch5_DecrepitDungeon)
                {
                    tracker.AdvanceToChapter(mapped, GetCurrentObjectiveHint(), showChapterBanner: false);
                }
            }

            if (changed)
            {
                OnChapterChanged?.Invoke(currentChapter);
                if (showSplash)
                {
                    GameHUD hud = FindAnyObjectByType<GameHUD>();
                    hud?.ShowChapterBanner(GetChapterTitle(currentChapter), GetCurrentObjectiveHint());
                }
                CampaignSaveManager.Instance?.AutoSave();
            }
        }

        public void NotifyMetHarborMaster()
        {
            bool newlyGrantedMap = !HasSupplyMap;
            HasSupplyMap = true;
            if (!MetHarborMaster)
            {
                MetHarborMaster = true;
                if (currentChapter == CampaignChapter.Ch1_TheCrash)
                {
                    SetChapter(CampaignChapter.Ch2_ForgottenGrid, showSplash: true);
                }
            }
            if (newlyGrantedMap)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "Received Harbor Master's Crate & Fuse Map! Check the corner Radar [M] for Fuse & Supply Box pins!", 4.0f);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void GrantSupplyMap()
        {
            if (HasSupplyMap) return;
            HasSupplyMap = true;
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Marked all Supply Crates & Fuse Boxes on your corner Radar [M]!", 3.6f);
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyGeneratorAndGridRestored()
        {
            if (GeneratorRestored) return;
            GeneratorRestored = true;
            if (currentChapter < CampaignChapter.Ch3_IronRidge)
            {
                SetChapter(CampaignChapter.Ch3_IronRidge, showSplash: true);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyRifleCrafted()
        {
            if (RifleCrafted) return;
            RifleCrafted = true;
            if (currentChapter < CampaignChapter.Ch4_TheWilds)
            {
                SetChapter(CampaignChapter.Ch4_TheWilds, showSplash: true);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyWildsProgress()
        {
            if (WildsAllianceCompleted) return;
            WildsAllianceCompleted = true;
            if (currentChapter == CampaignChapter.Ch4_TheWilds)
            {
                SetChapter(CampaignChapter.Ch5_DecrepitDungeon, showSplash: true);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyAncientJournalRead()
        {
            AncientJournalRead = true;
            if (currentChapter < CampaignChapter.Ch5_DecrepitDungeon)
            {
                SetChapter(CampaignChapter.Ch5_DecrepitDungeon, showSplash: true);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyDungeonEntered()
        {
            DungeonEntered = true;
            if (currentChapter < CampaignChapter.Ch5_DecrepitDungeon)
            {
                SetChapter(CampaignChapter.Ch5_DecrepitDungeon, showSplash: true);
            }
            OnMilestonesChanged?.Invoke();
        }

        public void NotifyAncientSignalCoreCollected()
        {
            AncientSignalCoreRecovered = true;
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.ShowTransientMessage("ANCIENT SIGNAL ROD (Last Signal Relic) ACQUIRED! Escape the Dungeon and return to the Lighthouse Military Radio!", 4.5f);
            SetChapter(CampaignChapter.Ch6_TheLastSignal, showSplash: true);
            OnMilestonesChanged?.Invoke();
            CampaignSaveManager.Instance?.AutoSave();
        }

        public void NotifyDragonDefeated()
        {
            DragonAwakened = true;
            DragonDefeated = true;
            OnMilestonesChanged?.Invoke();
            CampaignSaveManager.Instance?.AutoSave();
        }

        public void NotifyRescueConfirmed()
        {
            RescueConfirmed = true;
            SetChapter(CampaignChapter.Ch6_TheLastSignal, showSplash: false);
            OnMilestonesChanged?.Invoke();
            CampaignSaveManager.Instance?.AutoSave();
        }

        public void NotifyLoreDiscovered(string title, string detail)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            bool isNew = discoveredLoreTitles.Add(title);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"[ARCHIPELAGO LORE {discoveredLoreTitles.Count}/5 — {title}]\n{detail}", 6.5f);
            if (isNew)
            {
                OnMilestonesChanged?.Invoke();
                CampaignSaveManager.Instance?.AutoSave();
            }
        }

        public System.Collections.Generic.IReadOnlyCollection<string> GetDiscoveredLoreTitles() => discoveredLoreTitles;

        public void RestoreState(
            int chapterVal, bool crashDone, bool metHarbor, bool supplyMap, bool genRestored,
            bool rifle, bool wilds, bool journal, bool dungeon, bool dragonAwake, bool dragonDead,
            bool coreRecovered, bool rescue, System.Collections.Generic.IEnumerable<string> loreTitles = null)
        {
            currentChapter = (CampaignChapter)Mathf.Clamp(chapterVal, 1, 6);
            CrashCinematicCompleted = crashDone;
            MetHarborMaster = metHarbor;
            HasSupplyMap = supplyMap || metHarbor;
            GeneratorRestored = genRestored;
            RifleCrafted = rifle;
            WildsAllianceCompleted = wilds;
            AncientJournalRead = journal;
            DungeonEntered = dungeon;
            DragonAwakened = dragonAwake;
            DragonDefeated = dragonDead;
            AncientSignalCoreRecovered = coreRecovered;
            RescueConfirmed = rescue;
            if (loreTitles != null)
            {
                discoveredLoreTitles.Clear();
                foreach (string t in loreTitles)
                {
                    if (!string.IsNullOrWhiteSpace(t)) discoveredLoreTitles.Add(t);
                }
            }
            OnMilestonesChanged?.Invoke();
        }
    }
}
