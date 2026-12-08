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
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            NpcDialogueOverlay dlg = NpcDialogueOverlay.EnsureOnCanvas();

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

            if (ready != null)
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
                opening = $"\"Need work and Gold Coins? {next.description}\"\n\nReward: +{next.rewardCoins} Coins & Supplies.";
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
                opening = $"\"Still working on '{active.title}' ({active.progressCount}/{active.targetCount}).\n{active.description}\"";
                btnLabel = null;
                onPrimary = null;
            }
            else
            {
                opening = "\"You've finished every island contract I have! Visit the Trading Post near the West Beach to spend your Gold Coins.\"";
                btnLabel = null;
                onPrimary = null;
            }

            dlg.OpenConversation(
                npcName,
                opening,
                transform.position,
                btnLabel,
                onPrimary,
                "Archipelago Map Tips",
                () =>
                {
                    VoiceAndEffortAudio.PlayEffortGrunt(transform.position, 0.45f);
                    dlg.UpdateSpeech(
                        "• NORTH: Fisherman's Shoal — Cast line [E] for Raw Fish + Coins.\n" +
                        "• SOUTH-EAST: Iron Ridge Quarry — Mine Iron Ore [Click] & build Iron Furnace.\n" +
                        "• NORTH-WEST: Wilds Island — Hunt Boars & Deer for Meat & Pelts!\n" +
                        "• WEST BEACH: Merchant Post — Sell loot & upgrade Sword, Boat & Armor!");
                });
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
