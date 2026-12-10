using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Physical thrown/dropped Survival Sword in the world.
    /// Can hit crates/trees when thrown, be recalled with [G], or picked up with [E].
    /// </summary>
    public class WorldSwordPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string pickupPrompt = "Pick up Survival Sword [E]  |  [G] Recall";
        private bool canStrikeOnImpact = true;
        private PlayerInteractor thrower;
        private SurvivalSwordController ownerSword;
        private TrailRenderer flightTrail;
        private Light beaconLight;
        private Rigidbody body;
        private bool settled;
        private float settleTimer;

        public string InteractionPrompt => pickupPrompt;

        public void Initialize(PlayerInteractor owner, bool enableThrowImpact)
        {
            thrower = owner;
            canStrikeOnImpact = enableThrowImpact;
            body = GetComponent<Rigidbody>();
            settleTimer = 0f;
            settled = false;

            Transform visual = transform.Find("SwordVisual");
            if (visual != null && enableThrowImpact)
            {
                flightTrail = ProceduralVfxFactory.AttachBladeTrail(visual, new Vector3(0f, 0.64f, 0f));
                if (flightTrail != null) flightTrail.emitting = true;
            }

            if (beaconLight == null)
            {
                beaconLight = gameObject.AddComponent<Light>();
                beaconLight.type = LightType.Point;
                beaconLight.color = new Color(0.58f, 0.86f, 1f);
                beaconLight.range = 3.6f;
                beaconLight.intensity = 1.25f;
            }
        }

        public void BindOwnerSword(SurvivalSwordController owner)
        {
            ownerSword = owner;
            ownerSword?.RegisterThrownSword(this);
        }

        private void OnDestroy()
        {
            ownerSword?.ClearThrownSword(this);
        }

        private void Update()
        {
            if (beaconLight != null)
            {
                beaconLight.intensity = 1.05f + 0.45f * Mathf.Sin(Time.time * 4.5f);
            }

            if (settled || body == null) return;

            // After a short settle window, freeze so the sword cannot bounce away
            if (body.linearVelocity.magnitude < 0.35f && body.angularVelocity.magnitude < 0.8f)
            {
                settleTimer += Time.deltaTime;
                if (settleTimer >= 0.18f)
                {
                    FreezeOnGround();
                }
            }
            else
            {
                settleTimer = 0f;
            }

            // Hard clamp runaway velocities from bad terrain collisions
            if (body.linearVelocity.magnitude > 6f)
            {
                body.linearVelocity = body.linearVelocity.normalized * 2.2f;
            }
        }

        private void FreezeOnGround()
        {
            settled = true;
            if (flightTrail != null) flightTrail.emitting = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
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
                sword.ClearThrownSword(this);
                sword.EquipSword();
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.7f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Picked up Survival Sword! [Click] Chop/Swing | [G] Throw", 2.5f);
            Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Soft drops settle immediately on first solid hit
            if (!canStrikeOnImpact)
            {
                if (!settled && body != null && collision.relativeVelocity.magnitude < 4.5f)
                {
                    FreezeOnGround();
                }
                return;
            }

            if (collision.relativeVelocity.magnitude < 3.0f)
            {
                return;
            }

            canStrikeOnImpact = false;
            if (flightTrail != null) flightTrail.emitting = false;
            ProceduralVfxFactory.SpawnSwordImpactBurst(transform.position);

            PlayerInteractor buyer = thrower != null ? thrower : FindAnyObjectByType<PlayerInteractor>();
            if (buyer == null) return;

            ZombieEnemy zombie = collision.collider.GetComponentInParent<ZombieEnemy>();
            if (zombie != null && !zombie.IsDead)
            {
                zombie.TakeHit(60f, transform.position);
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: zombie.IsDead);
                GameStateManager.Instance?.TriggerHitstop(0.036f);
                return;
            }

            DragonController hitDragon = collision.collider.GetComponentInParent<DragonController>();
            if (hitDragon != null && !hitDragon.IsDefeated)
            {
                hitDragon.TakeMeleeDamage(25f, transform.position, isPickaxe: false);
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: hitDragon.IsDefeated);
                return;
            }

            WildAnimalAI animal = collision.collider.GetComponentInParent<WildAnimalAI>();
            if (animal != null && !animal.IsDead && !animal.IsTamed)
            {
                animal.TakeHit(60f, transform.position);
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: animal.IsDead);
                GameStateManager.Instance?.TriggerHitstop(0.036f);
                return;
            }

            IronOreNode ore = collision.collider.GetComponentInParent<IronOreNode>();
            if (ore != null && ore.CanInteract(buyer))
            {
                ore.Interact(buyer);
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
