using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Physical thrown/dropped Survival Sword in the world.
    /// Can hit crates/trees when thrown, and be picked back up with [E].
    /// </summary>
    public class WorldSwordPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string pickupPrompt = "Pick up Survival Sword [E]";
        private bool canStrikeOnImpact = true;
        private PlayerInteractor thrower;

        public string InteractionPrompt => pickupPrompt;

        public void Initialize(PlayerInteractor owner, bool enableThrowImpact)
        {
            thrower = owner;
            canStrikeOnImpact = enableThrowImpact;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null) return;

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>(true);
            if (sword == null)
            {
                sword = FindAnyObjectByType<SurvivalSwordController>();
            }

            if (sword != null)
            {
                sword.EquipSword();
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.7f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Picked up Survival Sword! [Click] Chop/Swing | [G] Throw", 2.5f);
            Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!canStrikeOnImpact || collision.relativeVelocity.magnitude < 3.0f)
            {
                return;
            }

            canStrikeOnImpact = false;
            PlayerInteractor buyer = thrower != null ? thrower : FindAnyObjectByType<PlayerInteractor>();
            if (buyer == null) return;

            ZombieEnemy zombie = collision.collider.GetComponentInParent<ZombieEnemy>();
            if (zombie != null && !zombie.IsDead)
            {
                zombie.TakeHit(60f, transform.position);
                return;
            }

            WoodenCrateInteractable crate = collision.collider.GetComponentInParent<WoodenCrateInteractable>();
            if (crate != null && crate.CanInteract(buyer))
            {
                crate.Interact(buyer);
                return;
            }

            ChoppableTree tree = collision.collider.GetComponentInParent<ChoppableTree>();
            if (tree != null && tree.CanInteract(buyer))
            {
                tree.Interact(buyer);
            }
        }
    }
}
