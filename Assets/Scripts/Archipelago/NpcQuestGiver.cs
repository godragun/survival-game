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

            ArchipelagoContract ready = FindReadyContract();
            if (ready != null && qm.TurnInContract(ready.id, interactor.Inventory))
            {
                ProceduralSfx.PlayAtPoint("coin", transform.position, 0.75f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.4f, new Color(1f, 0.85f, 0.25f, 0.95f));
                string bonus = ready.bonusItem != ItemId.None
                    ? $" & +{ready.bonusItemCount} {CollectibleItem.FormatItemName(ready.bonusItem)}"
                    : string.Empty;
                tracker?.ShowTransientMessage(
                    $"{npcName}: \"Well done, survivor! Here's +{ready.rewardCoins} Gold Coins{bonus}!\"", 3.6f);
                return;
            }

            ArchipelagoContract next = FindNextAvailableContract();
            if (next != null && qm.AcceptContract(next.id))
            {
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.6f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.4f, new Color(0.35f, 0.92f, 1f, 0.95f));
                tracker?.ShowTransientMessage(
                    $"{npcName}: \"{next.description}\" (Reward: {next.rewardCoins} Coins)", 4.4f);
                return;
            }

            ArchipelagoContract active = FindActiveContract();
            if (active != null)
            {
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.4f);
                tracker?.ShowTransientMessage(
                    $"{npcName}: \"Contract in progress — {active.title} ({active.progressCount}/{active.targetCount}).\"", 3.2f);
                return;
            }

            tracker?.ShowTransientMessage($"{npcName}: \"Safe sailing out there! Visit Merchant Priya to spend your Gold Coins.\"", 3.0f);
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
