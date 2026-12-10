using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive NPC that assigns Archipelago contracts/tasks and rewards Gold Coins + supplies on completion.
    /// </summary>
    public class NpcQuestGiver : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcName = "Captain Mara";
        [SerializeField] private List<ArchipelagoQuestId> assignedContracts = new List<ArchipelagoQuestId>
        {
            ArchipelagoQuestId.CatchFishContract,
            ArchipelagoQuestId.SmeltIronContract,
            ArchipelagoQuestId.HuntWildlifeContract,
            ArchipelagoQuestId.ClearInfectedContract
        };

        private NpcCharacterVisual visual;

        public string InteractionPrompt
        {
            get
            {
                ArchipelagoContract ready = FindReadyContract();
                if (ready != null) return $"{npcName}: Turn In '{ready.title}' (+{ready.rewardCoins}g) [E]";

                ArchipelagoContract active = FindActiveContract();
                if (active != null) return $"{npcName}: '{active.title}' ({active.progressCount}/{active.targetCount}) [E]";

                ArchipelagoContract next = FindNextAvailableContract();
                if (next != null) return $"{npcName}: Accept Contract '{next.title}' (+{next.rewardCoins}g) [E]";

                return $"{npcName}: All Island Contracts Complete!";
            }
        }

        public void Configure(string displayName, params ArchipelagoQuestId[] quests)
        {
            npcName = displayName;
            assignedContracts.Clear();
            if (quests != null && quests.Length > 0)
            {
                assignedContracts.AddRange(quests);
            }
        }

        private void Awake()
        {
            ArchipelagoQuestManager.EnsureInScene();
            visual = GetComponent<NpcCharacterVisual>();
        }

        private void Update()
        {
            if (visual == null) return;
            if (FindReadyContract() != null)
            {
                visual.SetMarkerColor(new Color(0.22f, 1f, 0.45f));
            }
            else if (FindNextAvailableContract() != null)
            {
                visual.SetMarkerColor(new Color(1f, 0.85f, 0.20f));
            }
            else
            {
                visual.SetMarkerColor(new Color(0.45f, 0.72f, 0.95f));
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            ArchipelagoQuestManager qm = ArchipelagoQuestManager.EnsureInScene();
            CampaignStoryManager story = CampaignStoryManager.EnsureInScene();
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            NpcDialogueOverlay dlg = NpcDialogueOverlay.EnsureOnCanvas();

            bool isHarborMaster = npcName.IndexOf("Harbor", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHunter = npcName.IndexOf("Hunter", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isSmithOrMiner = npcName.IndexOf("Smith", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  npcName.IndexOf("Miner", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isFisher = npcName.IndexOf("Fisher", System.StringComparison.OrdinalIgnoreCase) >= 0;

            bool firstHarborMeeting = isHarborMaster && !story.MetHarborMaster;
            if (isHarborMaster) story.NotifyMetHarborMaster();

            ArchipelagoContract ready = FindReadyContract();
            ArchipelagoContract next = FindNextAvailableContract();
            ArchipelagoContract active = FindActiveContract();

            if (dlg == null)
            {
                // Fallback direct interaction if Canvas missing
                if (ready != null && qm.TurnInContract(ready.id, interactor.Inventory))
                {
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(transform.position);
                    ProceduralSfx.PlayAtPoint("coin", transform.position, 0.75f);
                }
                else if (next != null)
                {
                    qm.AcceptContract(next.id);
                }
                return;
            }

            string opening;
            string btnLabel;
            System.Action onPrimary;

            if (firstHarborMeeting)
            {
                opening =
                    "\"You're lucky to be alive. These islands were once connected to a military research and communication operation. If you want to escape, you'll need to restore the old signal system.\"\n\n" +
                    "• Received ISLAND SUPPLY MAP (Corner Radar [M]): Gold FUSE & Cyan CRATE locations marked!\n" +
                    "• Step 1: Follow the Gold FUSE marker to crack open Supply Crates & cross the Bridge east.\n" +
                    "• Step 2: Sail to Iron Ridge to forge weapons & Wilds Island to prepare.";
                btnLabel = next != null ? $"Accept Contract & Take Supply Map" : "Take Supply Map & Begin";
                onPrimary = () =>
                {
                    story.GrantSupplyMap();
                    if (next != null) qm.AcceptContract(next.id);
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(transform.position);
                    ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.4f, new Color(0.35f, 0.92f, 1f, 0.95f));
                    dlg.Close(silent: true);
                };
            }
            else if (ready != null)
            {
                opening = $"\"Incredible work out there, survivor! Ready to hand in '{ready.title}' for +{ready.rewardCoins} Gold Coins?\"";
                btnLabel = $"Turn In (+{ready.rewardCoins}g)";
                onPrimary = () =>
                {
                    if (qm.TurnInContract(ready.id, interactor.Inventory))
                    {
                        VoiceAndEffortAudio.PlayNpcTradeSuccess(transform.position);
                        ProceduralSfx.PlayAtPoint("coin", transform.position, 0.78f);
                        ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.4f, new Color(1f, 0.85f, 0.25f, 0.95f));
                        string bonus = ready.bonusItem != ItemId.None ? $" + {ready.bonusItemCount} {CollectibleItem.FormatItemName(ready.bonusItem)}" : "";
                        tracker?.ShowTransientMessage($"{npcName}: Received +{ready.rewardCoins} Coins{bonus}!", 3.2f);
                    }
                    dlg.Close(silent: true);
                };
            }
            else if (next != null)
            {
                string contextLead = BuildChapterContextGreeting(story, isHunter, isSmithOrMiner, isFisher);
                opening = $"{contextLead}\n\n\"Need work and Gold Coins? {next.description}\"\nReward: +{next.rewardCoins} Coins & Supplies.";
                btnLabel = $"Accept: {next.title}";
                onPrimary = () =>
                {
                    if (qm.AcceptContract(next.id))
                    {
                        VoiceAndEffortAudio.PlayNpcTradeSuccess(transform.position);
                        ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.4f, new Color(0.35f, 0.92f, 1f, 0.95f));
                        tracker?.ShowTransientMessage($"Accepted Contract: {next.title}", 3.0f);
                    }
                    dlg.Close(silent: true);
                };
            }
            else if (active != null)
            {
                string contextLead = BuildChapterContextGreeting(story, isHunter, isSmithOrMiner, isFisher);
                opening = $"{contextLead}\n\n\"Still working on '{active.title}' ({active.progressCount}/{active.targetCount}).\n{active.description}\"";
                btnLabel = null;
                onPrimary = null;
            }
            else
            {
                opening = BuildChapterContextGreeting(story, isHunter, isSmithOrMiner, isFisher);
                btnLabel = null;
                onPrimary = null;
            }

            dlg.OpenConversation(
                npcName,
                opening,
                transform.position,
                btnLabel,
                onPrimary,
                "Archipelago & Crate Map [M]",
                () =>
                {
                    story.GrantSupplyMap();
                    VoiceAndEffortAudio.PlayEffortGrunt(transform.position, 0.45f);
                    dlg.UpdateSpeech(
                        "• SUPPLY CRATE & FUSE MAP UNLOCKED (Top-Right Radar — Press [M] to toggle Zoom):\n" +
                        "  Gold = FUSE Crate | Cyan = Power Cell / Radio Module | Green = Generator | Blue = Radio\n" +
                        "• SOUTH-EAST (Iron Ridge): Pickaxe at mine entrance, mine Iron/Cobalt/Emerald, smelt Ingots & craft the Iron Ridge Rifle at Smith Nolant's Bench.\n" +
                        "• NORTH-WEST (The Wilds): Gather Hen Eggs, tame Horses ([E]/Mango), mount ([E/R]), pack Saddlebags ([B/N]) & battle the Cave Tiger.\n" +
                        "• NORTH-EAST (Dragon's Rest Island): Grab the lit Catacombs Key on Floor 2 to unlock Floor 3 -> Floor 4 Sleeping Dragon -> Floor 5 Vault!");
                });
        }

        private static string BuildChapterContextGreeting(CampaignStoryManager story, bool isHunter, bool isSmithOrMiner, bool isFisher)
        {
            if (isFisher)
            {
                return "\"Years ago, secret Project LAST SIGNAL ships hauled generators & Iron Core cables across these reefs until an underground blast sealed the bay. Catch Fresh Fish at the pier [E], roast them at a fire or Furnace, and steer your Skiff safely between the islands!\"";
            }

            if (isHunter)
            {
                return "\"Out here, you need to understand the island. Animals can feed you, carry your supplies, and help you travel farther. Learn to work with them — feed a Mango [E] to tame a Horse, ride it across ridges, load it onto your boat's cargo barge, gather Eggs, and watch out for the Cave Tiger!\"";
            }

            if (isSmithOrMiner)
            {
                if (!story.RifleCrafted)
                {
                    return "\"Listen close: the military abandoned Project LAST SIGNAL after an Ancient Dragon awoke inside the mountain dungeon. Normal steel swords deal ZERO damage to its armored scales! Grab the Pickaxe by the mine gate, mine Iron Ore Cores inside Iron Ridge, smelt Iron Ingots in the Blast Furnace, and forge the IRON RIDGE DRAGON SLAYER at my Weapon Bench!\"";
                }
                return "\"That Iron Ridge Dragon Slayer has true Dragon-piercing rifling! Craft spare Rifle Ammo from Iron Ingots + Scrap Metal before you sail North-East into Dragon's Rest!\"";
            }

            return story.CurrentChapter switch
            {
                CampaignChapter.Ch1_TheCrash => "\"Stay calm and inspect your crashed aircraft's Black Box & beach crates. Gather parts & supplies before crossing east.\"",
                CampaignChapter.Ch2_ForgottenGrid => "\"That Quarantine outbreak started from an underground Project LAST SIGNAL energy test! Repair the Generator with a Fuse and link all four Power Cable Nodes.\"",
                CampaignChapter.Ch3_IronRidge => "\"With the grid humming, head South-East to Iron Ridge! Mine Iron Ore Cores, smelt Ingots, and forge the Iron Ridge Dragon Slayer.\"",
                CampaignChapter.Ch4_TheWilds => "\"Sail North-West to The Wilds — tame a Horse, pack its saddlebags, gather Eggs & Cooked Meat, and get ready for the dungeon beneath Dragon's Rest.\"",
                CampaignChapter.Ch5_DecrepitDungeon => story.AncientSignalCoreRecovered
                    ? "\"You defeated the guardian and recovered the Ancient Signal Core! Return to the Lighthouse Overlook & activate SM_Radio!\""
                    : "\"Sail North-East to Dragon's Rest Island. Only the crafted Iron Ridge Dragon Slayer gun can hurt the Ancient Dragon guarding the Ancient Signal Core!\"",
                _ => story.RescueConfirmed
                    ? "\"The rescue helicopter heard our frequency! We survived the Forgotten Signal Experiment!\""
                    : "\"Power grid's online — take your Fuse, Power Cell, Radio Module, Cable Connector, and Ancient Signal Core up to the Lighthouse Military Radio Station!\""
            };
        }

        private ArchipelagoContract FindReadyContract()
        {
            ArchipelagoQuestManager qm = ArchipelagoQuestManager.EnsureInScene();
            for (int i = 0; i < assignedContracts.Count; i++)
            {
                ArchipelagoContract c = qm.GetContract(assignedContracts[i]);
                if (c != null && c.IsReadyToTurnIn) return c;
            }
            return null;
        }

        private ArchipelagoContract FindNextAvailableContract()
        {
            ArchipelagoQuestManager qm = ArchipelagoQuestManager.EnsureInScene();
            for (int i = 0; i < assignedContracts.Count; i++)
            {
                ArchipelagoContract c = qm.GetContract(assignedContracts[i]);
                if (c != null && !c.completed && !c.accepted) return c;
            }
            return null;
        }

        private ArchipelagoContract FindActiveContract()
        {
            ArchipelagoQuestManager qm = ArchipelagoQuestManager.EnsureInScene();
            for (int i = 0; i < assignedContracts.Count; i++)
            {
                ArchipelagoContract c = qm.GetContract(assignedContracts[i]);
                if (c != null && c.accepted && !c.completed) return c;
            }
            return null;
        }
    }
}
