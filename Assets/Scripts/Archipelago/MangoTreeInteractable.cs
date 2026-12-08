using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Tropical Mango Tree that grows harvestable golden-orange Mangoes.
    /// Interact [E] or Strike [Click] to shake down Mangoes (+HP food [K] or sell for Gold Coins!).
    /// Regrows fresh Mangoes after a cooldown.
    /// </summary>
    public class MangoTreeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private int mangoYield = 2;
        [SerializeField] private float regrowSeconds = 35f;

        private bool harvested;
        private int lastInteractFrame = -1;
        private Transform fruitClusterRoot;
        private Quaternion baseRot = Quaternion.identity;

        public bool IsHarvested => harvested;

        public string InteractionPrompt => harvested
            ? "Mango Tree (Regrowing Mangoes...)"
            : $"Pick Ripe Mangoes [E / Click] (+{mangoYield} Mangoes)";

        public void Configure(Transform fruitsRoot, int yieldCount = 2)
        {
            fruitClusterRoot = fruitsRoot;
            mangoYield = Mathf.Max(1, yieldCount);
        }

        private void Awake()
        {
            if (fruitClusterRoot == null)
            {
                fruitClusterRoot = transform.Find("MangoFruits");
            }
            baseRot = transform.localRotation;
        }

        public bool CanInteract(PlayerInteractor interactor) => !harvested && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (harvested || interactor == null) return;
            if (lastInteractFrame == Time.frameCount) return;
            lastInteractFrame = Time.frameCount;

            harvested = true;
            if (fruitClusterRoot != null)
            {
                fruitClusterRoot.gameObject.SetActive(false);
            }

            if (interactor.Inventory != null)
            {
                interactor.Inventory.AddItemAmount(ItemId.Mango, mangoYield);
            }

            Vector3 vfxPos = transform.position + Vector3.up * 2.2f;
            ProceduralSfx.PlayAtPoint("pickup", vfxPos, 0.78f);
            ProceduralVfxFactory.SpawnPickupSparkle(vfxPos, new Color(1f, 0.68f, 0.14f, 0.95f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Picked +{mangoYield} Ripe Mangoes! Press [K] to eat (+25 HP) or sell to Merchant Nolant.", 3.0f);

            StopAllCoroutines();
            StartCoroutine(ShakeAndRegrowRoutine());
        }

        private IEnumerator ShakeAndRegrowRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                float sway = Mathf.Sin(elapsed * 34f) * 3.2f * (1f - elapsed / 0.35f);
                transform.localRotation = baseRot * Quaternion.Euler(sway, 0f, sway * 0.7f);
                yield return null;
            }
            transform.localRotation = baseRot;

            yield return new WaitForSeconds(regrowSeconds);

            harvested = false;
            if (fruitClusterRoot != null)
            {
                fruitClusterRoot.gameObject.SetActive(true);
            }
        }
    }
}
