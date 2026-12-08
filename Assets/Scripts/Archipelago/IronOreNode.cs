using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Mineable metallic Iron Ore vein on Iron Ridge Island.
    /// Strike 3 times with the Survival Sword [Click] or [E] to harvest Iron Ore.
    /// Regenerates cleanly after a short cooldown so you never run out of ore.
    /// </summary>
    public class IronOreNode : MonoBehaviour, IInteractable
    {
        [SerializeField] private int maxHits = 3;
        [SerializeField] private int oreYield = 2;
        [SerializeField] private float respawnSeconds = 26f;

        private int remainingHits;
        private bool depleted;
        private Transform visualRoot;
        private Vector3 baseScale = Vector3.one;
        private Quaternion baseRotation = Quaternion.identity;

        public string InteractionPrompt => depleted
            ? "Ore Vein Depleted (Regenerating)"
            : $"Mine Iron Ore [Click / E] ({remainingHits}/{maxHits})";

        private void Awake()
        {
            remainingHits = Mathf.Max(1, maxHits);
            visualRoot = transform.Find("OreVisual") ?? transform;
            baseScale = visualRoot.localScale;
            baseRotation = visualRoot.localRotation;
        }

        public bool CanInteract(PlayerInteractor interactor) => !depleted && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (depleted || interactor == null) return;

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>();
            if (sword != null && !sword.IsSwinging && sword.HasSword)
            {
                sword.TriggerSwing();
            }

            remainingHits--;
            ProceduralSfx.PlayAtPoint("anvil", transform.position + Vector3.up * 0.5f, 0.7f);
            ProceduralVfxFactory.SpawnSwordImpactBurst(transform.position + Vector3.up * 0.55f);
            ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.4f);
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: remainingHits <= 0);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.15f, Random.Range(-0.7f, 0.7f), 0.7f);
            GameStateManager.Instance?.TriggerHitstop(remainingHits <= 0 ? 0.036f : 0.024f);

            if (remainingHits > 0)
            {
                StopAllCoroutines();
                StartCoroutine(ShakeRoutine());
                return;
            }

            depleted = true;
            if (interactor.Inventory != null)
            {
                interactor.Inventory.AddItemAmount(ItemId.IronOre, oreYield);
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position + Vector3.up * 0.5f, 0.75f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.6f, new Color(0.95f, 0.62f, 0.25f, 0.95f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Mined +{oreYield} Iron Ore! Smelt into Ingots at the Iron Furnace.", 2.8f);

            StopAllCoroutines();
            StartCoroutine(DepleteAndRegenerateRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                float s = Mathf.Sin(elapsed * 52f) * 4.5f * (1f - elapsed / 0.2f);
                visualRoot.localRotation = baseRotation * Quaternion.Euler(s, 0f, s);
                yield return null;
            }

            visualRoot.localRotation = baseRotation;
        }

        private IEnumerator DepleteAndRegenerateRoutine()
        {
            if (visualRoot != null)
            {
                visualRoot.localScale = baseScale * 0.35f;
            }

            yield return new WaitForSeconds(respawnSeconds);

            depleted = false;
            remainingHits = Mathf.Max(1, maxHits);
            if (visualRoot != null)
            {
                visualRoot.localScale = baseScale;
                visualRoot.localRotation = baseRotation;
            }
        }
    }
}
